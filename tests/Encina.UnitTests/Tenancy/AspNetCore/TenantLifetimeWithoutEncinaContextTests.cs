using System.Net;
using System.Security.Claims;
using Encina.AspNetCore;
using LanguageExt;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Encina.UnitTests.Tenancy.AspNetCore;

/// <summary>
/// The tenant written by <c>UseTenantResolution()</c> ends with the request (#5490): a flow captured
/// during the request reads no context afterwards, with or without <c>UseEncinaContext()</c>.
/// </summary>
public sealed class TenantLifetimeWithoutEncinaContextTests
{
    private const string Tenant = "t1";
    private const string Job = "tenant-lifetime-job";

    private sealed record CaptureCommand(Action Capture) : ICommand<Unit>;

    private sealed record NestingCommand(Action Capture) : ICommand<Unit>;

    private sealed class CaptureHandler : ICommandHandler<CaptureCommand, Unit>
    {
        public Task<Either<EncinaError, Unit>> Handle(CaptureCommand request, CancellationToken cancellationToken)
        {
            request.Capture();
            return Task.FromResult<Either<EncinaError, Unit>>(Unit.Default);
        }
    }

    private sealed class NestingHandler(IEncina encina) : ICommandHandler<NestingCommand, Unit>
    {
        public async Task<Either<EncinaError, Unit>> Handle(NestingCommand request, CancellationToken cancellationToken) =>
            await encina.Send(new CaptureCommand(request.Capture), cancellationToken);
    }

    // What a flow captured during the request reads once it is released, after the request ended.
    private sealed class Probe
    {
        private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private Task<IRequestContext?>? _captured;

        public IRequestContext? DuringRequest { get; private set; }

        public void Capture(IRequestContextAccessor accessor)
        {
            DuringRequest = accessor.RequestContext;
            _captured = Task.Run(async () =>
            {
                await _release.Task;
                return accessor.RequestContext;
            });
        }

        public Task<IRequestContext?> ReleaseAsync()
        {
            _release.SetResult();
            _captured.ShouldNotBeNull("the request never captured a flow");
            return _captured;
        }
    }

    private static async Task<HttpStatusCode> SendAsync(
        Action<IApplicationBuilder> pipeline, Func<HttpContext, Task> endpoint)
    {
        var completed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var host = await new HostBuilder()
            .ConfigureWebHost(web =>
            {
                web.UseTestServer();
                web.ConfigureServices(services =>
                {
                    services.AddLogging();
                    services.AddEncina();
                    services.AddScoped<IRequestHandler<CaptureCommand, Unit>, CaptureHandler>();
                    services.AddScoped<IRequestHandler<NestingCommand, Unit>, NestingHandler>();
                    services.AddEncinaServiceIdentity(Job);
                    services.AddEncinaAspNetCore();
                    services.AddEncinaTenancy(options => options.ValidateTenantOnRequest = false);
                    services.AddEncinaTenancyAspNetCore();
                });
                web.Configure(app =>
                {
                    UseExtensions.Use(app, async (httpContext, next) =>
                    {
                        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
                            [new Claim(ClaimTypes.NameIdentifier, "user-1"), new Claim("tenant_id", Tenant)], "TestScheme"));
                        try
                        {
                            await next();
                        }
                        finally
                        {
                            completed.TrySetResult();
                        }
                    });
                    pipeline(app);
                    RunExtensions.Run(app, httpContext => endpoint(httpContext));
                });
            })
            .StartAsync(TestContext.Current.CancellationToken);
        using var client = host.GetTestClient();
        using var response = await client.GetAsync(new Uri("/", UriKind.Relative), TestContext.Current.CancellationToken);
        await completed.Task;
        return response.StatusCode;
    }

    private static IRequestContextAccessor AccessorOf(HttpContext context) =>
        context.RequestServices.GetRequiredService<IRequestContextAccessor>();

    private static async Task AssertEndedAsync(Probe probe)
    {
        probe.DuringRequest.ShouldNotBeNull();
        probe.DuringRequest.TenantId.ShouldBe(Tenant);

        var after = await probe.ReleaseAsync();

        after?.TenantId.ShouldBeNull();
        after.ShouldBeNull();
    }

    [Fact]
    public async Task WithoutUseEncinaContext_AFlowCapturedInTheEndpoint_ReadsNoContextAfterTheRequest()
    {
        var probe = new Probe();

        await SendAsync(
            app => app.UseTenantResolution(),
            context =>
            {
                probe.Capture(AccessorOf(context));
                return Task.CompletedTask;
            });

        await AssertEndedAsync(probe);
    }

    [Fact]
    public async Task WithoutUseEncinaContext_AFlowCapturedInANestedDispatch_ReadsNoContextAfterTheRequest()
    {
        var probe = new Probe();

        await SendAsync(
            app => app.UseTenantResolution(),
            async context =>
            {
                var accessor = AccessorOf(context);
                var sent = await context.RequestServices.GetRequiredService<IEncina>()
                    .Send(new NestingCommand(() => probe.Capture(accessor)), context.RequestAborted);
                sent.IsRight.ShouldBeTrue();
            });

        await AssertEndedAsync(probe);
    }

    [Fact]
    public async Task WithAHostContextSetBeforeTenancy_TheCapturedFlowReadsNoContext_AndTheHostValuesAreCarried()
    {
        var probe = new Probe();

        await SendAsync(
            app =>
            {
                UseExtensions.Use(app, async (httpContext, next) =>
                {
                    var host = (global::Encina.RequestContext)global::Encina.RequestContext.CreateAnonymousAt(
                        DateTimeOffset.UnixEpoch, "host-correlation", idempotencyKey: "host-key");
                    AccessorOf(httpContext).RequestContext = host.WithCausationId("host-cause").WithMetadata("host", "value");
                    await next();
                });
                app.UseTenantResolution();
            },
            context =>
            {
                probe.Capture(AccessorOf(context));
                return Task.CompletedTask;
            });

        probe.DuringRequest.ShouldNotBeNull();
        probe.DuringRequest.CorrelationId.ShouldBe("host-correlation");
        probe.DuringRequest.CausationId.ShouldBe("host-cause");
        probe.DuringRequest.IdempotencyKey.ShouldBe("host-key");
        probe.DuringRequest.Metadata["host"].ShouldBe("value");
        await AssertEndedAsync(probe);
    }

    [Fact]
    public async Task WithUseEncinaContextFirst_AFlowCapturedInTheEndpoint_ReadsNoContextAfterTheRequest()
    {
        var probe = new Probe();

        await SendAsync(
            app =>
            {
                app.UseEncinaContext();
                app.UseTenantResolution();
            },
            context =>
            {
                probe.Capture(AccessorOf(context));
                return Task.CompletedTask;
            });

        await AssertEndedAsync(probe);
    }

    [Fact]
    public async Task UseEncinaContextAfterUseTenantResolution_StillOpensItsInboundScope()
    {
        string? userId = null;
        string? tenantId = null;

        var status = await SendAsync(
            app =>
            {
                app.UseTenantResolution();
                app.UseEncinaContext();
            },
            context =>
            {
                userId = AccessorOf(context).RequestContext?.UserId;
                tenantId = AccessorOf(context).RequestContext?.TenantId;
                return Task.CompletedTask;
            });

        status.ShouldBe(HttpStatusCode.OK);
        userId.ShouldBe("user-1");
        tenantId.ShouldBe(Tenant);
    }

    [Fact]
    public async Task WithoutUseEncinaContext_AServiceScopeInsideTheRequest_IsStillAllowed()
    {
        var opened = false;

        await SendAsync(
            app => app.UseTenantResolution(),
            async context =>
            {
                var result = await context.RequestServices.GetRequiredService<IRequestContextScopeFactory>()
                    .RunAsServiceAsync(
                        Job,
                        (_, _) => Task.FromResult<Either<EncinaError, Unit>>(Unit.Default),
                        cancellationToken: context.RequestAborted);
                opened = result.IsRight;
            });

        opened.ShouldBeTrue();
    }
}

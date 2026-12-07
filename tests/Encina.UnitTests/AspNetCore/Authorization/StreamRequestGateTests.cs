using System.ComponentModel.DataAnnotations;
using Encina.AspNetCore;
using Encina.AspNetCore.Authorization;
using Encina.DataAnnotations;
using Encina.Security.Audit;
using Microsoft.AspNetCore.Authorization;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.AspNetCore.Authorization;

/// <summary>
/// #4897: the gates of <c>Send</c> must also apply to <c>Stream</c>; the <c>Send_*</c> cases are controls.
/// </summary>
public sealed class StreamRequestGateTests
{
    [Authorize(Roles = "Admin")]
    public sealed record RoleCommand : ICommand<string>;

    [Authorize(Roles = "Admin")]
    public sealed record RoleStreamRequest : IStreamRequest<string>;

    [ResourceAuthorize(AuthorizationConfiguration.RequireAuthenticatedPolicyName)]
    public sealed record ResourceCommand : ICommand<string>;

    [ResourceAuthorize(AuthorizationConfiguration.RequireAuthenticatedPolicyName)]
    public sealed record ResourceStreamRequest : IStreamRequest<string>;

    public sealed record ValidatedCommand([property: Required] string Name) : ICommand<string>;

    public sealed record ValidatedStreamRequest([property: Required] string Name) : IStreamRequest<string>;

    public sealed record PlainCommand : ICommand<string>;

    public sealed record PlainStreamRequest : IStreamRequest<string>;

    private sealed class CommandHandler<TCommand> : IRequestHandler<TCommand, string>
        where TCommand : IRequest<string>
    {
        public Task<Either<EncinaError, string>> Handle(TCommand request, CancellationToken cancellationToken)
            => Task.FromResult(Right<EncinaError, string>("secret"));
    }

    private sealed class StreamHandler<TRequest> : IStreamRequestHandler<TRequest, string>
        where TRequest : IStreamRequest<string>
    {
        public async IAsyncEnumerable<Either<EncinaError, string>> Handle(
            TRequest request,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await Task.Yield();
            yield return Right<EncinaError, string>("secret");
        }
    }

    private static ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        services.AddRouting(); // ASP.NET Core's authorization policy cache needs it under ValidateOnBuild.
        services.AddEncina();
        services.AddEncinaAuthorization();
        services.AddDataAnnotationsValidation();
        services.AddEncinaAudit(options =>
        {
            options.AllowUnmaskedPayloads = true;
            options.AuditAllQueries = true;
        });
        AddHandlers<RoleCommand, RoleStreamRequest>(services);
        AddHandlers<ResourceCommand, ResourceStreamRequest>(services);
        AddHandlers<ValidatedCommand, ValidatedStreamRequest>(services);
        AddHandlers<PlainCommand, PlainStreamRequest>(services);
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    private static void AddHandlers<TCommand, TStream>(IServiceCollection services)
        where TCommand : IRequest<string>
        where TStream : IStreamRequest<string>
    {
        services.AddScoped<IRequestHandler<TCommand, string>, CommandHandler<TCommand>>();
        services.AddScoped<IStreamRequestHandler<TStream, string>, StreamHandler<TStream>>();
    }

    private static async Task<int> DispatchAsync(Func<IEncina, Task> dispatch)
    {
        await using var provider = BuildProvider();
        await using var scope = provider.CreateAsyncScope();
        await dispatch(scope.ServiceProvider.GetRequiredService<IEncina>());
        return ((InMemoryOperationAuditStore)provider.GetRequiredService<IOperationAuditStore>()).Count;
    }

    private static async Task<Either<EncinaError, string>> SendAsync(IRequest<string> request)
    {
        Either<EncinaError, string> result = default;
        await DispatchAsync(async encina => result = await encina.Send(request, RequestContext.Create()));
        return result;
    }

    private static async Task<List<string>> StreamAsync(IStreamRequest<string> request)
    {
        var items = new List<string>();
        await DispatchAsync(async encina =>
        {
            await foreach (var result in encina.Stream(request, RequestContext.Create()))
            {
                result.IfRight(items.Add);
            }
        });
        return items;
    }

    private static string Code(Either<EncinaError, string> result) =>
        result.Match(Right: value => $"Right:{value}", Left: error => error.GetCode().IfNone("left"));

    [Fact]
    public async Task Send_AuthorizeRoles_AnonymousCaller_IsDenied()
        => Code(await SendAsync(new RoleCommand())).ShouldBe(EncinaErrorCodes.AuthorizationUnauthenticated);

    [Fact]
    public async Task Stream_AuthorizeRoles_AnonymousCaller_ProducesNoItem()
        => (await StreamAsync(new RoleStreamRequest())).ShouldBeEmpty();

    [Fact]
    public async Task Send_ResourceAuthorize_AnonymousCaller_IsDenied()
        => Code(await SendAsync(new ResourceCommand())).ShouldBe(EncinaErrorCodes.AuthorizationUnauthenticated);

    [Fact]
    public async Task Stream_ResourceAuthorize_AnonymousCaller_ProducesNoItem()
        => (await StreamAsync(new ResourceStreamRequest())).ShouldBeEmpty();

    [Fact]
    public async Task Send_InvalidRequest_IsRejectedByTheValidator()
        => Code(await SendAsync(new ValidatedCommand(string.Empty))).ShouldContain("validation");

    [Fact]
    public async Task Stream_InvalidRequest_ProducesNoItem()
        => (await StreamAsync(new ValidatedStreamRequest(string.Empty))).ShouldBeEmpty();

    [Fact]
    public async Task Send_WithAuditRegistered_RecordsAnEntry()
        => (await DispatchAsync(async encina => await encina.Send(new PlainCommand(), RequestContext.Create()))).ShouldBe(1);

    [Fact]
    public async Task Stream_WithAuditRegistered_RecordsAnEntry()
        => (await DispatchAsync(async encina =>
        {
            await foreach (var _ in encina.Stream(new PlainStreamRequest(), RequestContext.Create()))
            {
                // Drain the stream: an audit entry, if any, is written by the time it ends.
            }
        })).ShouldBe(1);
}

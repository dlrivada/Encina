using Encina.AspNetCore;
using Encina.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Encina.UnitTests.AspNetCore.RestScenarios;

/// <summary>
/// The 401 and 403 denials of the <c>[Authorize]</c> behavior and of <see cref="IResourceAuthorizer"/>, answered
/// over HTTP (#5885).
/// </summary>
public sealed class AuthorizationRejectionScenarioTests
{
    private const string NeverPolicy = "never";

    [Authorize]
    public sealed record SignedInCommand : ICommand<string>;

    [Authorize(Roles = "admin")]
    public sealed record AdminCommand : ICommand<string>;

    [Authorize(Policy = NeverPolicy)]
    public sealed record PolicyCommand : ICommand<string>;

    public sealed record Document(string Id);

    public sealed class SignedInHandler : IRequestHandler<SignedInCommand, string>
    {
        public Task<Either<EncinaError, string>> Handle(SignedInCommand request, CancellationToken cancellationToken) =>
            Task.FromResult<Either<EncinaError, string>>("ok");
    }

    public sealed class AdminHandler : IRequestHandler<AdminCommand, string>
    {
        public Task<Either<EncinaError, string>> Handle(AdminCommand request, CancellationToken cancellationToken) =>
            Task.FromResult<Either<EncinaError, string>>("ok");
    }

    public sealed class PolicyHandler : IRequestHandler<PolicyCommand, string>
    {
        public Task<Either<EncinaError, string>> Handle(PolicyCommand request, CancellationToken cancellationToken) =>
            Task.FromResult<Either<EncinaError, string>>("ok");
    }

    private static Task<WebApplication> StartAsync() => RestScenarioHost.StartAsync(
        services =>
        {
            services.AddEncinaAuthorization(
                configurePolicies: options => options.AddPolicy(NeverPolicy, policy => policy.RequireAssertion(_ => false)));
            services.AddScoped<IRequestHandler<SignedInCommand, string>, SignedInHandler>();
            services.AddScoped<IRequestHandler<AdminCommand, string>, AdminHandler>();
            services.AddScoped<IRequestHandler<PolicyCommand, string>, PolicyHandler>();
        },
        app =>
        {
            app.MapPost("/signed-in", async (IEncina encina, HttpContext httpContext) =>
                (await encina.Send(new SignedInCommand(), httpContext.RequestAborted)).ToRestResult(httpContext));
            app.MapPost("/admin", async (IEncina encina, HttpContext httpContext) =>
                (await encina.Send(new AdminCommand(), httpContext.RequestAborted)).ToRestResult(httpContext));
            app.MapPost("/policy", async (IEncina encina, HttpContext httpContext) =>
                (await encina.Send(new PolicyCommand(), httpContext.RequestAborted)).ToRestResult(httpContext));
            app.MapPost("/documents", async (IResourceAuthorizer authorizer, HttpContext httpContext) =>
                (await authorizer.AuthorizeAsync(new Document("d-1"), NeverPolicy, httpContext.RequestAborted))
                    .ToRestResult(httpContext));
        });

    [Theory]
    [InlineData("/signed-in")]
    [InlineData("/documents")]
    public async Task AnAnonymousCaller_Answers401WithAChallenge(string path)
    {
        await using var app = await StartAsync();

        var response = await app.PostAsync(path);

        response.Status.ShouldBe(StatusCodes.Status401Unauthorized);
        response.ErrorCode.ShouldBe(EncinaErrorCodes.AuthorizationUnauthenticated);
        response.WwwAuthenticate.ShouldBe("Bearer");
    }

    [Theory]
    [InlineData("/admin", EncinaErrorCodes.AuthorizationForbidden)]
    [InlineData("/policy", EncinaErrorCodes.AuthorizationPolicyFailed)]
    [InlineData("/documents", EncinaErrorCodes.AuthorizationResourceDenied)]
    public async Task AnAuthenticatedCallerWhoIsDenied_Answers403WithoutAChallenge(string path, string expectedCode)
    {
        await using var app = await StartAsync();

        var response = await app.PostAsync(path, headers: (RestScenarioHost.UserHeader, "alice"));

        response.Status.ShouldBe(StatusCodes.Status403Forbidden);
        response.ErrorCode.ShouldBe(expectedCode);
        response.WwwAuthenticate.ShouldBeEmpty();
    }

    [Fact]
    public async Task AnAuthenticatedCallerWithTheRequiredRole_IsLetThrough()
    {
        await using var app = await StartAsync();

        var response = await app.PostAsync(
            "/admin",
            headers: [(RestScenarioHost.UserHeader, "alice"), (RestScenarioHost.RolesHeader, "admin")]);

        response.Status.ShouldBe(StatusCodes.Status200OK);
    }
}

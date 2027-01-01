using System.ComponentModel.DataAnnotations;
using Encina.AspNetCore;
using Encina.AspNetCore.Authorization;
using Encina.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.AspNetCore.Authorization;

/// <summary>
/// #4927 (reproduction of #4897): <c>[Authorize]</c>, <c>[ResourceAuthorize]</c> and validators are request
/// pipeline gates that <c>IEncina.Stream</c> does not run, so the stream is refused with one error and no item.
/// The <c>Send_*</c> cases are controls. Only APIs that exist before the fix are used, so on the parent commit the
/// stream cases fail on an assertion (the handler's secret item is streamed).
/// </summary>
public sealed class StreamRequestGateTests
{
    private const string UngatedStepCode = "encina.stream.ungated_step";

    [Authorize(Roles = "Admin")]
    public sealed record RoleCommand : ICommand<string>;

    [Authorize(Roles = "Admin")]
    public sealed record RoleStreamRequest : IStreamRequest<string>;

    [ResourceAuthorize(AuthorizationConfiguration.RequireAuthenticatedPolicyName)]
    public sealed record ResourceStreamRequest : IStreamRequest<string>;

    public sealed record ValidatedCommand([property: Required] string Name) : ICommand<string>;

    public sealed record ValidatedStreamRequest([property: Required] string Name) : IStreamRequest<string>;

    // Abstract generic bases with closed handlers: assembly scanning of this test project registers closed handlers only
    private abstract class CommandHandler<TCommand> : IRequestHandler<TCommand, string>
        where TCommand : IRequest<string>
    {
        public Task<Either<EncinaError, string>> Handle(TCommand request, CancellationToken cancellationToken)
            => Task.FromResult(Right<EncinaError, string>("secret"));
    }

    private sealed class RoleCommandHandler : CommandHandler<RoleCommand>;

    private sealed class ValidatedCommandHandler : CommandHandler<ValidatedCommand>;

    private sealed class RoleStreamHandler : StreamHandler<RoleStreamRequest>;

    private sealed class ResourceStreamHandler : StreamHandler<ResourceStreamRequest>;

    private sealed class ValidatedStreamHandler : StreamHandler<ValidatedStreamRequest>;

    private abstract class StreamHandler<TRequest> : IStreamRequestHandler<TRequest, string>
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

    // Each test registers only the gate it is about, so a failure of one gate cannot be masked by the other
    private static void Authorization(IServiceCollection services)
    {
        services.AddRouting(); // ASP.NET Core's authorization policy cache needs it under ValidateOnBuild.
        services.AddEncinaAuthorization();
    }

    private static void Validation(IServiceCollection services) => services.AddDataAnnotationsValidation();

    private static ServiceProvider BuildProvider(Action<IServiceCollection> gate)
    {
        var services = new ServiceCollection();
        services.AddEncina();
        gate(services);
        services.AddScoped<IRequestHandler<RoleCommand, string>, RoleCommandHandler>();
        services.AddScoped<IRequestHandler<ValidatedCommand, string>, ValidatedCommandHandler>();
        services.AddScoped<IStreamRequestHandler<RoleStreamRequest, string>, RoleStreamHandler>();
        services.AddScoped<IStreamRequestHandler<ResourceStreamRequest, string>, ResourceStreamHandler>();
        services.AddScoped<IStreamRequestHandler<ValidatedStreamRequest, string>, ValidatedStreamHandler>();
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    private static async Task<Either<EncinaError, string>> SendAsync(Action<IServiceCollection> gate, IRequest<string> request)
    {
        await using var provider = BuildProvider(gate);
        await using var scope = provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IEncina>().Send(request, RequestContext.Create(), TestContext.Current.CancellationToken);
    }

    private static async Task<List<Either<EncinaError, string>>> StreamAsync(Action<IServiceCollection> gate, IStreamRequest<string> request)
    {
        await using var provider = BuildProvider(gate);
        await using var scope = provider.CreateAsyncScope();
        var results = new List<Either<EncinaError, string>>();
        await foreach (var result in scope.ServiceProvider.GetRequiredService<IEncina>().Stream(request, RequestContext.Create(), TestContext.Current.CancellationToken))
        {
            results.Add(result);
        }

        return results;
    }

    private static void ShouldBeRefused(List<Either<EncinaError, string>> results)
    {
        results.ShouldNotContain(r => r.IsRight, "the stream yielded the handler's item");
        var error = results.ShouldHaveSingleItem().Match(Right: _ => default, Left: e => e);
        error.GetCode().IfNone(string.Empty).ShouldBe(UngatedStepCode);
        error.GetCategory().ShouldBe(ErrorCategory.Internal);
    }

    private static string Code(Either<EncinaError, string> result) =>
        result.Match(Right: value => $"Right:{value}", Left: error => error.GetCode().IfNone("left"));

    [Fact]
    public async Task Send_AuthorizeRoles_AnonymousCaller_IsDenied()
        => Code(await SendAsync(Authorization, new RoleCommand())).ShouldBe(EncinaErrorCodes.AuthorizationUnauthenticated);

    [Fact]
    public async Task Stream_AuthorizeRoles_AnonymousCaller_IsRefusedWithoutItems()
        => ShouldBeRefused(await StreamAsync(Authorization, new RoleStreamRequest()));

    [Fact]
    public async Task Stream_ResourceAuthorize_AnonymousCaller_IsRefusedWithoutItems()
        => ShouldBeRefused(await StreamAsync(Authorization, new ResourceStreamRequest()));

    [Fact]
    public async Task Send_InvalidRequest_IsRejectedByTheValidator()
        => Code(await SendAsync(Validation, new ValidatedCommand(string.Empty))).ShouldContain("validation");

    [Fact]
    public async Task Stream_InvalidRequest_IsRefusedWithoutItems()
        => ShouldBeRefused(await StreamAsync(Validation, new ValidatedStreamRequest(string.Empty)));
}

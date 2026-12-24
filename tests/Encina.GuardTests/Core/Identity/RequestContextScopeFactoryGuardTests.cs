using System.Security.Claims;
using Encina.Testing.Identity;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using static LanguageExt.Prelude;

namespace Encina.GuardTests.Core.Identity;

/// <summary>
/// Guard clauses of the scope API, the service identity catalog and their registration.
/// </summary>
public sealed class RequestContextScopeFactoryGuardTests
{
    private static readonly IOptions<RequestIdentityOptions> IdentityOptions = Options.Create(new RequestIdentityOptions());

    private static readonly Func<IRequestContext, CancellationToken, Task<Either<EncinaError, int>>> Work =
        (_, _) => Task.FromResult(Right<EncinaError, int>(1));

    private static readonly Func<IRequestContext, CancellationToken, Task> PlainWork = (_, _) => Task.CompletedTask;

    private static readonly PersistedRequestIdentity Persisted = new(IdentityKind.Anonymous, null, null, "corr", null);

    private static RequestContextScopeFactory CreateFactory()
    {
        var catalog = new ServiceIdentityCatalog(Options.Create(new ServiceIdentityCatalogOptions()));
        return new RequestContextScopeFactory(
            new RequestContextAccessor(), catalog, new ClaimsRequestIdentityFactory(IdentityOptions), IdentityOptions, TimeProvider.System);
    }

    [Fact]
    public void Constructor_NullArguments_Throw()
    {
        var accessor = new RequestContextAccessor();
        var catalog = new ServiceIdentityCatalog(Options.Create(new ServiceIdentityCatalogOptions()));
        var identityFactory = new ClaimsRequestIdentityFactory(IdentityOptions);

        Should.Throw<ArgumentNullException>(() => new RequestContextScopeFactory(null!, catalog, identityFactory, IdentityOptions, TimeProvider.System));
        Should.Throw<ArgumentNullException>(() => new RequestContextScopeFactory(accessor, null!, identityFactory, IdentityOptions, TimeProvider.System));
        Should.Throw<ArgumentNullException>(() => new RequestContextScopeFactory(accessor, catalog, null!, IdentityOptions, TimeProvider.System));
        Should.Throw<ArgumentNullException>(() => new RequestContextScopeFactory(accessor, catalog, identityFactory, null!, TimeProvider.System));
        Should.Throw<ArgumentNullException>(() => new RequestContextScopeFactory(accessor, catalog, identityFactory, IdentityOptions, null!));
    }

    [Fact]
    public async Task Members_NullArguments_Throw()
    {
        var factory = CreateFactory();

        (await Should.ThrowAsync<ArgumentNullException>(() => factory.RunAsServiceAsync(null!, Work))).ParamName.ShouldBe("serviceId");
        (await Should.ThrowAsync<ArgumentNullException>(() => factory.RunAsServiceAsync<int>("job", null!))).ParamName.ShouldBe("work");
        (await Should.ThrowAsync<ArgumentNullException>(() => factory.RunAsBuiltInAsync(null!, Work))).ParamName.ShouldBe("builtInName");
        (await Should.ThrowAsync<ArgumentNullException>(() => factory.RunAsBuiltInAsync<int>("encina.x", null!))).ParamName.ShouldBe("work");
        (await Should.ThrowAsync<ArgumentNullException>(() => factory.RunAsPrincipalAsync(null!, Work))).ParamName.ShouldBe("principal");
        (await Should.ThrowAsync<ArgumentNullException>(() => factory.RunAsPrincipalAsync<int>(new ClaimsPrincipal(), null!))).ParamName.ShouldBe("work");
        (await Should.ThrowAsync<ArgumentNullException>(() => factory.RunInboundAsync(null!, Work))).ParamName.ShouldBe("request");
        (await Should.ThrowAsync<ArgumentNullException>(() => factory.RunInboundAsync<int>(new InboundRequestInfo(null), null!))).ParamName.ShouldBe("work");
        (await Should.ThrowAsync<ArgumentNullException>(() => factory.RunHostInboundAsync(null!, Work))).ParamName.ShouldBe("request");
    }

    [Fact]
    public async Task RunInboundAsync_UnauthenticatedRequestWithHeaderAndAgreeingClaim_NeverThrows_AndTheHeaderIsNotATenant()
    {
        var factory = CreateFactory();
        var withHeader = new InboundRequestInfo(null, TenantHeaderValue: "header-tenant");
        var conflicting = new InboundRequestInfo(
            new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "u"), new Claim("tenant_id", "a")], "guard")),
            TenantHeaderValue: "b");

        var ignored = await factory.RunInboundAsync(withHeader, (context, _) => Task.FromResult(Right<EncinaError, string>(context.TenantId ?? "none")));
        var refused = await factory.RunInboundAsync(conflicting, Work);

        ignored.ShouldBeSuccess().ShouldBe("none");
        refused.IsLeft.ShouldBeTrue();
    }

    [Fact]
    public void Extensions_NullArguments_Throw()
    {
        IRequestContextScopeFactory factory = CreateFactory();

        Should.Throw<ArgumentNullException>(() => RequestContextScopeFactoryExtensions.RunAsServiceAsync(null!, "job", PlainWork)).ParamName.ShouldBe("factory");
        Should.Throw<ArgumentNullException>(() => RequestContextScopeFactoryExtensions.RunAsPrincipalAsync(null!, new ClaimsPrincipal(), PlainWork)).ParamName.ShouldBe("factory");
        Should.Throw<ArgumentNullException>(() => RequestContextScopeFactoryExtensions.RunInboundAsync(null!, new InboundRequestInfo(null), PlainWork)).ParamName.ShouldBe("factory");
        Should.Throw<ArgumentNullException>(() => RequestContextScopeFactoryExtensions.RunRestoredAsync(null!, Persisted, PersistedIdentitySource.Internal, PlainWork)).ParamName.ShouldBe("factory");
        Should.Throw<ArgumentNullException>(() => factory.RunAsServiceAsync("job", (Func<IRequestContext, CancellationToken, Task>)null!)).ParamName.ShouldBe("work");
    }

    [Fact]
    public void CatalogBuilderAndValidators_NullArguments_Throw()
    {
        Should.Throw<ArgumentNullException>(() => new ServiceIdentityCatalog(null!));
        Should.Throw<ArgumentNullException>(() => new ServiceIdentityCatalogOptionsValidator(null!));
        Should.Throw<ArgumentNullException>(() => new ServiceIdentityCatalogOptionsValidator(IdentityOptions).Validate(null, null!));
        Should.Throw<ArgumentNullException>(() => new RequestContextAccessorRequirementValidator(null!));
        Should.Throw<ArgumentNullException>(() => new ServiceIdentityCatalogOptions().Declare(null!));
        Should.Throw<ArgumentNullException>(() => new ServiceIdentityBuilder().WithPermissions(null!)).ParamName.ShouldBe("permissions");
        Should.Throw<ArgumentNullException>(() => new ServiceIdentityBuilder().WithClaim(null!, "v")).ParamName.ShouldBe("type");
        Should.Throw<ArgumentNullException>(() => RequestIdentity.ForService(null!)).ParamName.ShouldBe("definition");
        Should.Throw<ArgumentNullException>(() => new IdentityIssuer().Bind(null!)).ParamName.ShouldBe("holder");
        Should.Throw<ArgumentNullException>(() => InboundRequestInfo.ForCircuit(null, null!)).ParamName.ShouldBe("correlationId");
    }

    [Fact]
    public void Registration_NullArguments_Throw()
    {
        // The configure delegate runs before Declare reaches the next call that would reject a null collection
        // (AddEncinaRequestIdentity), so a missing own check surfaces as an InvalidOperationException here.
        Should.Throw<ArgumentNullException>(() => ((IServiceCollection)null!).AddEncinaServiceIdentity(
            "job", _ => throw new InvalidOperationException("Reached with a null service collection."))).ParamName.ShouldBe("services");
        Should.Throw<ArgumentException>(() => new ServiceCollection().AddEncinaServiceIdentity(null!));
        Should.Throw<ArgumentNullException>(() => ((IServiceCollection)null!).AddBuiltInServiceIdentity(
            "encina.x", _ => throw new InvalidOperationException("Reached with a null service collection."))).ParamName.ShouldBe("services");
    }

    [Fact]
    public void TestIdentityBuilders_NullArguments_Throw()
    {
        Should.Throw<ArgumentNullException>(() => TestIdentity.Principal(null!));
        Should.Throw<ArgumentException>(() => TestIdentity.Service(null!));
    }
}

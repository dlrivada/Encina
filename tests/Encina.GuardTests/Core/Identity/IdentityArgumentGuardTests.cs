using System.Security.Claims;
using Encina.Testing.Identity;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using static LanguageExt.Prelude;

namespace Encina.GuardTests.Core.Identity;

/// <summary>
/// Argument checks of the identity model, scope factory, builder, catalog and registration, asserting
/// the exception type and the parameter name each check reports (#5327).
/// </summary>
public sealed class IdentityArgumentGuardTests
{
    private static readonly DateTimeOffset Stamp = new(2026, 10, 5, 0, 0, 0, TimeSpan.Zero);

    private static readonly IOptions<RequestIdentityOptions> IdentityOptions = Options.Create(new RequestIdentityOptions());

    private static readonly Func<IRequestContext, CancellationToken, Task<Either<EncinaError, int>>> Work =
        (_, _) => Task.FromResult(Right<EncinaError, int>(1));

    private static readonly Func<IRequestContext, CancellationToken, Task> PlainWork = (_, _) => Task.CompletedTask;

    private static RequestContextScopeFactory CreateFactory() =>
        new(
            new RequestContextAccessor(),
            new ServiceIdentityCatalog(Options.Create(new ServiceIdentityCatalogOptions())),
            new ClaimsRequestIdentityFactory(IdentityOptions),
            IdentityOptions,
            TimeProvider.System);

    // -- RequestContext and accessor --------------------------------------------------------------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void CreateAnonymousAt_BlankCorrelationId_Throws(string? correlationId)
    {
        var ex = Should.Throw<ArgumentException>(() => RequestContext.CreateAnonymousAt(Stamp, correlationId!));

        ex.ParamName.ShouldBe("correlationId");
    }

    [Fact]
    public void CreateAt_NullIdentity_ThrowsWithParamName()
    {
        var ex = Should.Throw<ArgumentNullException>(() => RequestContext.CreateAt(Stamp, "corr-1", null!));

        ex.ParamName.ShouldBe("identity");
    }

    [Fact]
    public void WithIdentity_NullIdentity_ThrowsWithParamName()
    {
        var context = (RequestContext)RequestContext.CreateAnonymousAt(Stamp, "corr-1");

        var ex = Should.Throw<ArgumentNullException>(() => context.WithIdentity(null!));

        ex.ParamName.ShouldBe("identity");
    }

    [Fact]
    public void CopyOf_NullSource_ThrowsWithParamName()
    {
        var ex = Should.Throw<ArgumentNullException>(() => RequestContext.CopyOf(null!));

        ex.ParamName.ShouldBe("source");
    }

    [Fact]
    public void AccessorPush_NullContext_ThrowsWithParamName()
    {
        var ex = Should.Throw<ArgumentNullException>(() => RequestContextAccessor.Push(null!));

        ex.ParamName.ShouldBe("context");
    }

    [Fact]
    public void AccessorEnd_NullHolder_ThrowsWithParamName()
    {
        var ex = Should.Throw<ArgumentNullException>(() => RequestContextAccessor.End(null!));

        ex.ParamName.ShouldBe("holder");
    }

    // -- RequestIdentity --------------------------------------------------------------------------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void HasClaim_BlankType_Throws(string? type)
    {
        var ex = Should.Throw<ArgumentException>(() => RequestIdentity.Anonymous.HasClaim(type!));

        ex.ParamName.ShouldBe("type");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void ToPersisted_BlankCorrelationId_Throws(string? correlationId)
    {
        var ex = Should.Throw<ArgumentException>(() => RequestIdentity.Anonymous.ToPersisted(null, correlationId!, null));

        ex.ParamName.ShouldBe("correlationId");
    }

    [Fact]
    public void ForService_NullDefinition_ThrowsWithParamName()
    {
        var ex = Should.Throw<ArgumentNullException>(() => RequestIdentity.ForService(null!));

        ex.ParamName.ShouldBe("definition");
    }

    [Theory]
    [InlineData(" ")]
    [InlineData("")]
    public void ForService_BlankClaimTypes_Throw(string claimType)
    {
        var definition = new ServiceIdentityBuilder().Build("job", false);

        Should.Throw<ArgumentException>(() => RequestIdentity.ForService(definition, roleClaimType: claimType))
            .ParamName.ShouldBe("roleClaimType");
        Should.Throw<ArgumentException>(() => RequestIdentity.ForService(definition, permissionClaimType: claimType))
            .ParamName.ShouldBe("permissionClaimType");
    }

    [Fact]
    public void IdentityIssuerBind_NullHolder_ThrowsWithParamName()
    {
        var ex = Should.Throw<ArgumentNullException>(() => new IdentityIssuer().Bind(null!));

        ex.ParamName.ShouldBe("holder");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void ForCircuit_BlankCorrelationId_Throws(string correlationId)
    {
        var ex = Should.Throw<ArgumentException>(() => InboundRequestInfo.ForCircuit(null, correlationId));

        ex.ParamName.ShouldBe("correlationId");
    }

    [Fact]
    public void ForCircuit_ACorrelationId_IsCarried() =>
        InboundRequestInfo.ForCircuit(null, "circuit-1").CorrelationId.ShouldBe("circuit-1");

    // -- Builder and catalog ----------------------------------------------------------------------

    [Fact]
    public void BuilderWithRoles_BlankOrNullEntries_Throw()
    {
        var builder = new ServiceIdentityBuilder();

        Should.Throw<ArgumentException>(() => builder.WithRoles(" ")).ParamName.ShouldBe("roles");
        Should.Throw<ArgumentNullException>(() => builder.WithRoles(null!)).ParamName.ShouldBe("roles");
    }

    [Fact]
    public void BuilderWithPermissions_BlankEntry_Throws()
    {
        var builder = new ServiceIdentityBuilder();

        Should.Throw<ArgumentException>(() => builder.WithPermissions("")).ParamName.ShouldBe("permissions");
    }

    [Fact]
    public void BuilderWithClaim_BlankTypeOrValue_Throws()
    {
        var builder = new ServiceIdentityBuilder();

        Should.Throw<ArgumentException>(() => builder.WithClaim(" ", "v")).ParamName.ShouldBe("type");
        Should.Throw<ArgumentException>(() => builder.WithClaim("t", " ")).ParamName.ShouldBe("value");
    }

    [Fact]
    public void BuilderWithValidEntries_Succeeds() =>
        new ServiceIdentityBuilder().WithRoles("r").WithPermissions("p").WithClaim("t", "v").ShouldNotBeNull();

    [Fact]
    public void CatalogTryGet_NullName_ThrowsWithParamName()
    {
        var catalog = new ServiceIdentityCatalog(Options.Create(new ServiceIdentityCatalogOptions()));

        var ex = Should.Throw<ArgumentNullException>(() => catalog.TryGet(null!, out _));

        ex.ParamName.ShouldBe("name");
    }

    // -- Factories, validators and registration ---------------------------------------------------

    [Fact]
    public void ClaimsRequestIdentityFactory_NullOptions_ThrowsWithParamName()
    {
        var ex = Should.Throw<ArgumentNullException>(() => new ClaimsRequestIdentityFactory(null!));

        ex.ParamName.ShouldBe("options");
    }

    [Fact]
    public void RequestIdentityOptionsValidator_NullOptions_ThrowsWithParamName()
    {
        var ex = Should.Throw<ArgumentNullException>(() => new RequestIdentityOptionsValidator().Validate(null, null!));

        ex.ParamName.ShouldBe("options");
    }

    [Fact]
    public void AddEncinaRequestIdentity_NullServices_ThrowsWithParamName()
    {
        var ex = Should.Throw<ArgumentNullException>(() => RequestIdentityServiceCollectionExtensions.AddEncinaRequestIdentity(null!));

        ex.ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddEncinaRequestIdentity_AServiceCollection_ReturnsIt()
    {
        var services = new ServiceCollection();

        RequestIdentityServiceCollectionExtensions.AddEncinaRequestIdentity(services).ShouldBeSameAs(services);
    }

    // -- Scope factory ----------------------------------------------------------------------------

    [Fact]
    public async Task ScopeFactoryMembers_NullArguments_ThrowWithParamName()
    {
        var factory = CreateFactory();

        (await Should.ThrowAsync<ArgumentNullException>(() => factory.RunAsServiceAsync<int>(null!, Work))).ParamName.ShouldBe("serviceId");
        (await Should.ThrowAsync<ArgumentNullException>(() => factory.RunAsServiceAsync<int>("x", null!))).ParamName.ShouldBe("work");
        (await Should.ThrowAsync<ArgumentNullException>(() => factory.RunAsPrincipalAsync<int>(null!, Work))).ParamName.ShouldBe("principal");
        (await Should.ThrowAsync<ArgumentNullException>(() => factory.RunInboundAsync<int>(null!, Work))).ParamName.ShouldBe("request");
        (await Should.ThrowAsync<ArgumentNullException>(() => factory.RunAsBuiltInAsync<int>(null!, Work))).ParamName.ShouldBe("builtInName");
        (await Should.ThrowAsync<ArgumentNullException>(() => factory.RunRestoredAsync<int>(null!, PersistedIdentitySource.Internal, Work))).ParamName.ShouldBe("persisted");
    }

    [Fact]
    public async Task RunAnonymousMarkerAsync_UndefinedMarker_ThrowsWithParamName()
    {
        var factory = CreateFactory();

        var ex = await Should.ThrowAsync<ArgumentOutOfRangeException>(
            () => factory.RunAnonymousMarkerAsync((AnonymousMarker)99, _ => Task.CompletedTask));

        ex.ParamName.ShouldBe("marker");
    }

    [Fact]
    public async Task RunAsServiceAsync_ADeclaredService_RunsTheWork()
    {
        var services = new ServiceCollection();
        services.AddEncina();
        services.AddEncinaServiceIdentity("job");
        await using var provider = services.BuildServiceProvider();
        var factory = provider.GetRequiredService<IRequestContextScopeFactory>();

        var result = await factory.RunAsServiceAsync("job", Work);

        result.ShouldBeSuccess().ShouldBe(1);
    }

    [Fact]
    public void ScopeFactoryExtensions_NullArguments_ThrowWithParamName()
    {
        IRequestContextScopeFactory factory = CreateFactory();

        Should.Throw<ArgumentNullException>(() => RequestContextScopeFactoryExtensions.RunAsServiceAsync(null!, "x", PlainWork))
            .ParamName.ShouldBe("factory");
        Should.Throw<ArgumentNullException>(() => factory.RunAsServiceAsync("x", (Func<IRequestContext, CancellationToken, Task>)null!))
            .ParamName.ShouldBe("work");
    }

    [Fact]
    public void ScopeFactoryExtensions_NullFactory_ThrowsForEveryOverload()
    {
        Should.Throw<ArgumentNullException>(() => RequestContextScopeFactoryExtensions.RunAsPrincipalAsync(null!, new ClaimsPrincipal(), PlainWork))
            .ParamName.ShouldBe("factory");
        Should.Throw<ArgumentNullException>(() => RequestContextScopeFactoryExtensions.RunInboundAsync(null!, new InboundRequestInfo(null), PlainWork))
            .ParamName.ShouldBe("factory");
    }
}

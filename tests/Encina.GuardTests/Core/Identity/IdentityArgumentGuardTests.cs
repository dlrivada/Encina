using Encina.Testing.Identity;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using static LanguageExt.Prelude;

namespace Encina.GuardTests.Core.Identity;

/// <summary>
/// Argument checks of the identity model, builder, catalog and scope factory that the other identity
/// guard files do not assert: blank values, the anonymous marker range and the success paths (#5327).
/// </summary>
public sealed class IdentityArgumentGuardTests
{
    private static readonly DateTimeOffset Stamp = new(2026, 10, 5, 0, 0, 0, TimeSpan.Zero);

    private static readonly IOptions<RequestIdentityOptions> IdentityOptions = Options.Create(new RequestIdentityOptions());

    private static readonly Func<IRequestContext, CancellationToken, Task<Either<EncinaError, int>>> Work =
        (_, _) => Task.FromResult(Right<EncinaError, int>(1));

    // -- Blank values -----------------------------------------------------------------------------

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void CreateAnonymousAt_BlankCorrelationId_Throws(string correlationId)
    {
        var ex = Should.Throw<ArgumentException>(() => RequestContext.CreateAnonymousAt(Stamp, correlationId));

        ex.ParamName.ShouldBe("correlationId");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void HasClaim_BlankType_Throws(string type)
    {
        var ex = Should.Throw<ArgumentException>(() => RequestIdentity.Anonymous.HasClaim(type));

        ex.ParamName.ShouldBe("type");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void ToPersisted_BlankCorrelationId_Throws(string correlationId)
    {
        var ex = Should.Throw<ArgumentException>(() => RequestIdentity.Anonymous.ToPersisted(null, correlationId, null));

        ex.ParamName.ShouldBe("correlationId");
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

    // -- Registration and scope factory -----------------------------------------------------------

    [Fact]
    public void AddEncinaRequestIdentity_AServiceCollection_ReturnsIt()
    {
        var services = new ServiceCollection();

        RequestIdentityServiceCollectionExtensions.AddEncinaRequestIdentity(services).ShouldBeSameAs(services);
    }

    [Fact]
    public async Task RunAnonymousMarkerAsync_UndefinedMarker_ThrowsWithParamName()
    {
        var factory = new RequestContextScopeFactory(
            new RequestContextAccessor(),
            new ServiceIdentityCatalog(Options.Create(new ServiceIdentityCatalogOptions())),
            new ClaimsRequestIdentityFactory(IdentityOptions),
            IdentityOptions,
            TimeProvider.System);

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
}

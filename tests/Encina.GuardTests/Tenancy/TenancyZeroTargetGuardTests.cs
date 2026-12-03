using Encina.Tenancy;
using Encina.Tenancy.AspNetCore;

using Microsoft.Extensions.Options;

using NSubstitute;

namespace Encina.GuardTests.Tenancy;

/// <summary>
/// Guard tests for <see cref="TenantConnectionFactoryBase{TConnection}"/>: the constructor's null checks and the
/// resolution of a null tenant argument (#4609).
/// </summary>
public sealed class TenantConnectionFactoryBaseGuardTests
{
    private readonly ITenantProvider _tenantProvider = Substitute.For<ITenantProvider>();
    private readonly ITenantStore _tenantStore = Substitute.For<ITenantStore>();

    [Fact]
    public void Constructor_NullTenantProvider_ThrowsArgumentNullException()
    {
        var act = () => new GuardFactory(null!, _tenantStore, Connection(), Tenancy(requireTenant: true));

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("tenantProvider");
    }

    [Fact]
    public void Constructor_NullTenantStore_ThrowsArgumentNullException()
    {
        var act = () => new GuardFactory(_tenantProvider, null!, Connection(), Tenancy(requireTenant: true));

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("tenantStore");
    }

    [Fact]
    public void Constructor_NullConnectionOptions_ThrowsArgumentNullException()
    {
        var act = () => new GuardFactory(_tenantProvider, _tenantStore, null!, Tenancy(requireTenant: true));

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("options");
    }

    [Fact]
    public void Constructor_NullTenancyOptions_ThrowsArgumentNullException()
    {
        var act = () => new GuardFactory(_tenantProvider, _tenantStore, Connection(), null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("tenancyOptions");
    }

    [Fact]
    public async Task GetConnectionStringAsync_NullTenantIdAndNoCurrentTenant_RequireTenantFailsClosed()
    {
        _tenantProvider.GetCurrentTenantId().Returns((string?)null);
        var sut = new GuardFactory(_tenantProvider, _tenantStore, Connection(), Tenancy(requireTenant: true));

        var result = await sut.GetConnectionStringAsync(tenantId: null);

        result.IsLeft.ShouldBeTrue();
        result.LeftToSeq().Single().GetCode().ShouldBe(LanguageExt.Prelude.Some(TenancyErrors.TenantRequiredCode));
        await _tenantStore.DidNotReceive().GetTenantAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetConnectionStringAsync_NullTenantIdFallsBackToCurrentTenant()
    {
        _tenantProvider.GetCurrentTenantId().Returns("acme");
        _tenantStore.GetTenantAsync("acme", Arg.Any<CancellationToken>())
            .Returns(new TenantInfo("acme", "Acme", TenantIsolationStrategy.DatabasePerTenant, "Server=acme;"));
        var sut = new GuardFactory(_tenantProvider, _tenantStore, Connection(), Tenancy(requireTenant: true));

        var result = await sut.GetConnectionStringAsync(tenantId: null);

        result.IsRight.ShouldBeTrue();
        result.RightToSeq().Single().ShouldBe("Server=acme;");
    }

    private static IOptions<TenantConnectionOptions> Connection() =>
        Options.Create(new TenantConnectionOptions { DefaultConnectionString = "Server=default;" });

    private static IOptions<TenancyOptions> Tenancy(bool requireTenant) =>
        Options.Create(new TenancyOptions { RequireTenant = requireTenant });

    private sealed class GuardFactory(
        ITenantProvider tenantProvider,
        ITenantStore tenantStore,
        IOptions<TenantConnectionOptions> options,
        IOptions<TenancyOptions> tenancyOptions)
        : TenantConnectionFactoryBase<GuardConnection>(tenantProvider, tenantStore, options, tenancyOptions)
    {
        protected override ValueTask<GuardConnection> CreateConnectionCoreAsync(
            string connectionString,
            CancellationToken cancellationToken) =>
            ValueTask.FromResult(new GuardConnection());
    }

    private sealed class GuardConnection : IDisposable
    {
        public void Dispose()
        {
        }
    }
}

/// <summary>
/// Guard tests for <see cref="TenantResolution"/>, the value type that carries a possibly absent tenant (#4609).
/// </summary>
public sealed class TenantResolutionGuardTests
{
    [Fact]
    public void Constructor_NullTenantId_IsAcceptedAndMeansNoTenant()
    {
        var sut = new TenantResolution(null, null, null);

        sut.TenantId.ShouldBeNull();
        sut.IsMismatch.ShouldBeFalse();
        sut.ShouldBe(TenantResolution.None);
    }

    [Fact]
    public void Constructor_TenantIdWithoutConflict_IsNotAMismatch()
    {
        var sut = new TenantResolution("acme", "ClaimTenantResolver", null);

        sut.TenantId.ShouldBe("acme");
        sut.AuthoritativeResolver.ShouldBe("ClaimTenantResolver");
        sut.IsMismatch.ShouldBeFalse();
    }

    [Fact]
    public void Constructor_WithConflictingResolver_IsAMismatchWithoutATenant()
    {
        var sut = new TenantResolution(null, "ClaimTenantResolver", "HeaderTenantResolver");

        sut.IsMismatch.ShouldBeTrue();
        sut.TenantId.ShouldBeNull();
        sut.ConflictingResolver.ShouldBe("HeaderTenantResolver");
    }
}

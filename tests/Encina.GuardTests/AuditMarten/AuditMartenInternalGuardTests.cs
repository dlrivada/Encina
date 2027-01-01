#pragma warning disable CA2012 // NSubstitute ValueTask stubbing pattern

using Encina.Audit.Marten;
using Encina.Audit.Marten.Crypto;
using Encina.Audit.Marten.Health;
using Encina.Audit.Marten.Projections;
using Encina.Audit.Marten.Resolution;

using Marten;

using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;

namespace Encina.GuardTests.AuditMarten;

/// <summary>
/// Guard tests for the internal Marten audit helpers (#4607): the options validator, the projection error policy
/// startup guard and the resolution id factory reject null arguments and accept the valid inputs.
/// </summary>
[Trait("Category", "Guard")]
public sealed class AuditMartenInternalGuardTests
{
    private static readonly HealthCheckContext HealthContext = new();

    [Fact]
    public void HealthCheck_NullServiceProvider_Throws()
        => Should.Throw<ArgumentNullException>(() => new MartenOperationAuditHealthCheck(null!))
            .ParamName.ShouldBe("serviceProvider");

    [Fact]
    public async Task HealthCheck_NoKeyProvider_ReturnsUnhealthy()
    {
        var sut = new MartenOperationAuditHealthCheck(new ServiceCollection().BuildServiceProvider());

        (await sut.CheckHealthAsync(HealthContext)).Status.ShouldBe(HealthStatus.Unhealthy);
    }

    [Fact]
    public async Task HealthCheck_KeyProviderWithoutKeys_ReturnsDegraded()
    {
        var sut = HealthCheckWith(provider =>
            provider.GetActiveKeysAsync(Arg.Any<CancellationToken>())
                .Returns(ValueTask.FromResult(
                    LanguageExt.Prelude.Right<EncinaError, IReadOnlyList<TemporalKeyInfo>>([]))));

        (await sut.CheckHealthAsync(HealthContext)).Status.ShouldBe(HealthStatus.Degraded);
    }

    [Fact]
    public async Task HealthCheck_KeyProviderReturnsLeft_ReturnsDegradedWithTheErrorCode()
    {
        var sut = HealthCheckWith(provider =>
            provider.GetActiveKeysAsync(Arg.Any<CancellationToken>())
                .Returns(ValueTask.FromResult<Either<EncinaError, IReadOnlyList<TemporalKeyInfo>>>(
                    EncinaErrors.Create("test.failed", "internal detail"))));

        var result = await sut.CheckHealthAsync(HealthContext);

        result.Status.ShouldBe(HealthStatus.Degraded);
        result.Data["error"].ShouldBe("test.failed");
    }

    [Fact]
    public async Task HealthCheck_KeyProviderThrows_ReturnsUnhealthyWithoutTheMessage()
    {
        var sut = HealthCheckWith(provider =>
            provider.GetActiveKeysAsync(Arg.Any<CancellationToken>())
                .Returns<ValueTask<Either<EncinaError, IReadOnlyList<TemporalKeyInfo>>>>(
                    _ => throw new InvalidOperationException("secret detail")));

        var result = await sut.CheckHealthAsync(HealthContext);

        result.Status.ShouldBe(HealthStatus.Unhealthy);
        result.Description!.ShouldNotContain("secret detail");
    }

    [Fact]
    public async Task HealthCheck_CancelledToken_ThrowsOperationCanceledException()
    {
        var sut = HealthCheckWith(provider =>
            provider.GetActiveKeysAsync(Arg.Any<CancellationToken>())
                .Returns<ValueTask<Either<EncinaError, IReadOnlyList<TemporalKeyInfo>>>>(
                    _ => throw new OperationCanceledException()));
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(() => sut.CheckHealthAsync(HealthContext, cts.Token));
    }

    private static MartenOperationAuditHealthCheck HealthCheckWith(Action<ITemporalKeyProvider> configure)
    {
        var provider = Substitute.For<ITemporalKeyProvider>();
        configure(provider);
        return new MartenOperationAuditHealthCheck(new ServiceCollection().AddSingleton(provider).BuildServiceProvider());
    }

    [Fact]
    public void OptionsValidator_NullOptions_Throws()
    {
        var sut = new MartenOperationAuditOptionsValidator();

        Should.Throw<ArgumentNullException>(() => sut.Validate("name", null!))
            .ParamName.ShouldBe("options");
    }

    [Fact]
    public void OptionsValidator_NullName_ValidatesTheOptions()
    {
        var sut = new MartenOperationAuditOptionsValidator();

        sut.Validate(null, new MartenOperationAuditOptions()).Succeeded.ShouldBeTrue();
        sut.Validate(null, new MartenOperationAuditOptions { RetentionPolicyId = " " }).Failed.ShouldBeTrue();
    }

    [Theory]
    [InlineData(int.MinValue)]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(1194)]
    public void OptionsValidator_AutoPurgeIntervalOutOfRange_Fails(int hours)
    {
        var result = new MartenOperationAuditOptionsValidator()
            .Validate(null, new MartenOperationAuditOptions { EnableAutoPurge = true, PurgeIntervalHours = hours });

        result.Failures.ShouldBe([MartenOperationAuditOptionsValidator.PurgeIntervalOutOfRangeMessage]);
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(true, 1193)]
    [InlineData(false, 0)]
    public void OptionsValidator_AcceptedOrUnusedPurgeInterval_Succeeds(bool autoPurge, int hours)
    {
        var options = new MartenOperationAuditOptions { EnableAutoPurge = autoPurge, PurgeIntervalHours = hours };

        new MartenOperationAuditOptionsValidator().Validate(null, options).Succeeded.ShouldBeTrue();
    }

    [Fact]
    public void StartupGuard_NullStore_Throws()
    {
        Should.Throw<ArgumentNullException>(() => new AuditProjectionErrorPolicyStartupGuard(
                null!, Options.Create(new MartenOperationAuditOptions()), NullLogger<AuditProjectionErrorPolicyStartupGuard>.Instance))
            .ParamName.ShouldBe("store");
    }

    [Fact]
    public void StartupGuard_NullOptions_Throws()
    {
        Should.Throw<ArgumentNullException>(() => new AuditProjectionErrorPolicyStartupGuard(
                Substitute.For<IDocumentStore>(), null!, NullLogger<AuditProjectionErrorPolicyStartupGuard>.Instance))
            .ParamName.ShouldBe("options");
    }

    [Fact]
    public void StartupGuard_NullLogger_Throws()
    {
        Should.Throw<ArgumentNullException>(() => new AuditProjectionErrorPolicyStartupGuard(
                Substitute.For<IDocumentStore>(), Options.Create(new MartenOperationAuditOptions()), null!))
            .ParamName.ShouldBe("logger");
    }

    [Fact]
    public void StartupGuard_SkippingFlags_NullOptions_Throws()
    {
        Should.Throw<ArgumentNullException>(() => AuditProjectionErrorPolicyStartupGuard.SkippingFlags(null!))
            .ParamName.ShouldBe("options");
    }

    [Fact]
    public async Task StartupGuard_ValidArguments_RunsEveryLifecycleStepWhenNoFlagSkipsErrors()
    {
        var storeOptions = new StoreOptions();
        storeOptions.Projections.Errors.SkipApplyErrors = false;
        storeOptions.Projections.Errors.SkipSerializationErrors = false;
        storeOptions.Projections.RebuildErrors.SkipApplyErrors = false;
        storeOptions.Projections.RebuildErrors.SkipSerializationErrors = false;
        var store = Substitute.For<IDocumentStore>();
        store.Options.Returns(storeOptions);
        var sut = new AuditProjectionErrorPolicyStartupGuard(
            store, Options.Create(new MartenOperationAuditOptions()), NullLogger<AuditProjectionErrorPolicyStartupGuard>.Instance);

        await sut.StartingAsync(CancellationToken.None);
        await sut.StartAsync(CancellationToken.None);
        await sut.StartedAsync(CancellationToken.None);
        await sut.StoppingAsync(CancellationToken.None);
        await sut.StopAsync(CancellationToken.None);
        await sut.StoppedAsync(CancellationToken.None);
    }

    [Fact]
    public void ResolutionIds_NullTimeProvider_Throws()
    {
        Should.Throw<ArgumentNullException>(() => AuditResolutionIds.NewId(null!))
            .ParamName.ShouldBe("timeProvider");
    }

    [Fact]
    public void ResolutionIds_ValidTimeProvider_CreatesAVersion7Id()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 3, 15, 12, 0, 0, TimeSpan.Zero));

        var id = AuditResolutionIds.NewId(clock);

        id.Version.ShouldBe(7);
        AuditResolutionIds.IsValid(AuditResolutionTrail.Operation, AuditResolutionField.All).ShouldBeTrue();
        AuditResolutionIds.IsValid(AuditResolutionTrail.Read, AuditResolutionField.RequestPayload).ShouldBeFalse();
    }
}

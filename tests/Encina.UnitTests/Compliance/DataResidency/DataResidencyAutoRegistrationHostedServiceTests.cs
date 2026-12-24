using Encina.Compliance.DataResidency;
using Encina.Compliance.DataResidency.Abstractions;
using Encina.Compliance.DataResidency.Attributes;
using Encina.Compliance.DataResidency.Model;
using Encina.Compliance.DataResidency.ReadModels;

using LanguageExt;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using Shouldly;

using static LanguageExt.Prelude;

namespace Encina.UnitTests.Compliance.DataResidency;

/// <summary>
/// Unit tests for <see cref="DataResidencyAutoRegistrationHostedService"/> verifying
/// attribute scanning and fluent policy creation at startup.
/// </summary>
public class DataResidencyAutoRegistrationHostedServiceTests
{
    [Fact]
    public async Task StartAsync_NoAssembliesAndNoFluentPolicies_ShouldSkip()
    {
        // Arrange
        var descriptor = new DataResidencyAutoRegistrationDescriptor([]);
        var options = Options.Create(new DataResidencyOptions { AutoRegisterFromAttributes = false });
        var scopeFactory = CreateScopeFactory();
        var logger = NullLogger<DataResidencyAutoRegistrationHostedService>.Instance;

        var sut = new DataResidencyAutoRegistrationHostedService(
            descriptor, options, scopeFactory, logger);

        // Act — should not throw
        await sut.StartAsync(CancellationToken.None);
    }

    [Fact]
    public async Task StartAsync_WithFluentPolicies_ShouldCreatePolicies()
    {
        // Arrange
        var policyService = Substitute.For<IResidencyPolicyService>();
        policyService.GetPolicyByCategoryAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, ResidencyPolicyReadModel>(
                DataResidencyErrors.PolicyNotFound("data")));
        policyService.CreatePolicyAsync(
            Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>(),
            Arg.Any<bool>(), Arg.Any<IReadOnlyList<TransferLegalBasis>>(),
            Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Guid>(Guid.NewGuid()));

        var scopeFactory = CreateScopeFactory(policyService);

        var fluentEntry = new DataResidencyFluentPolicyEntry(
            "healthcare-data",
            [RegionRegistry.DE, RegionRegistry.FR],
            true,
            [TransferLegalBasis.AdequacyDecision]);

        var fluentDescriptor = new DataResidencyFluentPolicyDescriptor([fluentEntry]);

        var descriptor = new DataResidencyAutoRegistrationDescriptor([]);
        var options = Options.Create(new DataResidencyOptions { AutoRegisterFromAttributes = false });
        var logger = NullLogger<DataResidencyAutoRegistrationHostedService>.Instance;

        var sut = new DataResidencyAutoRegistrationHostedService(
            descriptor, options, scopeFactory, logger, fluentDescriptor);

        // Act
        await sut.StartAsync(CancellationToken.None);

        // Assert
        await policyService.Received(1).CreatePolicyAsync(
            "healthcare-data", Arg.Any<IReadOnlyList<string>>(),
            Arg.Any<bool>(), Arg.Any<IReadOnlyList<TransferLegalBasis>>(),
            Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartAsync_WithExistingPolicy_ShouldSkipCreation()
    {
        // Arrange
        var policyService = Substitute.For<IResidencyPolicyService>();
        policyService.GetPolicyByCategoryAsync("healthcare-data", Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, ResidencyPolicyReadModel>(new ResidencyPolicyReadModel()));

        var scopeFactory = CreateScopeFactory(policyService);

        var fluentEntry = new DataResidencyFluentPolicyEntry(
            "healthcare-data",
            [RegionRegistry.DE],
            true,
            []);

        var fluentDescriptor = new DataResidencyFluentPolicyDescriptor([fluentEntry]);
        var descriptor = new DataResidencyAutoRegistrationDescriptor([]);
        var options = Options.Create(new DataResidencyOptions { AutoRegisterFromAttributes = false });
        var logger = NullLogger<DataResidencyAutoRegistrationHostedService>.Instance;

        var sut = new DataResidencyAutoRegistrationHostedService(
            descriptor, options, scopeFactory, logger, fluentDescriptor);

        // Act
        await sut.StartAsync(CancellationToken.None);

        // Assert — CreatePolicyAsync should NOT be called
        await policyService.DidNotReceive().CreatePolicyAsync(
            Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>(),
            Arg.Any<bool>(), Arg.Any<IReadOnlyList<TransferLegalBasis>>(),
            Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StopAsync_ShouldCompleteImmediately()
    {
        // Arrange
        var descriptor = new DataResidencyAutoRegistrationDescriptor([]);
        var options = Options.Create(new DataResidencyOptions());
        var scopeFactory = CreateScopeFactory();
        var logger = NullLogger<DataResidencyAutoRegistrationHostedService>.Instance;

        var sut = new DataResidencyAutoRegistrationHostedService(
            descriptor, options, scopeFactory, logger);

        // Act — should not throw
        await sut.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task StartAsync_WithAssemblyScanning_ShouldScanForAttributes()
    {
        // Arrange
        var policyService = Substitute.For<IResidencyPolicyService>();
        // No policies exist for any category
        policyService.GetPolicyByCategoryAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, ResidencyPolicyReadModel>(
                DataResidencyErrors.PolicyNotFound("data")));
        policyService.CreatePolicyAsync(
            Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>(),
            Arg.Any<bool>(), Arg.Any<IReadOnlyList<TransferLegalBasis>>(),
            Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Guid>(Guid.NewGuid()));

        var scopeFactory = CreateScopeFactory(policyService);

        // Scan current test assembly which should NOT have DataResidency attributes
        var descriptor = new DataResidencyAutoRegistrationDescriptor([typeof(DataResidencyAutoRegistrationHostedServiceTests).Assembly]);
        var options = Options.Create(new DataResidencyOptions { AutoRegisterFromAttributes = true });
        var logger = NullLogger<DataResidencyAutoRegistrationHostedService>.Instance;

        var sut = new DataResidencyAutoRegistrationHostedService(
            descriptor, options, scopeFactory, logger);

        // Act — should not throw
        await sut.StartAsync(CancellationToken.None);
    }

    [Theory]
    [InlineData("residency.tenant_required", LogLevel.Warning, 8695)]
    [InlineData("store.unavailable", LogLevel.Error, 8696)]
    public async Task StartAsync_LookupIsNotAPolicyNotFound_LogsTheReasonAndCreatesNothing(
        string lookupCode, LogLevel level, int eventId)
    {
        var policyService = Substitute.For<IResidencyPolicyService>();
        policyService.GetPolicyByCategoryAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, ResidencyPolicyReadModel>(
                EncinaErrors.Create(code: lookupCode, message: "refused")));
        var logger = new FakeLogger<DataResidencyAutoRegistrationHostedService>();

        await CreateWithFluentPolicy(policyService, logger).StartAsync(CancellationToken.None);

        await policyService.DidNotReceiveWithAnyArgs().CreatePolicyAsync(default!, default!, default, default!);
        var record = logger.Collector.GetSnapshot().Single(r => r.Level >= LogLevel.Warning);
        record.Level.ShouldBe(level);
        record.Id.Id.ShouldBe(eventId);
    }

    [Fact]
    public async Task StartAsync_LookupThrows_LogsAndCreatesNothing()
    {
        var policyService = Substitute.For<IResidencyPolicyService>();
        policyService.GetPolicyByCategoryAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .ThrowsAsyncForAnyArgs(new TimeoutException("secret detail"));
        var logger = new FakeLogger<DataResidencyAutoRegistrationHostedService>();

        await CreateWithFluentPolicy(policyService, logger).StartAsync(CancellationToken.None);

        await policyService.DidNotReceiveWithAnyArgs().CreatePolicyAsync(default!, default!, default, default!);
        var record = logger.Collector.GetSnapshot().Single(r => r.Level >= LogLevel.Warning);
        record.Id.Id.ShouldBe(8697);
        record.Exception!.ToString().ShouldNotContain("secret detail");
    }

    [Fact]
    public async Task StartAsync_LookupIsCancelledWithACancelledToken_PropagatesTheCancellation()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var policyService = Substitute.For<IResidencyPolicyService>();
        policyService.GetPolicyByCategoryAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .ThrowsAsyncForAnyArgs(new OperationCanceledException(cts.Token));
        var sut = CreateWithFluentPolicy(
            policyService, NullLogger<DataResidencyAutoRegistrationHostedService>.Instance);

        await Should.ThrowAsync<OperationCanceledException>(() => sut.StartAsync(cts.Token));
    }

    [Fact]
    public async Task StartAsync_LookupTimesOutWithoutTheTokenCancelled_LogsAndCreatesNothing()
    {
        // A timeout-style cancellation that is not the stopping token is a failure of the category.
        var policyService = Substitute.For<IResidencyPolicyService>();
        policyService.GetPolicyByCategoryAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .ThrowsAsyncForAnyArgs(new TaskCanceledException("timeout"));
        var logger = new FakeLogger<DataResidencyAutoRegistrationHostedService>();

        await CreateWithFluentPolicy(policyService, logger).StartAsync(CancellationToken.None);

        await policyService.DidNotReceiveWithAnyArgs().CreatePolicyAsync(default!, default!, default, default!);
        logger.Collector.GetSnapshot().Single(r => r.Level >= LogLevel.Warning).Id.Id.ShouldBe(8697);
    }

    [Fact]
    public async Task StartAsync_LookupReturnsALeftWhileTheTokenIsCancelled_PropagatesInsteadOfLoggingAFailure()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var policyService = Substitute.For<IResidencyPolicyService>();
        policyService.GetPolicyByCategoryAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, ResidencyPolicyReadModel>(
                EncinaErrors.Create(code: "store.unavailable", message: "cancelled")));
        var logger = new FakeLogger<DataResidencyAutoRegistrationHostedService>();

        await Should.ThrowAsync<OperationCanceledException>(
            () => CreateWithFluentPolicy(policyService, logger).StartAsync(cts.Token));

        logger.Collector.GetSnapshot().ShouldNotContain(r => r.Level >= LogLevel.Warning);
    }

    [Fact]
    public async Task StartAsync_CreateReturnsALeftWhileTheTokenIsCancelled_PropagatesInsteadOfLoggingAFailure()
    {
        using var cts = new CancellationTokenSource();
        var policyService = CreateSeedingPolicyService();
        policyService.CreatePolicyAsync(
            Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>(),
            Arg.Any<bool>(), Arg.Any<IReadOnlyList<TransferLegalBasis>>(),
            Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                cts.Cancel();
                return Left<EncinaError, Guid>(EncinaErrors.Create(code: "store.unavailable", message: "cancelled"));
            });
        var logger = new FakeLogger<DataResidencyAutoRegistrationHostedService>();

        await Should.ThrowAsync<OperationCanceledException>(
            () => CreateWithFluentPolicy(policyService, logger).StartAsync(cts.Token));

        logger.Collector.GetSnapshot().ShouldNotContain(r => r.Level >= LogLevel.Warning);
    }

    [Fact]
    public async Task StartAsync_AmbientTenantInTheStartupScope_SeedsNothingAndLogsOnce()
    {
        var policyService = CreateSeedingPolicyService();
        var logger = new FakeLogger<DataResidencyAutoRegistrationHostedService>();
        var accessor = Substitute.For<IRequestContextAccessor>();
        accessor.RequestContext.Returns(RequestContext.CreateForTest(tenantId: "tenant-a"));
        var sut = new DataResidencyAutoRegistrationHostedService(
            new DataResidencyAutoRegistrationDescriptor([]),
            Options.Create(new DataResidencyOptions { AutoRegisterFromAttributes = false }),
            CreateScopeFactory(policyService, accessor),
            logger,
            new DataResidencyFluentPolicyDescriptor(
                [new DataResidencyFluentPolicyEntry("data", [RegionRegistry.DE], false, [])]));

        await sut.StartAsync(CancellationToken.None);

        await policyService.DidNotReceiveWithAnyArgs().GetPolicyByCategoryAsync(default!, default);
        await policyService.DidNotReceiveWithAnyArgs().CreatePolicyAsync(default!, default!, default, default!);
        logger.Collector.GetSnapshot().Single(r => r.Level >= LogLevel.Warning).Id.Id.ShouldBe(8698);
    }

    private static DataResidencyAutoRegistrationHostedService CreateWithFluentPolicy(
        IResidencyPolicyService policyService, ILogger<DataResidencyAutoRegistrationHostedService> logger) =>
        new(
            new DataResidencyAutoRegistrationDescriptor([]),
            Options.Create(new DataResidencyOptions { AutoRegisterFromAttributes = false }),
            CreateScopeFactory(policyService),
            logger,
            new DataResidencyFluentPolicyDescriptor(
                [new DataResidencyFluentPolicyEntry("data", [RegionRegistry.DE], false, [])]));

    [Fact]
    public async Task StartAsync_WithTwoNestedTypesSharingAShortName_ShouldSeedOnePolicyPerType()
    {
        // Arrange
        var policyService = CreateSeedingPolicyService();
        var sut = CreateAttributeScanningService(policyService);

        // Act
        await sut.StartAsync(CancellationToken.None);

        // Assert
        await AssertSeededAsync(policyService, typeof(SeedPatientOps.Command).FullName!, ["DE"]);
        await AssertSeededAsync(policyService, typeof(SeedStatsOps.Command).FullName!, ["US"]);
    }

    [Fact]
    public async Task StartAsync_WithNoCrossBorderTransferCategory_ShouldSeedUnderThatCategory()
    {
        // Arrange
        var policyService = CreateSeedingPolicyService();
        var sut = CreateAttributeScanningService(policyService);

        // Act
        await sut.StartAsync(CancellationToken.None);

        // Assert: the category the behavior and the router look up is the one seeded
        await AssertSeededAsync(policyService, "seed-classified-records", ["FR"]);
        await policyService.DidNotReceive().CreatePolicyAsync(
            typeof(SeedNoCrossCategoryRequest).FullName!, Arg.Any<IReadOnlyList<string>>(),
            Arg.Any<bool>(), Arg.Any<IReadOnlyList<TransferLegalBasis>>(),
            Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartAsync_WithTypesSharingACategoryButDifferentRegions_ShouldNotSeedItAndLogAnError()
    {
        // Arrange
        var policyService = CreateSeedingPolicyService();
        var logger = new RecordingLogger();
        var sut = CreateAttributeScanningService(policyService, logger);

        // Act
        await sut.StartAsync(CancellationToken.None);

        // Assert: fail closed, neither the DE nor the US declaration is chosen
        await policyService.DidNotReceive().CreatePolicyAsync(
            "seed-conflict-shared", Arg.Any<IReadOnlyList<string>>(),
            Arg.Any<bool>(), Arg.Any<IReadOnlyList<TransferLegalBasis>>(),
            Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
        var error = logger.Errors.Where(e => e.Contains("seed-conflict-shared")).ShouldHaveSingleItem();
        error.ShouldContain(nameof(SeedConflictDe));
        error.ShouldContain(nameof(SeedConflictUs));
    }

    [Fact]
    public async Task StartAsync_WithFluentPolicyForAConflictedCategory_ShouldNotSeedIt()
    {
        // Arrange
        var policyService = CreateSeedingPolicyService();
        var fluentDescriptor = new DataResidencyFluentPolicyDescriptor(
            [new DataResidencyFluentPolicyEntry("seed-conflict-shared", [RegionRegistry.DE], true, [])]);
        var sut = CreateAttributeScanningService(policyService, fluentDescriptor: fluentDescriptor);

        // Act
        await sut.StartAsync(CancellationToken.None);

        // Assert: the fluent merge must not seed a category the scan left unseeded
        await policyService.DidNotReceive().CreatePolicyAsync(
            "seed-conflict-shared", Arg.Any<IReadOnlyList<string>>(),
            Arg.Any<bool>(), Arg.Any<IReadOnlyList<TransferLegalBasis>>(),
            Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartAsync_WithDerivedTypeThatChangesTheRegionsAndInheritsTheCategory_ShouldNotSeedIt()
    {
        // Arrange
        var policyService = CreateSeedingPolicyService();
        var logger = new RecordingLogger();
        var sut = CreateAttributeScanningService(policyService, logger);

        // Act
        await sut.StartAsync(CancellationToken.None);

        // Assert
        await policyService.DidNotReceive().CreatePolicyAsync(
            "seed-conflict-inherited", Arg.Any<IReadOnlyList<string>>(),
            Arg.Any<bool>(), Arg.Any<IReadOnlyList<TransferLegalBasis>>(),
            Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
        logger.Errors.ShouldContain(e => e.Contains("seed-conflict-inherited") && e.Contains(nameof(SeedInheritedDerived)));
    }

    [Fact]
    public async Task StartAsync_WithTypesSharingACategoryAndTheSameDeclaration_ShouldSeedItOnce()
    {
        // Arrange
        var policyService = CreateSeedingPolicyService();
        var sut = CreateAttributeScanningService(policyService);

        // Act
        await sut.StartAsync(CancellationToken.None);

        // Assert
        await AssertSeededAsync(policyService, "seed-agreeing-shared", ["IT"]);
    }

    [Theory]
    [InlineData("seed-fluent-regions", nameof(SeedFluentRegionsAttribute))]
    [InlineData("seed-fluent-open", nameof(SeedFluentOpenAttribute))]
    public async Task StartAsync_WithFluentPolicyThatDisagreesOnRegions_ShouldNotSeedItAndLogAnError(
        string category, string attributedTypeName)
    {
        // Arrange: a seeded attribute policy with the wrong (or zero) regions would let other regions through
        var policyService = CreateSeedingPolicyService();
        var logger = new RecordingLogger();
        var fluentDescriptor = new DataResidencyFluentPolicyDescriptor(
            [new DataResidencyFluentPolicyEntry(category, [RegionRegistry.DE], false, [])]);
        var sut = CreateAttributeScanningService(policyService, logger, fluentDescriptor);

        // Act
        await sut.StartAsync(CancellationToken.None);

        // Assert
        await policyService.DidNotReceive().CreatePolicyAsync(
            category, Arg.Any<IReadOnlyList<string>>(),
            Arg.Any<bool>(), Arg.Any<IReadOnlyList<TransferLegalBasis>>(),
            Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
        var error = logger.Errors.Where(e => e.Contains(category)).ShouldHaveSingleItem();
        error.ShouldContain(attributedTypeName);
    }

    [Fact]
    public async Task StartAsync_WithFluentPolicyThatDisagreesOnAdequacy_ShouldNotSeedItAndLogAnError()
    {
        // Arrange
        var policyService = CreateSeedingPolicyService();
        var logger = new RecordingLogger();
        var fluentDescriptor = new DataResidencyFluentPolicyDescriptor(
            [new DataResidencyFluentPolicyEntry("seed-fluent-adequacy", [RegionRegistry.DE], true, [])]);
        var sut = CreateAttributeScanningService(policyService, logger, fluentDescriptor);

        // Act
        await sut.StartAsync(CancellationToken.None);

        // Assert
        await policyService.DidNotReceive().CreatePolicyAsync(
            "seed-fluent-adequacy", Arg.Any<IReadOnlyList<string>>(),
            Arg.Any<bool>(), Arg.Any<IReadOnlyList<TransferLegalBasis>>(),
            Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
        logger.Errors.ShouldContain(e => e.Contains("seed-fluent-adequacy") && e.Contains(nameof(SeedFluentAdequacyAttribute)));
    }

    [Fact]
    public async Task StartAsync_WithFluentPolicyThatAgreesWithTheAttribute_ShouldSeedItOnceWithoutAnError()
    {
        // Arrange
        var policyService = CreateSeedingPolicyService();
        var logger = new RecordingLogger();
        var fluentDescriptor = new DataResidencyFluentPolicyDescriptor(
            [new DataResidencyFluentPolicyEntry("seed-fluent-agree", [RegionRegistry.DE], false, [])]);
        var sut = CreateAttributeScanningService(policyService, logger, fluentDescriptor);

        // Act
        await sut.StartAsync(CancellationToken.None);

        // Assert
        await AssertSeededAsync(policyService, "seed-fluent-agree", ["DE"]);
        logger.Errors.ShouldNotContain(e => e.Contains("seed-fluent-agree"));
    }

    [Fact]
    public async Task StartAsync_WithAttributeWithoutRegionsAndRequiredAdequacy_ShouldNotSeedItAndLogAnError()
    {
        // Arrange: an empty region list reads as "all regions allowed" in IsAllowedAsync
        var policyService = CreateSeedingPolicyService();
        var logger = new RecordingLogger();
        var sut = CreateAttributeScanningService(policyService, logger);

        // Act
        await sut.StartAsync(CancellationToken.None);

        // Assert
        await policyService.DidNotReceive().CreatePolicyAsync(
            "seed-no-regions", Arg.Any<IReadOnlyList<string>>(),
            Arg.Any<bool>(), Arg.Any<IReadOnlyList<TransferLegalBasis>>(),
            Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
        logger.Errors.ShouldContain(e => e.Contains("seed-no-regions") && e.Contains(nameof(SeedNoRegionsAttribute)));
    }

    [Fact]
    public async Task StartAsync_WithFluentPolicyThatAgreesWithTheAttribute_ShouldKeepTheFluentTransferBases()
    {
        // Arrange
        var policyService = CreateSeedingPolicyService();
        var fluentDescriptor = new DataResidencyFluentPolicyDescriptor(
            [new DataResidencyFluentPolicyEntry(
                "seed-fluent-agree", [RegionRegistry.DE], false, [TransferLegalBasis.StandardContractualClauses])]);
        var sut = CreateAttributeScanningService(policyService, fluentDescriptor: fluentDescriptor);

        // Act
        await sut.StartAsync(CancellationToken.None);

        // Assert
        await policyService.Received(1).CreatePolicyAsync(
            "seed-fluent-agree", Arg.Any<IReadOnlyList<string>>(), Arg.Any<bool>(),
            Arg.Is<IReadOnlyList<TransferLegalBasis>>(b => b.SequenceEqual(new[] { TransferLegalBasis.StandardContractualClauses })),
            Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartAsync_WithTwoFluentPoliciesThatDisagree_ShouldNotSeedItAndLogAnError()
    {
        // Arrange
        var policyService = CreateSeedingPolicyService();
        var logger = new RecordingLogger();
        var fluentDescriptor = new DataResidencyFluentPolicyDescriptor(
        [
            new DataResidencyFluentPolicyEntry("seed-fluent-twice", [RegionRegistry.DE], false, []),
            new DataResidencyFluentPolicyEntry("seed-fluent-twice", [RegionRegistry.DE, RegionRegistry.US], false, [])
        ]);
        var sut = new DataResidencyAutoRegistrationHostedService(
            new DataResidencyAutoRegistrationDescriptor([]),
            Options.Create(new DataResidencyOptions { AutoRegisterFromAttributes = false }),
            CreateScopeFactory(policyService),
            logger,
            fluentDescriptor);

        // Act
        await sut.StartAsync(CancellationToken.None);

        // Assert
        await policyService.DidNotReceive().CreatePolicyAsync(
            "seed-fluent-twice", Arg.Any<IReadOnlyList<string>>(),
            Arg.Any<bool>(), Arg.Any<IReadOnlyList<TransferLegalBasis>>(),
            Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
        logger.Errors.ShouldContain(e => e.Contains("seed-fluent-twice"));
    }

    private static IResidencyPolicyService CreateSeedingPolicyService()
    {
        var policyService = Substitute.For<IResidencyPolicyService>();
        policyService.GetPolicyByCategoryAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, ResidencyPolicyReadModel>(
                DataResidencyErrors.PolicyNotFound("data")));
        policyService.CreatePolicyAsync(
            Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>(),
            Arg.Any<bool>(), Arg.Any<IReadOnlyList<TransferLegalBasis>>(),
            Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Guid>(Guid.NewGuid()));
        return policyService;
    }

    private static DataResidencyAutoRegistrationHostedService CreateAttributeScanningService(
        IResidencyPolicyService policyService,
        ILogger<DataResidencyAutoRegistrationHostedService>? logger = null,
        DataResidencyFluentPolicyDescriptor? fluentDescriptor = null) =>
        new(
            new DataResidencyAutoRegistrationDescriptor([typeof(DataResidencyAutoRegistrationHostedServiceTests).Assembly]),
            Options.Create(new DataResidencyOptions { AutoRegisterFromAttributes = true }),
            CreateScopeFactory(policyService),
            logger ?? NullLogger<DataResidencyAutoRegistrationHostedService>.Instance,
            fluentDescriptor);

    private sealed class RecordingLogger : ILogger<DataResidencyAutoRegistrationHostedService>
    {
        public List<string> Errors { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Error)
            {
                Errors.Add(formatter(state, exception));
            }
        }
    }

    [DataResidency("DE", "US")]
    [NoCrossBorderTransfer(DataCategory = "seed-fluent-regions")]
    private sealed class SeedFluentRegionsAttribute;

    [DataResidency]
    [NoCrossBorderTransfer(DataCategory = "seed-fluent-open")]
    private sealed class SeedFluentOpenAttribute;

    [DataResidency("DE")]
    [NoCrossBorderTransfer(DataCategory = "seed-fluent-adequacy")]
    private sealed class SeedFluentAdequacyAttribute;

    [DataResidency(RequireAdequacyDecision = true)]
    [NoCrossBorderTransfer(DataCategory = "seed-no-regions")]
    private sealed class SeedNoRegionsAttribute;

    [DataResidency("DE")]
    [NoCrossBorderTransfer(DataCategory = "seed-fluent-agree")]
    private sealed class SeedFluentAgreeAttribute;

    [DataResidency("DE")]
    [NoCrossBorderTransfer(DataCategory = "seed-conflict-shared")]
    private sealed class SeedConflictDe;

    [DataResidency("US")]
    [NoCrossBorderTransfer(DataCategory = "seed-conflict-shared")]
    private sealed class SeedConflictUs;

    [DataResidency("DE")]
    [NoCrossBorderTransfer(DataCategory = "seed-conflict-inherited")]
    private class SeedInheritedBase;

    [DataResidency("US")]
    private sealed class SeedInheritedDerived : SeedInheritedBase;

    [DataResidency("IT")]
    [NoCrossBorderTransfer(DataCategory = "seed-agreeing-shared")]
    private sealed class SeedAgreeingFirst;

    [DataResidency("IT")]
    [NoCrossBorderTransfer(DataCategory = "seed-agreeing-shared")]
    private sealed class SeedAgreeingSecond;

    private static async Task AssertSeededAsync(
        IResidencyPolicyService policyService, string category, string[] regions) =>
        await policyService.Received(1).CreatePolicyAsync(
            category,
            Arg.Is<IReadOnlyList<string>>(r => r.SequenceEqual(regions)),
            Arg.Any<bool>(), Arg.Any<IReadOnlyList<TransferLegalBasis>>(),
            Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());

    private static class SeedPatientOps
    {
        [DataResidency("DE")]
        internal sealed class Command;
    }

    private static class SeedStatsOps
    {
        [DataResidency("US")]
        internal sealed class Command;
    }

    [DataResidency("FR")]
    [NoCrossBorderTransfer(DataCategory = "seed-classified-records")]
    private sealed class SeedNoCrossCategoryRequest;

    private static IServiceScopeFactory CreateScopeFactory(
        IResidencyPolicyService? policyService = null, IRequestContextAccessor? accessor = null)
    {
        var services = new ServiceCollection();
        if (accessor is not null)
        {
            services.AddSingleton(accessor);
        }

        if (policyService is not null)
        {
            services.AddSingleton(policyService);
        }
        else
        {
            services.AddSingleton(Substitute.For<IResidencyPolicyService>());
        }

        var provider = services.BuildServiceProvider();
        return provider.GetRequiredService<IServiceScopeFactory>();
    }
}

using Encina.Caching;
using Encina.Compliance.DataResidency;
using Encina.Compliance.DataResidency.Abstractions;
using Encina.Compliance.DataResidency.Aggregates;
using Encina.Compliance.DataResidency.Model;
using Encina.Compliance.DataResidency.ReadModels;
using Encina.Marten;
using Encina.Marten.Projections;
using Encina.Tenancy;

using LanguageExt;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using Shouldly;

using static LanguageExt.Prelude;

namespace Encina.UnitTests.Compliance.DataResidency;

/// <summary>
/// Unit tests for <see cref="DataResidencyFluentPolicyHostedService"/> verifying
/// fluent policy creation at startup when auto-registration is disabled.
/// </summary>
public class DataResidencyFluentPolicyHostedServiceTests
{
    [Fact]
    public async Task StartAsync_NoPolicies_ShouldReturnImmediately()
    {
        // Arrange
        var descriptor = new DataResidencyFluentPolicyDescriptor([]);
        var scopeFactory = CreateScopeFactory();
        var logger = NullLogger<DataResidencyFluentPolicyHostedService>.Instance;

        var sut = new DataResidencyFluentPolicyHostedService(descriptor, scopeFactory, logger);

        // Act — should not throw
        await sut.StartAsync(CancellationToken.None);
    }

    [Fact]
    public async Task StartAsync_WithNewPolicy_ShouldCreatePolicy()
    {
        // Arrange
        var policyService = Substitute.For<IResidencyPolicyService>();
        policyService.GetPolicyByCategoryAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, ResidencyPolicyReadModel>(
                DataResidencyErrors.PolicyNotFound("financial-data")));
        policyService.CreatePolicyAsync(
            Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>(),
            Arg.Any<bool>(), Arg.Any<IReadOnlyList<TransferLegalBasis>>(),
            Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Guid>(Guid.NewGuid()));

        var scopeFactory = CreateScopeFactory(policyService);

        var entry = new DataResidencyFluentPolicyEntry(
            "financial-data", [RegionRegistry.DE], false, [TransferLegalBasis.StandardContractualClauses]);
        var descriptor = new DataResidencyFluentPolicyDescriptor([entry]);
        var logger = NullLogger<DataResidencyFluentPolicyHostedService>.Instance;

        var sut = new DataResidencyFluentPolicyHostedService(descriptor, scopeFactory, logger);

        // Act
        await sut.StartAsync(CancellationToken.None);

        // Assert
        await policyService.Received(1).CreatePolicyAsync(
            "financial-data", Arg.Any<IReadOnlyList<string>>(),
            Arg.Any<bool>(), Arg.Any<IReadOnlyList<TransferLegalBasis>>(),
            Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartAsync_WithExistingPolicy_ShouldSkipCreation()
    {
        // Arrange
        var policyService = Substitute.For<IResidencyPolicyService>();
        policyService.GetPolicyByCategoryAsync("financial-data", Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, ResidencyPolicyReadModel>(new ResidencyPolicyReadModel()));

        var scopeFactory = CreateScopeFactory(policyService);

        var entry = new DataResidencyFluentPolicyEntry(
            "financial-data", [RegionRegistry.DE], false, []);
        var descriptor = new DataResidencyFluentPolicyDescriptor([entry]);
        var logger = NullLogger<DataResidencyFluentPolicyHostedService>.Instance;

        var sut = new DataResidencyFluentPolicyHostedService(descriptor, scopeFactory, logger);

        // Act
        await sut.StartAsync(CancellationToken.None);

        // Assert
        await policyService.DidNotReceive().CreatePolicyAsync(
            Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>(),
            Arg.Any<bool>(), Arg.Any<IReadOnlyList<TransferLegalBasis>>(),
            Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartAsync_CreatePolicyFails_ShouldNotThrow()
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
            .Returns(Left<EncinaError, Guid>(EncinaErrors.Create(code: "err", message: "Failed")));

        var scopeFactory = CreateScopeFactory(policyService);

        var entry = new DataResidencyFluentPolicyEntry(
            "data", [RegionRegistry.DE], false, []);
        var descriptor = new DataResidencyFluentPolicyDescriptor([entry]);
        var logger = NullLogger<DataResidencyFluentPolicyHostedService>.Instance;

        var sut = new DataResidencyFluentPolicyHostedService(descriptor, scopeFactory, logger);

        // Act — should not throw
        await sut.StartAsync(CancellationToken.None);
    }

    [Fact]
    public async Task StartAsync_CreatePolicyThrows_ShouldNotThrow()
    {
        // Arrange
        var policyService = Substitute.For<IResidencyPolicyService>();
        policyService.GetPolicyByCategoryAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, ResidencyPolicyReadModel>(
                DataResidencyErrors.PolicyNotFound("data")));
        policyService.When(x => x.CreatePolicyAsync(
            Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>(),
            Arg.Any<bool>(), Arg.Any<IReadOnlyList<TransferLegalBasis>>(),
            Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>()))
            .Do(_ => throw new TimeoutException("Unexpected"));

        var scopeFactory = CreateScopeFactory(policyService);

        var entry = new DataResidencyFluentPolicyEntry(
            "data", [RegionRegistry.DE], false, []);
        var descriptor = new DataResidencyFluentPolicyDescriptor([entry]);
        var logger = NullLogger<DataResidencyFluentPolicyHostedService>.Instance;

        var sut = new DataResidencyFluentPolicyHostedService(descriptor, scopeFactory, logger);

        // Act — should not throw
        await sut.StartAsync(CancellationToken.None);
    }

    [Fact]
    public async Task StopAsync_ShouldComplete()
    {
        // Arrange
        var descriptor = new DataResidencyFluentPolicyDescriptor([]);
        var scopeFactory = CreateScopeFactory();
        var logger = NullLogger<DataResidencyFluentPolicyHostedService>.Instance;

        var sut = new DataResidencyFluentPolicyHostedService(descriptor, scopeFactory, logger);

        // Act & Assert
        await sut.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task StartAsync_MultiTenantApplicationWithoutTenantContext_CreatesNoPolicyOnAnyStart()
    {
        // Regression of #5326: the refused lookup was treated as "not found", so every restart
        // added one more tenantless policy that no tenant request could see.
        var repository = Substitute.For<IAggregateRepository<ResidencyPolicyAggregate>>();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(repository);
        services.AddSingleton(Substitute.For<IReadModelRepository<ResidencyPolicyReadModel>>());
        services.AddSingleton(Substitute.For<ICacheProvider>());
        services.AddSingleton(Substitute.For<ITenantProvider>());
        services.AddEncinaDataResidency(o =>
        {
            o.AutoRegisterFromAttributes = false;
            o.AddPolicy("healthcare-data", p => p.AllowRegions(RegionRegistry.DE));
        });
        await using var provider = services.BuildServiceProvider();
        var sut = provider.GetServices<IHostedService>().OfType<DataResidencyFluentPolicyHostedService>().Single();

        await sut.StartAsync(CancellationToken.None);
        await sut.StartAsync(CancellationToken.None);

        await repository.DidNotReceiveWithAnyArgs().CreateAsync(default!, default);
    }

    [Fact]
    public async Task StartAsync_LookupFailsWithAStoreError_DoesNotCreateThePolicy()
    {
        var policyService = Substitute.For<IResidencyPolicyService>();
        policyService.GetPolicyByCategoryAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, ResidencyPolicyReadModel>(
                EncinaErrors.Create(code: "store.unavailable", message: "Store is down")));
        var descriptor = new DataResidencyFluentPolicyDescriptor(
            [new DataResidencyFluentPolicyEntry("data", [RegionRegistry.DE], false, [])]);
        var sut = new DataResidencyFluentPolicyHostedService(
            descriptor, CreateScopeFactory(policyService),
            NullLogger<DataResidencyFluentPolicyHostedService>.Instance);

        await sut.StartAsync(CancellationToken.None);

        await policyService.DidNotReceiveWithAnyArgs().CreatePolicyAsync(default!, default!, default, default!);
    }

    [Fact]
    public async Task StartAsync_WithTwoPoliciesOfACategoryThatDisagreeOnRegions_ShouldSeedNeitherAndLogAnError()
    {
        // Arrange: seeding the first and ignoring the second would let the US through a DE policy
        var policyService = CreateSeedingPolicyService();
        var logger = new RecordingLogger();
        var descriptor = new DataResidencyFluentPolicyDescriptor(
        [
            new DataResidencyFluentPolicyEntry("fluent-conflict", [RegionRegistry.DE, RegionRegistry.US], false, []),
            new DataResidencyFluentPolicyEntry("fluent-conflict", [RegionRegistry.DE], false, [])
        ]);
        var sut = new DataResidencyFluentPolicyHostedService(descriptor, CreateScopeFactory(policyService), logger);

        // Act
        await sut.StartAsync(CancellationToken.None);

        // Assert
        await policyService.DidNotReceive().CreatePolicyAsync(
            Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>(),
            Arg.Any<bool>(), Arg.Any<IReadOnlyList<TransferLegalBasis>>(),
            Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
        logger.Errors.ShouldHaveSingleItem().ShouldContain("fluent-conflict");
    }

    [Fact]
    public async Task StartAsync_WithTwoPoliciesOfACategoryThatDisagreeOnAdequacy_ShouldSeedNeither()
    {
        // Arrange
        var policyService = CreateSeedingPolicyService();
        var descriptor = new DataResidencyFluentPolicyDescriptor(
        [
            new DataResidencyFluentPolicyEntry("fluent-adequacy", [RegionRegistry.DE], false, []),
            new DataResidencyFluentPolicyEntry("fluent-adequacy", [RegionRegistry.DE], true, [])
        ]);
        var sut = new DataResidencyFluentPolicyHostedService(
            descriptor, CreateScopeFactory(policyService), new RecordingLogger());

        // Act
        await sut.StartAsync(CancellationToken.None);

        // Assert
        await policyService.DidNotReceive().CreatePolicyAsync(
            Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>(),
            Arg.Any<bool>(), Arg.Any<IReadOnlyList<TransferLegalBasis>>(),
            Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartAsync_WithTwoPoliciesOfACategoryThatAgree_ShouldSeedOneWithTheUnitedTransferBases()
    {
        // Arrange
        var policyService = CreateSeedingPolicyService();
        var logger = new RecordingLogger();
        var descriptor = new DataResidencyFluentPolicyDescriptor(
        [
            new DataResidencyFluentPolicyEntry(
                "fluent-agree", [RegionRegistry.DE], false, [TransferLegalBasis.StandardContractualClauses]),
            new DataResidencyFluentPolicyEntry(
                "fluent-agree", [RegionRegistry.DE], false, [TransferLegalBasis.AdequacyDecision])
        ]);
        var sut = new DataResidencyFluentPolicyHostedService(descriptor, CreateScopeFactory(policyService), logger);

        // Act
        await sut.StartAsync(CancellationToken.None);

        // Assert
        await policyService.Received(1).CreatePolicyAsync(
            "fluent-agree", Arg.Any<IReadOnlyList<string>>(), Arg.Any<bool>(),
            Arg.Is<IReadOnlyList<TransferLegalBasis>>(b => b.Count == 2),
            Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
        logger.Errors.ShouldBeEmpty();
    }

    [Fact]
    public async Task StartAsync_WithPolicyWithoutRegions_ShouldNotSeedItAndLogAnError()
    {
        // Arrange: an empty region list reads as "all regions allowed"
        var policyService = CreateSeedingPolicyService();
        var logger = new RecordingLogger();
        var descriptor = new DataResidencyFluentPolicyDescriptor(
            [new DataResidencyFluentPolicyEntry("fluent-open", [], true, [])]);
        var sut = new DataResidencyFluentPolicyHostedService(descriptor, CreateScopeFactory(policyService), logger);

        // Act
        await sut.StartAsync(CancellationToken.None);

        // Assert
        await policyService.DidNotReceive().CreatePolicyAsync(
            Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>(),
            Arg.Any<bool>(), Arg.Any<IReadOnlyList<TransferLegalBasis>>(),
            Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
        logger.Errors.ShouldHaveSingleItem().ShouldContain("fluent-open");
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

    private sealed class RecordingLogger : ILogger<DataResidencyFluentPolicyHostedService>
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

    [Fact]
    public async Task StartAsync_AmbientTenantInTheStartupScope_SeedsNothing()
    {
        var policyService = CreateSeedingPolicyService();
        var accessor = Substitute.For<IRequestContextAccessor>();
        accessor.RequestContext.Returns(RequestContext.CreateForTest(tenantId: "tenant-a"));
        var descriptor = new DataResidencyFluentPolicyDescriptor(
            [new DataResidencyFluentPolicyEntry("data", [RegionRegistry.DE], false, [])]);
        var sut = new DataResidencyFluentPolicyHostedService(
            descriptor, CreateScopeFactory(policyService, accessor),
            NullLogger<DataResidencyFluentPolicyHostedService>.Instance);

        await sut.StartAsync(CancellationToken.None);

        await policyService.DidNotReceiveWithAnyArgs().GetPolicyByCategoryAsync(default!, default);
        await policyService.DidNotReceiveWithAnyArgs().CreatePolicyAsync(default!, default!, default, default!);
    }

    private static IServiceScopeFactory CreateScopeFactory(
        IResidencyPolicyService? policyService = null, IRequestContextAccessor? accessor = null)
    {
        var services = new ServiceCollection();
        if (accessor is not null)
        {
            services.AddSingleton(accessor);
        }

        services.AddSingleton(policyService ?? Substitute.For<IResidencyPolicyService>());
        var provider = services.BuildServiceProvider();
        return provider.GetRequiredService<IServiceScopeFactory>();
    }
}

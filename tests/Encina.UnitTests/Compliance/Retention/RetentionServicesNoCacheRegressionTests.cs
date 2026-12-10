using Encina.Caching;
using Encina.Compliance.Retention;
using Encina.Compliance.Retention.Abstractions;
using Encina.Compliance.Retention.Aggregates;
using Encina.Compliance.Retention.Model;
using Encina.Compliance.Retention.ReadModels;
using Encina.Compliance.Retention.Services;
using Encina.Marten;
using Encina.Marten.Projections;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Shouldly;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.Compliance.Retention;

/// <summary>
/// Regression tests for #5027: the retention services used to serve single reads from an
/// <see cref="ICacheProvider"/> and invalidate it fire-and-forget, so a failed removal kept answering with
/// the state from before a change (an active hold after it was lifted, an active policy after it was
/// deactivated, an unheld record after it was held). The cache is gone; every read must come from the
/// projection.
/// </summary>
/// <remarks>
/// Each service is built through dependency injection with a hostile <see cref="ICacheProvider"/>
/// registered, so the tests compile and run against the service whether or not it still takes a cache.
/// </remarks>
public sealed class RetentionServicesNoCacheRegressionTests
{
    private const string Entity = "customer-42";
    private const string Category = "invoices";
    private static readonly DateTimeOffset FixedNow = new(2026, 3, 15, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task LiftHoldThenGetHold_StaleCacheWithFailingRemoval_ReturnsLiftedStateAndNeverTouchesTheCache()
    {
        var holdId = Guid.NewGuid();
        var cache = HostileCache(new LegalHoldReadModel { Id = holdId, EntityId = Entity, IsActive = true });

        var aggregate = LegalHoldAggregate.Place(holdId, Entity, "litigation", "counsel", FixedNow.AddDays(-1));
        aggregate.ClearUncommittedEvents();
        var repository = RepositoryReturning(aggregate);

        var readModels = Substitute.For<IReadModelRepository<LegalHoldReadModel>>();
        readModels.GetByIdAsync(holdId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, LegalHoldReadModel>(
                new LegalHoldReadModel { Id = holdId, EntityId = Entity, IsActive = false }));
        readModels.QueryAsync(
                Arg.Any<Func<IQueryable<LegalHoldReadModel>, IQueryable<LegalHoldReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, IReadOnlyList<LegalHoldReadModel>>(new List<LegalHoldReadModel>()));

        var records = Substitute.For<IReadModelRepository<RetentionRecordReadModel>>();
        records.QueryAsync(
                Arg.Any<Func<IQueryable<RetentionRecordReadModel>, IQueryable<RetentionRecordReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, IReadOnlyList<RetentionRecordReadModel>>(new List<RetentionRecordReadModel>()));

        using var provider = BuildProvider<DefaultLegalHoldService>(cache, services =>
        {
            services.AddSingleton(repository);
            services.AddSingleton(readModels);
            services.AddSingleton(records);
            services.AddSingleton(Substitute.For<IRetentionRecordService>());
        });
        var sut = ActivatorUtilities.CreateInstance<DefaultLegalHoldService>(provider);

        (await sut.LiftHoldAsync(holdId, "counsel")).IsRight.ShouldBeTrue();
        var read = await sut.GetHoldAsync(holdId);

        _ = read.Match(
            Right: model => model.IsActive.ShouldBeFalse(),
            Left: _ => throw new InvalidOperationException("Expected Right"));
        cache.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task DeactivatePolicyThenGetPolicy_StaleCacheWithFailingRemoval_ReturnsDeactivatedStateAndNeverTouchesTheCache()
    {
        var policyId = Guid.NewGuid();
        var cache = HostileCache(new RetentionPolicyReadModel { Id = policyId, DataCategory = Category, IsActive = true });

        var aggregate = RetentionPolicyAggregate.Create(
            policyId, Category, TimeSpan.FromDays(30), true, RetentionPolicyType.TimeBased,
            null, null, FixedNow.AddDays(-1));
        aggregate.ClearUncommittedEvents();
        var repository = RepositoryReturning(aggregate);

        var readModels = Substitute.For<IReadModelRepository<RetentionPolicyReadModel>>();
        readModels.GetByIdAsync(policyId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, RetentionPolicyReadModel>(
                new RetentionPolicyReadModel { Id = policyId, DataCategory = Category, IsActive = false }));

        using var provider = BuildProvider<DefaultRetentionPolicyService>(cache, services =>
        {
            services.AddSingleton(repository);
            services.AddSingleton(readModels);
            services.AddSingleton(Options.Create(new RetentionOptions()));
        });
        var sut = ActivatorUtilities.CreateInstance<DefaultRetentionPolicyService>(provider);

        (await sut.DeactivatePolicyAsync(policyId, "superseded")).IsRight.ShouldBeTrue();
        var read = await sut.GetPolicyAsync(policyId);

        _ = read.Match(
            Right: model => model.IsActive.ShouldBeFalse(),
            Left: _ => throw new InvalidOperationException("Expected Right"));
        cache.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task HoldRecordThenGetRecord_StaleCacheWithFailingRemoval_ReturnsHeldStateAndNeverTouchesTheCache()
    {
        var recordId = Guid.NewGuid();
        var cache = HostileCache(new RetentionRecordReadModel { Id = recordId, EntityId = Entity, Status = RetentionStatus.Active });

        var aggregate = RetentionRecordAggregate.Track(
            recordId, Entity, Category, Guid.NewGuid(), TimeSpan.FromDays(30),
            FixedNow.AddDays(30), FixedNow.AddDays(-1));
        aggregate.ClearUncommittedEvents();
        var repository = RepositoryReturning(aggregate);

        var readModels = Substitute.For<IReadModelRepository<RetentionRecordReadModel>>();
        readModels.GetByIdAsync(recordId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, RetentionRecordReadModel>(
                new RetentionRecordReadModel { Id = recordId, EntityId = Entity, Status = RetentionStatus.UnderLegalHold }));

        using var provider = BuildProvider<DefaultRetentionRecordService>(cache, services =>
        {
            services.AddSingleton(repository);
            services.AddSingleton(readModels);
        });
        var sut = ActivatorUtilities.CreateInstance<DefaultRetentionRecordService>(provider);

        (await sut.HoldRecordAsync(recordId, Guid.NewGuid())).IsRight.ShouldBeTrue();
        var read = await sut.GetRecordAsync(recordId);

        _ = read.Match(
            Right: model => model.Status.ShouldBe(RetentionStatus.UnderLegalHold),
            Left: _ => throw new InvalidOperationException("Expected Right"));
        cache.ReceivedCalls().ShouldBeEmpty();
    }

    /// <summary>A cache that still holds the state from before the change and whose removal always fails.</summary>
    private static ICacheProvider HostileCache<TReadModel>(TReadModel stale)
        where TReadModel : class
    {
        var cache = Substitute.For<ICacheProvider>();
        cache.GetAsync<TReadModel>(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(stale);
        cache.RemoveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new InvalidOperationException("cache unavailable")));
        return cache;
    }

    private static IAggregateRepository<TAggregate> RepositoryReturning<TAggregate>(TAggregate aggregate)
        where TAggregate : class, global::Encina.DomainModeling.IAggregate
    {
        var repository = Substitute.For<IAggregateRepository<TAggregate>>();
        repository.LoadAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, TAggregate>(aggregate));
        repository.SaveAsync(Arg.Any<TAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));
        return repository;
    }

    private static ServiceProvider BuildProvider<TService>(ICacheProvider cache, Action<IServiceCollection> register)
    {
        var services = new ServiceCollection();
        services.AddSingleton(cache);
        services.AddSingleton<TimeProvider>(new FakeTimeProvider(FixedNow));
        services.AddSingleton<ILogger<TService>>(NullLogger<TService>.Instance);
        register(services);
        return services.BuildServiceProvider();
    }
}

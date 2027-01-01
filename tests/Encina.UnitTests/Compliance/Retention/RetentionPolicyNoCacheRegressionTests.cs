using Encina.Caching;
using Encina.Compliance.Retention;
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
/// Regression test for #5027: the retention policy service used to serve single reads from an
/// <see cref="ICacheProvider"/> and invalidate it fire-and-forget, so a failed removal kept answering that
/// a deactivated policy was active. The cache is gone; every read must come from the projection.
/// </summary>
/// <remarks>
/// The service is built through dependency injection with a hostile <see cref="ICacheProvider"/>
/// registered, so the test compiles and runs against the service whether or not it still takes a cache.
/// </remarks>
public sealed class RetentionPolicyNoCacheRegressionTests
{
    private const string Category = "invoices";
    private static readonly DateTimeOffset FixedNow = new(2026, 3, 15, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task DeactivatePolicyThenGetPolicy_StaleCacheWithFailingRemoval_ReturnsDeactivatedStateAndNeverTouchesTheCache()
    {
        var policyId = Guid.NewGuid();
        var cache = HostileCache(new RetentionPolicyReadModel { Id = policyId, DataCategory = Category, IsActive = true });

        var aggregate = RetentionPolicyAggregate.Create(
            policyId, Category, TimeSpan.FromDays(30), true, RetentionPolicyType.TimeBased,
            null, null, FixedNow.AddDays(-1));
        aggregate.ClearUncommittedEvents();
        var repository = Substitute.For<IAggregateRepository<RetentionPolicyAggregate>>();
        repository.LoadAsync(policyId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, RetentionPolicyAggregate>(aggregate));
        repository.SaveAsync(Arg.Any<RetentionPolicyAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));

        var readModels = Substitute.For<IReadModelRepository<RetentionPolicyReadModel>>();
        readModels.GetByIdAsync(policyId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, RetentionPolicyReadModel>(
                new RetentionPolicyReadModel { Id = policyId, DataCategory = Category, IsActive = false }));

        var services = new ServiceCollection();
        services.AddSingleton(cache);
        services.AddSingleton(repository);
        services.AddSingleton(readModels);
        services.AddSingleton(Options.Create(new RetentionOptions()));
        services.AddSingleton<TimeProvider>(new FakeTimeProvider(FixedNow));
        services.AddSingleton<ILogger<DefaultRetentionPolicyService>>(NullLogger<DefaultRetentionPolicyService>.Instance);
        services.AddSingleton(Substitute.For<IRequestContextAccessor>());
        using var provider = services.BuildServiceProvider();
        var sut = ActivatorUtilities.CreateInstance<DefaultRetentionPolicyService>(provider);

        (await sut.DeactivatePolicyAsync(policyId, "superseded")).IsRight.ShouldBeTrue();
        var read = await sut.GetPolicyAsync(policyId);

        _ = read.Match(
            Right: model => model.IsActive.ShouldBeFalse(),
            Left: _ => throw new InvalidOperationException("Expected Right"));
        cache.ReceivedCalls().ShouldBeEmpty();
    }

    /// <summary>A cache that still holds the state from before the change and whose removal always fails.</summary>
    private static ICacheProvider HostileCache(RetentionPolicyReadModel stale)
    {
        var cache = Substitute.For<ICacheProvider>();
        cache.GetAsync<RetentionPolicyReadModel>(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(stale);
        cache.RemoveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new InvalidOperationException("cache unavailable")));
        return cache;
    }
}

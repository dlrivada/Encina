using Encina.Caching;
using Encina.Compliance.DPIA;
using Encina.Compliance.DPIA.Aggregates;
using Encina.Compliance.DPIA.Model;
using Encina.Compliance.DPIA.ReadModels;
using Encina.Compliance.DPIA.Services;
using Encina.Marten;
using Encina.Marten.Projections;
using LanguageExt;
using Marten;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Shouldly;
using static LanguageExt.Prelude;

#pragma warning disable CA2012 // Use ValueTasks correctly (NSubstitute Returns with ValueTask)

namespace Encina.UnitTests.Compliance.DPIA.Services;

/// <summary>
/// Regression tests for #5090: <see cref="DefaultDPIAService"/> used to serve DPIA reads from an
/// <see cref="ICacheProvider"/> and invalidate it fire-and-forget, so a failed removal kept the
/// enforcement gate answering "approved" after a revision request. The cache is gone; every read
/// must come from the projection.
/// </summary>
/// <remarks>
/// The service is built through dependency injection with a hostile <see cref="ICacheProvider"/> registered,
/// so the test compiles and runs against the service whether or not it still takes a cache.
/// </remarks>
public class DefaultDPIAServiceNoCacheRegressionTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 3, 16, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task RequestRevisionThenRead_StaleCacheWithFailingRemoval_ReadsAndGateSeeTheNewState()
    {
        // Arrange: a cache that still holds the Approved assessment and whose removal always fails.
        var id = Guid.NewGuid();
        var requestTypeName = typeof(GatedCommand).FullName!;
        var staleApproved = ReadModel(id, requestTypeName, DPIAAssessmentStatus.Approved);
        var cache = Substitute.For<ICacheProvider>();
        cache.GetAsync<DPIAReadModel>(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(staleApproved);
        cache.RemoveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new InvalidOperationException("cache unavailable")));

        var aggregate = DPIAAggregate.Create(id, requestTypeName, FixedNow.AddDays(-10));
        aggregate.Evaluate(
            new DPIAResult
            {
                OverallRisk = RiskLevel.Low,
                IdentifiedRisks = [],
                ProposedMitigations = [],
                RequiresPriorConsultation = false,
                AssessedAtUtc = FixedNow.AddDays(-10),
            },
            FixedNow.AddDays(-10));
        aggregate.Approve("admin", FixedNow.AddDays(-10), FixedNow.AddDays(355));
        aggregate.ClearUncommittedEvents();

        var repository = Substitute.For<IAggregateRepository<DPIAAggregate>>();
        repository.LoadAsync(id, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, DPIAAggregate>(aggregate));
        repository.SaveAsync(Arg.Any<DPIAAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));

        // The inline projection is read-after-write: after the revision request it reports RequiresRevision.
        var revised = ReadModel(id, requestTypeName, DPIAAssessmentStatus.RequiresRevision);
        var readModels = Substitute.For<IReadModelRepository<DPIAReadModel>>();
        readModels.GetByIdAsync(id, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, DPIAReadModel>(revised));
        readModels.QueryAsync(
                Arg.Any<Func<IQueryable<DPIAReadModel>, IQueryable<DPIAReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, IReadOnlyList<DPIAReadModel>>(new List<DPIAReadModel> { revised }));

        var options = Options.Create(new DPIAOptions { EnforcementMode = DPIAEnforcementMode.Block });
        var time = new FakeTimeProvider(FixedNow);
        var services = new ServiceCollection();
        services.AddSingleton(repository);
        services.AddSingleton(readModels);
        services.AddSingleton(cache);
        services.AddSingleton(Substitute.For<IDPIAAssessmentEngine>());
        services.AddSingleton(Substitute.For<IDocumentSession>());
        services.AddSingleton<TimeProvider>(time);
        services.AddSingleton(options);
        services.AddSingleton<ILogger<DefaultDPIAService>>(NullLogger<DefaultDPIAService>.Instance);
        using var provider = services.BuildServiceProvider();
        var sut = ActivatorUtilities.CreateInstance<DefaultDPIAService>(provider);
        var gate = new DPIARequiredPipelineBehavior<GatedCommand, Unit>(
            sut, options, time, NullLogger<DPIARequiredPipelineBehavior<GatedCommand, Unit>>.Instance);
        var handlerRan = false;

        // Act
        (await sut.RequestRevisionAsync(id, "admin", "New processing activity")).IsRight.ShouldBeTrue();
        var byType = await sut.GetAssessmentByRequestTypeAsync(requestTypeName);
        var byId = await sut.GetAssessmentAsync(id);
        var gated = await gate.Handle(
            new GatedCommand(),
            Substitute.For<IRequestContext>(),
            () =>
            {
                handlerRan = true;
                return ValueTask.FromResult(Right<EncinaError, Unit>(Unit.Default));
            },
            CancellationToken.None);

        // Assert: reads and gate see the new state, never the stale Approved entry.
        _ = byType.Match(
            Right: model => model.Status.ShouldBe(DPIAAssessmentStatus.RequiresRevision),
            Left: _ => throw new InvalidOperationException("Expected Right"));
        _ = byId.Match(
            Right: model => model.Status.ShouldBe(DPIAAssessmentStatus.RequiresRevision),
            Left: _ => throw new InvalidOperationException("Expected Right"));
        gated.IsLeft.ShouldBeTrue();
        handlerRan.ShouldBeFalse();
        cache.ReceivedCalls().ShouldBeEmpty();
    }

    private static DPIAReadModel ReadModel(Guid id, string requestTypeName, DPIAAssessmentStatus status) => new()
    {
        Id = id,
        RequestTypeName = requestTypeName,
        Status = status,
        NextReviewAtUtc = FixedNow.AddDays(355),
    };

    [RequiresDPIA]
    private sealed record GatedCommand : IRequest<Unit>;
}

#pragma warning restore CA2012

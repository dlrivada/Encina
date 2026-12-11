using Encina.Caching;
using Encina.Compliance.DataSubjectRights;
using Encina.Compliance.DataSubjectRights.Aggregates;
using Encina.Compliance.DataSubjectRights.Projections;
using Encina.Compliance.DataSubjectRights.Services;
using Encina.Compliance.GDPR;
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

#pragma warning disable CA2012 // Use ValueTasks correctly (NSubstitute Returns with ValueTask)

namespace Encina.UnitTests.Compliance.DataSubjectRights.Services;

/// <summary>
/// Regression tests for #5089: <see cref="DefaultDSRService"/> used to answer the restriction check and
/// the by-id read from an <see cref="ICacheProvider"/> invalidated fire-and-forget, so a stale entry let
/// restricted processing run (or kept blocking after the lift). Every read must come from the projection.
/// </summary>
/// <remarks>
/// The service is built through dependency injection with a hostile <see cref="ICacheProvider"/> registered,
/// so the test compiles and runs against the service whether or not it still takes a cache.
/// </remarks>
public class DefaultDSRServiceNoCacheRegressionTests
{
    private const string Subject = "subject-1";
    private static readonly DateTimeOffset FixedNow = new(2026, 3, 15, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(false, true)] // restriction added after "not restricted" was cached
    [InlineData(true, false)] // restriction lifted after "restricted" was cached
    public async Task RestrictionPipeline_StaleCache_FollowsTheProjection(bool cachedAnswer, bool restrictedNow)
    {
        // Arrange
        var cache = Substitute.For<ICacheProvider>();
        cache.GetAsync<bool?>(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((bool?)cachedAnswer);
        var rows = new List<DSRRequestReadModel>
        {
            Row(restrictedNow ? DSRRequestStatus.Received : DSRRequestStatus.Completed)
        };
        using var provider = BuildProvider(cache, rows);
        var behavior = new ProcessingRestrictionPipelineBehavior<RestrictedCommand, Unit>(
            ActivatorUtilities.CreateInstance<DefaultDSRService>(provider),
            Substitute.For<IDataSubjectIdExtractor>(),
            Options.Create(new DataSubjectRightsOptions { RestrictionEnforcementMode = DSREnforcementMode.Block }),
            NullLogger<ProcessingRestrictionPipelineBehavior<RestrictedCommand, Unit>>.Instance);
        var handlerRan = false;

        // Act
        var result = await behavior.Handle(
            new RestrictedCommand(Subject),
            RequestContext.CreateForTest(),
            () =>
            {
                handlerRan = true;
                return ValueTask.FromResult<Either<EncinaError, Unit>>(Unit.Default);
            },
            CancellationToken.None);

        // Assert
        handlerRan.ShouldBe(!restrictedNow);
        result.IsLeft.ShouldBe(restrictedNow);
        cache.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task GetRequest_StaleCache_ReturnsTheProjectedState()
    {
        // Arrange
        var current = Row(DSRRequestStatus.Completed);
        var stale = Row(DSRRequestStatus.Received);
        stale.Id = current.Id;
        var cache = Substitute.For<ICacheProvider>();
        cache.GetAsync<DSRRequestReadModel>(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(stale);
        using var provider = BuildProvider(cache, [current]);
        var sut = ActivatorUtilities.CreateInstance<DefaultDSRService>(provider);

        // Act
        var result = await sut.GetRequestAsync(current.Id);

        // Assert
        _ = result.Match(
            Right: model => model.Status.ShouldBe(DSRRequestStatus.Completed),
            Left: _ => throw new InvalidOperationException("Expected Right"));
        cache.ReceivedCalls().ShouldBeEmpty();
    }

    private static DSRRequestReadModel Row(DSRRequestStatus status) => new()
    {
        Id = Guid.NewGuid(),
        SubjectId = Subject,
        RightType = DataSubjectRight.Restriction,
        Status = status,
        ReceivedAtUtc = FixedNow.AddDays(-1),
        DeadlineAtUtc = FixedNow.AddDays(29)
    };

    private static ServiceProvider BuildProvider(ICacheProvider cache, List<DSRRequestReadModel> rows)
    {
        var readModels = Substitute.For<IReadModelRepository<DSRRequestReadModel>>();
        readModels.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(call => Right<EncinaError, DSRRequestReadModel>(rows.Single(r => r.Id == call.Arg<Guid>())));
        readModels.QueryAsync(
                Arg.Any<Func<IQueryable<DSRRequestReadModel>, IQueryable<DSRRequestReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var query = call.Arg<Func<IQueryable<DSRRequestReadModel>, IQueryable<DSRRequestReadModel>>>();
                IReadOnlyList<DSRRequestReadModel> matches = query(rows.AsQueryable()).ToList();
                return Right<EncinaError, IReadOnlyList<DSRRequestReadModel>>(matches);
            });

        var services = new ServiceCollection();
        services.AddSingleton(cache);
        services.AddSingleton(readModels);
        services.AddSingleton(Substitute.For<IAggregateRepository<DSRRequestAggregate>>());
        services.AddSingleton(Substitute.For<IPersonalDataLocator>());
        services.AddSingleton(Substitute.For<IDataErasureExecutor>());
        services.AddSingleton(Substitute.For<IDataPortabilityExporter>());
        services.AddSingleton(Substitute.For<IProcessingActivityRegistry>());
        services.AddSingleton<TimeProvider>(new FakeTimeProvider(FixedNow));
        services.AddSingleton(Substitute.For<IRequestContextAccessor>());
        services.AddSingleton(Options.Create(new DataSubjectRightsOptions()));
        services.AddSingleton<ILogger<DefaultDSRService>>(NullLogger<DefaultDSRService>.Instance);
        return services.BuildServiceProvider();
    }

    [RestrictProcessing(SubjectIdProperty = nameof(CustomerId))]
    private sealed record RestrictedCommand(string CustomerId) : ICommand<Unit>;
}

#pragma warning restore CA2012

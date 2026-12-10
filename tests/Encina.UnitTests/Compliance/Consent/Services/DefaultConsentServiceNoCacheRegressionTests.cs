using Encina.Caching;
using Encina.Compliance.Consent;
using Encina.Compliance.Consent.Aggregates;
using Encina.Compliance.Consent.ReadModels;
using Encina.Compliance.Consent.Services;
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

namespace Encina.UnitTests.Compliance.Consent;

/// <summary>
/// Regression tests for #4953: <see cref="DefaultConsentService"/> used to serve consent reads from an
/// <see cref="ICacheProvider"/> and invalidate it fire-and-forget, so a failed removal kept answering
/// "active" after a withdrawal. The cache is gone; every read must come from the projection.
/// </summary>
/// <remarks>
/// The service is built through dependency injection with a hostile <see cref="ICacheProvider"/> registered,
/// so the test compiles and runs against the service whether or not it still takes a cache.
/// </remarks>
public class DefaultConsentServiceNoCacheRegressionTests
{
    private const string Subject = "subject-1";
    private const string Purpose = "marketing";
    private static readonly DateTimeOffset FixedNow = new(2026, 3, 15, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task GrantWithdrawRead_StaleCacheWithFailingRemoval_ReadReturnsWithdrawnStateAndNeverTouchesTheCache()
    {
        // Arrange — a cache that still holds the Active consent and whose removal always fails.
        var consentId = ConsentStreamId.For(null, Subject, Purpose);
        var staleActive = new ConsentReadModel
        {
            Id = consentId,
            DataSubjectId = Subject,
            Purpose = Purpose,
            Status = ConsentStatus.Active,
            ConsentVersionId = "v1",
            GivenAtUtc = FixedNow.AddDays(-10),
            Source = "web-form",
            Version = 1,
            LastModifiedAtUtc = FixedNow.AddDays(-10)
        };
        var cache = Substitute.For<ICacheProvider>();
        cache.GetAsync<ConsentReadModel>(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(staleActive);
        cache.RemoveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new InvalidOperationException("cache unavailable")));

        var aggregate = ConsentAggregate.Grant(
            consentId, Subject, Purpose, "v1", "web-form", null, null,
            new Dictionary<string, object?>(), null, "admin", FixedNow.AddDays(-10));
        aggregate.ClearUncommittedEvents();

        var repository = Substitute.For<IAggregateRepository<ConsentAggregate>>();
        repository.CreateAsync(Arg.Any<ConsentAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, Unit>(EncinaErrors.Create(MartenErrorCodes.StreamAlreadyExists, "Stream already exists")));
        repository.LoadAsync(consentId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, ConsentAggregate>(aggregate));
        repository.SaveAsync(Arg.Any<ConsentAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));

        // The inline projection is read-after-write: after the withdrawal it reports Withdrawn.
        var withdrawn = new ConsentReadModel
        {
            Id = consentId,
            DataSubjectId = Subject,
            Purpose = Purpose,
            Status = ConsentStatus.Withdrawn,
            ConsentVersionId = "v1",
            GivenAtUtc = FixedNow.AddDays(-10),
            Source = "web-form",
            Version = 2,
            LastModifiedAtUtc = FixedNow
        };
        var readModels = Substitute.For<IReadModelRepository<ConsentReadModel>>();
        readModels.GetByIdAsync(consentId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, ConsentReadModel>(withdrawn));
        readModels.QueryAsync(
                Arg.Any<Func<IQueryable<ConsentReadModel>, IQueryable<ConsentReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, IReadOnlyList<ConsentReadModel>>(new List<ConsentReadModel> { withdrawn }));

        var services = new ServiceCollection();
        services.AddSingleton(repository);
        services.AddSingleton(readModels);
        services.AddSingleton(cache);
        services.AddSingleton<TimeProvider>(new FakeTimeProvider(FixedNow));
        services.AddSingleton(Substitute.For<IRequestContextAccessor>());
        services.AddSingleton(Options.Create(new ConsentOptions()));
        services.AddSingleton<ILogger<DefaultConsentService>>(NullLogger<DefaultConsentService>.Instance);
        using var provider = services.BuildServiceProvider();
        var sut = ActivatorUtilities.CreateInstance<DefaultConsentService>(provider);

        // Act
        (await sut.GrantConsentAsync(Subject, Purpose, "v1", "web-form", "admin", occurredAtUtc: FixedNow.AddDays(-10)))
            .IsRight.ShouldBeTrue();
        (await sut.WithdrawConsentAsync(consentId, "admin", "User requested")).IsRight.ShouldBeTrue();
        var bySubject = await sut.GetConsentBySubjectAndPurposeAsync(Subject, Purpose);
        var byId = await sut.GetConsentAsync(consentId);

        // Assert — both reads see the withdrawn state, never the stale Active entry.
        bySubject.IsRight.ShouldBeTrue();
        _ = bySubject.Match(
            Right: option => option.Match(model => model.Status, () => throw new InvalidOperationException("Expected Some"))
                .ShouldBe(ConsentStatus.Withdrawn),
            Left: _ => throw new InvalidOperationException("Expected Right"));
        _ = byId.Match(
            Right: model => model.Status.ShouldBe(ConsentStatus.Withdrawn),
            Left: _ => throw new InvalidOperationException("Expected Right"));
        cache.ReceivedCalls().ShouldBeEmpty();
    }
}

#pragma warning restore CA2012

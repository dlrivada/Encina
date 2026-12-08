using System.Collections.Concurrent;
using Encina.Caching;
using Encina.Compliance.Consent;
using Encina.Compliance.Consent.Aggregates;
using Encina.Compliance.Consent.ReadModels;
using Encina.Compliance.Consent.Services;
using Encina.Marten;
using Encina.Marten.Projections;
using LanguageExt;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Shouldly;
using static LanguageExt.Prelude;

#pragma warning disable CA2012 // Use ValueTasks correctly (NSubstitute Returns with ValueTask)

namespace Encina.UnitTests.Compliance.Consent.Services;

/// <summary>
/// Regression tests for #4953: a state change of a consent invalidates the cached read models
/// before it reports success, and a failed invalidation is logged and returned, never discarded.
/// </summary>
public sealed class DefaultConsentServiceCacheInvalidationTests
{
    private const string SubjectId = "subject-1";
    private const string Purpose = "marketing";
    private const string SubjectPurposeKey = "consent:tenant:-:subject:subject-1:purpose:marketing";

    private static readonly DateTimeOffset FixedNow = new(2026, 3, 15, 12, 0, 0, TimeSpan.Zero);

    private readonly Guid _consentId = Guid.NewGuid();
    private readonly IAggregateRepository<ConsentAggregate> _repository = Substitute.For<IAggregateRepository<ConsentAggregate>>();
    private readonly IReadModelRepository<ConsentReadModel> _readModels = Substitute.For<IReadModelRepository<ConsentReadModel>>();
    private readonly ICacheProvider _cache = Substitute.For<ICacheProvider>();
    private readonly ConcurrentDictionary<string, object> _cacheEntries = new(StringComparer.Ordinal);
    private readonly FakeLogger<DefaultConsentService> _logger = new();
    private readonly DefaultConsentService _sut;
    private ConsentReadModel _storedReadModel;

    public DefaultConsentServiceCacheInvalidationTests()
    {
        _storedReadModel = CreateReadModel(ConsentStatus.Active);

        // A shared-cache stand-in: Get and Set work on a dictionary; each test decides how
        // RemoveAsync behaves.
        _cache.GetAsync<ConsentReadModel>(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(ci => Task.FromResult(
                _cacheEntries.TryGetValue(ci.ArgAt<string>(0), out var entry) ? (ConsentReadModel?)entry : null));
        _cache.SetAsync(Arg.Any<string>(), Arg.Any<ConsentReadModel>(), Arg.Any<TimeSpan?>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                _cacheEntries[ci.ArgAt<string>(0)] = ci.ArgAt<ConsentReadModel>(1);
                return Task.CompletedTask;
            });

        // The read model store answers from its current state, as the projection would.
        _readModels.QueryAsync(
                Arg.Any<Func<IQueryable<ConsentReadModel>, IQueryable<ConsentReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                var query = ci.ArgAt<Func<IQueryable<ConsentReadModel>, IQueryable<ConsentReadModel>>>(0);
                IReadOnlyList<ConsentReadModel> matches = [.. query(new[] { _storedReadModel }.AsQueryable())];
                return Task.FromResult(Right<EncinaError, IReadOnlyList<ConsentReadModel>>(matches));
            });

        _repository.LoadAsync(_consentId, Arg.Any<CancellationToken>())
            .Returns(_ => Right<EncinaError, ConsentAggregate>(CreateActiveAggregate(_consentId)));
        _repository.SaveAsync(Arg.Any<ConsentAggregate>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                // The projection catches up with the saved withdrawal.
                _storedReadModel = CreateReadModel(ConsentStatus.Withdrawn);
                return Right<EncinaError, Unit>(Unit.Default);
            });

        // No ambient tenant: the single-tenant path.
        var requestContextAccessor = Substitute.For<IRequestContextAccessor>();
        requestContextAccessor.RequestContext.Returns((IRequestContext?)null);

        _sut = new DefaultConsentService(
            _repository,
            _readModels,
            _cache,
            new FakeTimeProvider(FixedNow),
            requestContextAccessor,
            Options.Create(new ConsentOptions()),
            _logger);
    }

    [Fact]
    public async Task WithdrawConsentAsync_CacheRemovalFails_ReturnsCacheInvalidationFailedAndLogs()
    {
        // Arrange: the active consent is read once, so it is cached.
        _cache.RemoveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new InvalidOperationException("cache unreachable")));
        var firstRead = await _sut.GetConsentBySubjectAndPurposeAsync(SubjectId, Purpose);
        StatusOf(firstRead).ShouldBe(nameof(ConsentStatus.Active));

        // Act
        var withdrawal = await _sut.WithdrawConsentAsync(_consentId, "subject-1");

        // Assert: the failure is returned and logged, never discarded.
        withdrawal.IsLeft.ShouldBeTrue();
        withdrawal.IfLeft(error => error.GetCode().IfNone(string.Empty)
            .ShouldBe(ConsentErrors.CacheInvalidationFailedCode));
        var logged = _logger.Collector.GetSnapshot()
            .Where(r => r.Id.Id == 8279)
            .ToList();
        logged.Count.ShouldBe(2);
        logged.ShouldAllBe(r => r.Level == LogLevel.Error);
        logged.ShouldAllBe(r => !r.Message.Contains("cache unreachable", StringComparison.Ordinal));
    }

    [Fact]
    public async Task WithdrawConsentAsync_CacheRemovalCompletesLate_DoesNotCompleteBeforeInvalidation()
    {
        // Arrange: removal succeeds, but only when the cache answers.
        var removal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _cache.RemoveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(ci => removal.Task.ContinueWith(
                _ => _cacheEntries.TryRemove(ci.ArgAt<string>(0), out object? _),
                CancellationToken.None,
                TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default));
        var firstRead = await _sut.GetConsentBySubjectAndPurposeAsync(SubjectId, Purpose);
        StatusOf(firstRead).ShouldBe(nameof(ConsentStatus.Active));

        // Act
        var withdrawal = _sut.WithdrawConsentAsync(_consentId, "subject-1").AsTask();

        // Assert: the withdrawal waits for the invalidation, so the next check cannot run first.
        withdrawal.IsCompleted.ShouldBeFalse();
        removal.SetResult();
        (await withdrawal).IsRight.ShouldBeTrue();
        _cacheEntries.ContainsKey(SubjectPurposeKey).ShouldBeFalse();
        var secondRead = await _sut.GetConsentBySubjectAndPurposeAsync(SubjectId, Purpose);
        StatusOf(secondRead).ShouldBe(nameof(ConsentStatus.Withdrawn));
    }

    [Fact]
    public async Task RenewConsentAsync_OnlySubjectAndPurposeRemovalFails_ReturnsCacheInvalidationFailed()
    {
        // Arrange: the by-id entry is removed, the subject-and-purpose entry is not.
        _cache.RemoveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(ci => string.Equals(ci.ArgAt<string>(0), SubjectPurposeKey, StringComparison.Ordinal)
                ? Task.FromException(new TimeoutException("cache timeout"))
                : Task.CompletedTask);

        // Act
        var renewal = await _sut.RenewConsentAsync(_consentId, "v2", "admin");

        // Assert
        renewal.IsLeft.ShouldBeTrue();
        renewal.IfLeft(error => error.GetCode().IfNone(string.Empty)
            .ShouldBe(ConsentErrors.CacheInvalidationFailedCode));
        _logger.Collector.GetSnapshot().Count(r => r.Id.Id == 8279).ShouldBe(1);
        await _cache.Received(1).RemoveAsync($"consent:{_consentId}", CancellationToken.None);
    }

    private static string StatusOf(Either<EncinaError, Option<ConsentReadModel>> result) =>
        result.Match(
            Right: option => option.Match(Some: model => model.Status.ToString(), None: () => "none"),
            Left: error => $"error:{error.GetCode().IfNone(string.Empty)}");

    private ConsentReadModel CreateReadModel(ConsentStatus status) => new()
    {
        Id = _consentId,
        DataSubjectId = SubjectId,
        Purpose = Purpose,
        Status = status,
        ConsentVersionId = "v1",
        GivenAtUtc = FixedNow.AddDays(-10),
        WithdrawnAtUtc = status == ConsentStatus.Withdrawn ? FixedNow : null,
        Source = "web-form",
        LastModifiedAtUtc = FixedNow,
        LastActAtUtc = FixedNow,
    };

    private static ConsentAggregate CreateActiveAggregate(Guid id) =>
        ConsentAggregate.Grant(
            id,
            dataSubjectId: SubjectId,
            purpose: Purpose,
            consentVersionId: "v1",
            source: "web-form",
            ipAddress: null,
            proofOfConsent: null,
            metadata: new Dictionary<string, object?>(),
            expiresAtUtc: null,
            grantedBy: "admin",
            occurredAtUtc: FixedNow.AddDays(-10));
}

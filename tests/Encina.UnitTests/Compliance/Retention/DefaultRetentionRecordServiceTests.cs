using Encina.Compliance.Retention;
using Encina.Compliance.Retention.Aggregates;
using Encina.Compliance.Retention.Events;
using Encina.Compliance.Retention.Model;
using Encina.Compliance.Retention.ReadModels;
using Encina.Compliance.Retention.Services;
using Encina.Marten;
using Encina.Marten.Projections;
using LanguageExt;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Shouldly;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.Compliance.Retention;

/// <summary>
/// Unit tests for <see cref="DefaultRetentionRecordService"/>.
/// </summary>
public sealed class DefaultRetentionRecordServiceTests
{
    private readonly IAggregateRepository<RetentionRecordAggregate> _repository;
    private readonly IReadModelRepository<RetentionRecordReadModel> _readModelRepository;
    private readonly FakeTimeProvider _timeProvider;
    private readonly ILogger<DefaultRetentionRecordService> _logger;
    private readonly DefaultRetentionRecordService _sut;

    public DefaultRetentionRecordServiceTests()
    {
        _repository = Substitute.For<IAggregateRepository<RetentionRecordAggregate>>();
        _readModelRepository = Substitute.For<IReadModelRepository<RetentionRecordReadModel>>();
        _timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 3, 17, 12, 0, 0, TimeSpan.Zero));
        _logger = NullLogger<DefaultRetentionRecordService>.Instance;

        _sut = new DefaultRetentionRecordService(
            _repository,
            _readModelRepository,
            _timeProvider,
            _logger);
    }

    // ========================================================================
    // Constructor guard tests
    // ========================================================================

    #region Constructor Guards

    [Fact]
    public void Constructor_NullRepository_ThrowsArgumentNullException()
    {
        var act = () => new DefaultRetentionRecordService(
            null!,
            _readModelRepository,
            _timeProvider,
            _logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("repository");
    }

    [Fact]
    public void Constructor_NullReadModelRepository_ThrowsArgumentNullException()
    {
        var act = () => new DefaultRetentionRecordService(
            _repository,
            null!,
            _timeProvider,
            _logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("readModelRepository");
    }

    [Fact]
    public void Constructor_NullTimeProvider_ThrowsArgumentNullException()
    {
        var act = () => new DefaultRetentionRecordService(
            _repository,
            _readModelRepository,
            null!,
            _logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("timeProvider");
    }

    [Fact]
    public void Constructor_NullLogger_ThrowsArgumentNullException()
    {
        var act = () => new DefaultRetentionRecordService(
            _repository,
            _readModelRepository,
            _timeProvider,
            null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    #endregion

    // ========================================================================
    // TrackEntityAsync tests
    // ========================================================================

    #region TrackEntityAsync

    [Fact]
    public async Task TrackRecordAsync_ValidInput_ReturnsRight()
    {
        _repository
            .CreateAsync(Arg.Any<RetentionRecordAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));

        var result = await _sut.TrackEntityAsync(
            entityId: "customer-42",
            dataCategory: "customer-data",
            policyId: Guid.NewGuid(),
            retentionPeriod: TimeSpan.FromDays(365));

        result.IsRight.ShouldBeTrue();
        result.Match(id => id.ShouldNotBe(Guid.Empty), _ => { });
        await _repository.Received(1).CreateAsync(
            Arg.Any<RetentionRecordAggregate>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task TrackRecordAsync_StoreFailure_ReturnsLeft()
    {
        var error = EncinaError.New("store failed");
        _repository
            .CreateAsync(Arg.Any<RetentionRecordAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, Unit>(error));

        var result = await _sut.TrackEntityAsync(
            entityId: "customer-42",
            dataCategory: "customer-data",
            policyId: Guid.NewGuid(),
            retentionPeriod: TimeSpan.FromDays(365));

        result.IsLeft.ShouldBeTrue();
    }

    #endregion

    // ========================================================================
    // MarkExpiredAsync tests
    // ========================================================================

    #region MarkExpiredAsync

    [Fact]
    public async Task MarkExpiredAsync_ValidInput_ReturnsRight()
    {
        var recordId = Guid.NewGuid();
        var aggregate = CreateActiveRecordAggregate(recordId);

        _repository
            .LoadAsync(recordId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, RetentionRecordAggregate>(aggregate));
        _repository
            .SaveAsync(Arg.Any<RetentionRecordAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));

        var result = await _sut.MarkExpiredAsync(recordId);

        result.IsRight.ShouldBeTrue();
        await _repository.Received(1).SaveAsync(
            Arg.Any<RetentionRecordAggregate>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MarkExpiredAsync_RecordNotFound_ReturnsLeft()
    {
        var recordId = Guid.NewGuid();
        _repository
            .LoadAsync(recordId, Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, RetentionRecordAggregate>(EncinaError.New("not found")));

        var result = await _sut.MarkExpiredAsync(recordId);

        result.IsLeft.ShouldBeTrue();
        result.Match(_ => { }, error => error.Message.ShouldContain("not found"));
    }

    [Fact]
    public async Task MarkExpiredAsync_InvalidStateTransition_ReturnsLeft()
    {
        var recordId = Guid.NewGuid();
        // A record already marked as expired cannot be expired again — InvalidOperationException
        var aggregate = CreateExpiredRecordAggregate(recordId);

        _repository
            .LoadAsync(recordId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, RetentionRecordAggregate>(aggregate));

        var result = await _sut.MarkExpiredAsync(recordId);

        result.IsLeft.ShouldBeTrue();
        result.Match(_ => { }, error => error.Message.ShouldContain("Invalid state transition"));
    }

    #endregion

    // ========================================================================
    // HoldRecordAsync tests
    // ========================================================================

    #region HoldRecordAsync

    [Fact]
    public async Task HoldRecordAsync_ValidInput_ReturnsRight()
    {
        var recordId = Guid.NewGuid();
        var legalHoldId = Guid.NewGuid();
        var aggregate = CreateActiveRecordAggregate(recordId);

        _repository
            .LoadAsync(recordId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, RetentionRecordAggregate>(aggregate));
        _repository
            .SaveAsync(Arg.Any<RetentionRecordAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));

        var result = await _sut.HoldRecordAsync(recordId, legalHoldId);

        result.IsRight.ShouldBeTrue();
        await _repository.Received(1).SaveAsync(
            Arg.Any<RetentionRecordAggregate>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HoldRecordAsync_RecordNotFound_ReturnsLeft()
    {
        var recordId = Guid.NewGuid();
        _repository
            .LoadAsync(recordId, Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, RetentionRecordAggregate>(EncinaError.New("not found")));

        var result = await _sut.HoldRecordAsync(recordId, Guid.NewGuid());

        result.IsLeft.ShouldBeTrue();
        result.Match(_ => { }, error => error.Message.ShouldContain("not found"));
    }

    #endregion

    // ========================================================================
    // ReleaseRecordAsync tests
    // ========================================================================

    #region ReleaseRecordAsync

    [Fact]
    public async Task ReleaseRecordAsync_ValidInput_ReturnsRight()
    {
        var recordId = Guid.NewGuid();
        var legalHoldId = Guid.NewGuid();
        var aggregate = CreateHeldRecordAggregate(recordId, legalHoldId);

        _repository
            .LoadAsync(recordId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, RetentionRecordAggregate>(aggregate));
        _repository
            .SaveAsync(Arg.Any<RetentionRecordAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));

        var result = await _sut.ReleaseRecordAsync(recordId, legalHoldId);

        result.IsRight.ShouldBeTrue();
        await _repository.Received(1).SaveAsync(
            Arg.Any<RetentionRecordAggregate>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ReleaseRecordAsync_RecordNotFound_ReturnsLeft()
    {
        var recordId = Guid.NewGuid();
        _repository
            .LoadAsync(recordId, Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, RetentionRecordAggregate>(EncinaError.New("not found")));

        var result = await _sut.ReleaseRecordAsync(recordId, Guid.NewGuid());

        result.IsLeft.ShouldBeTrue();
        result.Match(_ => { }, error => error.Message.ShouldContain("not found"));
    }

    [Fact]
    public async Task ReleaseRecordAsync_ReleasedBeforeExpiry_RestoresActiveUsingTimeProvider()
    {
        var recordId = Guid.NewGuid();
        var legalHoldId = Guid.NewGuid();
        var now = _timeProvider.GetUtcNow();
        var aggregate = RetentionRecordAggregate.Track(
            recordId, "entity-before", "cat", Guid.NewGuid(),
            TimeSpan.FromDays(30), now.AddDays(10), now.AddDays(-20));
        aggregate.Hold(legalHoldId, now.AddDays(-5));
        SetupLoadAndSave(recordId, aggregate);

        var result = await _sut.ReleaseRecordAsync(recordId, legalHoldId);

        result.IsRight.ShouldBeTrue();
        aggregate.Status.ShouldBe(RetentionStatus.Active);
        aggregate.UncommittedEvents.OfType<RetentionRecordReleased>()
            .Last().OccurredAtUtc.ShouldBe(now);
    }

    [Fact]
    public async Task ReleaseRecordAsync_ReleasedAfterExpiry_ResolvesExpiredUsingTimeProvider()
    {
        var recordId = Guid.NewGuid();
        var legalHoldId = Guid.NewGuid();
        var now = _timeProvider.GetUtcNow();
        var aggregate = RetentionRecordAggregate.Track(
            recordId, "entity-after", "cat", Guid.NewGuid(),
            TimeSpan.FromDays(30), now.AddDays(10), now.AddDays(-20));
        aggregate.Hold(legalHoldId, now.AddDays(-5));
        SetupLoadAndSave(recordId, aggregate);

        // Move the fake clock past the expiry before releasing
        _timeProvider.Advance(TimeSpan.FromDays(11));

        var result = await _sut.ReleaseRecordAsync(recordId, legalHoldId);

        result.IsRight.ShouldBeTrue();
        aggregate.Status.ShouldBe(RetentionStatus.Expired);
    }

    [Fact]
    public async Task ReleaseRecordAsync_RecordAlreadyReleased_ReturnsRight_WithoutWriting()
    {
        // The caller selected the record from a stale read model: the aggregate is no longer held.
        var recordId = Guid.NewGuid();
        var legalHoldId = Guid.NewGuid();
        var now = _timeProvider.GetUtcNow();
        var aggregate = RetentionRecordAggregate.Track(
            recordId, "entity-released", "cat", Guid.NewGuid(),
            TimeSpan.FromDays(30), now.AddDays(10), now.AddDays(-20));
        aggregate.Hold(legalHoldId, now.AddDays(-5));
        aggregate.Release(legalHoldId, now.AddDays(-1));
        var eventsBefore = aggregate.UncommittedEvents.Count;
        SetupLoadAndSave(recordId, aggregate);

        var result = await _sut.ReleaseRecordAsync(recordId, legalHoldId);

        result.IsRight.ShouldBeTrue();
        aggregate.UncommittedEvents.Count.ShouldBe(eventsBefore);
        await _repository.DidNotReceive().SaveAsync(Arg.Any<RetentionRecordAggregate>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ReleaseRecordAsync_RecordAlreadyDeleted_ReturnsRight_WithoutWriting()
    {
        var recordId = Guid.NewGuid();
        var now = _timeProvider.GetUtcNow();
        var aggregate = RetentionRecordAggregate.Track(
            recordId, "entity-deleted", "cat", Guid.NewGuid(),
            TimeSpan.FromDays(30), now.AddDays(-1), now.AddDays(-31));
        aggregate.MarkExpired(now.AddHours(-2));
        aggregate.MarkDeleted(now.AddHours(-1));
        SetupLoadAndSave(recordId, aggregate);

        var result = await _sut.ReleaseRecordAsync(recordId, Guid.NewGuid());

        result.IsRight.ShouldBeTrue();
        await _repository.DidNotReceive().SaveAsync(Arg.Any<RetentionRecordAggregate>(), Arg.Any<CancellationToken>());
    }

    private void SetupLoadAndSave(Guid recordId, RetentionRecordAggregate aggregate)
    {
        _repository
            .LoadAsync(recordId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, RetentionRecordAggregate>(aggregate));
        _repository
            .SaveAsync(Arg.Any<RetentionRecordAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));
    }

    #endregion

    // ========================================================================
    // GetExpiredRecordsAsync tests
    // ========================================================================

    #region GetExpiredRecordsAsync

    [Fact]
    public async Task GetExpiredRecordsAsync_ReturnsActivePastExpiryAndExpired_ExcludesOthers()
    {
        var now = _timeProvider.GetUtcNow();
        var activePast = new RetentionRecordReadModel { Id = Guid.NewGuid(), Status = RetentionStatus.Active, ExpiresAtUtc = now.AddDays(-1) };
        var activeAtExpiry = new RetentionRecordReadModel { Id = Guid.NewGuid(), Status = RetentionStatus.Active, ExpiresAtUtc = now };
        var activeFuture = new RetentionRecordReadModel { Id = Guid.NewGuid(), Status = RetentionStatus.Active, ExpiresAtUtc = now.AddDays(1) };
        var expired = new RetentionRecordReadModel { Id = Guid.NewGuid(), Status = RetentionStatus.Expired, ExpiresAtUtc = now.AddDays(-5) };
        var held = new RetentionRecordReadModel { Id = Guid.NewGuid(), Status = RetentionStatus.UnderLegalHold, ExpiresAtUtc = now.AddDays(-5) };
        var deleted = new RetentionRecordReadModel { Id = Guid.NewGuid(), Status = RetentionStatus.Deleted, ExpiresAtUtc = now.AddDays(-5) };
        var all = new List<RetentionRecordReadModel> { activePast, activeAtExpiry, activeFuture, expired, held, deleted };

        // Apply the service's query to an in-memory source so the predicate itself is exercised
        _readModelRepository
            .QueryAsync(Arg.Any<Func<IQueryable<RetentionRecordReadModel>, IQueryable<RetentionRecordReadModel>>>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var query = call.Arg<Func<IQueryable<RetentionRecordReadModel>, IQueryable<RetentionRecordReadModel>>>();
                IReadOnlyList<RetentionRecordReadModel> matched = query(all.AsQueryable()).ToList();
                return Task.FromResult(Right<EncinaError, IReadOnlyList<RetentionRecordReadModel>>(matched));
            });

        var result = await _sut.GetExpiredRecordsAsync();

        var records = result.Match(r => r, _ => throw new InvalidOperationException("Expected Right"));
        records.Select(r => r.Id).ShouldBe([activePast.Id, activeAtExpiry.Id, expired.Id], ignoreOrder: true);
    }

    #endregion

    // ========================================================================
    // MarkDeletedAsync tests
    // ========================================================================

    #region MarkDeletedAsync

    [Fact]
    public async Task MarkDeletedAsync_ValidInput_ReturnsRight()
    {
        var recordId = Guid.NewGuid();
        var aggregate = CreateExpiredRecordAggregate(recordId);

        _repository
            .LoadAsync(recordId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, RetentionRecordAggregate>(aggregate));
        _repository
            .SaveAsync(Arg.Any<RetentionRecordAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));

        var result = await _sut.MarkDeletedAsync(recordId);

        result.IsRight.ShouldBeTrue();
        await _repository.Received(1).SaveAsync(
            Arg.Any<RetentionRecordAggregate>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MarkDeletedAsync_RecordNotFound_ReturnsLeft()
    {
        var recordId = Guid.NewGuid();
        _repository
            .LoadAsync(recordId, Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, RetentionRecordAggregate>(EncinaError.New("not found")));

        var result = await _sut.MarkDeletedAsync(recordId);

        result.IsLeft.ShouldBeTrue();
        result.Match(_ => { }, error => error.Message.ShouldContain("not found"));
    }

    #endregion

    // ========================================================================
    // MarkAnonymizedAsync tests
    // ========================================================================

    #region MarkAnonymizedAsync

    [Fact]
    public async Task MarkAnonymizedAsync_ValidInput_ReturnsRight()
    {
        var recordId = Guid.NewGuid();
        var aggregate = CreateExpiredRecordAggregate(recordId);

        _repository
            .LoadAsync(recordId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, RetentionRecordAggregate>(aggregate));
        _repository
            .SaveAsync(Arg.Any<RetentionRecordAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));

        var result = await _sut.MarkAnonymizedAsync(recordId);

        result.IsRight.ShouldBeTrue();
        await _repository.Received(1).SaveAsync(
            Arg.Any<RetentionRecordAggregate>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MarkAnonymizedAsync_RecordNotFound_ReturnsLeft()
    {
        var recordId = Guid.NewGuid();
        _repository
            .LoadAsync(recordId, Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, RetentionRecordAggregate>(EncinaError.New("not found")));

        var result = await _sut.MarkAnonymizedAsync(recordId);

        result.IsLeft.ShouldBeTrue();
        result.Match(_ => { }, error => error.Message.ShouldContain("not found"));
    }

    #endregion

    // ========================================================================
    // GetRecordAsync tests
    // ========================================================================

    #region GetRecordAsync

    [Fact]
    public async Task GetRecordByIdAsync_Found_ReturnsProjectionReadModel()
    {
        var recordId = Guid.NewGuid();
        var readModel = CreateRecordReadModel(recordId);

        _readModelRepository
            .GetByIdAsync(recordId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, RetentionRecordReadModel>(readModel));

        var result = await _sut.GetRecordAsync(recordId);

        result.IsRight.ShouldBeTrue();
        result.Match(model => model.Id.ShouldBe(recordId), _ => { });
    }

    [Fact]
    public async Task GetRecordByIdAsync_NotFound_ReturnsLeft()
    {
        var recordId = Guid.NewGuid();

        _readModelRepository
            .GetByIdAsync(recordId, Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, RetentionRecordReadModel>(EncinaError.New("not found")));

        var result = await _sut.GetRecordAsync(recordId);

        result.IsLeft.ShouldBeTrue();
        result.Match(_ => { }, error => error.Message.ShouldContain("not found"));
    }

    #endregion

    // ========================================================================
    // GetRecordHistoryAsync tests
    // ========================================================================

    #region GetRecordHistoryAsync

    [Fact]
    public async Task GetRecordHistoryAsync_ReturnsEventHistoryUnavailableError()
    {
        var recordId = Guid.NewGuid();

        var result = await _sut.GetRecordHistoryAsync(recordId);

        result.IsLeft.ShouldBeTrue();
        result.Match(_ => { }, error => error.Message.ShouldContain("not yet available"));
    }

    #endregion

    [Fact]
    public async Task GetRecordsByEntityAsync_ReturnsOnlyThatEntitysRecords()
    {
        var mine = CreateRecordReadModel(Guid.NewGuid());
        var other = CreateRecordReadModel(Guid.NewGuid());
        other.EntityId = "customer-99";
        GivenRecordsInProjection(mine, other);

        var result = await _sut.GetRecordsByEntityAsync("customer-42");

        result.Match(records => records.ShouldBe([mine]), error => throw new InvalidOperationException(error.Message));
    }

    [Fact]
    public async Task GetRecordsByStatusAsync_ReturnsOnlyThatStatus()
    {
        var active = CreateRecordReadModel(Guid.NewGuid());
        var held = CreateRecordReadModel(Guid.NewGuid());
        held.Status = RetentionStatus.UnderLegalHold;
        GivenRecordsInProjection(active, held);

        var result = await _sut.GetRecordsByStatusAsync(RetentionStatus.UnderLegalHold);

        result.Match(records => records.ShouldBe([held]), error => throw new InvalidOperationException(error.Message));
    }

    [Fact]
    public async Task GetRecordsByPolicyAsync_ReturnsOnlyThatPolicysRecords()
    {
        var mine = CreateRecordReadModel(Guid.NewGuid());
        var other = CreateRecordReadModel(Guid.NewGuid());
        GivenRecordsInProjection(mine, other);

        var result = await _sut.GetRecordsByPolicyAsync(mine.PolicyId);

        result.Match(records => records.ShouldBe([mine]), error => throw new InvalidOperationException(error.Message));
    }

    private void GivenRecordsInProjection(params RetentionRecordReadModel[] records) =>
        _readModelRepository
            .QueryAsync(
                Arg.Any<Func<IQueryable<RetentionRecordReadModel>, IQueryable<RetentionRecordReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(call => Right<EncinaError, IReadOnlyList<RetentionRecordReadModel>>(
                call.Arg<Func<IQueryable<RetentionRecordReadModel>, IQueryable<RetentionRecordReadModel>>>()(
                    records.AsQueryable()).ToList()));

    // ========================================================================
    // Helpers
    // ========================================================================

    private RetentionRecordAggregate CreateActiveRecordAggregate(Guid id)
    {
        var now = _timeProvider.GetUtcNow();
        return RetentionRecordAggregate.Track(
            id,
            entityId: "customer-42",
            dataCategory: "customer-data",
            policyId: Guid.NewGuid(),
            retentionPeriod: TimeSpan.FromDays(365),
            expiresAtUtc: now.AddDays(365),
            occurredAtUtc: now);
    }

    private RetentionRecordAggregate CreateExpiredRecordAggregate(Guid id)
    {
        var now = _timeProvider.GetUtcNow();
        var aggregate = RetentionRecordAggregate.Track(
            id,
            entityId: "customer-42",
            dataCategory: "customer-data",
            policyId: Guid.NewGuid(),
            retentionPeriod: TimeSpan.FromDays(365),
            expiresAtUtc: now.AddDays(-1),
            occurredAtUtc: now.AddDays(-366));
        aggregate.MarkExpired(now);
        return aggregate;
    }

    private RetentionRecordAggregate CreateHeldRecordAggregate(Guid id, Guid legalHoldId)
    {
        var aggregate = CreateActiveRecordAggregate(id);
        aggregate.Hold(legalHoldId, _timeProvider.GetUtcNow());
        return aggregate;
    }

    private static RetentionRecordReadModel CreateRecordReadModel(Guid id)
    {
        return new RetentionRecordReadModel
        {
            Id = id,
            EntityId = "customer-42",
            DataCategory = "customer-data",
            PolicyId = Guid.NewGuid(),
            RetentionPeriod = TimeSpan.FromDays(365),
            Status = RetentionStatus.Active,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddDays(365),
            CreatedAtUtc = DateTimeOffset.UtcNow,
            LastModifiedAtUtc = DateTimeOffset.UtcNow,
            Version = 1
        };
    }
}

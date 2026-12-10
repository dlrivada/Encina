using Encina.Compliance.Retention;
using Encina.Compliance.Retention.Abstractions;
using Encina.Compliance.Retention.Aggregates;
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
/// Unit tests for <see cref="DefaultLegalHoldService"/>.
/// </summary>
public sealed class DefaultLegalHoldServiceTests
{
    private readonly IAggregateRepository<LegalHoldAggregate> _repository;
    private readonly IReadModelRepository<LegalHoldReadModel> _readModelRepository;
    private readonly IReadModelRepository<RetentionRecordReadModel> _recordReadModelRepository;
    private readonly IRetentionRecordService _retentionRecordService;
    private readonly FakeTimeProvider _timeProvider;
    private readonly ILogger<DefaultLegalHoldService> _logger;
    private readonly DefaultLegalHoldService _sut;

    public DefaultLegalHoldServiceTests()
    {
        _repository = Substitute.For<IAggregateRepository<LegalHoldAggregate>>();
        _readModelRepository = Substitute.For<IReadModelRepository<LegalHoldReadModel>>();
        _recordReadModelRepository = Substitute.For<IReadModelRepository<RetentionRecordReadModel>>();
        _retentionRecordService = Substitute.For<IRetentionRecordService>();
        _timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 3, 17, 12, 0, 0, TimeSpan.Zero));
        _logger = NullLogger<DefaultLegalHoldService>.Instance;

        _sut = new DefaultLegalHoldService(
            _repository,
            _readModelRepository,
            _recordReadModelRepository,
            _retentionRecordService,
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
        var act = () => new DefaultLegalHoldService(
            null!,
            _readModelRepository,
            _recordReadModelRepository,
            _retentionRecordService,
            _timeProvider,
            _logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("repository");
    }

    [Fact]
    public void Constructor_NullReadModelRepository_ThrowsArgumentNullException()
    {
        var act = () => new DefaultLegalHoldService(
            _repository,
            null!,
            _recordReadModelRepository,
            _retentionRecordService,
            _timeProvider,
            _logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("readModelRepository");
    }

    [Fact]
    public void Constructor_NullRecordReadModelRepository_ThrowsArgumentNullException()
    {
        var act = () => new DefaultLegalHoldService(
            _repository,
            _readModelRepository,
            null!,
            _retentionRecordService,
            _timeProvider,
            _logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("recordReadModelRepository");
    }

    [Fact]
    public void Constructor_NullRetentionRecordService_ThrowsArgumentNullException()
    {
        var act = () => new DefaultLegalHoldService(
            _repository,
            _readModelRepository,
            _recordReadModelRepository,
            null!,
            _timeProvider,
            _logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("retentionRecordService");
    }

    [Fact]
    public void Constructor_NullTimeProvider_ThrowsArgumentNullException()
    {
        var act = () => new DefaultLegalHoldService(
            _repository,
            _readModelRepository,
            _recordReadModelRepository,
            _retentionRecordService,
            null!,
            _logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("timeProvider");
    }

    [Fact]
    public void Constructor_NullLogger_ThrowsArgumentNullException()
    {
        var act = () => new DefaultLegalHoldService(
            _repository,
            _readModelRepository,
            _recordReadModelRepository,
            _retentionRecordService,
            _timeProvider,
            null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    #endregion

    // ========================================================================
    // PlaceHoldAsync tests
    // ========================================================================

    #region PlaceHoldAsync

    [Fact]
    public async Task PlaceHoldAsync_ValidInput_ReturnsRight()
    {
        _repository
            .CreateAsync(Arg.Any<LegalHoldAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));

        // Cascade query: no records for entity (cascade is best-effort)
        _recordReadModelRepository
            .QueryAsync(
                Arg.Any<Func<IQueryable<RetentionRecordReadModel>, IQueryable<RetentionRecordReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, IReadOnlyList<RetentionRecordReadModel>>(
                new List<RetentionRecordReadModel>()));

        var result = await _sut.PlaceHoldAsync(
            entityId: "customer-42",
            reason: "Ongoing litigation - Case #12345",
            appliedByUserId: "legal-counsel-1");

        result.IsRight.ShouldBeTrue();
        result.Match(id => id.ShouldNotBe(Guid.Empty), _ => { });
        await _repository.Received(1).CreateAsync(
            Arg.Any<LegalHoldAggregate>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PlaceHoldAsync_StoreFailure_ReturnsLeft()
    {
        var error = EncinaError.New("store failed");
        _repository
            .CreateAsync(Arg.Any<LegalHoldAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, Unit>(error));

        var result = await _sut.PlaceHoldAsync(
            entityId: "customer-42",
            reason: "Litigation hold",
            appliedByUserId: "legal-counsel-1");

        result.IsLeft.ShouldBeTrue();
    }

    [Fact]
    public async Task PlaceHoldAsync_WithAffectedRecords_CascadesHoldToRecords()
    {
        var record1 = CreateRecordReadModel(Guid.NewGuid(), "customer-42");
        var record2 = CreateRecordReadModel(Guid.NewGuid(), "customer-42");
        var records = new List<RetentionRecordReadModel> { record1, record2 };

        _repository
            .CreateAsync(Arg.Any<LegalHoldAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));

        _recordReadModelRepository
            .QueryAsync(
                Arg.Any<Func<IQueryable<RetentionRecordReadModel>, IQueryable<RetentionRecordReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, IReadOnlyList<RetentionRecordReadModel>>(records));

        _retentionRecordService
            .HoldRecordAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));

        var result = await _sut.PlaceHoldAsync(
            entityId: "customer-42",
            reason: "Litigation hold",
            appliedByUserId: "legal-counsel-1");

        result.IsRight.ShouldBeTrue();
        await _retentionRecordService.Received(2).HoldRecordAsync(
            Arg.Any<Guid>(),
            Arg.Any<Guid>(),
            Arg.Any<CancellationToken>());
    }

    // ------------------------------------------------------------------------
    // Placement cascade failures (#1184)
    // ------------------------------------------------------------------------

    [Fact]
    public async Task PlaceHoldAsync_HoldRecordReturnsLeft_ReturnsHoldPlacementIncomplete_ListingTheFailedRecord_ButStillHoldsTheOthers()
    {
        var held = CreateRecordReadModel(Guid.NewGuid(), "customer-42");
        var failing = CreateRecordReadModel(Guid.NewGuid(), "customer-42");
        GivenPlaceSucceeds();
        GivenRecordsToHold(held, failing);
        _retentionRecordService
            .HoldRecordAsync(held.Id, Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));
        _retentionRecordService
            .HoldRecordAsync(failing.Id, Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, Unit>(EncinaError.New("event store down")));

        var result = await _sut.PlaceHoldAsync(
            entityId: "customer-42", reason: "Litigation hold", appliedByUserId: "legal-counsel-1");

        var error = result.Match(_ => throw new InvalidOperationException("Expected Left"), e => e);
        error.GetCode().Match(c => c, () => string.Empty).ShouldBe(RetentionErrors.HoldPlacementIncompleteCode);
        FailedRecordIds(error).ShouldBe([failing.Id.ToString()]);
        // The hold itself is still placed; only the cascade is incomplete.
        await _repository.Received(1).CreateAsync(Arg.Any<LegalHoldAggregate>(), Arg.Any<CancellationToken>());
        // The other record is still held: one failure does not stop the others.
        await _retentionRecordService.Received(1).HoldRecordAsync(held.Id, Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PlaceHoldAsync_HoldRecordThrows_ReturnsHoldPlacementIncomplete_AndHoldsTheRest()
    {
        var throwing = CreateRecordReadModel(Guid.NewGuid(), "customer-42");
        var held = CreateRecordReadModel(Guid.NewGuid(), "customer-42");
        GivenPlaceSucceeds();
        GivenRecordsToHold(throwing, held);
        _retentionRecordService
            .HoldRecordAsync(held.Id, Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));
#pragma warning disable CA2012 // NSubstitute mock setup for ValueTask-returning method
        _retentionRecordService
            .HoldRecordAsync(throwing.Id, Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns<ValueTask<Either<EncinaError, Unit>>>(_ => throw new InvalidOperationException("event store down"));
#pragma warning restore CA2012

        var result = await _sut.PlaceHoldAsync(
            entityId: "customer-42", reason: "Litigation hold", appliedByUserId: "legal-counsel-1");

        var error = result.Match(_ => throw new InvalidOperationException("Expected Left"), e => e);
        error.GetCode().Match(c => c, () => string.Empty).ShouldBe(RetentionErrors.HoldPlacementIncompleteCode);
        FailedRecordIds(error).ShouldBe([throwing.Id.ToString()]);
        await _retentionRecordService.Received(1).HoldRecordAsync(held.Id, Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PlaceHoldAsync_RecordsQueryReturnsLeft_ReturnsHoldPlacementIncomplete_HoldsNothing()
    {
        GivenPlaceSucceeds();
        _recordReadModelRepository
            .QueryAsync(
                Arg.Any<Func<IQueryable<RetentionRecordReadModel>, IQueryable<RetentionRecordReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, IReadOnlyList<RetentionRecordReadModel>>(EncinaError.New("records store down")));

        var result = await _sut.PlaceHoldAsync(
            entityId: "customer-42", reason: "Litigation hold", appliedByUserId: "legal-counsel-1");

        result.Match(_ => string.Empty, e => e.GetCode().Match(c => c, () => string.Empty))
            .ShouldBe(RetentionErrors.HoldPlacementIncompleteCode);
        await _retentionRecordService.DidNotReceive()
            .HoldRecordAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PlaceHoldAsync_HoldFailsThenRetried_SecondCallHoldsOnlyTheRemainingRecord()
    {
        var record = CreateRecordReadModel(Guid.NewGuid(), "customer-42");
        GivenPlaceSucceeds();
        GivenRecordsToHold(record);
        _retentionRecordService
            .HoldRecordAsync(record.Id, Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(
                Left<EncinaError, Unit>(EncinaError.New("transient")),
                Right<EncinaError, Unit>(Unit.Default));

        var first = await _sut.PlaceHoldAsync(
            entityId: "customer-42", reason: "Litigation hold", appliedByUserId: "legal-counsel-1");
        var second = await _sut.PlaceHoldAsync(
            entityId: "customer-42", reason: "Litigation hold", appliedByUserId: "legal-counsel-1");

        first.IsLeft.ShouldBeTrue();
        second.IsRight.ShouldBeTrue();
        // A new hold aggregate is placed each call.
        await _repository.Received(2).CreateAsync(Arg.Any<LegalHoldAggregate>(), Arg.Any<CancellationToken>());
        await _retentionRecordService.Received(2).HoldRecordAsync(record.Id, Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PlaceHoldAsync_RecordsQuery_ExcludesRecordsAlreadyUnderLegalHold()
    {
        // A retry must only attempt records not yet held, so records already UnderLegalHold are
        // excluded from the cascade query.
        GivenPlaceSucceeds();
        Func<IQueryable<RetentionRecordReadModel>, IQueryable<RetentionRecordReadModel>>? query = null;
        _recordReadModelRepository
            .QueryAsync(
                Arg.Do<Func<IQueryable<RetentionRecordReadModel>, IQueryable<RetentionRecordReadModel>>>(q => query = q),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, IReadOnlyList<RetentionRecordReadModel>>(new List<RetentionRecordReadModel>()));

        await _sut.PlaceHoldAsync(
            entityId: "customer-42", reason: "Litigation hold", appliedByUserId: "legal-counsel-1");

        query.ShouldNotBeNull();
        var active = CreateRecordReadModel(Guid.NewGuid(), "customer-42");
        var held = CreateRecordReadModel(Guid.NewGuid(), "customer-42", RetentionStatus.UnderLegalHold);
        var deleted = CreateRecordReadModel(Guid.NewGuid(), "customer-42", RetentionStatus.Deleted);
        query(new[] { active, held, deleted }.AsQueryable()).ShouldBe([active]);
    }

    #endregion

    // ========================================================================
    // LiftHoldAsync tests
    // ========================================================================

    #region LiftHoldAsync

    [Fact]
    public async Task LiftHoldAsync_ValidInput_ReturnsRight()
    {
        var holdId = Guid.NewGuid();
        var aggregate = CreateHoldAggregate(holdId, "customer-42");

        _repository
            .LoadAsync(holdId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, LegalHoldAggregate>(aggregate));
        _repository
            .SaveAsync(Arg.Any<LegalHoldAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));

        // No other active holds remain after lifting
        _readModelRepository
            .QueryAsync(
                Arg.Any<Func<IQueryable<LegalHoldReadModel>, IQueryable<LegalHoldReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, IReadOnlyList<LegalHoldReadModel>>(
                new List<LegalHoldReadModel>()));

        // No held records to release
        _recordReadModelRepository
            .QueryAsync(
                Arg.Any<Func<IQueryable<RetentionRecordReadModel>, IQueryable<RetentionRecordReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, IReadOnlyList<RetentionRecordReadModel>>(
                new List<RetentionRecordReadModel>()));

        var result = await _sut.LiftHoldAsync(holdId, releasedByUserId: "legal-counsel-1");

        result.IsRight.ShouldBeTrue();
        await _repository.Received(1).SaveAsync(
            Arg.Any<LegalHoldAggregate>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LiftHoldAsync_HoldNotFound_ReturnsLeft()
    {
        var holdId = Guid.NewGuid();
        _repository
            .LoadAsync(holdId, Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, LegalHoldAggregate>(EncinaError.New("not found")));

        var result = await _sut.LiftHoldAsync(holdId, releasedByUserId: "legal-counsel-1");

        result.IsLeft.ShouldBeTrue();
        result.Match(_ => { }, error => error.Message.ShouldContain("not found"));
    }

    [Fact]
    public async Task LiftHoldAsync_AlreadyLifted_DoesNotLiftAgain_RetriesReleaseOfHeldRecords()
    {
        var holdId = Guid.NewGuid();
        var aggregate = CreateLiftedHoldAggregate(holdId, "customer-42");
        var stillHeld = CreateRecordReadModel(Guid.NewGuid(), "customer-42");
        GivenHoldLoads(aggregate);
        GivenNoOtherActiveHolds();
        GivenHeldRecords(stillHeld);
        GivenReleaseSucceeds();

        var result = await _sut.LiftHoldAsync(holdId, releasedByUserId: "legal-counsel-2");

        result.IsRight.ShouldBeTrue();
        await _repository.DidNotReceive().SaveAsync(Arg.Any<LegalHoldAggregate>(), Arg.Any<CancellationToken>());
        await _retentionRecordService.Received(1).ReleaseRecordAsync(stillHeld.Id, holdId, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task LiftHoldAsync_MissingReleasedByUserId_ReturnsInvalidParameter_LiftsAndReleasesNothing(string? releasedByUserId)
    {
        var holdId = Guid.NewGuid();
        GivenHoldLoads(CreateLiftedHoldAggregate(holdId, "customer-42"));
        GivenNoOtherActiveHolds();
        GivenHeldRecords(CreateRecordReadModel(Guid.NewGuid(), "customer-42"));
        GivenReleaseSucceeds();

        var result = await _sut.LiftHoldAsync(holdId, releasedByUserId!);

        result.Match(_ => string.Empty, e => e.GetCode().Match(c => c, () => string.Empty))
            .ShouldBe(RetentionErrors.InvalidParameterCode);
        await _repository.DidNotReceive().LoadAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
        await _repository.DidNotReceive().SaveAsync(Arg.Any<LegalHoldAggregate>(), Arg.Any<CancellationToken>());
        await _retentionRecordService.DidNotReceive()
            .ReleaseRecordAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LiftHoldAsync_AlreadyLifted_LogsTheRetryingUser_AndReleasesWithTheLiftedHoldId()
    {
        var holdId = Guid.NewGuid();
        var stillHeld = CreateRecordReadModel(Guid.NewGuid(), "customer-42");
        GivenHoldLoads(CreateLiftedHoldAggregate(holdId, "customer-42"));
        GivenNoOtherActiveHolds();
        GivenHeldRecords(stillHeld);
        GivenReleaseSucceeds();
        var logger = new Microsoft.Extensions.Logging.Testing.FakeLogger<DefaultLegalHoldService>();
        var sut = new DefaultLegalHoldService(
            _repository, _readModelRepository, _recordReadModelRepository, _retentionRecordService,
            _timeProvider, logger);

        var result = await sut.LiftHoldAsync(holdId, releasedByUserId: "legal-counsel-2");

        result.IsRight.ShouldBeTrue();
        var retried = logger.Collector.GetSnapshot().Single(r => r.Id.Id == 8590);
        retried.GetStructuredStateValue("RetriedByUserId").ShouldBe("legal-counsel-2");
        retried.GetStructuredStateValue("HoldId").ShouldBe(holdId.ToString());
        await _retentionRecordService.Received(1).ReleaseRecordAsync(stillHeld.Id, holdId, Arg.Any<CancellationToken>());
        await _retentionRecordService.DidNotReceive()
            .ReleaseRecordAsync(Arg.Any<Guid>(), Arg.Is<Guid>(id => id != holdId), Arg.Any<CancellationToken>());
    }

    // ------------------------------------------------------------------------
    // Release failures (#1161)
    // ------------------------------------------------------------------------

    [Fact]
    public async Task LiftHoldAsync_ReleaseRecordReturnsLeft_ReturnsHoldReleaseIncomplete_ListingTheFailedRecord()
    {
        var holdId = Guid.NewGuid();
        var released = CreateRecordReadModel(Guid.NewGuid(), "customer-42");
        var failing = CreateRecordReadModel(Guid.NewGuid(), "customer-42");
        GivenHoldLoads(CreateHoldAggregate(holdId, "customer-42"));
        GivenSaveSucceeds();
        GivenNoOtherActiveHolds();
        GivenHeldRecords(released, failing);
        GivenReleaseSucceeds();
        // A genuine failure (a record already released is not one: ReleaseRecordAsync is idempotent and
        // returns Right for it, see DefaultRetentionRecordServiceTests).
        _retentionRecordService
            .ReleaseRecordAsync(failing.Id, holdId, Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, Unit>(EncinaError.New("event store down")));

        var result = await _sut.LiftHoldAsync(holdId, releasedByUserId: "legal-counsel-1");

        var error = result.Match(_ => throw new InvalidOperationException("Expected Left"), e => e);
        error.GetCode().Match(c => c, () => string.Empty).ShouldBe(RetentionErrors.HoldReleaseIncompleteCode);
        FailedRecordIds(error).ShouldBe([failing.Id.ToString()]);
        // The other record is still released: one failure does not stop the others.
        await _retentionRecordService.Received(1).ReleaseRecordAsync(released.Id, holdId, Arg.Any<CancellationToken>());
        // The hold itself is lifted.
        await _repository.Received(1).SaveAsync(Arg.Any<LegalHoldAggregate>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LiftHoldAsync_ReleaseRecordThrows_ReturnsHoldReleaseIncomplete_AndReleasesTheRest()
    {
        var holdId = Guid.NewGuid();
        var throwing = CreateRecordReadModel(Guid.NewGuid(), "customer-42");
        var released = CreateRecordReadModel(Guid.NewGuid(), "customer-42");
        GivenHoldLoads(CreateHoldAggregate(holdId, "customer-42"));
        GivenSaveSucceeds();
        GivenNoOtherActiveHolds();
        GivenHeldRecords(throwing, released);
        GivenReleaseSucceeds();
#pragma warning disable CA2012 // NSubstitute mock setup for ValueTask-returning method
        _retentionRecordService
            .ReleaseRecordAsync(throwing.Id, holdId, Arg.Any<CancellationToken>())
            .Returns<ValueTask<Either<EncinaError, Unit>>>(_ => throw new InvalidOperationException("event store down"));
#pragma warning restore CA2012

        var result = await _sut.LiftHoldAsync(holdId, releasedByUserId: "legal-counsel-1");

        var error = result.Match(_ => throw new InvalidOperationException("Expected Left"), e => e);
        error.GetCode().Match(c => c, () => string.Empty).ShouldBe(RetentionErrors.HoldReleaseIncompleteCode);
        FailedRecordIds(error).ShouldBe([throwing.Id.ToString()]);
        await _retentionRecordService.Received(1).ReleaseRecordAsync(released.Id, holdId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LiftHoldAsync_ReleaseFailsThenRetried_SecondCallReleasesTheRemainingRecord()
    {
        var holdId = Guid.NewGuid();
        var aggregate = CreateHoldAggregate(holdId, "customer-42");
        var record = CreateRecordReadModel(Guid.NewGuid(), "customer-42");
        GivenHoldLoads(aggregate);
        GivenSaveSucceeds();
        GivenNoOtherActiveHolds();
        GivenHeldRecords(record);
        _retentionRecordService
            .ReleaseRecordAsync(record.Id, holdId, Arg.Any<CancellationToken>())
            .Returns(
                Left<EncinaError, Unit>(EncinaError.New("transient")),
                Right<EncinaError, Unit>(Unit.Default));

        var first = await _sut.LiftHoldAsync(holdId, releasedByUserId: "legal-counsel-1");
        var second = await _sut.LiftHoldAsync(holdId, releasedByUserId: "legal-counsel-1");

        first.IsLeft.ShouldBeTrue();
        second.IsRight.ShouldBeTrue();
        // Lifted once (the aggregate is inactive after the first call), released on the retry.
        await _repository.Received(1).SaveAsync(Arg.Any<LegalHoldAggregate>(), Arg.Any<CancellationToken>());
        await _retentionRecordService.Received(2).ReleaseRecordAsync(record.Id, holdId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LiftHoldAsync_OtherHoldsCheckReturnsLeft_FailsClosed_ReleasesNothing()
    {
        var holdId = Guid.NewGuid();
        GivenHoldLoads(CreateHoldAggregate(holdId, "customer-42"));
        GivenSaveSucceeds();
        GivenHeldRecords(CreateRecordReadModel(Guid.NewGuid(), "customer-42"));
        _readModelRepository
            .QueryAsync(
                Arg.Any<Func<IQueryable<LegalHoldReadModel>, IQueryable<LegalHoldReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, IReadOnlyList<LegalHoldReadModel>>(EncinaError.New("read model store down")));

        var result = await _sut.LiftHoldAsync(holdId, releasedByUserId: "legal-counsel-1");

        var error = result.Match(_ => throw new InvalidOperationException("Expected Left"), e => e);
        error.GetCode().Match(c => c, () => string.Empty).ShouldBe(RetentionErrors.HoldReleaseIncompleteCode);
        FailedRecordIds(error).ShouldBeEmpty();
        await _retentionRecordService.DidNotReceive()
            .ReleaseRecordAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LiftHoldAsync_OtherHoldsCheckThrows_FailsClosed_ReleasesNothing()
    {
        var holdId = Guid.NewGuid();
        GivenHoldLoads(CreateHoldAggregate(holdId, "customer-42"));
        GivenSaveSucceeds();
        GivenHeldRecords(CreateRecordReadModel(Guid.NewGuid(), "customer-42"));
#pragma warning disable CA2012 // NSubstitute mock setup for ValueTask-returning method
        _readModelRepository
            .QueryAsync(
                Arg.Any<Func<IQueryable<LegalHoldReadModel>, IQueryable<LegalHoldReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns<Task<Either<EncinaError, IReadOnlyList<LegalHoldReadModel>>>>(
                _ => throw new InvalidOperationException("read model store down"));
#pragma warning restore CA2012

        var result = await _sut.LiftHoldAsync(holdId, releasedByUserId: "legal-counsel-1");

        result.Match(_ => string.Empty, e => e.GetCode().Match(c => c, () => string.Empty))
            .ShouldBe(RetentionErrors.HoldReleaseIncompleteCode);
        await _retentionRecordService.DidNotReceive()
            .ReleaseRecordAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LiftHoldAsync_HeldRecordsQueryReturnsLeft_ReturnsHoldReleaseIncomplete()
    {
        var holdId = Guid.NewGuid();
        GivenHoldLoads(CreateHoldAggregate(holdId, "customer-42"));
        GivenSaveSucceeds();
        GivenNoOtherActiveHolds();
        _recordReadModelRepository
            .QueryAsync(
                Arg.Any<Func<IQueryable<RetentionRecordReadModel>, IQueryable<RetentionRecordReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, IReadOnlyList<RetentionRecordReadModel>>(EncinaError.New("records store down")));

        var result = await _sut.LiftHoldAsync(holdId, releasedByUserId: "legal-counsel-1");

        result.Match(_ => string.Empty, e => e.GetCode().Match(c => c, () => string.Empty))
            .ShouldBe(RetentionErrors.HoldReleaseIncompleteCode);
    }

    [Fact]
    public async Task LiftHoldAsync_OtherHoldsQuery_ExcludesTheHoldBeingLifted()
    {
        // Even if the read model of the lifted hold still shows it active (projection lag), it must
        // not count as "another hold", or the records would never be released.
        var holdId = Guid.NewGuid();
        GivenHoldLoads(CreateHoldAggregate(holdId, "customer-42"));
        GivenSaveSucceeds();
        GivenHeldRecords();
        Func<IQueryable<LegalHoldReadModel>, IQueryable<LegalHoldReadModel>>? query = null;
        _readModelRepository
            .QueryAsync(
                Arg.Do<Func<IQueryable<LegalHoldReadModel>, IQueryable<LegalHoldReadModel>>>(q => query = q),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, IReadOnlyList<LegalHoldReadModel>>(new List<LegalHoldReadModel>()));

        await _sut.LiftHoldAsync(holdId, releasedByUserId: "legal-counsel-1");

        query.ShouldNotBeNull();
        var itself = CreateHoldReadModel(holdId, "customer-42");
        var other = CreateHoldReadModel(Guid.NewGuid(), "customer-42");
        var otherEntity = CreateHoldReadModel(Guid.NewGuid(), "customer-99");
        query(new[] { itself, other, otherEntity }.AsQueryable()).ShouldBe([other]);
    }

    [Fact]
    public async Task LiftHoldAsync_OtherActiveHoldsRemain_DoesNotReleaseRecords()
    {
        var holdId = Guid.NewGuid();
        var aggregate = CreateHoldAggregate(holdId, "customer-42");
        var otherActiveHold = CreateHoldReadModel(Guid.NewGuid(), "customer-42");

        _repository
            .LoadAsync(holdId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, LegalHoldAggregate>(aggregate));
        _repository
            .SaveAsync(Arg.Any<LegalHoldAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));

        // Another active hold remains for the same entity
        _readModelRepository
            .QueryAsync(
                Arg.Any<Func<IQueryable<LegalHoldReadModel>, IQueryable<LegalHoldReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, IReadOnlyList<LegalHoldReadModel>>(
                new List<LegalHoldReadModel> { otherActiveHold }));

        var result = await _sut.LiftHoldAsync(holdId, releasedByUserId: "legal-counsel-1");

        result.IsRight.ShouldBeTrue();

        // Records must NOT be released because another hold is still active
        await _retentionRecordService
            .DidNotReceive()
            .ReleaseRecordAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    #endregion

    // ========================================================================
    // GetHoldAsync tests
    // ========================================================================

    #region GetHoldAsync

    [Fact]
    public async Task GetHoldByIdAsync_Found_ReturnsProjectionReadModel()
    {
        var holdId = Guid.NewGuid();
        var readModel = CreateHoldReadModel(holdId, "customer-42");

        _readModelRepository
            .GetByIdAsync(holdId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, LegalHoldReadModel>(readModel));

        var result = await _sut.GetHoldAsync(holdId);

        result.IsRight.ShouldBeTrue();
        result.Match(model => model.Id.ShouldBe(holdId), _ => { });
    }

    [Fact]
    public async Task GetHoldByIdAsync_NotFound_ReturnsLeft()
    {
        var holdId = Guid.NewGuid();

        _readModelRepository
            .GetByIdAsync(holdId, Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, LegalHoldReadModel>(EncinaError.New("not found")));

        var result = await _sut.GetHoldAsync(holdId);

        result.IsLeft.ShouldBeTrue();
        result.Match(_ => { }, error => error.Message.ShouldContain("not found"));
    }

    #endregion

    // ========================================================================
    // GetActiveHoldsForEntityAsync tests
    // ========================================================================

    #region GetActiveHoldsForEntityAsync

    [Fact]
    public async Task GetActiveHoldsForEntityAsync_ReturnsHolds()
    {
        const string entityId = "customer-42";
        var hold1 = CreateHoldReadModel(Guid.NewGuid(), entityId);
        var hold2 = CreateHoldReadModel(Guid.NewGuid(), entityId);
        var holds = new List<LegalHoldReadModel> { hold1, hold2 };

        _readModelRepository
            .QueryAsync(
                Arg.Any<Func<IQueryable<LegalHoldReadModel>, IQueryable<LegalHoldReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, IReadOnlyList<LegalHoldReadModel>>(holds));

        var result = await _sut.GetActiveHoldsForEntityAsync(entityId);

        result.IsRight.ShouldBeTrue();
        result.Match(list => list.Count.ShouldBe(2), _ => { });
    }

    [Fact]
    public async Task GetActiveHoldsForEntityAsync_NoHolds_ReturnsEmptyList()
    {
        const string entityId = "customer-99";

        _readModelRepository
            .QueryAsync(
                Arg.Any<Func<IQueryable<LegalHoldReadModel>, IQueryable<LegalHoldReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, IReadOnlyList<LegalHoldReadModel>>(
                new List<LegalHoldReadModel>()));

        var result = await _sut.GetActiveHoldsForEntityAsync(entityId);

        result.IsRight.ShouldBeTrue();
        result.Match(list => list.ShouldBeEmpty(), _ => { });
    }

    #endregion

    // ========================================================================
    // GetHoldHistoryAsync tests
    // ========================================================================

    #region GetHoldHistoryAsync

    [Fact]
    public async Task GetHoldHistoryAsync_ReturnsEventHistoryUnavailableError()
    {
        var holdId = Guid.NewGuid();

        var result = await _sut.GetHoldHistoryAsync(holdId);

        result.IsLeft.ShouldBeTrue();
        result.Match(_ => { }, error => error.Message.ShouldContain("not yet available"));
    }

    #endregion

    // ========================================================================
    // Helpers
    // ========================================================================

    private LegalHoldAggregate CreateHoldAggregate(Guid id, string entityId)
    {
        return LegalHoldAggregate.Place(
            id,
            entityId: entityId,
            reason: "Ongoing litigation - Case #12345",
            appliedByUserId: "legal-counsel-1",
            appliedAtUtc: _timeProvider.GetUtcNow());
    }

    private void GivenHoldLoads(LegalHoldAggregate aggregate) =>
        _repository
            .LoadAsync(aggregate.Id, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, LegalHoldAggregate>(aggregate));

    private void GivenSaveSucceeds() =>
        _repository
            .SaveAsync(Arg.Any<LegalHoldAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));

    private void GivenNoOtherActiveHolds() =>
        _readModelRepository
            .QueryAsync(
                Arg.Any<Func<IQueryable<LegalHoldReadModel>, IQueryable<LegalHoldReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, IReadOnlyList<LegalHoldReadModel>>(new List<LegalHoldReadModel>()));

    private void GivenHeldRecords(params RetentionRecordReadModel[] records) =>
        _recordReadModelRepository
            .QueryAsync(
                Arg.Any<Func<IQueryable<RetentionRecordReadModel>, IQueryable<RetentionRecordReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, IReadOnlyList<RetentionRecordReadModel>>(records));

    private void GivenReleaseSucceeds() =>
        _retentionRecordService
            .ReleaseRecordAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));

    private void GivenPlaceSucceeds() =>
        _repository
            .CreateAsync(Arg.Any<LegalHoldAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));

    private void GivenRecordsToHold(params RetentionRecordReadModel[] records) =>
        _recordReadModelRepository
            .QueryAsync(
                Arg.Any<Func<IQueryable<RetentionRecordReadModel>, IQueryable<RetentionRecordReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, IReadOnlyList<RetentionRecordReadModel>>(records));

    [Fact]
    public async Task GetAllActiveHoldsAsync_QueriesOnlyActiveHolds()
    {
        var active = CreateHoldReadModel(Guid.NewGuid(), "customer-42");
        var lifted = CreateHoldReadModel(Guid.NewGuid(), "customer-42");
        lifted.IsActive = false;
        GivenHoldsInProjection(active, lifted);

        var result = await _sut.GetAllActiveHoldsAsync();

        result.Match(holds => holds.ShouldBe([active]), error => throw new InvalidOperationException(error.Message));
    }

    [Theory]
    [InlineData("customer-42", true)]
    [InlineData("customer-99", false)]
    public async Task HasActiveHoldsAsync_ReflectsTheProjection(string entityId, bool expected)
    {
        GivenHoldsInProjection(CreateHoldReadModel(Guid.NewGuid(), "customer-42"));

        var result = await _sut.HasActiveHoldsAsync(entityId);

        result.Match(has => has.ShouldBe(expected), error => throw new InvalidOperationException(error.Message));
    }

    [Fact]
    public async Task LiftHoldAsync_SaveFails_ReturnsTheErrorAndReleasesNothing()
    {
        var holdId = Guid.NewGuid();
        GivenHoldLoads(CreateHoldAggregate(holdId, "customer-42"));
        _repository
            .SaveAsync(Arg.Any<LegalHoldAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, Unit>(EncinaError.New("event store down")));

        var result = await _sut.LiftHoldAsync(holdId, releasedByUserId: "legal-counsel-1");

        result.IsLeft.ShouldBeTrue();
        await _retentionRecordService.DidNotReceive()
            .ReleaseRecordAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    private void GivenHoldsInProjection(params LegalHoldReadModel[] holds) =>
        _readModelRepository
            .QueryAsync(
                Arg.Any<Func<IQueryable<LegalHoldReadModel>, IQueryable<LegalHoldReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(call => Right<EncinaError, IReadOnlyList<LegalHoldReadModel>>(
                call.Arg<Func<IQueryable<LegalHoldReadModel>, IQueryable<LegalHoldReadModel>>>()(holds.AsQueryable())
                    .ToList()));

    private static string[] FailedRecordIds(EncinaError error) =>
        (string[])error.GetDetails()["failedRecordIds"]!;

    private LegalHoldAggregate CreateLiftedHoldAggregate(Guid id, string entityId)
    {
        var aggregate = CreateHoldAggregate(id, entityId);
        aggregate.Lift("legal-counsel-1", _timeProvider.GetUtcNow());
        return aggregate;
    }

    private static LegalHoldReadModel CreateHoldReadModel(Guid id, string entityId)
    {
        return new LegalHoldReadModel
        {
            Id = id,
            EntityId = entityId,
            Reason = "Ongoing litigation - Case #12345",
            AppliedByUserId = "legal-counsel-1",
            IsActive = true,
            AppliedAtUtc = DateTimeOffset.UtcNow,
            LastModifiedAtUtc = DateTimeOffset.UtcNow,
            Version = 1
        };
    }

    private static RetentionRecordReadModel CreateRecordReadModel(
        Guid id, string entityId, RetentionStatus status = RetentionStatus.Active)
    {
        return new RetentionRecordReadModel
        {
            Id = id,
            EntityId = entityId,
            DataCategory = "customer-data",
            PolicyId = Guid.NewGuid(),
            RetentionPeriod = TimeSpan.FromDays(365),
            Status = status,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddDays(365),
            CreatedAtUtc = DateTimeOffset.UtcNow,
            LastModifiedAtUtc = DateTimeOffset.UtcNow,
            Version = 1
        };
    }
}

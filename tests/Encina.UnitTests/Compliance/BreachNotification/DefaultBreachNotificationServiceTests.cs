using Encina.Caching;
using Encina.Compliance.BreachNotification;
using Encina.Compliance.BreachNotification.Abstractions;
using Encina.Compliance.BreachNotification.Aggregates;
using Encina.Compliance.BreachNotification.Model;
using Encina.Compliance.BreachNotification.ReadModels;
using Encina.Compliance.BreachNotification.Services;
using Encina.Marten;
using Encina.Marten.Projections;
using LanguageExt;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Shouldly;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.Compliance.BreachNotification;

/// <summary>
/// Unit tests for <see cref="DefaultBreachNotificationService"/>.
/// </summary>
public sealed class DefaultBreachNotificationServiceTests
{
    private readonly IAggregateRepository<BreachAggregate> _repository;
    private readonly IReadModelRepository<BreachReadModel> _readModelRepository;
    private readonly ICacheProvider _cache;
    private readonly FakeTimeProvider _timeProvider;
    private readonly ILogger<DefaultBreachNotificationService> _logger;
    private readonly DefaultBreachNotificationService _sut;

    public DefaultBreachNotificationServiceTests()
    {
        _repository = Substitute.For<IAggregateRepository<BreachAggregate>>();
        _readModelRepository = Substitute.For<IReadModelRepository<BreachReadModel>>();
        _cache = Substitute.For<ICacheProvider>();
        _timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 3, 16, 12, 0, 0, TimeSpan.Zero));
        _logger = NullLogger<DefaultBreachNotificationService>.Instance;

        _sut = new DefaultBreachNotificationService(
            _repository,
            _readModelRepository,
            _cache,
            _timeProvider,
            _logger);
    }

    // ========================================================================
    // RecordBreachAsync tests
    // ========================================================================

    #region RecordBreachAsync

    [Fact]
    public async Task RecordBreachAsync_Success_ReturnsBreachId()
    {
        _repository
            .CreateAsync(Arg.Any<BreachAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));

        var result = await _sut.RecordBreachAsync(
            "unauthorized access",
            BreachSeverity.High,
            "rule-001",
            100,
            "Data was exfiltrated via API endpoint");

        result.IsRight.ShouldBeTrue();
        result.Match(id => id.ShouldNotBe(Guid.Empty), _ => { });
        await _repository.Received(1).CreateAsync(Arg.Any<BreachAggregate>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RecordBreachAsync_RepositoryError_ReturnsLeft()
    {
        var error = EncinaError.New("create failed");
        _repository
            .CreateAsync(Arg.Any<BreachAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, Unit>(error));

        var result = await _sut.RecordBreachAsync(
            "unauthorized access",
            BreachSeverity.High,
            "rule-001",
            100,
            "Data was exfiltrated");

        result.IsLeft.ShouldBeTrue();
    }

    #endregion

    // ========================================================================
    // AssessBreachAsync tests (representative load-modify-save pattern)
    // ========================================================================

    #region AssessBreachAsync

    [Fact]
    public async Task AssessBreachAsync_Success_ReturnsRight()
    {
        var breachId = Guid.NewGuid();
        var aggregate = CreateDetectedAggregate(breachId);

        _repository
            .LoadAsync(breachId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, BreachAggregate>(aggregate));
        _repository
            .SaveAsync(Arg.Any<BreachAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));

        var result = await _sut.AssessBreachAsync(
            breachId,
            BreachSeverity.Critical,
            500,
            "Assessment complete",
            "user-42");

        result.IsRight.ShouldBeTrue();
        await _repository.Received(1).SaveAsync(Arg.Any<BreachAggregate>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AssessBreachAsync_NotFound_ReturnsLeftNotFound()
    {
        var breachId = Guid.NewGuid();
        _repository
            .LoadAsync(breachId, Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, BreachAggregate>(EncinaError.New("not found")));

        var result = await _sut.AssessBreachAsync(
            breachId,
            BreachSeverity.Critical,
            500,
            "Assessment complete",
            "user-42");

        result.IsLeft.ShouldBeTrue();
        result.Match(_ => { }, error => error.Message.ShouldContain("not found"));
    }

    [Fact]
    public async Task AssessBreachAsync_InvalidState_ReturnsLeftInvalidStateTransition()
    {
        // Create an aggregate that is NOT in Detected status (e.g., Investigating)
        var breachId = Guid.NewGuid();
        var aggregate = CreateAssessedAggregate(breachId);

        _repository
            .LoadAsync(breachId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, BreachAggregate>(aggregate));

        var result = await _sut.AssessBreachAsync(
            breachId,
            BreachSeverity.Critical,
            500,
            "Second assessment attempt",
            "user-42");

        result.IsLeft.ShouldBeTrue();
        result.Match(_ => { }, error => error.Message.ShouldContain("Invalid state transition"));
    }

    #endregion

    // ========================================================================
    // Invalid state transition versus infrastructure failure (#4774)
    // ========================================================================

    #region Invalid state transition versus infrastructure failure

    public static TheoryData<string> Commands => new()
    {
        "Assess", "ReportToDPA", "NotifySubjects", "AddPhasedReport", "Contain", "Close"
    };

    [Theory]
    [MemberData(nameof(Commands))]
    public async Task Command_SaveThrowsInvalidOperationException_IsServiceErrorNotConflict(string command)
    {
        var breachId = Guid.NewGuid();
        _repository
            .LoadAsync(breachId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, BreachAggregate>(CreateAcceptingAggregate(breachId, command)));
        _repository
            .SaveAsync(Arg.Any<BreachAggregate>(), Arg.Any<CancellationToken>())
            .Returns<Task<Either<EncinaError, Unit>>>(_ => throw new InvalidOperationException("session disposed"));

        var result = await InvokeAsync(command, breachId);

        ShouldBeServiceError(result);
    }

    [Theory]
    [MemberData(nameof(Commands))]
    public async Task Command_LoadThrowsInvalidOperationException_IsServiceErrorNotConflict(string command)
    {
        var breachId = Guid.NewGuid();
        _repository
            .LoadAsync(breachId, Arg.Any<CancellationToken>())
            .Returns<Task<Either<EncinaError, BreachAggregate>>>(_ => throw new InvalidOperationException("session disposed"));

        var result = await InvokeAsync(command, breachId);

        ShouldBeServiceError(result);
    }

    [Theory]
    [MemberData(nameof(Commands))]
    public async Task Command_RejectedByAggregate_IsInvalidStateTransitionConflict(string command)
    {
        var breachId = Guid.NewGuid();
        var closed = CreateAcceptingAggregate(breachId, "Close");
        closed.Close("Done", "user-1", _timeProvider.GetUtcNow());
        _repository
            .LoadAsync(breachId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, BreachAggregate>(closed));

        var result = await InvokeAsync(command, breachId);

        var error = result.Match(_ => throw new ShouldAssertException("Expected Left"), e => e);
        error.GetCode().IfNone(string.Empty).ShouldBe(BreachNotificationErrors.InvalidStateTransitionCode);
        error.GetCategory().ShouldBe(ErrorCategory.Conflict);
        await _repository.DidNotReceive().SaveAsync(Arg.Any<BreachAggregate>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [MemberData(nameof(Commands))]
    public async Task Command_Accepted_SavesAndInvalidatesCache(string command)
    {
        var breachId = Guid.NewGuid();
        _repository
            .LoadAsync(breachId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, BreachAggregate>(CreateAcceptingAggregate(breachId, command)));
        _repository
            .SaveAsync(Arg.Any<BreachAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));

        var result = await InvokeAsync(command, breachId);

        result.IsRight.ShouldBeTrue();
        await _repository.Received(1).SaveAsync(Arg.Any<BreachAggregate>(), Arg.Any<CancellationToken>());
        await _cache.Received(1).RemoveAsync($"breach:{breachId}", Arg.Any<CancellationToken>());
    }

    [Theory]
    [MemberData(nameof(Commands))]
    public async Task Command_SaveReturnsLeft_ReturnsStoreErrorUnchanged(string command)
    {
        var breachId = Guid.NewGuid();
        var storeError = EncinaErrors.Create("store.save_failed", "save failed");
        _repository
            .LoadAsync(breachId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, BreachAggregate>(CreateAcceptingAggregate(breachId, command)));
        _repository
            .SaveAsync(Arg.Any<BreachAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, Unit>(storeError));

        var result = await InvokeAsync(command, breachId);

        var error = result.Match(_ => throw new ShouldAssertException("Expected Left"), e => e);
        error.ShouldBe(storeError);
        await _cache.DidNotReceive().RemoveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    private static void ShouldBeServiceError(Either<EncinaError, Unit> result)
    {
        var error = result.Match(_ => throw new ShouldAssertException("Expected Left"), e => e);
        error.GetCode().IfNone(string.Empty).ShouldBe(BreachNotificationErrors.ServiceErrorCode);
        error.GetCategory().ShouldNotBe(ErrorCategory.Conflict);
    }

    private ValueTask<Either<EncinaError, Unit>> InvokeAsync(string command, Guid breachId) => command switch
    {
        "Assess" => _sut.AssessBreachAsync(breachId, BreachSeverity.Critical, 500, "Assessment", "user-42"),
        "ReportToDPA" => _sut.ReportToDPAAsync(breachId, "DPA", "contact@dpa.example", "Report", "user-42"),
        "NotifySubjects" => _sut.NotifySubjectsAsync(breachId, 100, "email", SubjectNotificationExemption.None, "user-42"),
        "AddPhasedReport" => _sut.AddPhasedReportAsync(breachId, "Phase two", "user-42"),
        "Contain" => _sut.ContainBreachAsync(breachId, "Isolated", "user-42"),
        _ => _sut.CloseBreachAsync(breachId, "Resolved", "user-42")
    };

    // An aggregate in a state that accepts the command: NotifySubjects needs a DPA report, Close
    // needs the subjects notified, every other command accepts a freshly detected breach.
    private BreachAggregate CreateAcceptingAggregate(Guid id, string command)
    {
        var aggregate = CreateDetectedAggregate(id);
        if (command is "NotifySubjects" or "Close")
        {
            aggregate.ReportToDPA("DPA", "contact@dpa.example", "Report", "user-3", _timeProvider.GetUtcNow());
        }

        if (command == "Close")
        {
            aggregate.NotifySubjects(100, "email", SubjectNotificationExemption.None, "user-4", _timeProvider.GetUtcNow());
        }

        return aggregate;
    }

    #endregion

    // ========================================================================
    // GetBreachAsync tests (cache-aside pattern)
    // ========================================================================

    #region GetBreachAsync

    [Fact]
    public async Task GetBreachAsync_CacheHit_ReturnsCachedValue()
    {
        var breachId = Guid.NewGuid();
        var cachedModel = CreateBreachReadModel(breachId);

        _cache
            .GetAsync<BreachReadModel>($"breach:{breachId}", Arg.Any<CancellationToken>())
            .Returns(cachedModel);

        var result = await _sut.GetBreachAsync(breachId);

        result.IsRight.ShouldBeTrue();
        result.Match(model => model.Id.ShouldBe(breachId), _ => { });

        // Should NOT call the read model repository when cache hit
        await _readModelRepository
            .DidNotReceive()
            .GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetBreachAsync_CacheMiss_FallsBackToRepository()
    {
        var breachId = Guid.NewGuid();
        var readModel = CreateBreachReadModel(breachId);

        _cache
            .GetAsync<BreachReadModel>($"breach:{breachId}", Arg.Any<CancellationToken>())
            .Returns((BreachReadModel?)null);
        _readModelRepository
            .GetByIdAsync(breachId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, BreachReadModel>(readModel));

        var result = await _sut.GetBreachAsync(breachId);

        result.IsRight.ShouldBeTrue();
        result.Match(model => model.Id.ShouldBe(breachId), _ => { });

        // Should cache the result
        await _cache.Received(1).SetAsync(
            $"breach:{breachId}",
            readModel,
            Arg.Any<TimeSpan?>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetBreachAsync_NotFound_ReturnsLeftNotFound()
    {
        var breachId = Guid.NewGuid();

        _cache
            .GetAsync<BreachReadModel>($"breach:{breachId}", Arg.Any<CancellationToken>())
            .Returns((BreachReadModel?)null);
        _readModelRepository
            .GetByIdAsync(breachId, Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, BreachReadModel>(EncinaError.New("not found")));

        var result = await _sut.GetBreachAsync(breachId);

        result.IsLeft.ShouldBeTrue();
        result.Match(_ => { }, error => error.Message.ShouldContain("not found"));
    }

    [Fact]
    public async Task GetBreachAsync_AfterCloseWithFailingCacheRemoval_ReturnsClosedState()
    {
        // Regression for #5413: a cache that keeps its entries and cannot remove them.
        var breachId = Guid.NewGuid();
        var entries = new Dictionary<string, BreachReadModel>(StringComparer.Ordinal);
        _cache
            .GetAsync<BreachReadModel>(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call => Task.FromResult(entries.GetValueOrDefault(call.ArgAt<string>(0))));
        _cache
            .SetAsync(Arg.Any<string>(), Arg.Any<BreachReadModel>(), Arg.Any<TimeSpan?>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                entries[call.ArgAt<string>(0)] = call.ArgAt<BreachReadModel>(1);
                return Task.CompletedTask;
            });
        _cache
            .RemoveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new InvalidOperationException("cache unavailable")));

        var status = BreachStatus.Detected;
        _readModelRepository
            .GetByIdAsync(breachId, Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                var model = CreateBreachReadModel(breachId);
                model.Status = status;
                return Right<EncinaError, BreachReadModel>(model);
            });
        _repository
            .LoadAsync(breachId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, BreachAggregate>(CreateAcceptingAggregate(breachId, "Close")));
        _repository
            .SaveAsync(Arg.Any<BreachAggregate>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                status = BreachStatus.Closed;
                return Right<EncinaError, Unit>(Unit.Default);
            });

        var before = await _sut.GetBreachAsync(breachId);
        var close = await _sut.CloseBreachAsync(breachId, "Resolved", "user-42");
        var after = await _sut.GetBreachAsync(breachId);

        before.Match(m => m.Status, _ => throw new ShouldAssertException("Expected Right")).ShouldBe(BreachStatus.Detected);
        close.IsRight.ShouldBeTrue();
        after.Match(m => m.Status, _ => throw new ShouldAssertException("Expected Right")).ShouldBe(BreachStatus.Closed);
    }

    #endregion

    // ========================================================================
    // GetBreachHistoryAsync tests
    // ========================================================================

    #region GetBreachHistoryAsync

    [Fact]
    public async Task GetBreachHistoryAsync_ReturnsEventHistoryUnavailableError()
    {
        var breachId = Guid.NewGuid();

        var result = await _sut.GetBreachHistoryAsync(breachId);

        result.IsLeft.ShouldBeTrue();
        result.Match(_ => { }, error => error.Message.ShouldContain("not available"));
    }

    #endregion

    // ========================================================================
    // GetApproachingDeadlineBreachesAsync tests
    // ========================================================================

    #region GetApproachingDeadlineBreachesAsync

    [Fact]
    public async Task GetApproachingDeadlineBreachesAsync_DelegatesToReadModelRepository()
    {
        var expectedList = new List<BreachReadModel> { CreateBreachReadModel(Guid.NewGuid()) };

        _readModelRepository
            .QueryAsync(Arg.Any<Func<IQueryable<BreachReadModel>, IQueryable<BreachReadModel>>>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, IReadOnlyList<BreachReadModel>>(expectedList));

        var result = await _sut.GetApproachingDeadlineBreachesAsync();

        result.IsRight.ShouldBeTrue();
        await _readModelRepository.Received(1).QueryAsync(
            Arg.Any<Func<IQueryable<BreachReadModel>, IQueryable<BreachReadModel>>>(),
            Arg.Any<CancellationToken>());
    }

    #endregion

    // ========================================================================
    // Helpers
    // ========================================================================

    private BreachAggregate CreateDetectedAggregate(Guid id)
    {
        return BreachAggregate.Detect(
            id,
            "unauthorized access",
            BreachSeverity.High,
            "rule-001",
            100,
            "Test breach description",
            "user-1",
            _timeProvider.GetUtcNow());
    }

    private BreachAggregate CreateAssessedAggregate(Guid id)
    {
        var aggregate = CreateDetectedAggregate(id);
        aggregate.Assess(
            BreachSeverity.Critical,
            200,
            "Initial assessment",
            "user-2",
            _timeProvider.GetUtcNow());
        return aggregate;
    }

    private static BreachReadModel CreateBreachReadModel(Guid id)
    {
        return new BreachReadModel
        {
            Id = id,
            Nature = "unauthorized access",
            Severity = BreachSeverity.High,
            Status = BreachStatus.Detected,
            DetectedByRule = "rule-001",
            EstimatedAffectedSubjects = 100,
            Description = "Test breach",
            DetectedAtUtc = DateTimeOffset.UtcNow,
            DeadlineUtc = DateTimeOffset.UtcNow.AddHours(72),
            LastModifiedAtUtc = DateTimeOffset.UtcNow,
            Version = 1
        };
    }
}

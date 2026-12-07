using Encina.Caching;
using Encina.Compliance.ProcessorAgreements;
using Encina.Compliance.ProcessorAgreements.Aggregates;
using Encina.Compliance.ProcessorAgreements.Model;
using Encina.Compliance.ProcessorAgreements.ReadModels;
using Encina.Compliance.ProcessorAgreements.Services;
using Encina.Marten;
using Encina.Marten.Projections;
using LanguageExt;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.Compliance.ProcessorAgreements;

/// <summary>
/// Unit tests for <see cref="DefaultDPAService"/>, including its tenant isolation (#3680); the
/// DI-resolved regression tests are in <see cref="DefaultDPAServiceRegressionTests"/>.
/// </summary>
public sealed class DefaultDPAServiceTests
{
    private const string TenantA = "tenant-a";
    private const string TenantB = "tenant-b";
    private const string TenantRequiredCode = "processor.tenant_required";
    private const string DPANotFoundCode = "processor.dpa_not_found";
    private const string ProcessorNotFoundCode = "processor.not_found";

    private readonly IAggregateRepository<DPAAggregate> _repository;
    private readonly IReadModelRepository<DPAReadModel> _readModelRepository;
    private readonly IAggregateRepository<ProcessorAggregate> _processorRepository;
    private readonly ICacheProvider _cache;
    private readonly FakeTimeProvider _timeProvider;
    private readonly IOptions<ProcessorAgreementOptions> _options;
    private readonly IRequestContextAccessor _requestContextAccessor;
    private readonly ILogger<DefaultDPAService> _logger;
    private readonly DefaultDPAService _sut;

    public DefaultDPAServiceTests()
    {
        _repository = Substitute.For<IAggregateRepository<DPAAggregate>>();
        _readModelRepository = Substitute.For<IReadModelRepository<DPAReadModel>>();
        _processorRepository = Substitute.For<IAggregateRepository<ProcessorAggregate>>();
        _cache = Substitute.For<ICacheProvider>();
        _timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 3, 25, 12, 0, 0, TimeSpan.Zero));
        _options = Options.Create(new ProcessorAgreementOptions { ExpirationWarningDays = 30 });
        _requestContextAccessor = Substitute.For<IRequestContextAccessor>();
        _logger = NullLogger<DefaultDPAService>.Instance;

        _sut = new DefaultDPAService(
            _repository,
            _readModelRepository,
            _processorRepository,
            _cache,
            _timeProvider,
            _options,
            _requestContextAccessor,
            _logger);
    }

    // ========================================================================
    // Constructor guard tests
    // ========================================================================

    [Fact]
    public void Constructor_NullRepository_ThrowsArgumentNullException()
    {
        var act = () => new DefaultDPAService(
            null!, _readModelRepository, _processorRepository, _cache, _timeProvider, _options, _requestContextAccessor, _logger);
        act.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("repository");
    }

    [Fact]
    public void Constructor_NullReadModelRepository_ThrowsArgumentNullException()
    {
        var act = () => new DefaultDPAService(
            _repository, null!, _processorRepository, _cache, _timeProvider, _options, _requestContextAccessor, _logger);
        act.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("readModelRepository");
    }

    [Fact]
    public void Constructor_NullCache_ThrowsArgumentNullException()
    {
        var act = () => new DefaultDPAService(
            _repository, _readModelRepository, _processorRepository, null!, _timeProvider, _options, _requestContextAccessor, _logger);
        act.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("cache");
    }

    [Fact]
    public void Constructor_NullTimeProvider_ThrowsArgumentNullException()
    {
        var act = () => new DefaultDPAService(
            _repository, _readModelRepository, _processorRepository, _cache, null!, _options, _requestContextAccessor, _logger);
        act.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("timeProvider");
    }

    [Fact]
    public void Constructor_NullOptions_ThrowsArgumentNullException()
    {
        var act = () => new DefaultDPAService(
            _repository, _readModelRepository, _processorRepository, _cache, _timeProvider, null!, _requestContextAccessor, _logger);
        act.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("options");
    }

    [Fact]
    public void Constructor_NullLogger_ThrowsArgumentNullException()
    {
        var act = () => new DefaultDPAService(
            _repository, _readModelRepository, _processorRepository, _cache, _timeProvider, _options, _requestContextAccessor, null!);
        act.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("logger");
    }

    // ========================================================================
    // ExecuteDPAAsync tests
    // ========================================================================

    [Fact]
    public async Task ExecuteDPAAsync_WhenRepositorySucceeds_ShouldReturnGuid()
    {
        // Arrange
        var processorId = Guid.NewGuid();
        StubProcessor(processorId, null);
        var terms = CreateFullyCompliantTerms();
        _repository.CreateAsync(Arg.Any<DPAAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));

        // Act
        var result = await _sut.ExecuteDPAAsync(
            processorId, terms, true, ["analytics"], _timeProvider.GetUtcNow(), null);

        // Assert
        result.IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task ExecuteDPAAsync_WhenRepositoryFails_ShouldReturnError()
    {
        // Arrange
        var processorId = Guid.NewGuid();
        StubProcessor(processorId, null);
        var terms = CreateFullyCompliantTerms();
        var error = EncinaErrors.Create("test.error", "Repository failed");
        _repository.CreateAsync(Arg.Any<DPAAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, Unit>(error));

        // Act
        var result = await _sut.ExecuteDPAAsync(
            processorId, terms, true, ["analytics"], _timeProvider.GetUtcNow(), null);

        // Assert
        result.IsLeft.ShouldBeTrue();
    }

#pragma warning disable CA2201
    [Fact]
    public async Task ExecuteDPAAsync_WhenExceptionThrown_ShouldReturnStoreError()
    {
        // Arrange
        var processorId = Guid.NewGuid();
        StubProcessor(processorId, null);
        var terms = CreateFullyCompliantTerms();
        _repository.CreateAsync(Arg.Any<DPAAggregate>(), Arg.Any<CancellationToken>())
            .Throws(new Exception("Connection failed"));

        // Act
        var result = await _sut.ExecuteDPAAsync(
            processorId, terms, true, ["analytics"], _timeProvider.GetUtcNow(), null);

        // Assert
        result.IsLeft.ShouldBeTrue();
        result.Match(Right: _ => "", Left: e => e.GetCode().IfNone("")).ShouldBe("processor.store_error");
    }
#pragma warning restore CA2201

    // ========================================================================
    // GetDPAAsync tests
    // ========================================================================

    [Fact]
    public async Task GetDPAAsync_WhenCached_ShouldReturnCachedValue()
    {
        // Arrange
        var dpaId = Guid.NewGuid();
        var readModel = CreateDPAReadModel(dpaId);
        _cache.GetAsync<DPAReadModel>(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(readModel);

        // Act
        var result = await _sut.GetDPAAsync(dpaId);

        // Assert
        result.IsRight.ShouldBeTrue();
        await _readModelRepository.DidNotReceive()
            .GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetDPAAsync_WhenNotCached_ShouldQueryRepository()
    {
        // Arrange
        var dpaId = Guid.NewGuid();
        var readModel = CreateDPAReadModel(dpaId);
        _cache.GetAsync<DPAReadModel>(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((DPAReadModel?)null);
        _readModelRepository.GetByIdAsync(dpaId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, DPAReadModel>(readModel));

        // Act
        var result = await _sut.GetDPAAsync(dpaId);

        // Assert
        result.IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task GetDPAAsync_WhenNotFound_ShouldReturnNotFoundError()
    {
        // Arrange
        var dpaId = Guid.NewGuid();
        _cache.GetAsync<DPAReadModel>(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((DPAReadModel?)null);
        var error = EncinaErrors.Create("not_found", "Not found");
        _readModelRepository.GetByIdAsync(dpaId, Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, DPAReadModel>(error));

        // Act
        var result = await _sut.GetDPAAsync(dpaId);

        // Assert
        result.IsLeft.ShouldBeTrue();
        result.Match(Right: _ => "", Left: e => e.GetCode().IfNone("")).ShouldBe("processor.dpa_not_found");
    }

    // ========================================================================
    // GetDPAsByProcessorIdAsync tests
    // ========================================================================

#pragma warning disable CA2201
    [Fact]
    public async Task GetDPAsByProcessorIdAsync_WhenExceptionThrown_ShouldReturnStoreError()
    {
        // Arrange
        var processorId = Guid.NewGuid();
        _readModelRepository.QueryAsync(
                Arg.Any<Func<IQueryable<DPAReadModel>, IQueryable<DPAReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Throws(new Exception("Query failed"));

        // Act
        var result = await _sut.GetDPAsByProcessorIdAsync(processorId);

        // Assert
        result.IsLeft.ShouldBeTrue();
    }
#pragma warning restore CA2201

    // ========================================================================
    // GetDPAHistoryAsync tests
    // ========================================================================

    [Fact]
    public async Task GetDPAHistoryAsync_ShouldReturnNotAvailableError()
    {
        // Act
        var result = await _sut.GetDPAHistoryAsync(Guid.NewGuid());

        // Assert
        result.IsLeft.ShouldBeTrue();
        result.Match(Right: _ => "", Left: e => e.GetCode().IfNone("")).ShouldBe("processor.store_error");
    }

    // ========================================================================
    // HasValidDPAAsync tests
    // ========================================================================

    [Fact]
    public async Task HasValidDPAAsync_WhenNoActiveDPA_ShouldReturnFalse()
    {
        // Arrange
        var processorId = Guid.NewGuid();
        _cache.GetAsync<DPAReadModel>(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((DPAReadModel?)null);
        var emptyList = new List<DPAReadModel>() as IReadOnlyList<DPAReadModel>;
        _readModelRepository.QueryAsync(
                Arg.Any<Func<IQueryable<DPAReadModel>, IQueryable<DPAReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, IReadOnlyList<DPAReadModel>>(emptyList));

        // Act
        var result = await _sut.HasValidDPAAsync(processorId);

        // Assert
        result.IsRight.ShouldBeTrue();
        result.Match(Right: v => v, Left: _ => true).ShouldBeFalse();
    }

    // ========================================================================
    // GetExpiringDPAsAsync tests
    // ========================================================================

    [Fact]
    public async Task GetExpiringDPAsAsync_ShouldQueryWithWarningThreshold()
    {
        // Arrange
        var dpas = new List<DPAReadModel>() as IReadOnlyList<DPAReadModel>;
        _readModelRepository.QueryAsync(
                Arg.Any<Func<IQueryable<DPAReadModel>, IQueryable<DPAReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, IReadOnlyList<DPAReadModel>>(dpas));

        // Act
        var result = await _sut.GetExpiringDPAsAsync();

        // Assert
        result.IsRight.ShouldBeTrue();
    }

    // ========================================================================
    // Tenant isolation: reads (#3680)
    // ========================================================================

    [Fact]
    public async Task GetDPAsByProcessorIdAsync_AsTenantA_ReturnsOnlyTenantADPAs()
    {
        // Arrange
        var processorId = Guid.NewGuid();
        var own = Dpa(TenantA, processorId);
        UseStore(own, Dpa(TenantB, processorId), Dpa(null, processorId), Dpa(TenantA));
        var sut = CreateSut(TenantA, multiTenant: true);

        // Act
        var result = await sut.GetDPAsByProcessorIdAsync(processorId);

        // Assert
        IdsOf(result).ShouldBe([own.Id]);
    }

    [Fact]
    public async Task GetExpiringDPAsAsync_AsTenantA_ReturnsOnlyTenantADPAs()
    {
        // Arrange
        var soon = _timeProvider.GetUtcNow().AddDays(10);
        var own = Dpa(TenantA, expiresAtUtc: soon);
        UseStore(own, Dpa(TenantB, expiresAtUtc: soon), Dpa(null, expiresAtUtc: soon), Dpa(TenantA));
        var sut = CreateSut(TenantA, multiTenant: true);

        // Act
        var result = await sut.GetExpiringDPAsAsync();

        // Assert
        IdsOf(result).ShouldBe([own.Id]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task GetDPAsByStatusAsync_TenancyOff_FiltersOnTheNullTenantWithNoConfiguration(string? ambientTenant)
    {
        // Arrange
        var unscoped = Dpa(null);
        UseStore(Dpa(TenantA), Dpa(TenantB), unscoped);
        var sut = CreateSut(ambientTenant);

        // Act
        var result = await sut.GetDPAsByStatusAsync(DPAStatus.Active);

        // Assert
        IdsOf(result).ShouldBe([unscoped.Id]);
    }

    [Fact]
    public async Task GetActiveDPAByProcessorIdAsync_ActiveDPAOnlyInAnotherTenant_IsMissing()
    {
        // Arrange
        var processorId = Guid.NewGuid();
        UseStore(Dpa(TenantB, processorId), Dpa(null, processorId));
        var sut = CreateSut(TenantA, multiTenant: true);

        // Act
        var result = await sut.GetActiveDPAByProcessorIdAsync(processorId);

        // Assert
        CodeOf(result).ShouldBe(ProcessorAgreementErrors.DPAMissingCode);
    }

    [Fact]
    public async Task GetActiveDPAByProcessorIdAsync_CachedEntryOfAnotherTenant_IsAMissAndReReadInTheTenant()
    {
        // Arrange
        var processorId = Guid.NewGuid();
        var own = Dpa(TenantA, processorId);
        _cache.GetAsync<DPAReadModel>(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Dpa(TenantB, processorId));
        UseStore(own, Dpa(TenantB, processorId));
        var sut = CreateSut(TenantA, multiTenant: true);

        // Act
        var result = await sut.GetActiveDPAByProcessorIdAsync(processorId);

        // Assert
        result.Match(Right: d => d.Id, Left: _ => Guid.Empty).ShouldBe(own.Id);
    }

    [Theory]
    [InlineData(TenantA, "pa:tenant:tenant-a:dpa:active:")]
    [InlineData(null, "pa:tenant:-:dpa:active:")]
    public async Task GetActiveDPAByProcessorIdAsync_OwnDPA_IsCachedUnderTheTenantScopedKey(string? tenant, string keyPrefix)
    {
        // Arrange
        var processorId = Guid.NewGuid();
        var own = Dpa(tenant, processorId);
        UseStore(own);
        var sut = CreateSut(tenant);

        // Act
        var result = await sut.GetActiveDPAByProcessorIdAsync(processorId);

        // Assert
        result.IsRight.ShouldBeTrue();
        await _cache.Received(1).SetAsync(
            keyPrefix + processorId, own, Arg.Any<TimeSpan?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetActiveDPAByProcessorIdAsync_OwnCachedEntry_IsServedFromTheCache()
    {
        // Arrange
        var processorId = Guid.NewGuid();
        var own = Dpa(TenantA, processorId);
        _cache.GetAsync<DPAReadModel>($"pa:tenant:tenant-a:dpa:active:{processorId}", Arg.Any<CancellationToken>())
            .Returns(own);
        var sut = CreateSut(TenantA, multiTenant: true);

        // Act
        var result = await sut.GetActiveDPAByProcessorIdAsync(processorId);

        // Assert
        result.Match(Right: d => d.Id, Left: _ => Guid.Empty).ShouldBe(own.Id);
        _readModelRepository.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task GetDPAAsync_DPAOfAnotherTenant_IsReportedAsNotFoundAndNotCached()
    {
        // Arrange
        var foreign = Dpa(TenantB);
        _readModelRepository.GetByIdAsync(foreign.Id, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, DPAReadModel>(foreign));
        var sut = CreateSut(TenantA, multiTenant: true);

        // Act
        var result = await sut.GetDPAAsync(foreign.Id);

        // Assert
        CodeOf(result).ShouldBe(DPANotFoundCode);
        await _cache.DidNotReceive().SetAsync(
            Arg.Any<string>(), Arg.Any<DPAReadModel>(), Arg.Any<TimeSpan?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetDPAAsync_CachedEntryOfAnotherTenant_IsAMissAndReReadThroughTheTenantCheck()
    {
        // Arrange
        var foreign = Dpa(TenantB);
        _cache.GetAsync<DPAReadModel>(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(foreign);
        _readModelRepository.GetByIdAsync(foreign.Id, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, DPAReadModel>(foreign));
        var sut = CreateSut(TenantA, multiTenant: true);

        // Act
        var result = await sut.GetDPAAsync(foreign.Id);

        // Assert
        CodeOf(result).ShouldBe(DPANotFoundCode);
        await _readModelRepository.Received(1).GetByIdAsync(foreign.Id, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(TenantA, "pa:tenant:tenant-a:dpa:")]
    [InlineData(null, "pa:tenant:-:dpa:")]
    public async Task GetDPAAsync_OwnDPA_IsCachedUnderTheTenantScopedKey(string? tenant, string keyPrefix)
    {
        // Arrange
        var own = Dpa(tenant);
        _readModelRepository.GetByIdAsync(own.Id, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, DPAReadModel>(own));
        var sut = CreateSut(tenant);

        // Act
        var result = await sut.GetDPAAsync(own.Id);

        // Assert
        result.IsRight.ShouldBeTrue();
        await _cache.Received(1).SetAsync(keyPrefix + own.Id, own, Arg.Any<TimeSpan?>(), Arg.Any<CancellationToken>());
    }

    // ========================================================================
    // Tenant isolation: mutations (#3680)
    // ========================================================================

    [Theory]
    [InlineData("Amend")]
    [InlineData("Audit")]
    [InlineData("Renew")]
    [InlineData("Terminate")]
    public async Task Mutation_DPAOfAnotherTenant_IsNotFoundAndNothingIsSaved(string operation)
    {
        // Arrange
        var dpaId = Guid.NewGuid();
        StubAggregate(dpaId, TenantB);
        var sut = CreateSut(TenantA, multiTenant: true);

        // Act
        var result = await MutateAsync(sut, operation, dpaId);

        // Assert
        CodeOf(result).ShouldBe(DPANotFoundCode);
        await _repository.DidNotReceive().SaveAsync(Arg.Any<DPAAggregate>(), Arg.Any<CancellationToken>());
        _cache.ReceivedCalls().ShouldBeEmpty();
    }

    [Theory]
    [InlineData("Amend")]
    [InlineData("Audit")]
    [InlineData("Renew")]
    [InlineData("Terminate")]
    public async Task Mutation_OwnDPA_SavesAndInvalidatesTheKeysOfTheAggregateTenant(string operation)
    {
        // Arrange
        var dpaId = Guid.NewGuid();
        var aggregate = StubAggregate(dpaId, TenantA);
        _repository.SaveAsync(Arg.Any<DPAAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));
        var sut = CreateSut(TenantA, multiTenant: true);

        // Act
        var result = await MutateAsync(sut, operation, dpaId);

        // Assert
        result.IsRight.ShouldBeTrue();
        await _cache.Received(1).RemoveAsync($"pa:tenant:tenant-a:dpa:{dpaId}", Arg.Any<CancellationToken>());
        await _cache.Received(1).RemoveAsync(
            $"pa:tenant:tenant-a:dpa:active:{aggregate.ProcessorId}", Arg.Any<CancellationToken>());
    }

#pragma warning disable CA2201
    [Fact]
    public async Task Mutation_WhenTheSaveThrows_ReturnsStoreErrorAndInvalidatesNothing()
    {
        // Arrange
        var dpaId = Guid.NewGuid();
        StubAggregate(dpaId, TenantA);
        _repository.SaveAsync(Arg.Any<DPAAggregate>(), Arg.Any<CancellationToken>()).Throws(new Exception("down"));
        var sut = CreateSut(TenantA, multiTenant: true);

        // Act
        var result = await sut.RenewDPAAsync(dpaId, _timeProvider.GetUtcNow().AddYears(2));

        // Assert
        CodeOf(result).ShouldBe("processor.store_error");
        _cache.ReceivedCalls().ShouldBeEmpty();
    }
#pragma warning restore CA2201

    [Fact]
    public async Task Mutation_EmptyAmbientTenantOnANullTenantDPA_InvalidatesTheNullTenantKeys()
    {
        // Arrange
        var dpaId = Guid.NewGuid();
        var aggregate = StubAggregate(dpaId, null);
        _repository.SaveAsync(Arg.Any<DPAAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));
        var sut = CreateSut(ambientTenant: string.Empty);

        // Act
        var result = await sut.TerminateDPAAsync(dpaId, "ended");

        // Assert
        result.IsRight.ShouldBeTrue();
        await _cache.Received(1).RemoveAsync($"pa:tenant:-:dpa:{dpaId}", Arg.Any<CancellationToken>());
        await _cache.Received(1).RemoveAsync(
            $"pa:tenant:-:dpa:active:{aggregate.ProcessorId}", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExecuteDPAAsync_ProcessorOfAnotherTenant_IsRefusedAsNotFoundAndNothingIsCreated()
    {
        // Arrange
        var processorId = Guid.NewGuid();
        StubProcessor(processorId, TenantB);
        var sut = CreateSut(TenantA, multiTenant: true);

        // Act
        var result = await ExecuteAsync(sut, processorId);

        // Assert
        CodeOf(result).ShouldBe(ProcessorNotFoundCode);
        await _repository.DidNotReceive().CreateAsync(Arg.Any<DPAAggregate>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExecuteDPAAsync_MissingProcessor_IsRefusedAsNotFoundAndNothingIsCreated()
    {
        // Arrange
        var processorId = Guid.NewGuid();
        _processorRepository.LoadAsync(processorId, Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, ProcessorAggregate>(
                EncinaErrors.Create(MartenErrorCodes.AggregateNotFound, "missing")));
        var sut = CreateSut(TenantA, multiTenant: true);

        // Act
        var result = await ExecuteAsync(sut, processorId);

        // Assert
        CodeOf(result).ShouldBe(ProcessorNotFoundCode);
        await _repository.DidNotReceive().CreateAsync(Arg.Any<DPAAggregate>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExecuteDPAAsync_ProcessorLoadStoreFault_IsPropagatedNotReportedAsNotFound()
    {
        // Arrange
        var processorId = Guid.NewGuid();
        _processorRepository.LoadAsync(processorId, Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, ProcessorAggregate>(EncinaErrors.Create("store.down", "down")));
        var sut = CreateSut(TenantA, multiTenant: true);

        // Act
        var result = await ExecuteAsync(sut, processorId);

        // Assert
        CodeOf(result).ShouldBe("store.down");
        await _repository.DidNotReceive().CreateAsync(Arg.Any<DPAAggregate>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExecuteDPAAsync_ExplicitTenantContradictingTheAmbientOne_IsRefusedBeforeAnyRead()
    {
        // Arrange
        var sut = CreateSut(TenantA, multiTenant: true);

        // Act
        var result = await ExecuteAsync(sut, Guid.NewGuid(), TenantB);

        // Assert
        CodeOf(result).ShouldBe(TenantRequiredCode);
        _processorRepository.ReceivedCalls().ShouldBeEmpty();
        _repository.ReceivedCalls().ShouldBeEmpty();
    }

    [Theory]
    [InlineData(TenantA, TenantA, TenantA)]
    [InlineData(TenantA, null, TenantA)]
    [InlineData(null, TenantB, TenantB)]
    public async Task ExecuteDPAAsync_ResolvesTheTenantAndInvalidatesItsActiveKey(
        string? ambientTenant, string? explicitTenant, string expectedTenant)
    {
        // Arrange
        var processorId = Guid.NewGuid();
        StubProcessor(processorId, expectedTenant);
        var created = CaptureCreated();
        var sut = CreateSut(ambientTenant, multiTenant: true);

        // Act
        var result = await ExecuteAsync(sut, processorId, explicitTenant);

        // Assert
        result.IsRight.ShouldBeTrue();
        created().TenantId.ShouldBe(expectedTenant);
        await _cache.Received(1).RemoveAsync(
            $"pa:tenant:{expectedTenant}:dpa:active:{processorId}", Arg.Any<CancellationToken>());
    }

    // ========================================================================
    // Tenant isolation: fail closed (#3680)
    // ========================================================================

    [Fact]
    public async Task EveryOperation_NoTenantWhileTenancyIsRegistered_FailsClosedWithTenantRequired()
    {
        // Arrange
        var sut = CreateSut(ambientTenant: null, multiTenant: true);
        var id = Guid.NewGuid();

        // Act
        var codes = new[]
        {
            CodeOf(await ExecuteAsync(sut, id)),
            CodeOf(await MutateAsync(sut, "Amend", id)),
            CodeOf(await MutateAsync(sut, "Audit", id)),
            CodeOf(await MutateAsync(sut, "Renew", id)),
            CodeOf(await MutateAsync(sut, "Terminate", id)),
            CodeOf(await sut.GetDPAAsync(id)),
            CodeOf(await sut.GetDPAsByProcessorIdAsync(id)),
            CodeOf(await sut.GetActiveDPAByProcessorIdAsync(id)),
            CodeOf(await sut.GetDPAsByStatusAsync(DPAStatus.Active)),
            CodeOf(await sut.GetExpiringDPAsAsync()),
            CodeOf(await sut.HasValidDPAAsync(id)),
            CodeOf(await sut.ValidateDPAAsync(id)),
        };

        // Assert
        codes.ShouldAllBe(code => code == TenantRequiredCode);
        _repository.ReceivedCalls().ShouldBeEmpty();
        _processorRepository.ReceivedCalls().ShouldBeEmpty();
        _readModelRepository.ReceivedCalls().ShouldBeEmpty();
        _cache.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task GetDPAsByStatusAsync_RequireTenantContextTrueWithoutTenancy_FailsClosed()
    {
        // Arrange
        var sut = CreateSut(ambientTenant: null, requireTenantContext: true);

        // Act
        var result = await sut.GetDPAsByStatusAsync(DPAStatus.Active);

        // Assert
        CodeOf(result).ShouldBe(TenantRequiredCode);
    }

    [Fact]
    public async Task Refusal_IsLoggedWithTheOperationNameOnly()
    {
        // Arrange
        var logger = new FakeLogger<DefaultDPAService>();
        var sut = CreateSut(ambientTenant: null, multiTenant: true, logger: logger);

        // Act
        await sut.HasValidDPAAsync(Guid.NewGuid());

        // Assert
        var record = logger.Collector.GetSnapshot().Single(r => r.Id.Id == 9486);
        record.Message.ShouldContain("Operation=HasValidDPA");
    }

    // ========================================================================
    // Error propagation of HasValidDPAAsync and ValidateDPAAsync (#3680); the store-error
    // regression tests are in DefaultDPAServiceRegressionTests
    // ========================================================================

    [Fact]
    public async Task ValidateDPAAsync_NoActiveDPAInTheTenant_ReturnsAnInvalidResultWithoutDPA()
    {
        // Arrange
        var processorId = Guid.NewGuid();
        UseStore(Dpa(TenantB, processorId));
        var sut = CreateSut(TenantA, multiTenant: true);

        // Act
        var result = await sut.ValidateDPAAsync(processorId);

        // Assert
        var validation = result.Match(Right: v => v, Left: _ => throw new InvalidOperationException("Left"));
        validation.IsValid.ShouldBeFalse();
        validation.DPAId.ShouldBeNull();
        validation.Warnings.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task ValidateDPAAsync_OwnIncompleteDPAExpiringSoonWithoutSCCs_ReportsMissingTermsAndWarnings()
    {
        // Arrange
        var processorId = Guid.NewGuid();
        var own = Dpa(TenantA, processorId, expiresAtUtc: _timeProvider.GetUtcNow().AddDays(10));
        own.HasSCCs = false;
        own.MandatoryTerms = CreateFullyCompliantTerms() with { AuditRights = false };
        UseStore(own);
        var sut = CreateSut(TenantA, multiTenant: true);

        // Act
        var result = await sut.ValidateDPAAsync(processorId);

        // Assert
        var validation = result.Match(Right: v => v, Left: _ => throw new InvalidOperationException("Left"));
        validation.IsValid.ShouldBeFalse();
        validation.DPAId.ShouldBe(own.Id.ToString());
        validation.MissingTerms.Count.ShouldBe(1);
        validation.DaysUntilExpiration.ShouldBe(10);
        validation.Warnings.Count.ShouldBe(2);
    }

    [Fact]
    public async Task ValidateDPAAsync_OwnCompliantDPA_IsValid()
    {
        // Arrange
        var processorId = Guid.NewGuid();
        UseStore(Dpa(TenantA, processorId));
        var sut = CreateSut(TenantA, multiTenant: true);

        // Act
        var result = await sut.ValidateDPAAsync(processorId);

        // Assert
        var validation = result.Match(Right: v => v, Left: _ => throw new InvalidOperationException("Left"));
        validation.IsValid.ShouldBeTrue();
        validation.Warnings.ShouldBeEmpty();
    }

    [Fact]
    public async Task HasValidDPAAsync_OwnCompliantDPA_IsTrue()
    {
        // Arrange
        var processorId = Guid.NewGuid();
        UseStore(Dpa(TenantA, processorId), Dpa(TenantB));
        var sut = CreateSut(TenantA, multiTenant: true);

        // Act
        var result = await sut.HasValidDPAAsync(processorId);

        // Assert
        result.Match(Right: v => v, Left: _ => false).ShouldBeTrue();
    }

#pragma warning disable CA2201
    [Fact]
    public async Task HasValidDPAAsync_And_ValidateDPAAsync_WhenTheStoreThrows_ReturnStoreError()
    {
        // Arrange
        _readModelRepository.QueryAsync(
                Arg.Any<Func<IQueryable<DPAReadModel>, IQueryable<DPAReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Throws(new Exception("down"));
        var sut = CreateSut(TenantA, multiTenant: true);

        // Act
        var has = await sut.HasValidDPAAsync(Guid.NewGuid());
        var validate = await sut.ValidateDPAAsync(Guid.NewGuid());
        var active = await sut.GetActiveDPAByProcessorIdAsync(Guid.NewGuid());

        // Assert
        CodeOf(has).ShouldBe("processor.store_error");
        CodeOf(validate).ShouldBe("processor.store_error");
        CodeOf(active).ShouldBe("processor.store_error");
    }
#pragma warning restore CA2201

    // ========================================================================
    // Expired and pending-renewal DPAs (#4728)
    // ========================================================================

    [Fact]
    public async Task GetActiveDPAByProcessorIdAsync_SeveralExpired_ReportsTheLatestExpiry()
    {
        // Arrange: the latest expiry has the oldest signature, so no later key can pick it
        var processorId = Guid.NewGuid();
        var latest = Dpa(TenantA, processorId, expiresAtUtc: _timeProvider.GetUtcNow().AddDays(-1));
        latest.SignedAtUtc = latest.SignedAtUtc.AddYears(-1);
        UseStore(
            Dpa(TenantA, processorId, expiresAtUtc: _timeProvider.GetUtcNow().AddDays(-30)),
            latest,
            Dpa(TenantA, processorId, DPAStatus.Expired));
        var sut = CreateSut(TenantA, multiTenant: true);

        // Act
        var result = await sut.GetActiveDPAByProcessorIdAsync(processorId);

        // Assert
        var error = result.Match(Right: _ => throw new InvalidOperationException("Right"), Left: e => e);
        error.GetCode().IfNone("").ShouldBe(ProcessorAgreementErrors.DPAExpiredCode);
        var details = error.GetDetails();
        details["dpaId"].ShouldBe(latest.Id.ToString());
        details["expiredAtUtc"].ShouldBe(latest.ExpiresAtUtc);
    }

    [Theory]
    [InlineData(DPAStatus.Active, 0)]
    [InlineData(DPAStatus.PendingRenewal, -1)]
    [InlineData(DPAStatus.Expired, 10)]
    public async Task ExpiredDPA_IsExpiredAndNeverValid(DPAStatus status, int expiresInDays)
    {
        // Arrange: expiry at exactly now counts as expired; Expired status wins over a future date
        var processorId = Guid.NewGuid();
        UseStore(Dpa(TenantA, processorId, status, _timeProvider.GetUtcNow().AddDays(expiresInDays)));
        var sut = CreateSut(TenantA, multiTenant: true);

        // Act
        var active = await sut.GetActiveDPAByProcessorIdAsync(processorId);
        var hasValid = await sut.HasValidDPAAsync(processorId);

        // Assert
        CodeOf(active).ShouldBe(ProcessorAgreementErrors.DPAExpiredCode);
        hasValid.Match(Right: v => v, Left: _ => true).ShouldBeFalse();
        await _cache.DidNotReceive().SetAsync(
            Arg.Any<string>(), Arg.Any<DPAReadModel>(), Arg.Any<TimeSpan?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetActiveDPAByProcessorIdAsync_ExpiredStatusWithoutADate_ReportsTheLookupTime()
    {
        // Arrange
        var processorId = Guid.NewGuid();
        UseStore(Dpa(TenantA, processorId, DPAStatus.Expired));
        var sut = CreateSut(TenantA, multiTenant: true);

        // Act
        var result = await sut.GetActiveDPAByProcessorIdAsync(processorId);

        // Assert
        var error = result.Match(Right: _ => throw new InvalidOperationException("Right"), Left: e => e);
        error.GetDetails()["expiredAtUtc"].ShouldBe(_timeProvider.GetUtcNow());
    }

    [Fact]
    public async Task GetActiveDPAByProcessorIdAsync_OnlyTerminated_IsMissing()
    {
        // Arrange
        var processorId = Guid.NewGuid();
        UseStore(Dpa(TenantA, processorId, DPAStatus.Terminated, _timeProvider.GetUtcNow().AddDays(-1)));
        var sut = CreateSut(TenantA, multiTenant: true);

        // Act
        var result = await sut.GetActiveDPAByProcessorIdAsync(processorId);

        // Assert
        CodeOf(result).ShouldBe(ProcessorAgreementErrors.DPAMissingCode);
    }

    [Fact]
    public async Task GetActiveDPAByProcessorIdAsync_ValidAndExpired_TheValidOneWins()
    {
        // Arrange
        var processorId = Guid.NewGuid();
        var valid = Dpa(TenantA, processorId, expiresAtUtc: _timeProvider.GetUtcNow().AddDays(5));
        UseStore(Dpa(TenantA, processorId, DPAStatus.Expired, _timeProvider.GetUtcNow().AddYears(1)), valid);
        var sut = CreateSut(TenantA, multiTenant: true);

        // Act
        var result = await sut.GetActiveDPAByProcessorIdAsync(processorId);

        // Assert
        result.Match(Right: d => d.Id, Left: _ => Guid.Empty).ShouldBe(valid.Id);
    }

    [Fact]
    public async Task HasValidDPAAsync_UnexpiredPendingRenewalWithCompliantTerms_IsTrue()
    {
        // Arrange
        var processorId = Guid.NewGuid();
        UseStore(Dpa(TenantA, processorId, DPAStatus.PendingRenewal, _timeProvider.GetUtcNow().AddDays(5)));
        var sut = CreateSut(TenantA, multiTenant: true);

        // Act
        var result = await sut.HasValidDPAAsync(processorId);

        // Assert
        result.Match(Right: v => v, Left: _ => false).ShouldBeTrue();
    }

    [Fact]
    public async Task GetActiveDPAByProcessorIdAsync_SeveralValid_PrefersCompliantThenActiveThenLongestTerm()
    {
        // Arrange
        var processorId = Guid.NewGuid();
        var incomplete = Dpa(TenantA, processorId);
        incomplete.MandatoryTerms = CreateFullyCompliantTerms() with { AuditRights = false };
        var pendingRenewal = Dpa(TenantA, processorId, DPAStatus.PendingRenewal);
        var shortTerm = Dpa(TenantA, processorId, expiresAtUtc: _timeProvider.GetUtcNow().AddDays(5));
        var indefinite = Dpa(TenantA, processorId);

        // The expected one has the oldest signature, so each loser is rejected by its own key only
        indefinite.SignedAtUtc = indefinite.SignedAtUtc.AddYears(-1);
        UseStore(incomplete, pendingRenewal, shortTerm, indefinite);
        var sut = CreateSut(TenantA, multiTenant: true);

        // Act
        var result = await sut.GetActiveDPAByProcessorIdAsync(processorId);

        // Assert
        result.Match(Right: d => d.Id, Left: _ => Guid.Empty).ShouldBe(indefinite.Id);
    }

    [Fact]
    public async Task ValidateDPAAsync_ExpiredIncompleteDPA_IsInvalidAndCarriesTheDPAAndItsExpiry()
    {
        // Arrange
        var processorId = Guid.NewGuid();
        var expired = Dpa(TenantA, processorId, expiresAtUtc: _timeProvider.GetUtcNow().AddDays(-3));
        expired.MandatoryTerms = CreateFullyCompliantTerms() with { AuditRights = false };
        UseStore(expired);
        var logger = new FakeLogger<DefaultDPAService>();
        var sut = CreateSut(TenantA, multiTenant: true, logger: logger);

        // Act
        var result = await sut.ValidateDPAAsync(processorId);

        // Assert
        var validation = result.Match(Right: v => v, Left: _ => throw new InvalidOperationException("Left"));
        validation.IsValid.ShouldBeFalse();
        validation.DPAId.ShouldBe(expired.Id.ToString());
        validation.ExpiresAtUtc.ShouldBe(expired.ExpiresAtUtc);
        validation.DaysUntilExpiration.ShouldBe(-3);
        validation.MissingTerms.Count.ShouldBe(1);
        validation.Warnings.ShouldHaveSingleItem().ShouldContain("has expired");
        logger.Collector.GetSnapshot().ShouldContain(r => r.Message.Contains("Agreement expired"));
    }

    [Fact]
    public async Task ValidateDPAAsync_ExpiredCompliantDPA_IsInvalid()
    {
        // Arrange
        var processorId = Guid.NewGuid();
        UseStore(Dpa(TenantA, processorId, expiresAtUtc: _timeProvider.GetUtcNow().AddMinutes(-1)));
        var sut = CreateSut(TenantA, multiTenant: true);

        // Act
        var result = await sut.ValidateDPAAsync(processorId);

        // Assert
        result.Match(Right: v => v.IsValid, Left: _ => true).ShouldBeFalse();
    }

    [Fact]
    public async Task HasValidDPAAsync_CachedDPAThatHasExpiredSince_IsReReadAndFalse()
    {
        // Arrange
        var processorId = Guid.NewGuid();
        var own = Dpa(TenantA, processorId, expiresAtUtc: _timeProvider.GetUtcNow().AddMinutes(1));
        _cache.GetAsync<DPAReadModel>(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(own);
        UseStore(own);
        var sut = CreateSut(TenantA, multiTenant: true);
        var beforeExpiry = await sut.HasValidDPAAsync(processorId);

        // Act
        _timeProvider.Advance(TimeSpan.FromMinutes(2));
        var afterExpiry = await sut.HasValidDPAAsync(processorId);

        // Assert
        beforeExpiry.Match(Right: v => v, Left: _ => false).ShouldBeTrue();
        afterExpiry.Match(Right: v => v, Left: _ => true).ShouldBeFalse();
    }

    [Fact]
    public async Task GetActiveDPAByProcessorIdAsync_ExpiredCacheEntryAndANewDPA_ReturnsTheNewOne()
    {
        // Arrange
        var processorId = Guid.NewGuid();
        var expired = Dpa(TenantA, processorId, expiresAtUtc: _timeProvider.GetUtcNow().AddDays(-1));
        var renewed = Dpa(TenantA, processorId);
        _cache.GetAsync<DPAReadModel>(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(expired);
        UseStore(expired, renewed);
        var sut = CreateSut(TenantA, multiTenant: true);

        // Act
        var result = await sut.GetActiveDPAByProcessorIdAsync(processorId);

        // Assert
        result.Match(Right: d => d.Id, Left: _ => Guid.Empty).ShouldBe(renewed.Id);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetActiveDPAByProcessorIdAsync_UnexpiredTie_PrefersTheLatestSignatureThenTheLowestId(
        bool sameSignature)
    {
        // Arrange: the winner is listed last, so the store order does not decide
        var processorId = Guid.NewGuid();
        var loser = Dpa(TenantA, processorId);
        var winner = Dpa(TenantA, processorId);
        loser.Id = new Guid("00000000-0000-0000-0000-000000000002");
        winner.Id = new Guid(sameSignature
            ? "00000000-0000-0000-0000-000000000001"
            : "00000000-0000-0000-0000-000000000003");
        if (!sameSignature)
        {
            winner.SignedAtUtc = loser.SignedAtUtc.AddDays(1);
        }

        UseStore(loser, winner);
        var sut = CreateSut(TenantA, multiTenant: true);

        // Act
        var result = await sut.GetActiveDPAByProcessorIdAsync(processorId);

        // Assert
        result.Match(Right: d => d.Id, Left: _ => Guid.Empty).ShouldBe(winner.Id);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetActiveDPAByProcessorIdAsync_ExpiredTie_ReportsTheLatestSignatureThenTheLowestId(
        bool sameSignature)
    {
        // Arrange: same expiry date; the reported one is listed last, so the store order does not decide
        var processorId = Guid.NewGuid();
        var expiresAtUtc = _timeProvider.GetUtcNow().AddDays(-1);
        var other = Dpa(TenantA, processorId, expiresAtUtc: expiresAtUtc);
        var reported = Dpa(TenantA, processorId, expiresAtUtc: expiresAtUtc);
        other.Id = new Guid("00000000-0000-0000-0000-000000000002");
        reported.Id = new Guid(sameSignature
            ? "00000000-0000-0000-0000-000000000001"
            : "00000000-0000-0000-0000-000000000003");
        if (!sameSignature)
        {
            reported.SignedAtUtc = other.SignedAtUtc.AddDays(1);
        }

        UseStore(other, reported);
        var sut = CreateSut(TenantA, multiTenant: true);

        // Act
        var result = await sut.GetActiveDPAByProcessorIdAsync(processorId);

        // Assert
        var error = result.Match(Right: _ => throw new InvalidOperationException("Right"), Left: e => e);
        error.GetDetails()["dpaId"].ShouldBe(reported.Id.ToString());
    }

    [Fact]
    public async Task ExpiredDPAOfAnotherTenant_IsNeverReturned()
    {
        // Arrange
        var processorId = Guid.NewGuid();
        var yesterday = _timeProvider.GetUtcNow().AddDays(-1);
        UseStore(
            Dpa(TenantB, processorId, expiresAtUtc: yesterday),
            Dpa(null, processorId, DPAStatus.Expired));
        var sut = CreateSut(TenantA, multiTenant: true);

        // Act
        var active = await sut.GetActiveDPAByProcessorIdAsync(processorId);
        var validation = await sut.ValidateDPAAsync(processorId);

        // Assert
        CodeOf(active).ShouldBe(ProcessorAgreementErrors.DPAMissingCode);
        var detail = validation.Match(Right: v => v, Left: _ => throw new InvalidOperationException("Left"));
        detail.DPAId.ShouldBeNull();
        detail.ExpiresAtUtc.ShouldBeNull();
    }

    // ========================================================================
    // Helpers
    // ========================================================================

    private DefaultDPAService CreateSut(
        string? ambientTenant,
        bool? requireTenantContext = null,
        bool multiTenant = false,
        ILogger<DefaultDPAService>? logger = null)
    {
        var accessor = Substitute.For<IRequestContextAccessor>();
        var context = Substitute.For<IRequestContext>();
        context.TenantId.Returns(ambientTenant);
        accessor.RequestContext.Returns(context);

        return new DefaultDPAService(
            _repository,
            _readModelRepository,
            _processorRepository,
            _cache,
            _timeProvider,
            Options.Create(new ProcessorAgreementOptions
            {
                ExpirationWarningDays = 30,
                RequireTenantContext = requireTenantContext
            }),
            accessor,
            logger ?? _logger,
            multiTenant ? Substitute.For<ITenantProvider>() : null);
    }

    private DPAReadModel Dpa(
        string? tenantId,
        Guid? processorId = null,
        DPAStatus status = DPAStatus.Active,
        DateTimeOffset? expiresAtUtc = null) => new()
        {
            Id = Guid.NewGuid(),
            ProcessorId = processorId ?? Guid.NewGuid(),
            Status = status,
            MandatoryTerms = CreateFullyCompliantTerms(),
            HasSCCs = true,
            ProcessingPurposes = ["analytics"],
            SignedAtUtc = _timeProvider.GetUtcNow(),
            ExpiresAtUtc = expiresAtUtc,
            TenantId = tenantId,
            CreatedAtUtc = _timeProvider.GetUtcNow(),
            LastModifiedAtUtc = _timeProvider.GetUtcNow()
        };

    /// <summary>
    /// Makes the mocked read model repository apply the service's own query to an in-memory store,
    /// so the tenant predicate is exercised rather than bypassed.
    /// </summary>
    private void UseStore(params DPAReadModel[] store) =>
        _readModelRepository.QueryAsync(
                Arg.Any<Func<IQueryable<DPAReadModel>, IQueryable<DPAReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var query = call.Arg<Func<IQueryable<DPAReadModel>, IQueryable<DPAReadModel>>>();
                IReadOnlyList<DPAReadModel> rows = query(store.AsQueryable()).ToList();
                return Task.FromResult(Right<EncinaError, IReadOnlyList<DPAReadModel>>(rows));
            });

    private DPAAggregate StubAggregate(Guid dpaId, string? tenantId)
    {
        var aggregate = DPAAggregate.Execute(
            dpaId, Guid.NewGuid(), CreateFullyCompliantTerms(), true, ["analytics"],
            _timeProvider.GetUtcNow(), _timeProvider.GetUtcNow().AddYears(1), _timeProvider.GetUtcNow(), tenantId);
        _repository.LoadAsync(dpaId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, DPAAggregate>(aggregate));
        return aggregate;
    }

    private void StubProcessor(Guid processorId, string? tenantId) =>
        _processorRepository.LoadAsync(processorId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, ProcessorAggregate>(ProcessorAggregate.Register(
                processorId, "Processor", "DE", null, null, 0, SubProcessorAuthorizationType.General,
                _timeProvider.GetUtcNow(), tenantId)));

    private Func<DPAAggregate> CaptureCreated()
    {
        DPAAggregate? created = null;
        _repository.CreateAsync(Arg.Do<DPAAggregate>(a => created = a), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));
        return () => created.ShouldNotBeNull();
    }

    private ValueTask<Either<EncinaError, Guid>> ExecuteAsync(
        DefaultDPAService sut, Guid processorId, string? tenantId = null) =>
        sut.ExecuteDPAAsync(
            processorId, CreateFullyCompliantTerms(), true, ["analytics"],
            _timeProvider.GetUtcNow(), null, tenantId);

    private ValueTask<Either<EncinaError, Unit>> MutateAsync(DefaultDPAService sut, string operation, Guid dpaId) =>
        operation switch
        {
            "Amend" => sut.AmendDPAAsync(dpaId, CreateFullyCompliantTerms(), true, ["analytics"], "reason"),
            "Audit" => sut.AuditDPAAsync(dpaId, "auditor", "no findings"),
            "Renew" => sut.RenewDPAAsync(dpaId, _timeProvider.GetUtcNow().AddYears(2)),
            _ => sut.TerminateDPAAsync(dpaId, "ended")
        };

    private static List<Guid> IdsOf(Either<EncinaError, IReadOnlyList<DPAReadModel>> result) =>
        result.Match(Right: list => list.Select(d => d.Id).ToList(), Left: _ => []);

    private static string CodeOf<T>(Either<EncinaError, T> result) =>
        result.Match(Right: _ => "<right>", Left: e => e.GetCode().IfNone(""));

    private static DPAMandatoryTerms CreateFullyCompliantTerms() => new()
    {
        ProcessOnDocumentedInstructions = true,
        ConfidentialityObligations = true,
        SecurityMeasures = true,
        SubProcessorRequirements = true,
        DataSubjectRightsAssistance = true,
        ComplianceAssistance = true,
        DataDeletionOrReturn = true,
        AuditRights = true
    };

    private static DPAReadModel CreateDPAReadModel(Guid id) => new()
    {
        Id = id,
        ProcessorId = Guid.NewGuid(),
        Status = DPAStatus.Active,
        MandatoryTerms = CreateFullyCompliantTerms(),
        HasSCCs = true,
        ProcessingPurposes = ["analytics"],
        SignedAtUtc = DateTimeOffset.UtcNow,
        CreatedAtUtc = DateTimeOffset.UtcNow,
        LastModifiedAtUtc = DateTimeOffset.UtcNow
    };
}

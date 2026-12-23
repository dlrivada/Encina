using Encina.Compliance.Retention;
using Encina.Compliance.Retention.Aggregates;
using Encina.Compliance.Retention.Model;
using Encina.Compliance.Retention.ReadModels;
using Encina.Compliance.Retention.Services;
using Encina.Marten;
using Encina.Marten.Projections;
using Encina.Tenancy;
using LanguageExt;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Shouldly;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.Compliance.Retention;

/// <summary>
/// Unit tests for <see cref="DefaultRetentionPolicyService"/>.
/// </summary>
public sealed class DefaultRetentionPolicyServiceTests
{
    private readonly IAggregateRepository<RetentionPolicyAggregate> _repository;
    private readonly IReadModelRepository<RetentionPolicyReadModel> _readModelRepository;
    private readonly IOptions<RetentionOptions> _options;
    private readonly FakeTimeProvider _timeProvider;
    private readonly ILogger<DefaultRetentionPolicyService> _logger;
    private readonly IRequestContextAccessor _requestContextAccessor = Substitute.For<IRequestContextAccessor>();
    private readonly DefaultRetentionPolicyService _sut;

    public DefaultRetentionPolicyServiceTests()
    {
        _repository = Substitute.For<IAggregateRepository<RetentionPolicyAggregate>>();
        _readModelRepository = Substitute.For<IReadModelRepository<RetentionPolicyReadModel>>();
        _options = Options.Create(new RetentionOptions());
        _timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 3, 17, 12, 0, 0, TimeSpan.Zero));
        _logger = NullLogger<DefaultRetentionPolicyService>.Instance;

        _sut = new DefaultRetentionPolicyService(
            _repository,
            _readModelRepository,
            _options,
            _timeProvider,
            _logger,
            _requestContextAccessor);
    }

    // ========================================================================
    // Constructor guard tests
    // ========================================================================

    #region Constructor Guards

    [Fact]
    public void Constructor_NullRepository_ThrowsArgumentNullException()
    {
        var act = () => new DefaultRetentionPolicyService(
            null!,
            _readModelRepository,
            _options,
            _timeProvider,
            _logger,
            _requestContextAccessor);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("repository");
    }

    [Fact]
    public void Constructor_NullReadModelRepository_ThrowsArgumentNullException()
    {
        var act = () => new DefaultRetentionPolicyService(
            _repository,
            null!,
            _options,
            _timeProvider,
            _logger,
            _requestContextAccessor);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("readModelRepository");
    }

    [Fact]
    public void Constructor_NullOptions_ThrowsArgumentNullException()
    {
        var act = () => new DefaultRetentionPolicyService(
            _repository,
            _readModelRepository,
            null!,
            _timeProvider,
            _logger,
            _requestContextAccessor);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("options");
    }

    [Fact]
    public void Constructor_NullTimeProvider_ThrowsArgumentNullException()
    {
        var act = () => new DefaultRetentionPolicyService(
            _repository,
            _readModelRepository,
            _options,
            null!,
            _logger,
            _requestContextAccessor);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("timeProvider");
    }

    [Fact]
    public void Constructor_NullLogger_ThrowsArgumentNullException()
    {
        var act = () => new DefaultRetentionPolicyService(
            _repository,
            _readModelRepository,
            _options,
            _timeProvider,
            null!,
            _requestContextAccessor);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    #endregion

    // ========================================================================
    // CreatePolicyAsync tests
    // ========================================================================

    #region CreatePolicyAsync

    [Fact]
    public async Task CreatePolicyAsync_ValidInput_ReturnsRightWithPolicyId()
    {
        _repository
            .CreateAsync(Arg.Any<RetentionPolicyAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));

        var result = await _sut.CreatePolicyAsync(
            "customer-data",
            TimeSpan.FromDays(365),
            autoDelete: true,
            RetentionPolicyType.TimeBased,
            reason: "GDPR Article 5(1)(e)");

        result.IsRight.ShouldBeTrue();
        result.Match(id => id.ShouldNotBe(Guid.Empty), _ => { });
        await _repository.Received(1).CreateAsync(
            Arg.Any<RetentionPolicyAggregate>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreatePolicyAsync_StoreFailure_ReturnsLeft()
    {
        var error = EncinaError.New("store failed");
        _repository
            .CreateAsync(Arg.Any<RetentionPolicyAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, Unit>(error));

        var result = await _sut.CreatePolicyAsync(
            "customer-data",
            TimeSpan.FromDays(365),
            autoDelete: true,
            RetentionPolicyType.TimeBased);

        result.IsLeft.ShouldBeTrue();
    }

    #endregion

    // ========================================================================
    // UpdatePolicyAsync tests
    // ========================================================================

    #region UpdatePolicyAsync

    [Fact]
    public async Task UpdatePolicyAsync_ValidInput_ReturnsRight()
    {
        var policyId = Guid.NewGuid();
        var aggregate = CreatePolicyAggregate(policyId);

        _repository
            .LoadAsync(policyId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, RetentionPolicyAggregate>(aggregate));
        _repository
            .SaveAsync(Arg.Any<RetentionPolicyAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));

        var result = await _sut.UpdatePolicyAsync(
            policyId,
            TimeSpan.FromDays(730),
            autoDelete: false,
            reason: "Updated policy",
            legalBasis: "Tax regulation §147");

        result.IsRight.ShouldBeTrue();
        await _repository.Received(1).SaveAsync(
            Arg.Any<RetentionPolicyAggregate>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdatePolicyAsync_PolicyNotFound_ReturnsLeft()
    {
        var policyId = Guid.NewGuid();
        _repository
            .LoadAsync(policyId, Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, RetentionPolicyAggregate>(AggregateNotFound()));

        var result = await _sut.UpdatePolicyAsync(
            policyId,
            TimeSpan.FromDays(730),
            autoDelete: false,
            reason: null,
            legalBasis: null);

        ShouldBeLeftWith(result, RetentionErrors.PolicyNotFoundCode);
    }

    #endregion

    // ========================================================================
    // DeactivatePolicyAsync tests
    // ========================================================================

    #region DeactivatePolicyAsync

    [Fact]
    public async Task DeactivatePolicyAsync_ValidInput_ReturnsRight()
    {
        var policyId = Guid.NewGuid();
        var aggregate = CreatePolicyAggregate(policyId);

        _repository
            .LoadAsync(policyId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, RetentionPolicyAggregate>(aggregate));
        _repository
            .SaveAsync(Arg.Any<RetentionPolicyAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));

        var result = await _sut.DeactivatePolicyAsync(policyId, "Policy superseded");

        result.IsRight.ShouldBeTrue();
        await _repository.Received(1).SaveAsync(
            Arg.Any<RetentionPolicyAggregate>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeactivatePolicyAsync_PolicyNotFound_ReturnsLeft()
    {
        var policyId = Guid.NewGuid();
        _repository
            .LoadAsync(policyId, Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, RetentionPolicyAggregate>(AggregateNotFound()));

        var result = await _sut.DeactivatePolicyAsync(policyId, "Superseded");

        ShouldBeLeftWith(result, RetentionErrors.PolicyNotFoundCode);
    }

    #endregion

    // ========================================================================
    // GetPolicyAsync tests
    // ========================================================================

    #region GetPolicyAsync

    [Fact]
    public async Task GetPolicyByIdAsync_Found_ReturnsProjectionReadModel()
    {
        var policyId = Guid.NewGuid();
        var readModel = CreatePolicyReadModel(policyId);

        _readModelRepository
            .GetByIdAsync(policyId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, RetentionPolicyReadModel>(readModel));

        var result = await _sut.GetPolicyAsync(policyId);

        result.IsRight.ShouldBeTrue();
        result.Match(model => model.Id.ShouldBe(policyId), _ => { });
    }

    [Fact]
    public async Task GetPolicyByIdAsync_NotFound_ReturnsLeft()
    {
        var policyId = Guid.NewGuid();

        _readModelRepository
            .GetByIdAsync(policyId, Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, RetentionPolicyReadModel>(ReadModelNotFound()));

        var result = await _sut.GetPolicyAsync(policyId);

        ShouldBeLeftWith(result, RetentionErrors.PolicyNotFoundCode);
    }

    #endregion

    // ========================================================================
    // GetPolicyByCategoryAsync tests
    // ========================================================================

    #region GetPolicyByCategoryAsync

    [Fact]
    public async Task GetPolicyByCategoryAsync_ReturnsPolicy()
    {
        var policyId = Guid.NewGuid();
        const string category = "financial-records";
        var readModel = CreatePolicyReadModel(policyId, category);
        var policies = new List<RetentionPolicyReadModel> { readModel };

        _readModelRepository
            .QueryAsync(
                Arg.Any<Func<IQueryable<RetentionPolicyReadModel>, IQueryable<RetentionPolicyReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, IReadOnlyList<RetentionPolicyReadModel>>(policies));

        var result = await _sut.GetPolicyByCategoryAsync(category);

        result.IsRight.ShouldBeTrue();
        result.Match(model => model.DataCategory.ShouldBe(category), _ => { });
    }

    [Fact]
    public async Task GetPolicyByCategoryAsync_NoPolicyExists_ReturnsLeft()
    {
        const string category = "unknown-category";
        var emptyList = new List<RetentionPolicyReadModel>();

        _readModelRepository
            .QueryAsync(
                Arg.Any<Func<IQueryable<RetentionPolicyReadModel>, IQueryable<RetentionPolicyReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, IReadOnlyList<RetentionPolicyReadModel>>(emptyList));

        var result = await _sut.GetPolicyByCategoryAsync(category);

        result.IsLeft.ShouldBeTrue();
        result.Match(_ => { }, error => error.Message.ShouldContain(category));
    }

    #endregion

    // ========================================================================
    // GetRetentionPeriodAsync tests
    // ========================================================================

    #region GetRetentionPeriodAsync

    [Fact]
    public async Task GetRetentionPeriodAsync_PolicyExists_ReturnsPeriod()
    {
        var policyId = Guid.NewGuid();
        const string category = "customer-data";
        var expectedPeriod = TimeSpan.FromDays(365);
        var readModel = CreatePolicyReadModel(policyId, category, retentionPeriod: expectedPeriod);
        var policies = new List<RetentionPolicyReadModel> { readModel };

        _readModelRepository
            .QueryAsync(
                Arg.Any<Func<IQueryable<RetentionPolicyReadModel>, IQueryable<RetentionPolicyReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, IReadOnlyList<RetentionPolicyReadModel>>(policies));

        var result = await _sut.GetRetentionPeriodAsync(category);

        result.IsRight.ShouldBeTrue();
        result.Match(period => period.ShouldBe(expectedPeriod), _ => { });
    }

    [Fact]
    public async Task GetRetentionPeriodAsync_NoPolicyButDefaultConfigured_ReturnsDefault()
    {
        const string category = "unknown-category";
        var defaultPeriod = TimeSpan.FromDays(180);
        var options = Options.Create(new RetentionOptions { DefaultRetentionPeriod = defaultPeriod });
        var sut = new DefaultRetentionPolicyService(
            _repository,
            _readModelRepository,
            options,
            _timeProvider,
            _logger,
            _requestContextAccessor);

        _readModelRepository
            .QueryAsync(
                Arg.Any<Func<IQueryable<RetentionPolicyReadModel>, IQueryable<RetentionPolicyReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, IReadOnlyList<RetentionPolicyReadModel>>(
                new List<RetentionPolicyReadModel>()));

        var result = await sut.GetRetentionPeriodAsync(category);

        result.IsRight.ShouldBeTrue();
        result.Match(period => period.ShouldBe(defaultPeriod), _ => { });
    }

    [Fact]
    public async Task GetRetentionPeriodAsync_NoPolicyNoDefault_ReturnsLeft()
    {
        const string category = "unconfigured-category";

        _readModelRepository
            .QueryAsync(
                Arg.Any<Func<IQueryable<RetentionPolicyReadModel>, IQueryable<RetentionPolicyReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, IReadOnlyList<RetentionPolicyReadModel>>(
                new List<RetentionPolicyReadModel>()));

        var result = await _sut.GetRetentionPeriodAsync(category);

        result.IsLeft.ShouldBeTrue();
        result.Match(_ => { }, error => error.Message.ShouldContain(category));
    }

    #endregion

    // ========================================================================
    // GetPolicyHistoryAsync tests
    // ========================================================================

    #region GetPolicyHistoryAsync

    [Fact]
    public async Task GetPolicyHistoryAsync_ReturnsEventHistoryUnavailableError()
    {
        var policyId = Guid.NewGuid();
        _readModelRepository
            .GetByIdAsync(policyId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, RetentionPolicyReadModel>(CreatePolicyReadModel(policyId)));

        var result = await _sut.GetPolicyHistoryAsync(policyId);

        ShouldBeLeftWith(result, RetentionErrors.EventHistoryUnavailableCode);
    }

    #endregion

    // ========================================================================
    // Tenant scoping tests
    // ========================================================================

    #region Tenant scoping

    [Fact]
    public async Task ByIdOperations_PolicyOfAnotherTenant_ReturnPolicyNotFoundAndSaveNothing()
    {
        var policyId = Guid.NewGuid();
        var sut = CreateTenantedService("tenant-b");
        var aggregate = CreatePolicyAggregate(policyId, "tenant-a");
        _repository.LoadAsync(policyId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, RetentionPolicyAggregate>(aggregate));
        var readModel = CreatePolicyReadModel(policyId);
        readModel.TenantId = "tenant-a";
        _readModelRepository.GetByIdAsync(policyId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, RetentionPolicyReadModel>(readModel));

        ShouldBeLeftWith(await sut.GetPolicyAsync(policyId), RetentionErrors.PolicyNotFoundCode);
        ShouldBeLeftWith(
            await sut.UpdatePolicyAsync(policyId, TimeSpan.FromDays(1), false, null, null),
            RetentionErrors.PolicyNotFoundCode);
        ShouldBeLeftWith(await sut.DeactivatePolicyAsync(policyId, "x"), RetentionErrors.PolicyNotFoundCode);
        ShouldBeLeftWith(await sut.GetPolicyHistoryAsync(policyId), RetentionErrors.PolicyNotFoundCode);
        aggregate.IsActive.ShouldBeTrue();
        await _repository.DidNotReceive().SaveAsync(Arg.Any<RetentionPolicyAggregate>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ByIdOperations_OtherLoadFailure_IsGenericUnderScopingAndReturnedAsIsWithoutIt()
    {
        var policyId = Guid.NewGuid();
        var logger = new FakeLogger<DefaultRetentionPolicyService>();
        var sut = CreateService(new RetentionOptions(), "tenant-a", multiTenant: true, logger: logger);
        var failure = EncinaErrors.Create(MartenErrorCodes.LoadFailed, ErrorCategory.Internal, "load failed");
        _repository.LoadAsync(policyId, Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, RetentionPolicyAggregate>(failure));
        _readModelRepository.GetByIdAsync(policyId, Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, RetentionPolicyReadModel>(failure));

        ShouldBeLeftWith(await sut.GetPolicyAsync(policyId), RetentionErrors.ServiceErrorCode);
        ShouldBeLeftWith(await sut.DeactivatePolicyAsync(policyId, "x"), RetentionErrors.ServiceErrorCode);
        ShouldBeLeftWith(await sut.GetPolicyHistoryAsync(policyId), RetentionErrors.ServiceErrorCode);
        ShouldBeLeftWith(
            await sut.UpdatePolicyAsync(policyId, TimeSpan.FromDays(1), true, null, null), RetentionErrors.ServiceErrorCode);
        ShouldBeLeftWith(await _sut.GetPolicyAsync(policyId), MartenErrorCodes.LoadFailed);
        logger.Collector.GetSnapshot().Where(r => r.Id.Id == 8566).ShouldAllBe(
            r => r.Message.Contains(MartenErrorCodes.LoadFailed, StringComparison.Ordinal));
        logger.Collector.GetSnapshot().Count(r => r.Id.Id == 8566).ShouldBe(4);
    }

    [Fact]
    public async Task GetRetentionPeriodAsync_OptOutWithNoTenant_NeverReturnsTheDefault()
    {
        var tenantPolicy = CreatePolicyReadModel(Guid.NewGuid(), "clinical-records", TimeSpan.FromDays(5 * 365));
        tenantPolicy.TenantId = "tenant-a";
        SetupQueryOver(tenantPolicy);
        var sut = CreateService(
            new RetentionOptions { DefaultRetentionPeriod = TimeSpan.FromDays(365), RequireTenantContext = false },
            multiTenant: true);

        ShouldBeLeftWith(
            await sut.GetRetentionPeriodAsync("clinical-records"), RetentionErrors.NoPolicyForCategoryCode);
        (await sut.GetActivePoliciesAsync()).Match(
            policies => policies.ShouldBeEmpty(), error => throw new InvalidOperationException(error.Message));
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public async Task GetPolicyByCategoryAsync_NullScope_MatchesNullAndEmptyStoredTenants(string? storedTenant)
    {
        var readModel = CreatePolicyReadModel(Guid.NewGuid(), "c");
        readModel.TenantId = storedTenant;
        SetupQueryOver(readModel);
        var sut = CreateService(new RetentionOptions { RequireTenantContext = false }, multiTenant: true);

        (await sut.GetPolicyByCategoryAsync("c")).IsRight.ShouldBeTrue();
    }

    [Fact]
    public void OptOutWarning_IsLoggedOncePerOptions()
    {
        var logger = new FakeLogger<DefaultRetentionPolicyService>();
        var options = new RetentionOptions { RequireTenantContext = false };

        _ = CreateService(options, multiTenant: true, logger: logger);
        _ = CreateService(options, multiTenant: true, logger: logger);

        logger.Collector.GetSnapshot().Count(r => r.Id.Id == 8599).ShouldBe(1);
    }

    [Fact]
    public async Task GetRetentionPeriodAsync_QueryFailure_IsReturnedAsIsAndNeverTheDefault()
    {
        var sut = CreateService(new RetentionOptions { DefaultRetentionPeriod = TimeSpan.FromDays(365) });
        _readModelRepository
            .QueryAsync(
                Arg.Any<Func<IQueryable<RetentionPolicyReadModel>, IQueryable<RetentionPolicyReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, IReadOnlyList<RetentionPolicyReadModel>>(
                EncinaErrors.Create("test.query_failed", ErrorCategory.Internal, "query failed")));

        ShouldBeLeftWith(await sut.GetRetentionPeriodAsync("customer-data"), "test.query_failed");
    }

    [Theory]
    [InlineData(null)]
    [InlineData(false)]
    public async Task GetRetentionPeriodAsync_HealthData_TenantUnderTenancy_NeverReceivesTheDefault(bool? requireTenant)
    {
        // A tenantless five-year policy, as AddPolicy seeds it, and a one-year default.
        SetupQueryOver(CreatePolicyReadModel(Guid.NewGuid(), "clinical-records", TimeSpan.FromDays(5 * 365)));
        var sut = CreateService(
            new RetentionOptions
            {
                DefaultRetentionPeriod = TimeSpan.FromDays(365),
                RequireTenantContext = requireTenant
            },
            "tenant-a",
            multiTenant: true);

        var result = await sut.GetRetentionPeriodAsync("clinical-records");

        ShouldBeLeftWith(result, RetentionErrors.NoPolicyForCategoryCode);
        result.Match(_ => { }, error => error.Message.ShouldContain("current tenant"));
    }

    [Fact]
    public async Task WithoutTenancy_TenantInTheRequest_StillReachesTenantlessPolicies()
    {
        var fiveYears = TimeSpan.FromDays(5 * 365);
        var policyId = Guid.NewGuid();
        var tenantless = CreatePolicyReadModel(policyId, "clinical-records", fiveYears);
        SetupQueryOver(tenantless);
        _readModelRepository.GetByIdAsync(policyId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, RetentionPolicyReadModel>(tenantless));
        _repository.LoadAsync(policyId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, RetentionPolicyAggregate>(CreatePolicyAggregate(policyId)));
        _repository.SaveAsync(Arg.Any<RetentionPolicyAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));
        var sut = CreateService(
            new RetentionOptions { DefaultRetentionPeriod = TimeSpan.FromDays(365) }, "tenant-a");

        var period = await sut.GetRetentionPeriodAsync("clinical-records");

        period.Match(p => p.ShouldBe(fiveYears), error => throw new InvalidOperationException(error.Message));
        (await sut.GetPolicyAsync(policyId)).IsRight.ShouldBeTrue();
        (await sut.GetPolicyByCategoryAsync("clinical-records")).IsRight.ShouldBeTrue();
        (await sut.GetActivePoliciesAsync()).Match(
            policies => policies.ShouldBe([tenantless]), error => throw new InvalidOperationException(error.Message));
        (await sut.UpdatePolicyAsync(policyId, fiveYears, true, null, null)).IsRight.ShouldBeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("tenant-b")]
    [InlineData("")]
    [InlineData("  ")]
    public async Task CreatePolicyAsync_WithoutTenancy_WritesOnlyTheTenantPassed(string? explicitTenant)
    {
        RetentionPolicyAggregate? created = null;
        _repository
            .CreateAsync(Arg.Do<RetentionPolicyAggregate>(a => created = a), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));
        var sut = CreateService(new RetentionOptions(), "tenant-a");

        var result = await sut.CreatePolicyAsync(
            "c", TimeSpan.FromDays(1), true, RetentionPolicyType.TimeBased, tenantId: explicitTenant);

        result.IsRight.ShouldBeTrue();
        created.ShouldNotBeNull().TenantId.ShouldBe(string.IsNullOrWhiteSpace(explicitTenant) ? null : explicitTenant);
    }

    [Fact]
    public async Task Refusals_AndOptOut_AreLogged()
    {
        var logger = new FakeLogger<DefaultRetentionPolicyService>();

        var missing = CreateService(new RetentionOptions(), multiTenant: true, logger: logger);
        await missing.GetActivePoliciesAsync();
        var mismatch = CreateService(new RetentionOptions(), "tenant-a", multiTenant: true, logger: logger);
        await mismatch.CreatePolicyAsync(
            "c", TimeSpan.FromDays(1), true, RetentionPolicyType.TimeBased, tenantId: "tenant-b");
        _ = CreateService(new RetentionOptions { RequireTenantContext = false }, multiTenant: true, logger: logger);

        var ids = logger.Collector.GetSnapshot().Where(r => r.Id.Id >= 8597).Select(r => r.Id.Id);
        ids.ShouldBe([8597, 8598, 8599]);
    }

    [Fact]
    public async Task RequireTenantContext_TrueWithoutTenancyRegistration_RefusesAMissingTenant()
    {
        var sut = CreateService(new RetentionOptions { RequireTenantContext = true });

        ShouldBeLeftWith(await sut.GetActivePoliciesAsync(), TenancyErrors.TenantRequiredCode);
    }

    [Fact]
    public async Task RequireTenantContext_FalseUnderTenancy_AcceptsAMissingTenant()
    {
        SetupQueryOver();
        var sut = CreateService(new RetentionOptions { RequireTenantContext = false }, multiTenant: true);

        (await sut.GetActivePoliciesAsync()).IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task GetPolicyAsync_TenantDifferingOnlyInCase_ReturnsPolicyNotFound()
    {
        var policyId = Guid.NewGuid();
        var readModel = CreatePolicyReadModel(policyId);
        readModel.TenantId = "Tenant-A";
        _readModelRepository.GetByIdAsync(policyId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, RetentionPolicyReadModel>(readModel));

        ShouldBeLeftWith(
            await CreateTenantedService("tenant-a").GetPolicyAsync(policyId), RetentionErrors.PolicyNotFoundCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Operations_TenancyWithoutTenant_AreRefused(string? tenantId)
    {
        var sut = CreateTenantedService(tenantId);
        var id = Guid.NewGuid();

        ShouldBeLeftWith(
            await sut.CreatePolicyAsync("c", TimeSpan.FromDays(1), true, RetentionPolicyType.TimeBased),
            TenancyErrors.TenantRequiredCode);
        ShouldBeLeftWith(await sut.UpdatePolicyAsync(id, TimeSpan.FromDays(1), true, null, null), TenancyErrors.TenantRequiredCode);
        ShouldBeLeftWith(await sut.DeactivatePolicyAsync(id, "x"), TenancyErrors.TenantRequiredCode);
        ShouldBeLeftWith(await sut.GetPolicyAsync(id), TenancyErrors.TenantRequiredCode);
        ShouldBeLeftWith(await sut.GetPolicyByCategoryAsync("c"), TenancyErrors.TenantRequiredCode);
        ShouldBeLeftWith(await sut.GetActivePoliciesAsync(), TenancyErrors.TenantRequiredCode);
        ShouldBeLeftWith(await sut.GetRetentionPeriodAsync("c"), TenancyErrors.TenantRequiredCode);
        ShouldBeLeftWith(await sut.GetPolicyHistoryAsync(id), TenancyErrors.TenantRequiredCode);
        _repository.ReceivedCalls().ShouldBeEmpty();
        _readModelRepository.ReceivedCalls().ShouldBeEmpty();
    }

    [Theory]
    [InlineData("tenant-a", null, "tenant-a")]
    [InlineData("tenant-a", "tenant-a", "tenant-a")]
    [InlineData(null, "tenant-b", "tenant-b")]
    [InlineData("tenant-a", "  ", "tenant-a")]
    public async Task CreatePolicyAsync_UnderTenancy_WritesTheEffectiveTenant(
        string? ambient, string? explicitTenant, string expected)
    {
        var sut = CreateTenantedService(ambient);
        RetentionPolicyAggregate? created = null;
        _repository
            .CreateAsync(Arg.Do<RetentionPolicyAggregate>(a => created = a), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));

        var result = await sut.CreatePolicyAsync(
            "c", TimeSpan.FromDays(1), true, RetentionPolicyType.TimeBased, tenantId: explicitTenant);

        result.IsRight.ShouldBeTrue();
        created.ShouldNotBeNull().TenantId.ShouldBe(expected);
    }

    [Fact]
    public async Task CreatePolicyAsync_ContradictingTenant_ReturnsForbiddenMismatch()
    {
        var sut = CreateTenantedService("tenant-a");

        var result = await sut.CreatePolicyAsync(
            "c", TimeSpan.FromDays(1), true, RetentionPolicyType.TimeBased, tenantId: "tenant-b");

        ShouldBeLeftWith(result, RetentionErrors.TenantMismatchCode);
        result.Match(_ => { }, error => error.GetCategory().ShouldBe(ErrorCategory.Forbidden));
        _repository.ReceivedCalls().ShouldBeEmpty();
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task TenancySignal_EitherRegistrationRequiresATenant(bool marker, bool provider)
    {
        var sut = new DefaultRetentionPolicyService(
            _repository,
            _readModelRepository,
            _options,
            _timeProvider,
            _logger,
            _requestContextAccessor,
            provider ? Substitute.For<ITenantProvider>() : null,
            marker ? new MultiTenancyMarker() : null);

        ShouldBeLeftWith(await sut.GetActivePoliciesAsync(), TenancyErrors.TenantRequiredCode);
    }

    #endregion

    [Fact]
    public async Task GetActivePoliciesAsync_QueriesOnlyActivePolicies()
    {
        var active = CreatePolicyReadModel(Guid.NewGuid());
        var inactive = CreatePolicyReadModel(Guid.NewGuid());
        inactive.IsActive = false;
        _readModelRepository
            .QueryAsync(
                Arg.Any<Func<IQueryable<RetentionPolicyReadModel>, IQueryable<RetentionPolicyReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(call => Right<EncinaError, IReadOnlyList<RetentionPolicyReadModel>>(
                call.Arg<Func<IQueryable<RetentionPolicyReadModel>, IQueryable<RetentionPolicyReadModel>>>()(
                    new[] { active, inactive }.AsQueryable()).ToList()));

        var result = await _sut.GetActivePoliciesAsync();

        result.Match(policies => policies.ShouldBe([active]), error => throw new InvalidOperationException(error.Message));
    }

    // ========================================================================
    // Helpers
    // ========================================================================

    private DefaultRetentionPolicyService CreateService(
        RetentionOptions options,
        string? tenantId = null,
        bool multiTenant = false,
        ILogger<DefaultRetentionPolicyService>? logger = null)
    {
        var context = Substitute.For<IRequestContext>();
        context.TenantId.Returns(tenantId);
        var accessor = Substitute.For<IRequestContextAccessor>();
        accessor.RequestContext.Returns(context);

        return new DefaultRetentionPolicyService(
            _repository,
            _readModelRepository,
            Options.Create(options),
            _timeProvider,
            logger ?? _logger,
            accessor,
            multiTenancy: multiTenant ? new MultiTenancyMarker() : null);
    }

    private DefaultRetentionPolicyService CreateTenantedService(string? tenantId) =>
        CreateService(new RetentionOptions(), tenantId, multiTenant: true);

    private void SetupQueryOver(params RetentionPolicyReadModel[] models) =>
        _readModelRepository
            .QueryAsync(
                Arg.Any<Func<IQueryable<RetentionPolicyReadModel>, IQueryable<RetentionPolicyReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(call => Right<EncinaError, IReadOnlyList<RetentionPolicyReadModel>>(
                call.Arg<Func<IQueryable<RetentionPolicyReadModel>, IQueryable<RetentionPolicyReadModel>>>()(
                    models.AsQueryable()).ToList()));

    private static void ShouldBeLeftWith<T>(Either<EncinaError, T> result, string code) =>
        result.Match(
            _ => throw new InvalidOperationException($"Expected Left {code}"),
            error => error.GetCode().IfNone(string.Empty).ShouldBe(code));

    private static EncinaError AggregateNotFound() =>
        EncinaErrors.Create(MartenErrorCodes.AggregateNotFound, ErrorCategory.NotFound, "not found");

    private static EncinaError ReadModelNotFound() =>
        EncinaErrors.Create(ProjectionErrorCodes.ReadModelNotFound, ErrorCategory.NotFound, "not found");

    private RetentionPolicyAggregate CreatePolicyAggregate(Guid id, string? tenantId = null)
    {
        return RetentionPolicyAggregate.Create(
            id,
            dataCategory: "customer-data",
            retentionPeriod: TimeSpan.FromDays(365),
            autoDelete: true,
            policyType: RetentionPolicyType.TimeBased,
            reason: null,
            legalBasis: null,
            occurredAtUtc: _timeProvider.GetUtcNow(),
            tenantId: tenantId,
            moduleId: null);
    }

    private static RetentionPolicyReadModel CreatePolicyReadModel(
        Guid id,
        string dataCategory = "customer-data",
        TimeSpan? retentionPeriod = null)
    {
        return new RetentionPolicyReadModel
        {
            Id = id,
            DataCategory = dataCategory,
            RetentionPeriod = retentionPeriod ?? TimeSpan.FromDays(365),
            AutoDelete = true,
            PolicyType = RetentionPolicyType.TimeBased,
            IsActive = true,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            LastModifiedAtUtc = DateTimeOffset.UtcNow,
            Version = 1
        };
    }
}

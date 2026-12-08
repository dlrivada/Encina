using Encina.Compliance.ProcessorAgreements;
using Encina.Compliance.ProcessorAgreements.Aggregates;
using Encina.Compliance.ProcessorAgreements.Model;
using Encina.Compliance.ProcessorAgreements.ReadModels;
using Encina.Compliance.ProcessorAgreements.Services;
using Encina.Marten;
using Encina.Marten.Projections;
using Encina.Tenancy;
using LanguageExt;
using static LanguageExt.Prelude;

namespace Encina.GuardTests.Compliance.ProcessorAgreements;

/// <summary>
/// Method-level guard tests for <see cref="DefaultDPAService"/>.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="DefaultDPAService"/> is an <c>internal sealed</c> class accessible via
/// <c>InternalsVisibleTo("Encina.GuardTests")</c>.
/// </para>
/// <para>
/// The public methods of <see cref="DefaultDPAService"/> (ExecuteDPAAsync, AmendDPAAsync,
/// GetDPAAsync, etc.) do NOT use <c>ArgumentNullException.ThrowIfNull</c> on their parameters;
/// they rely on the constructor-injected dependencies being non-null and use try/catch for
/// runtime errors. This test class validates that the constructor guards are comprehensive and
/// that the parameters which accept <c>null</c> (the optional tenant provider, and the tenant and
/// module of <see cref="DefaultDPAService.ExecuteDPAAsync"/>) give a valid result.
/// </para>
/// </remarks>
public sealed class DefaultDPAServiceMethodGuardTests
{
    private readonly IAggregateRepository<DPAAggregate> _repository =
        Substitute.For<IAggregateRepository<DPAAggregate>>();

    private readonly IReadModelRepository<DPAReadModel> _readModelRepository =
        Substitute.For<IReadModelRepository<DPAReadModel>>();

    private readonly IAggregateRepository<ProcessorAggregate> _processorRepository =
        Substitute.For<IAggregateRepository<ProcessorAggregate>>();

    private readonly ICacheProvider _cache = Substitute.For<ICacheProvider>();
    private readonly TimeProvider _timeProvider = TimeProvider.System;
    private readonly IOptions<ProcessorAgreementOptions> _options = Options.Create(new ProcessorAgreementOptions());
    private readonly IRequestContextAccessor _requestContextAccessor = Substitute.For<IRequestContextAccessor>();

    private readonly ILogger<DefaultDPAService> _logger =
        NullLogger<DefaultDPAService>.Instance;

    #region Constructor Guard Completeness

    /// <summary>
    /// Verifies that the constructor accepts all valid non-null parameters without throwing,
    /// with and without the optional tenant provider.
    /// </summary>
    [Fact]
    public void Constructor_AllValidParameters_DoesNotThrow()
    {
        Should.NotThrow(() => new DefaultDPAService(
            _repository, _readModelRepository, _processorRepository, _cache, _timeProvider, _options,
            _requestContextAccessor, _logger));
        Should.NotThrow(() => new DefaultDPAService(
            _repository, _readModelRepository, _processorRepository, _cache, _timeProvider, _options,
            _requestContextAccessor, _logger, Substitute.For<ITenantProvider>()));
    }

    /// <summary>
    /// Verifies that all eight required constructor parameters are individually guarded by
    /// trying each null permutation and expecting ArgumentNullException.
    /// </summary>
    [Fact]
    public void Constructor_EachParameter_IsGuarded()
    {
        Should.Throw<ArgumentNullException>(
            () => new DefaultDPAService(null!, _readModelRepository, _processorRepository, _cache, _timeProvider, _options, _requestContextAccessor, _logger))
            .ParamName.ShouldBe("repository");

        Should.Throw<ArgumentNullException>(
            () => new DefaultDPAService(_repository, null!, _processorRepository, _cache, _timeProvider, _options, _requestContextAccessor, _logger))
            .ParamName.ShouldBe("readModelRepository");

        Should.Throw<ArgumentNullException>(
            () => new DefaultDPAService(_repository, _readModelRepository, null!, _cache, _timeProvider, _options, _requestContextAccessor, _logger))
            .ParamName.ShouldBe("processorRepository");

        Should.Throw<ArgumentNullException>(
            () => new DefaultDPAService(_repository, _readModelRepository, _processorRepository, null!, _timeProvider, _options, _requestContextAccessor, _logger))
            .ParamName.ShouldBe("cache");

        Should.Throw<ArgumentNullException>(
            () => new DefaultDPAService(_repository, _readModelRepository, _processorRepository, _cache, null!, _options, _requestContextAccessor, _logger))
            .ParamName.ShouldBe("timeProvider");

        Should.Throw<ArgumentNullException>(
            () => new DefaultDPAService(_repository, _readModelRepository, _processorRepository, _cache, _timeProvider, null!, _requestContextAccessor, _logger))
            .ParamName.ShouldBe("options");

        Should.Throw<ArgumentNullException>(
            () => new DefaultDPAService(_repository, _readModelRepository, _processorRepository, _cache, _timeProvider, _options, null!, _logger))
            .ParamName.ShouldBe("requestContextAccessor");

        Should.Throw<ArgumentNullException>(
            () => new DefaultDPAService(_repository, _readModelRepository, _processorRepository, _cache, _timeProvider, _options, _requestContextAccessor, null!))
            .ParamName.ShouldBe("logger");
    }

    #endregion

    #region Nullable parameters accept null

    /// <summary>
    /// A null tenant and module on a single-tenant application execute the DPA in the null-tenant
    /// scope: a valid result, not an exception.
    /// </summary>
    [Fact]
    public async Task ExecuteDPAAsync_NullTenantAndModule_ExecuteInTheNullTenantScope()
    {
        var processorId = Guid.NewGuid();
        _processorRepository.LoadAsync(processorId, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, ProcessorAggregate>(ProcessorAggregate.Register(
                processorId, "Processor", "DE", null, null, 0, SubProcessorAuthorizationType.General,
                _timeProvider.GetUtcNow(), tenantId: null)));
        _repository.CreateAsync(Arg.Any<DPAAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));
        var sut = new DefaultDPAService(
            _repository, _readModelRepository, _processorRepository, _cache, _timeProvider, _options,
            _requestContextAccessor, _logger, tenantProvider: null);

        var result = await sut.ExecuteDPAAsync(
            processorId, Terms(), false, ["analytics"], _timeProvider.GetUtcNow(),
            expiresAtUtc: null, tenantId: null, moduleId: null);

        result.IsRight.ShouldBeTrue();
    }

    /// <summary>
    /// A DPA with a null expiry and tenant is indefinite and in the null-tenant scope: the validation
    /// succeeds with a null <see cref="DPAValidationResult.ExpiresAtUtc"/> (#4728).
    /// </summary>
    [Fact]
    public async Task ValidateDPAAsync_DPAWithNullExpiry_IsValidWithoutAnExpiryDate()
    {
        var dpa = new DPAReadModel
        {
            Id = Guid.NewGuid(),
            ProcessorId = Guid.NewGuid(),
            Status = DPAStatus.Active,
            MandatoryTerms = Terms(),
            ProcessingPurposes = ["analytics"],
            ExpiresAtUtc = null,
            TenantId = null
        };
        _readModelRepository.QueryAsync(
                Arg.Any<Func<IQueryable<DPAReadModel>, IQueryable<DPAReadModel>>>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, IReadOnlyList<DPAReadModel>>([dpa]));
        var sut = new DefaultDPAService(
            _repository, _readModelRepository, _processorRepository, _cache, _timeProvider, _options,
            _requestContextAccessor, _logger, tenantProvider: null);

        var result = await sut.ValidateDPAAsync(dpa.ProcessorId);

        var validation = result.Match(Right: v => v, Left: _ => throw new InvalidOperationException("Left"));
        validation.IsValid.ShouldBeTrue();
        validation.ExpiresAtUtc.ShouldBeNull();
    }

    #endregion

    private static DPAMandatoryTerms Terms() => new()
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
}

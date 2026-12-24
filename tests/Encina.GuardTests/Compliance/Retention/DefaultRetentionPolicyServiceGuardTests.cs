using Encina.Compliance.Retention;
using Encina.Compliance.Retention.Aggregates;
using Encina.Compliance.Retention.ReadModels;
using Encina.Compliance.Retention.Services;
using Encina.Marten;
using Encina.Marten.Projections;

namespace Encina.GuardTests.Compliance.Retention;

/// <summary>
/// Guard tests for <see cref="DefaultRetentionPolicyService"/> constructor null parameter handling.
/// </summary>
public sealed class DefaultRetentionPolicyServiceGuardTests
{
    private readonly IAggregateRepository<RetentionPolicyAggregate> _repository =
        Substitute.For<IAggregateRepository<RetentionPolicyAggregate>>();

    private readonly IReadModelRepository<RetentionPolicyReadModel> _readModelRepository =
        Substitute.For<IReadModelRepository<RetentionPolicyReadModel>>();

    private readonly IOptions<RetentionOptions> _options =
        Options.Create(new RetentionOptions());

    private readonly IRequestContextAccessor _requestContextAccessor =
        Substitute.For<IRequestContextAccessor>();

    private readonly TimeProvider _timeProvider = TimeProvider.System;

    private readonly ILogger<DefaultRetentionPolicyService> _logger =
        NullLogger<DefaultRetentionPolicyService>.Instance;

    #region Constructor Guards

    /// <summary>
    /// Verifies that the constructor throws ArgumentNullException when repository is null.
    /// </summary>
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

    /// <summary>
    /// Verifies that the constructor throws ArgumentNullException when readModelRepository is null.
    /// </summary>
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

    /// <summary>
    /// Verifies that the constructor throws ArgumentNullException when options is null.
    /// </summary>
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

    /// <summary>
    /// Verifies that the constructor throws ArgumentNullException when timeProvider is null.
    /// </summary>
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

    /// <summary>
    /// Verifies that the constructor throws ArgumentNullException when logger is null.
    /// </summary>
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

    [Fact]
    public void Constructor_NullRequestContextAccessor_ThrowsArgumentNullException()
    {
        var act = () => new DefaultRetentionPolicyService(
            _repository,
            _readModelRepository,
            _options,
            _timeProvider,
            _logger,
            null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("requestContextAccessor");
    }

    [Fact]
    public void Constructor_NullTenancySignals_Succeeds()
    {
        var sut = new DefaultRetentionPolicyService(
            _repository,
            _readModelRepository,
            _options,
            _timeProvider,
            _logger,
            _requestContextAccessor,
            tenantProvider: null,
            multiTenancy: null);

        sut.ShouldNotBeNull();
    }

    #endregion

    #region RetentionTenantScope Guards

    [Fact]
    public void TenantScope_NullRequestContextAccessor_ThrowsArgumentNullException()
    {
        var act = () => new RetentionTenantScope(null!, new RetentionOptions(), false, _logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("requestContextAccessor");
    }

    [Fact]
    public void TenantScope_NullOptions_ThrowsArgumentNullException()
    {
        var act = () => new RetentionTenantScope(_requestContextAccessor, null!, false, _logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("options");
    }

    [Fact]
    public void TenantScope_NullLogger_ThrowsArgumentNullException()
    {
        var act = () => new RetentionTenantScope(_requestContextAccessor, new RetentionOptions(), false, null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    [Fact]
    public void LogOptOutOnce_NullOptions_ThrowsArgumentNullException()
    {
        var act = () => RetentionTenantScope.LogOptOutOnce(null!, true, _logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("options");
    }

    [Fact]
    public void LogOptOutOnce_NullLogger_ThrowsArgumentNullException()
    {
        var act = () => RetentionTenantScope.LogOptOutOnce(new RetentionOptions(), true, null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    [Fact]
    public void SkipsSeeding_NullOptions_ThrowsArgumentNullException()
    {
        Action act = () => _ = RetentionTenantScope.SkipsSeeding(null!, Substitute.For<IServiceProvider>(), _logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("options");
    }

    [Fact]
    public void SkipsSeeding_NullServices_ThrowsArgumentNullException()
    {
        Action act = () => _ = RetentionTenantScope.SkipsSeeding(new RetentionOptions(), null!, _logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("services");
    }

    [Fact]
    public void SkipsSeeding_NullLogger_ThrowsArgumentNullException()
    {
        Action act = () => _ = RetentionTenantScope.SkipsSeeding(
            new RetentionOptions(), Substitute.For<IServiceProvider>(), null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    #endregion
}

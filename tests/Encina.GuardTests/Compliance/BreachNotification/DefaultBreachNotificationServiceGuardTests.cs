using Encina.Compliance.BreachNotification;
using Encina.Compliance.BreachNotification.Aggregates;
using Encina.Compliance.BreachNotification.Diagnostics;
using Encina.Compliance.BreachNotification.Model;
using Encina.Compliance.BreachNotification.ReadModels;
using Encina.Compliance.BreachNotification.Services;
using Encina.Marten;
using Encina.Marten.Projections;
using LanguageExt;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace Encina.GuardTests.Compliance.BreachNotification;

/// <summary>
/// Guard tests for <see cref="DefaultBreachNotificationService"/> and <see cref="BreachTenantScope"/>.
/// </summary>
public sealed class DefaultBreachNotificationServiceGuardTests
{
    private readonly IAggregateRepository<BreachAggregate> _repository =
        Substitute.For<IAggregateRepository<BreachAggregate>>();

    private readonly IReadModelRepository<BreachReadModel> _readModelRepository =
        Substitute.For<IReadModelRepository<BreachReadModel>>();

    private readonly TimeProvider _timeProvider = TimeProvider.System;

    private readonly IOptions<BreachNotificationOptions> _options =
        Options.Create(new BreachNotificationOptions());

    private readonly IRequestContextAccessor _requestContextAccessor =
        Substitute.For<IRequestContextAccessor>();

    private readonly ILogger<DefaultBreachNotificationService> _logger =
        NullLogger<DefaultBreachNotificationService>.Instance;

    #region Constructor Guards

    /// <summary>
    /// Verifies that the constructor throws ArgumentNullException when repository is null.
    /// </summary>
    [Fact]
    public void Constructor_NullRepository_ThrowsArgumentNullException()
    {
        var act = () => new DefaultBreachNotificationService(
            null!, _readModelRepository, _options, _timeProvider, _requestContextAccessor, _logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("repository");
    }

    /// <summary>
    /// Verifies that the constructor throws ArgumentNullException when readModelRepository is null.
    /// </summary>
    [Fact]
    public void Constructor_NullReadModelRepository_ThrowsArgumentNullException()
    {
        var act = () => new DefaultBreachNotificationService(
            _repository, null!, _options, _timeProvider, _requestContextAccessor, _logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("readModelRepository");
    }

    /// <summary>
    /// Verifies that the constructor throws ArgumentNullException when options is null.
    /// </summary>
    [Fact]
    public void Constructor_NullOptions_ThrowsArgumentNullException()
    {
        var act = () => new DefaultBreachNotificationService(
            _repository, _readModelRepository, null!, _timeProvider, _requestContextAccessor, _logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("options");
    }

    /// <summary>
    /// Verifies that the constructor throws ArgumentNullException when timeProvider is null.
    /// </summary>
    [Fact]
    public void Constructor_NullTimeProvider_ThrowsArgumentNullException()
    {
        var act = () => new DefaultBreachNotificationService(
            _repository, _readModelRepository, _options, null!, _requestContextAccessor, _logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("timeProvider");
    }

    /// <summary>
    /// Verifies that the constructor throws ArgumentNullException when requestContextAccessor is null.
    /// </summary>
    [Fact]
    public void Constructor_NullRequestContextAccessor_ThrowsArgumentNullException()
    {
        var act = () => new DefaultBreachNotificationService(
            _repository, _readModelRepository, _options, _timeProvider, null!, _logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("requestContextAccessor");
    }

    /// <summary>
    /// Verifies that the constructor throws ArgumentNullException when logger is null.
    /// </summary>
    [Fact]
    public void Constructor_NullLogger_ThrowsArgumentNullException()
    {
        var act = () => new DefaultBreachNotificationService(
            _repository, _readModelRepository, _options, _timeProvider, _requestContextAccessor, null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    /// <summary>
    /// The tenant provider is optional: null means the application is not multi-tenant.
    /// </summary>
    [Fact]
    public void Constructor_NullTenantProvider_IsAccepted()
    {
        var act = () => new DefaultBreachNotificationService(
            _repository, _readModelRepository, _options, _timeProvider, _requestContextAccessor, _logger,
            tenantProvider: null);

        Should.NotThrow(act);
    }

    #endregion

    #region BreachTenantScope Guards

    [Fact]
    public void TenantScope_NullRequestContextAccessor_ThrowsArgumentNullException()
    {
        var act = () => new BreachTenantScope(null!, _options.Value, false, _logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("requestContextAccessor");
    }

    [Fact]
    public void TenantScope_NullOptions_ThrowsArgumentNullException()
    {
        var act = () => new BreachTenantScope(_requestContextAccessor, null!, false, _logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("options");
    }

    [Fact]
    public void TenantScope_NullLogger_ThrowsArgumentNullException()
    {
        var act = () => new BreachTenantScope(_requestContextAccessor, _options.Value, false, null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    /// <summary>
    /// A null or empty explicit tenant is a valid input that means "no explicit tenant".
    /// </summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void TenantScope_NoExplicitAndNoAmbientTenant_ResolvesToNull(string? explicitTenantId)
    {
        var scope = new BreachTenantScope(_requestContextAccessor, _options.Value, true, _logger);

        var accepted = scope.TryResolveWrite("RecordBreach", explicitTenantId, out var tenantId, out var error);

        accepted.ShouldBeTrue();
        tenantId.ShouldBeNull();
        error.ShouldBeNull();
        scope.IsRequiredTenantMissing(tenantId).ShouldBeTrue();
    }

    [Fact]
    public void TenantScope_ContradictingTenant_IsRefused()
    {
        var context = Substitute.For<IRequestContext>();
        context.TenantId.Returns("tenant-a");
        _requestContextAccessor.RequestContext.Returns(context);
        var scope = new BreachTenantScope(_requestContextAccessor, _options.Value, true, _logger);

        var accepted = scope.TryResolveWrite("RecordBreach", "tenant-b", out var tenantId, out var error);

        accepted.ShouldBeFalse();
        tenantId.ShouldBeNull();
        error.ShouldNotBeNull();
        scope.IsRequiredTenantMissing("tenant-a").ShouldBeFalse();
    }

    #endregion

    #region Service operations

    /// <summary>
    /// The tenant of a new breach is optional, so a null tenant id records the breach.
    /// </summary>
    [Fact]
    public async Task RecordBreachAsync_NullTenantId_RecordsTheBreach()
    {
        _repository
            .CreateAsync(Arg.Any<BreachAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Prelude.Right<EncinaError, Unit>(Unit.Default));
        var service = new DefaultBreachNotificationService(
            _repository, _readModelRepository, _options, _timeProvider, _requestContextAccessor, _logger);

        var result = await service.RecordBreachAsync("n", BreachSeverity.High, "r", 1, "d", tenantId: null);

        result.IsRight.ShouldBeTrue();
    }

    #endregion

    #region Diagnostics outcome recorders

    /// <summary>
    /// The activity is null when no listener is attached, so the outcome recorders accept null.
    /// </summary>
    [Fact]
    public void DiagnosticsRecorders_NullActivity_DoNothing()
    {
        var act = () =>
        {
            BreachNotificationDiagnostics.RecordCompleted(null);
            BreachNotificationDiagnostics.RecordFailed(null, "reason");
            BreachNotificationDiagnostics.RecordSkipped(null);
        };

        Should.NotThrow(act);
    }

    #endregion
}

using Encina.Compliance.BreachNotification.Aggregates;
using Encina.Compliance.BreachNotification.Diagnostics;
using Encina.Compliance.BreachNotification.ReadModels;
using Encina.Compliance.BreachNotification.Services;
using Encina.Marten;
using Encina.Marten.Projections;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Encina.GuardTests.Compliance.BreachNotification;

/// <summary>
/// Guard tests for <see cref="DefaultBreachNotificationService"/> constructor null parameter handling.
/// </summary>
public sealed class DefaultBreachNotificationServiceGuardTests
{
    private readonly IAggregateRepository<BreachAggregate> _repository =
        Substitute.For<IAggregateRepository<BreachAggregate>>();

    private readonly IReadModelRepository<BreachReadModel> _readModelRepository =
        Substitute.For<IReadModelRepository<BreachReadModel>>();

    private readonly TimeProvider _timeProvider = TimeProvider.System;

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
            null!,
            _readModelRepository,
            _timeProvider,
            _logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("repository");
    }

    /// <summary>
    /// Verifies that the constructor throws ArgumentNullException when readModelRepository is null.
    /// </summary>
    [Fact]
    public void Constructor_NullReadModelRepository_ThrowsArgumentNullException()
    {
        var act = () => new DefaultBreachNotificationService(
            _repository,
            null!,
            _timeProvider,
            _logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("readModelRepository");
    }

    /// <summary>
    /// Verifies that the constructor throws ArgumentNullException when timeProvider is null.
    /// </summary>
    [Fact]
    public void Constructor_NullTimeProvider_ThrowsArgumentNullException()
    {
        var act = () => new DefaultBreachNotificationService(
            _repository,
            _readModelRepository,
            null!,
            _logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("timeProvider");
    }

    /// <summary>
    /// Verifies that the constructor throws ArgumentNullException when logger is null.
    /// </summary>
    [Fact]
    public void Constructor_NullLogger_ThrowsArgumentNullException()
    {
        var act = () => new DefaultBreachNotificationService(
            _repository,
            _readModelRepository,
            _timeProvider,
            null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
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

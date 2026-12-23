using Encina.Compliance.DPIA;

namespace Encina.GuardTests.Compliance.DPIA;

/// <summary>
/// Guard tests for <see cref="DPIAReviewReminderService"/> to verify null parameter handling.
/// </summary>
public class DPIAReviewReminderServiceGuardTests
{
    private readonly IServiceScopeFactory _scopeFactory = Substitute.For<IServiceScopeFactory>();
    private readonly IOptions<DPIAOptions> _options = Options.Create(new DPIAOptions());
    private readonly TimeProvider _timeProvider = TimeProvider.System;
    private readonly ILogger<DPIAReviewReminderService> _logger =
        NullLogger<DPIAReviewReminderService>.Instance;

    #region Constructor Guards

    /// <summary>
    /// Verifies that the constructor throws ArgumentNullException when scopeFactory is null.
    /// </summary>
    [Fact]
    public void Constructor_NullScopeFactory_ThrowsArgumentNullException()
    {
        var act = () => new DPIAReviewReminderService(null!, _options, _timeProvider, _logger);

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("scopeFactory");
    }

    /// <summary>
    /// Verifies that the constructor throws ArgumentNullException when options is null.
    /// </summary>
    [Fact]
    public void Constructor_NullOptions_ThrowsArgumentNullException()
    {
        var act = () => new DPIAReviewReminderService(_scopeFactory, null!, _timeProvider, _logger);

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("options");
    }

    /// <summary>
    /// Verifies that the constructor throws ArgumentNullException when timeProvider is null.
    /// </summary>
    [Fact]
    public void Constructor_NullTimeProvider_ThrowsArgumentNullException()
    {
        var act = () => new DPIAReviewReminderService(_scopeFactory, _options, null!, _logger);

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("timeProvider");
    }

    /// <summary>
    /// Verifies that the constructor throws ArgumentNullException when logger is null.
    /// </summary>
    [Fact]
    public void Constructor_NullLogger_ThrowsArgumentNullException()
    {
        var act = () => new DPIAReviewReminderService(_scopeFactory, _options, _timeProvider, null!);

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("logger");
    }

    #endregion

    #region Execution Guards

    /// <summary>
    /// Verifies that a scope factory that throws fails the cycle without faulting the service.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_ScopeFactoryThrows_DoesNotFaultTheService()
    {
        var cycleStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _scopeFactory.CreateScope().Returns<IServiceScope>(_ =>
        {
            cycleStarted.TrySetResult();
            throw new InvalidOperationException("no scope");
        });
        using var sut = new DPIAReviewReminderService(_scopeFactory, _options, _timeProvider, _logger);

        await sut.StartAsync(CancellationToken.None);
        await cycleStarted.Task.WaitAsync(TimeSpan.FromSeconds(30));
        await Should.NotThrowAsync(() => sut.StopAsync(CancellationToken.None));

        (sut.ExecuteTask?.IsFaulted).ShouldBe(false);
    }

    #endregion
}

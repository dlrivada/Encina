namespace Encina.Messaging.RoutingSlip;

/// <summary>
/// Configuration options for routing slip processing.
/// </summary>
public sealed class RoutingSlipOptions
{
    /// <summary>The longest delay a timer supports (about 49.7 days).</summary>
    private static readonly TimeSpan MaxTimeout = TimeSpan.FromMilliseconds(uint.MaxValue - 1);

    /// <summary>
    /// Gets or sets the timeout of a routing slip that sets none with
    /// <see cref="RoutingSlipBuilder{TData}.WithTimeout"/>.
    /// </summary>
    /// <remarks>
    /// The bound covers the steps and the completion handler of one run, not the compensations.
    /// When it elapses the runner cancels the token passed to them, so they must honour it, and
    /// returns a <c>Left</c> with <see cref="RoutingSlipErrorCodes.Timeout"/>. A completion handler
    /// that ignores its token and finishes after the bound keeps its effects, while the steps are
    /// compensated.
    /// </remarks>
    /// <value>Defaults to 30 minutes.</value>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The value is zero, negative or longer than a timer supports (about 49.7 days).
    /// </exception>
    public TimeSpan DefaultTimeout
    {
        get;
        set => field = ValidateTimeout(value, nameof(value));
    } = TimeSpan.FromMinutes(30);

    /// <summary>
    /// Gets or sets how often to check for stuck routing slips.
    /// </summary>
    /// <value>Defaults to 5 minutes.</value>
    public TimeSpan StuckCheckInterval { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Gets or sets the threshold for considering a routing slip stuck.
    /// </summary>
    /// <value>Defaults to 10 minutes.</value>
    public TimeSpan StuckThreshold { get; set; } = TimeSpan.FromMinutes(10);

    /// <summary>
    /// Gets or sets the maximum number of routing slips to process in a single batch.
    /// </summary>
    /// <value>Defaults to 100.</value>
    public int BatchSize { get; set; } = 100;

    /// <summary>
    /// Gets or sets whether to continue compensation on failure.
    /// </summary>
    /// <remarks>
    /// When true, if a compensation step fails, the runner will continue
    /// with the remaining compensation steps. When false, it will stop
    /// immediately: the remaining compensations are not run. In both cases the run returns a
    /// <c>Left</c> with <see cref="RoutingSlipErrorCodes.CompensationFailed"/> that lists the
    /// steps left undone (see <see cref="RoutingSlipErrorDetails"/>).
    /// </remarks>
    /// <value>Defaults to true.</value>
    public bool ContinueCompensationOnFailure { get; set; } = true;

    /// <summary>Rejects a timeout the runner cannot enforce.</summary>
    internal static TimeSpan ValidateTimeout(TimeSpan timeout, string paramName)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(timeout, TimeSpan.Zero, paramName);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(timeout, MaxTimeout, paramName);
        return timeout;
    }
}

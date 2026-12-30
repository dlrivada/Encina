using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

using Encina.Diagnostics;
using LanguageExt;

using Microsoft.Extensions.Logging;

using static LanguageExt.Prelude;

namespace Encina.Messaging.RoutingSlip;

/// <summary>
/// Executes routing slip definitions with full lifecycle management.
/// </summary>
/// <remarks>
/// <para>
/// The routing slip runner handles step execution, dynamic route modification,
/// and compensation on failure.
/// </para>
/// <para>
/// A run is bounded by the slip's own timeout, or by <see cref="RoutingSlipOptions.DefaultTimeout"/>.
/// The token passed to the steps and the completion handler is cancelled by the caller's token or by
/// that bound, measured with the runner's <see cref="TimeProvider"/>. A run whose elapsed time has reached
/// the bound is past it even when the timer that cancels the token has not fired yet.
/// </para>
/// </remarks>
public sealed class RoutingSlipRunner : IRoutingSlipRunner
{
    private readonly IRequestContextAccessor _requestContextAccessor;
    private readonly RoutingSlipOptions _options;
    private readonly ILogger<RoutingSlipRunner> _logger;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="RoutingSlipRunner"/> class.
    /// </summary>
    /// <param name="requestContextAccessor">
    /// Accessor for the ambient request context. Every run resolves the current context (or a
    /// fresh one when none is in flight) instead of capturing a snapshot at construction time,
    /// since this runner is registered as scoped but may outlive the caller's own dispatch.
    /// </param>
    /// <param name="options">The routing slip options.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="timeProvider">Optional time provider for testability.</param>
    public RoutingSlipRunner(
        IRequestContextAccessor requestContextAccessor,
        RoutingSlipOptions options,
        ILogger<RoutingSlipRunner> logger,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(requestContextAccessor);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);

        _requestContextAccessor = requestContextAccessor;
        _options = options;
        _logger = logger;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <inheritdoc />
    public ValueTask<Either<EncinaError, RoutingSlipResult<TData>>> RunAsync<TData>(
        BuiltRoutingSlipDefinition<TData> definition,
        CancellationToken cancellationToken = default)
        where TData : class, new()
    {
        return RunAsync(definition, new TData(), cancellationToken);
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, RoutingSlipResult<TData>>> RunAsync<TData>(
        BuiltRoutingSlipDefinition<TData> definition,
        TData initialData,
        CancellationToken cancellationToken = default)
        where TData : class, new()
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(initialData);

        var startedAt = _timeProvider.GetTimestamp();
        var routingSlipId = Guid.NewGuid();
        var stopwatch = Stopwatch.StartNew();
        var initialStepCount = definition.Steps.Count;

        // The ambient context set by IEncina.Send/Publish/Stream wins; a run started outside a
        // dispatch (a background job invoking the routing slip directly) gets a fresh context
        // instead of a null one, since steps require a non-null IRequestContext.
        var requestContext = _requestContextAccessor.RequestContext ?? RequestContext.Create();

        // Create mutable copies for the context
        var remainingSteps = new List<RoutingSlipStepDefinition<TData>>(definition.Steps);
        var activityLog = new List<RoutingSlipActivityEntry<TData>>();

        var context = new RoutingSlipContext<TData>(
            routingSlipId,
            definition.SlipType,
            requestContext,
            remainingSteps,
            activityLog);

        RoutingSlipLog.Started(_logger, routingSlipId, definition.SlipType, initialStepCount);

        var progress = new StepProgress<TData>(initialData);

        var timeout = definition.Timeout ?? _options.DefaultTimeout;
        using var expiry = new CancellationTokenSource();
        using var run = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, expiry.Token);
        using var timer = StartExpiryTimer(expiry, routingSlipId, timeout);
        var bound = new RunBound(_timeProvider, startedAt, timeout, expiry.Token, cancellationToken);

        try
        {
            // Execute steps until the itinerary is empty
            var failure = await ExecuteStepsAsync(context, remainingSteps, progress, bound, run.Token)
                .ConfigureAwait(false);
            if (failure is { } stepError)
            {
                stopwatch.Stop();
                return stepError;
            }

            // Read before the completion handler: nothing it adds to the itinerary ever runs
            var stepsAdded = context.StepsAddedCount;
            var stepsRemoved = context.StepsRemovedCount;

            await CompleteAsync(definition, context, progress.CurrentData, bound, run.Token).ConfigureAwait(false);

            stopwatch.Stop();

            RoutingSlipLog.Completed(_logger, routingSlipId, progress.StepsExecuted, stopwatch.Elapsed);

            return new RoutingSlipResult<TData>(
                routingSlipId,
                progress.CurrentData,
                progress.StepsExecuted,
                stepsAdded,
                stepsRemoved,
                stopwatch.Elapsed,
                activityLog);
        }
        catch (Exception ex)
        {
            return await CompensateInterruptedAsync(context, bound, ex).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Cancels <paramref name="expiry"/> when the time bound elapses. The callbacks that steps and
    /// the completion handler registered on their token run inside this timer callback, which must
    /// never throw: with the system clock an exception there ends the process.
    /// </summary>
    private ITimer StartExpiryTimer(CancellationTokenSource expiry, Guid routingSlipId, TimeSpan timeout) =>
        _timeProvider.CreateTimer(
            _ =>
            {
                try
                {
                    expiry.Cancel();
                }
                catch (ObjectDisposedException)
                {
                    // The run ended while the timer was firing: nothing is left to cancel.
                }
                catch (Exception ex)
                {
                    RoutingSlipLog.ExpiryCallbackFailed(_logger, routingSlipId, ex.GetBaseException().GetType().Name, ex.ForLogging());
                }
            },
            state: null,
            timeout,
            Timeout.InfiniteTimeSpan);

    /// <summary>
    /// Compensates a run that an exception ended: a cancellation asked by the caller, the expiry of
    /// the time bound, or else a failure (a step's own cancellation included).
    /// </summary>
    private Task<EncinaError> CompensateInterruptedAsync<TData>(
        RoutingSlipContext<TData> context,
        RunBound bound,
        Exception exception)
        where TData : class
    {
        if (exception is OperationCanceledException && bound.Caller.IsCancellationRequested)
        {
            RoutingSlipLog.Cancelled(_logger, context.RoutingSlipId);

            var cancelled = EncinaErrors.Create(RoutingSlipErrorCodes.HandlerCancelled, ErrorCategory.Cancelled, "Routing slip was cancelled");
            return CompensateAsync(context, cancelled);
        }

        if (bound.Expired)
        {
            return CompensateTimedOutAsync(context, bound, exception);
        }

        RoutingSlipLog.Exception(_logger, context.RoutingSlipId, exception.GetType().Name, exception.ForLogging());

        var failed = EncinaErrors.Create(RoutingSlipErrorCodes.HandlerFailed, ErrorCategory.Internal, exception.Message);
        return CompensateAsync(context, failed, exception);
    }

    /// <summary>
    /// Runs the completion handler, if the slip has one, and ends the run as timed out when the
    /// time bound elapsed before it finished.
    /// </summary>
    private async Task CompleteAsync<TData>(
        BuiltRoutingSlipDefinition<TData> definition,
        RoutingSlipContext<TData> context,
        TData data,
        RunBound bound,
        CancellationToken runToken)
        where TData : class, new()
    {
        if (definition.OnCompletion is not null)
        {
            // Nothing new starts after the bound, whether or not the caller also cancelled: the
            // handler of the exception decides which of the two is reported.
            bound.ThrowIfElapsed();

            RoutingSlipLog.CompletionHandlerExecuting(_logger, context.RoutingSlipId);
            await definition.OnCompletion(data, context, runToken).ConfigureAwait(false);
            RoutingSlipLog.CompletionHandlerCompleted(_logger, context.RoutingSlipId);
        }

        // Work that ignored its token and finished late is still a run that overran its bound.
        bound.ThrowIfElapsed();
    }

    /// <summary>
    /// Compensates a run that an exception ended after its time bound elapsed.
    /// </summary>
    private Task<EncinaError> CompensateTimedOutAsync<TData>(
        RoutingSlipContext<TData> context,
        RunBound bound,
        Exception exception)
        where TData : class
    {
        // A cancellation is the expected effect of the expiry; anything else must stay visible.
        Exception? cause = exception is OperationCanceledException ? null : exception;
        if (cause is not null)
        {
            RoutingSlipLog.Exception(_logger, context.RoutingSlipId, cause.GetType().Name, cause.ForLogging());
        }

        return CompensateAsync(context, TimedOut(context.RoutingSlipId, bound.Timeout), cause);
    }

    private EncinaError TimedOut(Guid routingSlipId, TimeSpan timeout)
    {
        RoutingSlipLog.TimedOut(_logger, routingSlipId, timeout);

        return EncinaErrors.Create(RoutingSlipErrorCodes.Timeout, ErrorCategory.Timeout, $"Routing slip timed out after {timeout}");
    }

    /// <summary>
    /// Executes the itinerary until it is empty, updating <paramref name="progress"/>.
    /// </summary>
    /// <returns>
    /// <see langword="null"/> when every step succeeded; otherwise the error of the failed step,
    /// after the completed steps have been compensated.
    /// </returns>
    private async Task<EncinaError?> ExecuteStepsAsync<TData>(
        RoutingSlipContext<TData> context,
        List<RoutingSlipStepDefinition<TData>> remainingSteps,
        StepProgress<TData> progress,
        RunBound bound,
        CancellationToken runToken)
        where TData : class, new()
    {
        while (remainingSteps.Count > 0)
        {
            var failure = await ExecuteNextStepAsync(context, remainingSteps, progress, bound, runToken)
                .ConfigureAwait(false);
            if (failure is not null)
            {
                return failure;
            }
        }

        return null;
    }

    /// <summary>
    /// Pops and executes the next step of the itinerary.
    /// </summary>
    /// <returns>
    /// <see langword="null"/> when the step succeeded; otherwise the step's error, after compensation.
    /// </returns>
    private async Task<EncinaError?> ExecuteNextStepAsync<TData>(
        RoutingSlipContext<TData> context,
        List<RoutingSlipStepDefinition<TData>> remainingSteps,
        StepProgress<TData> progress,
        RunBound bound,
        CancellationToken runToken)
        where TData : class, new()
    {
        runToken.ThrowIfCancellationRequested();
        bound.ThrowIfElapsed();

        // Pop the next step
        var step = remainingSteps[0];
        remainingSteps.RemoveAt(0);

        var stepsAddedBefore = context.StepsAddedCount;
        RoutingSlipLog.StepExecuting(_logger, context.RoutingSlipId, progress.StepsExecuted + 1, step.Name);

        var stepResult = await step.Execute(progress.CurrentData, context, runToken)
            .ConfigureAwait(false);

        if (stepResult.IsLeft)
        {
            return await FailStepAsync(context, step, stepResult, progress, bound).ConfigureAwait(false);
        }

        RecordStepSuccess(context, step, stepResult, stepsAddedBefore, progress);
        return null;
    }

    private async Task<EncinaError> FailStepAsync<TData>(
        RoutingSlipContext<TData> context,
        RoutingSlipStepDefinition<TData> step,
        Either<EncinaError, TData> stepResult,
        StepProgress<TData> progress,
        RunBound bound)
        where TData : class, new()
    {
        // Step failed - start compensation
        var error = stepResult.Match(
            Right: _ => EncinaErrors.Create(RoutingSlipErrorCodes.StepFailed, ErrorCategory.Internal, "Unexpected"),
            Left: e => e);

        // Only the error code: EncinaError.Message can carry personal data (#1259 review).
        RoutingSlipLog.StepFailed(_logger, context.RoutingSlipId, progress.StepsExecuted + 1, step.Name, error.GetCode().IfNone("encina.unknown"));

        // A step that answers the cancelled token with a Left is still a timeout.
        var outcome = bound.Expired ? TimedOut(context.RoutingSlipId, bound.Timeout) : error;

        return await CompensateAsync(context, outcome).ConfigureAwait(false);
    }

    private void RecordStepSuccess<TData>(
        RoutingSlipContext<TData> context,
        RoutingSlipStepDefinition<TData> step,
        Either<EncinaError, TData> stepResult,
        int stepsAddedBefore,
        StepProgress<TData> progress)
        where TData : class, new()
    {
        // Update data
        progress.CurrentData = stepResult.Match(
            Right: data => data,
            Left: _ => progress.CurrentData);

        // Log if steps were added during this execution
        var stepsAddedThisStep = context.StepsAddedCount - stepsAddedBefore;
        if (stepsAddedThisStep > 0)
        {
            RoutingSlipLog.StepsModified(_logger, context.RoutingSlipId, step.Name, stepsAddedThisStep);
        }

        // Record activity for compensation
        context.RecordActivity(new RoutingSlipActivityEntry<TData>(
            step.Name,
            progress.CurrentData,
            step.Compensate,
            _timeProvider.GetUtcNow().UtcDateTime,
            step.Metadata));

        progress.StepsExecuted++;
        RoutingSlipLog.StepCompleted(_logger, context.RoutingSlipId, progress.StepsExecuted, step.Name);
    }

    /// <summary>The time bound of one run, told apart from the caller's cancellation.</summary>
    private readonly record struct RunBound(
        TimeProvider Clock,
        long StartedAt,
        TimeSpan Timeout,
        CancellationToken Expiry,
        CancellationToken Caller)
    {
        public bool Expired => Elapsed && !Caller.IsCancellationRequested;

        // The elapsed time counts too: the timer callback that cancels Expiry can still be waiting for a thread.
        private bool Elapsed => Expiry.IsCancellationRequested || Clock.GetElapsedTime(StartedAt) >= Timeout;

        public void ThrowIfElapsed()
        {
            if (Elapsed)
            {
                throw new OperationCanceledException();
            }
        }
    }

    private sealed class StepProgress<TData>(TData initialData)
        where TData : class
    {
        public TData CurrentData { get; set; } = initialData;

        public int StepsExecuted { get; set; }
    }

    /// <summary>
    /// Undoes the completed steps and decides what the failed run returns.
    /// </summary>
    /// <param name="context">The context of the run.</param>
    /// <param name="outcome">The error the run returns when every step is undone.</param>
    /// <param name="cause">The exception that started the compensation, when there is one.</param>
    /// <returns>
    /// <paramref name="outcome"/>, or a <see cref="RoutingSlipErrorCodes.CompensationFailed"/>
    /// error when a step was left undone.
    /// </returns>
    private async Task<EncinaError> CompensateAsync<TData>(
        RoutingSlipContext<TData> context,
        EncinaError outcome,
        Exception? cause = null)
        where TData : class
    {
        var undone = await RunCompensationsAsync(context).ConfigureAwait(false);

        if (undone.Count == 0)
        {
            return outcome;
        }

        RoutingSlipLog.CompensationIncomplete(_logger, context.RoutingSlipId, undone.Count);

        return EncinaErrors.Create(
            RoutingSlipErrorCodes.CompensationFailed,
            ErrorCategory.Internal,
            "Routing slip compensation failed: the completed steps were not all undone",
            cause,
            new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                [RoutingSlipErrorDetails.TriggerCode] = outcome.GetCode().IfNone("encina.unknown"),
                [RoutingSlipErrorDetails.CompensationFailures] = undone
            });
    }

    /// <summary>
    /// Runs the compensations in reverse order. Compensations never run under the caller's
    /// token: completed work must be undone even when the caller has stopped waiting.
    /// Each one runs at most once and none of their exceptions escapes.
    /// </summary>
    /// <returns>The details entry of each step left undone; empty when all were undone.</returns>
    private async Task<IReadOnlyList<IReadOnlyDictionary<string, object?>>> RunCompensationsAsync<TData>(
        RoutingSlipContext<TData> context)
        where TData : class
    {
        var activityLog = context.GetActivityLog();
        var undone = new List<IReadOnlyDictionary<string, object?>>();

        if (activityLog.Count == 0)
        {
            return undone;
        }

        RoutingSlipLog.CompensationStarting(_logger, context.RoutingSlipId, activityLog.Count);

        // Compensate in reverse order
        for (var i = activityLog.Count - 1; i >= 0; i--)
        {
            var entry = activityLog[i];
            var failure = await TryCompensateAsync(context, entry, i + 1, undone.Count > 0).ConfigureAwait(false);

            if (failure is not null)
            {
                undone.Add(UndoneStep(i, entry.StepName, failure));
            }
        }

        if (undone.Count == 0)
        {
            RoutingSlipLog.CompensationCompleted(_logger, context.RoutingSlipId);
        }

        return undone;
    }

    /// <summary>
    /// Runs the compensation of one step, unless an earlier failure stopped the compensation.
    /// </summary>
    /// <returns>
    /// <see langword="null"/> when the step needs no further action; otherwise the exception type
    /// name, or <see cref="RoutingSlipErrorCodes.CompensationNotAttempted"/>.
    /// </returns>
    private async Task<string?> TryCompensateAsync<TData>(
        RoutingSlipContext<TData> context,
        RoutingSlipActivityEntry<TData> entry,
        int stepNumber,
        bool earlierFailure)
        where TData : class
    {
        if (entry.Compensate is not { } compensate)
        {
            RoutingSlipLog.StepNoCompensation(_logger, stepNumber, entry.StepName);
            return null;
        }

        if (earlierFailure && !_options.ContinueCompensationOnFailure)
        {
            return RoutingSlipErrorCodes.CompensationNotAttempted;
        }

        try
        {
            RoutingSlipLog.StepCompensating(_logger, stepNumber, entry.StepName);

            // Use the data state from when this step executed
            await compensate(entry.DataAfterExecution, context, CancellationToken.None).ConfigureAwait(false);

            RoutingSlipLog.StepCompensated(_logger, stepNumber, entry.StepName);
            return null;
        }
        catch (Exception ex)
        {
            // Never rethrow: the catch blocks of RunAsync would compensate a second time.
            RoutingSlipLog.CompensationFailed(_logger, stepNumber, entry.StepName, ex.GetType().Name, ex.ForLogging());
            return ex.GetType().Name;
        }
    }

    private static Dictionary<string, object?> UndoneStep(int stepIndex, string stepName, string failure) =>
        new(StringComparer.Ordinal)
        {
            [RoutingSlipErrorDetails.StepIndex] = stepIndex,
            [RoutingSlipErrorDetails.StepName] = stepName,
            [RoutingSlipErrorDetails.Failure] = failure
        };
}

/// <summary>
/// LoggerMessage definitions for high-performance logging.
/// </summary>
[ExcludeFromCodeCoverage]
internal static partial class RoutingSlipLog
{
    [LoggerMessage(
        EventId = 11622,
        Level = LogLevel.Information,
        Message = "Routing slip {RoutingSlipId} started (type: {SlipType}, initial steps: {StepCount})")]
    public static partial void Started(ILogger logger, Guid routingSlipId, string slipType, int stepCount);

    [LoggerMessage(
        EventId = 11623,
        Level = LogLevel.Debug,
        Message = "Routing slip {RoutingSlipId} executing step {StepNumber}: {StepName}")]
    public static partial void StepExecuting(ILogger logger, Guid routingSlipId, int stepNumber, string stepName);

    [LoggerMessage(
        EventId = 11624,
        Level = LogLevel.Debug,
        Message = "Routing slip {RoutingSlipId} step {StepNumber} completed: {StepName}")]
    public static partial void StepCompleted(ILogger logger, Guid routingSlipId, int stepNumber, string stepName);

    [LoggerMessage(
        EventId = 11625,
        Level = LogLevel.Warning,
        Message = "Routing slip {RoutingSlipId} step {StepNumber} failed: {StepName} - {ErrorCode}")]
    public static partial void StepFailed(ILogger logger, Guid routingSlipId, int stepNumber, string stepName, string errorCode);

    [LoggerMessage(
        EventId = 11626,
        Level = LogLevel.Information,
        Message = "Routing slip {RoutingSlipId} completed successfully ({StepsExecuted} steps, {Duration})")]
    public static partial void Completed(ILogger logger, Guid routingSlipId, int stepsExecuted, TimeSpan duration);

    [LoggerMessage(
        EventId = 11627,
        Level = LogLevel.Warning,
        Message = "Routing slip {RoutingSlipId} was cancelled")]
    public static partial void Cancelled(ILogger logger, Guid routingSlipId);

    [LoggerMessage(
        EventId = 11628,
        Level = LogLevel.Error,
        Message = "Routing slip {RoutingSlipId} failed with exception: {ExceptionType}")]
    public static partial void Exception(ILogger logger, Guid routingSlipId, string exceptionType, Exception exception);

    [LoggerMessage(
        EventId = 11629,
        Level = LogLevel.Debug,
        Message = "Routing slip {RoutingSlipId} step {StepName} modified itinerary ({StepsAdded} steps added)")]
    public static partial void StepsModified(ILogger logger, Guid routingSlipId, string stepName, int stepsAdded);

    [LoggerMessage(
        EventId = 11630,
        Level = LogLevel.Debug,
        Message = "Routing slip {RoutingSlipId} executing completion handler")]
    public static partial void CompletionHandlerExecuting(ILogger logger, Guid routingSlipId);

    [LoggerMessage(
        EventId = 11631,
        Level = LogLevel.Debug,
        Message = "Routing slip {RoutingSlipId} completion handler completed")]
    public static partial void CompletionHandlerCompleted(ILogger logger, Guid routingSlipId);

    [LoggerMessage(
        EventId = 11632,
        Level = LogLevel.Information,
        Message = "Routing slip {RoutingSlipId} starting compensation ({StepCount} steps to compensate)")]
    public static partial void CompensationStarting(ILogger logger, Guid routingSlipId, int stepCount);

    [LoggerMessage(
        EventId = 11633,
        Level = LogLevel.Debug,
        Message = "Step {StepNumber} ({StepName}) has no compensation defined")]
    public static partial void StepNoCompensation(ILogger logger, int stepNumber, string stepName);

    [LoggerMessage(
        EventId = 11634,
        Level = LogLevel.Debug,
        Message = "Compensating step {StepNumber}: {StepName}")]
    public static partial void StepCompensating(ILogger logger, int stepNumber, string stepName);

    [LoggerMessage(
        EventId = 11635,
        Level = LogLevel.Debug,
        Message = "Step {StepNumber} ({StepName}) compensation completed")]
    public static partial void StepCompensated(ILogger logger, int stepNumber, string stepName);

    [LoggerMessage(
        EventId = 11636,
        Level = LogLevel.Error,
        Message = "Compensation failed for step {StepNumber} ({StepName}): {ExceptionType}")]
    public static partial void CompensationFailed(ILogger logger, int stepNumber, string stepName, string exceptionType, Exception exception);

    [LoggerMessage(
        EventId = 11637,
        Level = LogLevel.Information,
        Message = "Routing slip {RoutingSlipId} compensation completed")]
    public static partial void CompensationCompleted(ILogger logger, Guid routingSlipId);

    [LoggerMessage(
        EventId = 11730,
        Level = LogLevel.Error,
        Message = "Routing slip {RoutingSlipId} compensation incomplete: {UndoneCount} steps left undone")]
    public static partial void CompensationIncomplete(ILogger logger, Guid routingSlipId, int undoneCount);

    [LoggerMessage(
        EventId = 11731,
        Level = LogLevel.Warning,
        Message = "Routing slip {RoutingSlipId} timed out after {Timeout}")]
    public static partial void TimedOut(ILogger logger, Guid routingSlipId, TimeSpan timeout);

    [LoggerMessage(
        EventId = 11732,
        Level = LogLevel.Error,
        Message = "Routing slip {RoutingSlipId}: a cancellation callback threw when the time bound elapsed: {ExceptionType}")]
    public static partial void ExpiryCallbackFailed(ILogger logger, Guid routingSlipId, string exceptionType, Exception exception);
}

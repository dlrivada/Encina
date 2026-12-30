using Encina.Cdc.Abstractions;
using Encina.Cdc.DeadLetter;
using Encina.Diagnostics;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Encina.Cdc.Processing;

/// <summary>
/// Background service that continuously streams and processes CDC change events.
/// Consumes events from <see cref="ICdcConnector"/> and dispatches them to registered handlers
/// via <see cref="ICdcDispatcher"/>.
/// </summary>
/// <remarks>
/// <para>
/// The processor follows a poll-dispatch-save loop:
/// <list type="number">
///   <item><description>Stream changes from the connector</description></item>
///   <item><description>Dispatch each event to the appropriate handler</description></item>
///   <item><description>Save the position after successful processing</description></item>
/// </list>
/// </para>
/// <para>
/// A dispatch that returns a <c>Left</c> or throws is a failure of that event. The processor retries the same
/// event in place, without leaving the stream, with exponential backoff (<see cref="CdcOptions.BaseRetryDelay"/>),
/// up to <see cref="CdcOptions.MaxRetries"/> retries. Then the event is written to the
/// <see cref="ICdcDeadLetterStore"/>; only after that write succeeds is its position saved and the next event of
/// the same stream read. Without a dead letter store, or while the write fails, the same event keeps being retried:
/// the stream stalls, nothing is skipped and no position is saved past it. The event lives in memory: after a
/// restart it is read again only if the connector resumes from the saved position.
/// </para>
/// <para>
/// A <c>Left</c> yielded by the stream itself has no event to retry, and an exception from the stream or from
/// saving a position ends the cycle too. These cycle failures are counted apart from the event retries, with the
/// same backoff; after <see cref="CdcOptions.MaxRetries"/> consecutive ones with no event handled in between, a
/// placeholder entry is written to the dead letter store and no position is saved. An item that the connector
/// has already consumed is not read again.
/// </para>
/// </remarks>
internal sealed class CdcProcessor : BackgroundService
{
    private const string UnknownErrorCode = "encina.unknown";
    private const string UnknownName = "unknown";

    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<CdcProcessor> _logger;
    private readonly CdcOptions _options;
    private readonly ICdcDeadLetterStore? _deadLetterStore;
    private readonly TimeProvider _timeProvider;

    // Touched only by the single ExecuteAsync loop.
    private int _cycleFailures;

    /// <summary>
    /// Initializes a new instance of the <see cref="CdcProcessor"/> class.
    /// </summary>
    /// <param name="serviceProvider">Service provider for creating scopes.</param>
    /// <param name="logger">Logger for diagnostic information.</param>
    /// <param name="options">Configuration options for CDC processing.</param>
    /// <param name="deadLetterStore">
    /// Optional dead letter store for persisting events that fail after exhausting all retries.
    /// When <c>null</c>, a failing event is retried until it succeeds.
    /// </param>
    /// <param name="timeProvider">
    /// Time provider for retry delays and dead letter timestamps. Defaults to <see cref="TimeProvider.System"/>.
    /// </param>
    public CdcProcessor(
        IServiceProvider serviceProvider,
        ILogger<CdcProcessor> logger,
        CdcOptions options,
        ICdcDeadLetterStore? deadLetterStore = null,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(options);

        _serviceProvider = serviceProvider;
        _logger = logger;
        _options = options;
        _deadLetterStore = deadLetterStore;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            CdcLog.ProcessorDisabled(_logger);
            return;
        }

        CdcLog.ProcessorStarted(_logger, _options.PollingInterval, _options.BatchSize);

        while (!stoppingToken.IsCancellationRequested)
        {
            var failure = await RunCycleAsync(stoppingToken).ConfigureAwait(false);

            if (failure is null)
            {
                _cycleFailures = 0;
            }
            else
            {
                await HandleCycleFailureAsync(failure, stoppingToken).ConfigureAwait(false);
            }

            await DelayAsync(_options.PollingInterval, stoppingToken).ConfigureAwait(false);
        }

        CdcLog.ProcessorStopped(_logger);
    }

    private Task DelayAsync(TimeSpan delay, CancellationToken cancellationToken)
        => Task.Delay(delay, _timeProvider, cancellationToken);

    /// <summary>Runs one poll cycle and returns the failure that ended it, or <c>null</c>.</summary>
    private async Task<Failure?> RunCycleAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await ProcessChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (!(ex is OperationCanceledException && cancellationToken.IsCancellationRequested))
        {
            return new Failure(ex.GetType().Name, ex);
        }
    }

    private async Task HandleCycleFailureAsync(Failure failure, CancellationToken cancellationToken)
    {
        _cycleFailures++;

        if (_cycleFailures <= _options.MaxRetries)
        {
            await RetryAfterErrorAsync(failure, ResolveConnectorId(), _cycleFailures, cancellationToken)
                .ConfigureAwait(false);
            return;
        }

        // Restart the retry series so the delay stays bounded.
        _cycleFailures = 0;
        await TryDeadLetterAsync(failure, failedEvent: null, ResolveConnectorId(), cancellationToken)
            .ConfigureAwait(false);
        await DelayAsync(_options.PollingInterval, cancellationToken).ConfigureAwait(false);
    }

    private async Task RetryAfterErrorAsync(
        Failure failure,
        string connectorId,
        int attempt,
        CancellationToken cancellationToken)
    {
        var delay = CalculateRetryDelay(attempt);

        CdcLog.RetryingAfterError(
            _logger, failure.Exception?.ForLogging(), connectorId, attempt, _options.MaxRetries, delay);

        await DelayAsync(delay, cancellationToken).ConfigureAwait(false);
    }

    private string ResolveConnectorId()
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var connector = scope.ServiceProvider.GetService<ICdcConnector>();
            return connector?.ConnectorId ?? UnknownName;
        }
        catch (Exception ex)
        {
            CdcLog.ErrorProcessingChangeEvents(_logger, ex.ForLogging(), UnknownName);
            return UnknownName;
        }
    }

    private async Task<Failure?> ProcessChangesAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var connector = scope.ServiceProvider.GetRequiredService<ICdcConnector>();
        var positionStore = scope.ServiceProvider.GetRequiredService<ICdcPositionStore>();
        var pipeline = new Pipeline(connector.ConnectorId, positionStore);

        var totalCount = 0;
        var failureCount = 0;
        Failure? streamFailure = null;

        await foreach (var changeResult in connector.StreamChangesAsync(cancellationToken).ConfigureAwait(false))
        {
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            totalCount++;

            if (changeResult.IsLeft)
            {
                streamFailure = ReportStreamFailure(pipeline, changeResult, cancellationToken);
                failureCount++;
                break;
            }

            var dispatched = await ProcessEventAsync(pipeline, (ChangeEvent)changeResult, cancellationToken)
                .ConfigureAwait(false);
            failureCount += dispatched ? 0 : 1;

            if (totalCount >= _options.BatchSize)
            {
                break;
            }
        }

        if (totalCount > 0)
        {
            CdcLog.ProcessedChangeEvents(
                _logger, totalCount - failureCount, totalCount, failureCount, pipeline.ConnectorId);
        }

        return streamFailure;
    }

    private Failure ReportStreamFailure(
        Pipeline pipeline,
        Either<EncinaError, ChangeEvent> changeResult,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var failure = changeResult.Match(Right: _ => new Failure(UnknownErrorCode, null), Left: FailureOf);
        LogEventFailure(failure, UnknownName, pipeline.ConnectorId);
        return failure;
    }

    /// <summary>
    /// Dispatches one event, retrying it in place until it is dispatched (<c>true</c>) or dead-lettered
    /// (<c>false</c>). It returns for no other reason, so nothing after the event is read before that.
    /// </summary>
    private async Task<bool> ProcessEventAsync(
        Pipeline pipeline,
        ChangeEvent changeEvent,
        CancellationToken cancellationToken)
    {
        var attempt = 0;

        while (true)
        {
            var failure = await TryDispatchAsync(pipeline, changeEvent, cancellationToken).ConfigureAwait(false);
            if (failure is null)
            {
                _cycleFailures = 0;
                await SavePositionAsync(pipeline, changeEvent, cancellationToken).ConfigureAwait(false);
                return true;
            }

            attempt++;
            if (attempt <= _options.MaxRetries)
            {
                await RetryAfterErrorAsync(failure, pipeline.ConnectorId, attempt, cancellationToken)
                    .ConfigureAwait(false);
                continue;
            }

            attempt = 0;
            if (await TryDeadLetterAsync(failure, changeEvent, pipeline.ConnectorId, cancellationToken)
                .ConfigureAwait(false))
            {
                _cycleFailures = 0;
                await SaveDeadLetteredPositionAsync(pipeline, changeEvent, cancellationToken).ConfigureAwait(false);
                return false;
            }

            await DelayAsync(_options.PollingInterval, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task<Failure?> TryDispatchAsync(
        Pipeline pipeline,
        ChangeEvent changeEvent,
        CancellationToken cancellationToken)
    {
        Failure failure;

        try
        {
            // A retry reuses the handler and its DbContext: the singleton CdcDispatcher resolves them from the root (#5226).
            await using var scope = _serviceProvider.CreateAsyncScope();
            var dispatcher = scope.ServiceProvider.GetRequiredService<ICdcDispatcher>();
            var result = await dispatcher.DispatchAsync(changeEvent, cancellationToken).ConfigureAwait(false);

            if (result.IsRight)
            {
                return null;
            }

            failure = result.Match(Right: _ => new Failure(UnknownErrorCode, null), Left: FailureOf);
        }
        catch (Exception ex)
        {
            // An OperationCanceledException that is not the shutdown's is a failure of the event.
            failure = new Failure(ex.GetType().Name, ex);
        }

        // A dispatch cut short by the shutdown is not a failure.
        cancellationToken.ThrowIfCancellationRequested();

        LogEventFailure(failure, changeEvent.TableName, pipeline.ConnectorId);
        return failure;
    }

    private void LogEventFailure(Failure failure, string tableName, string connectorId)
        => CdcLog.ChangeEventFailed(
            _logger, failure.Exception?.ForLogging(), tableName, connectorId, failure.ErrorCode);

    /// <summary>
    /// The error code of a <c>Left</c>; without one, the type and stack trace of its exception, never its message.
    /// </summary>
    private static Failure FailureOf(EncinaError error)
    {
        var code = error.GetCode().IfNone(string.Empty);
        if (code.Length > 0)
        {
            return new Failure(code, null);
        }

        Exception? exception = null;
        error.Exception.IfSome(e => exception = e);
        return new Failure(exception?.GetType().Name ?? UnknownErrorCode, exception);
    }

    private async Task SavePositionAsync(
        Pipeline pipeline,
        ChangeEvent changeEvent,
        CancellationToken cancellationToken)
    {
        if (!_options.EnablePositionTracking)
        {
            return;
        }

        await pipeline.Positions.SavePositionAsync(
            pipeline.ConnectorId, changeEvent.Metadata.Position, cancellationToken).ConfigureAwait(false);

        CdcLog.PositionSaved(_logger, pipeline.ConnectorId, changeEvent.Metadata.Position.ToString());
    }

    /// <summary>Moves the saved position past a dead-lettered event. A failure is logged, never thrown.</summary>
    private async Task SaveDeadLetteredPositionAsync(
        Pipeline pipeline,
        ChangeEvent changeEvent,
        CancellationToken cancellationToken)
    {
        if (!_options.EnablePositionTracking)
        {
            return;
        }

        try
        {
            var result = await pipeline.Positions.SavePositionAsync(
                pipeline.ConnectorId, changeEvent.Metadata.Position, cancellationToken).ConfigureAwait(false);

            result.Match(
                Right: _ => CdcLog.PositionSaved(
                    _logger, pipeline.ConnectorId, changeEvent.Metadata.Position.ToString()),
                Left: error =>
                {
                    var saveFailure = FailureOf(error);
                    CdcLog.PositionSaveFailed(
                        _logger, saveFailure.Exception?.ForLogging(), pipeline.ConnectorId, saveFailure.ErrorCode);
                });
        }
        catch (Exception ex)
        {
            cancellationToken.ThrowIfCancellationRequested();
            CdcLog.PositionSaveFailed(_logger, ex.ForLogging(), pipeline.ConnectorId, ex.GetType().Name);
        }
    }

    /// <summary>Writes the failure to the dead letter store. Returns whether the entry was written.</summary>
    private async Task<bool> TryDeadLetterAsync(
        Failure failure,
        ChangeEvent? failedEvent,
        string connectorId,
        CancellationToken cancellationToken)
    {
        if (_deadLetterStore is null)
        {
            CdcLog.RetriesExhaustedNoDeadLetter(_logger, failure.Exception?.ForLogging(), connectorId, failure.ErrorCode);
            return false;
        }

        try
        {
            var entry = CreateDeadLetterEntry(failure, failedEvent, connectorId);
            var result = await _deadLetterStore.AddAsync(entry, cancellationToken).ConfigureAwait(false);

            return result.Match(
                Right: _ =>
                {
                    CdcLog.EventDeadLettered(
                        _logger, entry.OriginalEvent.TableName, connectorId, _options.MaxRetries, entry.Id);
                    return true;
                },
                Left: error =>
                {
                    var storeFailure = FailureOf(error);
                    CdcLog.DeadLetterStoreFailed(
                        _logger, storeFailure.Exception?.ForLogging(), connectorId, storeFailure.ErrorCode);
                    return false;
                });
        }
        catch (Exception ex)
        {
            cancellationToken.ThrowIfCancellationRequested();
            CdcLog.DeadLetterStoreFailed(_logger, ex.ForLogging(), connectorId, ex.GetType().Name);
            return false;
        }
    }

    private CdcDeadLetterEntry CreateDeadLetterEntry(Failure failure, ChangeEvent? failedEvent, string connectorId)
        => new(
            Id: Guid.NewGuid(),
            OriginalEvent: failedEvent ?? CreatePlaceholderEvent(),
            ErrorMessage: failure.ErrorCode,
            StackTrace: failure.Exception?.StackTrace ?? string.Empty,
            RetryCount: _options.MaxRetries,
            FailedAtUtc: _timeProvider.GetUtcNow().UtcDateTime,
            ConnectorId: connectorId,
            Status: CdcDeadLetterStatus.Pending);

    private ChangeEvent CreatePlaceholderEvent()
        => new(
            TableName: UnknownName,
            Operation: ChangeOperation.Insert,
            Before: null,
            After: null,
            Metadata: new ChangeMetadata(
                Position: new PlaceholderPosition(),
                CapturedAtUtc: _timeProvider.GetUtcNow().UtcDateTime,
                TransactionId: null,
                SourceDatabase: null,
                SourceSchema: null));

    private TimeSpan CalculateRetryDelay(int retryCount)
    {
        var delay = _options.BaseRetryDelay * Math.Pow(2, retryCount - 1);
        return delay;
    }

    /// <summary>An error code (or exception type) and, when there is one to log, the exception.</summary>
    private sealed record Failure(string ErrorCode, Exception? Exception);

    private sealed record Pipeline(string ConnectorId, ICdcPositionStore Positions);

    /// <summary>
    /// Minimal position implementation used when no real event is available.
    /// </summary>
    private sealed class PlaceholderPosition : CdcPosition
    {
        public override int CompareTo(CdcPosition? other) => 0;
        public override byte[] ToBytes() => [];
        public override string ToString() => "placeholder";
    }
}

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
/// A dispatch that returns a <c>Left</c> or throws is a failure of that event. The processor stops reading the
/// stream, holds the event and dispatches it again before it reads the stream again, with exponential backoff
/// (<see cref="CdcOptions.BaseRetryDelay"/>), up to <see cref="CdcOptions.MaxRetries"/> retries. Then the event is
/// written to the <see cref="ICdcDeadLetterStore"/> and only after that write succeeds is its position saved.
/// Without a dead letter store, or while the write fails, the event stays held and is retried, and no position is
/// saved past it. A held event lives in memory: after a restart it is read again only if the connector resumes
/// from the saved position.
/// </para>
/// <para>
/// A <c>Left</c> or an exception from the stream itself has no event to hold. It is retried the same way and, when
/// the retries are exhausted, a placeholder entry is written to the dead letter store and no position is saved.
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

    // Both are touched only by the single ExecuteAsync loop.
    private ChangeEvent? _heldEvent;
    private int _consecutiveErrors;

    /// <summary>
    /// Initializes a new instance of the <see cref="CdcProcessor"/> class.
    /// </summary>
    /// <param name="serviceProvider">Service provider for creating scopes.</param>
    /// <param name="logger">Logger for diagnostic information.</param>
    /// <param name="options">Configuration options for CDC processing.</param>
    /// <param name="deadLetterStore">
    /// Optional dead letter store for persisting events that fail after exhausting all retries.
    /// When <c>null</c>, a failed event stays held and is retried.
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
                _consecutiveErrors = 0;
            }
            else
            {
                await HandleFailureAsync(failure, stoppingToken).ConfigureAwait(false);
            }

            await DelayAsync(_options.PollingInterval, stoppingToken).ConfigureAwait(false);
        }

        CdcLog.ProcessorStopped(_logger);
    }

    private Task DelayAsync(TimeSpan delay, CancellationToken cancellationToken)
        => Task.Delay(delay, _timeProvider, cancellationToken);

    /// <summary>Runs one poll cycle and returns the failure that ended it, or <c>null</c>.</summary>
    private async Task<CycleFailure?> RunCycleAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await ProcessChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (!(ex is OperationCanceledException && cancellationToken.IsCancellationRequested))
        {
            return new CycleFailure(ex.GetType().Name, ex, Event: null);
        }
    }

    private async Task HandleFailureAsync(CycleFailure failure, CancellationToken cancellationToken)
    {
        if (failure.Event is not null)
        {
            // A different event starts its own retry count.
            if (_heldEvent is null)
            {
                _consecutiveErrors = 0;
            }

            _heldEvent = failure.Event;
        }

        _consecutiveErrors++;

        if (_consecutiveErrors <= _options.MaxRetries)
        {
            await RetryAfterErrorAsync(failure, cancellationToken).ConfigureAwait(false);
            return;
        }

        // Restart the retry series so the delay stays bounded.
        _consecutiveErrors = 0;
        await ExhaustAsync(failure, cancellationToken).ConfigureAwait(false);
        await DelayAsync(_options.PollingInterval, cancellationToken).ConfigureAwait(false);
    }

    private async Task RetryAfterErrorAsync(CycleFailure failure, CancellationToken cancellationToken)
    {
        var delay = CalculateRetryDelay(_consecutiveErrors);

        CdcLog.RetryingAfterError(
            _logger, failure.Exception?.ForLogging(), ResolveConnectorId(), _consecutiveErrors, _options.MaxRetries, delay);

        await DelayAsync(delay, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Dead-letters the failure; only a written entry releases the held event.</summary>
    private async Task ExhaustAsync(CycleFailure failure, CancellationToken cancellationToken)
    {
        var connectorId = ResolveConnectorId();
        var written = await TryDeadLetterAsync(failure, connectorId, cancellationToken).ConfigureAwait(false);

        if (written && failure.Event is { } deadLettered)
        {
            _heldEvent = null;
            await SaveDeadLetteredPositionAsync(deadLettered, connectorId, cancellationToken).ConfigureAwait(false);
        }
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

    private async Task<CycleFailure?> ProcessChangesAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var pipeline = new Pipeline(
            scope.ServiceProvider.GetRequiredService<ICdcConnector>(),
            scope.ServiceProvider.GetRequiredService<ICdcDispatcher>(),
            scope.ServiceProvider.GetRequiredService<ICdcPositionStore>());

        var processed = 0;

        // The held event goes first: the stream is not read again until it is done with.
        if (_heldEvent is { } held)
        {
            var failure = await DispatchEventAsync(pipeline, held, cancellationToken).ConfigureAwait(false);
            if (failure is not null)
            {
                return failure;
            }

            _consecutiveErrors = 0;
            processed = 1;
        }

        return await ProcessStreamAsync(pipeline, processed, cancellationToken).ConfigureAwait(false);
    }

    private async Task<CycleFailure?> ProcessStreamAsync(
        Pipeline pipeline,
        int processed,
        CancellationToken cancellationToken)
    {
        var totalCount = processed;
        CycleFailure? failure = null;

        await foreach (var changeResult in pipeline.Connector.StreamChangesAsync(cancellationToken).ConfigureAwait(false))
        {
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            totalCount++;
            failure = await ProcessItemAsync(pipeline, changeResult, cancellationToken).ConfigureAwait(false);

            // Nothing after a failure is read, so no later position can be saved past it.
            if (failure is not null || totalCount >= _options.BatchSize)
            {
                break;
            }
        }

        if (totalCount > 0)
        {
            var failureCount = failure is null ? 0 : 1;
            CdcLog.ProcessedChangeEvents(
                _logger, totalCount - failureCount, totalCount, failureCount, pipeline.Connector.ConnectorId);
        }

        return failure;
    }

    private async Task<CycleFailure?> ProcessItemAsync(
        Pipeline pipeline,
        Either<EncinaError, ChangeEvent> changeResult,
        CancellationToken cancellationToken)
    {
        if (changeResult.IsRight)
        {
            return await DispatchEventAsync(pipeline, (ChangeEvent)changeResult, cancellationToken)
                .ConfigureAwait(false);
        }

        cancellationToken.ThrowIfCancellationRequested();

        var errorCode = changeResult.Match(Right: _ => UnknownErrorCode, Left: ErrorCodeOf);
        CdcLog.ChangeEventFailed(_logger, null, UnknownName, pipeline.Connector.ConnectorId, errorCode);
        return new CycleFailure(errorCode, Exception: null, Event: null);
    }

    private async Task<CycleFailure?> DispatchEventAsync(
        Pipeline pipeline,
        ChangeEvent changeEvent,
        CancellationToken cancellationToken)
    {
        var failure = await TryDispatchAsync(pipeline, changeEvent, cancellationToken).ConfigureAwait(false);
        if (failure is not null)
        {
            return failure;
        }

        // Cleared before the save: a failing save must not dispatch the event again.
        _heldEvent = null;
        await SavePositionAsync(pipeline, changeEvent, cancellationToken).ConfigureAwait(false);
        return null;
    }

    private async Task<CycleFailure?> TryDispatchAsync(
        Pipeline pipeline,
        ChangeEvent changeEvent,
        CancellationToken cancellationToken)
    {
        CycleFailure failure;

        try
        {
            var result = await pipeline.Dispatcher.DispatchAsync(changeEvent, cancellationToken)
                .ConfigureAwait(false);

            if (result.IsRight)
            {
                return null;
            }

            failure = new CycleFailure(
                result.Match(Right: _ => UnknownErrorCode, Left: ErrorCodeOf), Exception: null, changeEvent);
        }
        catch (Exception ex)
        {
            // An OperationCanceledException that is not the shutdown's is a failure of the event.
            failure = new CycleFailure(ex.GetType().Name, ex, changeEvent);
        }

        // A dispatch cut short by the shutdown is not a failure.
        cancellationToken.ThrowIfCancellationRequested();

        CdcLog.ChangeEventFailed(
            _logger,
            failure.Exception?.ForLogging(),
            changeEvent.TableName,
            pipeline.Connector.ConnectorId,
            failure.ErrorCode);

        return failure;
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

        var connectorId = pipeline.Connector.ConnectorId;

        await pipeline.Positions.SavePositionAsync(connectorId, changeEvent.Metadata.Position, cancellationToken)
            .ConfigureAwait(false);

        CdcLog.PositionSaved(_logger, connectorId, changeEvent.Metadata.Position.ToString());
    }

    /// <summary>Moves the saved position past a dead-lettered event. A failure is logged, never thrown.</summary>
    private async Task SaveDeadLetteredPositionAsync(
        ChangeEvent changeEvent,
        string connectorId,
        CancellationToken cancellationToken)
    {
        if (!_options.EnablePositionTracking)
        {
            return;
        }

        try
        {
            using var scope = _serviceProvider.CreateScope();
            var connector = scope.ServiceProvider.GetRequiredService<ICdcConnector>();
            var positionStore = scope.ServiceProvider.GetRequiredService<ICdcPositionStore>();

            var result = await positionStore.SavePositionAsync(
                connector.ConnectorId, changeEvent.Metadata.Position, cancellationToken).ConfigureAwait(false);

            result.Match(
                Right: _ => CdcLog.PositionSaved(_logger, connectorId, changeEvent.Metadata.Position.ToString()),
                Left: error => CdcLog.PositionSaveFailed(_logger, null, connectorId, ErrorCodeOf(error)));
        }
        catch (Exception ex)
        {
            cancellationToken.ThrowIfCancellationRequested();
            CdcLog.PositionSaveFailed(_logger, ex.ForLogging(), connectorId, ex.GetType().Name);
        }
    }

    /// <summary>Writes the failure to the dead letter store. Returns whether the entry was written.</summary>
    private async Task<bool> TryDeadLetterAsync(
        CycleFailure failure,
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
            var entry = CreateDeadLetterEntry(failure, connectorId);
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
                    CdcLog.DeadLetterStoreFailed(_logger, null, connectorId, ErrorCodeOf(error));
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

    private CdcDeadLetterEntry CreateDeadLetterEntry(CycleFailure failure, string connectorId)
        => new(
            Id: Guid.NewGuid(),
            OriginalEvent: failure.Event ?? CreatePlaceholderEvent(),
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

    private static string ErrorCodeOf(EncinaError error) => error.GetCode().IfNone(UnknownErrorCode);

    private TimeSpan CalculateRetryDelay(int retryCount)
    {
        var delay = _options.BaseRetryDelay * Math.Pow(2, retryCount - 1);
        return delay;
    }

    /// <summary>The failure that ended a cycle. <see cref="Event"/> is <c>null</c> when the stream itself failed.</summary>
    private sealed record CycleFailure(string ErrorCode, Exception? Exception, ChangeEvent? Event);

    private sealed record Pipeline(ICdcConnector Connector, ICdcDispatcher Dispatcher, ICdcPositionStore Positions);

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

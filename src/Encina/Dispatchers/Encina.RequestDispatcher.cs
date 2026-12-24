using System.Diagnostics;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using static LanguageExt.Prelude;

namespace Encina;

public sealed partial class Encina
{
    /// <summary>
    /// Internal dispatcher responsible for orchestrating the execution of a single request through the Encina pipeline.
    /// </summary>
    /// <remarks>
    /// <para><b>Responsibilities:</b></para>
    /// <list type="bullet">
    /// <item>Creates a scoped service provider for the request lifetime</item>
    /// <item>Resolves the appropriate handler from DI using cached reflection-generated wrappers</item>
    /// <item>Validates handler presence and type correctness</item>
    /// <item>Orchestrates the execution through behaviors, pre/post processors via PipelineBuilder</item>
    /// <item>Tracks metrics (duration, success/failure) and emits diagnostic activities</item>
    /// <item>Handles cancellation and unexpected exceptions with proper error codes</item>
    /// </list>
    /// <para><b>Flow:</b></para>
    /// <list type="number">
    /// <item>Setup: Create scope, resolve metrics, start stopwatch and activity</item>
    /// <item>Handler Resolution: Get cached dispatcher wrapper and resolve handler from DI</item>
    /// <item>Validation: Ensure handler exists and is of correct type</item>
    /// <item>Execution: Invoke handler through pipeline (behaviors → pre-processors → handler → post-processors)</item>
    /// <item>Observability: Log outcome, track metrics, complete activity</item>
    /// <item>Error Handling: Catch cancellations and exceptions, convert to Either</item>
    /// </list>
    /// <para><b>Error Strategy:</b></para>
    /// <para>All errors are returned via Either&lt;EncinaError, TResponse&gt; (Railway Oriented Programming).
    /// Exceptions are only caught at the dispatcher level and converted to Either for consistent error handling.</para>
    /// </remarks>
    private static class RequestDispatcher
    {
        // Cache for request kind determination to avoid repeated IsAssignableFrom calls
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, string> RequestKindCache = new();
        public static async Task<Either<EncinaError, TResponse>> ExecuteAsync<TResponse>(Encina Encina, IRequest<TResponse> request, IRequestContext context, CancellationToken cancellationToken)
        {
            // --- AMBIENT CONTEXT ---
            // The request's context is the ambient one for the whole dispatch (handler resolution,
            // behaviors, handler, nested sends, EF Core interceptors) and the previous value is
            // restored afterwards, so it never leaks into unrelated calls.
            using var ambient = AmbientRequestContext.Enter(Encina._requestContextAccessor, context);

            // --- SETUP PHASE ---
            // Create a fresh DI scope for this request to ensure proper lifetime management
            // and isolation from other concurrent requests
            using var scope = Encina._scopeFactory.CreateScope();
            var serviceProvider = scope.ServiceProvider;
            var send = SendMeasurement.Start(serviceProvider, request.GetType());
            using var activity = EncinaDiagnostics.SendStarted(send.RequestType, typeof(TResponse), send.RequestKind);

            // --- HANDLER RESOLUTION PHASE ---
            var dispatcher = GetHandlerWrapper(send.RequestType, typeof(TResponse));

            // Resolve the actual handler instance from DI
            // May return null if no handler is registered
            var handler = dispatcher.ResolveHandler(serviceProvider);

            // --- VALIDATION PHASE ---
            if (!TryValidateResolvedHandler<TResponse>(Encina, handler, dispatcher.HandlerServiceType, send, activity, out var rejection))
            {
                return rejection;
            }

            try
            {
                // --- EXECUTION PHASE ---
                // Handler is valid - proceed with pipeline execution
                TagProcessing(Encina, send.RequestType, handler!, activity);

                // Invoke the handler through the full pipeline:
                // 1. Pipeline behaviors (in order of registration)
                // 2. Pre-processors (in order of registration)
                // 3. The actual request handler
                // 4. Post-processors (in order of registration)
                // The dispatcher.Handle method delegates to RequestHandlerWrapper which uses PipelineBuilder
                var outcomeObject = await dispatcher.Handle(Encina, request, handler!, context, serviceProvider, cancellationToken).ConfigureAwait(false);
                var outcome = (Either<EncinaError, TResponse>)outcomeObject;

                CompleteSend(Encina, send, handler!.GetType(), activity, outcome);
                return outcome;
            }
            catch (OperationCanceledException ex) when (cancellationToken.IsCancellationRequested)
            {
                return CancelSend<TResponse>(Encina, send, handler!.GetType(), activity, ex);
            }
            // Pure ROP: Any other exception (e.g., NullReferenceException, InvalidOperationException)
            // indicates a bug in a handler, behavior, or processor and will propagate to crash the process (fail-fast).
            // Well-written handlers/behaviors/processors return Either<EncinaError, T> for all expected errors.
        }

        /// <summary>
        /// The metrics sink, request identity and stopwatch of one send. A struct, so measuring a send
        /// allocates only the stopwatch.
        /// </summary>
        private readonly struct SendMeasurement
        {
            private SendMeasurement(IEncinaMetrics? metrics, Type requestType, string requestKind, Stopwatch stopwatch)
            {
                Metrics = metrics;
                RequestType = requestType;
                RequestKind = requestKind;
                Stopwatch = stopwatch;
            }

            public IEncinaMetrics? Metrics { get; }

            public Type RequestType { get; }

            public string RequestKind { get; }

            public Stopwatch Stopwatch { get; }

            public static SendMeasurement Start(IServiceProvider serviceProvider, Type requestType)
            {
                var metrics = serviceProvider.GetService<IEncinaMetrics>();
                var requestKind = GetRequestKind(requestType); // Determine if Command, Query, or generic Request
                return new SendMeasurement(metrics, requestType, requestKind, Stopwatch.StartNew());
            }

            public void Succeed()
            {
                Stopwatch.Stop();
                Metrics?.TrackSuccess(RequestKind, RequestType.Name, Stopwatch.Elapsed);
            }

            public void Fail(string reason)
            {
                Stopwatch.Stop();
                Metrics?.TrackFailure(RequestKind, RequestType.Name, Stopwatch.Elapsed, reason);
            }
        }

        // Get or create a cached dispatcher wrapper that knows how to invoke the handler.
        // This avoids repeated reflection on every request - wrappers are generated once per request/response type pair.
        // Optimization: TryGetValue first avoids delegate allocation on cache hits (hot path)
        private static RequestHandlerBase GetHandlerWrapper(Type requestType, Type responseType)
        {
            var cacheKey = (requestType, responseType);
            if (!RequestHandlerCache.TryGetValue(cacheKey, out var dispatcher))
            {
                dispatcher = RequestHandlerCache.GetOrAdd(
                    cacheKey,
                    static key => CreateRequestHandlerWrapper(key.Request, key.Response));
            }

            return dispatcher;
        }

        // A handler must be registered, and it must be of the expected type: the second check guards
        // against DI misconfiguration where the wrong service is registered.
        private static bool TryValidateResolvedHandler<TResponse>(Encina Encina, object? handler, Type handlerServiceType, in SendMeasurement send, Activity? activity, out Either<EncinaError, TResponse> rejection)
        {
            if (!EncinaRequestGuards.TryValidateHandler<TResponse>(handler, send.RequestType, typeof(TResponse), out rejection))
            {
                RejectSend(Encina, send, activity, rejection, EncinaErrorCodes.RequestHandlerMissing);
                return false;
            }

            if (!EncinaRequestGuards.TryValidateHandlerType<TResponse>(handler!, handlerServiceType, send.RequestType, out rejection))
            {
                RejectSend(Encina, send, activity, rejection, EncinaErrorCodes.RequestHandlerTypeMismatch);
                return false;
            }

            return true;
        }

        private static void RejectSend<TResponse>(Encina Encina, in SendMeasurement send, Activity? activity, Either<EncinaError, TResponse> rejection, string reason)
        {
            Log.HandlerMissing(Encina._logger, send.RequestType.Name, typeof(TResponse).Name);
            send.Fail(reason);
            var error = rejection.Match(Left: err => err, Right: _ => EncinaErrors.Unknown);
            EncinaDiagnostics.SendCompleted(activity, isSuccess: false, errorCode: error.GetEncinaCode());
        }

        private static void TagProcessing(Encina Encina, Type requestType, object handler, Activity? activity)
        {
            var handlerType = handler.GetType();
            Log.ProcessingRequest(Encina._logger, requestType.Name, handlerType.Name);
            activity?.SetTag(ActivityTagNames.Handler, handlerType.FullName);
            activity?.SetTag(ActivityTagNames.HandlerCount, 1);
        }

        // --- OBSERVABILITY PHASE ---
        // Log the outcome, track metrics and complete the diagnostic activity.
        private static void CompleteSend<TResponse>(Encina Encina, in SendMeasurement send, Type handlerType, Activity? activity, Either<EncinaError, TResponse> outcome)
        {
            Encina.LogSendOutcome(send.RequestType, handlerType, outcome);

            (var isSuccess, var error) = ExtractOutcome(outcome);
            var errorCode = error?.GetEncinaCode();
            TrackOutcome(send, isSuccess, errorCode);
            EncinaDiagnostics.SendCompleted(activity, isSuccess, errorCode: errorCode);
        }

        private static void TrackOutcome(in SendMeasurement send, bool isSuccess, string? errorCode)
        {
            if (isSuccess)
            {
                send.Succeed();
                return;
            }

            send.Fail(errorCode ?? string.Empty);
        }

        // --- CANCELLATION HANDLING ---
        // Cancellation is expected cooperative behavior, not an error
        private static Either<EncinaError, TResponse> CancelSend<TResponse>(Encina Encina, in SendMeasurement send, Type handlerType, Activity? activity, OperationCanceledException exception)
        {
            var message = $"The {send.RequestType.Name} request was cancelled.";
            var metadata = new Dictionary<string, object?>
            {
                ["request"] = send.RequestType.FullName,
                ["handler"] = handlerType.FullName,
                ["stage"] = "request"
            };
            Log.RequestCancelledDuringSend(Encina._logger, send.RequestType.Name);
            send.Fail(EncinaErrorCodes.RequestCancelled);
            EncinaDiagnostics.SendCompleted(activity, isSuccess: false, errorCode: EncinaErrorCodes.RequestCancelled);
            return Left<EncinaError, TResponse>(EncinaErrors.Create(EncinaErrorCodes.RequestCancelled, ErrorCategory.Cancelled, message, exception, metadata)); // NOSONAR S6966: LanguageExt Left is a pure function
        }

        /// <summary>
        /// Determines the semantic kind of a request for observability and routing purposes.
        /// </summary>
        /// <param name="requestType">The runtime type of the request.</param>
        /// <returns>
        /// "command" if the request implements ICommand (write operation),
        /// "query" if it implements IQuery (read operation),
        /// or "request" for generic requests that don't follow CQRS.
        /// </returns>
        /// <remarks>
        /// This classification enables:
        /// <list type="bullet">
        /// <item>Selective behavior application (e.g., CommandActivityPipelineBehavior only runs for commands)</item>
        /// <item>Metrics segmentation (track command vs query performance separately)</item>
        /// <item>Tracing/logging categorization for better observability</item>
        /// </list>
        /// Results are cached per type to avoid repeated IsAssignableFrom calls on hot paths.
        /// </remarks>
        private static string GetRequestKind(Type requestType)
        {
            // Optimization: Cache type checks to avoid repeated IsAssignableFrom calls
            if (RequestKindCache.TryGetValue(requestType, out var cachedKind))
            {
                return cachedKind;
            }

            var kind = DetermineRequestKind(requestType);
            RequestKindCache.TryAdd(requestType, kind);
            return kind;
        }

        private static string DetermineRequestKind(Type requestType)
        {
            if (typeof(ICommand).IsAssignableFrom(requestType))
            {
                return "command";
            }

            if (typeof(IQuery).IsAssignableFrom(requestType))
            {
                return "query";
            }

            return "request";
        }
    }
}

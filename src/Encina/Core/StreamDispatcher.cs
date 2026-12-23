using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using static LanguageExt.Prelude;

namespace Encina;

/// <summary>
/// Handles stream request dispatching by resolving handlers and building streaming pipelines.
/// </summary>
/// <remarks>
/// The caller wraps the returned sequence with <see cref="AmbientRequestContext.Flow{T}"/> so that
/// the request context stays the ambient context during every enumeration step.
/// </remarks>
internal static class StreamDispatcher
{
    private static readonly ConcurrentDictionary<(Type Request, Type Item), StreamRequestHandlerBase> StreamHandlerCache = new();

    public static async IAsyncEnumerable<Either<EncinaError, TItem>> ExecuteAsync<TItem>(
        Encina Encina,
        IStreamRequest<TItem> request,
        IRequestContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var requestType = request.GetType();
        var itemType = typeof(TItem);

        using var activity = EncinaDiagnostics.StartStreamActivity(requestType, itemType);

        var handlerWrapper = StreamHandlerCache.GetOrAdd(
            (requestType, itemType),
            static key => CreateStreamHandlerWrapper(key.Request, key.Item));

        using var scope = Encina._scopeFactory.CreateScope();

        if (TryReject(Encina, scope.ServiceProvider, handlerWrapper, requestType, itemType, activity, out var handler, out var rejection))
        {
            yield return Left<EncinaError, TItem>(rejection); // NOSONAR S6966: LanguageExt Left is a pure function
            yield break;
        }

        Encina.Log.ProcessingStreamRequest(Encina._logger, requestType.Name, handler.GetType().Name);

        var itemCount = 0;
        await foreach (var item in handlerWrapper.Handle(Encina, request, handler, context, scope.ServiceProvider, cancellationToken).ConfigureAwait(false))
        {
            itemCount++;
            // Unbox the item from object? back to TItem
            yield return item.Map(obj => (TItem)obj!);
        }

        Encina.Log.StreamCompleted(Encina._logger, requestType.Name, handler.GetType().Name, itemCount);
        EncinaDiagnostics.RecordStreamItemCount(activity, itemCount);
    }

    /// <summary>
    /// Returns whether the stream is rejected before any item is produced and, if not, the resolved handler.
    /// </summary>
    /// <remarks>
    /// Deny by default (#4927): a request pipeline step the stream pipeline would skip refuses the stream. The guard
    /// reads only types, so it runs before the handler is constructed and takes precedence over a missing handler.
    /// </remarks>
    private static bool TryReject(
        Encina encina,
        IServiceProvider provider,
        StreamRequestHandlerBase handlerWrapper,
        Type requestType,
        Type itemType,
        Activity? activity,
        [NotNullWhen(false)] out object? handler,
        [NotNullWhen(true)] out EncinaError? rejection)
    {
        handler = null;
        var guard = provider.GetRequiredService<UngatedStreamGuard>();
        if (guard.TryRefuse(requestType, itemType, encina._logger, out rejection))
        {
            activity?.SetTag(ActivityTagNames.FailureReason, EncinaErrorCodes.StreamUngatedStep)
                .SetStatus(ActivityStatusCode.Error, EncinaErrorCodes.StreamUngatedStep);
            return true;
        }

        handler = handlerWrapper.ResolveHandler(provider);
        if (handler is not null)
        {
            return false;
        }

        Encina.Log.StreamHandlerMissing(encina._logger, requestType.Name, itemType.Name);
        rejection = EncinaErrors.Create(
            EncinaErrorCodes.HandlerMissing,
            ErrorCategory.Internal,
            $"No handler registered for {requestType.Name} -> IAsyncEnumerable<{itemType.Name}>.",
            details: new Dictionary<string, object?>
            {
                ["requestType"] = requestType.FullName,
                ["itemType"] = itemType.FullName
            });
        return true;
    }

    private static StreamRequestHandlerBase CreateStreamHandlerWrapper(Type requestType, Type itemType)
    {
        var wrapperType = typeof(StreamRequestHandlerWrapper<,>).MakeGenericType(requestType, itemType);
        return (StreamRequestHandlerBase)Activator.CreateInstance(wrapperType)!;
    }

    private abstract class StreamRequestHandlerBase
    {
        public abstract object? ResolveHandler(IServiceProvider provider);
        public abstract IAsyncEnumerable<Either<EncinaError, object?>> Handle(
            Encina Encina,
            object request,
            object handler,
            IRequestContext context,
            IServiceProvider provider,
            CancellationToken cancellationToken);
    }

    private sealed class StreamRequestHandlerWrapper<TRequest, TItem> : StreamRequestHandlerBase
        where TRequest : IStreamRequest<TItem>
    {
        private static readonly Type HandlerType = typeof(IStreamRequestHandler<TRequest, TItem>);

        public override object? ResolveHandler(IServiceProvider provider)
            => provider.GetService(HandlerType);

        public override async IAsyncEnumerable<Either<EncinaError, object?>> Handle(
            Encina Encina,
            object request,
            object handler,
            IRequestContext context,
            IServiceProvider provider,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            var typedRequest = (TRequest)request;
            var typedHandler = (IStreamRequestHandler<TRequest, TItem>)handler;
            var resolver = provider.GetRequiredService<PipelineOrderResolver>();
            var pipelineBuilder = new StreamPipelineBuilder<TRequest, TItem>(typedRequest, typedHandler, context, resolver, cancellationToken);
            var pipeline = pipelineBuilder.Build(provider);

            await foreach (var item in pipeline().ConfigureAwait(false))
            {
                // Box the item to return as object? (needed for abstract base class)
                yield return item.Map(i => (object?)i);
            }
        }
    }
}

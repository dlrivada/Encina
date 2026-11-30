using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Encina.Diagnostics;
using LanguageExt;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using static LanguageExt.Prelude;

namespace Encina.GraphQL;

/// <summary>
/// GraphQL-based bridge to Encina.
/// </summary>
public sealed class GraphQLEncinaBridge : IGraphQLEncinaBridge
{
    private readonly IEncina _encina;
    private readonly ILogger<GraphQLEncinaBridge> _logger;
    private readonly EncinaGraphQLOptions _options;

    /// <summary>
    /// Initializes a new instance of the <see cref="GraphQLEncinaBridge"/> class.
    /// </summary>
    /// <param name="encina">The Encina instance.</param>
    /// <param name="logger">The logger instance.</param>
    /// <param name="options">The configuration options.</param>
    public GraphQLEncinaBridge(
        IEncina encina,
        ILogger<GraphQLEncinaBridge> logger,
        IOptions<EncinaGraphQLOptions> options)
    {
        ArgumentNullException.ThrowIfNull(encina);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(options);

        _encina = encina;
        _logger = logger;
        _options = options.Value;
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, TResult>> QueryAsync<TQuery, TResult>(
        TQuery query,
        CancellationToken cancellationToken = default)
        where TQuery : class, IRequest<TResult>
    {
        ArgumentNullException.ThrowIfNull(query);

        try
        {
            Log.ExecutingQuery(_logger, typeof(TQuery).Name);

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(_options.ExecutionTimeout);

            var result = await _encina.Send(query, cts.Token).ConfigureAwait(false);

            result.IfRight(_ => Log.SuccessfullyExecutedQuery(_logger, typeof(TQuery).Name));

            result.IfLeft(error => Log.QueryFailed(_logger, typeof(TQuery).Name, error.GetEncinaCode()));

            return result;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Left<EncinaError, TResult>( // NOSONAR S6966: LanguageExt Left is a pure function
                EncinaErrors.Create(
                    "GRAPHQL_TIMEOUT", ErrorCategory.Timeout,
                    $"Query timed out after {_options.ExecutionTimeout.TotalSeconds} seconds."));
        }
        catch (Exception ex)
        {
            Log.FailedToExecuteQuery(_logger, ex.ForLogging(), typeof(TQuery).Name);

            return Left<EncinaError, TResult>( // NOSONAR S6966: LanguageExt Left is a pure function
                EncinaErrors.FromException(
                    "GRAPHQL_QUERY_FAILED", ErrorCategory.Internal,
                    ex,
                    $"Failed to execute query of type {typeof(TQuery).Name}."));
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, TResult>> MutateAsync<TMutation, TResult>(
        TMutation mutation,
        CancellationToken cancellationToken = default)
        where TMutation : class, IRequest<TResult>
    {
        ArgumentNullException.ThrowIfNull(mutation);

        try
        {
            Log.ExecutingMutation(_logger, typeof(TMutation).Name);

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(_options.ExecutionTimeout);

            var result = await _encina.Send(mutation, cts.Token).ConfigureAwait(false);

            result.IfRight(_ => Log.SuccessfullyExecutedMutation(_logger, typeof(TMutation).Name));

            result.IfLeft(error => Log.MutationFailed(_logger, typeof(TMutation).Name, error.GetEncinaCode()));

            return result;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Left<EncinaError, TResult>( // NOSONAR S6966: LanguageExt Left is a pure function
                EncinaErrors.Create(
                    "GRAPHQL_TIMEOUT", ErrorCategory.Timeout,
                    $"Mutation timed out after {_options.ExecutionTimeout.TotalSeconds} seconds."));
        }
        catch (Exception ex)
        {
            Log.FailedToExecuteMutation(_logger, ex.ForLogging(), typeof(TMutation).Name);

            return Left<EncinaError, TResult>( // NOSONAR S6966: LanguageExt Left is a pure function
                EncinaErrors.FromException(
                    "GRAPHQL_MUTATION_FAILED", ErrorCategory.Internal,
                    ex,
                    $"Failed to execute mutation of type {typeof(TMutation).Name}."));
        }
    }

    /// <inheritdoc />
    public IAsyncEnumerable<Either<EncinaError, TResult>> SubscribeAsync<TSubscription, TResult>(
        TSubscription subscription,
        CancellationToken cancellationToken = default)
        where TSubscription : class
    {
        ArgumentNullException.ThrowIfNull(subscription);

        return SubscribeAsyncIterator<TResult>(cancellationToken);
    }

    [SuppressMessage("SonarQube", "S1172:Unused method parameters should be removed",
        Justification = "The cancellationToken parameter with [EnumeratorCancellation] is required for proper async enumerable cancellation support when the implementation is completed.")]
    private async IAsyncEnumerable<Either<EncinaError, TResult>> SubscribeAsyncIterator<TResult>(
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (!_options.EnableSubscriptions)
        {
            yield return Left<EncinaError, TResult>( // NOSONAR S6966: LanguageExt Left is a pure function
                EncinaErrors.Create(
                    "GRAPHQL_SUBSCRIPTIONS_DISABLED", ErrorCategory.Internal,
                    "GraphQL subscriptions are disabled."));
            yield break;
        }

        // Subscriptions would typically integrate with a pub/sub system
        // For now, return a not implemented error
        await Task.CompletedTask;

        yield return Left<EncinaError, TResult>( // NOSONAR S6966: LanguageExt Left is a pure function
            EncinaErrors.Create(
                "GRAPHQL_SUBSCRIPTIONS_NOT_IMPLEMENTED", ErrorCategory.Internal,
                "GraphQL subscriptions require integration with a pub/sub system. " +
                "Consider using Encina.Redis.PubSub or Encina.InMemory for local subscriptions."));
    }
}

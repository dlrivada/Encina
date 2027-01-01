using Microsoft.Extensions.Logging;

namespace Encina.GraphQL;

/// <summary>
/// High-performance logging methods using LoggerMessage source generators.
/// </summary>
internal static partial class Log
{
    [LoggerMessage(EventId = 40450, Level = LogLevel.Debug, Message = "Executing GraphQL query of type {QueryType}")]
    public static partial void ExecutingQuery(ILogger logger, string queryType);

    [LoggerMessage(EventId = 40451, Level = LogLevel.Debug, Message = "Successfully executed GraphQL query of type {QueryType}")]
    public static partial void SuccessfullyExecutedQuery(ILogger logger, string queryType);

    [LoggerMessage(EventId = 40452, Level = LogLevel.Warning, Message = "GraphQL query of type {QueryType} failed: {ErrorCode}")]
    public static partial void QueryFailed(ILogger logger, string queryType, string errorCode);

    [LoggerMessage(EventId = 40453, Level = LogLevel.Error, Message = "Failed to execute GraphQL query of type {QueryType}")]
    public static partial void FailedToExecuteQuery(ILogger logger, Exception exception, string queryType);

    [LoggerMessage(EventId = 40454, Level = LogLevel.Debug, Message = "Executing GraphQL mutation of type {MutationType}")]
    public static partial void ExecutingMutation(ILogger logger, string mutationType);

    [LoggerMessage(EventId = 40455, Level = LogLevel.Debug, Message = "Successfully executed GraphQL mutation of type {MutationType}")]
    public static partial void SuccessfullyExecutedMutation(ILogger logger, string mutationType);

    [LoggerMessage(EventId = 40456, Level = LogLevel.Warning, Message = "GraphQL mutation of type {MutationType} failed: {ErrorCode}")]
    public static partial void MutationFailed(ILogger logger, string mutationType, string errorCode);

    [LoggerMessage(EventId = 40457, Level = LogLevel.Error, Message = "Failed to execute GraphQL mutation of type {MutationType}")]
    public static partial void FailedToExecuteMutation(ILogger logger, Exception exception, string mutationType);
}

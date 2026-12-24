using MySqlConnector;

namespace Encina.Dapper.MySQL.Repository;

/// <summary>
/// Recognizes a MySQL duplicate-key error by its error number, never by the text of an exception message.
/// </summary>
internal static class MySqlUniqueViolation
{
    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="exception"/>, one of its inner exceptions, or any
    /// inner exception of an <see cref="AggregateException"/> in the chain is a <see cref="MySqlException"/>
    /// whose <see cref="MySqlException.ErrorCode"/> is <see cref="MySqlErrorCode.DuplicateKeyEntry"/> (1062).
    /// </summary>
    /// <param name="exception">The exception to inspect.</param>
    /// <returns><see langword="true"/> for a real duplicate-key error; otherwise <see langword="false"/>.</returns>
    internal static bool IsUniqueViolation(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        return Contains(exception);
    }

    private static bool Contains(Exception exception) => exception switch
    {
        MySqlException { ErrorCode: MySqlErrorCode.DuplicateKeyEntry } => true,
        AggregateException aggregate => aggregate.InnerExceptions.Any(Contains),
        _ => exception.InnerException is { } inner && Contains(inner),
    };
}

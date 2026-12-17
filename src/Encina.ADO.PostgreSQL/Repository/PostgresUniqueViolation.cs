using Npgsql;

namespace Encina.ADO.PostgreSQL.Repository;

/// <summary>
/// Recognizes a PostgreSQL unique violation by its SQLSTATE, never by the text of an exception message.
/// </summary>
internal static class PostgresUniqueViolation
{
    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="exception"/>, one of its inner exceptions, or any
    /// inner exception of an <see cref="AggregateException"/> in the chain is a <see cref="PostgresException"/>
    /// whose <see cref="PostgresException.SqlState"/> is <see cref="PostgresErrorCodes.UniqueViolation"/> (23505).
    /// </summary>
    /// <param name="exception">The exception to inspect.</param>
    /// <returns><see langword="true"/> for a real unique violation; otherwise <see langword="false"/>.</returns>
    internal static bool IsUniqueViolation(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        return Contains(exception);
    }

    private static bool Contains(Exception exception) => exception switch
    {
        PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } => true,
        AggregateException aggregate => aggregate.InnerExceptions.Any(Contains),
        _ => exception.InnerException is { } inner && Contains(inner),
    };
}

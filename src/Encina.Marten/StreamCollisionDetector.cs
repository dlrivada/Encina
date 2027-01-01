using Npgsql;

namespace Encina.Marten;

/// <summary>
/// Recognises the failure of creating a stream whose identifier already exists.
/// </summary>
internal static class StreamCollisionDetector
{
    // The primary key of mt_streams is named after its columns: (id) without conjoined event tenancy, and
    // (tenant_id, id) with it.
    private static readonly string[] StreamPrimaryKeyConstraints =
    [
        "pkey_mt_streams_id",
        "pkey_mt_streams_tenant_id_id",
    ];

    private static readonly string[] MartenCollisionTypeNames =
    [
        "StreamIdCollision",
        "ExistingStream",
        "DuplicateStream",
    ];

    /// <summary>
    /// Determines whether <paramref name="ex"/> (or any exception in its inner chain) reports a stream collision.
    /// </summary>
    /// <remarks>
    /// Two shapes exist: Marten's own collision exceptions (matched by type name), and, under truly concurrent
    /// creators of one stream, a <see cref="PostgresException"/> unique violation (SQLSTATE 23505) of the
    /// <c>mt_streams</c> primary key wrapped by a Marten command exception. Both the SQLSTATE and the constraint
    /// name must match: other errors, such as a lock or statement timeout while waiting on an uncommitted row,
    /// mention the same key in their context and are infrastructure failures, not collisions (#3870). The key name
    /// is that of a store without conjoined event tenancy; with conjoined tenancy the key also carries the tenant
    /// column, and both names are accepted (#4857).
    /// </remarks>
    internal static bool IsStreamCollision(Exception ex)
    {
        for (var current = ex; current is not null; current = current.InnerException)
        {
            if (IsCollisionShape(current))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsCollisionShape(Exception exception) =>
        IsMartenCollisionType(exception.GetType().Name) || IsStreamPrimaryKeyViolation(exception);

    private static bool IsMartenCollisionType(string typeName) =>
        Array.Exists(
            MartenCollisionTypeNames,
            name => typeName.Contains(name, StringComparison.OrdinalIgnoreCase));

    private static bool IsStreamPrimaryKeyViolation(Exception exception) =>
        exception is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: string constraint,
        } && Array.IndexOf(StreamPrimaryKeyConstraints, constraint) >= 0;
}

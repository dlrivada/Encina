using System.Reflection;
using MySqlConnector;

namespace Encina.UnitTests.Dapper.MySQL.Repository;

/// <summary>
/// Builds <see cref="MySqlException"/> values with a chosen error number. MySqlConnector exposes no public
/// constructor, so the internal one that takes an error code and a message is called by reflection.
/// </summary>
internal static class MySqlExceptionFactory
{
    private static readonly ConstructorInfo Constructor = typeof(MySqlException).GetConstructor(
        BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public,
        binder: null,
        [typeof(MySqlErrorCode), typeof(string)],
        modifiers: null)!;

    /// <summary>Creates a duplicate-entry error (number 1062) or, with <paramref name="code"/>, another one.</summary>
    internal static MySqlException Create(MySqlErrorCode code = MySqlErrorCode.DuplicateKeyEntry) =>
        (MySqlException)Constructor.Invoke([code, "Duplicate entry 'x' for key 'PRIMARY'"]);
}

namespace Encina.Modules.Isolation;

/// <summary>
/// Defines the strategy for enforcing module isolation at the database level.
/// </summary>
/// <remarks>
/// <para>
/// Module isolation ensures that modules cannot directly access each other's data,
/// forcing communication through well-defined interfaces (commands, queries, events).
/// </para>
/// <para>
/// Only <see cref="DevelopmentValidationOnly"/> (the default) is supported.
/// <see cref="SchemaWithPermissions"/> and <see cref="ConnectionPerModule"/> are not implemented:
/// <see cref="ModuleIsolationOptions.Strategy"/> throws an <see cref="InvalidOperationException"/>
/// when it is assigned either of them or an undefined value.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// services.AddEncinaEntityFrameworkCore&lt;AppDbContext&gt;(config =>
/// {
///     config.UseModuleIsolation = true;
///     config.ModuleIsolationOptions.Strategy = ModuleIsolationStrategy.DevelopmentValidationOnly;
/// });
/// </code>
/// </example>
public enum ModuleIsolationStrategy
{
    /// <summary>
    /// Development-time validation only. No real database users or permissions.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This is the default strategy, suitable for development and testing environments.
    /// </para>
    /// <para>
    /// An interceptor validates SQL statements against module boundaries at runtime,
    /// throwing <see cref="ModuleIsolationViolationException"/> if a module attempts
    /// to access schemas it doesn't own.
    /// </para>
    /// <para>
    /// This strategy provides fast feedback without requiring database configuration.
    /// </para>
    /// </remarks>
    DevelopmentValidationOnly = 0,

    /// <summary>
    /// Real database users with schema-level permissions. Not implemented.
    /// </summary>
    /// <remarks>
    /// <see cref="ModuleIsolationOptions.Strategy"/> refuses this value.
    /// </remarks>
    SchemaWithPermissions = 1,

    /// <summary>
    /// A separate connection string per module. Not implemented.
    /// </summary>
    /// <remarks>
    /// <see cref="ModuleIsolationOptions.Strategy"/> refuses this value.
    /// </remarks>
    ConnectionPerModule = 2
}

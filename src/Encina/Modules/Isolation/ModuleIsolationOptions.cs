using System.Collections.Immutable;

namespace Encina.Modules.Isolation;

/// <summary>
/// Configuration options for module isolation of database access.
/// </summary>
/// <remarks>
/// <para>
/// Module isolation checks bounded context boundaries on the SQL the application runs,
/// so that a module does not directly access another module's data.
/// </para>
/// <para>
/// This configuration controls:
/// <list type="bullet">
/// <item><description>The isolation strategy</description></item>
/// <item><description>Shared schemas accessible to all modules</description></item>
/// <item><description>Per-module schema configurations</description></item>
/// </list>
/// </para>
/// <para>
/// The only supported strategy is <see cref="ModuleIsolationStrategy.DevelopmentValidationOnly"/>.
/// The other <see cref="Strategy"/> values, <see cref="GeneratePermissionScripts"/> set to <c>true</c>
/// and a non-null <see cref="PermissionScriptsOutputPath"/> are refused with an
/// <see cref="InvalidOperationException"/>.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// services.AddEncinaEntityFrameworkCore&lt;AppDbContext&gt;(config =>
/// {
///     config.UseModuleIsolation = true;
///     config.ModuleIsolationOptions.AddSharedSchemas("shared", "lookup");
///
///     config.ModuleIsolationOptions.AddModuleSchema(new ModuleSchemaOptions
///     {
///         ModuleName = "Orders",
///         SchemaName = "orders"
///     });
///
///     config.ModuleIsolationOptions.AddModuleSchema(new ModuleSchemaOptions
///     {
///         ModuleName = "Payments",
///         SchemaName = "payments"
///     });
/// });
/// </code>
/// </example>
public sealed class ModuleIsolationOptions
{
    private readonly List<ModuleSchemaOptions> _moduleSchemas = [];
    private readonly HashSet<string> _sharedSchemas = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets or sets the isolation strategy.
    /// Default is <see cref="ModuleIsolationStrategy.DevelopmentValidationOnly"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The only supported value is <see cref="ModuleIsolationStrategy.DevelopmentValidationOnly"/>,
    /// which validates SQL against the module boundaries without real database permissions.
    /// </para>
    /// <para>
    /// <see cref="ModuleIsolationStrategy.SchemaWithPermissions"/>,
    /// <see cref="ModuleIsolationStrategy.ConnectionPerModule"/> and undefined values are not implemented.
    /// Assigning one of them throws, because it would otherwise leave the application without any
    /// isolation check.
    /// </para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the value is not <see cref="ModuleIsolationStrategy.DevelopmentValidationOnly"/>.
    /// </exception>
    public ModuleIsolationStrategy Strategy
    {
        get => field;
        set => field = value == ModuleIsolationStrategy.DevelopmentValidationOnly
            ? value
            : throw new InvalidOperationException(
                $"{nameof(ModuleIsolationOptions)}.{nameof(Strategy)} does not support the value '{value}'. " +
                $"The only supported value is {nameof(ModuleIsolationStrategy)}.{nameof(ModuleIsolationStrategy.DevelopmentValidationOnly)}; " +
                "the other values are not implemented yet.");
    } = ModuleIsolationStrategy.DevelopmentValidationOnly;

    /// <summary>
    /// Gets or sets the schemas that are shared across all modules.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Shared schemas contain lookup tables, reference data, or other read-only data
    /// that multiple modules need to access (e.g., Countries, Currencies, Statuses).
    /// </para>
    /// <para>
    /// All modules automatically receive SELECT-only access to shared schemas.
    /// No module can INSERT, UPDATE, or DELETE from shared schemas unless explicitly configured.
    /// </para>
    /// <para>
    /// Common patterns for shared schemas:
    /// <list type="bullet">
    /// <item><description>"shared" or "common" - application-wide reference data</description></item>
    /// <item><description>"lookup" - lookup tables and enumerations</description></item>
    /// <item><description>"dbo" - default schema for legacy shared tables</description></item>
    /// </list>
    /// </para>
    /// </remarks>
    public IReadOnlySet<string> SharedSchemas => _sharedSchemas;

    /// <summary>
    /// Gets the configured module schema options.
    /// </summary>
    public IReadOnlyList<ModuleSchemaOptions> ModuleSchemas => _moduleSchemas;

    /// <summary>
    /// Gets or sets whether to generate permission SQL scripts.
    /// Default is <c>false</c>, the only supported value.
    /// </summary>
    /// <remarks>
    /// No code reads this option yet, so setting it to <c>true</c> throws instead of being silently
    /// ignored. Scripts can be generated on demand with <see cref="SqlServerPermissionScriptGenerator"/> or
    /// <see cref="PostgreSqlPermissionScriptGenerator"/>.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the value is <c>true</c>.
    /// </exception>
    public bool GeneratePermissionScripts
    {
        get => field;
        set => field = value
            ? throw new InvalidOperationException(
                $"{nameof(ModuleIsolationOptions)}.{nameof(GeneratePermissionScripts)} cannot be set to true: " +
                "no code reads this option yet. The only supported value is false.")
            : value;
    }

    /// <summary>
    /// Gets or sets the output path for generated permission scripts.
    /// Default is <c>null</c>, the only supported value.
    /// </summary>
    /// <remarks>
    /// No code reads this option yet, so assigning any non-null value throws instead of being silently
    /// ignored.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the value is not <c>null</c>.
    /// </exception>
    public string? PermissionScriptsOutputPath
    {
        get => field;
        set => field = value is null
            ? value
            : throw new InvalidOperationException(
                $"{nameof(ModuleIsolationOptions)}.{nameof(PermissionScriptsOutputPath)} cannot be set: " +
                "no code reads this option yet. The only supported value is null.");
    }

    /// <summary>
    /// Adds schemas to the shared schemas collection.
    /// </summary>
    /// <param name="schemas">The schema names to add.</param>
    /// <returns>This instance for fluent chaining.</returns>
    public ModuleIsolationOptions AddSharedSchemas(params string[] schemas)
    {
        foreach (var schema in schemas)
        {
            if (!string.IsNullOrWhiteSpace(schema))
            {
                _sharedSchemas.Add(schema);
            }
        }
        return this;
    }

    /// <summary>
    /// Adds a module schema configuration.
    /// </summary>
    /// <param name="options">The module schema options to add.</param>
    /// <returns>This instance for fluent chaining.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="options"/> is <c>null</c>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when a module with the same name is already configured.
    /// </exception>
    public ModuleIsolationOptions AddModuleSchema(ModuleSchemaOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (_moduleSchemas.Any(m => m.ModuleName.Equals(options.ModuleName, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException(
                $"Module '{options.ModuleName}' is already configured. Each module can only have one schema configuration.");
        }

        _moduleSchemas.Add(options);
        return this;
    }

    /// <summary>
    /// Adds a module schema configuration using a fluent builder action.
    /// </summary>
    /// <param name="moduleName">The name of the module.</param>
    /// <param name="schemaName">The database schema name.</param>
    /// <param name="configure">Optional action to configure additional options.</param>
    /// <returns>This instance for fluent chaining.</returns>
    public ModuleIsolationOptions AddModuleSchema(
        string moduleName,
        string schemaName,
        Action<ModuleSchemaOptionsBuilder>? configure = null)
    {
        var builder = new ModuleSchemaOptionsBuilder(moduleName, schemaName);
        configure?.Invoke(builder);
        return AddModuleSchema(builder.Build());
    }

    /// <summary>
    /// Gets the schema options for a specific module.
    /// </summary>
    /// <param name="moduleName">The name of the module.</param>
    /// <returns>The schema options, or <c>null</c> if the module is not configured.</returns>
    public ModuleSchemaOptions? GetModuleSchema(string moduleName)
    {
        return _moduleSchemas.FirstOrDefault(
            m => m.ModuleName.Equals(moduleName, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Determines whether a module has isolation configuration.
    /// </summary>
    /// <param name="moduleName">The name of the module to check.</param>
    /// <returns><c>true</c> if the module has isolation configuration; otherwise, <c>false</c>.</returns>
    public bool HasModuleSchema(string moduleName)
    {
        return _moduleSchemas.Any(
            m => m.ModuleName.Equals(moduleName, StringComparison.OrdinalIgnoreCase));
    }
}

/// <summary>
/// Builder for creating <see cref="ModuleSchemaOptions"/> instances.
/// </summary>
public sealed class ModuleSchemaOptionsBuilder
{
    private readonly string _moduleName;
    private readonly string _schemaName;
    private string? _databaseUser;
    private readonly List<string> _additionalAllowedSchemas = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="ModuleSchemaOptionsBuilder"/> class.
    /// </summary>
    /// <param name="moduleName">The name of the module.</param>
    /// <param name="schemaName">The database schema name.</param>
    public ModuleSchemaOptionsBuilder(string moduleName, string schemaName)
    {
        _moduleName = moduleName ?? throw new ArgumentNullException(nameof(moduleName));
        _schemaName = schemaName ?? throw new ArgumentNullException(nameof(schemaName));
    }

    /// <summary>
    /// Sets the database user for this module.
    /// </summary>
    /// <param name="user">The database user name.</param>
    /// <returns>This builder for fluent chaining.</returns>
    public ModuleSchemaOptionsBuilder WithDatabaseUser(string user)
    {
        _databaseUser = user;
        return this;
    }

    /// <summary>
    /// Adds additional schemas that this module is allowed to access.
    /// </summary>
    /// <param name="schemas">The schema names to allow.</param>
    /// <returns>This builder for fluent chaining.</returns>
    public ModuleSchemaOptionsBuilder WithAdditionalAllowedSchemas(params string[] schemas)
    {
        _additionalAllowedSchemas.AddRange(schemas);
        return this;
    }

    /// <summary>
    /// Builds the <see cref="ModuleSchemaOptions"/> instance.
    /// </summary>
    /// <returns>A new <see cref="ModuleSchemaOptions"/> instance.</returns>
    public ModuleSchemaOptions Build()
    {
        return new ModuleSchemaOptions
        {
            ModuleName = _moduleName,
            SchemaName = _schemaName,
            DatabaseUser = _databaseUser,
            AdditionalAllowedSchemas = _additionalAllowedSchemas.Distinct(StringComparer.OrdinalIgnoreCase).ToImmutableArray()
        };
    }
}

using System.Collections.Immutable;
using System.Text.RegularExpressions;

namespace Encina.Modules.Isolation;

/// <summary>
/// Extracts schema names from SQL statements using regex pattern matching.
/// </summary>
/// <remarks>
/// <para>
/// This utility class parses SQL statements to identify schema-qualified table references.
/// It is designed for development-time validation of module isolation boundaries,
/// not for production-level SQL parsing.
/// </para>
/// <para>
/// The extractor handles common SQL patterns including:
/// <list type="bullet">
/// <item><description>Schema-qualified table names: <c>schema.Table</c>, <c>[schema].[Table]</c></description></item>
/// <item><description>Quoted identifiers: <c>"schema"."Table"</c> and the MySQL <c>`schema`.`Table`</c>,
/// with the doubled closing character (<c>]]</c>, <c>""</c>, <c>``</c>) as the escape</description></item>
/// <item><description>Whitespace and comments (<c>/* */</c>, <c>--</c> and MySQL <c>#</c>) before
/// the name and on either side of the dot, after
/// FROM, JOIN, INTO, UPDATE, DELETE FROM and MERGE INTO (so a sentence such as
/// <c>from legacy. Check</c> inside a literal or comment is reported too)</description></item>
/// <item><description>Multiple table references in JOINs, subqueries, CTEs</description></item>
/// <item><description>INSERT, UPDATE, DELETE, SELECT, MERGE statements</description></item>
/// </list>
/// </para>
/// <para>
/// Limitations (by design - this is development-time validation):
/// <list type="bullet">
/// <item><description>Does not handle dynamic SQL or string concatenation</description></item>
/// <item><description>May produce false positives for schema-like patterns in strings</description></item>
/// <item><description>Does not parse CTEs or derived table aliases</description></item>
/// </list>
/// </para>
/// </remarks>
/// <example>
/// <code>
/// var sql = "SELECT * FROM orders.Orders o JOIN payments.Payments p ON o.Id = p.OrderId";
/// var schemas = SqlSchemaExtractor.ExtractSchemas(sql);
/// // Returns: ["orders", "payments"]
/// </code>
/// </example>
public static partial class SqlSchemaExtractor
{
    /// <summary>
    /// The default schema name used when no schema is specified.
    /// </summary>
    public const string DefaultSchema = "dbo";

    // First of the four capture groups of the schema and of the table name.
    private const int SchemaGroup = 1;
    private const int TableGroup = 5;

    // Regex patterns for extracting schema-qualified table names
    // Pattern explanation:
    // - (?:FROM|JOIN|INTO|UPDATE|DELETE\s+FROM|MERGE\s+INTO) - SQL keywords that precede table names
    // - an identifier: [bracketed] (]] escapes ]), "double quoted" ("" escapes "),
    //   `backtick quoted` (`` escapes `) or plain
    // - the dot, with optional whitespace and comments (/* */, -- and MySQL #) on either side,
    //   and between the keyword and the name
    // Each identifier captures four groups in that order. The quoted names, the body of a block
    // comment and the separator as a whole are atomic groups: once one has matched, the engine does
    // not backtrack into it. Plain names are ordinary repetitions.

    private const string QuotedAlternatives =
        @"\[((?>(?>[^\]]+|\]\])+))\]|""((?>(?>[^""]+|"""")+))""|`((?>(?>[^`]+|``)+))`";

    private const string Identifier = "(?:" + QuotedAlternatives + @"|(\w+))";

    private const string Separator =
        @"(?>(?:\s+|/\*(?>(?:[^*]+|\*(?!/))*)\*/|(?:--|#)[^\r\n]*)*)";

    private const string QualifiedName = Identifier + Separator + @"\." + Separator + Identifier;

    // The schema.table patterns capture the name in a lookahead, so a match stops before it and
    // cannot hide a following one (as in "-- from cache.\nFROM billing.invoices"). No space is
    // needed after a keyword: (?!\w) only keeps a longer word (FROMx) from being read as one.

    [GeneratedRegex(
        @"(?:FROM|JOIN|INTO|UPDATE|MERGE\s+INTO)(?=(?!\w)" + Separator + QualifiedName + ")",
        RegexOptions.IgnoreCase | RegexOptions.Compiled,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex SchemaTablePatternRegex();

    // Pattern for DELETE FROM schema.table
    [GeneratedRegex(
        @"DELETE\s+FROM(?=(?!\w)" + Separator + QualifiedName + ")",
        RegexOptions.IgnoreCase | RegexOptions.Compiled,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex DeleteFromPatternRegex();

    // Pattern for schema.table references without preceding keyword (e.g., in SET clauses, expressions).
    // A plain name must start with a letter or underscore (so that numbers are not names), nothing may
    // surround the dot, and the trailing \b keeps a quoted alias.column (as ORMs write it) out. The
    // second and third lookbehinds let only the first quote of a run start a name. The whole name is
    // in a lookahead, so a quote left open in a comment cannot consume the table that follows it.
    [GeneratedRegex(
        @"(?<![.\w])(?<!""(?=""))(?<!`(?=`))(?=(?:" + QuotedAlternatives + @"|([A-Za-z_]\w*))\.(?:"
            + QuotedAlternatives + @"|([A-Za-z_]\w*))\b)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex GenericSchemaTablePatternRegex();

    // Pattern for SQLite prefix-style table names: prefix_TableName (e.g., orders_Orders, shared_Lookups)
    // This pattern matches after SQL keywords and extracts the prefix before the underscore
    [GeneratedRegex(
        @"(?:FROM|JOIN|INTO|UPDATE)\s+([a-z][a-z0-9]*)_([A-Z][A-Za-z0-9]*)\b",
        RegexOptions.Compiled,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex PrefixTablePatternRegex();

    // Pattern for DELETE FROM with prefix-style table names
    [GeneratedRegex(
        @"DELETE\s+FROM\s+([a-z][a-z0-9]*)_([A-Z][A-Za-z0-9]*)\b",
        RegexOptions.Compiled,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex DeleteFromPrefixPatternRegex();

    /// <summary>
    /// Extracts all schema names referenced in a SQL statement.
    /// </summary>
    /// <param name="sql">The SQL statement to analyze.</param>
    /// <returns>
    /// A set of unique schema names found in the SQL statement, normalized to lowercase.
    /// Returns an empty set if no schemas are found or if the SQL is null/empty.
    /// </returns>
    /// <exception cref="RegexMatchTimeoutException">
    /// Thrown when the SQL cannot be analysed within the pattern timeout. No partial result is returned,
    /// because it could not be told from a complete one.
    /// </exception>
    /// <remarks>
    /// <para>
    /// Schema names are normalized to lowercase for case-insensitive comparison.
    /// </para>
    /// <para>
    /// The method does not include the default schema (dbo) unless explicitly referenced.
    /// Tables without schema qualification are assumed to be in the default schema
    /// and are not extracted.
    /// </para>
    /// <para>
    /// Known limit: a session schema change (<c>USE billing</c> or
    /// <c>SET search_path TO billing</c>) followed by an unqualified table name cannot be seen by
    /// these patterns. This check is a development aid; database permissions give the real isolation.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// var sql = @"
    ///     SELECT o.*, p.Amount
    ///     FROM [orders].[Orders] o
    ///     INNER JOIN payments.Payments p ON o.Id = p.OrderId
    ///     WHERE o.Status IN (SELECT Code FROM shared.OrderStatuses)";
    ///
    /// var schemas = SqlSchemaExtractor.ExtractSchemas(sql);
    /// // Returns: ["orders", "payments", "shared"]
    /// </code>
    /// </example>
    public static IReadOnlySet<string> ExtractSchemas(string? sql)
    {
        if (string.IsNullOrWhiteSpace(sql))
        {
            return ImmutableHashSet<string>.Empty;
        }

        var schemas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Extract from standard SQL keywords (FROM, JOIN, INTO, UPDATE, MERGE)
        ExtractFromMatches(SchemaTablePatternRegex().Matches(sql), schemas);

        // Extract from DELETE FROM statements
        ExtractFromMatches(DeleteFromPatternRegex().Matches(sql), schemas);

        // Extract from generic schema.table patterns (catches edge cases)
        ExtractFromMatches(GenericSchemaTablePatternRegex().Matches(sql), schemas);

        // Extract from SQLite prefix-style table names (prefix_TableName)
        ExtractFromPrefixMatches(PrefixTablePatternRegex().Matches(sql), schemas);
        ExtractFromPrefixMatches(DeleteFromPrefixPatternRegex().Matches(sql), schemas);

        return schemas.ToImmutableHashSet(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Extracts schemas from regex matches and adds them to the collection.
    /// </summary>
    private static void ExtractFromMatches(MatchCollection matches, HashSet<string> schemas)
    {
        foreach (Match match in matches)
        {
            var schema = ReadIdentifier(match, SchemaGroup);
            if (!string.IsNullOrWhiteSpace(schema) && !IsReservedKeyword(schema))
            {
                schemas.Add(schema.ToLowerInvariant());
            }
        }
    }

    /// <summary>
    /// Extracts schemas from prefix-style table name matches (SQLite pattern: prefix_TableName).
    /// </summary>
    private static void ExtractFromPrefixMatches(MatchCollection matches, HashSet<string> schemas)
    {
        foreach (Match match in matches)
        {
            // Group 1 is the prefix (schema equivalent)
            if (match.Groups.Count > 1 && match.Groups[1].Success)
            {
                var prefix = match.Groups[1].Value;
                if (!string.IsNullOrWhiteSpace(prefix) && !IsReservedKeyword(prefix))
                {
                    schemas.Add(prefix.ToLowerInvariant());
                }
            }
        }
    }

    /// <summary>
    /// Reads the identifier captured from <paramref name="firstGroup"/> onwards (bracketed, double
    /// quoted, backtick quoted or plain), with its escaped closing characters unescaped.
    /// </summary>
    private static string ReadIdentifier(Match match, int firstGroup)
    {
        var groups = match.Groups;

        if (groups[firstGroup].Success)
        {
            return groups[firstGroup].Value.Replace("]]", "]", StringComparison.Ordinal);
        }

        if (groups[firstGroup + 1].Success)
        {
            return groups[firstGroup + 1].Value.Replace("\"\"", "\"", StringComparison.Ordinal);
        }

        if (groups[firstGroup + 2].Success)
        {
            return groups[firstGroup + 2].Value.Replace("``", "`", StringComparison.Ordinal);
        }

        return groups[firstGroup + 3].Value;
    }

    /// <summary>
    /// Checks if the identifier is a SQL reserved keyword that shouldn't be treated as a schema.
    /// </summary>
    private static bool IsReservedKeyword(string identifier)
    {
        // Common SQL keywords that might be incorrectly matched as schema names
        return identifier.Equals("sys", StringComparison.OrdinalIgnoreCase) ||
               identifier.Equals("information_schema", StringComparison.OrdinalIgnoreCase) ||
               identifier.Equals("INFORMATION_SCHEMA", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Determines whether a SQL statement references any schemas outside the allowed list.
    /// </summary>
    /// <param name="sql">The SQL statement to analyze.</param>
    /// <param name="allowedSchemas">The schemas the module is allowed to access.</param>
    /// <returns>
    /// A tuple indicating whether the access is valid and the set of unauthorized schemas.
    /// </returns>
    /// <exception cref="RegexMatchTimeoutException">
    /// Thrown when the SQL cannot be analysed within the pattern timeout (see <see cref="ExtractSchemas"/>).
    /// </exception>
    /// <example>
    /// <code>
    /// var sql = "SELECT * FROM orders.Orders JOIN payments.Payments ON ...";
    /// var allowed = new[] { "orders", "shared" };
    /// var (isValid, unauthorized) = SqlSchemaExtractor.ValidateSchemaAccess(sql, allowed);
    /// // isValid: false
    /// // unauthorized: ["payments"]
    /// </code>
    /// </example>
    public static (bool IsValid, IReadOnlySet<string> UnauthorizedSchemas) ValidateSchemaAccess(
        string? sql,
        IEnumerable<string> allowedSchemas)
    {
        var referencedSchemas = ExtractSchemas(sql);
        if (referencedSchemas.Count == 0)
        {
            return (true, ImmutableHashSet<string>.Empty);
        }

        var allowedSet = allowedSchemas.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var unauthorized = referencedSchemas
            .Where(s => !allowedSet.Contains(s))
            .ToImmutableHashSet(StringComparer.OrdinalIgnoreCase);

        return (unauthorized.Count == 0, unauthorized);
    }

    /// <summary>
    /// Extracts table references (schema.table pairs) from a SQL statement.
    /// </summary>
    /// <param name="sql">The SQL statement to analyze.</param>
    /// <returns>
    /// A collection of (schema, table) tuples representing the referenced tables.
    /// </returns>
    /// <exception cref="RegexMatchTimeoutException">
    /// Thrown when the SQL cannot be analysed within the pattern timeout. No partial result is returned.
    /// </exception>
    /// <remarks>
    /// This method provides more detailed information than <see cref="ExtractSchemas"/>,
    /// including the table names. Useful for detailed violation reporting.
    /// </remarks>
    public static IReadOnlyList<(string Schema, string Table)> ExtractTableReferences(string? sql)
    {
        if (string.IsNullOrWhiteSpace(sql))
        {
            return [];
        }

        var references = new List<(string Schema, string Table)>();

        ExtractTableRefsFromMatches(SchemaTablePatternRegex().Matches(sql), references);
        ExtractTableRefsFromMatches(DeleteFromPatternRegex().Matches(sql), references);

        return references
            .Distinct()
            .ToList();
    }

    /// <summary>
    /// Extracts table references from regex matches.
    /// </summary>
    private static void ExtractTableRefsFromMatches(
        MatchCollection matches,
        List<(string Schema, string Table)> references)
    {
        foreach (Match match in matches)
        {
            var schema = ReadIdentifier(match, SchemaGroup);
            var table = ReadIdentifier(match, TableGroup);

            if (!string.IsNullOrWhiteSpace(schema) &&
                !string.IsNullOrWhiteSpace(table) &&
                !IsReservedKeyword(schema))
            {
                references.Add((schema.ToLowerInvariant(), table));
            }
        }
    }
}

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Encina.UnitTests.Testing.Architecture.SourceRules;

/// <summary>
/// One source rule (#5166): a pure syntax-tree check over a file of <c>src/</c>. A rule needs no compilation and
/// no semantic model, so it can later move to an analyzer project without change.
/// </summary>
internal interface ISourceRule
{
    /// <summary>The stable id used in the baseline file, for example <c>R1</c>.</summary>
    string Id { get; }

    /// <summary>The offending nodes of one syntax tree, in document order.</summary>
    IEnumerable<SyntaxNode> FindViolations(SyntaxNode root);
}

/// <summary>
/// A rule violation. <see cref="Key"/> identifies it independently of its line number:
/// <c>Type.Method#fingerprint</c>, with <c>~2</c>, <c>~3</c>, ... when one method holds the same text twice.
/// </summary>
internal sealed record SourceViolation(string Rule, string File, int Line, string Key)
{
    /// <summary>The baseline entry, <c>rule|file|key</c>.</summary>
    public string Entry => $"{Rule}|{File}|{Key}";

    /// <inheritdoc />
    public override string ToString() => $"{File}:{Line} [{Rule}] {Key}";
}

/// <summary>The violations of an analysis, and the syntax errors of the files it read (<c>file:line id</c>).</summary>
internal sealed record SourceAnalysis(IReadOnlyList<SourceViolation> Violations, IReadOnlyList<string> SyntaxErrors);

/// <summary>Runs <see cref="ISourceRule"/>s over the C# files of <c>src/</c>.</summary>
internal static class SourceRuleEngine
{
    private static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.Preview);

    /// <summary>Analyzes one source text. <paramref name="file"/> is the repository-relative path with '/'.</summary>
    public static IReadOnlyList<SourceViolation> Analyze(string file, string source, IReadOnlyList<ISourceRule> rules) =>
        AnalyzeFile(file, source, rules).Violations;

    /// <summary>Analyzes one source text and also reports its syntax errors, as <c>file:line message</c>.</summary>
    public static SourceAnalysis AnalyzeFile(string file, string source, IReadOnlyList<ISourceRule> rules)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(rules);

        var tree = CSharpSyntaxTree.ParseText(source, ParseOptions);
        var syntaxErrors = tree.GetDiagnostics()
            .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .Select(diagnostic => $"{file}:{diagnostic.Location.GetLineSpan().StartLinePosition.Line + 1} {diagnostic.Id}")
            .ToList();
        var root = tree.GetRoot();
        var violations = new List<SourceViolation>();

        foreach (var rule in rules)
        {
            var seen = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var node in rule.FindViolations(root))
            {
                var key = $"{DescribeMember(node)}#{Fingerprint(node)}";
                seen[key] = seen.GetValueOrDefault(key) + 1;
                var unique = seen[key] == 1 ? key : $"{key}~{seen[key].ToString(CultureInfo.InvariantCulture)}";
                var line = tree.GetLineSpan(node.Span).StartLinePosition.Line + 1;
                violations.Add(new SourceViolation(rule.Id, file, line, unique));
            }
        }

        return new SourceAnalysis(violations, syntaxErrors);
    }

    /// <summary>
    /// Analyzes every <c>*.cs</c> file under <c>src/</c> (build output excluded, judged on the path relative to the
    /// repository root), violations ordered by file then position.
    /// </summary>
    public static SourceAnalysis AnalyzeRepository(string repositoryRoot, IReadOnlyList<ISourceRule> rules)
    {
        ArgumentNullException.ThrowIfNull(repositoryRoot);
        ArgumentNullException.ThrowIfNull(rules);

        var results = Directory.EnumerateFiles(Path.Combine(repositoryRoot, "src"), "*.cs", SearchOption.AllDirectories)
            .Select(path => (Path: path, Relative: RelativePath(repositoryRoot, path)))
            .Where(static file => !IsBuildOutput(file.Relative))
            .AsParallel()
            .Select(file => AnalyzeFile(file.Relative, File.ReadAllText(file.Path), rules))
            .ToList();

        var violations = results.SelectMany(static result => result.Violations)
            .GroupBy(static violation => violation.File, StringComparer.Ordinal)
            .OrderBy(static group => group.Key, StringComparer.Ordinal)
            .SelectMany(static group => group.OrderBy(static violation => violation.Line))
            .ToList();
        var syntaxErrors = results.SelectMany(static result => result.SyntaxErrors).Order(StringComparer.Ordinal).ToList();
        return new SourceAnalysis(violations, syntaxErrors);
    }

    // The relative path starts with "src/", so a "bin" or "obj" folder is a segment after it, never the checkout's own path.
    internal static bool IsBuildOutput(string relativePath) =>
        relativePath.Contains("/bin/", StringComparison.Ordinal) || relativePath.Contains("/obj/", StringComparison.Ordinal);

    /// <summary>The repository root: the nearest folder above the test output that holds <c>Encina.slnx</c>.</summary>
    public static string FindRepositoryRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Encina.slnx")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException($"Encina.slnx not found above {AppContext.BaseDirectory}.");
    }

    /// <summary>
    /// The enclosing type and member of a node, such as <c>Outbox.Process</c>, <c>Outbox.Process.Local</c>,
    /// <c>Outbox.Process.&lt;lambda&gt;</c>, <c>Outbox..ctor</c> or <c>Outbox.Count.get</c>.
    /// </summary>
    internal static string DescribeMember(SyntaxNode node)
    {
        var segments = new List<string>();
        foreach (var ancestor in node.Ancestors())
        {
            var segment = ancestor switch
            {
                BaseTypeDeclarationSyntax type => type.Identifier.Text,
                DelegateDeclarationSyntax @delegate => @delegate.Identifier.Text,
                MethodDeclarationSyntax method => method.Identifier.Text,
                ConstructorDeclarationSyntax => ".ctor",
                DestructorDeclarationSyntax => ".dtor",
                OperatorDeclarationSyntax @operator => "operator " + @operator.OperatorToken.Text,
                ConversionOperatorDeclarationSyntax => "operator conversion",
                PropertyDeclarationSyntax property => property.Identifier.Text,
                IndexerDeclarationSyntax => "this[]",
                EventDeclarationSyntax @event => @event.Identifier.Text,
                AccessorDeclarationSyntax accessor => accessor.Keyword.Text,
                LocalFunctionStatementSyntax local => local.Identifier.Text,
                AnonymousFunctionExpressionSyntax anonymous => anonymous is AnonymousMethodExpressionSyntax ? "<delegate>" : "<lambda>",
                FieldDeclarationSyntax field => field.Declaration.Variables[0].Identifier.Text,
                _ => null
            };

            if (segment is not null)
            {
                segments.Add(segment);
            }
        }

        segments.Reverse();
        return segments.Count == 0 ? "<file>" : string.Join('.', segments);
    }

    /// <summary>
    /// A hash of the node's tokens, so it does not change with whitespace, comments or the node's line.
    /// </summary>
    internal static string Fingerprint(SyntaxNode node)
    {
        var text = new StringBuilder();
        foreach (var token in node.DescendantTokens())
        {
            text.Append(token.Text.ReplaceLineEndings("\n")).Append('\u0001');
        }

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString()));
        return Convert.ToHexStringLower(hash.AsSpan(0, 4));
    }

    private static string RelativePath(string repositoryRoot, string path) =>
        Path.GetRelativePath(repositoryRoot, path).Replace('\\', '/');
}

/// <summary>
/// The baseline of known violations: <c>{ "R1": { "src/File.cs": ["Type.Method#fingerprint", ...] } }</c>, one line
/// per file. It only shrinks: a violation not in it fails the test, and so does an entry with no violation.
/// </summary>
internal sealed class SourceRuleBaseline
{
    private static readonly JsonSerializerOptions JsonOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private SourceRuleBaseline(SortedDictionary<string, SortedDictionary<string, List<string>>> entries) => Entries = entries;

    /// <summary>The entries by rule id, then by file.</summary>
    public SortedDictionary<string, SortedDictionary<string, List<string>>> Entries { get; }

    /// <summary>Every entry as <c>rule|file|key</c>.</summary>
    public IEnumerable<string> AllEntries =>
        Entries.SelectMany(static rule => rule.Value.SelectMany(file => file.Value.Select(key => $"{rule.Key}|{file.Key}|{key}")));

    /// <summary>The number of entries of one rule.</summary>
    public int Count(string rule) =>
        Entries.TryGetValue(rule, out var files) ? files.Values.Sum(static keys => keys.Count) : 0;

    /// <summary>Parses the JSON text of a baseline file.</summary>
    public static SourceRuleBaseline Parse(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        var raw = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string[]>>>(json)
            ?? throw new InvalidOperationException("The baseline file is empty.");
        var entries = raw.SelectMany(static rule => rule.Value.SelectMany(file => file.Value.Select(key => (rule.Key, file.Key, key)))).ToList();
        var duplicate = entries.GroupBy(static entry => entry).FirstOrDefault(static group => group.Count() > 1);
        return duplicate is null
            ? Build(entries)
            : throw new InvalidOperationException($"The baseline lists {duplicate.Key.Item1}|{duplicate.Key.Item2}|{duplicate.Key.Item3} twice.");
    }

    /// <summary>Builds a baseline from the current violations.</summary>
    public static SourceRuleBaseline From(IEnumerable<SourceViolation> violations)
    {
        ArgumentNullException.ThrowIfNull(violations);
        return Build(violations.Select(static violation => (violation.Rule, violation.File, violation.Key)));
    }

    /// <summary>The violations missing from the baseline, and the baseline entries that no longer match a violation.</summary>
    public (IReadOnlyList<SourceViolation> New, IReadOnlyList<string> Stale) Compare(IReadOnlyList<SourceViolation> violations)
    {
        ArgumentNullException.ThrowIfNull(violations);
        var known = new System.Collections.Generic.HashSet<string>(AllEntries, StringComparer.Ordinal);
        var current = new System.Collections.Generic.HashSet<string>(violations.Select(static violation => violation.Entry), StringComparer.Ordinal);
        var added = violations.Where(violation => !known.Contains(violation.Entry)).ToList();
        var stale = known.Where(entry => !current.Contains(entry)).OrderBy(static entry => entry, StringComparer.Ordinal).ToList();
        return (added, stale);
    }

    /// <summary>The file text: sorted, with one line per file.</summary>
    public string Serialize()
    {
        var text = new StringBuilder("{\n");
        var rules = Entries.ToList();
        for (var r = 0; r < rules.Count; r++)
        {
            text.Append("  ").Append(JsonSerializer.Serialize(rules[r].Key, JsonOptions)).Append(": {\n");
            var files = rules[r].Value.ToList();
            for (var f = 0; f < files.Count; f++)
            {
                var keys = string.Join(", ", files[f].Value.Select(static key => JsonSerializer.Serialize(key, JsonOptions)));
                text.Append("    ").Append(JsonSerializer.Serialize(files[f].Key, JsonOptions)).Append(": [").Append(keys).Append(']')
                    .Append(f < files.Count - 1 ? ",\n" : "\n");
            }

            text.Append("  }").Append(r < rules.Count - 1 ? ",\n" : "\n");
        }

        return text.Append("}\n").ToString();
    }

    private static SourceRuleBaseline Build(IEnumerable<(string Rule, string File, string Key)> entries)
    {
        var result = new SortedDictionary<string, SortedDictionary<string, List<string>>>(StringComparer.Ordinal);
        foreach (var (rule, file, key) in entries)
        {
            if (!result.TryGetValue(rule, out var files))
            {
                result[rule] = files = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
            }

            if (!files.TryGetValue(file, out var keys))
            {
                files[file] = keys = [];
            }

            keys.Add(key);
        }

        foreach (var keys in result.Values.SelectMany(static files => files.Values))
        {
            keys.Sort(StringComparer.Ordinal);
        }

        return new SourceRuleBaseline(result);
    }
}

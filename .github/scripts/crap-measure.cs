#!/usr/bin/env dotnet
// crap-measure.cs — read-only measurement of source (Roslyn) complexity against coverlet's (#4692).
#:package Microsoft.CodeAnalysis.CSharp
#:include shared/source-complexity.cs
#pragma warning disable CA1305, CA1310, CA1852 // Globalization/sealed warnings not relevant for standalone scripts
//
// Usage:
//   dotnet run --file .github/scripts/crap-measure.cs -- --self-test [--fixtures <dir>]
//   dotnet run --file .github/scripts/crap-measure.cs -- --measure <cobertura file or folder>...
//                                                          [--root <repo>] [--diff <git diff -U0 file>] [--list <n>]
//
// --self-test checks the counter against testdata/crap-gate/src/Constructs.cs, the mapper against
//   testdata/crap-gate/src/Mapping.cs with Mapping.cobertura.xml, and the UNMAPPED, UNPARSED,
//   NOT EXECUTABLE and NO DATA states. Exit 0 when every check passes, 1 otherwise.
// --measure parses every src/**/*.cs file under --root (default: the current directory), maps the
//   Cobertura methods onto source units and prints the distribution, the ratio to coverlet's
//   complexity, the counts above 5, 6, 8 and 10 per profile, the effect of each disputed row and, with
//   --diff, a replay of today's gate against the source number. Console only; it changes no gate.
//   Duplicate Cobertura files (same content) are read once. Exit 0, or 2 on bad input.

using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Xml;
using Encina.Scripts.SourceComplexity;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;

if (args.Length == 0)
    return Usage();

if (args.Contains("--fixtures") && OptionValue(args, "--fixtures") is null)
{
    Console.Error.WriteLine("ERROR: --fixtures needs a folder.");
    return 2;
}

return args[0] switch
{
    "--self-test" => SelfTest.Run(OptionValue(args, "--fixtures") ?? Path.Combine(ScriptDirectory(), "testdata", "crap-gate")),
    "--measure" => Measure.Run(args[1..]),
    _ => Usage(),
};

static int Usage()
{
    Console.Error.WriteLine("Usage: crap-measure.cs --self-test [--fixtures <dir>]");
    Console.Error.WriteLine("       crap-measure.cs --measure <cobertura file or folder>... [--root <repo>] [--diff <file>] [--list <n>]");
    return 2;
}

static string? OptionValue(string[] a, string name)
{
    var i = Array.IndexOf(a, name);
    return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
}

static string ScriptDirectory([CallerFilePath] string path = "") => Path.GetDirectoryName(path) ?? ".";

internal static class SelfTest
{
    private const string FixtureNamespace = "CrapGateFixture.Mapping.";

    private static readonly Regex Expect = new(@"^\s*//\s*expect:\s*(?<spec>\d+(?:\s+\w+=\d+)*)\s*$", RegexOptions.CultureInvariant);
    private static readonly Regex ExpectLambda = new(@"//\s*expect-lambda:\s*(?<spec>\d+(?:\s+\w+=\d+)*)\s*$", RegexOptions.CultureInvariant);
    private static readonly Regex MapLine = new(@"^\s*//\s*map:\s*(?<cls>\S+?)::(?<method>\S+)\s+->\s+(?<units>.+?)\s*$", RegexOptions.CultureInvariant);
    private static readonly Regex NoDataLine = new(@"^\s*//\s*nodata:\s*(?<unit>.+?)\s*$", RegexOptions.CultureInvariant);

    private static readonly (string Key, ComplexityProfile Profile)[] Profiles =
    [
        ("union", ComplexityProfile.Union),
        ("folded", ComplexityProfile.UnionFolded),
        ("nowhen", ComplexityProfile.NoWhen),
        ("noandor", ComplexityProfile.NoAndOr),
        ("nocatch", ComplexityProfile.NoCatch),
        ("perstatement", ComplexityProfile.PerStatement),
        ("nist", ComplexityProfile.Nist),
        ("sonar", ComplexityProfile.SonarParity),
    ];

    public static int Run(string fixtures)
    {
        var failures = new List<string>();
        var passed = 0;

        void Check(bool ok, string what)
        {
            if (ok) passed++;
            else failures.Add(what);
        }

        var constructs = Path.Combine(fixtures, "src", "Constructs.cs");
        var mappingSource = Path.Combine(fixtures, "src", "Mapping.cs");
        var mappingCobertura = Path.Combine(fixtures, "Mapping.cobertura.xml");
        foreach (var required in (string[])[constructs, mappingSource, mappingCobertura])
        {
            if (!File.Exists(required))
            {
                Console.Error.WriteLine($"ERROR: fixture not found: {required}");
                return 2;
            }
        }

        CheckConstructs(constructs, Check);
        CheckMapping(mappingSource, mappingCobertura, Check);
        CheckStates(Check);

        Console.WriteLine($"crap-measure self-test: {passed} checks passed, {failures.Count} failed.");
        foreach (var f in failures)
            Console.WriteLine($"  FAIL {f}");
        return failures.Count == 0 ? 0 : 1;
    }

    private static Dictionary<string, int> ParseSpec(string spec)
    {
        var parts = spec.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var result = new Dictionary<string, int>(StringComparer.Ordinal) { ["union"] = int.Parse(parts[0], CultureInfo.InvariantCulture) };
        foreach (var kv in parts[1..])
        {
            var eq = kv.IndexOf('=', StringComparison.Ordinal);
            var key = kv[..eq];
            if (!Profiles.Any(p => p.Key == key))
                throw new FormatException($"unknown expectation key '{key}'");
            result[key] = int.Parse(kv[(eq + 1)..], CultureInfo.InvariantCulture);
        }

        return result;
    }

    private static void CheckConstructs(string path, Action<bool, string> check)
    {
        var text = File.ReadAllText(path);
        var file = SourceAnalyzer.Analyze("src/Constructs.cs", text);
        check(file.UnparsedReason is null, $"Constructs.cs parses ({file.UnparsedReason})");
        if (file.UnparsedReason is not null) return;

        var lines = text.Split('\n');
        var memberSpecs = new Dictionary<int, Dictionary<string, int>>();
        var lambdaSpecs = new Dictionary<int, Dictionary<string, int>>();
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].TrimEnd('\r');
            try
            {
                if (Expect.Match(line) is { Success: true } m) memberSpecs[i + 2] = ParseSpec(m.Groups["spec"].Value);
                else if (ExpectLambda.Match(line) is { Success: true } l) lambdaSpecs[i + 1] = ParseSpec(l.Groups["spec"].Value);
            }
            catch (FormatException ex)
            {
                check(false, $"Constructs.cs:{i + 1} {ex.Message}");
            }
        }

        var used = new HashSet<(bool Lambda, int Line)>();
        var units = file.AllUnits.ToList();
        foreach (var group in units.GroupBy(u => (Lambda: u.Kind == UnitKind.Lambda, u.DeclarationLine)))
        {
            var specs = group.Key.Lambda ? lambdaSpecs : memberSpecs;
            var where = $"Constructs.cs:{group.Key.DeclarationLine}";
            if (group.Count() > 1)
            {
                check(false, $"{where} holds {group.Count()} units ({string.Join(", ", group.Select(u => u.Display))}); give each its own line");
                continue;
            }

            var unit = group.Single();
            if (!specs.TryGetValue(group.Key.DeclarationLine, out var spec))
            {
                check(false, $"{where} {unit.Display} has no expectation comment");
                continue;
            }

            used.Add(group.Key);
            foreach (var (key, profile) in Profiles)
            {
                var expected = spec.TryGetValue(key, out var v) ? v : spec["union"];
                var actual = unit.Complexity(profile);
                check(actual == expected, $"{where} {unit.Display} {key}: expected {expected}, got {actual}");
            }
        }

        foreach (var line in memberSpecs.Keys.Where(l => !used.Contains((false, l))))
            check(false, $"Constructs.cs:{line - 1} expectation matches no unit declared on line {line}");
        foreach (var line in lambdaSpecs.Keys.Where(l => !used.Contains((true, l))))
            check(false, $"Constructs.cs:{line} lambda expectation matches no lambda starting on that line");
    }

    private static string Id(SourceUnit u) => u.Kind == UnitKind.Lambda ? u.Display : $"{u.Display}@{u.DeclarationLine}";

    private static void CheckMapping(string sourcePath, string coberturaPath, Action<bool, string> check)
    {
        var text = File.ReadAllText(sourcePath);
        var file = SourceAnalyzer.Analyze("src/Mapping.cs", text);
        check(file.UnparsedReason is null, $"Mapping.cs parses ({file.UnparsedReason})");
        if (file.UnparsedReason is not null) return;

        var methods = new Dictionary<string, CoberturaMethod>(StringComparer.Ordinal);
        try
        {
            Cobertura.Read(coberturaPath, methods);
        }
        catch (XmlException ex)
        {
            check(false, $"Mapping.cobertura.xml is not valid XML: {ex.Message}");
            return;
        }

        var withLines = methods.Values.Where(m => m.Lines.Count > 0).ToList();
        check(withLines.Count > 0, "Mapping.cobertura.xml holds methods with lines");
        check(withLines.All(m => m.File == "src/Mapping.cs"), "Mapping.cobertura.xml paths normalise to src/Mapping.cs");

        var mapping = CoberturaMapper.Map(withLines, p => p == "src/Mapping.cs" ? file : null);
        check(mapping.NoSource.Count == 0, $"every fixture method finds its source ({mapping.NoSource.Count} did not)");
        check(mapping.Unmapped.Count == 0, $"unmapped methods on the fixture: {mapping.Unmapped.Count} (must be 0): "
            + string.Join("; ", mapping.Unmapped.Select(u => $"{u.Method.ClassName}::{u.Method.Name} lines {string.Join(',', u.Lines)}")));

        var expected = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        var expectedNoData = new HashSet<string>(StringComparer.Ordinal);
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            if (MapLine.Match(line) is { Success: true } m)
                expected[$"{m.Groups["cls"].Value}::{m.Groups["method"].Value}"] = [.. m.Groups["units"].Value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)];
            else if (NoDataLine.Match(line) is { Success: true } n)
                expectedNoData.Add(n.Groups["unit"].Value);
        }

        foreach (var method in withLines)
        {
            var cls = method.ClassName.StartsWith(FixtureNamespace, StringComparison.Ordinal) ? method.ClassName[FixtureNamespace.Length..] : method.ClassName;
            var key = $"{cls}::{method.Name}{method.Signature}";
            var actual = mapping.MethodUnits.TryGetValue(method, out var reached) ? reached.Select(Id).Order(StringComparer.Ordinal).ToList() : [];
            if (!expected.Remove(key, out var want))
            {
                check(false, $"no 'map:' line for {key} (maps to {string.Join(", ", actual)})");
                continue;
            }

            check(want.SetEquals(actual), $"{key}: expected {string.Join(", ", want.Order(StringComparer.Ordinal))}, got {string.Join(", ", actual)}");
        }

        foreach (var left in expected.Keys)
            check(false, $"'map:' line {left} matches no method of Mapping.cobertura.xml");

        var noData = file.AllUnits.Where(u => u.HasBody && !mapping.UnitLines.ContainsKey(u)).Select(Id).ToHashSet(StringComparer.Ordinal);
        check(noData.SetEquals(expectedNoData),
            $"NO DATA units: expected {string.Join(", ", expectedNoData.Order(StringComparer.Ordinal))}; got {string.Join(", ", noData.Order(StringComparer.Ordinal))}");
    }

    private static void CheckStates(Action<bool, string> check)
    {
        // UNPARSED: a syntax error, or a conditional directive that makes the text build-dependent.
        check(SourceAnalyzer.Analyze("src/Broken.cs", "class C { void M( }").UnparsedReason is not null, "UNPARSED: syntax error");
        check(SourceAnalyzer.Analyze("src/Cond.cs", "#if DEBUG\nclass C { }\n#endif\n").UnparsedReason is not null, "UNPARSED: #if directive");
        check(SourceAnalyzer.Analyze("src/Region.cs", "#region R\nclass C { void M() { } }\n#endregion\n").UnparsedReason is null, "#region is not UNPARSED");

        // NOT EXECUTABLE: interfaces, constants, abstract members and [LoggerMessage] partial declarations.
        const string declarationsOnly = """
            interface I { void M(); int P { get; } }
            abstract class A { public abstract int Q { get; } public abstract void N(); }
            static partial class Log
            {
                public const int K = 1;
                [LoggerMessage(EventId = 1, Message = "x")]
                public static partial void Written(ILogger logger);
            }
            """;
        check(SourceAnalyzer.Analyze("src/Decl.cs", declarationsOnly).NotExecutable, "NOT EXECUTABLE: declarations only");
        check(!SourceAnalyzer.Analyze("src/Body.cs", "class C { int M() => 1; }").NotExecutable, "a body is executable");

        // Top-level statements are one member, <Main>$, that its Cobertura method maps to.
        var topLevel = SourceAnalyzer.Analyze("src/Program.cs", "var x = args.Length > 0 ? 1 : 0;\nSystem.Console.WriteLine(x);\n");
        var main = topLevel.Units.SingleOrDefault(u => u.Kind == UnitKind.TopLevel);
        check(main is not null && main.Complexity(ComplexityProfile.Union) == 2, "top-level statements: one <Main>$ unit of complexity 2");
        var mainRecord = NewMethod("src/Program.cs", "Program", "<Main>$", (1, 1), (2, 1));
        var topMapping = CoberturaMapper.Map([mainRecord], _ => topLevel);
        check(topMapping.Unmapped.Count == 0 && topMapping.MethodUnits[mainRecord].SetEquals(main is null ? [] : [main]), "top-level statements: <Main>$ maps");

        // UNMAPPED: a recorded line outside every agreeing unit, and a name that decodes to nothing.
        var sample = SourceAnalyzer.Analyze("src/Sample.cs", "using System;\nclass C\n{\n    int M(int x)\n    {\n        return x;\n    }\n}\n");
        var outside = NewMethod("src/Sample.cs", "C", "M", (1, 0));
        var wrongName = NewMethod("src/Sample.cs", "C", "Missing", (6, 1));
        var unknown = NewMethod("src/Sample.cs", "C", "<>n__0", (6, 1));
        var missing = NewMethod("src/Gone.cs", "C", "M", (6, 1));
        var unmapped = CoberturaMapper.Map([outside, wrongName, unknown, missing], p => p == "src/Sample.cs" ? sample : null);
        check(unmapped.Unmapped.Count == 3, $"UNMAPPED: 3 methods reported, got {unmapped.Unmapped.Count}");
        check(unmapped.NoSource.Count == 1, "a method whose source file is missing is reported");

        // An async lambda's state machine that records the closing line of its member (seen in
        // FunctionalShardedRepositoryADO on the main run): that line goes to the member, and is reported.
        const string closing = "class C\n{\n    async Task<int> M()\n    {\n        return await R(async () =>\n        {\n            await Task.Yield();\n            return 1;\n        });\n    }\n}\n";
        var closingFile = SourceAnalyzer.Analyze("src/Closing.cs", closing);
        var closingRecord = NewMethod("src/Closing.cs", "C/<>c/<<M>b__0_0>d", "MoveNext", (7, 1), (8, 1), (10, 1));
        var closingMap = CoberturaMapper.Map([closingRecord], _ => closingFile);
        check(closingMap.Unmapped.Count == 0 && closingMap.ToContainer.Count == 1
            && closingMap.MethodUnits[closingRecord].Select(u => u.Kind).Order().SequenceEqual([UnitKind.Method, UnitKind.Lambda]),
            "a lambda's line outside every source lambda goes to its member and is reported");

        // NO DATA: a member with a body that no Cobertura method reaches.
        var twoMembers = SourceAnalyzer.Analyze("src/Two.cs", "class C\n{\n    int M() => 1;\n    int N() => 2;\n}\n");
        var reachesM = NewMethod("src/Two.cs", "C", "M", (3, 1));
        var noData = CoberturaMapper.Map([reachesM], _ => twoMembers);
        var unreached = twoMembers.AllUnits.Where(u => u.HasBody && !noData.UnitLines.ContainsKey(u)).Select(u => u.Name).ToList();
        check(unreached.SequenceEqual(["N"]), $"NO DATA: only the unreached member is listed (got {string.Join(", ", unreached)})");
        check(!SourceAnalyzer.Analyze("src/Dto.cs", "class D { int X { get; set; } }").NotExecutable, "an auto-property is executable (coverlet records it)");

        // Positional record accessors: synthesized unless inherited from the base record or declared.
        var records = SourceAnalyzer.Analyze("src/Records.cs", "record Base(int Id);\nrecord Derived(int Id, string Name) : Base(Id)\n{\n    public string Name { get; } = Name;\n}\nreadonly record struct P(int X);\n");
        string Accessors(string type, bool withBody) => string.Join(",", records.AllUnits.Where(u => u.TypeName == type && u.Kind == UnitKind.Accessor && u.HasBody == withBody).Select(u => u.Name).Order(StringComparer.Ordinal));
        check(Accessors("Base", true) == "get_Id,set_Id" && Accessors("P", true) == "get_X,set_X", "positional accessors, including init on a readonly record struct");
        check(Accessors("Derived", false) == "get_Id,set_Id" && Accessors("Derived", true) == "get_Name", "an inherited positional property has no body; a declared one is the declaration's");

        // The exemption is read from the syntax, so it also reaches a property (#1355 item 2).
        const string exempt = """
            class C
            {
                // crap-exempt: single-question switch — maps a kind
                int M(int x) => x switch { 1 => 1, _ => 0 };

                // crap-exempt: single-question switch — property form
                int P => 1 switch { 1 => 1, _ => 0 };

                int N(int x) => x;
            }
            """;
        var exemptUnits = SourceAnalyzer.Analyze("src/Exempt.cs", exempt).Units;
        check(exemptUnits.Count(u => u.ExemptReason is not null) == 2 && exemptUnits.Single(u => u.Name == "N").ExemptReason is null, "exemption read on a method and a property, not on a plain method");

        // An [ExcludeFromCodeCoverage] member or type is marked, with what it holds.
        var excluded = SourceAnalyzer.Analyze("src/Excluded.cs", "[ExcludeFromCodeCoverage] class C { int M() => 1; }\nclass D { [ExcludeFromCodeCoverage] int N() => 2; int O() => 3; }\n");
        check(excluded.AllUnits.Count(u => u.Excluded) == 2, "[ExcludeFromCodeCoverage] marks the member and the members of a marked type");

        // Name decoding for shapes the fixture build does not emit.
        check(CoberturaMapper.Decode("Ns.T", "Ns.IFoo<Ns.Bar<Ns.Baz>>.Handle").ToString() == "Handle", "decode: nested generic explicit interface");
        check(CoberturaMapper.Decode("Ns.T/<<Main>$>d__0", "MoveNext").ToString() == "<Main>$", "decode: async top-level statements");
        check(CoberturaMapper.Decode("Ns.T", "<<Main>$>b__0_0").ToString() == "lambda in <Main>$", "decode: lambda in top-level statements");
        check(CoberturaMapper.Decode("Ns.T`1/<>c__DisplayClass3_0`1", "<Run>b__0").ToString() == "lambda in Run", "decode: lambda in a generic display class");
        check(CoberturaMapper.Decode("Ns.T", "op_CheckedAddition").ToString() == "op_", "decode: operators fold into op_");
    }

    private static CoberturaMethod NewMethod(string file, string cls, string name, params (int Line, int Hits)[] lines)
    {
        var m = new CoberturaMethod { Key = $"{file}|{cls}|{name}()", File = file, ClassName = cls, Name = name, Signature = "()", Complexity = 1 };
        foreach (var (line, hits) in lines)
            m.Lines[line] = hits;
        return m;
    }
}

internal static class Measure
{
    private static readonly int[] Thresholds = [5, 6, 8, 10];
    private const double TodayThreshold = 10;

    public static int Run(string[] args)
    {
        var inputs = new List<string>();
        var root = Directory.GetCurrentDirectory();
        string? diffPath = null;
        var list = 40;
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--root" when i + 1 < args.Length:
                    root = args[++i];
                    break;
                case "--diff" when i + 1 < args.Length:
                    diffPath = args[++i];
                    break;
                case "--list" when i + 1 < args.Length && int.TryParse(args[i + 1], CultureInfo.InvariantCulture, out var n):
                    list = n;
                    i++;
                    break;
                default:
                    inputs.Add(args[i]);
                    break;
            }
        }

        if (inputs.Count == 0)
        {
            Console.Error.WriteLine("ERROR: --measure needs at least one Cobertura file or folder.");
            return 2;
        }

        if (!Directory.Exists(Path.Combine(root, "src")))
        {
            Console.Error.WriteLine($"ERROR: no src/ folder under --root {root}.");
            return 2;
        }

        if (diffPath is not null && !File.Exists(diffPath))
        {
            Console.Error.WriteLine($"ERROR: diff file not found: {diffPath}");
            return 2;
        }

        var files = new List<string>();
        foreach (var input in inputs)
        {
            if (Directory.Exists(input)) files.AddRange(Directory.EnumerateFiles(input, "*.cobertura.xml", SearchOption.AllDirectories).Order(StringComparer.Ordinal));
            else if (File.Exists(input)) files.Add(input);
            else
            {
                Console.Error.WriteLine($"ERROR: Cobertura input not found: {input}");
                return 2;
            }
        }

        var total = Stopwatch.StartNew();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var distinct = new List<string>();
        foreach (var f in files)
        {
            using var stream = File.OpenRead(f);
            if (seen.Add(Convert.ToHexString(SHA256.HashData(stream)))) distinct.Add(f);
        }

        var methods = new Dictionary<string, CoberturaMethod>(StringComparer.Ordinal);
        var phase = Stopwatch.StartNew();
        foreach (var f in distinct)
        {
            try
            {
                Cobertura.Read(f, methods);
            }
            catch (XmlException ex)
            {
                Console.Error.WriteLine($"ERROR: cannot parse {f}: {ex.Message}");
                return 2;
            }
        }

        var readTime = phase.Elapsed;

        phase.Restart();
        var sources = new Dictionary<string, SourceFile>(StringComparer.Ordinal);
        foreach (var path in Directory.EnumerateFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(root, path).Replace('\\', '/');
            if (rel.Contains("/obj/", StringComparison.OrdinalIgnoreCase) || rel.Contains("/bin/", StringComparison.OrdinalIgnoreCase)) continue;
            sources[rel] = SourceAnalyzer.Analyze(rel, File.ReadAllText(path));
        }

        var parseTime = phase.Elapsed;

        phase.Restart();
        // Sources outside src/ (test infrastructure the collector instruments) are not gated.
        var recorded = methods.Values.Where(m => m.Lines.Count > 0 && m.File.StartsWith("src/", StringComparison.Ordinal)).ToList();
        var outsideSrc = methods.Values.Count(m => m.Lines.Count > 0) - recorded.Count;
        if (recorded.Count == 0)
        {
            Console.Error.WriteLine($"ERROR: no Cobertura method with a line under src/ in {distinct.Count} file(s); nothing to measure.");
            return 2;
        }

        var mapping = CoberturaMapper.Map(recorded, p => sources.GetValueOrDefault(p));
        var mapTime = phase.Elapsed;

        var report = new Report(list);
        report.Inputs(files.Count, distinct.Count, methods.Count, recorded.Count, outsideSrc, sources.Values.ToList(), readTime, parseTime, mapTime);
        report.Mapping(mapping, recorded.Count);
        var allUnits = sources.Values.SelectMany(s => s.AllUnits).ToList();
        report.NoData(allUnits, mapping);
        Report.Distribution(allUnits, mapping, recorded);
        Report.Above(allUnits, mapping, recorded);
        report.DisputedRows(allUnits, mapping);

        if (diffPath is not null)
            report.Replay(ParseDiff(File.ReadAllText(diffPath)), recorded, sources, mapping);

        Console.WriteLine();
        Console.WriteLine($"Total run time: {total.Elapsed.TotalSeconds:F1} s.");
        return 0;
    }

    // Same parsing as crap-gate.cs: file -> line numbers added or changed in the new file; a pure
    // deletion marks its position so the member around it still counts as touched.
    private static Dictionary<string, HashSet<int>> ParseDiff(string diffText)
    {
        var result = new Dictionary<string, HashSet<int>>(StringComparer.Ordinal);
        string? currentFile = null;
        var newLine = 0;
        var hunk = new Regex(@"^@@ -\d+(?:,\d+)? \+(\d+)(?:,\d+)? @@", RegexOptions.CultureInvariant);

        foreach (var raw in diffText.Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            if (line.StartsWith("diff --git ", StringComparison.Ordinal))
            {
                currentFile = null;
                continue;
            }

            if (line.StartsWith("+++ ", StringComparison.Ordinal))
            {
                var path = line[4..].Trim();
                currentFile = path == "/dev/null" ? null : NormalizeDiffPath(path);
                continue;
            }

            if (line.StartsWith("--- ", StringComparison.Ordinal)) continue;

            var m = hunk.Match(line);
            if (m.Success)
            {
                newLine = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                continue;
            }

            if (currentFile is null || line.Length == 0) continue;

            if (line[0] == '+' || line[0] == '-')
            {
                if (!result.TryGetValue(currentFile, out var set))
                    result[currentFile] = set = [];
                set.Add(newLine);
                if (line[0] == '+') newLine++;
            }
            else if (line[0] == ' ')
            {
                newLine++;
            }
        }

        return result;
    }

    private static string NormalizeDiffPath(string path)
    {
        path = path.Replace('\\', '/');
        if (path.StartsWith("a/", StringComparison.Ordinal) || path.StartsWith("b/", StringComparison.Ordinal))
            path = path[2..];
        var srcIdx = path.IndexOf("/src/", StringComparison.Ordinal);
        return srcIdx >= 0 ? path[(srcIdx + 1)..] : path;
    }

    private sealed class Report(int list)
    {
        private static readonly ComplexityProfile[] SeparateProfiles =
        [
            ComplexityProfile.Union, ComplexityProfile.NoWhen, ComplexityProfile.NoAndOr, ComplexityProfile.NoCatch, ComplexityProfile.PerStatement, ComplexityProfile.Nist, ComplexityProfile.SonarParity,
        ];

        private static void Section(string title)
        {
            Console.WriteLine();
            Console.WriteLine($"## {title}");
            Console.WriteLine();
        }

        private static string Pct(int part, int whole) => whole == 0 ? "-" : $"{100.0 * part / whole:F1}%";

        public void Inputs(int files, int distinct, int methods, int recorded, int outsideSrc, List<SourceFile> sources, TimeSpan read, TimeSpan parse, TimeSpan map)
        {
            Section("Inputs");
            Console.WriteLine($"Cobertura files: {files} given, {distinct} distinct by content.");
            Console.WriteLine($"Cobertura methods outside /obj/: {methods}; with at least one line under src/: {recorded}; with lines outside src/ (not measured): {outsideSrc}.");
            var unparsed = sources.Where(s => s.UnparsedReason is not null).ToList();
            var notExecutable = sources.Count(s => s.NotExecutable);
            var units = sources.SelectMany(s => s.AllUnits).ToList();
            Console.WriteLine($"src/ files parsed: {sources.Count}; UNPARSED: {unparsed.Count}; NOT EXECUTABLE: {notExecutable}.");
            foreach (var u in unparsed.Take(list))
                Console.WriteLine($"  UNPARSED {u.Path}: {u.UnparsedReason}");
            Console.WriteLine($"Source units: {units.Count} ({string.Join(", ", units.GroupBy(u => u.Kind).OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Count()}"))}).");
            Console.WriteLine($"Time: read Cobertura {read.TotalSeconds:F1} s; parse and count all of src/ {parse.TotalSeconds:F1} s; map {map.TotalSeconds:F1} s.");
        }

        public void Mapping(MappingResult mapping, int recorded)
        {
            Section("Mapping");
            var reached = mapping.MethodUnits.Count(kv => kv.Value.Count > 0);
            Console.WriteLine($"Cobertura methods with lines: {recorded}; mapped to at least one unit: {reached}; UNMAPPED (a line reached no unit): {mapping.Unmapped.Count}; source missing or UNPARSED: {mapping.NoSource.Count}.");
            var ties = mapping.MethodUnits.Count(kv => kv.Value.Count > 1);
            Console.WriteLine($"Cobertura methods whose lines went to more than one unit (folded lambdas, same-line ties, constructors with initialisers): {ties}.");
            Console.WriteLine($"Lambda methods with a line no source lambda holds, given to the member their name designates (query clauses, closing lines): {mapping.ToContainer.Count}.");
            foreach (var m in mapping.ToContainer.OrderBy(m => m.Key, StringComparer.Ordinal).Take(Math.Min(list, 10)))
                Console.WriteLine($"  e.g. {m.File} {m.ClassName}::{m.Name} lines {string.Join(',', m.Lines.Keys.Order())}");
            foreach (var (method, decoded, lines) in mapping.Unmapped.OrderBy(u => u.Method.Key, StringComparer.Ordinal).Take(list))
                Console.WriteLine($"  UNMAPPED {method.File} {method.ClassName}::{method.Name}{method.Signature} decoded as '{decoded}' lines {string.Join(',', lines)}");
            if (mapping.Unmapped.Count > list)
                Console.WriteLine($"  ... and {mapping.Unmapped.Count - list} more UNMAPPED (raise --list to see them).");
            foreach (var group in mapping.NoSource.GroupBy(n => n.Reason).OrderByDescending(g => g.Count()).Take(list))
                Console.WriteLine($"  NO SOURCE ({group.Key}): {group.Count()} methods, e.g. {group.First().Method.File}");
        }

        public void NoData(List<SourceUnit> units, MappingResult mapping)
        {
            Section("NO DATA (a unit with a body that no Cobertura method reaches)");
            var noData = units.Where(u => u.HasBody && !mapping.UnitLines.ContainsKey(u)).ToList();
            Console.WriteLine($"Units with a body: {units.Count(u => u.HasBody)}; NO DATA: {noData.Count}, of which [ExcludeFromCodeCoverage]: {noData.Count(u => u.Excluded)}.");

            // coverlet records a source line once per file: a unit whose every line is recorded by another
            // unit's method (an initialiser on the line of an auto-accessor) has no data of its own.
            var recordedLines = mapping.UnitLines.SelectMany(kv => kv.Value.Keys.Select(l => (kv.Key.File, l))).ToHashSet();
            bool Shadowed(SourceUnit u) => u.OwnLines.Count > 0 && u.OwnLines.All(l => recordedLines.Contains((u.File, l)));

            Console.WriteLine("| Kind | NO DATA | excluded | every line recorded by another unit | not excluded, union > 6 (fails at 0% under D4 A) |");
            Console.WriteLine("| --- | ---: | ---: | ---: | ---: |");
            foreach (var g in noData.GroupBy(u => u.Kind).OrderBy(g => g.Key))
                Console.WriteLine($"| {g.Key} | {g.Count()} | {g.Count(u => u.Excluded)} | {g.Count(Shadowed)} | {g.Count(u => !u.Excluded && u.Complexity(ComplexityProfile.Union) > 6)} |");
            foreach (var u in noData.Where(u => !u.Excluded && !Shadowed(u) && u.Kind is UnitKind.Method or UnitKind.Accessor or UnitKind.PrimaryConstructor).Take(list))
                Console.WriteLine($"  NO DATA {u.File}:{u.DeclarationLine} {u.Display} (union {u.Complexity(ComplexityProfile.Union)})");
            var packages = noData.Where(u => !u.Excluded).GroupBy(u => PackageOf(u.File)).OrderByDescending(g => g.Count()).Take(list);
            Console.WriteLine($"Top packages (not excluded): {string.Join(", ", packages.Select(g => $"{g.Key} {g.Count()}"))}.");
        }

        private static SourceUnit TopAncestor(SourceUnit u)
        {
            while (u.Parent is not null) u = u.Parent;
            return u;
        }

        private static string PackageOf(string file)
        {
            var parts = file.Split('/');
            return parts.Length > 1 ? parts[1] : file;
        }

        private static void Dist(string label, IReadOnlyCollection<int> values)
        {
            if (values.Count == 0)
            {
                Console.WriteLine($"| {label} | 0 | - | - | - | - | - | - | - | - |");
                return;
            }

            var sorted = values.Order().ToArray();
            int P(double p) => sorted[Math.Clamp((int)Math.Ceiling(p * sorted.Length) - 1, 0, sorted.Length - 1)];
            Console.WriteLine($"| {label} | {sorted.Length} | {Pct(sorted.Count(v => v == 1), sorted.Length)} | {P(0.50)} | {P(0.75)} | {P(0.90)} | {P(0.95)} | {P(0.99)} | {sorted[^1]} | {sorted.Sum(v => (long)v)} |");
        }

        private static Dictionary<int, int> FoldedLines(SourceUnit member, MappingResult mapping)
        {
            var lines = new Dictionary<int, int>();
            foreach (var u in member.SelfAndDescendants())
            {
                if (!mapping.UnitLines.TryGetValue(u, out var own)) continue;
                foreach (var (l, h) in own)
                    lines[l] = lines.TryGetValue(l, out var e) ? Math.Max(e, h) : h;
            }

            return lines;
        }

        private static List<(SourceUnit Unit, Dictionary<int, int> Lines)> FoldedMembers(List<SourceUnit> units, MappingResult mapping) =>
            [.. units.Where(u => !u.IsNestedUnit).Select(u => (u, FoldedLines(u, mapping))).Where(x => x.Item2.Count > 0)];

        public static void Distribution(List<SourceUnit> units, MappingResult mapping, List<CoberturaMethod> recorded)
        {
            Section("Distribution of the complexity number");
            var withData = units.Where(mapping.UnitLines.ContainsKey).ToList();
            Console.WriteLine("| Population | n | share = 1 | p50 | p75 | p90 | p95 | p99 | max | sum |");
            Console.WriteLine("| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |");
            Dist("coverlet, Cobertura methods with lines", [.. recorded.Select(m => m.Complexity)]);
            Dist("Roslyn union, units with data (lambdas separate)", [.. withData.Select(u => u.Complexity(ComplexityProfile.Union))]);
            Dist("Roslyn union, members with data (lambdas folded)", [.. FoldedMembers(units, mapping).Select(x => x.Unit.Complexity(ComplexityProfile.UnionFolded))]);
            Dist("Roslyn nist, units with data", [.. withData.Select(u => u.Complexity(ComplexityProfile.Nist))]);
            Dist("Roslyn union, every unit with a body in src/", [.. units.Where(u => u.HasBody).Select(u => u.Complexity(ComplexityProfile.Union))]);

            Section("Ratio to coverlet (per Cobertura method, against the most complex unit it reaches)");
            var pairs = mapping.MethodUnits.Where(kv => kv.Value.Count > 0)
                .Select(kv => (Coverlet: kv.Key.Complexity, Roslyn: kv.Value.Max(u => u.Complexity(ComplexityProfile.Union))))
                .ToList();
            if (pairs.Count == 0) return;
            var sumC = pairs.Sum(p => (long)p.Coverlet);
            var sumR = pairs.Sum(p => (long)p.Roslyn);
            var ratios = pairs.Select(p => p.Roslyn / (double)p.Coverlet).Order().ToArray();
            Console.WriteLine($"Pairs: {pairs.Count}. Sum Roslyn / sum coverlet: {sumR} / {sumC} = {sumR / (double)sumC:F3}. Median ratio {ratios[ratios.Length / 2]:F2}.");
            var decisions = pairs.Where(p => p.Roslyn > 1).ToList();
            Console.WriteLine($"Pairs with a decision (Roslyn > 1): {decisions.Count}; coverlet = 2 x (Roslyn - 1) in {Pct(decisions.Count(p => p.Coverlet == 2 * (p.Roslyn - 1)), decisions.Count)}, coverlet above it in {Pct(decisions.Count(p => p.Coverlet > 2 * (p.Roslyn - 1)), decisions.Count)}, below it in {Pct(decisions.Count(p => p.Coverlet < 2 * (p.Roslyn - 1)), decisions.Count)}.");
            var plain = pairs.Where(p => p.Roslyn == 1).ToList();
            Console.WriteLine($"Pairs without a decision (Roslyn = 1): {plain.Count}; coverlet = 1 in {Pct(plain.Count(p => p.Coverlet == 1), plain.Count)} (the rest are branches coverlet sees in the IL: compiler lowering, or source patterns the rule weights 0).");
        }

        public static void Above(List<SourceUnit> units, MappingResult mapping, List<CoberturaMethod> recorded)
        {
            Section("Members above 5, 6, 8 and 10 (complexity alone, and CRAP)");
            var withData = units.Where(mapping.UnitLines.ContainsKey).ToList();
            var folded = FoldedMembers(units, mapping);
            Console.WriteLine($"| Profile | units | {string.Join(" | ", Thresholds.Select(t => $"comp > {t}"))} | {string.Join(" | ", Thresholds.Select(t => $"CRAP > {t}"))} |");
            Console.WriteLine($"| --- | ---: | {string.Join(" | ", Thresholds.Select(_ => "---:"))} | {string.Join(" | ", Thresholds.Select(_ => "---:"))} |");

            void Row(string name, IReadOnlyList<(int Comp, double Cov)> rows) =>
                Console.WriteLine($"| {name} | {rows.Count} | {string.Join(" | ", Thresholds.Select(t => rows.Count(r => r.Comp > t)))} | {string.Join(" | ", Thresholds.Select(t => rows.Count(r => CoberturaMapper.Crap(r.Comp, r.Cov) > t)))} |");

            Row("coverlet (today), Cobertura methods under src/",[.. recorded.Select(m => (m.Complexity, m.Coverage))]);
            foreach (var p in SeparateProfiles)
                Row($"Roslyn {p.Name} (lambdas separate)", [.. withData.Select(u => (u.Complexity(p), mapping.Coverage(u)))]);
            Row("Roslyn union-folded (lambdas folded)", [.. folded.Select(x => (x.Unit.Complexity(ComplexityProfile.UnionFolded), MappingResult.Coverage(x.Lines)))]);
            Row("Roslyn nist, lambdas folded", [.. folded.Select(x => (x.Unit.Complexity(ComplexityProfile.Nist with { FoldNested = true }), MappingResult.Coverage(x.Lines)))]);
        }

        public void DisputedRows(List<SourceUnit> units, MappingResult mapping)
        {
            Section("Effect of each disputed row (D3) against the union profile, lambdas separate");
            var withData = units.Where(mapping.UnitLines.ContainsKey).ToList();
            (string Name, ComplexityProfile Without)[] rows =
            [
                ("catch", ComplexityProfile.NoCatch),
                ("when", ComplexityProfile.NoWhen),
                ("and/or patterns", ComplexityProfile.NoAndOr),
                ("stacked case labels", ComplexityProfile.PerStatement),
            ];
            Console.WriteLine($"| Row | units it raises | {string.Join(" | ", Thresholds.Select(t => $"comp crosses {t}"))} | {string.Join(" | ", Thresholds.Select(t => $"CRAP crosses {t}"))} |");
            Console.WriteLine($"| --- | ---: | {string.Join(" | ", Thresholds.Select(_ => "---:"))} | {string.Join(" | ", Thresholds.Select(_ => "---:"))} |");
            foreach (var (name, without) in rows)
            {
                var raised = withData.Select(u => (Unit: u, With: u.Complexity(ComplexityProfile.Union), Without: u.Complexity(without), Cov: mapping.Coverage(u)))
                    .Where(x => x.With > x.Without).ToList();
                Console.WriteLine($"| {name} | {raised.Count} | {string.Join(" | ", Thresholds.Select(t => raised.Count(x => x.With > t && x.Without <= t)))} | {string.Join(" | ", Thresholds.Select(t => raised.Count(x => CoberturaMapper.Crap(x.With, x.Cov) > t && CoberturaMapper.Crap(x.Without, x.Cov) <= t)))} |");
            }

            Console.WriteLine();
            Console.WriteLine("The catch effect on its own: units that `catch` moves above 6 on CRAP (the recommended D1 value), by package:");
            var catchCross = withData.Where(u =>
                    CoberturaMapper.Crap(u.Complexity(ComplexityProfile.Union), mapping.Coverage(u)) > 6
                    && CoberturaMapper.Crap(u.Complexity(ComplexityProfile.NoCatch), mapping.Coverage(u)) <= 6)
                .ToList();
            foreach (var g in catchCross.GroupBy(u => PackageOf(u.File)).OrderByDescending(g => g.Count()).Take(list))
                Console.WriteLine($"  {g.Key}: {g.Count()}");
            Console.WriteLine($"Units with at least one catch clause: {withData.Count(u => u.Counts.Catch > 0)} of {withData.Count}; catch clauses: {withData.Sum(u => u.Counts.Catch)}.");
        }

        public void Replay(Dictionary<string, HashSet<int>> changed, List<CoberturaMethod> recorded, Dictionary<string, SourceFile> sources, MappingResult mapping)
        {
            Section("Replay of the diff: today's gate (coverlet, 10) against the source number");
            var byFile = recorded.GroupBy(m => m.File).ToDictionary(g => g.Key, g => g.ToList(), StringComparer.Ordinal);
            var touchedRecords = new HashSet<CoberturaMethod>();
            var touchedUnits = new HashSet<SourceUnit>();
            var changedSrc = changed.Where(kv => kv.Key.StartsWith("src/", StringComparison.Ordinal) && kv.Key.EndsWith(".cs", StringComparison.Ordinal)).ToList();
            var missingFiles = 0;
            var unparsed = 0;
            var notExecutable = 0;

            foreach (var (file, lines) in changedSrc)
            {
                if (byFile.TryGetValue(file, out var fileMethods))
                {
                    foreach (var l in lines)
                    {
                        var exact = fileMethods.Where(m => m.Lines.ContainsKey(l)).ToList();
                        touchedRecords.UnionWith(exact.Count > 0 ? exact : fileMethods.Where(m => l >= m.MinLine && l <= m.MaxLine));
                    }
                }

                if (!sources.TryGetValue(file, out var source))
                {
                    missingFiles++;
                    continue;
                }

                if (source.UnparsedReason is not null)
                {
                    unparsed++;
                    continue;
                }

                if (source.NotExecutable)
                {
                    notExecutable++;
                    continue;
                }

                var all = source.AllUnits.ToList();
                foreach (var l in lines)
                    touchedUnits.UnionWith(CoberturaMapper.Owners(all, l).Where(u => u.HasBody));
            }

            bool TodayViolates(CoberturaMethod m) =>
                CoberturaMapper.Crap(m.Complexity, m.Coverage) > TodayThreshold
                && !(m.Name[0] != '<' && m.Name != "MoveNext" && mapping.MethodUnits.TryGetValue(m, out var us) && us.Any(u => u.ExemptReason is not null && u.Kind != UnitKind.Accessor));

            foreach (var m in touchedRecords)
                if (mapping.MethodUnits.TryGetValue(m, out var us)) touchedUnits.UnionWith(us);

            var today = touchedRecords.Where(TodayViolates).ToList();
            var noData = touchedUnits.Where(u => !mapping.UnitLines.ContainsKey(u)).ToList();
            Console.WriteLine($"Changed src/*.cs files: {changedSrc.Count}; not in the checkout: {missingFiles}; UNPARSED: {unparsed}; NOT EXECUTABLE: {notExecutable}.");
            Console.WriteLine($"Today's gate: {touchedRecords.Count} Cobertura methods touched, {today.Count} violations (CRAP > 10, not exempt).");
            Console.WriteLine($"Source side: {touchedUnits.Count} units touched, {noData.Count} of them NO DATA ({noData.Count(u => u.Excluded)} excluded).");

            var todayUnits = new HashSet<SourceUnit>(today.Where(mapping.MethodUnits.ContainsKey).SelectMany(m => mapping.MethodUnits[m]));
            Console.WriteLine();
            Console.WriteLine("| Source threshold | violations (union, separate) | both | only today | only source | violations (union, folded) |");
            Console.WriteLine("| ---: | ---: | ---: | ---: | ---: | ---: |");
            var changes = new Dictionary<int, (List<SourceUnit> NewFail, List<SourceUnit> NewPass)>();
            foreach (var t in Thresholds)
            {
                bool Violates(SourceUnit u, ComplexityProfile p) =>
                    mapping.UnitLines.ContainsKey(u) && u.ExemptReason is null && CoberturaMapper.Crap(u.Complexity(p), mapping.Coverage(u)) > t;

                var src = touchedUnits.Where(u => Violates(u, ComplexityProfile.Union)).ToHashSet();
                // A change inside a lambda or local function touches the member that holds it once folded.
                var foldedCount = touchedUnits.Select(TopAncestor).Distinct().Count(u =>
                {
                    var lines = FoldedLines(u, mapping);
                    return lines.Count > 0 && u.ExemptReason is null && CoberturaMapper.Crap(u.Complexity(ComplexityProfile.UnionFolded), MappingResult.Coverage(lines)) > t;
                });
                var newFail = src.Where(u => !todayUnits.Contains(u)).ToList();
                var newPass = todayUnits.Where(u => touchedUnits.Contains(u) && !src.Contains(u)).ToList();
                changes[t] = (newFail, newPass);
                Console.WriteLine($"| {t} | {src.Count} | {src.Count(todayUnits.Contains)} | {newPass.Count} | {newFail.Count} | {foldedCount} |");
            }

            foreach (var (t, (newFail, newPass)) in changes)
            {
                if (newFail.Count == 0 && newPass.Count == 0) continue;
                Console.WriteLine();
                Console.WriteLine($"Members that change state at source threshold {t}:");
                foreach (var u in newFail.OrderBy(u => u.File, StringComparer.Ordinal).ThenBy(u => u.DeclarationLine).Take(list))
                    Console.WriteLine($"  pass -> VIOLATION  {u.File}:{u.DeclarationLine} {u.Display} comp={u.Complexity(ComplexityProfile.Union)} cov={mapping.Coverage(u):P0}");
                foreach (var u in newPass.OrderBy(u => u.File, StringComparer.Ordinal).ThenBy(u => u.DeclarationLine).Take(list))
                    Console.WriteLine($"  VIOLATION -> pass  {u.File}:{u.DeclarationLine} {u.Display} comp={u.Complexity(ComplexityProfile.Union)} cov={mapping.Coverage(u):P0}");
            }
        }
    }
}

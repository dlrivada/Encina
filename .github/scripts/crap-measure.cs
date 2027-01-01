#!/usr/bin/env dotnet
// crap-measure.cs — self-test of the source (Roslyn) complexity counter (#4692).
#:package Microsoft.CodeAnalysis.CSharp
#:include shared/source-complexity.cs
#pragma warning disable CA1305, CA1310, CA1852 // Globalization/sealed warnings not relevant for standalone scripts
//
// Usage:
//   dotnet run --file .github/scripts/crap-measure.cs -- --self-test [--fixtures <dir>]
//
// --self-test checks the counter against testdata/crap-gate/src/Constructs.cs, the decoding of
//   compiler-made method names, and the UNPARSED and NOT EXECUTABLE states. Exit 0 when every check
//   passes, 1 otherwise.

using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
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
    _ => Usage(),
};

static int Usage()
{
    Console.Error.WriteLine("Usage: crap-measure.cs --self-test [--fixtures <dir>]");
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
    private static readonly Regex Expect = new(@"^\s*//\s*expect:\s*(?<spec>\d+(?:\s+\w+=\d+)*)\s*$", RegexOptions.CultureInvariant);
    private static readonly Regex ExpectLambda = new(@"//\s*expect-lambda:\s*(?<spec>\d+(?:\s+\w+=\d+)*)\s*$", RegexOptions.CultureInvariant);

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
        foreach (var required in (string[])[constructs])
        {
            if (!File.Exists(required))
            {
                Console.Error.WriteLine($"ERROR: fixture not found: {required}");
                return 2;
            }
        }

        CheckConstructs(constructs, Check);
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

        // Top-level statements are one member, <Main>$.
        var topLevel = SourceAnalyzer.Analyze("src/Program.cs", "var x = args.Length > 0 ? 1 : 0;\nSystem.Console.WriteLine(x);\n");
        var main = topLevel.Units.SingleOrDefault(u => u.Kind == UnitKind.TopLevel);
        check(main is not null && main.Complexity(ComplexityProfile.Union) == 2, "top-level statements: one <Main>$ unit of complexity 2");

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

        // Decoding of compiler-made method names.
        check(CoberturaMapper.Decode("Ns.T", "Ns.IFoo<Ns.Bar<Ns.Baz>>.Handle").ToString() == "Handle", "decode: nested generic explicit interface");
        check(CoberturaMapper.Decode("Ns.T/<<Main>$>d__0", "MoveNext").ToString() == "<Main>$", "decode: async top-level statements");
        check(CoberturaMapper.Decode("Ns.T", "<<Main>$>b__0_0").ToString() == "lambda in <Main>$", "decode: lambda in top-level statements");
        check(CoberturaMapper.Decode("Ns.T`1/<>c__DisplayClass3_0`1", "<Run>b__0").ToString() == "lambda in Run", "decode: lambda in a generic display class");
        check(CoberturaMapper.Decode("Ns.T", "op_CheckedAddition").ToString() == "op_", "decode: operators fold into op_");
    }
}

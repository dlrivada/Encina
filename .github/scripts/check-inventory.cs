// check-inventory.cs — Closed-world inventory gate (#2896, EPIC #2845).
//
// Walks the inventory of src/**/*.csproj and asks, for every package, whether its obligations
// exist: a coverage manifest (INV-1, INV-2), a project for every tracked source folder (INV-3), a
// benchmark (INV-4) and a load test (INV-5), or the Not Implemented justification file that
// AGENTS.md section 9 allows. Gaps that already existed when the gate landed are listed in
// .github/inventory/known-gaps.json, which can only shrink (INV-6) and must be empty to release 1.0.
// Every package also has a mutation-scope decision (required, excluded or deferred) in
// .github/inventory/mutation-scope.json (INV-7); the deferred entries can only shrink too.
//
// Usage (from the repository root; the scan is produced first, the gate does not fork its heuristics):
//   dotnet run --file .github/scripts/perf-coverage-scan.cs -- --output artifacts/inventory/benchmark-coverage.json
//   dotnet run --file .github/scripts/check-inventory.cs -- --scan artifacts/inventory/benchmark-coverage.json \
//     --known-gaps .github/inventory/known-gaps.json [--base-ref <git ref>] [--pr <number>] [--summary <file>] [--root <dir>]
//   dotnet run --file .github/scripts/check-inventory.cs -- --self-test
//
// --base-ref compares the baseline with the one at that commit and fails on an added entry (a base
// without the file is the first landing and passes). --root defaults to the nearest ancestor of the
// current directory that holds Encina.slnx. With --base-ref, a package that was required in the base
// and is not required now, while its project still exists, fails INV-7 unless --pr names a pull
// request that carries the maintainer label target-change-approved (read with `gh pr view`, failing
// closed when it cannot be read). The label approves only required -> excluded; a deferred or a deleted
// entry still fails, and each approved removal is printed as "APPROVED by target-change-approved".
//
// Exit codes: 0 clean; 1 findings, or an input that cannot be read (never a vacuous pass); 2 invalid arguments.
// Requires: .NET 10+ (C# 14 file-based app).
#pragma warning disable CA1305, CA1310, CA1852, CA1859

using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;

const string BaselinePath = ".github/inventory/known-gaps.json";
const string MutationScopePath = ".github/inventory/mutation-scope.json";

string? rootArg = null, scanPath = null, gapsPath = null, baseRef = null, summaryPath = null, prArg = null;
var selfTest = false;

for (var i = 0; i < args.Length; i++)
{
    var hasValue = i + 1 < args.Length;
    if (args[i] == "--self-test") selfTest = true;
    else if (args[i] == "--root" && hasValue) rootArg = args[++i];
    else if (args[i] == "--scan" && hasValue) scanPath = args[++i];
    else if (args[i] == "--known-gaps" && hasValue) gapsPath = args[++i];
    else if (args[i] == "--base-ref" && hasValue) baseRef = args[++i];
    else if (args[i] == "--summary" && hasValue) summaryPath = args[++i];
    else if (args[i] == "--pr" && hasValue) prArg = args[++i];
    else
    {
        Console.Error.WriteLine($"Unknown or incomplete argument: {args[i]}");
        return 2;
    }
}

if (prArg is not null && !PrNumber.TryParse(prArg, out _))
{
    Console.Error.WriteLine($"--pr must be a pull request number (a positive integer), not '{prArg}'.");
    return 2;
}

IRule[] rules = [new ManifestRule(), new OrphanManifestRule(), new ProjectlessDirectoryRule(), new BenchmarkRule(), new LoadTestRule(), new BaselineRule(), new MutationScopeRule()];

if (selfTest) return SelfTest.Run(rules);

if (scanPath is null || gapsPath is null)
{
    Console.Error.WriteLine("--scan and --known-gaps are required (or use --self-test).");
    return 2;
}

var root = Path.GetFullPath(rootArg ?? FindRoot(Directory.GetCurrentDirectory()));
Inventory inventory;
var approvedRemovals = new List<string>();
try
{
    inventory = Load(root, Path.GetFullPath(scanPath), Path.GetFullPath(gapsPath), baseRef, prArg, approvedRemovals);
}
catch (Exception ex) when (ReadErrors.IsReadError(ex))
{
    Console.Error.WriteLine($"ERROR: the inventory could not be read, nothing was checked: {ex.Message}");
    return 1;
}

var findings = rules.SelectMany(r => r.Check(inventory)).ToList();
foreach (var f in findings) Console.Error.WriteLine($"ERROR: {f.Rule} {f.Subject}: {f.Message}");

// An approved removal leaves a trace, like the lines of check-target-ratchet.cs.
var approvedLines = approvedRemovals.Select(p => $"APPROVED by {MutationScopeRule.ApprovalLabel}  INV-7 {p}: removed from the required mutation scope").ToList();
foreach (var l in approvedLines) Console.WriteLine(l);

var gaps = Gaps.All(inventory).ToList();
var line = $"Known gaps: {gaps.Count} ({gaps.Count(g => g.Kind == Gaps.Benchmark)} benchmark, {gaps.Count(g => g.Kind == Gaps.Load)} load)";
Console.WriteLine(findings.Count == 0 ? $"OK: {inventory.Projects.Count} projects checked." : $"{findings.Count} finding(s).");
Console.WriteLine(line);
var scopeLine = $"Mutation scope: {inventory.MutationScope.Count(e => e.Decision == MutationScopeRule.Required)} required, "
    + $"{inventory.MutationScope.Count(e => e.Decision == MutationScopeRule.Excluded)} excluded, "
    + $"{inventory.MutationScope.Count(e => e.Decision == MutationScopeRule.Deferred)} deferred";
Console.WriteLine(scopeLine);
if (!string.IsNullOrEmpty(summaryPath))
{
    File.AppendAllText(summaryPath, $"### Closed-world inventory\n\n{line}; {scopeLine}; {findings.Count} finding(s).\n\n"
        + string.Concat(findings.Select(f => $"- `{f.Rule}` {f.Subject}: {f.Message}\n"))
        + string.Concat(approvedLines.Select(l => $"- {l}\n")));
}

return findings.Count == 0 ? 0 : 1;

static string FindRoot(string start)
{
    for (var dir = new DirectoryInfo(start); dir is not null; dir = dir.Parent)
    {
        if (File.Exists(Path.Combine(dir.FullName, "Encina.slnx"))) return dir.FullName;
    }

    return start;
}

static Inventory Load(string root, string scanPath, string gapsPath, string? baseRef, string? pr, List<string> approvedRemovals)
{
    static bool IsBuildOutput(string relative) => relative.Split('/').Any(s => s is "bin" or "obj");
    IEnumerable<(string Relative, string Full)> Files(string folder, string pattern) =>
        Directory.EnumerateFiles(Path.Combine(root, folder), pattern, SearchOption.AllDirectories)
            .Select(f => (Path.GetRelativePath(root, f).Replace('\\', '/'), f))
            .Where(f => !IsBuildOutput(f.Item1));

    var projects = Files("src", "*.csproj").Select(f => Path.GetFileNameWithoutExtension(f.Full)).ToHashSet(StringComparer.Ordinal);
    if (projects.Count == 0) throw new InvalidOperationException($"no project under '{root}/src'.");

    var manifests = Directory.EnumerateFiles(Path.Combine(root, ".github", "coverage-manifest"), "*.json")
        .Select(f => Path.GetFileNameWithoutExtension(f))
        .ToHashSet(StringComparer.Ordinal);

    var tracked = Run("git", root, "ls-files", "--", "src").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    if (tracked.Length == 0) throw new InvalidOperationException("git tracks no file under src/.");

    var justifications = Files("tests/Encina.BenchmarkTests", "*.md")
        .Concat(Files("tests/Encina.LoadTests", "*.md"))
        .ToDictionary(f => f.Relative, f => File.ReadAllText(f.Full), StringComparer.Ordinal);

    using var scanDocument = JsonDocument.Parse(File.ReadAllText(scanPath));
    var scan = scanDocument.RootElement.GetProperty("packages").EnumerateArray()
        .Select(p => new ScanPackage(
            p.GetProperty("name").GetString()!,
            p.GetProperty("status").GetString() == "N/A",
            p.GetProperty("hasBenchmarks").GetBoolean(),
            p.GetProperty("hasLoadTests").GetBoolean()))
        .ToDictionary(p => p.Name, StringComparer.Ordinal);

    var baseline = Gaps.Parse(File.ReadAllText(gapsPath));

    List<Entry>? baseBaseline = null;
    if (baseRef is not null)
    {
        Run("git", root, "rev-parse", "--verify", "--quiet", baseRef + "^{commit}");
        if (Run("git", root, "ls-tree", "--name-only", baseRef, "--", BaselinePath).Trim().Length > 0)
            baseBaseline = Gaps.Parse(Run("git", root, "show", $"{baseRef}:{BaselinePath}"));
        else
            Console.WriteLine($"No {BaselinePath} at {baseRef}: first landing, additions are not compared.");
    }

    var mutationScope = MutationScopeRule.Parse(File.ReadAllText(Path.Combine(root, MutationScopePath)));
    List<MutationEntry>? baseMutationScope = null;
    if (baseRef is not null)
    {
        if (Run("git", root, "ls-tree", "--name-only", baseRef, "--", MutationScopePath).Trim().Length > 0)
            baseMutationScope = MutationScopeRule.Parse(Run("git", root, "show", $"{baseRef}:{MutationScopePath}"));
        else
            Console.WriteLine($"No {MutationScopePath} at {baseRef}: first landing, additions and removals are not compared.");
    }

    return new Inventory(projects, manifests, tracked, justifications, scan, baseline, baseBaseline, mutationScope, baseMutationScope,
        pr is null ? null : () => HasApprovalLabel(root, pr), approvedRemovals);
}

// The maintainer's label of the target ratchet (AGENTS.md section 9), read at run time like check-target-ratchet.cs.
// A failed lookup throws, so the gate fails closed (exit 1) instead of treating an unreadable label as absent.
static bool HasApprovalLabel(string root, string pr)
{
    var json = Run("gh", root, "pr", "view", pr, "--json", "labels");
    using var document = JsonDocument.Parse(json);
    return document.RootElement.GetProperty("labels").EnumerateArray()
        .Any(l => l.TryGetProperty("name", out var n) && n.GetString() == MutationScopeRule.ApprovalLabel);
}

static string Run(string tool, string root, params string[] arguments)
{
    var psi = new ProcessStartInfo(tool) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, WorkingDirectory = root };
    foreach (var a in arguments) psi.ArgumentList.Add(a);
    using var process = Process.Start(psi) ?? throw new InvalidOperationException($"{tool} did not start.");
    var error = process.StandardError.ReadToEndAsync();
    var output = process.StandardOutput.ReadToEnd();
    process.WaitForExit();
    return process.ExitCode == 0
        ? output
        : throw new InvalidOperationException($"{tool} {string.Join(' ', arguments)} exited {process.ExitCode}: {error.Result.Trim()}");
}

sealed record Finding(string Rule, string Subject, string Message);

sealed record ScanPackage(string Name, bool NotApplicable, bool HasBenchmarks, bool HasLoadTests);

sealed record Entry(string Package, string Rule, int Issue);

sealed record MutationEntry(string Package, string Decision, string Reason, int Issue);

sealed record Inventory(
    IReadOnlySet<string> Projects,
    IReadOnlySet<string> Manifests,
    IReadOnlyList<string> TrackedSourceFiles,
    IReadOnlyDictionary<string, string> Justifications,
    IReadOnlyDictionary<string, ScanPackage> Scan,
    IReadOnlyList<Entry> Baseline,
    IReadOnlyList<Entry>? BaseBaseline,
    IReadOnlyList<MutationEntry> MutationScope,
    IReadOnlyList<MutationEntry>? BaseMutationScope,
    Func<bool>? ReadRemovalApproval = null,
    List<string>? ApprovedRemovals = null);

interface IRule
{
    string Name { get; }

    IEnumerable<Finding> Check(Inventory inventory);

    // Self-test fixture: inventories that differ from the clean one and the subjects this rule must report.
    IEnumerable<Case> Cases();
}

sealed record Case(string Name, Inventory Input, params string[] ExpectedSubjects);

// The gap definition shared by INV-4, INV-5, INV-6 and the summary line.
static class Gaps
{
    public const string Benchmark = "benchmark";
    public const string Load = "load";

    public static List<Entry> Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.EnumerateArray()
            .Select(e => new Entry(
                e.GetProperty("package").GetString() ?? "",
                e.GetProperty("rule").GetString() ?? "",
                e.TryGetProperty("issue", out var issue) && issue.ValueKind == JsonValueKind.Number ? issue.GetInt32() : 0))
            .ToList();
    }

    // A Not Implemented file closes a gap only for its own test project, and only for a package
    // whose src/<Package>/ path is written in its "Related Files" section (wildcards close nothing).
    public static bool IsJustified(Inventory inventory, string package, string kind)
    {
        var folder = kind == Benchmark ? "tests/Encina.BenchmarkTests/" : "tests/Encina.LoadTests/";
        return inventory.Justifications.Any(file =>
            file.Key.StartsWith(folder, StringComparison.Ordinal)
            && IsJustifiedText(StripFencedBlocks(file.Value), package));
    }

    static bool IsJustifiedText(string text, string package) =>
        Regex.IsMatch(text, @"^##\s*Status:\s*Not Implemented\b", RegexOptions.Multiline)
        && Regex.Match(text, @"^##\s*Related Files\s*$(?<body>.*?)(?=^##\s|\z)", RegexOptions.Multiline | RegexOptions.Singleline)
            .Groups["body"].Value.Contains($"src/{package}/", StringComparison.Ordinal);

    // Removes fenced code blocks (``` or ~~~, length >= 3, indented up to 3 spaces; the closing fence is the same
    // character, at least as long, with nothing after it; an unclosed fence runs to the end) so that headings and
    // paths in an example are never read as the real sections.
    static string StripFencedBlocks(string text)
    {
        var kept = new List<string>();
        char fenceChar = '\0';
        var fenceLength = 0;
        foreach (var line in text.Split('\n'))
        {
            var fence = Regex.Match(line.TrimEnd('\r'), @"^ {0,3}(?<run>`{3,}|~{3,})(?<rest>.*)$");
            if (fenceLength == 0)
            {
                if (fence.Success && !(fence.Groups["run"].Value[0] == '`' && fence.Groups["rest"].Value.Contains('`')))
                {
                    fenceChar = fence.Groups["run"].Value[0];
                    fenceLength = fence.Groups["run"].Length;
                }
                else
                {
                    kept.Add(line);
                }
            }
            else if (fence.Success && fence.Groups["run"].Value[0] == fenceChar
                && fence.Groups["run"].Length >= fenceLength && string.IsNullOrWhiteSpace(fence.Groups["rest"].Value))
            {
                fenceLength = 0;
            }
        }

        return string.Join('\n', kept);
    }

    public static bool IsGap(Inventory inventory, ScanPackage package, string kind) =>
        !package.NotApplicable
        && !(kind == Benchmark ? package.HasBenchmarks : package.HasLoadTests)
        && !IsJustified(inventory, package.Name, kind);

    public static IEnumerable<(string Package, string Kind)> All(Inventory inventory) =>
        from name in inventory.Projects.Order(StringComparer.Ordinal)
        where inventory.Scan.ContainsKey(name)
        from kind in new[] { Benchmark, Load }
        where IsGap(inventory, inventory.Scan[name], kind)
        select (name, kind);
}

sealed class ManifestRule : IRule
{
    public string Name => "INV-1";

    public IEnumerable<Finding> Check(Inventory inventory) =>
        from project in inventory.Projects.Order(StringComparer.Ordinal)
        where !inventory.Manifests.Contains(project)
        select new Finding(Name, project, $"no .github/coverage-manifest/{project}.json; generate it with generate-coverage-manifest.cs.");

    public IEnumerable<Case> Cases()
    {
        yield return new("a project without a manifest", SelfTest.Clean() with { Manifests = SelfTest.Set("defaults") }, "Encina.A");
    }
}

sealed class OrphanManifestRule : IRule
{
    public string Name => "INV-2";

    public IEnumerable<Finding> Check(Inventory inventory) =>
        from manifest in inventory.Manifests.Order(StringComparer.Ordinal)
        where manifest != "defaults" && !inventory.Projects.Contains(manifest)
        select new Finding(Name, manifest, $"the manifest has no src/**/{manifest}.csproj; delete or rename it.");

    public IEnumerable<Case> Cases()
    {
        yield return new("a manifest without a project (defaults.json exempt)",
            SelfTest.Clean() with { Manifests = SelfTest.Set("defaults", "Encina.A", "Encina.Gone") }, "Encina.Gone");
    }
}

sealed class ProjectlessDirectoryRule : IRule
{
    public string Name => "INV-3";

    public IEnumerable<Finding> Check(Inventory inventory) =>
        from folder in inventory.TrackedSourceFiles.Select(f => f.Split('/')).Where(s => s.Length > 2).GroupBy(s => s[1], StringComparer.Ordinal)
        where folder.Any(s => s[^1].EndsWith(".cs", StringComparison.Ordinal))
            && !folder.Any(s => s.Length == 3 && s[2].EndsWith(".csproj", StringComparison.Ordinal))
        select new Finding(Name, $"src/{folder.Key}", "tracked .cs files and no .csproj; add the project or remove the files.");

    public IEnumerable<Case> Cases()
    {
        yield return new("a tracked folder with .cs files and no project",
            SelfTest.Clean() with { TrackedSourceFiles = ["src/Encina.A/Encina.A.csproj", "src/Encina.A/A.cs", "src/Encina.Loose/Sub/B.cs"] },
            "src/Encina.Loose");
        yield return new("a tracked folder without .cs files is not reported",
            SelfTest.Clean() with { TrackedSourceFiles = ["src/Encina.Docs/README.md"] });
    }
}

abstract class PresenceRule(string name, string kind, string what) : IRule
{
    public string Name => name;

    public IEnumerable<Finding> Check(Inventory inventory)
    {
        foreach (var project in inventory.Projects.Order(StringComparer.Ordinal))
        {
            if (!inventory.Scan.TryGetValue(project, out var package))
            {
                yield return new(Name, project, "missing from the perf-coverage-scan output (a project directly under src/<Package>/ is expected).");
            }
            else if (Gaps.IsGap(inventory, package, kind) && !inventory.Baseline.Any(e => e.Package == project && e.Rule == kind))
            {
                var folder = kind == Gaps.Benchmark ? "tests/Encina.BenchmarkTests" : "tests/Encina.LoadTests";
                yield return new(Name, project, $"no {what} and no justification; add one, or a 'Status: Not Implemented' file under {folder} naming src/{project}/ in 'Related Files'.");
            }
        }
    }

    public IEnumerable<Case> Cases()
    {
        var gap = SelfTest.Clean() with { Scan = SelfTest.Package("Encina.A", hasBenchmarks: kind != Gaps.Benchmark, hasLoadTests: kind != Gaps.Load) };
        var folder = kind == Gaps.Benchmark ? "tests/Encina.BenchmarkTests/A.md" : "tests/Encina.LoadTests/A.md";
        var otherFolder = kind == Gaps.Benchmark ? "tests/Encina.LoadTests/A.md" : "tests/Encina.BenchmarkTests/A.md";

        yield return new($"a {kind} gap that is not in the baseline", gap, "Encina.A");
        yield return new($"a {kind} gap in the baseline", gap with { Baseline = [new("Encina.A", kind, 1)] });
        yield return new($"a {kind} justification closes the gap", gap with { Justifications = SelfTest.Justification(folder, "`src/Encina.A/`") });
        yield return new("a justification of the other test project closes nothing", gap with { Justifications = SelfTest.Justification(otherFolder, "`src/Encina.A/`") }, "Encina.A");
        yield return new("a status with a suffix and CRLF line endings still counts",
            gap with { Justifications = new Dictionary<string, string> { [folder] = "## Status: Not Implemented (Pending)\r\n\r\n## Related Files\r\n\r\n- `src/Encina.A/`\r\n" } });
        yield return new("a wildcard path closes nothing",gap with { Justifications = SelfTest.Justification(folder, "`src/Encina.*/A/`") }, "Encina.A");
        yield return new("a package with a longer name is another package", gap with { Justifications = SelfTest.Justification(folder, "`src/Encina.A.Extra/`") }, "Encina.A");
        yield return new("a path outside Related Files closes nothing",
            gap with { Justifications = SelfTest.Justification(folder, "none\n\n## Notes\n`src/Encina.A/`") }, "Encina.A");
        var real = "\n## Status: Not Implemented\n\n## Related Files\n\n- `src/Encina.A/`\n";
        var example = "# T\n\n```markdown\n## Status: Not Implemented\n\n## Related Files\n\n- `src/Encina.A/`\n```\n";
        yield return new("a fenced example naming the package closes nothing",
            gap with { Justifications = new Dictionary<string, string> { [folder] = example } }, "Encina.A");
        yield return new("a fenced example before the real section does not hide it",
            gap with { Justifications = new Dictionary<string, string> { [folder] = example.Replace("src/Encina.A/", "src/Encina.B/") + real } });
        yield return new("a fenced example before the real section closes no other package",
            gap with { Justifications = new Dictionary<string, string> { [folder] = example + real.Replace("src/Encina.A/", "src/Encina.B/") } }, "Encina.A");
        yield return new("a tilde fence indented three spaces hides its content",
            gap with { Justifications = new Dictionary<string, string> { [folder] = "   ~~~\n## Status: Not Implemented\n## Related Files\n`src/Encina.A/`\n   ~~~\n" } }, "Encina.A");
        yield return new("a shorter fence inside a longer one does not end it",
            gap with { Justifications = new Dictionary<string, string> { [folder] = "````\n```\n## Status: Not Implemented\n## Related Files\n`src/Encina.A/`\n```\n````\n" } }, "Encina.A");
        yield return new("a four-space indent is not a fence",
            gap with { Justifications = new Dictionary<string, string> { [folder] = "    ```\n" + real } });
        yield return new("a tilde line does not close a backtick fence",
            gap with { Justifications = new Dictionary<string, string> { [folder] = "```\n~~~\n" + real + "```\n" } }, "Encina.A");
        yield return new("a closer with trailing text does not close the fence",
            gap with { Justifications = new Dictionary<string, string> { [folder] = "```\n``` x\n" + real + "```\n" } }, "Encina.A");
        yield return new("a longer closer closes the fence, CRLF included",
            gap with { Justifications = new Dictionary<string, string> { [folder] = ("```\n## Related Files\n`src/Encina.B/`\n`````\n" + real).Replace("\n", "\r\n") } });
        yield return new("an unclosed fence hides the rest of the file",
            gap with { Justifications = new Dictionary<string, string> { [folder] = "```\n" + real } }, "Encina.A");
        yield return new("a fence after the real section does not close the section early",
            gap with { Justifications = new Dictionary<string, string> { [folder] = "## Status: Not Implemented\n\n## Related Files\n\n```\n## Example\n```\n- `src/Encina.A/`\n" } });
        yield return new("an N/A package has no gap", gap with { Scan = SelfTest.Package("Encina.A", notApplicable: true) });
        yield return new("a project the scan does not list", SelfTest.Clean() with { Scan = new Dictionary<string, ScanPackage>() }, "Encina.A");
    }
}

sealed class BenchmarkRule() : PresenceRule("INV-4", Gaps.Benchmark, "benchmark");

sealed class LoadTestRule() : PresenceRule("INV-5", Gaps.Load, "load test");

sealed class BaselineRule : IRule
{
    public string Name => "INV-6";

    public IEnumerable<Finding> Check(Inventory inventory)
    {
        var seen = new HashSet<(string, string)>();
        foreach (var entry in inventory.Baseline)
        {
            var subject = $"{entry.Package} ({entry.Rule})";
            if (entry.Rule is not (Gaps.Benchmark or Gaps.Load))
                yield return new(Name, subject, "the rule must be 'benchmark' or 'load'.");
            else if (!seen.Add((entry.Package, entry.Rule)))
                yield return new(Name, subject, "listed twice.");
            else if (!inventory.Projects.Contains(entry.Package))
                yield return new(Name, subject, "no such package; remove the entry.");
            else if (inventory.Scan.TryGetValue(entry.Package, out var package) && !Gaps.IsGap(inventory, package, entry.Rule))
                yield return new(Name, subject, "the gap is resolved (or the package is N/A); remove the entry.");

            if (entry.Issue <= 0)
                yield return new(Name, subject, "no issue number; every entry links the issue that will close it.");

            if (inventory.BaseBaseline is { } before && !before.Any(e => e.Package == entry.Package && e.Rule == entry.Rule))
                yield return new(Name, subject, "added to the baseline; it can only shrink. Add the test or the justification instead.");
        }
    }

    public IEnumerable<Case> Cases()
    {
        var gap = SelfTest.Clean() with { Scan = SelfTest.Package("Encina.A", hasBenchmarks: false), Baseline = [new("Encina.A", Gaps.Benchmark, 1)] };

        yield return new("a live entry with an issue", gap);
        yield return new("an entry whose gap was closed by a benchmark", gap with { Scan = SelfTest.Package("Encina.A") }, "Encina.A (benchmark)");
        yield return new("an entry whose gap was closed by a justification",
            gap with { Justifications = SelfTest.Justification("tests/Encina.BenchmarkTests/A.md", "`src/Encina.A/`") }, "Encina.A (benchmark)");
        yield return new("an entry with issue 0", gap with { Baseline = [new("Encina.A", Gaps.Benchmark, 0)] }, "Encina.A (benchmark)");
        yield return new("an entry for a package that does not exist",
            gap with { Baseline = [new("Encina.Gone", Gaps.Load, 1)] }, "Encina.Gone (load)");
        yield return new("an entry listed twice", gap with { Baseline = [.. gap.Baseline, .. gap.Baseline] }, "Encina.A (benchmark)");
        yield return new("an unknown rule", gap with { Baseline = [new("Encina.A", "mutation", 1)] }, "Encina.A (mutation)");
        yield return new("an entry added to the base baseline", gap with { BaseBaseline = [] }, "Encina.A (benchmark)");
        yield return new("an entry already in the base baseline", gap with { BaseBaseline = gap.Baseline });
    }
}

// INV-7: every package has a recorded mutation-scope decision (ADR-056). It checks that a decision exists,
// not that a required package is wired into Stryker (#2829). The deferred entries are a shrink-only baseline.
sealed class MutationScopeRule : IRule
{
    public const string Required = "required";
    public const string Excluded = "excluded";
    public const string Deferred = "deferred";
    public const string ApprovalLabel = "target-change-approved";

    public string Name => "INV-7";

    public static List<MutationEntry> Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.EnumerateArray()
            .Select(e => new MutationEntry(
                e.GetProperty("package").GetString() ?? "",
                e.GetProperty("decision").GetString() ?? "",
                e.TryGetProperty("reason", out var reason) && reason.ValueKind == JsonValueKind.String ? reason.GetString() ?? "" : "",
                e.TryGetProperty("issue", out var issue) && issue.ValueKind == JsonValueKind.Number ? issue.GetInt32() : 0))
            .ToList();
    }

    public IEnumerable<Finding> Check(Inventory inventory)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in inventory.MutationScope)
        {
            if (!seen.Add(entry.Package))
            {
                yield return new(Name, entry.Package, "listed twice.");
                continue;
            }

            if (!inventory.Projects.Contains(entry.Package))
                yield return new(Name, entry.Package, "no such package; remove the entry.");

            if (entry.Decision is not (Required or Excluded or Deferred))
                yield return new(Name, entry.Package, "the decision must be 'required', 'excluded' or 'deferred'.");
            else if (entry.Decision is Required or Excluded && string.IsNullOrWhiteSpace(entry.Reason))
                yield return new(Name, entry.Package, $"a '{entry.Decision}' decision needs its reason (ADR-056).");
            else if (entry.Decision == Deferred && entry.Issue <= 0)
                yield return new(Name, entry.Package, "a 'deferred' decision needs the issue that will decide it.");

            if (entry.Decision == Deferred && inventory.BaseMutationScope is { } before
                && !before.Any(e => e.Package == entry.Package && e.Decision == Deferred))
                yield return new(Name, entry.Package, "deferred entry added; the deferred list can only shrink. Decide the package scope (required or excluded, with its reason) in this pull request.");
        }

        foreach (var project in inventory.Projects.Order(StringComparer.Ordinal))
        {
            if (!seen.Contains(project))
                yield return new(Name, project, "no mutation-scope decision; add an entry to .github/inventory/mutation-scope.json (required or excluded with a reason, or deferred with an issue).");
        }

        // ADR-056: the list only grows. A package deleted from src/ may leave it; any other removal needs the maintainer.
        // The label is read lazily, only when a removal exists: an unreadable label then fails closed, and no removal never calls gh.
        var removals = inventory.BaseMutationScope is { } baseEntries
            ? baseEntries.Where(e => e.Decision == Required).Select(e => e.Package).Distinct(StringComparer.Ordinal)
                .Where(p => inventory.Projects.Contains(p) && !inventory.MutationScope.Any(e => e.Package == p && e.Decision == Required)).ToList()
            : [];
        if (removals.Count == 0) yield break;

        string? unreadable = null;
        var approved = false;
        try { approved = inventory.ReadRemovalApproval?.Invoke() ?? false; }
        catch (Exception ex) when (ReadErrors.IsReadError(ex)) { unreadable = ex.GetType().Name; }

        if (approved)
        {
            // Only a change to 'excluded' is approved; a deferred or deleted entry fails through its own finding and is no approval.
            inventory.ApprovedRemovals?.AddRange(removals.Where(p => inventory.MutationScope.Any(e => e.Package == p && e.Decision == Excluded)));
            yield break;
        }

        foreach (var removed in removals)
            yield return new(Name, removed, unreadable is not null
                ? $"'{removed}' was required in the base and is no longer, and the label {ApprovalLabel} could not be read ({unreadable}); failing closed. Re-run the job to read it again (a removal needs the maintainer's reviewed approval, ADR-056)."
                : $"'{removed}' was required in the base and is no longer; a removal from the mutation scope needs the maintainer's reviewed approval: the maintainer sets the label {ApprovalLabel}, then re-run the job (ADR-056). The label approves only a change to 'excluded'; a 'deferred' entry or a deleted entry still fails.");
    }

    public IEnumerable<Case> Cases()
    {
        var decided = SelfTest.Clean();
        static MutationEntry[] Scope(MutationEntry entry) => [entry];

        yield return new("a required package with a reason", decided with { MutationScope = Scope(new("Encina.A", Required, "mutated today", 0)) });
        yield return new("an excluded package with a reason", decided with { MutationScope = Scope(new("Encina.A", Excluded, "no logic", 0)) });
        yield return new("a deferred package with an issue", decided);
        yield return new("a package without a decision", decided with { MutationScope = [] }, "Encina.A");
        yield return new("an entry for a package that does not exist",
            decided with { MutationScope = [.. decided.MutationScope, new("Encina.Gone", Deferred, "", 1)] }, "Encina.Gone");
        yield return new("an entry listed twice", decided with { MutationScope = [.. decided.MutationScope, .. decided.MutationScope] }, "Encina.A");
        yield return new("an unknown decision", decided with { MutationScope = Scope(new("Encina.A", "maybe", "x", 1)) }, "Encina.A");
        yield return new("a required entry without a reason", decided with { MutationScope = Scope(new("Encina.A", Required, " ", 0)) }, "Encina.A");
        yield return new("an excluded entry without a reason", decided with { MutationScope = Scope(new("Encina.A", Excluded, "", 0)) }, "Encina.A");
        yield return new("a deferred entry without an issue", decided with { MutationScope = Scope(new("Encina.A", Deferred, "", 0)) }, "Encina.A");
        yield return new("a deferred entry added to the base", decided with { BaseMutationScope = [] }, "Encina.A");
        yield return new("a deferred entry already in the base", decided with { BaseMutationScope = decided.MutationScope });
        yield return new("a required entry added to the base is allowed",
            decided with { MutationScope = Scope(new("Encina.A", Required, "mutated today", 0)), BaseMutationScope = [] });
        yield return new("a deferred entry that was required in the base is a new deferral",
            decided with { BaseMutationScope = Scope(new("Encina.A", Required, "x", 0)) }, "Encina.A", "Encina.A");

        var required = Scope(new("Encina.A", Required, "mutated today", 0));
        yield return new("a required entry still required in the base", decided with { MutationScope = required, BaseMutationScope = required });
        yield return new("a required entry changed to excluded",
            decided with { MutationScope = Scope(new("Encina.A", Excluded, "no logic", 0)), BaseMutationScope = required }, "Encina.A");
        yield return new("a required entry removed while its project exists", decided with { MutationScope = [], BaseMutationScope = required }, "Encina.A", "Encina.A");
        yield return new("a required entry changed to excluded with the approval label",
            decided with { MutationScope = Scope(new("Encina.A", Excluded, "no logic", 0)), BaseMutationScope = required, ReadRemovalApproval = () => true });
        yield return new("a removal with the label absent",
            decided with { MutationScope = Scope(new("Encina.A", Excluded, "no logic", 0)), BaseMutationScope = required, ReadRemovalApproval = () => false }, "Encina.A");
        yield return new("a removal whose label cannot be read fails closed",
            decided with { MutationScope = Scope(new("Encina.A", Excluded, "no logic", 0)), BaseMutationScope = required, ReadRemovalApproval = () => throw new InvalidOperationException("gh failed") }, "Encina.A");
        yield return new("a required entry changed to deferred with the approval label present still fails",
            decided with { BaseMutationScope = required, ReadRemovalApproval = () => true }, "Encina.A");
        yield return new("a required entry deleted with the approval label present still fails",
            decided with { MutationScope = [], BaseMutationScope = required, ReadRemovalApproval = () => true }, "Encina.A");
        yield return new("a removal without --pr is not approved",
            decided with { MutationScope = Scope(new("Encina.A", Excluded, "no logic", 0)), BaseMutationScope = required, ReadRemovalApproval = null }, "Encina.A");
        yield return new("a required entry of a project deleted from src may leave",
            decided with { Projects = SelfTest.Set(), MutationScope = [], BaseMutationScope = required });
    }
}

// The failures of reading an input file that end in a clean ERROR line (exit 1) instead of a stack trace.
static class ReadErrors
{
    public static bool IsReadError(Exception ex) =>
        ex is IOException or JsonException or InvalidOperationException or KeyNotFoundException or FormatException or System.ComponentModel.Win32Exception;
}

// --pr must be a positive integer: it reaches `gh pr view` as an argument.
static class PrNumber
{
    public static bool TryParse(string text, out int number)
    {
        return int.TryParse(text, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out number) && number > 0;
    }
}

static class SelfTest
{
    // Parse failures of a malformed number must be read errors, for both data files.
    static int ParseCases()
    {
        var failures = 0;
        foreach (var (name, parse) in new (string, Action)[]
        {
            ("known-gaps.json with a fractional issue is a read error", () => Gaps.Parse("""[{"package":"A","rule":"load","issue":5510.5}]""")),
            ("mutation-scope.json with a fractional issue is a read error", () => MutationScopeRule.Parse("""[{"package":"A","decision":"deferred","issue":5510.5}]""")),
        })
        {
            var ok = false;
            try { parse(); }
            catch (Exception ex) { ok = ReadErrors.IsReadError(ex); }
            if (!ok) failures++;
            Console.WriteLine($"{(ok ? "PASS" : "FAIL")}: parse {name}");
        }

        return failures;
    }

    public static HashSet<string> Set(params string[] items) => new(items, StringComparer.Ordinal);

    public static Dictionary<string, ScanPackage> Package(string name, bool notApplicable = false, bool hasBenchmarks = true, bool hasLoadTests = true) =>
        new() { [name] = new(name, notApplicable, hasBenchmarks, hasLoadTests) };

    public static Dictionary<string, string> Justification(string path, string relatedFiles) =>
        new() { [path] = $"# Test\n\n## Status: Not Implemented\n\n## Related Files\n\n- {relatedFiles}\n\n## Date: 2026-01-01\n" };

    public static Inventory Clean() => new(
        Set("Encina.A"), Set("defaults", "Encina.A"), ["src/Encina.A/Encina.A.csproj", "src/Encina.A/A.cs"],
        new Dictionary<string, string>(), Package("Encina.A"), [], null,
        [new("Encina.A", MutationScopeRule.Deferred, "", 1)], null);

    // Cases the subject comparison of Run cannot express: what the rule records or reads on the side.
    static (int Total, int Failures) SideEffectCases()
    {
        var required = new MutationEntry[] { new("Encina.A", MutationScopeRule.Required, "mutated today", 0) };
        var excluded = new MutationEntry[] { new("Encina.A", MutationScopeRule.Excluded, "no logic", 0) };
        var rule = new MutationScopeRule();
        var results = new List<(string Name, bool Ok)>();

        var sink = new List<string>();
        var approved = rule.Check(Clean() with { MutationScope = excluded, BaseMutationScope = required, ReadRemovalApproval = () => true, ApprovedRemovals = sink }).ToList();
        results.Add(("an approved removal is recorded for the console and the summary", approved.Count == 0 && sink.SequenceEqual(["Encina.A"])));

        sink = [];
        var refused = rule.Check(Clean() with { MutationScope = excluded, BaseMutationScope = required, ReadRemovalApproval = () => false, ApprovedRemovals = sink }).ToList();
        results.Add(("a refused removal is not recorded as approved", refused.Count == 1 && sink.Count == 0));

        var deferredSink = new List<string>();
        var deferredFindings = rule.Check(Clean() with { BaseMutationScope = required, ReadRemovalApproval = () => true, ApprovedRemovals = deferredSink }).Count();
        var deletedSink = new List<string>();
        var deletedFindings = rule.Check(Clean() with { MutationScope = [], BaseMutationScope = required, ReadRemovalApproval = () => true, ApprovedRemovals = deletedSink }).Count();
        results.Add(("a deferred or deleted entry is never recorded as approved, even with the label",
            deferredSink.Count == 0 && deletedSink.Count == 0 && deferredFindings == 1 && deletedFindings == 1));

        var calls = 0;
        var untouched = rule.Check(Clean() with { MutationScope = required, BaseMutationScope = required, ReadRemovalApproval = () => { calls++; return true; } }).ToList();
        results.Add(("no removal never reads the label", untouched.Count == 0 && calls == 0));

        calls = 0;
        var removed = rule.Check(Clean() with { MutationScope = excluded, BaseMutationScope = required, ReadRemovalApproval = () => { calls++; return false; } }).ToList();
        results.Add(("a removal reads the label once", removed.Count == 1 && calls == 1
            && removed[0].Message.Contains("re-run", StringComparison.OrdinalIgnoreCase)));

        var unreadable = rule.Check(Clean() with { MutationScope = excluded, BaseMutationScope = required, ReadRemovalApproval = () => throw new InvalidOperationException("secret-detail") }).ToList();
        results.Add(("an unreadable label names the exception type, never its message, and says to re-run the job",
            unreadable.Count == 1 && unreadable[0].Message.Contains(nameof(InvalidOperationException), StringComparison.Ordinal)
            && !unreadable[0].Message.Contains("secret-detail", StringComparison.Ordinal)
            && unreadable[0].Message.Contains("re-run", StringComparison.OrdinalIgnoreCase)));

        foreach (var (text, valid) in new (string, bool)[] { ("5821", true), ("1", true), ("0", false), ("-3", false), ("abc", false), ("12 3", false), ("", false), ("1.5", false) })
            results.Add(($"--pr '{text}' is {(valid ? "accepted" : "rejected")}", PrNumber.TryParse(text, out _) == valid));

        return (results.Count, Report(results));
    }

    static int Report(List<(string Name, bool Ok)> results)
    {
        foreach (var (name, ok) in results) Console.WriteLine($"{(ok ? "PASS" : "FAIL")}: INV-7 {name}");
        return results.Count(r => !r.Ok);
    }

    public static int Run(IEnumerable<IRule> rules)
    {
        var total = 2;
        var failures = ParseCases();
        var (sideTotal, sideFailures) = SideEffectCases();
        total += sideTotal;
        failures += sideFailures;
        foreach (var rule in rules)
        {
            var cases = rule.Cases().ToList();

            // A rule that reports nothing on the clean inventory and has no failing fixture proves nothing.
            if (!cases.Any(c => c.ExpectedSubjects.Length > 0)) failures++;

            foreach (var c in cases.Prepend(new Case("the clean inventory", Clean())))
            {
                total++;
                var actual = rule.Check(c.Input).Select(f => f.Subject).ToList();
                var ok = actual.SequenceEqual(c.ExpectedSubjects);
                if (!ok) failures++;
                Console.WriteLine($"{(ok ? "PASS" : "FAIL")}: {rule.Name} {c.Name}{(ok ? "" : $" (reported: {string.Join(", ", actual)})")}");
            }
        }

        Console.WriteLine(failures == 0 ? $"Self-test passed: {total} cases." : $"Self-test failed: {failures} of {total} cases.");
        return failures == 0 ? 0 : 1;
    }
}

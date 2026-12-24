// perf-check-results.cs - Fail a benchmark class job whose report has no usable result (#1761).
//
// BenchmarkDotNet exits 0 when its generated project fails to build (timeout) or a benchmark body
// throws, and it still writes a report whose benchmarks have "Statistics": null. The job then ends
// green and the aggregate counts the empty report as a fresh module. This checker turns that job red.
//
// Usage:
//   dotnet run .github/scripts/perf-check-results.cs -- \
//     --input artifacts/performance/<Module> --label <Module>.<Class> [--require-report]
//   dotnet run .github/scripts/perf-check-results.cs -- --self-test [--fixtures <dir>]
//
// Rules (every *-report-full*.json under --input is read):
//   - a report with an empty or missing "Benchmarks" array fails;
//   - a report with any benchmark whose "Statistics" is null (an NA method) fails;
//   - an unreadable report fails;
//   - with --require-report, no report at all fails (a narrowed dispatch filter can legitimately match
//     nothing in a class, so the workflow passes the flag only for the default filter).
//
// Exit codes: 0 = every report is usable, 1 = at least one problem, 2 = bad arguments.
// Output: one stderr line per problem and a GitHub "::error title=Benchmark produced no results::"
// annotation naming the label. Only the label and counts are printed, never benchmark exception text.
#pragma warning disable CA1305

using System.Text.Json;
using System.Text.Json.Nodes;

string? input = null;
var label = "benchmark";
var requireReport = false;
var selfTest = false;
var fixtures = ".github/scripts/fixtures/perf-check-results";

for (int i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--input" when i + 1 < args.Length: input = args[++i]; break;
        case "--label" when i + 1 < args.Length: label = args[++i]; break;
        case "--fixtures" when i + 1 < args.Length: fixtures = args[++i]; break;
        case "--require-report": requireReport = true; break;
        case "--self-test": selfTest = true; break;
        default:
            Console.Error.WriteLine($"Unknown or incomplete argument: {args[i]}");
            return 2;
    }
}

if (selfTest)
{
    return RunSelfTest(fixtures);
}

if (string.IsNullOrWhiteSpace(input))
{
    Console.Error.WriteLine("--input <dir> is required.");
    return 2;
}

var problems = CheckResults(input, requireReport);
foreach (var problem in problems)
{
    Console.Error.WriteLine($"{label}: {problem}");
    Console.WriteLine($"::error title=Benchmark produced no results::{label}: {problem}");
}

if (problems.Count == 0)
{
    Console.WriteLine($"{label}: every benchmark report has measurements.");
}

return problems.Count == 0 ? 0 : 1;

// Returns one message per problem; an empty list means the results are usable.
static List<string> CheckResults(string input, bool requireReport)
{
    var problems = new List<string>();
    var reports = Directory.Exists(input)
        ? Directory.GetFiles(input, "*-report-full*.json", SearchOption.AllDirectories)
        : [];

    if (reports.Length == 0)
    {
        if (requireReport)
        {
            problems.Add("no *-report-full*.json report was written (the build or the host failed before export).");
        }

        return problems;
    }

    foreach (var report in reports)
    {
        var name = Path.GetFileName(report);
        JsonArray? benchmarks;
        int na;
        try
        {
            benchmarks = (JsonNode.Parse(File.ReadAllText(report)) as JsonObject)?["Benchmarks"] as JsonArray;
            na = benchmarks?.Count(b => (b as JsonObject)?["Statistics"] is null) ?? 0;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            // Only the file name is reported, never the exception text.
            problems.Add($"report {name} is unreadable or malformed.");
            continue;
        }

        if (benchmarks is null || benchmarks.Count == 0)
        {
            problems.Add($"report {name} has no benchmarks.");
            continue;
        }

        if (na > 0)
        {
            problems.Add($"report {name} has {na} of {benchmarks.Count} benchmark methods with no result (NA).");
        }
    }

    return problems;
}

static int RunSelfTest(string fixtures)
{
    var failures = 0;

    void Expect(string name, string folder, bool requireReport, bool expectFail, string? expectText = null)
    {
        var dir = Path.Combine(fixtures, folder);
        var problems = CheckResults(dir, requireReport);
        var ok = (problems.Count > 0) == expectFail
            && (expectText is null || problems.Any(p => p.Contains(expectText, StringComparison.Ordinal)));
        Console.WriteLine($"{(ok ? "PASS" : "FAIL")}: {name}");
        if (!ok)
        {
            failures++;
            Console.WriteLine($"  expected fail={expectFail}, problems=[{string.Join(" | ", problems)}]");
        }
    }

    Expect("build-failure report (Statistics null) fails", "build-failure/AspNetCore", false, true, "1 of 1");
    Expect("build-failure report fails with --require-report", "build-failure/AspNetCore", true, true);
    Expect("ok report passes", "ok/Refit", false, false);
    Expect("ok report passes with --require-report", "ok/Refit", true, false);
    Expect("partial report (1 of 2 NA) fails", "partial/Refit", false, true, "1 of 2");
    Expect("empty Benchmarks array fails", "empty-array/Module", false, true, "no benchmarks");
    Expect("a benchmark entry that is not an object fails", "malformed/Module", false, true, "1 of 1");
    Expect("missing report without --require-report passes", "missing-report/Module", false, false);
    Expect("missing report with --require-report fails", "missing-report/Module", true, true, "no *-report-full*.json");
    Expect("missing input directory with --require-report fails", "does-not-exist", true, true);
    Expect("missing input directory without --require-report passes", "does-not-exist", false, false);

    // Real run over every fixture case at once: any bad report in the tree fails the whole input.
    Expect("a tree with one good and one bad report fails", ".", false, true);

    Console.WriteLine(failures == 0 ? "Self-test passed." : $"Self-test FAILED: {failures} case(s).");
    return failures == 0 ? 0 : 1;
}

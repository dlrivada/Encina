// coverage-recalculate.cs — Recalculates historical coverage from raw Cobertura XML artifacts
// Downloads raw artifacts from GitHub Actions and re-runs coverage-report.cs with current formula.
//
// Usage: dotnet run .github/scripts/coverage-recalculate.cs -- [--runs <N|all>] [--history <path>]
//        dotnet run .github/scripts/coverage-recalculate.cs -- --self-test
//
// Prerequisites:
//   - GitHub CLI (gh) installed and authenticated
//   - .NET 10+ (C# 14 file-based app)
//
// This script:
//   1. Reads history.json to find runs with runId
//   2. Downloads coverage-raw-{runId} artifacts via gh CLI
//   3. Refuses a download that lacks the data of a test-results-* artifact the run lists
//   4. Re-runs coverage-report.cs on each set of XMLs
//   5. Updates history.json with recalculated values
//
// Exit code: 1 on a bad argument, when history.json or coverage-report.cs is missing, or when any run failed
// (the failed entries are left as published, the others are still written); 0 otherwise.
#pragma warning disable CA1305, CA1310, CA1852

using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;

// What coverage-report.cs prints for a Cobertura file it cannot parse; the self-test checks that it still does.
const string ParseErrorMarker = "ERROR parsing ";

Environment.ExitCode = args.Contains("--self-test")
    ? RunSelfTest()
    : Recalculate(args, RunProcess, Directory.GetCurrentDirectory(), Path.Combine(Path.GetTempPath(), "encina-recalc"));
return;

// Applies the "overall" section of a regenerated summary to one published history entry, writing the fields
// BuildEntry of coverage-history.cs writes (coverage, obligations, met, perFlag). A value the summary lacks
// is never written as 0: the combined fields keep the published value, and a regenerated flag omits it.
// When the summary lacks a published flag, that flag is kept and so are the published combined fields, which
// include its data: totals over the other flags would not be comparable. An entry published without perFlag
// does not say which flags its combined fields include, so it is left untouched unless the summary has all
// five. Keys not named here are not touched.
// Returns the published coverage as text (it can be an integer or a fraction) and the flags the summary
// lacks, or null when the summary measured nothing, in which case the entry is not touched.
static (string Before, List<string> Kept)? UpdateEntry(JsonObject entry, JsonNode overall)
{
    if (overall["obligations"]?.GetValue<int>() == 0) return null;

    var before = entry["coverage"]?.ToJsonString() ?? "?";
    var regenerated = overall["perFlag"] as JsonObject ?? new JsonObject();
    var publishedPerFlag = entry["perFlag"] is JsonObject { Count: > 0 } published ? published : null;
    var perFlag = publishedPerFlag?.DeepClone() as JsonObject ?? new JsonObject();
    IEnumerable<string> expected = publishedPerFlag is null
        ? ["unit", "guard", "contract", "property", "integration"]
        : perFlag.Select(p => p.Key);
    var kept = expected.Where(flag => !regenerated.ContainsKey(flag)).ToList();
    if (publishedPerFlag is null && kept.Count > 0) return (before, kept);

    if (kept.Count == 0)
    {
        if (overall["coverage"] is { } coverage) entry["coverage"] = (int)coverage.GetValue<double>();
        if (overall["obligations"] is { } obligations) entry["obligations"] = obligations.DeepClone();
        if (overall["met"] is { } met) entry["met"] = met.DeepClone();
    }

    foreach (var (flagName, flagNode) in regenerated)
    {
        if (flagNode is not JsonObject source) continue;
        var item = new JsonObject();
        if (source["coverage"] is { } flagCoverage) item["coverage"] = Math.Round(flagCoverage.GetValue<double>(), 2);
        if (source["covered"] is { } covered) item["covered"] = covered.DeepClone();
        if (source["total"] is { } total) item["total"] = total.DeepClone();
        // The published per-flag attainment is kept (#3797): the manifest targets of today are not the
        // targets of the recalculated run.
        if ((perFlag[flagName] as JsonObject)?["attainment"] is JsonObject attainment)
            item["attainment"] = attainment.DeepClone();
        perFlag[flagName] = item;
    }
    if (perFlag.Count > 0) entry["perFlag"] = perFlag;

    return (before, kept);
}

static int RunSelfTest()
{
    var failures = new List<string>();
    var passed = 0;
    void Check(bool condition, string name)
    {
        if (condition) passed++;
        else failures.Add(name);
    }

    // Runs UpdateEntry and reads the entry back as it would be stored in history.json. An exception is
    // reported as a failed check.
    (JsonObject? Stored, (string Before, List<string> Kept)? Result) Apply(string name, string published, string overall)
    {
        try
        {
            var entry = JsonNode.Parse(published)!.AsObject();
            var result = UpdateEntry(entry, JsonNode.Parse(overall)!);
            return (JsonNode.Parse(entry.ToJsonString())!.AsObject(), result);
        }
        catch (Exception ex)
        {
            failures.Add($"{name}: UpdateEntry threw {ex.GetType().Name}: {ex.Message}");
            return (null, null);
        }
    }

    const string attainment = """{ "pairs": 3, "met": 2, "lineWeighted": 0.97 }""";
    var published = $$"""
        { "timestamp": "t", "runId": 42, "coverage": 38, "obligations": 100, "met": 38, "lines": 50, "attainment": {{attainment}},
          "perFlag": { "unit": { "coverage": 60, "covered": 30, "total": 50, "attainment": {{attainment}} },
                       "guard": { "coverage": 29.5, "covered": 59, "total": 200, "attainment": {{attainment}} },
                       "property": 18.35 } }
        """;
    var summary = """
        { "coverage": 61.5, "obligations": 10, "met": 6, "lines": 5, "perFlag": {
            "unit": { "coverage": 70.123, "covered": 7, "total": 10 },
            "guard": { "coverage": 30, "covered": 3, "total": 10 },
            "property": { "coverage": 20, "covered": 2, "total": 10 } } }
        """;

    var (stored, result) = Apply("recalculation", published, summary);
    Check(stored?["coverage"]?.GetValue<int>() == 61, "coverage is rewritten as an integer");
    Check(stored?["obligations"]?.GetValue<int>() == 10 && stored["met"]?.GetValue<int>() == 6, "obligations and met are rewritten");
    Check(stored is not null && !stored.ContainsKey("covered") && !stored.ContainsKey("categories"), "no covered or categories keys are written");
    Check(stored?["lines"]?.GetValue<int>() == 50 && stored["runId"]?.GetValue<long>() == 42 && stored["attainment"]?["pairs"]?.GetValue<int>() == 3,
        "keys that BuildEntry does not recompute are left as published");
    var unit = stored?["perFlag"]?["unit"] as JsonObject;
    Check(unit?["coverage"]?.GetValue<double>() == 70.12 && unit["covered"]?.GetValue<int>() == 7 && unit["total"]?.GetValue<int>() == 10,
        "a regenerated flag is rewritten");
    Check(unit?["attainment"]?["lineWeighted"]?.GetValue<double>() == 0.97, "a regenerated flag keeps its published attainment");
    var property = stored?["perFlag"]?["property"] as JsonObject;
    Check(property?["covered"]?.GetValue<int>() == 2 && property["total"]?.GetValue<int>() == 10,
        "a regenerated flag with a bare published number becomes an object");
    Check(result is { Kept.Count: 0 }, "a complete run keeps no flag back");

    var (missing, missingResult) = Apply("run missing flags", published,
        """{ "coverage": 70, "obligations": 10, "met": 7, "perFlag": { "unit": { "coverage": 70, "covered": 7, "total": 10 } } }""");
    var guard = missing?["perFlag"]?["guard"] as JsonObject;
    Check(guard?["coverage"]?.GetValue<double>() == 29.5 && guard["covered"]?.GetValue<int>() == 59 && guard["total"]?.GetValue<int>() == 200
        && guard["attainment"]?["pairs"]?.GetValue<int>() == 3, "a flag missing from the run keeps its published data and attainment");
    Check(missing?["perFlag"]?["property"]?.GetValue<double>() == 18.35, "a missing flag with a bare published number keeps it");
    Check(missing?["coverage"]?.GetValue<int>() == 38 && missing["obligations"]?.GetValue<int>() == 100 && missing["met"]?.GetValue<int>() == 38,
        "a run missing a published flag keeps the published combined fields");
    Check(missing?["perFlag"]?["unit"]?["covered"]?.GetValue<int>() == 7, "the flags the run has are still rewritten");
    Check(missingResult is { } m && m.Kept.SequenceEqual(["guard", "property"]), "the flags kept as published are reported");

    const string everyFlag = """
        { "coverage": 61.5, "obligations": 10, "met": 6, "perFlag": { "unit": { "coverage": 70 }, "guard": { "coverage": 30 },
          "contract": { "coverage": 25 }, "property": { "coverage": 20 }, "integration": { "coverage": 40 } } }
        """;
    var (fractional, fractionalResult) = Apply("fractional published coverage", """{ "coverage": 39.36 }""", everyFlag);
    Check(fractional?["coverage"]?.GetValue<int>() == 61 && fractionalResult?.Before == "39.36",
        "an entry with a fractional published coverage is read and recalculated");

    var (noPerFlag, noPerFlagResult) = Apply("entry without perFlag", """{ "coverage": 38, "obligations": 100, "met": 38 }""", summary);
    Check(noPerFlag?["coverage"]?.GetValue<int>() == 38 && noPerFlag["met"]?.GetValue<int>() == 38 && !noPerFlag.ContainsKey("perFlag")
        && noPerFlagResult is { Kept.Count: > 0 },
        "an entry without perFlag is left as published when the run lacks a flag");
    var (emptyPerFlag, _) = Apply("entry with an empty perFlag", """{ "coverage": 38, "perFlag": {} }""", summary);
    Check(emptyPerFlag?["coverage"]?.GetValue<int>() == 38, "an empty perFlag counts as no perFlag");

    var (partial, _) = Apply("summary without values", published,
        """{ "perFlag": { "unit": { "coverage": 70 }, "guard": { }, "property": { } } }""");
    Check(partial?["coverage"]?.GetValue<int>() == 38 && partial["obligations"]?.GetValue<int>() == 100 && partial["met"]?.GetValue<int>() == 38,
        "values the summary lacks keep the published ones, not 0");
    var onlyCoverage = partial?["perFlag"]?["unit"] as JsonObject;
    Check(onlyCoverage is not null && !onlyCoverage.ContainsKey("covered") && !onlyCoverage.ContainsKey("total"),
        "per-flag fields the summary lacks are omitted, not written as 0");

    var (unmeasured, unmeasuredResult) = Apply("nothing measured", published, """{ "coverage": 0, "obligations": 0, "met": 0, "perFlag": {} }""");
    Check(unmeasuredResult is null && unmeasured?["coverage"]?.GetValue<int>() == 38 && unmeasured["met"]?.GetValue<int>() == 38,
        "a summary that measured nothing leaves the entry untouched");

    var (bare, _) = Apply("entry without values", """{ "timestamp": "t" }""", """{ }""");
    Check(bare is not null && bare.Count == 1, "an empty summary adds no key to the entry");

    SelfTestFlow(Check);

    var report = FindUpwards(Directory.GetCurrentDirectory(), ".github", "scripts", "coverage-report.cs");
    Check(report is not null && File.ReadAllText(report).Contains($"Console.WriteLine($\"  {ParseErrorMarker}{{relPath}}", StringComparison.Ordinal),
        "coverage-report.cs (run from the repository) still prints the parse error the recalculation looks for");

    foreach (var failure in failures) Console.WriteLine($"  FAIL: {failure}");
    if (failures.Count > 0)
    {
        Console.WriteLine($"Self-test FAILED ({failures.Count} of {passed + failures.Count} checks)");
        return 1;
    }
    Console.WriteLine($"Self-test passed ({passed} checks)");
    return 0;
}

// Drives Recalculate over a temporary repository, with gh and dotnet replaced by the scenario's answers.
static void SelfTestFlow(Action<bool, string> check)
{
    const string published = """
        { "timestamp": "t", "runId": 42, "coverage": 38, "obligations": 100, "met": 38,
          "perFlag": { "unit": { "coverage": 60, "covered": 30, "total": 50 }, "guard": { "coverage": 29, "covered": 29, "total": 100 } } }
        """;
    const string summary = """
        { "overall": { "coverage": 61, "obligations": 10, "met": 6, "perFlag": {
            "unit": { "coverage": 70, "covered": 7, "total": 10 }, "guard": { "coverage": 30, "covered": 3, "total": 10 } } } }
        """;
    string[] all = ["test-results-UnitTests-Data", "test-results-UnitTests-Cloud", "test-results-GuardTests"];
    string[] some = ["test-results-UnitTests-Data", "test-results-GuardTests"];
    var complete = new Scenario(all, all, all, summary);
    var root = Directory.CreateTempSubdirectory("encina-recalc-test-").FullName;
    var historyFile = Path.Combine(root, "docs", "coverage", "data", "history.json");
    var reportScript = Path.Combine(root, ".github", "scripts", "coverage-report.cs");
    Directory.CreateDirectory(Path.GetDirectoryName(historyFile)!);
    Directory.CreateDirectory(Path.GetDirectoryName(reportScript)!);
    File.WriteAllText(reportScript, "");

    (int Exit, string Log, JsonArray History) Drive(Scenario s, string? history = null, params string[] args)
    {
        File.WriteAllText(historyFile, history ?? $"[{published}]");
        var console = Console.Out;
        var log = new StringWriter();
        Console.SetOut(log);
        int exit;
        try { exit = Recalculate(args, (file, arguments) => Fake(s, file, arguments), root, Path.Combine(root, "temp")); }
        finally { Console.SetOut(console); }
        return (exit, log.ToString(), JsonNode.Parse(File.ReadAllText(historyFile))!.AsArray());
    }

    static (int, string, string) Fake(Scenario s, string file, string arguments)
    {
        static string Quoted(string text, string option) => text.Split($"{option} \"")[1].Split('"')[0];
        if (file == "dotnet")
        {
            if (s.Summary is not null) File.WriteAllText(Path.Combine(Quoted(arguments, "--output"), "encina-coverage-summary.json"), s.Summary);
            return (s.ReportExit, s.ReportOutput, "report error");
        }
        // A gh command other than the three expected for the scenario's repository and runs (42 and 7) fails.
        string[] runs = ["42", "7"];
        if (arguments.StartsWith("api ", StringComparison.Ordinal))
            return runs.Any(id => arguments == $"api \"repos/{s.Repo}/actions/runs/{id}/artifacts?per_page=100\" --paginate --jq \".artifacts[].name\"")
                ? (s.ListExit, string.Join('\n', [.. s.Listed, "coverage-report", "coverage-raw-42"]), "list error")
                : (1, "", "unexpected gh api call");

        bool Downloads(string what) => arguments.EndsWith($" --repo {s.Repo}", StringComparison.Ordinal)
            && runs.Any(id => arguments.StartsWith($"run download {id} {what.Replace("{id}", id)} --dir \"", StringComparison.Ordinal));
        var consolidated = Downloads("--name coverage-raw-{id}");
        if (!consolidated && !Downloads("--pattern \"test-results-*\"")) return (1, "", "unexpected gh download");
        foreach (var name in consolidated ? s.Consolidated : s.Individual)
        {
            var dir = Directory.CreateDirectory(Path.Combine(Quoted(arguments, "--dir"), name, "guid")).FullName;
            File.WriteAllText(Path.Combine(dir, "coverage.cobertura.xml"), "<coverage />");
        }
        if (arguments.StartsWith($"run download {s.FailingRun} ", StringComparison.Ordinal)) return (1, "", "download error");
        return (consolidated ? s.ConsolidatedExit : s.IndividualExit, "", "download error");
    }

    void Succeeds(string name, Scenario s, bool rewritten, string expectedLog)
    {
        var (exit, log, history) = Drive(s);
        var unchanged = JsonNode.DeepEquals(history[0], JsonNode.Parse(published));
        check(exit == 0 && unchanged != rewritten && log.Contains(expectedLog, StringComparison.Ordinal), $"{name}: exit {exit}, entry rewritten {!unchanged}");
    }

    void Fails(string name, Scenario s, string expectedLog)
    {
        var (exit, log, history) = Drive(s);
        var unchanged = JsonNode.DeepEquals(history[0], JsonNode.Parse(published));
        check(exit == 1, $"{name}: exits with 1, not {exit}");
        check(unchanged, $"{name}: the entry is not rewritten");
        check(log.Contains(expectedLog, StringComparison.Ordinal), $"{name}: the log says '{expectedLog}'");
    }

    try
    {
        Succeeds("complete consolidated artifact", complete, rewritten: true, "Updated:");
        Succeeds("complete test-results fallback", complete with { Consolidated = [], ConsolidatedExit = 1 }, rewritten: true, "Updated:");
        Fails("partial consolidated artifact", complete with { Consolidated = some }, "incomplete data, missing test-results-UnitTests-Cloud");
        Fails("partial fallback after a broken consolidated download",
            complete with { ConsolidatedExit = 1, Individual = some }, "incomplete data, missing test-results-UnitTests-Cloud");
        Fails("both downloads fail", complete with { ConsolidatedExit = 1, IndividualExit = 1 }, "Could not download artifacts");
        Fails("artifact list unavailable", complete with { ListExit = 1 }, "Could not list the artifacts");
        Fails("run without test-results artifacts", complete with { Listed = [] }, "lists no test-results-* artifact");
        Fails("report fails", complete with { ReportExit = 3 }, "exited with code 3");
        Fails("no summary", complete with { Summary = null }, "No summary output");
        Fails("summary without overall", complete with { Summary = "{}" }, "No overall section");
        Fails("unreadable summary", complete with { Summary = "{" }, "ERROR:");
        Fails("update throws halfway", complete with { Summary = """{ "overall": { "coverage": 61, "obligations": 10, "met": 6, "perFlag": { "unit": { "coverage": "x" }, "guard": {} } } }""" }, "ERROR:");
        Succeeds("run that measured nothing", complete with { Summary = """{ "overall": { "obligations": 0 } }""" }, rewritten: false, "SKIP: the recalculated run measured nothing");
        Succeeds("run lacking a published flag",
            complete with { Summary = """{ "overall": { "obligations": 10, "perFlag": { "unit": { "coverage": 60, "covered": 30, "total": 50 } } } }""" },
            rewritten: false, "WARNING: no data for guard");
        Fails("unparseable Cobertura report",
            complete with { ReportOutput = "  ERROR parsing test-results-GuardTests/coverage.cobertura.xml: boom" }, "could not parse");

        var untouched = Drive(complete, """[ { "runId": 42, "coverage": 38 } ]""");
        check(untouched.Exit == 0 && untouched.Log.Contains("SKIP: no data for contract", StringComparison.Ordinal)
            && !untouched.Log.Contains("Updated:", StringComparison.Ordinal), "an untouched entry without perFlag is not reported as updated");

        var lastOfTwo = Drive(complete with { Repo = "o/r" }, $"[{published.Replace("42", "7")}, {published}]", "--runs", "last-1", "--repo", "o/r");
        check(lastOfTwo.Exit == 0 && lastOfTwo.History[0]?["coverage"]?.GetValue<int>() == 38 && lastOfTwo.History[1]?["coverage"]?.GetValue<int>() == 61,
            "--runs last-1 with --repo recalculates only the last entry from that repository");

        foreach (var bad in new string[][] { ["--history"], ["--histroy", "x.json"], ["--runs", "abc"], ["--runs", "-1"],
            ["--runs", "3000000000"], ["--runs", "last-3000000000"] })
        {
            var (exit, _, history) = Drive(complete, null, bad);
            check(exit == 1 && JsonNode.DeepEquals(history[0], JsonNode.Parse(published)), $"arguments '{string.Join(' ', bad)}' exit with 1 and rewrite nothing");
        }

        var mixed = Drive(complete, $$"""[ { "timestamp": "old" }, {{published.Replace("42", "7")}}, {{published}} ]""", "--runs", "3");
        check(mixed.Exit == 0 && mixed.Log.Contains("no runId", StringComparison.Ordinal), "an entry without runId is skipped, not failed");
        var lastOnly = Drive(complete with { ReportExit = 1 }, $"[{published}]", "--runs", "0");
        check(lastOnly.Exit == 0, "a run that recalculates nothing exits with 0");

        var oneFails = Drive(complete with { FailingRun = 7 }, $"[{published.Replace("42", "7")}, {published}]");
        check(oneFails.Exit == 1, "one failed entry among two exits with 1");
        check(oneFails.History[1]?["coverage"]?.GetValue<int>() == 61 && oneFails.History[0]?["coverage"]?.GetValue<int>() == 38,
            "the other entry is still recalculated and written");

        check(Drive(complete, "[]").Exit == 1, "an empty history exits with 1");
        var absent = Drive(complete, null, "--history", "absent.json");
        check(absent.Exit == 1 && absent.Log.Contains("history.json not found", StringComparison.Ordinal)
            && JsonNode.DeepEquals(absent.History[0], JsonNode.Parse(published)), "a missing --history file exits with 1 and no other history is rewritten");
        File.Delete(reportScript);
        check(Drive(complete).Exit == 1, "a missing coverage-report.cs exits with 1");
    }
    finally { Directory.Delete(root, recursive: true); }
}

// The whole recalculation. Relative paths resolve against workingDir and every gh or dotnet call goes
// through run, so the self-test can drive each branch without GitHub. Returns the process exit code.
static int Recalculate(string[] args, Func<string, string, (int ExitCode, string Stdout, string Stderr)> run, string workingDir, string tempBase)
{
    string? requestedHistory = null;
    int? limit = null; // --runs: only the last N entries with a runId; null: all
    var repoOwner = "dlrivada/Encina";

    // An unknown or incomplete argument is an error: ignoring it would rewrite the default history.
    for (int i = 0; i < args.Length; i += 2)
    {
        var value = i + 1 < args.Length ? args[i + 1] : null;
        if (args[i] == "--runs" && value == "all") limit = null;
        else if (args[i] == "--runs" && value is not null && int.TryParse(value.Replace("last-", ""), out var runs) && runs >= 0) limit = runs;
        else if (args[i] == "--history" && value is not null) requestedHistory = value;
        else if (args[i] == "--repo" && value is not null) repoOwner = value;
        else
        {
            Console.WriteLine($"ERROR: unknown argument or missing or invalid value: {args[i]} {value}");
            return 1;
        }
    }

    // ─── Find history.json ─────────────────────────────────────────────────
    // A --history path that does not exist is an error, never replaced by the repository's own file.
    var historyPath = requestedHistory is not null
        ? Path.Combine(workingDir, requestedHistory)
        : FindUpwards(workingDir, "docs", "coverage", "data", "history.json")
            ?? Path.Combine(workingDir, "docs", "coverage", "data", "history.json");

    if (!File.Exists(historyPath))
    {
        Console.WriteLine($"ERROR: history.json not found at {historyPath}");
        return 1;
    }

    var history = JsonNode.Parse(File.ReadAllText(historyPath)) as JsonArray;
    if (history is null || history.Count == 0)
    {
        Console.WriteLine("ERROR: history.json is empty or invalid");
        return 1;
    }

    Console.WriteLine($"Loaded history with {history.Count} entries");

    // ─── Identify runs to recalculate ──────────────────────────────────────
    var entriesToRecalc = new List<(int Index, long RunId, string Timestamp)>();

    for (int i = 0; i < history.Count; i++)
    {
        var entry = history[i];
        var runId = entry?["runId"]?.GetValue<long>() ?? 0;
        var timestamp = entry?["timestamp"]?.GetValue<string>() ?? "?";

        if (runId > 0)
            entriesToRecalc.Add((i, runId, timestamp));
        else
            Console.WriteLine($"  SKIP: entry {i} ({timestamp}) — no runId");
    }

    if (limit is { } last)
        entriesToRecalc = entriesToRecalc.TakeLast(last).ToList();

    Console.WriteLine($"Will recalculate {entriesToRecalc.Count} entries\n");

    // ─── Find coverage-report.cs ───────────────────────────────────────────
    var scriptPath = FindUpwards(workingDir, ".github", "scripts", "coverage-report.cs");
    if (scriptPath is null)
    {
        Console.WriteLine("ERROR: coverage-report.cs not found");
        return 1;
    }

    // ─── Process each run ──────────────────────────────────────────────────
    Directory.CreateDirectory(tempBase);
    var failed = new List<long>();

    foreach (var (index, runId, timestamp) in entriesToRecalc)
    {
        Console.WriteLine($"═══ Recalculating run {runId} ({timestamp}) ═══");

        var tempDir = Path.Combine(tempBase, runId.ToString());
        try
        {
            if (!RecalculateRun(history, index, runId, tempDir, scriptPath, repoOwner, run))
                failed.Add(runId);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"  ERROR: {ex.Message}");
            failed.Add(runId);
        }
        finally
        {
            // Cleanup temp directory for this run
            try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true); }
            catch { /* ignore cleanup errors */ }
        }

        Console.WriteLine();
    }

    // ─── Write updated history ─────────────────────────────────────────────
    var jsonOpts = new JsonSerializerOptions { WriteIndented = true };
    File.WriteAllText(historyPath, history.ToJsonString(jsonOpts));
    Console.WriteLine($"History updated: {historyPath} ({history.Count} entries)");

    // ─── Cleanup ───────────────────────────────────────────────────────────
    try { if (Directory.Exists(tempBase)) Directory.Delete(tempBase, recursive: true); }
    catch { /* ignore */ }

    if (failed.Count > 0)
    {
        Console.WriteLine($"FAILED: {failed.Count} run(s) not recalculated, their entries are left as published: {string.Join(", ", failed)}");
        return 1;
    }
    Console.WriteLine("Done.");
    return 0;
}

// Downloads the artifacts of one run, regenerates its summary and applies it to history[index]. Returns
// false when the run could not be recalculated; the entry is only replaced after a complete update.
static bool RecalculateRun(JsonArray history, int index, long runId, string tempDir, string scriptPath, string repoOwner,
    Func<string, string, (int ExitCode, string Stdout, string Stderr)> run)
{
    var inputDir = Path.Combine(tempDir, "test-results");
    var outputDir = Path.Combine(tempDir, "output");

    // Download raw artifact
    Directory.CreateDirectory(inputDir);
    Directory.CreateDirectory(outputDir);

    var artifactName = $"coverage-raw-{runId}";
    Console.WriteLine($"  Downloading artifact: {artifactName}");

    var dlResult = run("gh", $"run download {runId} --name {artifactName} --dir \"{inputDir}\" --repo {repoOwner}");
    if (dlResult.ExitCode != 0)
    {
        // Try downloading individual test-results-* artifacts
        Console.WriteLine($"  No consolidated artifact. Trying individual test-results-* artifacts...");
        // What a broken download left behind must not count as downloaded.
        Directory.Delete(inputDir, recursive: true);
        Directory.CreateDirectory(inputDir);
        dlResult = run("gh", $"run download {runId} --pattern \"test-results-*\" --dir \"{inputDir}\" --repo {repoOwner}");
        if (dlResult.ExitCode != 0)
        {
            Console.WriteLine($"  FAILED: Could not download artifacts for run {runId}: {dlResult.Stderr}");
            return false;
        }
    }

    // Both downloads leave one folder per test-results-* artifact; the run's artifact list says which ones
    // there must be.
    var listResult = run("gh", $"api \"repos/{repoOwner}/actions/runs/{runId}/artifacts?per_page=100\" --paginate --jq \".artifacts[].name\"");
    if (listResult.ExitCode != 0)
    {
        Console.WriteLine($"  FAILED: Could not list the artifacts of run {runId}: {listResult.Stderr}");
        return false;
    }

    var listed = listResult.Stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Where(name => name.StartsWith("test-results-", StringComparison.Ordinal))
        .Distinct()
        .Order(StringComparer.Ordinal)
        .ToList();
    if (listed.Count == 0)
    {
        Console.WriteLine($"  FAILED: run {runId} lists no test-results-* artifact, so the download cannot be verified");
        return false;
    }

    var missing = listed.Where(name => !HasCobertura(Path.Combine(inputDir, name))).ToList();
    if (missing.Count > 0)
    {
        Console.WriteLine($"  FAILED: incomplete data, missing {string.Join(", ", missing)}");
        return false;
    }

    Console.WriteLine($"  Downloaded Cobertura data of all {listed.Count} test-results-* artifacts");

    // Run coverage-report.cs on the downloaded data
    Console.WriteLine("  Running coverage-report.cs...");
    var reportResult = run("dotnet", $"run \"{scriptPath}\" -- --input \"{inputDir}\" --output \"{outputDir}\"");

    if (reportResult.ExitCode != 0)
    {
        Console.WriteLine($"  FAILED: coverage-report.cs exited with code {reportResult.ExitCode}");
        Console.WriteLine($"  Stderr: {reportResult.Stderr}");
        return false;
    }

    // coverage-report.cs exits with 0 when a Cobertura file cannot be parsed; its data would be missing.
    if (reportResult.Stdout.Contains(ParseErrorMarker, StringComparison.Ordinal))
    {
        Console.WriteLine("  FAILED: coverage-report.cs could not parse a Cobertura file");
        return false;
    }

    // Read the recalculated summary
    var summaryPath = Path.Combine(outputDir, "encina-coverage-summary.json");
    if (!File.Exists(summaryPath))
    {
        Console.WriteLine("  FAILED: No summary output generated");
        return false;
    }

    var newData = JsonNode.Parse(File.ReadAllText(summaryPath));
    var newOverall = newData?["overall"];
    if (newOverall is null)
    {
        Console.WriteLine("  FAILED: No overall section in recalculated data");
        return false;
    }

    // Update a copy of the history entry, so that an exception halfway leaves the published one
    var entry = history[index]!.DeepClone().AsObject();
    if (UpdateEntry(entry, newOverall) is not var (oldCov, kept))
    {
        Console.WriteLine("  SKIP: the recalculated run measured nothing; the entry is left as published");
        return true;
    }

    // UpdateEntry leaves an entry published without perFlag untouched when flags are missing.
    if (kept.Count > 0 && history[index]!["perFlag"] is not JsonObject { Count: > 0 })
    {
        Console.WriteLine($"  SKIP: no data for {string.Join(", ", kept)}; the entry is left as published");
        return true;
    }

    history[index] = entry;
    if (kept.Count > 0)
        Console.WriteLine($"  WARNING: no data for {string.Join(", ", kept)}; their published values and the published combined figures are kept");
    Console.WriteLine($"  Updated: {oldCov}% → {entry["coverage"]?.ToJsonString() ?? "?"}% ({entry["met"]?.ToJsonString() ?? "?"} / {entry["obligations"]?.ToJsonString() ?? "?"} obligations)");
    return true;
}

static bool HasCobertura(string directory) =>
    Directory.Exists(directory) && Directory.EnumerateFiles(directory, "coverage.cobertura.xml", SearchOption.AllDirectories).Any();

static string? FindUpwards(string startDir, params string[] relative)
{
    for (var dir = new DirectoryInfo(startDir); dir is not null; dir = dir.Parent)
    {
        var candidate = Path.Combine([dir.FullName, .. relative]);
        if (File.Exists(candidate)) return candidate;
    }
    return null;
}

// ─── Helper ─────────────────────────────────────────────────────────────────

static (int ExitCode, string Stdout, string Stderr) RunProcess(string fileName, string arguments)
{
    var psi = new ProcessStartInfo
    {
        FileName = fileName,
        Arguments = arguments,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false,
        CreateNoWindow = true
    };

    using var proc = Process.Start(psi)!;
    var stdout = proc.StandardOutput.ReadToEnd();
    var stderr = proc.StandardError.ReadToEnd();
    proc.WaitForExit(TimeSpan.FromMinutes(5));

    return (proc.ExitCode, stdout, stderr);
}

// What the fake gh and dotnet of the self-test answer: the artifact names the run lists, the ones each
// download writes, the exit codes and the summary coverage-report.cs produces (null: none).
record Scenario(string[] Listed, string[] Consolidated, string[] Individual, string? Summary)
{
    public int ListExit { get; init; }
    public int ConsolidatedExit { get; init; }
    public int IndividualExit { get; init; }
    public int ReportExit { get; init; }
    public string ReportOutput { get; init; } = "";
    public long FailingRun { get; init; }
    public string Repo { get; init; } = "dlrivada/Encina";
}

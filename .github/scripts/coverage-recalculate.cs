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
//   3. Re-runs coverage-report.cs on each set of XMLs
//   4. Updates history.json with recalculated values
#pragma warning disable CA1305, CA1310, CA1852

using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;

Environment.ExitCode = args.Contains("--self-test")
    ? RunSelfTest()
    : Recalculate(args, RunProcess, Directory.GetCurrentDirectory(), Path.Combine(Path.GetTempPath(), "encina-recalc"));
return;

// Applies the "overall" section of a regenerated summary to one published history entry, writing the fields
// BuildEntry of coverage-history.cs writes (coverage, obligations, met, perFlag). A value the summary lacks
// is never written as 0: the combined fields keep the published value, and a regenerated flag omits it.
// When the summary lacks a published flag, that flag is kept and so are the published combined fields, which
// include its data: totals over the other flags would not be comparable. Keys not named here are not touched.
// Returns the published coverage as text (it can be an integer or a fraction) and the flags the summary
// lacks, or null when the summary measured nothing, in which case the entry is not touched.
static (string Before, List<string> Kept)? UpdateEntry(JsonObject entry, JsonNode overall)
{
    if (overall["obligations"]?.GetValue<int>() == 0) return null;

    var before = entry["coverage"]?.ToJsonString() ?? "?";
    var regenerated = overall["perFlag"] as JsonObject ?? new JsonObject();
    var perFlag = entry["perFlag"]?.DeepClone() as JsonObject ?? new JsonObject();
    var kept = perFlag.Select(p => p.Key).Where(flag => !regenerated.ContainsKey(flag)).ToList();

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

    var (fractional, fractionalResult) = Apply("fractional published coverage", """{ "coverage": 39.36 }""", summary);
    Check(fractional?["coverage"]?.GetValue<int>() == 61 && fractionalResult?.Before == "39.36",
        "an entry with a fractional published coverage is read and recalculated");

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

    foreach (var failure in failures) Console.WriteLine($"  FAIL: {failure}");
    if (failures.Count > 0)
    {
        Console.WriteLine($"Self-test FAILED ({failures.Count} of {passed + failures.Count} checks)");
        return 1;
    }
    Console.WriteLine($"Self-test passed ({passed} checks)");
    return 0;
}

// The whole recalculation. Relative paths resolve against workingDir and every gh or dotnet call goes
// through run, so the self-test can drive each branch without GitHub. Returns the process exit code.
static int Recalculate(string[] args, Func<string, string, (int ExitCode, string Stdout, string Stderr)> run, string workingDir, string tempBase)
{
    var historyPath = "docs/coverage/data/history.json";
    var maxRuns = "all";
    var repoOwner = "dlrivada/Encina";

    for (int i = 0; i < args.Length; i++)
    {
        if (args[i] == "--runs" && i + 1 < args.Length) maxRuns = args[++i];
        if (args[i] == "--history" && i + 1 < args.Length) historyPath = args[++i];
        if (args[i] == "--repo" && i + 1 < args.Length) repoOwner = args[++i];
    }

    // ─── Find history.json ─────────────────────────────────────────────────
    historyPath = Path.Combine(workingDir, historyPath);
    if (!File.Exists(historyPath))
        historyPath = FindUpwards(workingDir, "docs", "coverage", "data", "history.json") ?? historyPath;

    if (!File.Exists(historyPath))
    {
        Console.WriteLine($"ERROR: history.json not found at {historyPath}");
        return 0;
    }

    var history = JsonNode.Parse(File.ReadAllText(historyPath)) as JsonArray;
    if (history is null || history.Count == 0)
    {
        Console.WriteLine("ERROR: history.json is empty or invalid");
        return 0;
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

    if (maxRuns != "all" && int.TryParse(maxRuns.Replace("last-", ""), out var limit))
        entriesToRecalc = entriesToRecalc.TakeLast(limit).ToList();

    Console.WriteLine($"Will recalculate {entriesToRecalc.Count} entries\n");

    // ─── Find coverage-report.cs ───────────────────────────────────────────
    var scriptPath = FindUpwards(workingDir, ".github", "scripts", "coverage-report.cs");
    if (scriptPath is null)
    {
        Console.WriteLine("ERROR: coverage-report.cs not found");
        return 0;
    }

    // ─── Process each run ──────────────────────────────────────────────────
    Directory.CreateDirectory(tempBase);

    foreach (var (index, runId, timestamp) in entriesToRecalc)
    {
        Console.WriteLine($"═══ Recalculating run {runId} ({timestamp}) ═══");

        var tempDir = Path.Combine(tempBase, runId.ToString());
        try
        {
            RecalculateRun(history, index, runId, tempDir, scriptPath, repoOwner, run);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"  ERROR: {ex.Message}");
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

    Console.WriteLine("Done.");
    return 0;
}

// Downloads the artifacts of one run, regenerates its summary and applies it to history[index].
static void RecalculateRun(JsonArray history, int index, long runId, string tempDir, string scriptPath, string repoOwner,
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
        dlResult = run("gh", $"run download {runId} --pattern \"test-results-*\" --dir \"{inputDir}\" --repo {repoOwner}");
        if (dlResult.ExitCode != 0)
        {
            Console.WriteLine($"  FAILED: Could not download artifacts for run {runId}: {dlResult.Stderr}");
            return;
        }
    }

    // Count XML files found
    var xmlFiles = Directory.GetFiles(inputDir, "coverage.cobertura.xml", SearchOption.AllDirectories);
    Console.WriteLine($"  Found {xmlFiles.Length} Cobertura XML files");

    if (xmlFiles.Length == 0)
    {
        Console.WriteLine("  SKIP: No XML files found in artifact");
        return;
    }

    // Run coverage-report.cs on the downloaded data
    Console.WriteLine("  Running coverage-report.cs...");
    var reportResult = run("dotnet", $"run \"{scriptPath}\" -- --input \"{inputDir}\" --output \"{outputDir}\"");

    if (reportResult.ExitCode != 0)
    {
        Console.WriteLine($"  FAILED: coverage-report.cs exited with code {reportResult.ExitCode}");
        Console.WriteLine($"  Stderr: {reportResult.Stderr}");
        return;
    }

    // Read the recalculated summary
    var summaryPath = Path.Combine(outputDir, "encina-coverage-summary.json");
    if (!File.Exists(summaryPath))
    {
        Console.WriteLine("  FAILED: No summary output generated");
        return;
    }

    var newData = JsonNode.Parse(File.ReadAllText(summaryPath));
    var newOverall = newData?["overall"];
    if (newOverall is null)
    {
        Console.WriteLine("  FAILED: No overall section in recalculated data");
        return;
    }

    // Update history entry
    var entry = history[index]!.AsObject();
    if (UpdateEntry(entry, newOverall) is not var (oldCov, kept))
    {
        Console.WriteLine("  SKIP: the recalculated run measured nothing; the entry is left as published");
        return;
    }

    if (kept.Count > 0)
        Console.WriteLine($"  WARNING: no data for {string.Join(", ", kept)}; their published values and the published combined figures are kept");
    Console.WriteLine($"  Updated: {oldCov}% → {entry["coverage"]?.ToJsonString() ?? "?"}% ({entry["met"]?.ToJsonString() ?? "?"} / {entry["obligations"]?.ToJsonString() ?? "?"} obligations)");
}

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

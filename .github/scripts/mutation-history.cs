// mutation-history.cs — Converts Stryker mutation-report.json into dashboard data
// Usage: dotnet run .github/scripts/mutation-history.cs -- --report <path> --latest <path> --history <path> [--src-root <path>] [--run-id <id>] [--scope <glob>]
//        dotnet run .github/scripts/mutation-history.cs -- --self-test   (run from the repository root)
// Requires: .NET 10+ (C# 14 file-based app)
// Self-test: runs the whole pipeline on the fixtures under .github/scripts/fixtures/mutation-history/
// (a previous snapshot that holds file A, a new report that measures only file B) into a temp
// directory and asserts the carried-forward counts of A survive in the file entry, the package and the overall totals.
// Split files (#5868): a file the matrix splits between two shards by text span is measured by several shard
// reports. mutation-shard-reports.cs records, for each such file, the parts expected and received in
// split-parts.json next to the merged report (--split-parts overrides the path). When a file's received parts are
// fewer than expected, its mutants in the new report are only a part of the file: the previous entry is kept
// (carried forward whole) instead of being replaced by the part, and the entry names the missing parts
// (partial, expectedParts, receivedParts, missingParts). A partial file with no previous entry is published with the
// part that ran, flagged partial. The self-test fixtures cover 2 of 2, 1 of 2 and 0 of 2 parts.
// Carry-forward note: a snapshot written before runtimeErrors/compileErrors/ignored were stored per file has no such
// fields; its files carry those counts as zero until the next full run measures them again.
#pragma warning disable CA1305

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

var reportPath = "artifacts/mutation/reports/mutation-report.json";
var latestPath = "docs/mutations/data/latest.json";
var historyPath = "docs/mutations/data/history.json";
var docrefIndexPath = "docs/mutations/data/docref-index.json";
var srcRoot = "src/Encina";
var runId = 0L;
var scope = "";
var mergeFromPath = "";
var splitPartsPath = "";
var selfTest = false;
var dashboardBaseUrl = "https://dlrivada.github.io/Encina/mutations/";

for (int i = 0; i < args.Length; i++)
{
    if (args[i] == "--report" && i + 1 < args.Length) reportPath = args[++i];
    if (args[i] == "--latest" && i + 1 < args.Length) latestPath = args[++i];
    if (args[i] == "--history" && i + 1 < args.Length) historyPath = args[++i];
    if (args[i] == "--docref-index" && i + 1 < args.Length) docrefIndexPath = args[++i];
    if (args[i] == "--src-root" && i + 1 < args.Length) srcRoot = args[++i];
    if (args[i] == "--run-id" && i + 1 < args.Length) runId = long.Parse(args[++i]);
    if (args[i] == "--scope" && i + 1 < args.Length) scope = args[++i];
    if (args[i] == "--merge-from" && i + 1 < args.Length) mergeFromPath = args[++i];
    if (args[i] == "--split-parts" && i + 1 < args.Length) splitPartsPath = args[++i];
    if (args[i] == "--dashboard-url" && i + 1 < args.Length) dashboardBaseUrl = args[++i];
    if (args[i] == "--self-test") selfTest = true;
}

var selfTestDir = "";
if (selfTest)
{
    var fixtures = ".github/scripts/fixtures/mutation-history";
    selfTestDir = Path.Combine(Path.GetTempPath(), "mutation-history-selftest-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(selfTestDir);
    reportPath = Path.Combine(fixtures, "report-file-b-only.json");
    mergeFromPath = Path.Combine(fixtures, "previous-latest.json");
    splitPartsPath = Path.Combine(fixtures, "split-parts.json");
    latestPath = Path.Combine(selfTestDir, "latest.json");
    historyPath = Path.Combine(selfTestDir, "history.json");
    docrefIndexPath = Path.Combine(selfTestDir, "docref-index.json");
    srcRoot = Path.Combine(selfTestDir, "src", "Encina");
}

if (!File.Exists(reportPath))
{
    Console.Error.WriteLine($"Stryker report not found at {reportPath}");
    return 1;
}

// ── Parse Stryker report ──────────────────────────────────────────────
var reportJson = JsonDocument.Parse(File.ReadAllBytes(reportPath));
var root = reportJson.RootElement;

if (!root.TryGetProperty("files", out var files) || files.ValueKind != JsonValueKind.Object)
{
    Console.Error.WriteLine("Report has no 'files' object.");
    return 1;
}

// Extract thresholds
double thresholdHigh = 85, thresholdLow = 70;
if (root.TryGetProperty("thresholds", out var th) && th.ValueKind == JsonValueKind.Object)
{
    if (th.TryGetProperty("high", out var h) && h.TryGetDouble(out var hv)) thresholdHigh = hv;
    if (th.TryGetProperty("low", out var l) && l.TryGetDouble(out var lv)) thresholdLow = lv;
}

// ── Split files (#5868) ───────────────────────────────────────────────
// split-parts.json, written next to the merged report by the aggregate job, lists the files the matrix splits
// between shards and which parts arrived. Only the files with a missing part matter here.
if (splitPartsPath.Length == 0)
{
    var beside = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(reportPath)) ?? ".", "split-parts.json");
    if (File.Exists(beside)) splitPartsPath = beside;
}

var partialFiles = new List<PartInfo>();
if (splitPartsPath.Length > 0)
{
    if (!File.Exists(splitPartsPath))
    {
        Console.Error.WriteLine($"Split-parts file not found at {splitPartsPath}");
        return 1;
    }

    if (JsonNode.Parse(File.ReadAllText(splitPartsPath))?["files"] is JsonArray splitFiles)
    {
        foreach (var node in splitFiles)
        {
            var info = PartInfo.FromJson(node as JsonObject);
            if (info is not null && info.Partial) partialFiles.Add(info);
        }
    }
}

PartInfo? FindPartial(string relativePath) =>
    partialFiles.FirstOrDefault(p =>
        relativePath.Equals(p.File, StringComparison.OrdinalIgnoreCase)
        || relativePath.EndsWith("/" + p.File, StringComparison.OrdinalIgnoreCase));

// Files of the previous snapshot, by package/path: a partial file keeps its previous entry only when there is one.
var previousKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
if (!string.IsNullOrEmpty(mergeFromPath) && File.Exists(mergeFromPath))
{
    try
    {
        if (JsonNode.Parse(File.ReadAllText(mergeFromPath))?["packages"] is JsonArray scanPkgs)
        {
            foreach (var scanPkg in scanPkgs.OfType<JsonObject>())
            {
                foreach (var scanFile in (scanPkg["files"] as JsonArray ?? []).OfType<JsonObject>())
                {
                    previousKeys.Add((scanPkg["name"]?.GetValue<string>() ?? "") + "/" + (scanFile["path"]?.GetValue<string>() ?? ""));
                }
            }
        }
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"Warning: failed to read {mergeFromPath}: {ex.Message}");
    }
}

// ── Aggregate per-package, per-file, per-mutator ──────────────────────
// File keys are absolute: /home/runner/.../src/Encina.Foo/Bar/Baz.cs
// We extract the package name (project folder under src/) and the relative
// file path within it. This matches the coverage dashboard's per-package view.
const string srcPrefix = "src/";

var packageCounts = new Dictionary<string, PackageCounts>(StringComparer.OrdinalIgnoreCase);
var mutatorCounts = new Dictionary<string, MutatorCounts>(StringComparer.OrdinalIgnoreCase);
var overallCounts = new MutationCounts();

foreach (var fileEntry in files.EnumerateObject())
{
    var fullPath = fileEntry.Name.Replace('\\', '/');

    // Find "src/" marker and extract project folder + relative file
    var srcIdx = fullPath.IndexOf(srcPrefix, StringComparison.OrdinalIgnoreCase);
    string packageName, relativePath;
    if (srcIdx >= 0)
    {
        var afterSrc = fullPath[(srcIdx + srcPrefix.Length)..];
        var slashIdx = afterSrc.IndexOf('/');
        if (slashIdx > 0)
        {
            packageName = afterSrc[..slashIdx];         // e.g. "Encina", "Encina.Messaging"
            relativePath = afterSrc[(slashIdx + 1)..];  // e.g. "Sharding/Migrations/Strategies/Foo.cs"
        }
        else
        {
            packageName = "(root)";
            relativePath = afterSrc;
        }
    }
    else
    {
        packageName = "(unknown)";
        relativePath = Path.GetFileName(fullPath);
    }

    if (!packageCounts.TryGetValue(packageName, out var pc))
    {
        pc = new PackageCounts(packageName);
        packageCounts[packageName] = pc;
    }

    var fileCounts = new MutationCounts();

    // A split file with a missing part holds only a part of its mutants in this report: when the previous
    // snapshot has the file, that entry stays (the merge below carries it forward) and the part is not counted.
    var partialInfo = FindPartial(relativePath);
    var keepPrevious = partialInfo is not null && previousKeys.Contains(packageName + "/" + relativePath);

    if (fileEntry.Value.TryGetProperty("mutants", out var mutants) && mutants.ValueKind == JsonValueKind.Array)
    {
        foreach (var mutant in mutants.EnumerateArray())
        {
            var status = mutant.TryGetProperty("status", out var s) ? s.GetString() ?? "" : "";
            var mutatorName = mutant.TryGetProperty("mutatorName", out var mn) ? mn.GetString() ?? "Unknown" : "Unknown";

            if (!keepPrevious)
            {
                overallCounts.Register(status);
                pc.Counts.Register(status);
                fileCounts.Register(status);
            }

            if (!mutatorCounts.TryGetValue(mutatorName, out var mtc))
            {
                mtc = new MutatorCounts(mutatorName);
                mutatorCounts[mutatorName] = mtc;
            }
            mtc.Register(status);
        }
    }

    // A file whose measured mutants are all Ignored still counts as measured in this run, so a previous
    // entry of the same file is not carried forward on top of the Ignored counts already registered above.
    if (fileCounts.TotalConsidered > 0 || fileCounts.CompileErrors > 0 || fileCounts.Ignored > 0)
    {
        pc.Files.Add(new FileEntry(relativePath, fileCounts, partialInfo));
    }
}

// Track which files this run reported (for merge).
var filesInThisRun = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
foreach (var pc in packageCounts.Values)
{
    foreach (var f in pc.Files)
    {
        filesInThisRun.Add(pc.Name + "/" + f.Path);
    }
}

// ── Merge: carry forward files from previous latest.json that weren't
// in this run. This lets the weekly folder rotation build a cumulative
// picture instead of each run wiping out data from previous folders.
if (!string.IsNullOrEmpty(mergeFromPath) && File.Exists(mergeFromPath))
{
    try
    {
        var previous = JsonNode.Parse(File.ReadAllText(mergeFromPath));
        if (previous?["packages"] is JsonArray prevPkgs)
        {
            foreach (var prevPkgNode in prevPkgs)
            {
                if (prevPkgNode is not JsonObject prevPkg) continue;
                var pkgName = prevPkg["name"]?.GetValue<string>() ?? "";
                if (prevPkg["files"] is not JsonArray prevFiles || prevFiles.Count == 0) continue;

                // Ensure package exists in current data
                if (!packageCounts.TryGetValue(pkgName, out var pc))
                {
                    pc = new PackageCounts(pkgName);
                    packageCounts[pkgName] = pc;
                }

                foreach (var fileNode in prevFiles)
                {
                    if (fileNode is not JsonObject fo) continue;
                    var fpath = fo["path"]?.GetValue<string>() ?? "";
                    var key = pkgName + "/" + fpath;
                    if (filesInThisRun.Contains(key)) continue; // new run wins

                    // Carry forward counts from previous snapshot
                    int killed = fo["killed"]?.GetValue<int>() ?? 0;
                    int survived = fo["survived"]?.GetValue<int>() ?? 0;
                    int noCov = fo["noCoverage"]?.GetValue<int>() ?? 0;
                    int timeouts = fo["timeouts"]?.GetValue<int>() ?? 0;
                    int runtimeErrors = fo["runtimeErrors"]?.GetValue<int>() ?? 0;
                    int compileErrors = fo["compileErrors"]?.GetValue<int>() ?? 0;
                    int ignored = fo["ignored"]?.GetValue<int>() ?? 0;

                    var carriedCounts = new MutationCounts();
                    void BulkRegister(int n, string status)
                    {
                        for (int i = 0; i < n; i++)
                        {
                            carriedCounts.Register(status);
                            pc.Counts.Register(status);
                            overallCounts.Register(status);
                        }
                    }
                    BulkRegister(killed, "Killed");
                    BulkRegister(survived, "Survived");
                    BulkRegister(noCov, "NoCoverage");
                    BulkRegister(timeouts, "Timeout");
                    BulkRegister(runtimeErrors, "RuntimeError");
                    BulkRegister(compileErrors, "CompileError");
                    BulkRegister(ignored, "Ignored");

                    // This run's missing parts win; otherwise the entry keeps the marker it already had.
                    var carriedParts = FindPartial(fpath) is { } thisRun
                        ? thisRun with { KeptPrevious = true }
                        : PartInfo.FromJson(fo);
                    pc.Files.Add(new FileEntry(fpath, carriedCounts, carriedParts));
                }
            }
            Console.WriteLine($"Merged data from {mergeFromPath}");
        }
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"Warning: failed to merge from {mergeFromPath}: {ex.Message}");
    }
}

// ── Gap analysis: find all packages (src/*) with 0 mutants ───────────
// Enumerate every project folder under src/ — these are the NuGet packages
// that the coverage dashboard also tracks.
var allPackages = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
var srcParent = Path.GetDirectoryName(srcRoot) ?? "src";
if (Directory.Exists(srcParent))
{
    foreach (var dir in Directory.GetDirectories(srcParent))
    {
        var name = Path.GetFileName(dir);
        // Skip non-project folders
        if (name is "bin" or "obj" or ".backup") continue;
        // Only include folders that contain a .csproj (real packages)
        if (Directory.GetFiles(dir, "*.csproj").Length > 0)
            allPackages.Add(name);
    }
}
// Ensure packages from report are included (even if src/ doesn't exist locally)
foreach (var p in packageCounts.Keys) allPackages.Add(p);

// ── Build latest.json ─────────────────────────────────────────────────
var overallScore = overallCounts.TotalConsidered > 0
    ? Math.Round(100.0 * overallCounts.Detected / overallCounts.TotalConsidered, 2)
    : 0.0;

var packagesArray = new JsonArray();
foreach (var pkgName in allPackages.OrderBy(n => n, StringComparer.OrdinalIgnoreCase))
{
    var pc = packageCounts.GetValueOrDefault(pkgName);
    var counts = pc?.Counts ?? new MutationCounts();
    var pkgScore = counts.TotalConsidered > 0
        ? Math.Round(100.0 * counts.Detected / counts.TotalConsidered, 2)
        : (double?)null;

    var filesArray = new JsonArray();
    if (pc is not null)
    {
        foreach (var f in pc.Files.OrderBy(f => f.Path))
        {
            var fScore = f.Counts.TotalConsidered > 0
                ? Math.Round(100.0 * f.Counts.Detected / f.Counts.TotalConsidered, 2)
                : 0.0;
            var fileObj = new JsonObject
            {
                ["path"] = f.Path,
                ["score"] = fScore,
                ["total"] = f.Counts.TotalConsidered,
                ["killed"] = f.Counts.Killed,
                ["survived"] = f.Counts.Survived,
                ["noCoverage"] = f.Counts.NoCoverage,
                ["timeouts"] = f.Counts.Timeouts,
                ["runtimeErrors"] = f.Counts.RuntimeErrors,
                ["compileErrors"] = f.Counts.CompileErrors,
                ["ignored"] = f.Counts.Ignored
            };
            f.Parts?.WriteTo(fileObj);
            filesArray.Add(fileObj);
        }
    }

    var pkgObj = new JsonObject
    {
        ["name"] = pkgName,
        ["score"] = pkgScore.HasValue ? JsonValue.Create(pkgScore.Value) : null,
        ["total"] = counts.TotalConsidered,
        ["detected"] = counts.Detected,
        ["killed"] = counts.Killed,
        ["survived"] = counts.Survived,
        ["noCoverage"] = counts.NoCoverage,
        ["timeouts"] = counts.Timeouts,
        ["runtimeErrors"] = counts.RuntimeErrors,
        ["compileErrors"] = counts.CompileErrors,
        ["ignored"] = counts.Ignored,
        ["files"] = filesArray
    };
    packagesArray.Add(pkgObj);
}

var mutatorsArray = new JsonArray();
foreach (var mtc in mutatorCounts.Values.OrderByDescending(m => m.SurvivalRate).ThenBy(m => m.Name))
{
    mutatorsArray.Add(new JsonObject
    {
        ["name"] = mtc.Name,
        ["total"] = mtc.Total,
        ["killed"] = mtc.Killed,
        ["survived"] = mtc.Survived
    });
}

var packagesInScope = packageCounts.Count(p => p.Value.Counts.TotalConsidered > 0);
var filesInScope = packageCounts.Values.Sum(p => p.Files.Count);
var filesTotal = allPackages.Sum(pkgName =>
{
    var dir = Path.Combine(srcParent, pkgName);
    return Directory.Exists(dir) ? Directory.GetFiles(dir, "*.cs", SearchOption.AllDirectories).Length : 0;
});

var timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");

var latest = new JsonObject
{
    ["timestamp"] = timestamp,
    ["scope"] = scope,
    ["thresholds"] = new JsonObject
    {
        ["high"] = thresholdHigh,
        ["low"] = thresholdLow
    },
    ["overall"] = new JsonObject
    {
        ["score"] = overallScore,
        ["total"] = overallCounts.TotalConsidered,
        ["detected"] = overallCounts.Detected,
        ["killed"] = overallCounts.Killed,
        ["survived"] = overallCounts.Survived,
        ["noCoverage"] = overallCounts.NoCoverage,
        ["timeouts"] = overallCounts.Timeouts,
        ["runtimeErrors"] = overallCounts.RuntimeErrors,
        ["compileErrors"] = overallCounts.CompileErrors,
        ["ignored"] = overallCounts.Ignored
    },
    ["packages"] = packagesArray,
    ["mutators"] = mutatorsArray,
    ["gaps"] = new JsonObject
    {
        ["packagesInScope"] = packagesInScope,
        ["packagesTotal"] = allPackages.Count,
        ["filesInScope"] = filesInScope,
        ["filesTotal"] = filesTotal,
        ["coveragePercent"] = filesTotal > 0 ? Math.Round(100.0 * filesInScope / filesTotal, 1) : 0
    }
};

if (runId > 0) latest["runId"] = runId;

// Write latest.json
var latestDir = Path.GetDirectoryName(latestPath);
if (latestDir is not null) Directory.CreateDirectory(latestDir);
var options = new JsonSerializerOptions { WriteIndented = true };
File.WriteAllText(latestPath, latest.ToJsonString(options));
Console.WriteLine($"latest.json written: score={overallScore}%, {overallCounts.TotalConsidered} mutants considered");

// ── Append to history.json ────────────────────────────────────────────
JsonArray history;
if (File.Exists(historyPath))
{
    var existing = JsonNode.Parse(File.ReadAllText(historyPath));
    history = existing as JsonArray ?? [];
}
else
{
    history = [];
}

var perPackage = new JsonObject();
foreach (var (name, pc) in packageCounts.Where(p => p.Value.Counts.TotalConsidered > 0))
{
    var ps = Math.Round(100.0 * pc.Counts.Detected / pc.Counts.TotalConsidered, 2);
    perPackage[name] = ps;
}

var histEntry = new JsonObject
{
    ["timestamp"] = timestamp,
    ["score"] = overallScore,
    ["total"] = overallCounts.TotalConsidered,
    ["detected"] = overallCounts.Detected,
    ["killed"] = overallCounts.Killed,
    ["survived"] = overallCounts.Survived,
    ["scope"] = scope,
    ["perPackage"] = perPackage
};
if (runId > 0) histEntry["runId"] = runId;

history.Add(histEntry);
while (history.Count > 100) history.RemoveAt(0);

var histDir = Path.GetDirectoryName(historyPath);
if (histDir is not null) Directory.CreateDirectory(histDir);
File.WriteAllText(historyPath, history.ToJsonString(options));
Console.WriteLine($"history.json updated: {history.Count} entries");

// ── Emit docref-index.json ────────────────────────────────────────────
// One entry per file in the merged snapshot. DocRef ID format:
//   mut:<package>/<relative-file-path>
// Consumed by mut-docs-render.cs to expand <!-- mutref-table --> and
// <!-- mutref --> markers in documentation, and to build cited-by.json.
var docref = new JsonObject();
foreach (var pc in packageCounts.Values.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase))
{
    foreach (var f in pc.Files.OrderBy(f => f.Path, StringComparer.OrdinalIgnoreCase))
    {
        if (f.Counts.TotalConsidered == 0 && f.Counts.CompileErrors == 0) continue;
        var id = $"mut:{pc.Name}/{f.Path}";
        var fScore = f.Counts.TotalConsidered > 0
            ? Math.Round(100.0 * f.Counts.Detected / f.Counts.TotalConsidered, 2)
            : 0.0;
        var entry = new JsonObject
        {
            ["package"] = pc.Name,
            ["path"] = f.Path,
            ["score"] = fScore,
            ["total"] = f.Counts.TotalConsidered,
            ["killed"] = f.Counts.Killed,
            ["survived"] = f.Counts.Survived,
            ["noCoverage"] = f.Counts.NoCoverage,
            ["timeouts"] = f.Counts.Timeouts,
            ["compileErrors"] = f.Counts.CompileErrors,
            ["lastRun"] = timestamp,
            ["dashboardUrl"] = $"{dashboardBaseUrl}#pkg-{Uri.EscapeDataString(pc.Name)}"
        };
        if (runId > 0) entry["runId"] = runId;
        docref[id] = entry;
    }
}

var indexDir = Path.GetDirectoryName(docrefIndexPath);
if (indexDir is not null) Directory.CreateDirectory(indexDir);
File.WriteAllText(docrefIndexPath, docref.ToJsonString(options));
Console.WriteLine($"docref-index.json updated: {docref.Count} entries");

if (selfTest)
{
    var failures = new List<string>();
    void Expect(string what, JsonNode? node, int expected)
    {
        var actual = node?.GetValue<int>() ?? -1;
        if (actual != expected) failures.Add($"{what}: expected {expected}, got {actual}");
    }

    var fooPkg = latest["packages"]!.AsArray().First(p => p!["name"]!.GetValue<string>() == "Encina.Foo")!;
    var fileA = fooPkg["files"]!.AsArray().FirstOrDefault(f => f!["path"]!.GetValue<string>() == "A.cs");
    if (fileA is null)
    {
        failures.Add("file A.cs was not carried forward");
    }
    else
    {
        Expect("A.cs total", fileA["total"], 6);
        Expect("A.cs killed", fileA["killed"], 2);
        Expect("A.cs survived", fileA["survived"], 1);
        Expect("A.cs timeouts", fileA["timeouts"], 1);
        Expect("A.cs runtimeErrors", fileA["runtimeErrors"], 2);
        Expect("A.cs compileErrors", fileA["compileErrors"], 3);
        Expect("A.cs ignored", fileA["ignored"], 4);
    }

    // A (6 considered, 5 detected) + B (2 killed) = 8 considered, 7 detected.
    Expect("package total", fooPkg["total"], 8);
    Expect("package detected", fooPkg["detected"], 7);
    Expect("package runtimeErrors", fooPkg["runtimeErrors"], 2);
    Expect("package compileErrors", fooPkg["compileErrors"], 3);
    // C.cs is measured with only Ignored mutants (3): the new run wins over the previous C.cs (1 killed, 2 ignored),
    // so its ignored mutants are counted once: 4 (A) + 3 (C) = 7.
    var fileC = fooPkg["files"]!.AsArray().FirstOrDefault(f => f!["path"]!.GetValue<string>() == "C.cs");
    Expect("C.cs ignored", fileC?["ignored"], 3);
    Expect("C.cs total", fileC?["total"], 0);
    Expect("package ignored", fooPkg["ignored"], 7);
    // Split files (#5868), package Encina.Split: Both.cs 2 of 2 parts (new data wins: 5), Half.cs 1 of 2 (the
    // previous entry stays: 10 total, 8 detected), None.cs 0 of 2 (carried forward: 4 total, 3 detected),
    // HalfNew.cs 1 of 2 with no previous entry (published partial: 2).
    var splitPkg = latest["packages"]!.AsArray().First(p => p!["name"]!.GetValue<string>() == "Encina.Split")!;
    JsonNode? SplitFile(string path) => splitPkg["files"]!.AsArray().FirstOrDefault(f => f!["path"]!.GetValue<string>() == path);
    var fileBoth = SplitFile("Both.cs");
    var fileHalf = SplitFile("Half.cs");
    var fileNone = SplitFile("None.cs");
    var fileHalfNew = SplitFile("HalfNew.cs");
    Expect("Both.cs total", fileBoth?["total"], 5);
    if (fileBoth?["partial"] is not null) failures.Add("Both.cs: 2 of 2 parts must not be flagged partial");
    Expect("Half.cs total", fileHalf?["total"], 10);
    Expect("Half.cs killed", fileHalf?["killed"], 6);
    Expect("Half.cs timeouts", fileHalf?["timeouts"], 2);
    if (fileHalf?["partial"]?.GetValue<bool>() != true || fileHalf["keptPrevious"]?.GetValue<bool>() != true
        || string.Join(',', fileHalf["missingParts"]!.AsArray().Select(m => m!.GetValue<string>())) != "29")
    {
        failures.Add("Half.cs: expected partial, keptPrevious and missingParts [29]");
    }
    Expect("None.cs total", fileNone?["total"], 4);
    Expect("None.cs killed", fileNone?["killed"], 3);
    if (fileNone?["partial"]?.GetValue<bool>() != true || fileNone["keptPrevious"]?.GetValue<bool>() != true
        || string.Join(',', fileNone["missingParts"]!.AsArray().Select(m => m!.GetValue<string>())) != "25,29")
    {
        failures.Add("None.cs: expected partial, keptPrevious and missingParts [25,29]");
    }
    Expect("HalfNew.cs total", fileHalfNew?["total"], 2);
    if (fileHalfNew?["partial"]?.GetValue<bool>() != true || fileHalfNew["keptPrevious"]?.GetValue<bool>() != false)
    {
        failures.Add("HalfNew.cs: expected partial and not keptPrevious");
    }
    Expect("split package total", splitPkg["total"], 21);
    Expect("split package detected", splitPkg["detected"], 18);

    Expect("overall total", latest["overall"]!["total"], 29);
    Expect("overall detected", latest["overall"]!["detected"], 25);
    Expect("overall runtimeErrors", latest["overall"]!["runtimeErrors"], 2);
    Expect("overall compileErrors", latest["overall"]!["compileErrors"], 3);
    Expect("overall ignored", latest["overall"]!["ignored"], 7);
    if (overallScore != 86.21) failures.Add($"overall score: expected 86.21, got {overallScore}");

    Directory.Delete(selfTestDir, true);
    foreach (var failure in failures) Console.Error.WriteLine("SELF-TEST FAIL: " + failure);
    Console.WriteLine(failures.Count == 0 ? "self-test passed" : $"self-test failed: {failures.Count} assertion(s)");
    return failures.Count == 0 ? 0 : 1;
}

return 0;

// ── Supporting types ──────────────────────────────────────────────────
sealed class MutationCounts
{
    private int _killed, _survived, _noCoverage, _runtimeErrors, _compileErrors, _timeouts, _ignored;

    public int Detected => _killed + _timeouts + _runtimeErrors;
    public int Killed => _killed;
    public int Survived => _survived;
    public int NoCoverage => _noCoverage;
    public int RuntimeErrors => _runtimeErrors;
    public int CompileErrors => _compileErrors;
    public int Timeouts => _timeouts;
    public int Ignored => _ignored;
    public int TotalConsidered { get; private set; }

    public void Register(string status)
    {
        switch (status)
        {
            case "Killed": _killed++; TotalConsidered++; break;
            case "Survived": _survived++; TotalConsidered++; break;
            case "NoCoverage": _noCoverage++; TotalConsidered++; break;
            case "RuntimeError": _runtimeErrors++; TotalConsidered++; break;
            case "Timeout" or "TimedOut": _timeouts++; TotalConsidered++; break;
            case "CompileError": _compileErrors++; break;
            case "Ignored" or "Skipped" or "Pending": _ignored++; break;
            default: TotalConsidered++; break;
        }
    }
}

sealed class PackageCounts(string name)
{
    public string Name { get; } = name;
    public MutationCounts Counts { get; } = new();
    public List<FileEntry> Files { get; } = [];
}

sealed record FileEntry(string Path, MutationCounts Counts, PartInfo? Parts = null);

// The parts of a split file (a part is a matrix shard index): which the matrix expects, which uploaded a report.
sealed record PartInfo(
    string File,
    IReadOnlyList<string> Expected,
    IReadOnlyList<string> Received,
    IReadOnlyList<string> Missing,
    bool Partial,
    bool KeptPrevious = false)
{
    // Reads both shapes: the sidecar entry (file, expectedParts, ...) and a file entry of latest.json (path, ...).
    public static PartInfo? FromJson(JsonObject? node)
    {
        if (node is null) return null;
        var partial = node["partial"]?.GetValue<bool>() ?? false;
        if (!partial) return null;
        static List<string> Read(JsonNode? n) =>
            (n as JsonArray)?.Select(x => x?.ToString() ?? "").ToList() ?? [];
        return new PartInfo(
            node["file"]?.GetValue<string>() ?? node["path"]?.GetValue<string>() ?? "",
            Read(node["expectedParts"]),
            Read(node["receivedParts"]),
            Read(node["missingParts"]),
            true,
            node["keptPrevious"]?.GetValue<bool>() ?? false);
    }

    public void WriteTo(JsonObject target)
    {
        if (!Partial) return;
        target["partial"] = true;
        target["expectedParts"] = new JsonArray(Expected.Select(p => (JsonNode?)JsonValue.Create(p)).ToArray());
        target["receivedParts"] = new JsonArray(Received.Select(p => (JsonNode?)JsonValue.Create(p)).ToArray());
        target["missingParts"] = new JsonArray(Missing.Select(p => (JsonNode?)JsonValue.Create(p)).ToArray());
        target["keptPrevious"] = KeptPrevious;
    }
}

sealed class MutatorCounts(string name)
{
    public string Name { get; } = name;
    public int Total { get; private set; }
    public int Killed { get; private set; }
    public int Survived { get; private set; }
    public double SurvivalRate => Total > 0 ? (double)Survived / Total : 0;

    public void Register(string status)
    {
        switch (status)
        {
            case "Killed": Killed++; Total++; break;
            case "Survived": Survived++; Total++; break;
            case "NoCoverage": Total++; break;
            case "Timeout" or "TimedOut": Total++; break;
            case "RuntimeError": Total++; break;
        }
    }
}

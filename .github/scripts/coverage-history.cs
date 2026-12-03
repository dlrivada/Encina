// coverage-history.cs — Appends a coverage snapshot to the history file
// Usage: dotnet run .github/scripts/coverage-history.cs -- --latest <path> --history <path>
// Requires: .NET 10+ (C# 14 file-based app)
#pragma warning disable CA1305 // IFormatProvider not relevant for standalone scripts

using System.Text.Json;
using System.Text.Json.Nodes;

var latestPath = "docs/coverage/data/latest.json";
var historyPath = "docs/coverage/data/history.json";

for (int i = 0; i < args.Length; i++)
{
    if (args[i] == "--latest" && i + 1 < args.Length) latestPath = args[++i];
    if (args[i] == "--history" && i + 1 < args.Length) historyPath = args[++i];
    if (args[i] == "--self-test")
    {
        Environment.ExitCode = RunSelfTest();
        return;
    }
}

// One lightweight history entry from a latest.json "overall" section (and its runId). The attainment
// object (#2542) is copied when the snapshot has one; entries from older snapshots simply lack it.
// DeepClone: a JsonNode that already has a parent cannot be added to another node.
static JsonObject BuildEntry(JsonNode latestJson, JsonNode overall, string timestamp, string snapshotFile)
{
    var entry = new JsonObject
    {
        ["timestamp"] = timestamp,
        ["file"] = snapshotFile,
        ["coverage"] = (int)(overall["coverage"]?.GetValue<double>() ?? 0),
        ["obligations"] = overall["obligations"]?.GetValue<int>() ?? overall["lines"]?.GetValue<int>() ?? 0,
        ["met"] = overall["met"]?.GetValue<int>() ?? (int)(overall["covered"]?.GetValue<double>() ?? 0)
    };

    // Include runId if present (allows downloading raw Cobertura XML artifacts later)
    var runId = latestJson["runId"];
    if (runId is not null)
        entry["runId"] = runId.GetValue<long>();

    // Add per-flag overall coverage and line counts (for trend chart filtering by test type)
    if (overall["perFlag"] is JsonObject flagObj)
        entry["perFlag"] = BuildPerFlag(flagObj);

    if (overall["attainment"] is JsonObject attainment)
        entry["attainment"] = attainment.DeepClone();

    return entry;
}

// perFlag.<flag> = {coverage, covered, total, attainment?} (#3797). A field the snapshot lacks is omitted,
// never written as 0. Entries already in the history keep the shape they were written with (a bare number
// before this change); the readers accept both.
static JsonObject BuildPerFlag(JsonObject flags)
{
    var perFlag = new JsonObject();
    foreach (var (flagName, flagNode) in flags)
    {
        var source = flagNode as JsonObject;
        var item = new JsonObject();
        if (source?["coverage"] is { } coverage) item["coverage"] = Math.Round(coverage.GetValue<double>(), 2);
        if (source?["covered"] is { } covered) item["covered"] = covered.DeepClone();
        if (source?["total"] is { } total) item["total"] = total.DeepClone();
        if (source?["attainment"] is JsonObject attainment) item["attainment"] = attainment.DeepClone();
        perFlag[flagName] = item;
    }
    return perFlag;
}

// The history array after adding one entry: the last 100 are kept. A missing or non-array file starts fresh.
static JsonArray AppendEntry(string? existingJson, JsonObject entry)
{
    var history = (existingJson is null ? null : JsonNode.Parse(existingJson) as JsonArray) ?? [];
    history.Add((JsonNode)entry);
    while (history.Count > 100)
        history.RemoveAt(0);
    return history;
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

    var withAttainment = JsonNode.Parse("""
        { "runId": 42, "overall": { "coverage": 61.5, "obligations": 10, "met": 6,
          "perFlag": { "unit": { "coverage": 70.123 } },
          "attainment": { "pairs": 4, "met": 2, "ratio": 0.5, "lineWeighted": 0.9, "meanGap": 10, "linesToCover": 20, "noData": 1, "unweighted": 0, "zeroTarget": 3 } } }
        """)!;
    var entry = BuildEntry(withAttainment, withAttainment["overall"]!, "t", "f.json");
    Check(entry["attainment"]?["ratio"]?.GetValue<double>() == 0.5, "attainment is copied when present");
    Check(entry["attainment"]?["pairs"]?.GetValue<int>() == 4 && entry["attainment"]?["zeroTarget"]?.GetValue<int>() == 3, "attainment keeps its fields");
    Check(entry["attainment"]?.Parent == entry && withAttainment["overall"]!["attainment"] is not null, "the copy is a clone: the source keeps its node");
    Check(entry["coverage"]?.GetValue<int>() == 61 && entry["met"]?.GetValue<int>() == 6 && entry["runId"]?.GetValue<long>() == 42, "the existing fields are unchanged");
    // `as JsonObject` so that a bare-number perFlag fails as an assertion, not as an exception.
    var onlyCoverage = entry["perFlag"]?["unit"] as JsonObject;
    Check(onlyCoverage?["coverage"]?.GetValue<double>() == 70.12, "per-flag coverage is rounded to two decimals");
    Check(onlyCoverage is not null && !onlyCoverage.ContainsKey("covered") && !onlyCoverage.ContainsKey("total") && !onlyCoverage.ContainsKey("attainment"),
        "per-flag fields the snapshot lacks are omitted, not written as 0");

    // Round trip of the new per-flag fields through the history file, next to an entry of the old shape.
    var full = JsonNode.Parse("""
        { "overall": { "coverage": 61.5, "obligations": 10, "met": 6, "perFlag": {
          "guard": { "total": 200, "covered": 59, "coverage": 29.5, "attainment": { "pairs": 3, "met": 2, "lineWeighted": 0.97 } },
          "unit": { "total": 100, "covered": 80, "coverage": 80 } } } }
        """)!;
    var oldHistory = """[ { "timestamp": "old", "coverage": 57, "obligations": 8, "met": 4, "perFlag": { "unit": 62.43 } } ]""";
    var stored = JsonNode.Parse(AppendEntry(oldHistory, BuildEntry(full, full["overall"]!, "new", "f.json")).ToJsonString()) as JsonArray;
    var guard = stored?[^1]?["perFlag"]?["guard"] as JsonObject;
    Check(guard?["coverage"]?.GetValue<double>() == 29.5 && guard["covered"]?.GetValue<int>() == 59 && guard["total"]?.GetValue<int>() == 200,
        "per-flag coverage, covered and total round-trip");
    Check(guard?["attainment"]?["lineWeighted"]?.GetValue<double>() == 0.97 && guard["attainment"]?["pairs"]?.GetValue<int>() == 3,
        "per-flag attainment round-trips");
    var unit = stored?[^1]?["perFlag"]?["unit"] as JsonObject;
    Check(unit?["covered"]?.GetValue<int>() == 80 && !unit.ContainsKey("attainment"), "a flag without attainment has none in the history");
    Check(stored?.Count == 2 && stored[0]?["perFlag"]?["unit"]?.GetValue<double>() == 62.43, "an old entry with a bare per-flag number is kept as written");

    var many = new JsonArray();
    for (var i = 0; i < 100; i++) many.Add((JsonNode)new JsonObject { ["timestamp"] = $"e{i}" });
    var trimmed = AppendEntry(many.ToJsonString(), new JsonObject { ["timestamp"] = "last" });
    Check(trimmed.Count == 100 && trimmed[0]?["timestamp"]?.GetValue<string>() == "e1" && trimmed[^1]?["timestamp"]?.GetValue<string>() == "last",
        "the history keeps the last 100 entries");
    Check(AppendEntry(null, new JsonObject()).Count == 1 && AppendEntry("{}", new JsonObject()).Count == 1, "a missing or non-array history starts fresh");

    var oldShape = JsonNode.Parse("""{ "overall": { "coverage": 50.2, "obligations": 8, "met": 4 } }""")!;
    var oldEntry = BuildEntry(oldShape, oldShape["overall"]!, "t", "f.json");
    Check(!oldEntry.ContainsKey("attainment"), "a snapshot without attainment gives an entry without it");
    Check(!oldEntry.ContainsKey("runId") && !oldEntry.ContainsKey("perFlag"), "optional fields are omitted when absent");

    foreach (var failure in failures) Console.WriteLine($"  FAIL: {failure}");
    if (failures.Count > 0)
    {
        Console.WriteLine($"Self-test FAILED ({failures.Count} of {passed + failures.Count} checks)");
        return 1;
    }
    Console.WriteLine($"Self-test passed ({passed} checks)");
    return 0;
}

if (!File.Exists(latestPath))
{
    Console.WriteLine($"No latest.json found at {latestPath}, skipping history update.");
    return;
}

// Read latest coverage data
var latestJson = JsonNode.Parse(File.ReadAllText(latestPath));
if (latestJson is null)
{
    Console.WriteLine("Failed to parse latest.json");
    return;
}

var overall = latestJson["overall"];
if (overall is null)
{
    Console.WriteLine("No 'overall' section in latest.json");
    return;
}

// Build history entry (lightweight — overall + per-flag + link to full snapshot)
var timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
var snapshotFile = DateTime.UtcNow.ToString("yyyy-MM-ddTHHmmssZ") + ".json";
var entry = BuildEntry(latestJson, overall, timestamp, snapshotFile);

// Load or create the history array, append and keep the last 100 entries
var history = AppendEntry(File.Exists(historyPath) ? File.ReadAllText(historyPath) : null, entry);

// Write back
var dir = Path.GetDirectoryName(historyPath);
if (dir is not null) Directory.CreateDirectory(dir);

File.WriteAllText(historyPath, history.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
Console.WriteLine($"History updated: {history.Count} entries, latest coverage = {entry["coverage"]}%");

// The assembly name list_survivors has an underscore (CA1707); this is the only script in .github/scripts named that way.
#:property NoWarn=CA1707
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;

// Usage: dotnet run --file .github/scripts/list_survivors.cs [path-to-mutation-report.json]
//        dotnet run --file .github/scripts/list_survivors.cs -- --self-test

if (args.Length > 0 && args[0] == "--self-test")
{
    return RunSelfTest();
}

var reportPath = args.Length > 0
    ? args[0]
    : ResolveDefaultReportPath();

if (!File.Exists(reportPath))
{
    Console.Error.WriteLine($"Could not find the report file at '{reportPath}'.");
    return 1;
}

static string ResolveDefaultReportPath()
{
    var mutationOutputPath = Path.Combine("artifacts", "mutation");

    if (Directory.Exists(mutationOutputPath))
    {
        var latest = Directory
            .EnumerateDirectories(mutationOutputPath)
            .OrderByDescending(path => path)
            .FirstOrDefault();

        if (latest is not null)
        {
            var candidate = Path.Combine(latest, "reports", "mutation-report.json");
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }
    }

    return Path.Combine(mutationOutputPath, "latest", "reports", "mutation-report.json");
}

static (List<(string Path, int Line, string Mutator, string Replacement, string Id)> Survivors, Dictionary<string, MutationSummary> Summaries) Analyze(JsonElement filesElement)
{
    var survivors = new List<(string Path, int Line, string Mutator, string Replacement, string Id)>();
    var summaries = new Dictionary<string, MutationSummary>(StringComparer.OrdinalIgnoreCase);

    foreach (var fileProperty in filesElement.EnumerateObject())
    {
        var filePath = fileProperty.Name;
        if (!fileProperty.Value.TryGetProperty("mutants", out var mutantsElement))
        {
            continue;
        }

        var summary = summaries.TryGetValue(filePath, out var existing)
            ? existing
            : new MutationSummary();

        foreach (var mutant in mutantsElement.EnumerateArray())
        {
            if (!mutant.TryGetProperty("status", out var statusElement))
            {
                continue;
            }

            var status = statusElement.GetString();
            summary.Add(status);

            if (!string.Equals(status, "Survived", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!mutant.TryGetProperty("location", out var locationElement) ||
                !locationElement.TryGetProperty("start", out var startElement) ||
                !startElement.TryGetProperty("line", out var lineElement))
            {
                continue;
            }

            var line = lineElement.GetInt32();
            var mutator = mutant.TryGetProperty("mutatorName", out var mutatorElement)
                ? mutatorElement.GetString() ?? string.Empty
                : string.Empty;
            var replacement = mutant.TryGetProperty("replacement", out var replacementElement)
                ? replacementElement.GetString() ?? string.Empty
                : string.Empty;

            var id = mutant.TryGetProperty("id", out var idElement)
                ? idElement.ValueKind == JsonValueKind.String ? idElement.GetString() ?? string.Empty : idElement.ToString()
                : string.Empty;

            survivors.Add((filePath, line, mutator, replacement, id));
        }

        summaries[filePath] = summary;
    }

    return (survivors, summaries);
}

static IEnumerable<(string Path, MutationSummary Stats)> ScoredFiles(Dictionary<string, MutationSummary> summaries) =>
    summaries
        .Select(pair => (Path: pair.Key, Stats: pair.Value))
        .Where(item => item.Stats.TotalConsidered > 0)
        .OrderBy(item => item.Stats.Score);

static string FormatSurvivor(string path, int line, string mutator, string replacement, string id) =>
    string.Create(CultureInfo.InvariantCulture, $"{path}:{line} | id={id} | {mutator} -> {replacement}");

static string FormatLine(string path, MutationSummary stats) =>
    string.Create(
        CultureInfo.InvariantCulture,
        $"{path} -> {stats.Score,6:F2}% (killed={stats.Killed}, survived={stats.Survived}, noCov={stats.NoCoverage}, timeout={stats.TimedOut}, runtimeError={stats.RuntimeError}, other={stats.Other})");

static int RunSelfTest()
{
    var failures = 0;
    var total = 0;

    void Check(string name, bool ok)
    {
        total++;
        if (!ok)
        {
            failures++;
            Console.Error.WriteLine($"FAIL: {name}");
        }
    }

    static string Mutants(string status, int count) =>
        string.Join(",", Enumerable.Range(0, count).Select(_ => $"{{\"status\":\"{status}\"}}"));

    // The example of issue #3352: Killed=56, NoCoverage=17, Timeout=4 -> 77.92 %, not 76.71 %.
    var json = "{\"files\":{" +
               "\"A.cs\":{\"mutants\":[" + Mutants("Killed", 56) + "," + Mutants("NoCoverage", 17) + "," + Mutants("Timeout", 4) + "]}," +
               "\"AllTimeout.cs\":{\"mutants\":[" + Mutants("Timeout", 3) + "]}," +
               "\"Mixed.cs\":{\"mutants\":[" + Mutants("Killed", 1) + "," + Mutants("Survived", 1) + "," + Mutants("RuntimeError", 1) + "," +
               Mutants("CompileError", 5) + "," + Mutants("Ignored", 5) + "]}," +
               "\"Empty.cs\":{\"mutants\":[" + Mutants("CompileError", 2) + "," + Mutants("Pending", 1) + "," + Mutants("Skipped", 1) + "]}," +
               "\"Legacy.cs\":{\"mutants\":[" + Mutants("Killed", 1) + "," + Mutants("Survived", 1) + "," + Mutants("TimedOut", 1) + "]}," +
               "\"Unknown.cs\":{\"mutants\":[" + Mutants("Killed", 1) + "," + Mutants("SomethingNew", 1) + "]}" +
               "}}";

    using var doc = JsonDocument.Parse(json);
    var (_, summaries) = Analyze(doc.RootElement.GetProperty("files"));

    Check("example score is 77.92", Math.Round(summaries["A.cs"].Score, 2) == 77.92);
    Check("all-timeout file scores 100", summaries["AllTimeout.cs"].Score == 100d);
    Check("RuntimeError counts as detected, CompileError and Ignored are excluded", Math.Round(summaries["Mixed.cs"].Score, 2) == 66.67);
    Check("legacy TimedOut status counts as detected", Math.Round(summaries["Legacy.cs"].Score, 2) == 66.67);
    Check("unknown status counts as considered, not detected", summaries["Unknown.cs"].Score == 50d);
    var previous = CultureInfo.CurrentCulture;
    try
    {
        CultureInfo.CurrentCulture = new CultureInfo("es-ES");
        Check("score is formatted with the invariant culture", FormatLine("A.cs", summaries["A.cs"]).Contains(" 77.92%", StringComparison.Ordinal));
    }
    finally
    {
        CultureInfo.CurrentCulture = previous;
    }

    using var survivorDoc = JsonDocument.Parse(
        "{\"files\":{\"S.cs\":{\"mutants\":[" +
        "{\"id\":\"42\",\"status\":\"Survived\",\"mutatorName\":\"Math\",\"replacement\":\"-\",\"location\":{\"start\":{\"line\":3}}}," +
        "{\"status\":\"Survived\",\"mutatorName\":\"Eq\",\"replacement\":\"!=\",\"location\":{\"start\":{\"line\":9}}}]}}}");
    var (found, _) = Analyze(survivorDoc.RootElement.GetProperty("files"));
    Check("survivor with id prints its id", found.Count == 2 && FormatSurvivor(found[0].Path, found[0].Line, found[0].Mutator, found[0].Replacement, found[0].Id) == "S.cs:3 | id=42 | Math -> -");
    Check("survivor without id prints an empty id", found.Count == 2 && FormatSurvivor(found[1].Path, found[1].Line, found[1].Mutator, found[1].Replacement, found[1].Id) == "S.cs:9 | id= | Eq -> !=");

    var listed = ScoredFiles(summaries).Select(item => item.Path).ToList();
    Check("all-timeout file is listed", listed.Contains("AllTimeout.cs"));
    Check("file without tested mutants is not listed", !listed.Contains("Empty.cs"));

    Console.WriteLine(failures == 0 ? $"Self-test passed: {total} cases." : $"Self-test failed: {failures} of {total} cases.");
    return failures == 0 ? 0 : 1;
}

using var document = JsonDocument.Parse(File.ReadAllText(reportPath));
var root = document.RootElement;
if (!root.TryGetProperty("files", out var filesElement))
{
    Console.Error.WriteLine("The report does not contain the 'files' section.");
    return 1;
}

var (survivors, summaries) = Analyze(filesElement);

survivors.Sort((a, b) =>
{
    var pathCompare = string.Compare(a.Path, b.Path, StringComparison.OrdinalIgnoreCase);
    if (pathCompare != 0)
    {
        return pathCompare;
    }

    return a.Line.CompareTo(b.Line);
});

foreach (var survivor in survivors)
{
    Console.WriteLine(FormatSurvivor(survivor.Path, survivor.Line, survivor.Mutator, survivor.Replacement, survivor.Id));
}

Console.WriteLine($"Total survivors: {survivors.Count}\n");

if (summaries.Count == 0)
{
    Console.WriteLine("No mutants found in the report.");
    return 0;
}

Console.WriteLine("Score per file (ascending):");
Console.WriteLine("---------------------------");

foreach (var (path, stats) in ScoredFiles(summaries))
{
    Console.WriteLine(FormatLine(path, stats));
}

return 0;

internal sealed class MutationSummary
{
    public int Killed { get; set; }

    public int Survived { get; set; }

    public int NoCoverage { get; set; }

    public int TimedOut { get; set; }

    public int RuntimeError { get; set; }

    public void Add(string? status)
    {
        switch (status)
        {
            case "Killed":
                Killed++;
                break;
            case "Survived":
                Survived++;
                break;
            case "NoCoverage":
                NoCoverage++;
                break;
            case "Timeout":
            case "TimedOut":
                TimedOut++;
                break;
            case "RuntimeError":
                RuntimeError++;
                break;
            case "CompileError":
            case "Ignored":
            case "Skipped":
            case "Pending":
                break;
            default:
                Other++;
                break;
        }
    }

    // Unknown statuses count as considered, like the sibling readers.
    public int Other { get; set; }

    // Methodology formula (docs/testing/mutation-measurement-methodology.md, mutation-history.cs):
    // CompileError and Ignored are not counted.
    public int Detected => Killed + TimedOut + RuntimeError;

    public int TotalConsidered => Killed + Survived + NoCoverage + RuntimeError + TimedOut + Other;

    public double Score => TotalConsidered == 0
        ? 100d
        : (double)Detected / TotalConsidered * 100d;
}

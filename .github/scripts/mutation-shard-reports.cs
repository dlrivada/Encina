// Lists the shard mutation reports the aggregate job of mutation-tests.yml
// downloaded and names the matrix shards that uploaded none (#1441, #1682).
//
// Every shard writes its index into shard-id.txt next to its
// mutation-report.json before uploading the report directory, so a report
// is identified by its content, not by where actions/download-artifact put
// it: with a `pattern:` that matches one artifact, download-artifact
// extracts it straight into `path` (shards/mutation-report.json) instead of
// shards/<artifact name>/, which made the old directory-name check report
// the custom shard as missing although its report was there (run
// 37149399906).
//
// Usage:
//   dotnet run --file .github/scripts/mutation-shard-reports.cs -- \
//     --shards <dir> --matrix <matrix JSON> --reports-out <file> --missing-out <file>
//   dotnet run --file .github/scripts/mutation-shard-reports.cs -- --self-test
//
// --reports-out receives one report path per line (sorted), --missing-out one
// shard index per line, in matrix order. Exit code 0 when every report is
// identified; 1 when a report has no shard-id.txt, names a shard that is not
// in the matrix, or shares its shard with another report (the outputs are
// not written then); 2 on bad arguments.
//
// Optional --parts-out <file> (#5868) records the split files: a file with a
// span term ({a..b}) in any shard's scope is split between shards, and each
// shard that selects it is one part. The file lists, per split file, the
// parts expected, received (their shard has a report) and missing, as
//   {"files":[{"file":"Sharding/Routing/RangeShardRouter.cs","expectedParts":["25","29"],
//              "receivedParts":["25"],"missingParts":["29"],"partial":true}]}
// mutation-history.cs reads it to keep the previous datum of a partial file.
// A scope is a ';'-separated list of terms: a glob selects, a '!' term excludes,
// '{a..b}' after a path restricts it to a text span.
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

if (args is ["--self-test"])
{
    return SelfTest.Run();
}

var options = ParseArguments(args);
if (options is null)
{
    Console.Error.WriteLine("Usage: mutation-shard-reports.cs --shards <dir> --matrix <json> --reports-out <file> --missing-out <file> [--parts-out <file>] | --self-test");
    return 2;
}

var result = ShardReports.Find(options.Value.ShardsDirectory, ShardReports.ReadMatrixIndexes(options.Value.MatrixJson));
foreach (var error in result.Errors)
{
    Console.WriteLine($"::error title=Shard report not identified::{error}");
}

if (result.Errors.Count > 0)
{
    return 1;
}

File.WriteAllLines(options.Value.ReportsOut, result.Reports);
File.WriteAllLines(options.Value.MissingOut, result.Missing);
if (options.Value.PartsOut is { } partsOut)
{
    var splitFiles = ShardReports.FindSplitFiles(options.Value.MatrixJson, result.Missing);
    var partsDirectory = Path.GetDirectoryName(Path.GetFullPath(partsOut));
    if (partsDirectory is not null)
    {
        Directory.CreateDirectory(partsDirectory);
    }

    File.WriteAllText(partsOut, ShardReports.SplitFilesJson(splitFiles));
    var partial = splitFiles.Where(file => file.Partial).Select(file => file.File).ToList();
    Console.WriteLine($"{splitFiles.Count} split file(s); {partial.Count} with a missing part{(partial.Count > 0 ? ": " + string.Join(' ', partial) : string.Empty)}.");
}

Console.WriteLine($"{result.Reports.Count} shard report(s) identified; {result.Missing.Count} matrix shard(s) without a report{(result.Missing.Count > 0 ? ": " + string.Join(' ', result.Missing) : string.Empty)}.");
return 0;

static (string ShardsDirectory, string MatrixJson, string ReportsOut, string MissingOut, string? PartsOut)? ParseArguments(string[] rawArgs)
{
    var values = new Dictionary<string, string>(StringComparer.Ordinal);
    for (var index = 0; index + 1 < rawArgs.Length; index += 2)
    {
        values[rawArgs[index]] = rawArgs[index + 1];
    }

    string[] required = ["--shards", "--matrix", "--reports-out", "--missing-out"];
    var hasParts = values.ContainsKey("--parts-out");
    if (rawArgs.Length != (required.Length + (hasParts ? 1 : 0)) * 2 || !required.All(values.ContainsKey))
    {
        return null;
    }

    return (values["--shards"], values["--matrix"], values["--reports-out"], values["--missing-out"], hasParts ? values["--parts-out"] : null);
}

internal readonly record struct ShardReportResult(IReadOnlyList<string> Reports, IReadOnlyList<string> Missing, IReadOnlyList<string> Errors);

internal sealed record SplitFile(string File, IReadOnlyList<string> Expected, IReadOnlyList<string> Received, IReadOnlyList<string> Missing)
{
    public bool Partial => Missing.Count > 0;
}

internal static class ShardReports
{
    public static IReadOnlyList<string> ReadMatrixIndexes(string matrixJson)
    {
        using var document = JsonDocument.Parse(matrixJson);
        return document.RootElement.EnumerateArray()
            .Select(entry => entry.GetProperty("idx").GetString() ?? string.Empty)
            .ToList();
    }

    public static ShardReportResult Find(string shardsDirectory, IReadOnlyList<string> matrixIndexes)
    {
        var reports = Directory.Exists(shardsDirectory)
            ? Directory.EnumerateFiles(shardsDirectory, "mutation-report.json", SearchOption.AllDirectories)
                .Select(path => path.Replace('\\', '/'))
                .Order(StringComparer.Ordinal)
                .ToList()
            : [];

        var errors = new List<string>();
        var reportByShard = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var report in reports)
        {
            var shardId = ReadShardId(report);
            if (shardId is null)
            {
                errors.Add($"{report} has no shard-id.txt next to it; the shard upload must write its matrix index there.");
            }
            else if (!matrixIndexes.Contains(shardId))
            {
                errors.Add($"{report} names shard '{shardId}', which is not in this run's matrix ({string.Join(' ', matrixIndexes)}).");
            }
            else if (!reportByShard.TryAdd(shardId, report))
            {
                errors.Add($"{report} and {reportByShard[shardId]} both name shard '{shardId}'.");
            }
        }

        var missing = matrixIndexes.Where(index => !reportByShard.ContainsKey(index)).ToList();
        return new ShardReportResult(reports, missing, errors);
    }

    // A split file is a path with a span term ({a..b}) in the scope of any shard. A shard is a part of it when a
    // positive term (the path itself or a glob that matches it) selects the file and no span-less '!' term
    // excludes it; a '!' term with a span only cuts the span out of that shard, the shard still holds the rest.
    public static IReadOnlyList<SplitFile> FindSplitFiles(string matrixJson, IReadOnlyCollection<string> missingShards)
    {
        using var document = JsonDocument.Parse(matrixJson);
        var shards = document.RootElement.EnumerateArray()
            .Select(entry => (
                Index: entry.GetProperty("idx").GetString() ?? string.Empty,
                Terms: ParseScope(entry.TryGetProperty("scope", out var scope) ? scope.GetString() ?? string.Empty : string.Empty)))
            .ToList();

        var splitPaths = shards
            .SelectMany(shard => shard.Terms)
            .Where(term => !term.Exclude && term.HasSpan)
            .Select(term => StripGlobPrefix(term.Path))
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToList();

        var files = new List<SplitFile>();
        foreach (var path in splitPaths)
        {
            var expected = shards.Where(shard => IsPart(shard.Terms, path)).Select(shard => shard.Index).ToList();
            var received = expected.Where(index => !missingShards.Contains(index)).ToList();
            var missing = expected.Where(missingShards.Contains).ToList();
            files.Add(new SplitFile(path, expected, received, missing));
        }

        return files;
    }

    private static readonly JsonSerializerOptions IndentedJson = new() { WriteIndented = true };

    // JsonNode, not anonymous types: a file-based app runs with reflection-based serialization disabled.
    private static JsonArray ToArray(IEnumerable<string> values) =>
        new(values.Select(value => (JsonNode?)JsonValue.Create(value)).ToArray());

    public static string SplitFilesJson(IReadOnlyList<SplitFile> files) =>
        new JsonObject
        {
            ["files"] = new JsonArray(files.Select(file => (JsonNode?)new JsonObject
            {
                ["file"] = file.File,
                ["expectedParts"] = ToArray(file.Expected),
                ["receivedParts"] = ToArray(file.Received),
                ["missingParts"] = ToArray(file.Missing),
                ["partial"] = file.Partial
            }).ToArray())
        }.ToJsonString(IndentedJson);

    private readonly record struct ScopeTerm(string Path, bool Exclude, bool HasSpan);

    private static List<ScopeTerm> ParseScope(string scope)
    {
        var terms = new List<ScopeTerm>();
        foreach (var raw in scope.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var exclude = raw.StartsWith('!');
            var text = exclude ? raw[1..] : raw;
            var spanStart = text.EndsWith('}') ? text.LastIndexOf('{') : -1;
            var hasSpan = spanStart >= 0 && Regex.IsMatch(text[spanStart..], @"^\{\d+\.\.\d+\}$");
            terms.Add(new ScopeTerm(hasSpan ? text[..spanStart] : text, exclude, hasSpan));
        }

        return terms;
    }

    private static string StripGlobPrefix(string path) => path.StartsWith("**/", StringComparison.Ordinal) ? path[3..] : path;

    private static bool IsPart(List<ScopeTerm> terms, string path)
    {
        var selected = terms.Any(term => !term.Exclude && Matches(term.Path, path));
        var excluded = terms.Any(term => term.Exclude && !term.HasSpan && Matches(term.Path, path));
        return selected && !excluded;
    }

    private static bool Matches(string glob, string path)
    {
        var pattern = new System.Text.StringBuilder("^");
        for (var index = 0; index < glob.Length; index++)
        {
            if (glob.AsSpan(index).StartsWith("**/"))
            {
                pattern.Append("(?:.*/)?");
                index += 2;
            }
            else if (glob[index] == '*')
            {
                pattern.Append("[^/]*");
            }
            else if (glob[index] == '?')
            {
                pattern.Append("[^/]");
            }
            else
            {
                pattern.Append(Regex.Escape(glob[index].ToString()));
            }
        }

        pattern.Append('$');
        return Regex.IsMatch(path, pattern.ToString());
    }

    private static string? ReadShardId(string reportPath)
    {
        var markerPath = Path.Combine(Path.GetDirectoryName(reportPath) ?? ".", "shard-id.txt");
        if (!File.Exists(markerPath))
        {
            return null;
        }

        var shardId = File.ReadAllText(markerPath).Trim();
        return shardId.Length == 0 ? null : shardId;
    }
}

// Fixtures for the layouts actions/download-artifact produces, and the
// failures the aggregate must name. Run with --self-test; exit 0 when every
// case passes.
internal static class SelfTest
{
    public static int Run()
    {
        var root = Path.Combine(Path.GetTempPath(), "mutation-shard-reports-" + Guid.NewGuid().ToString("N"));
        var failures = 0;
        try
        {
            failures += Check(root, "single artifact extracted flat (run 37149399906, custom shard)",
                ["custom"], [("", "custom")], expectReports: 1, expectMissing: [], expectErrors: 0);
            failures += Check(root, "several artifacts, one subdirectory each, one shard missing",
                ["0", "1", "2"], [("mutation-report-shard-0", "0"), ("mutation-report-shard-2", "2")], expectReports: 2, expectMissing: ["1"], expectErrors: 0);
            failures += Check(root, "every shard uploaded",
                ["0", "1"], [("mutation-report-shard-0", "0"), ("mutation-report-shard-1", "1")], expectReports: 2, expectMissing: [], expectErrors: 0);
            failures += Check(root, "no artifact downloaded",
                ["0", "1"], [], expectReports: 0, expectMissing: ["0", "1"], expectErrors: 0);
            failures += Check(root, "report without shard-id.txt",
                ["0"], [("mutation-report-shard-0", null)], expectReports: 1, expectMissing: ["0"], expectErrors: 1);
            failures += Check(root, "shard-id.txt names a shard outside the matrix",
                ["0"], [("mutation-report-shard-7", "7")], expectReports: 1, expectMissing: ["0"], expectErrors: 1);
            failures += Check(root, "two reports name the same shard",
                ["0", "1"], [("mutation-report-shard-0", "0"), ("mutation-report-shard-1", "0")], expectReports: 2, expectMissing: ["1"], expectErrors: 1);
            failures += CheckMatrixParsing();
            failures += CheckSplit("split file 2 of 2 parts", missing: [], expectReceived: ["25", "29"], expectMissing: []);
            failures += CheckSplit("split file 1 of 2 parts", missing: ["29"], expectReceived: ["25"], expectMissing: ["29"]);
            failures += CheckSplit("split file 0 of 2 parts", missing: ["25", "29"], expectReceived: [], expectMissing: ["25", "29"]);
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }

        Console.WriteLine(failures == 0 ? "Self-test passed." : $"Self-test FAILED: {failures} case(s).");
        return failures == 0 ? 0 : 1;
    }

    private static int Check(
        string root,
        string name,
        string[] matrix,
        (string Directory, string? ShardId)[] uploads,
        int expectReports,
        string[] expectMissing,
        int expectErrors)
    {
        var shards = Path.Combine(root, Guid.NewGuid().ToString("N"), "shards");
        Directory.CreateDirectory(shards);
        foreach (var (directory, shardId) in uploads)
        {
            var reportDirectory = Path.Combine(shards, directory);
            Directory.CreateDirectory(reportDirectory);
            File.WriteAllText(Path.Combine(reportDirectory, "mutation-report.json"), "{\"files\":{}}");
            if (shardId is not null)
            {
                File.WriteAllText(Path.Combine(reportDirectory, "shard-id.txt"), shardId + "\n");
            }
        }

        var result = ShardReports.Find(shards, matrix);
        var passed = result.Reports.Count == expectReports
            && result.Missing.SequenceEqual(expectMissing)
            && result.Errors.Count == expectErrors;
        Console.WriteLine($"{(passed ? "PASS" : "FAIL")}  {name}: reports={result.Reports.Count} missing=[{string.Join(' ', result.Missing)}] errors={result.Errors.Count}");
        foreach (var error in result.Errors)
        {
            Console.WriteLine($"      {error}");
        }

        return passed ? 0 : 1;
    }

    // The scopes of shards 24, 25 and 29 of mutation-tests.yml: RangeShardRouter.cs is excluded from the folder
    // shard 24, selected without its first span by shard 25 and by that span alone by shard 29.
    private static int CheckSplit(string name, string[] missing, string[] expectReceived, string[] expectMissing)
    {
        const string matrix =
            "[{\"idx\":\"24\",\"scope\":\"**/Sharding/Routing/*.cs;!**/Sharding/Routing/HashShardRouter.cs;!**/Sharding/Routing/RangeShardRouter.cs\"},"
            + "{\"idx\":\"25\",\"scope\":\"**/Sharding/Routing/DirectoryShardRouter.cs;**/Sharding/Routing/RangeShardRouter.cs;!**/Sharding/Routing/RangeShardRouter.cs{0..5284}\"},"
            + "{\"idx\":\"29\",\"scope\":\"**/Sharding/Routing/RangeShardRouter.cs{0..5284}\"}]";
        var files = ShardReports.FindSplitFiles(matrix, missing);
        var file = files.Count == 1 ? files[0] : null;
        var passed = file is not null
            && file.File == "Sharding/Routing/RangeShardRouter.cs"
            && file.Expected.SequenceEqual(["25", "29"])
            && file.Received.SequenceEqual(expectReceived)
            && file.Missing.SequenceEqual(expectMissing)
            && file.Partial == (expectMissing.Length > 0)
            && ShardReports.SplitFilesJson(files).Contains("\"partial\": " + (expectMissing.Length > 0 ? "true" : "false"), StringComparison.Ordinal);
        Console.WriteLine($"{(passed ? "PASS" : "FAIL")}  {name}: files={files.Count} received=[{string.Join(' ', file?.Received ?? [])}] missing=[{string.Join(' ', file?.Missing ?? [])}]");
        return passed ? 0 : 1;
    }

    private static int CheckMatrixParsing()
    {
        const string matrix = "[{\"idx\":\"custom\",\"scope\":\"**/Dispatchers/Strategies/*.cs\",\"timeout\":87}]";
        var indexes = ShardReports.ReadMatrixIndexes(matrix);
        var passed = indexes.SequenceEqual(["custom"]);
        Console.WriteLine($"{(passed ? "PASS" : "FAIL")}  matrix JSON of select-matrix: idx=[{string.Join(' ', indexes)}]");
        return passed ? 0 : 1;
    }
}

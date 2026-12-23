// dependency-audit.cs — daily audit of the packages Encina resolves (#1451, PR 1: the .NET SDK source).
//
// What it does: restores the solution (and, with --extras, the generated solution of the extras) with the NuGetAudit warnings relaxed (so the audit can still
// read a repository whose restore the reviewed advisories already break, Directory.Build.props:28), builds
// the inventory of every resolved package from each project's obj/project.assets.json, asks the SDK
// (`dotnet list package --vulnerable --include-transitive --format json --no-restore`) which of them have
// an advisory, and writes dependency-audit.json and dependency-audit.md. With --outdated (or the weekly
// weekly run: the workflow passes it) it also lists the outdated packages as a table; an outdated package never makes the
// run red (maintainer decision, #1451), but a failed outdated listing is a tool failure (exit 2).
//
// Usage:
//   dotnet run --file tools/ai/dependency-audit.cs -- [--solution Encina.slnx] [--out artifacts/dependency-audit]
//                                                     [--fail-on high] [--outdated] [--no-restore] [--extras]
//   dotnet run --file tools/ai/dependency-audit.cs -- --self-test
//
// Exit codes: 0 nothing at or above --fail-on (low|moderate|high|critical, default high);
//             1 a finding at or above it; 2 a tool failure: restore or list exits non-zero, empty output for a
//             solution that has projects, a `problems` entry of level error, unreadable JSON, a project with no
//             assets file or a package dropped by the allow-lists. A failure is never reported as clean: the
//             report says INCOMPLETE and still lists what was found. Exit 2 wins over 1.
//
// Scope: the projects of the given solution (Encina.slnx). With --extras (the workflow passes it) it also audits what
// the solution does not list (#5516): every .csproj/.fsproj/.vbproj found under the solution folder that the solution
// does not reference (the benchmark projects) and the `#:package Id[@Version]` directives of every file-based app
// (.cs files whose leading directive block has one). Both go through one generated solution under
// artifacts/dependency-audit-extras/ (a file-based app becomes a generated project that carries only its #:package
// references, so Directory.Packages.props still supplies a version that has none), restored and listed with the same
// calls as the main one; the report names the extras and shows the original path of a file-based app.
// Not covered, and named in the report: folders skipped by the scan (.git, .claude, .backup, artifacts, bin, obj,
// node_modules), `#:sdk`/`#:project`/`#:property` directives, the .NET tools (.config/dotnet-tools.json: reportgenerator,
// dotnet-stryker, docfx; `dotnet tool install --global dotnet-sonarscanner` in sonarcloud.yml and dotnet-stryker in the
// full CI template), which are NuGet packages that no project lists, and the non-NuGet sources (Docker images, GitHub
// Actions).
// A #:package directive or a project that cannot be read is exit 2. --extras needs the restore: with --no-restore the
// generated projects have no assets file and the run is exit 2.
//
// Rules this file keeps:
//   - `dotnet list package` does not accept -p: (it prints its help text), so the property goes to
//     `dotnet restore` only; DOTNET_CLI_UI_LANGUAGE=en because the SDK messages are localised.
//   - Feed text is data: package ids, versions and advisory ids pass anchored allow-lists, URLs are built from
//     the id with a fixed prefix (never copied), Markdown is escaped, and text echoed to the job log is
//     neutralised so a value cannot inject a `::workflow-command::`.
//   - The marker `<!-- dependency-audit: CVE-... GHSA-... EUVD-... -->` lists every id of an advisory; PRs 2 to 4
//     (skill, OSV/CVE.org/EUVD, KEV/EPSS) keep its shape.
// Requires: the .NET SDK pinned by global.json (C# 14 file-based app, no .csproj, AGENTS.md section 2).
#:property JsonSerializerIsReflectionEnabledByDefault=true
#pragma warning disable CA1305, CA1310, CA1859, CA1852, CA1307, CA1861

using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml.Linq;

if (args.Contains("--self-test")) return SelfTest.Run();

var parsed = Options.Parse(args);
if (parsed is null)
{
    Console.Error.WriteLine("Usage: dependency-audit.cs [--solution Encina.slnx] [--out dir] [--fail-on low|moderate|high|critical] [--outdated] [--no-restore] [--extras] | --self-test");
    return 2;
}

return Cli.Run(parsed, null);

static class Cli
{
    // Any failure before or after the audit (missing solution, bad --out, malformed files) is exit 2 with an attempt at a
    // minimal INCOMPLETE report: never an unhandled crash, never clean. The log summary comes before the write, so the
    // findings reach the log even when the report cannot be written.
    public static int Run(Options options, Func<string, AuditEnv>? makeEnv)
    {
        var now = TimeProvider.System.GetUtcNow();
        AuditReport? audited = null;
#pragma warning disable CA1031 // every failure must end as exit 2
        try
        {
            var solutionFull = Path.GetFullPath(options.Solution);
            if (!File.Exists(solutionFull)) throw new FileNotFoundException("solution not found: " + options.Solution);
            var baseDir = Path.GetDirectoryName(solutionFull)!;
            var projects = Inventory.ResolveProjects(solutionFull);
            var env = makeEnv?.Invoke(baseDir) ?? new AuditEnv(
                Dotnet: a => Tools.RunDotnet(a, baseDir),
                ReadText: p => File.Exists(p) ? File.ReadAllText(p) : null,
                Now: now,
                Log: Console.WriteLine);

            var extra = options.Extras ? Extras.Prepare(baseDir, projects) : null;
            audited = Auditor.Run(options, solutionFull, projects, env, extra);
            Report.LogSummary(audited, env.Log);
            Write(options.Out, audited);
            return audited.ExitCode;
        }
        catch (Exception e)
        {
            var reason = e.GetType().Name + ": " + Text.Neutralise(e.Message);
            Console.Error.WriteLine("INCOMPLETE: audit - " + reason);
            if (audited is not null) return 2; // the findings are already in the log; the write is what failed

            var minimal = new AuditReport { GeneratedAtUtc = now, Solution = Path.GetFileName(options.Solution), FailOn = options.FailOn, ExitCode = 2 };
            minimal.Failures.Add(new Failure("audit", reason));
            try { Write(options.Out, minimal); }
            catch (Exception w)
            {
                Console.Error.WriteLine("INCOMPLETE: the report could not be written (" + w.GetType().Name + ")");
            }
            return 2;
        }
#pragma warning restore CA1031
    }

    static void Write(string outDir, AuditReport report)
    {
        Directory.CreateDirectory(outDir);
        File.WriteAllText(Path.Combine(outDir, "dependency-audit.json"), Report.ToJson(report));
        File.WriteAllText(Path.Combine(outDir, "dependency-audit.md"), Report.ToMarkdown(report));
    }
}

// ---------------------------------------------------------------------------------------------------------------

sealed record Options(string Solution, string Out, string FailOn, bool Outdated, bool NoRestore, bool Extras = false)
{
    public static Options? Parse(string[] a)
    {
        string solution = "Encina.slnx", outDir = Path.Combine("artifacts", "dependency-audit"), failOn = "high";
        bool outdated = false, noRestore = false, extras = false;
        for (var i = 0; i < a.Length; i++)
        {
            switch (a[i])
            {
                case "--solution" when i + 1 < a.Length: solution = a[++i]; break;
                case "--out" when i + 1 < a.Length: outDir = a[++i]; break;
                case "--fail-on" when i + 1 < a.Length: failOn = a[++i].ToLowerInvariant(); break;
                case "--outdated": outdated = true; break;
                case "--no-restore": noRestore = true; break;
                case "--extras": extras = true; break;
                default: return null;
            }
        }
        if (failOn == "medium") failOn = "moderate";
        return Severity.IsKnown(failOn) ? new Options(solution, outDir, failOn, outdated, noRestore, extras) : null;
    }
}

sealed record Proc(int ExitCode, string Stdout, string Stderr);

sealed record AuditEnv(Func<IReadOnlyList<string>, Proc> Dotnet, Func<string, string?> ReadText, DateTimeOffset Now, Action<string> Log);

sealed record Failure(string Source, string Reason);

sealed record Problem(string Level, string Text, bool Nu1900 = false);

sealed record Vuln(string Severity, string? AdvisoryId);

// What --extras adds: a generated solution, its projects (full paths), the display names of the extras and the map from a
// generated project path (relative to the solution folder) to the file-based app it stands for; Failures are the
// sources that could not be read while discovering them.
sealed class ExtraTarget
{
    public string SolutionFull { get; init; } = "";
    public List<string> Projects { get; } = [];
    public List<string> ProjectDisplays { get; } = [];
    public List<string> FileAppDisplays { get; } = [];
    public Dictionary<string, string> Rename { get; } = new(StringComparer.Ordinal);
    public List<Failure> Failures { get; } = [];
}

sealed record Pkg(string Id, string Version, bool Direct, string Project, string? Latest, IReadOnlyList<Vuln> Vulns);

sealed class ListResult
{
    public List<Pkg> Packages { get; } = [];
    public List<Problem> Problems { get; } = [];
    public int ProjectsListed { get; set; }
    public int DroppedPackages { get; set; }
    public int RejectedFields { get; set; }
}

sealed class Finding
{
    public required string PackageId { get; init; }
    public required string Version { get; init; }
    public required string Severity { get; init; }
    public string? AdvisoryId { get; init; }
    public bool Direct { get; set; }
    public SortedSet<string> Projects { get; } = new(StringComparer.Ordinal);
    public string? Marker => AdvisoryId is null ? null : Ids.BuildMarker([AdvisoryId]);
    public string? Url => AdvisoryId is null ? null : Ids.UrlFor(AdvisoryId);
}

sealed record OutdatedRow(string Id, string Resolved, string Latest, bool Direct, int Projects);

sealed class AuditReport
{
    public DateTimeOffset GeneratedAtUtc { get; init; }
    public string Solution { get; init; } = "";
    public string FailOn { get; init; } = "high";
    public bool OutdatedRequested { get; init; }
    public int ProjectCount { get; set; }
    public bool ExtrasRequested { get; set; }
    public List<string> ExtraProjects { get; } = [];
    public List<string> ExtraFileApps { get; } = [];
    public List<string> InventoryPackages { get; } = [];
    public List<Finding> Findings { get; } = [];
    public List<OutdatedRow>? Outdated { get; set; }
    public List<Failure> Failures { get; } = [];
    public List<Problem> Problems { get; } = [];
    public int DroppedPackages { get; set; }
    public int RejectedFields { get; set; }
    public int ExitCode { get; set; }
    public string Status => Failures.Count > 0 ? "incomplete" : Findings.Count > 0 ? "findings" : "clean";
}

static class Severity
{
    public static bool IsKnown(string s) => s is "low" or "moderate" or "high" or "critical";

    // Unknown severity counts as High for the threshold: fail closed (AGENTS.md section 3).
    public static int Rank(string s) => s switch { "Low" => 1, "Moderate" => 2, "High" => 3, "Critical" => 4, _ => 3 };

    public static string Normalise(string? s) => s?.ToLowerInvariant() switch
    {
        "low" => "Low",
        "moderate" or "medium" => "Moderate",
        "high" => "High",
        "critical" => "Critical",
        _ => "Unknown",
    };

    public static int FailRank(string failOn) => Rank(Normalise(failOn));
}

static class Text
{
    // Feed text reaches the job log: drop control characters and workflow-command prefixes (`::`), cap the length.
    public static string Neutralise(string? s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var sb = new StringBuilder(s.Length);
        foreach (var c in s) sb.Append(char.IsControl(c) ? ' ' : c);
        var t = sb.ToString();
        while (t.Contains("::", StringComparison.Ordinal)) t = t.Replace("::", ":", StringComparison.Ordinal);
        while (t.Contains("##[", StringComparison.Ordinal)) t = t.Replace("##[", "#[", StringComparison.Ordinal);
        return t.Length > 200 ? t[..200] : t;
    }

    // Markdown for the report and the job summary: no markup, links, HTML or table breaks survive.
    public static string Md(string? s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var sb = new StringBuilder(s.Length + 8);
        foreach (var c in s)
        {
            if (char.IsControl(c)) { sb.Append(' '); continue; }
            if ("\\`*_{}[]()<>#+-.!|~$&:\"'=@^%".Contains(c)) sb.Append('\\');
            sb.Append(c);
        }
        return sb.ToString();
    }

    public static string NormalisePath(string path, string baseDir)
    {
        var p = path.Replace('\\', '/');
        var b = baseDir.Replace('\\', '/').TrimEnd('/') + "/";
        return p.StartsWith(b, StringComparison.OrdinalIgnoreCase) ? p[b.Length..] : p;
    }
}

static partial class Ids
{
    // Anchored with \z (not $, which also matches before a trailing newline).
    [GeneratedRegex(@"\A[A-Za-z0-9._-]+\z", RegexOptions.CultureInvariant)] private static partial Regex PackageRx();
    [GeneratedRegex(@"\A[0-9]+(\.[0-9]+){0,3}(-[0-9A-Za-z.-]+)?(\+[0-9A-Za-z.-]+)?\z", RegexOptions.CultureInvariant)] private static partial Regex VersionRx();
    [GeneratedRegex(@"\AGHSA(-[2-9cfghjmpqrvwx]{4}){3}\z", RegexOptions.CultureInvariant)] private static partial Regex GhsaRx();
    [GeneratedRegex(@"\ACVE-[0-9]{4}-[0-9]{4,19}\z", RegexOptions.CultureInvariant)] private static partial Regex CveRx();
    [GeneratedRegex(@"\AEUVD-[0-9]{4}-[0-9]{4,19}\z", RegexOptions.CultureInvariant)] private static partial Regex EuvdRx();
    [GeneratedRegex(@"\AMAL-[0-9]{4}-[0-9]{1,19}\z", RegexOptions.CultureInvariant)] private static partial Regex MalRx();
    [GeneratedRegex(@"\Ahttps://github\.com/advisories/(?<id>GHSA(-[2-9cfghjmpqrvwx]{4}){3})\z", RegexOptions.CultureInvariant)] private static partial Regex GhsaUrlRx();
    [GeneratedRegex(@"\A<!-- dependency-audit: (?<ids>[A-Za-z0-9 -]+) -->\z", RegexOptions.CultureInvariant)] private static partial Regex MarkerRx();

    [GeneratedRegex(@"\A[A-Za-z0-9._ /@+-]+\z", RegexOptions.CultureInvariant)] private static partial Regex ProjectPathRx();

    public static bool IsProjectPath(string? s) => s is not null && ProjectPathRx().IsMatch(s);
    public static bool IsPackageId(string? s) => s is not null && PackageRx().IsMatch(s);
    public static bool IsVersion(string? s) => s is not null && VersionRx().IsMatch(s);

    // Kind order of the marker: CVE, GHSA, EUVD, MAL (then ordinal inside a kind).
    public static int Kind(string id) =>
        CveRx().IsMatch(id) ? 0 : GhsaRx().IsMatch(id) ? 1 : EuvdRx().IsMatch(id) ? 2 : MalRx().IsMatch(id) ? 3 : -1;

    public static bool IsAdvisoryId(string? id) => id is not null && Kind(id) >= 0;

    // The SDK reports a GitHub advisory URL; only that exact shape yields an id.
    public static string? IdFromSdkUrl(string? url)
    {
        if (url is null) return null;
        var m = GhsaUrlRx().Match(url);
        return m.Success ? m.Groups["id"].Value : null;
    }

    public static string? UrlFor(string id) => Kind(id) switch
    {
        0 => "https://www.cve.org/CVERecord?id=" + id,
        1 => "https://github.com/advisories/" + id,
        2 => "https://euvd.enisa.europa.eu/vulnerability/" + id,
        3 => "https://osv.dev/vulnerability/" + id,
        _ => null,
    };

    public static string? BuildMarker(IEnumerable<string> ids)
    {
        var valid = ids.Where(IsAdvisoryId).Distinct(StringComparer.Ordinal)
            .OrderBy(Kind).ThenBy(i => i, StringComparer.Ordinal).ToList();
        return valid.Count == 0 ? null : "<!-- dependency-audit: " + string.Join(' ', valid) + " -->";
    }

    public static IReadOnlyList<string>? ParseMarker(string marker)
    {
        var m = MarkerRx().Match(marker);
        if (!m.Success) return null;
        var ids = m.Groups["ids"].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return ids.Length > 0 && ids.All(IsAdvisoryId) ? ids : null;
    }
}

static class Tools
{
    public static Proc RunDotnet(IReadOnlyList<string> a, string workDir)
    {
        var psi = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = workDir,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var x in a) psi.ArgumentList.Add(x);
        psi.Environment["DOTNET_CLI_UI_LANGUAGE"] = "en";
        psi.Environment["DOTNET_NOLOGO"] = "1";
        try
        {
            using var p = Process.Start(psi)!;
            var err = p.StandardError.ReadToEndAsync();
            var output = p.StandardOutput.ReadToEnd();
            p.WaitForExit();
            return new Proc(p.ExitCode, output, err.GetAwaiter().GetResult());
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return new Proc(-1, "", "could not start dotnet (" + e.GetType().Name + ")");
        }
    }
}

static class Inventory
{
    public static IReadOnlyList<string> ResolveProjects(string solutionFull)
    {
        var dir = Path.GetDirectoryName(solutionFull)!;
        var ext = Path.GetExtension(solutionFull).ToLowerInvariant();
        IEnumerable<string> rel = ext switch
        {
            ".slnx" => XDocument.Load(solutionFull).Descendants("Project")
                .Select(e => (string?)e.Attribute("Path")).OfType<string>(),
            ".sln" => Regex.Matches(File.ReadAllText(solutionFull), "\"([^\"]+\\.(?:cs|fs|vb)proj)\"")
                .Select(m => m.Groups[1].Value),
            _ => [Path.GetFileName(solutionFull)],
        };
        return rel.Where(p => p.EndsWith("proj", StringComparison.OrdinalIgnoreCase))
            .Select(p => Path.GetFullPath(Path.Combine(dir, p.Replace('\\', '/')))).Distinct().OrderBy(p => p, StringComparer.Ordinal).ToList();
    }

    // Reads obj/project.assets.json of every project; a project without one is a failure (restore first).
    public static (SortedSet<string> Packages, int Missing) Read(IReadOnlyList<string> projects, Func<string, string?> readText)
    {
        var packages = new SortedSet<string>(StringComparer.Ordinal);
        var missing = 0;
        foreach (var project in projects)
        {
            var assets = Path.Combine(Path.GetDirectoryName(project)!, "obj", "project.assets.json");
            var text = readText(assets);
            JsonNode? root = null;
            try { root = text is null ? null : JsonNode.Parse(text); } catch (JsonException) { }
            if (root?["libraries"] is not JsonObject libs) { missing++; continue; }
            foreach (var (key, value) in libs)
            {
                if (Parser.S(value?["type"]) != "package") continue;
                var slash = key.IndexOf('/');
                if (slash <= 0) continue;
                var id = key[..slash];
                var version = key[(slash + 1)..];
                if (Ids.IsPackageId(id) && Ids.IsVersion(version)) packages.Add(id + "@" + version);
            }
        }
        return (packages, missing);
    }
}

// --extras (#5516): the projects the solution does not list and the `#:package` directives of file-based apps.
static partial class Extras
{
    static readonly string[] SkippedDirs = [".git", ".claude", ".backup", "artifacts", "bin", "obj", "node_modules"];
    const string GeneratedDir = "dependency-audit-extras";

    [GeneratedRegex(@"\A#:package[ \t]+(?<id>[^\s@]+)(@(?<version>\S+))?[ \t]*\z", RegexOptions.CultureInvariant)] private static partial Regex DirectiveRx();

    static bool IsProject(string file) =>
        Path.GetExtension(file) is var e && (e.Equals(".csproj", StringComparison.OrdinalIgnoreCase) || e.Equals(".fsproj", StringComparison.OrdinalIgnoreCase) || e.Equals(".vbproj", StringComparison.OrdinalIgnoreCase));

    // A folder that cannot be listed is a failure of the extras source, and the walk goes on with the others.
    static void Walk(string dir, string baseDir, List<string> found, List<Failure> failures, Func<string, string[]> listFiles, Func<string, string[]> listDirs)
    {
        string[] files, subs;
        try { files = listFiles(dir); subs = listDirs(dir); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            failures.Add(new Failure("extras", Text.NormalisePath(dir, baseDir) + ": folder not readable (" + e.GetType().Name + ")"));
            return;
        }
        found.AddRange(files);
        foreach (var sub in subs)
        {
            if (SkippedDirs.Contains(Path.GetFileName(sub), StringComparer.OrdinalIgnoreCase)) continue;
            Walk(sub, baseDir, found, failures, listFiles, listDirs);
        }
    }

    // The directive block of a file-based app is the run of blank, comment and `#` lines before the first code line.
    // Returns the packages, or null with a reason when a `#:package` line cannot be read.
    public static (List<(string Id, string? Version)> Packages, string? Error) ReadDirectives(IEnumerable<string> lines)
    {
        var packages = new List<(string, string?)>();
        var inBlock = false;
        foreach (var raw in lines)
        {
            var line = raw.Trim().TrimStart('\uFEFF');
            while (true) // strip every block comment of the line, however many
            {
                if (inBlock)
                {
                    var close = line.IndexOf("*/", StringComparison.Ordinal);
                    if (close < 0) { line = ""; break; }
                    inBlock = false;
                    line = line[(close + 2)..].Trim();
                }
                if (!line.StartsWith("/*", StringComparison.Ordinal)) break;
                var end = line.IndexOf("*/", 2, StringComparison.Ordinal);
                if (end < 0) { inBlock = true; line = ""; break; }
                line = line[(end + 2)..].Trim();
            }
            if (line.Length == 0 || line.StartsWith("//", StringComparison.Ordinal)) continue;
            if (!line.StartsWith('#')) break;
            if (!line.StartsWith("#:package", StringComparison.Ordinal)) continue;
            var m = DirectiveRx().Match(line);
            var id = m.Success ? m.Groups["id"].Value : null;
            var version = m.Success && m.Groups["version"].Success ? m.Groups["version"].Value : null;
            if (!Ids.IsPackageId(id) || (version is not null && !Ids.IsVersion(version)))
                return (packages, "unreadable #:package directive (id and version must be plain; a floating version is not auditable)");
            packages.Add((id!, version));
        }
        // A comment that never closes before the file ends hides everything after it: not auditable, so an error.
        return inBlock ? (packages, "unclosed block comment before the directives") : (packages, null);
    }

    public static ExtraTarget? Prepare(string baseDir, IReadOnlyList<string> solutionProjects, Func<string, string[]>? listFiles = null, Func<string, string[]>? listDirs = null)
    {
        var generated = Path.Combine(baseDir, "artifacts", GeneratedDir);
        var target = new ExtraTarget { SolutionFull = Path.Combine(generated, "extras.slnx") };
        var inSolution = new HashSet<string>(solutionProjects.Select(Path.GetFullPath), StringComparer.OrdinalIgnoreCase);
        var apps = new List<(string Display, List<(string Id, string? Version)> Packages)>();

        var all = new List<string>();
        Walk(baseDir, baseDir, all, target.Failures, listFiles ?? Directory.GetFiles, listDirs ?? Directory.GetDirectories);
        foreach (var file in all.OrderBy(f => f, StringComparer.Ordinal))
        {
            var display = Text.NormalisePath(file, baseDir);
            if (IsProject(file))
            {
                if (inSolution.Contains(Path.GetFullPath(file))) continue;
                target.Projects.Add(file);
                target.ProjectDisplays.Add(display);
            }
            else if (file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    var (packages, error) = ReadDirectives(File.ReadLines(file));
                    if (error is not null) target.Failures.Add(new Failure("extras", display + ": " + error));
                    else if (packages.Count > 0) apps.Add((display, packages));
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    target.Failures.Add(new Failure("extras", display + ": unreadable (" + e.GetType().Name + ")"));
                }
            }
        }
        if (target.Projects.Count == 0 && apps.Count == 0) return target.Failures.Count > 0 ? target : null;

        if (Directory.Exists(generated)) Directory.Delete(generated, true);
        Directory.CreateDirectory(generated);
        for (var i = 0; i < apps.Count; i++)
        {
            var stem = new string(Path.GetFileNameWithoutExtension(apps[i].Display).Select(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' ? c : '_').ToArray());
            // fileapp-<i>-<stem>: the project name never equals a package id (Serilog.cs with #:package Serilog is NU1108).
            var name = "fileapp-" + i + "-" + stem;
            var dir = Path.Combine(generated, "fileapps", name);
            Directory.CreateDirectory(dir);
            var project = Path.Combine(dir, name + ".csproj");
            File.WriteAllText(project, ProjectXml(apps[i].Packages));
            target.Projects.Add(project);
            target.ProjectDisplays.Add(apps[i].Display);
            target.FileAppDisplays.Add(apps[i].Display);
            target.Rename[Text.NormalisePath(project, baseDir)] = apps[i].Display;
        }
        var slnx = new XElement("Solution", target.Projects.Select(p =>
            new XElement("Project", new XAttribute("Path", Path.GetRelativePath(generated, p).Replace('\\', '/')))));
        File.WriteAllText(target.SolutionFull, new XDocument(slnx).ToString());
        return target;
    }

    // A version-less PackageReference takes its version from Directory.Packages.props, as the file-based app does. A
    // pinned one is a VersionOverride: with central package management (on in this repository) a Version attribute is
    // NU1008. The target framework comes from Directory.Build.props, the same one the file-based app builds with.
    public static string ProjectXml(IEnumerable<(string Id, string? Version)> packages) =>
        new XDocument(new XElement("Project", new XAttribute("Sdk", "Microsoft.NET.Sdk"),
            new XElement("ItemGroup", packages.Select(p =>
            {
                var e = new XElement("PackageReference", new XAttribute("Include", p.Id));
                if (p.Version is not null) e.Add(new XAttribute("VersionOverride", p.Version));
                return e;
            })))).ToString();
}

static class Parser
{
    // A string scalar or null: a number, object or array in a string field is ignored, never an exception.
    public static string? S(JsonNode? n) => n is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

    // Parses the JSON of `dotnet list package ... --format json`. Throws FormatException on unreadable JSON.
    public static ListResult Parse(string json, string baseDir)
    {
        JsonNode? root;
        try { root = JsonNode.Parse(json); } catch (JsonException) { throw new FormatException("unreadable JSON"); }
        if (root is not JsonObject obj) throw new FormatException("unexpected shape: root is not an object");
        // Fail closed on a shape this code does not know: an unexpected output must never read as clean.
        if (obj["version"] is not JsonValue ver || !ver.TryGetValue<int>(out var versionNumber) || versionNumber != 1)
            throw new FormatException("unsupported or missing JSON version (expected 1)");
        if (obj["projects"] is not JsonArray) throw new FormatException("no projects array");

        var result = new ListResult();
        foreach (var p in Objects(obj["problems"], "problems"))
        {
            var rawText = S(p["text"]) ?? "";
            result.Problems.Add(new Problem((S(p["level"]) ?? "").ToLowerInvariant(), Text.Neutralise(rawText), rawText.Contains("NU1900", StringComparison.Ordinal)));
        }

        foreach (var project in Objects(obj["projects"], "projects"))
        {
            result.ProjectsListed++;
            var path = Text.NormalisePath(S(project["path"]) ?? "", baseDir);
            if (!Ids.IsProjectPath(path)) { path = "(unrecognised project path)"; result.RejectedFields++; }
            foreach (var fw in Objects(project["frameworks"], "frameworks"))
            {
                ReadList(fw["topLevelPackages"], true, path, result);
                ReadList(fw["transitivePackages"], false, path, result);
            }
        }
        return result;
    }

    // An absent node is empty; a node of another type, or an entry that is not an object, is a failure.
    static IEnumerable<JsonObject> Objects(JsonNode? node, string what)
    {
        if (node is null) return [];
        if (node is not JsonArray array) throw new FormatException("unexpected shape: " + what + " is not an array");
        return array.Select(e => e as JsonObject ?? throw new FormatException("unexpected shape: an entry of " + what + " is not an object")).ToList();
    }

    static void ReadList(JsonNode? node, bool direct, string project, ListResult result)
    {
        foreach (var p in Objects(node, "packages"))
        {
            var id = S(p["id"]);
            var version = S(p["resolvedVersion"]);
            if (!Ids.IsPackageId(id) || !Ids.IsVersion(version)) { result.DroppedPackages++; continue; }

            var latest = S(p["latestVersion"]);
            if (latest is not null && !Ids.IsVersion(latest)) { latest = null; result.RejectedFields++; }

            var vulns = new List<Vuln>();
            foreach (var v in Objects(p["vulnerabilities"], "vulnerabilities"))
            {
                var url = S(v["advisoryurl"]);
                var advisory = Ids.IdFromSdkUrl(url);
                if (advisory is null) result.RejectedFields++;
                var raw = S(v["severity"]);
                var severity = Severity.Normalise(raw);
                if (severity == "Unknown" && raw is not null) result.RejectedFields++;
                vulns.Add(new Vuln(severity, advisory));
            }
            result.Packages.Add(new Pkg(id!, version!, direct, project, latest, vulns));
        }
    }
}

static class Auditor
{
    const string RestoreProperty = "-p:WarningsNotAsErrors=NU1901%3BNU1902%3BNU1903%3BNU1904";

    // One audit target: the solution, plus the generated solution of --extras. Failures of the extras say so.
    sealed record Target(string Prefix, string Solution, IReadOnlyList<string> Projects, IReadOnlyDictionary<string, string> Rename);

    public static AuditReport Run(Options o, string solutionFull, IReadOnlyList<string> projects, AuditEnv env, ExtraTarget? extra = null)
    {
        var baseDir = Path.GetDirectoryName(solutionFull)!.Replace('\\', '/');
        var report = new AuditReport
        {
            GeneratedAtUtc = env.Now,
            Solution = Path.GetFileName(solutionFull),
            FailOn = o.FailOn,
            OutdatedRequested = o.Outdated,
            ExtrasRequested = o.Extras,
        };
        var targets = new List<Target> { new("", solutionFull, projects, new Dictionary<string, string>()) };
        if (extra is not null)
        {
            report.Failures.AddRange(extra.Failures);
            report.ExtraProjects.AddRange(extra.ProjectDisplays.Except(extra.FileAppDisplays));
            report.ExtraFileApps.AddRange(extra.FileAppDisplays);
            if (extra.Projects.Count > 0) targets.Add(new("extras: ", extra.SolutionFull, extra.Projects, extra.Rename));
        }
        var allProjects = targets.SelectMany(t => t.Projects).ToList();
        report.ProjectCount = allProjects.Count;

        if (!o.NoRestore)
        {
            foreach (var t in targets)
            {
                var restore = env.Dotnet(["restore", t.Solution, RestoreProperty]);
                if (restore.ExitCode != 0)
                    report.Failures.Add(new Failure("restore", t.Prefix + "dotnet restore exited " + restore.ExitCode + ": " + FirstLine(restore)));
            }
            if (report.Failures.Any(f => f.Source == "restore")) return Finish(report);
        }

        var (packages, missing) = Inventory.Read(allProjects, env.ReadText);
        report.InventoryPackages.AddRange(packages);
        if (missing > 0) report.Failures.Add(new Failure("inventory", missing + " project(s) without a readable obj/project.assets.json (restore first)"));
        if (allProjects.Count > 0 && packages.Count == 0 && missing == 0) report.Failures.Add(new Failure("inventory", "no resolved package found for a solution with projects"));

        var vulnerablePackages = new List<Pkg>();
        var outdatedPackages = new List<Pkg>();
        var outdatedOk = true;
        foreach (var t in targets)
        {
            var parsed = Evaluate(List(env, t.Solution, "--vulnerable", "--include-transitive"), t.Projects.Count, baseDir, "dotnet-list-vulnerable", report, t.Prefix);
            if (parsed is not null)
            {
                report.Problems.AddRange(parsed.Problems);
                report.DroppedPackages += parsed.DroppedPackages;
                report.RejectedFields += parsed.RejectedFields;
                if (parsed.DroppedPackages > 0) report.Failures.Add(new Failure("dotnet-list-vulnerable", t.Prefix + parsed.DroppedPackages + " package(s) dropped by the id and version allow-lists"));
                vulnerablePackages.AddRange(parsed.Packages.Select(p => Renamed(p, t)));
            }

            if (!report.OutdatedRequested) continue;
            var outdated = Evaluate(List(env, t.Solution, "--outdated"), t.Projects.Count, baseDir, "dotnet-list-outdated", report, t.Prefix);
            if (outdated is null) { outdatedOk = false; continue; }
            report.DroppedPackages += outdated.DroppedPackages;
            report.RejectedFields += outdated.RejectedFields;
            if (outdated.DroppedPackages > 0) report.Failures.Add(new Failure("dotnet-list-outdated", t.Prefix + outdated.DroppedPackages + " package(s) dropped by the id and version allow-lists"));
            outdatedPackages.AddRange(outdated.Packages.Select(p => Renamed(p, t)));
        }
        report.Findings.AddRange(Group(vulnerablePackages));
        if (report.OutdatedRequested && outdatedOk) report.Outdated = Table(outdatedPackages);
        return Finish(report);
    }

    // A generated project stands for the file-based app it was made from.
    static Pkg Renamed(Pkg p, Target t) => t.Rename.TryGetValue(p.Project, out var shown) ? p with { Project = shown } : p;

    // `dotnet list package` never gets -p: (it prints its help text); the property belongs to restore only.
    static Proc List(AuditEnv env, string solution, params string[] mode) =>
        env.Dotnet(["list", solution, "package", .. mode, "--format", "json", "--no-restore"]);

    static ListResult? Evaluate(Proc proc, int projectCount, string baseDir, string source, AuditReport report, string prefix = "")
    {
        if (proc.ExitCode != 0)
        {
            report.Failures.Add(new Failure(source, prefix + "dotnet list exited " + proc.ExitCode + ": " + FirstLine(proc)));
            return null;
        }
        if (string.IsNullOrWhiteSpace(proc.Stdout))
        {
            report.Failures.Add(new Failure(source, prefix + "empty output"));
            return null;
        }
        ListResult parsed;
        try { parsed = Parser.Parse(proc.Stdout, baseDir); }
        catch (FormatException e)
        {
            report.Failures.Add(new Failure(source, prefix + e.Message));
            return null;
        }
        // Fail closed: only an explicit warning is a note, and NU1900 (the vulnerability source could not be read)
        // is a failure whatever its level.
        foreach (var problem in parsed.Problems.Where(p => p.Level != "warning" || p.Nu1900))
            report.Failures.Add(new Failure(source, prefix + "problem of level " + (problem.Level.Length == 0 ? "unknown" : Text.Neutralise(problem.Level)) + ": " + problem.Text));
        // The SDK lists every project, also one with no packages (checked on SDK 11.0.101), so a shortfall is a failure.
        if (parsed.ProjectsListed < projectCount)
            report.Failures.Add(new Failure(source, prefix + parsed.ProjectsListed + " of " + projectCount + " projects listed"));
        return parsed;
    }

    static IEnumerable<Finding> Group(IEnumerable<Pkg> packages)
    {
        var map = new Dictionary<string, Finding>(StringComparer.Ordinal);
        foreach (var p in packages)
        foreach (var v in p.Vulns)
        {
            var key = p.Id + "@" + p.Version + "|" + (v.AdvisoryId ?? "no-id:" + v.Severity);
            if (!map.TryGetValue(key, out var f))
                map[key] = f = new Finding { PackageId = p.Id, Version = p.Version, Severity = v.Severity, AdvisoryId = v.AdvisoryId };
            f.Direct |= p.Direct;
            f.Projects.Add(p.Project);
        }
        return map.Values.OrderByDescending(f => Severity.Rank(f.Severity)).ThenBy(f => f.PackageId, StringComparer.Ordinal)
            .ThenBy(f => f.Version, StringComparer.Ordinal).ThenBy(f => f.AdvisoryId, StringComparer.Ordinal);
    }

    static List<OutdatedRow> Table(IEnumerable<Pkg> packages) =>
        packages.Where(p => p.Latest is not null && p.Latest != p.Version)
            .GroupBy(p => (p.Id, p.Version, Latest: p.Latest!))
            .Select(g => new OutdatedRow(g.Key.Id, g.Key.Version, g.Key.Latest, g.Any(x => x.Direct), g.Select(x => x.Project).Distinct().Count()))
            .OrderBy(r => r.Id, StringComparer.Ordinal).ThenBy(r => r.Resolved, StringComparer.Ordinal).ToList();

    static string FirstLine(Proc p)
    {
        var lines = (p.Stderr + "\n" + p.Stdout).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var line = lines.FirstOrDefault(l => l.Contains("error", StringComparison.OrdinalIgnoreCase)) ?? lines.LastOrDefault() ?? "";
        return Text.Neutralise(line);
    }

    public static int ExitFor(AuditReport r)
    {
        if (r.Failures.Count > 0) return 2;
        var threshold = Severity.FailRank(r.FailOn);
        // An Unknown severity counts at every threshold (fail closed).
        return r.Findings.Any(f => f.Severity == "Unknown" || Severity.Rank(f.Severity) >= threshold) ? 1 : 0;
    }

    static AuditReport Finish(AuditReport r)
    {
        r.ExitCode = ExitFor(r);
        return r;
    }
}

static class Report
{
    static readonly JsonSerializerOptions Indented = new() { WriteIndented = true, NewLine = "\n" };

    public static string ToJson(AuditReport r)
    {
        var root = new JsonObject
        {
            ["schemaVersion"] = 1,
            ["generatedAtUtc"] = r.GeneratedAtUtc.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture),
            ["solution"] = r.Solution,
            ["failOn"] = r.FailOn,
            ["status"] = r.Status,
            ["exitCode"] = r.ExitCode,
            ["sources"] = new JsonArray(Sources(r).Select(s => (JsonNode)new JsonObject { ["name"] = s.Name, ["status"] = s.Status, ["detail"] = s.Detail }).ToArray()),
            ["inventory"] = new JsonObject
            {
                ["projects"] = r.ProjectCount,
                ["extrasRequested"] = r.ExtrasRequested,
                ["extraProjects"] = new JsonArray(r.ExtraProjects.Select(p => (JsonNode)JsonValue.Create(p)!).ToArray()),
                ["extraFileApps"] = new JsonArray(r.ExtraFileApps.Select(p => (JsonNode)JsonValue.Create(p)!).ToArray()),
                ["packages"] = new JsonArray(r.InventoryPackages.Select(p => (JsonNode)JsonValue.Create(p)!).ToArray()),
            },
            ["findings"] = new JsonArray(r.Findings.Select(f => (JsonNode)new JsonObject
            {
                ["packageId"] = f.PackageId,
                ["version"] = f.Version,
                ["severity"] = f.Severity,
                ["direct"] = f.Direct,
                ["advisoryId"] = f.AdvisoryId,
                ["advisoryUrl"] = f.Url,
                ["marker"] = f.Marker,
                ["projects"] = new JsonArray(f.Projects.Select(p => (JsonNode)JsonValue.Create(p)!).ToArray()),
            }).ToArray()),
            ["outdated"] = r.Outdated is null ? null : new JsonArray(r.Outdated.Select(o => (JsonNode)new JsonObject
            {
                ["packageId"] = o.Id, ["resolvedVersion"] = o.Resolved, ["latestVersion"] = o.Latest, ["direct"] = o.Direct, ["projects"] = o.Projects,
            }).ToArray()),
            ["problems"] = new JsonArray(r.Problems.Select(p => (JsonNode)new JsonObject { ["level"] = p.Level, ["text"] = p.Text }).ToArray()),
            ["droppedPackages"] = r.DroppedPackages,
            ["rejectedFields"] = r.RejectedFields,
        };
        return root.ToJsonString(Indented) + "\n";
    }

    static IEnumerable<(string Name, string Status, string Detail)> Sources(AuditReport r)
    {
        var names = new List<string> { "restore", "inventory", "dotnet-list-vulnerable" };
        if (r.OutdatedRequested) names.Add("dotnet-list-outdated");
        if (r.ExtrasRequested) names.Add("extras");
        names.AddRange(r.Failures.Select(f => f.Source).Where(s => !names.Contains(s)).Distinct(StringComparer.Ordinal));
        foreach (var n in names)
        {
            // The extras source also fails when a restore or list of the extras failed (their reasons start with "extras: ").
            var failures = r.Failures.Where(f => f.Source == n || (n == "extras" && f.Reason.StartsWith("extras: ", StringComparison.Ordinal))).Select(f => f.Reason).ToList();
            yield return (n, failures.Count == 0 ? "ok" : "failed", string.Join("; ", failures));
        }
    }

    public static string ToMarkdown(AuditReport r)
    {
        var sb = new StringBuilder();
        sb.Append("# Dependency audit\n\n");
        sb.Append("Solution ").Append(Text.Md(r.Solution)).Append(", generated ")
            .Append(r.GeneratedAtUtc.UtcDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)).Append(" UTC, fail on **")
            .Append(r.FailOn).Append("** or above, ").Append(r.ProjectCount).Append(" projects, ")
            .Append(r.InventoryPackages.Count).Append(" resolved packages.\n\n");
        sb.Append("**Status: ").Append(r.Status.ToUpperInvariant()).Append("** (exit ").Append(r.ExitCode).Append(")\n\n");

        foreach (var f in r.Failures)
            sb.Append("- INCOMPLETE: ").Append(Text.Md(f.Source)).Append(" - ").Append(Text.Md(f.Reason)).Append('\n');
        if (r.Failures.Count > 0) sb.Append('\n');

        sb.Append("## Coverage\n\n");
        if (r.ExtrasRequested)
        {
            sb.Append("Also audited, outside the solution: ").Append(r.ExtraProjects.Count).Append(" project(s) and ")
                .Append(r.ExtraFileApps.Count).Append(" file-based app(s) with `#:package` references");
            var extras = r.ExtraProjects.Concat(r.ExtraFileApps).Select(Text.Md).ToList();
            sb.Append(extras.Count == 0 ? ".\n" : ": " + string.Join(", ", extras) + ".\n");
            sb.Append("Not covered: folders the scan skips (.git, .claude, .backup, artifacts, bin, obj, node_modules), `#:sdk`, `#:project` and `#:property` directives, the .NET tools (`.config/dotnet-tools.json` and the `dotnet tool install` steps of the workflows), which are NuGet packages no project lists, and the non-NuGet sources (Docker images, GitHub Actions).\n\n");
        }
        else sb.Append("Not covered: projects outside the solution and the `#:package` references of file-based apps (run with `--extras`).\n\n");

        sb.Append("## Vulnerable packages\n\n");
        if (r.Findings.Count == 0) sb.Append(r.Failures.Count > 0 ? "None read (the audit is incomplete).\n\n" : "None.\n\n");
        else
        {
            sb.Append("| Severity | Package | Version | Direct | Advisory | Projects |\n| --- | --- | --- | --- | --- | --- |\n");
            foreach (var f in r.Findings)
            {
                var advisory = f.AdvisoryId is null ? "no recognised advisory id" : "[" + Text.Md(f.AdvisoryId) + "](" + f.Url + ")";
                var shown = f.Projects.Take(5).Select(Text.Md).ToList();
                var projects = string.Join("<br>", shown) + (f.Projects.Count > 5 ? "<br>+" + (f.Projects.Count - 5) + " more" : "");
                sb.Append("| ").Append(f.Severity).Append(" | ").Append(Text.Md(f.PackageId)).Append(" | ").Append(Text.Md(f.Version)).Append(" | ")
                    .Append(f.Direct ? "yes" : "transitive").Append(" | ").Append(advisory).Append(" | ").Append(projects).Append(" |\n");
            }
            sb.Append("\nMarkers for the issue of each advisory:\n\n");
            foreach (var f in r.Findings.Where(f => f.Marker is not null))
                sb.Append("- ").Append(Text.Md(f.PackageId)).Append(' ').Append(Text.Md(f.Version)).Append(": `").Append(f.Marker).Append("`\n");
            sb.Append('\n');
        }

        if (r.OutdatedRequested)
        {
            sb.Append("## Outdated packages (report only, no issue)\n\n");
            if (r.Outdated is null) sb.Append("Not read (the audit is incomplete).\n\n");
            else if (r.Outdated.Count == 0) sb.Append("None.\n\n");
            else
            {
                sb.Append("| Package | Resolved | Latest | Direct | Projects |\n| --- | --- | --- | --- | --- |\n");
                foreach (var o in r.Outdated)
                    sb.Append("| ").Append(Text.Md(o.Id)).Append(" | ").Append(Text.Md(o.Resolved)).Append(" | ").Append(Text.Md(o.Latest)).Append(" | ")
                        .Append(o.Direct ? "yes" : "transitive").Append(" | ").Append(o.Projects).Append(" |\n");
                sb.Append('\n');
            }
        }

        var warnings = r.Problems.Where(p => p.Level != "error").ToList();
        if (warnings.Count > 0 || r.DroppedPackages > 0 || r.RejectedFields > 0)
        {
            sb.Append("## Notes\n\n");
            foreach (var p in warnings) sb.Append("- ").Append(Text.Md(p.Level)).Append(": ").Append(Text.Md(p.Text)).Append('\n');
            if (r.DroppedPackages > 0) sb.Append("- ").Append(r.DroppedPackages).Append(" package entries were dropped by the id and version allow-lists.\n");
            if (r.RejectedFields > 0) sb.Append("- ").Append(r.RejectedFields).Append(" feed fields (advisory URL, severity or latest version) were rejected by the allow-lists.\n");
        }
        return sb.ToString();
    }

    public static void LogSummary(AuditReport r, Action<string> log)
    {
        foreach (var f in r.Failures) log("INCOMPLETE: " + Text.Neutralise(f.Source) + " - " + Text.Neutralise(f.Reason));
        foreach (var f in r.Findings)
            log("[" + f.Severity + "] " + Text.Neutralise(f.PackageId) + " " + Text.Neutralise(f.Version) + " " + (f.AdvisoryId ?? "no-id") + (f.Direct ? " (direct)" : " (transitive)"));
        log("dependency-audit: " + r.Status + ", " + r.Findings.Count + " finding(s), " + r.Failures.Count + " failure(s), exit " + r.ExitCode);
    }
}

static class SelfTest
{
    static int checks, failed;

    static void Check(string name, bool ok)
    {
        checks++;
        if (ok) return;
        failed++;
        Console.Error.WriteLine("FAIL: " + name);
    }

    static string FixtureDir()
    {
        var entry = AppContext.GetData("EntryPointFilePath") as string ?? Path.Combine("tools", "ai", "dependency-audit.cs");
        return Path.Combine(Path.GetDirectoryName(Path.GetFullPath(entry))!, "dependency-audit", "fixtures");
    }

    const string Assets = "{\"libraries\":{\"Newtonsoft.Json/12.0.1\":{\"type\":\"package\"},\"Serilog/3.1.0\":{\"type\":\"package\"},\"A/1.0.0\":{\"type\":\"project\"}}}";
    static readonly string[] Projects = ["C:/repo/src/A/A.csproj", "C:/repo/tests/B/B.csproj"];
    static readonly DateTimeOffset Fixed = new(2026, 12, 22, 4, 23, 0, TimeSpan.Zero);

    sealed record Outcome(AuditReport Report, List<IReadOnlyList<string>> Calls, List<string> Log);

    const string SecondProject = "{\"path\":\"C:/repo/tests/B/B.csproj\"}";
    const string TwoProjects = "{\"path\":\"C:/repo/src/A/A.csproj\"}," + SecondProject;

    // Restore succeeds and `dotnet list` answers the given JSON.
    static Outcome Inline(string listJson, string failOn = "high") => Execute(Opts(failOn),a => a[0] == "restore" ? new Proc(0, "", "") : new Proc(0, listJson, ""));

    static bool Reason(Outcome o, string prefix) => o.Report.Failures.Any(f => f.Reason.StartsWith(prefix, StringComparison.Ordinal));

    static Outcome Execute(Options o, Func<IReadOnlyList<string>, Proc> dotnet, IReadOnlyList<string>? projects = null, Func<string, string?>? read = null, ExtraTarget? extra = null)
    {
        var calls = new List<IReadOnlyList<string>>();
        var log = new List<string>();
        var env = new AuditEnv(a => { calls.Add(a); return dotnet(a); }, read ?? (_ => Assets), Fixed, log.Add);
        var report = Auditor.Run(o, "C:/repo/Encina.slnx", projects ?? Projects, env, extra);
        Report.LogSummary(report, log.Add);
        return new Outcome(report, calls, log);
    }

    static Func<IReadOnlyList<string>, Proc> Fake(string dir, string list, string? outdated = null) => a =>
    {
        if (a[0] == "restore") return new Proc(0, "", "");
        var file = a.Contains("--outdated") ? outdated : list;
        return new Proc(0, file is null ? "" : File.ReadAllText(Path.Combine(dir, file)), "");
    };

    static Options Opts(string failOn = "high", bool outdated = false) => new("C:/repo/Encina.slnx", "unused", failOn, outdated, false);

    // The CLI wrapper: a failure before or after the audit is exit 2 with a minimal INCOMPLETE report in both files.
    static void CliChecks()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "dependency-audit-selftest-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(tmp);
            var good = Path.Combine(tmp, "good.slnx");
            File.WriteAllText(good, "<Solution><Project Path=\"src/A/A.csproj\" /></Solution>");
            var bad = Path.Combine(tmp, "bad.slnx");
            File.WriteAllText(bad, "<Solution><Project");
            var fine = new Proc(0, "{\"version\":1,\"projects\":[{\"path\":\"x\"}]}", "");

            var malformedOut = Path.Combine(tmp, "out1");
            var code1 = Cli.Run(Opts() with { Solution = bad, Out = malformedOut }, null);
            Check("malformed .slnx exits 2 and writes an INCOMPLETE report",
                code1 == 2 && File.Exists(Path.Combine(malformedOut, "dependency-audit.json")) && File.ReadAllText(Path.Combine(malformedOut, "dependency-audit.md")).Contains("INCOMPLETE"));

            var unreadableOut = Path.Combine(tmp, "out2");
            var code2 = Cli.Run(Opts() with { Solution = good, Out = unreadableOut, NoRestore = true },
                _ => new AuditEnv(_ => fine, _ => throw new IOException("denied"), Fixed, _ => { }));
            var json2 = JsonNode.Parse(File.ReadAllText(Path.Combine(unreadableOut, "dependency-audit.json")))!;
            Check("unreadable assets file exits 2 and writes an INCOMPLETE report naming the failing source",
                code2 == 2 && (string)json2["status"]! == "incomplete"
                && json2["sources"]!.AsArray().Any(s => (string)s!["name"]! == "audit" && (string)s["status"]! == "failed"));

            var missingOut = Path.Combine(tmp, "out3");
            var code3 = Cli.Run(Opts() with { Solution = Path.Combine(tmp, "missing.slnx"), Out = missingOut }, null);
            Check("a missing solution exits 2 and writes an INCOMPLETE report",
                code3 == 2 && File.ReadAllText(Path.Combine(missingOut, "dependency-audit.md")).Contains("solution not found"));

            // The audit succeeds but the report cannot be written: exit 2, and the findings are already in the log.
            var withFinding = new Proc(0, "{\"version\":1,\"projects\":[{\"path\":\"x\",\"frameworks\":[{\"topLevelPackages\":[{\"id\":\"P\",\"resolvedVersion\":\"1.0.0\",\"vulnerabilities\":[{\"severity\":\"High\",\"advisoryurl\":\"https://github.com/advisories/GHSA-5crp-9r3c-p9vr\"}]}]}]}]}", "");
            var logged = new List<string>();
            var blocked = Path.Combine(tmp, "file-not-dir");
            File.WriteAllText(blocked, "x");
            var code4 = Cli.Run(Opts() with { Solution = good, Out = Path.Combine(blocked, "sub") },
                _ => new AuditEnv(_ => withFinding, _ => Assets, Fixed, logged.Add));
            Check("an unwritable report folder exits 2 after logging the findings", code4 == 2 && logged.Any(l => l.StartsWith("[High] P 1.0.0")));

            // An --out that raises ArgumentException (NUL character) is also exit 2, with or without a successful audit.
            var code5 = Cli.Run(Opts() with { Solution = good, Out = "bad\0out" }, _ => new AuditEnv(_ => withFinding, _ => Assets, Fixed, _ => { }));
            var code6 = Cli.Run(Opts() with { Solution = Path.Combine(tmp, "missing.slnx"), Out = "bad\0out" }, null);
            Check("an invalid --out path exits 2", code5 == 2 && code6 == 2);
        }
        finally
        {
            try { Directory.Delete(tmp, true); } catch (IOException) { }
        }
    }

    const string ExtraSolution = "C:/repo/artifacts/dependency-audit-extras/extras.slnx";
    const string GeneratedProject = "C:/repo/artifacts/dependency-audit-extras/fileapps/0-x/x.csproj";
    const string CleanMain = "{\"version\":1,\"projects\":[{\"path\":\"C:/repo/src/A/A.csproj\"},{\"path\":\"C:/repo/tests/B/B.csproj\"}]}";
    const string VulnerableExtra = "{\"version\":1,\"projects\":[{\"path\":\"" + GeneratedProject + "\",\"frameworks\":[{\"topLevelPackages\":[{\"id\":\"Newtonsoft.Json\",\"resolvedVersion\":\"12.0.1\",\"vulnerabilities\":[{\"severity\":\"High\",\"advisoryurl\":\"https://github.com/advisories/GHSA-5crp-9r3c-p9vr\"}]}]}]}]}";

    static ExtraTarget AppExtra()
    {
        var extra = new ExtraTarget { SolutionFull = ExtraSolution };
        extra.Projects.Add(GeneratedProject);
        extra.ProjectDisplays.Add("tools/x.cs");
        extra.FileAppDisplays.Add("tools/x.cs");
        extra.Rename["artifacts/dependency-audit-extras/fileapps/0-x/x.csproj"] = "tools/x.cs";
        return extra;
    }

    // The main solution is clean; the extras solution answers `extraList` (or the given Proc for restore/list).
    static Func<IReadOnlyList<string>, Proc> ExtraFake(string extraList, int extraRestoreExit = 0) => a =>
    {
        var isExtra = a.Contains(ExtraSolution);
        if (a[0] == "restore") return new Proc(isExtra ? extraRestoreExit : 0, "", isExtra && extraRestoreExit != 0 ? "error: boom" : "");
        return new Proc(0, isExtra ? extraList : CleanMain, "");
    };

    // --extras (#5516): projects outside the solution and `#:package` directives are audited, and an unreadable source is exit 2.
    static void ExtrasChecks()
    {
        Check("Options: --extras is parsed and off by default", Options.Parse(["--extras"])!.Extras && !Options.Parse([])!.Extras);

        var (packages, error) = Extras.ReadDirectives(["#!/usr/bin/env dotnet", "// c", "#:package A.B@1.2.3", "", "#:package C", "#pragma warning disable X", "using System;", "#:package Late@1.0.0"]);
        Check("#:package directives are read from the leading block only, with and without a version",
            error is null && packages.Count == 2 && packages[0] == ("A.B", "1.2.3") && packages[1] == ("C", null));
        var block = Extras.ReadDirectives(["/* a", "multi-line */", "#:package A@1.0.0"]);
        var blockTail = Extras.ReadDirectives(["/* c */ #:package B@2.0.0"]);
        Check("a block comment before the directives is skipped, and an unclosed one is an error",
            block.Error is null && block.Packages.Count == 1 && blockTail.Packages.Count == 1 && Extras.ReadDirectives(["/* never closed", "#:package A@1.0.0"]).Error is not null);
        Check("several block comments on one line are all stripped",
            Extras.ReadDirectives(["/* a */ /* b */ #:package X@1.0.0"]) is { Error: null, Packages.Count: 1 });
        Check("an unreadable #:package directive is an error, never skipped",
            new[] { "#:package A@*", "#:package", "#:package a;b@1", "#:package A@1 x" }.All(l => Extras.ReadDirectives([l]).Error is not null));
        Check("the generated project carries the references and leaves a missing version to Directory.Packages.props",
            Extras.ProjectXml([("A.B", "1.2.3"), ("C", null)]) is var xml && xml.Contains("Include=\"A.B\" VersionOverride=\"1.2.3\"") && !xml.Contains(" Version=") && xml.Contains("<PackageReference Include=\"C\" />"));

        var tmp = Path.Combine(Path.GetTempPath(), "dependency-audit-selftest-extras-" + Guid.NewGuid().ToString("N"));
        try
        {
            void Put(string rel, string text)
            {
                var p = Path.Combine(tmp, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(p)!);
                File.WriteAllText(p, text);
            }
            Put("src/A/A.csproj", "<Project />");
            Put("bench/B/B.csproj", "<Project />");
            Put("tools/x.cs", "#:package Newtonsoft.Json@12.0.1\nusing System;\n");
            Put("tools/plain.cs", "using System;\n");
            Put("src/late.cs", "using System;\n#:package Late@1.0.0\n");
            Put("artifacts/skip.cs", "#:package Skipped@1.0.0\n");
            Put(".claude/wt/y.cs", "#:package Skipped@1.0.0\n");
            Put(".backup/old/old.csproj", "<Project />");
            var extra = Extras.Prepare(tmp, [Path.Combine(tmp, "src", "A", "A.csproj")])!;
            Check("Prepare finds the project outside the solution and the file-based app, and skips excluded folders and late directives",
                extra.ProjectDisplays.SequenceEqual(["bench/B/B.csproj", "tools/x.cs"]) && extra.FileAppDisplays.SequenceEqual(["tools/x.cs"]) && extra.Failures.Count == 0);
            var slnx = File.ReadAllText(extra.SolutionFull);
            Check("Prepare writes the generated solution with both projects and maps the generated project to the app",
                slnx.Contains("../../bench/B/B.csproj") && slnx.Contains("fileapps/fileapp-0-x/fileapp-0-x.csproj") && extra.Rename.Values.SequenceEqual(["tools/x.cs"])
                && File.ReadAllText(extra.Projects[1]).Contains("Newtonsoft.Json"));
            Check("a pinned version goes through the generated project as VersionOverride, and the project name is not the package id",
                File.ReadAllText(extra.Projects[1]).Contains("Include=\"Newtonsoft.Json\" VersionOverride=\"12.0.1\"") && Path.GetFileName(extra.Projects[1]).StartsWith("fileapp-", StringComparison.Ordinal));

            // A folder that cannot be listed is a failure of the extras, and the rest of the scan goes on.
            var sub = Path.Combine(tmp, "tools");
            var unlistable = Extras.Prepare(tmp, [Path.Combine(tmp, "src", "A", "A.csproj")],
                listDirs: d => d == sub ? throw new UnauthorizedAccessException("denied") : Directory.GetDirectories(d));
            Check("an unreadable folder is a failure of the extras source and the scan continues",
                unlistable is not null && unlistable.Failures.Count == 1 && unlistable.Failures[0].Source == "extras" && unlistable.Failures[0].Reason == "tools: folder not readable (UnauthorizedAccessException)"
                && unlistable.ProjectDisplays.Contains("bench/B/B.csproj"));

            Put("tools/bad.cs", "#:package Bad@*\n");
            var bad = Extras.Prepare(tmp, [Path.Combine(tmp, "src", "A", "A.csproj")])!;
            Check("an unreadable directive in a file-based app is a failure of the extras source",
                bad.Failures.Count == 1 && bad.Failures[0].Source == "extras" && bad.Failures[0].Reason.StartsWith("tools/bad.cs: unreadable #:package"));
            var empty = Path.Combine(tmp, "empty");
            Directory.CreateDirectory(empty);
            Check("a folder with no extras gives no target", Extras.Prepare(empty, []) is null);
        }
        finally
        {
            try { Directory.Delete(tmp, true); } catch (IOException) { }
        }

        var found = Execute(Opts() with { Extras = true }, ExtraFake(VulnerableExtra), extra: AppExtra());
        Check("a vulnerable #:package reference makes the run red and names the app",
            found.Report.ExitCode == 1 && found.Report.Findings.Count == 1 && found.Report.Findings[0].Projects.SequenceEqual(["tools/x.cs"]));
        Check("extras are restored and listed as a second solution, and counted",
            found.Calls.Count(c => c[0] == "restore") == 2 && found.Calls.Count(c => c[0] == "list" && c.Contains(ExtraSolution)) == 1 && found.Report.ProjectCount == 3);
        var blind = Execute(Opts(), ExtraFake(VulnerableExtra));
        Check("without the extras the same advisory is not seen (the gap this closes)", blind.Report.ExitCode == 0 && blind.Report.Findings.Count == 0);
        var md = Report.ToMarkdown(found.Report);
        Check("the report names what is audited and what is not covered",
            md.Contains("tools/x\\.cs") && md.Contains("Not covered: folders the scan skips") && Report.ToMarkdown(blind.Report).Contains("run with `--extras`")
            && JsonNode.Parse(Report.ToJson(found.Report))!["inventory"]!["extraFileApps"]!.AsArray().Count == 1);
        var shortfall = Execute(Opts() with { Extras = true }, ExtraFake("{\"version\":1,\"projects\":[]}"), extra: AppExtra());
        Check("a shortfall in the extras listing exits 2 and says it is the extras", shortfall.Report.ExitCode == 2 && Reason(shortfall, "extras: 0 of 1 projects listed"));
        var restoreFailed = Execute(Opts() with { Extras = true }, ExtraFake(VulnerableExtra, 1), extra: AppExtra());
        Check("a failed restore of the extras exits 2", restoreFailed.Report.ExitCode == 2 && Reason(restoreFailed, "extras: dotnet restore exited 1"));
        Check("a failed restore of the extras marks the extras source failed in the report",
            JsonNode.Parse(Report.ToJson(restoreFailed.Report))!["sources"]!.AsArray().Any(s => (string)s!["name"]! == "extras" && (string)s["status"]! == "failed"));
        // --no-restore: the generated projects have no assets file, so the run cannot read them and is exit 2.
        var noRestore = Execute(Opts() with { Extras = true, NoRestore = true }, ExtraFake(CleanMain), read: p => p.Contains("dependency-audit-extras") ? null : Assets, extra: AppExtra());
        Check("--extras with --no-restore exits 2", noRestore.Report.ExitCode == 2 && Reason(noRestore, "1 project(s) without a readable obj/project.assets.json"));
        var unreadable = AppExtra();
        unreadable.Failures.Add(new Failure("extras", "tools/bad.cs: unreadable #:package directive"));
        var withFailure = Execute(Opts() with { Extras = true }, ExtraFake(VulnerableExtra), extra: unreadable);
        Check("an unreadable extras source exits 2 even when everything else is clean", withFailure.Report.ExitCode == 2 && Reason(withFailure, "tools/bad.cs: unreadable"));
    }

    public static int Run()
    {
        var dir = FixtureDir();
        if (!Directory.Exists(dir)) { Console.Error.WriteLine("FAIL: fixtures not found at " + Text.Neutralise(dir)); return 1; }

        // Fixtures parse; transitive flag; dedupe; severity order.
        var vuln = Execute(Opts(), Fake(dir, "vulnerable.json"));
        var findings = vuln.Report.Findings;
        Check("vulnerable fixture: 3 deduplicated findings", findings.Count == 3);
        Check("severity order High, Moderate, Low", findings.Select(f => f.Severity).SequenceEqual(["High", "Moderate", "Low"]));
        Check("direct flag from topLevelPackages", findings[0].PackageId == "Newtonsoft.Json" && findings[0].Direct);
        Check("transitive flag from transitivePackages", !findings[1].Direct && !findings[2].Direct);
        Check("same advisory in two projects and two frameworks is one finding with both projects", findings[0].Projects.Count == 2);
        Check("prerelease and build suffix version accepted", findings[2].Version == "2.1.0-beta.1+build5");
        Check("project paths are made relative to the solution", findings[0].Projects.Contains("src/A/A.csproj"));
        Check("inventory read from project.assets.json", vuln.Report.InventoryPackages.SequenceEqual(["Newtonsoft.Json@12.0.1", "Serilog@3.1.0"]));

        // --fail-on and exit codes.
        Check("--fail-on high with a High finding exits 1", vuln.Report.ExitCode == 1);
        Check("--fail-on critical with no Critical exits 0", Execute(Opts("critical"), Fake(dir, "vulnerable.json")).Report.ExitCode == 0);
        Check("--fail-on low exits 1", Execute(Opts("low"), Fake(dir, "vulnerable.json")).Report.ExitCode == 1);
        Check("Options: medium is moderate, junk is refused", Options.Parse(["--fail-on", "medium"])?.FailOn == "moderate" && Options.Parse(["--fail-on", "bad"]) is null && Options.Parse(["--nope"]) is null);
        Check("clean list exits 0", Execute(Opts(), a => a[0] == "restore" ? new Proc(0, "", "") : new Proc(0, "{\"version\":1,\"projects\":[{\"path\":\"C:/repo/src/A/A.csproj\"},{\"path\":\"C:/repo/tests/B/B.csproj\"}]}", "")).Report.ExitCode == 0);
        var shortfall = Inline("{\"version\":1,\"projects\":[{\"path\":\"C:/repo/src/A/A.csproj\"}]}");
        Check("fewer projects listed than the solution has exits 2 with its reason", shortfall.Report.ExitCode == 2 && Reason(shortfall, "1 of 2 projects listed"));
        CliChecks();

        // A failure is never clean.
        Check("restore failure exits 2", Execute(Opts(), a => new Proc(a[0] == "restore" ? 1 : 0, "", "boom")).Report.ExitCode == 2);
        Check("list failure exits 2", Execute(Opts(), a => a[0] == "restore" ? new Proc(0, "", "") : new Proc(1, "", "boom")).Report.ExitCode == 2);
        var empty = Execute(Opts(), a => new Proc(0, "  \n", ""));
        Check("empty output for a solution with projects exits 2 with its reason", empty.Report.ExitCode == 2 && empty.Report.Status == "incomplete" && Reason(empty, "empty output"));
        Check("unreadable JSON exits 2 with its reason", Reason(Inline("{not json"), "unreadable JSON") && Inline("{not json").Report.ExitCode == 2);
        var problems = Execute(Opts(), Fake(dir, "problems.json"));
        Check("a problems entry of level error exits 2 with its reason", problems.Report.ExitCode == 2 && Reason(problems, "problem of level error") && problems.Log.Any(l => l.StartsWith("INCOMPLETE: dotnet-list-vulnerable")));
        var numeric = Inline("{\"version\":1,\"projects\":[{\"path\":1,\"frameworks\":[{\"topLevelPackages\":[{\"id\":\"X\",\"resolvedVersion\":1}]}]}," + SecondProject + "]}");
        Check("numeric scalar in a string field does not crash and drops the package", numeric.Report.ExitCode == 2 && Reason(numeric, "1 package(s) dropped"));
        var nu1900 = Inline("{\"version\":1,\"problems\":[{\"level\":\"warning\",\"text\":\"NU1900: Error occurred\"}],\"projects\":[" + TwoProjects + "]}");
        Check("NU1900 warning is a failure with its reason", nu1900.Report.ExitCode == 2 && nu1900.Report.Failures.Count == 1 && Reason(nu1900, "problem of level warning: NU1900"));
        var noLevel = Inline("{\"version\":1,\"problems\":[{\"text\":\"x\"}],\"projects\":[" + TwoProjects + "]}");
        Check("a problem without level is a failure with its reason", noLevel.Report.ExitCode == 2 && noLevel.Report.Failures.Count == 1 && Reason(noLevel, "problem of level unknown"));
        var longText = Inline("{\"version\":1,\"problems\":[{\"level\":\"warning\",\"text\":\"" + new string('x', 250) + " NU1900 late\"}],\"projects\":[" + TwoProjects + "]}");
        Check("NU1900 beyond character 200 is still found (checked before truncation)", longText.Report.ExitCode == 2 && longText.Report.Failures.Count == 1);
        Check("##[ is removed until none is left", Text.Neutralise("###[error]x") == "#[error]x" && !Text.Neutralise("#####[a]").Contains("##["));

        // An unexpected shape is a failure, never an empty (clean) result.
        var noVersion = Inline("{\"projects\":[" + TwoProjects + "]}");
        var otherVersion = Inline("{\"version\":2,\"projects\":[" + TwoProjects + "]}");
        Check("a missing or other JSON version exits 2", noVersion.Report.ExitCode == 2 && Reason(noVersion, "unsupported or missing JSON version") && otherVersion.Report.ExitCode == 2 && Reason(otherVersion, "unsupported or missing JSON version"));
        Check("a root that is not an object exits 2", Inline("[1]").Report.ExitCode == 2);
        foreach (var (name, listJson) in new (string, string)[]
        {
            ("frameworks not an array", "{\"version\":1,\"projects\":[{\"path\":\"C:/repo/src/A/A.csproj\",\"frameworks\":{}}," + SecondProject + "]}"),
            ("topLevelPackages not an array", "{\"version\":1,\"projects\":[{\"path\":\"C:/repo/src/A/A.csproj\",\"frameworks\":[{\"topLevelPackages\":\"x\"}]}," + SecondProject + "]}"),
            ("vulnerabilities not an array", "{\"version\":1,\"projects\":[{\"path\":\"C:/repo/src/A/A.csproj\",\"frameworks\":[{\"topLevelPackages\":[{\"id\":\"P\",\"resolvedVersion\":\"1.0.0\",\"vulnerabilities\":{}}]}]}," + SecondProject + "]}"),
            ("problems not an array", "{\"version\":1,\"problems\":{},\"projects\":[" + TwoProjects + "]}"),
            ("a framework entry that is not an object", "{\"version\":1,\"projects\":[{\"path\":\"C:/repo/src/A/A.csproj\",\"frameworks\":[1]}," + SecondProject + "]}"),
            ("a package entry that is not an object", "{\"version\":1,\"projects\":[{\"path\":\"C:/repo/src/A/A.csproj\",\"frameworks\":[{\"transitivePackages\":[\"x\"]}]}," + SecondProject + "]}"),
            ("a vulnerability entry that is not an object", "{\"version\":1,\"projects\":[{\"path\":\"C:/repo/src/A/A.csproj\",\"frameworks\":[{\"topLevelPackages\":[{\"id\":\"P\",\"resolvedVersion\":\"1.0.0\",\"vulnerabilities\":[7]}]}]}," + SecondProject + "]}"),
            ("a project entry that is not an object", "{\"version\":1,\"projects\":[" + TwoProjects + ",3]}"),
        })
        {
            var shape = Inline(listJson);
            Check("unexpected shape exits 2: " + name, shape.Report.ExitCode == 2 && Reason(shape, "unexpected shape"));
        }
        Check("the fixtures carry version 1", new[] { "vulnerable.json", "problems.json", "outdated.json", "hostile.json" }.All(f => (int?)JsonNode.Parse(File.ReadAllText(Path.Combine(dir, f)))!["version"] == 1));

        // --fail-on low: a Low-only finding fails at low and passes at high.
        var lowOnly = "{\"version\":1,\"projects\":[{\"path\":\"C:/repo/src/A/A.csproj\",\"frameworks\":[{\"topLevelPackages\":[{\"id\":\"P\",\"resolvedVersion\":\"1.0.0\",\"vulnerabilities\":[{\"severity\":\"Low\",\"advisoryurl\":\"https://github.com/advisories/GHSA-fjpm-2h3q-qcvx\"}]}]}]}," + SecondProject + "]}";
        Check("a Low-only finding exits 1 at --fail-on low and 0 at --fail-on high", Inline(lowOnly, "low").Report.ExitCode == 1 && Inline(lowOnly, "high").Report.ExitCode == 0 && Inline(lowOnly).Report.Findings.Count == 1);
        var plainWarning =Inline("{\"version\":1,\"problems\":[{\"level\":\"warning\",\"text\":\"x\"}],\"projects\":[" + TwoProjects + "]}");
        Check("a plain warning problem stays a note (exit 0)", plainWarning.Report.ExitCode == 0 && plainWarning.Report.Failures.Count == 0);
        Check("Unknown severity fails at --fail-on critical", Execute(Opts("critical"), Fake(dir, "hostile.json")).Report.Findings.Any(f => f.Severity == "Unknown") && Auditor.ExitFor(new AuditReport { FailOn = "critical", Findings = { new Finding { PackageId = "X", Version = "1", Severity = "Unknown" } } }) == 1);
        Check("a warning problem is a note, not a failure", problems.Report.Problems.Count(p => p.Level == "warning") == 1 && problems.Report.Failures.Count == 1);
        Check("a project without assets file exits 2", Execute(Opts(), Fake(dir, "vulnerable.json"), read: _ => null).Report.ExitCode == 2);
        Check("a failed run still lists what it found", Execute(Opts(), Fake(dir, "vulnerable.json"), read: _ => null).Report.Findings.Count == 3);
        Check("--no-restore skips restore", Execute(Opts() with { NoRestore = true }, Fake(dir, "vulnerable.json")).Calls.All(c => c[0] != "restore"));

        // Call shape: the property goes to restore only.
        var calls = vuln.Calls;
        var list = calls.Single(c => c[0] == "list");
        Check("-p: is never passed to dotnet list", calls.Where(c => c[0] == "list").All(c => c.All(x => !x.StartsWith("-p:") && !x.StartsWith("/p:") && x != "--property")));
        Check("restore carries the NuGetAudit property", calls.Single(c => c[0] == "restore").Any(x => x.StartsWith("-p:WarningsNotAsErrors=NU1901")));
        Check("list shape: vulnerable, transitive, json, no-restore", new[] { "--vulnerable", "--include-transitive", "--format", "json", "--no-restore" }.All(list.Contains));

        // Hostile feed text.
        var hostile = Execute(Opts(), Fake(dir, "hostile.json"));
        var md = Report.ToMarkdown(hostile.Report);
        var json = Report.ToJson(hostile.Report);
        Check("hostile package id and version dropped", hostile.Report.DroppedPackages == 2 && hostile.Report.Findings.All(f => f.PackageId == "Another.Package"));
        Check("dropped package is the only failure (exit 2)", hostile.Report.ExitCode == 2 && hostile.Report.Failures.Count == 1 && Reason(hostile, "2 package(s) dropped"));
        Check("hostile URL gives no advisory id, finding kept", hostile.Report.Findings.Count == 2 && hostile.Report.Findings.All(f => f.AdvisoryId is null && f.Url is null && f.Marker is null));
        Check("unknown severity ranks as High and is shown Unknown", hostile.Report.Findings.Any(f => f.Severity == "Unknown") && Severity.Rank("Unknown") == Severity.Rank("High"));
        Check("no foreign URL or markup reaches the findings, the report or the log", !md.Contains("evil.example") && !JsonNode.Parse(json)!["findings"]!.ToJsonString().Contains("evil.example")
            && !hostile.Log.Any(l => l.Contains("evil.example")) && !md.Contains("<b>"));
        Check("hostile project path is replaced", hostile.Report.Findings.All(f => f.Projects.SequenceEqual(["(unrecognised project path)"])));
        Check("no workflow command reaches the log", hostile.Log.All(l => !l.Contains("::")));
        Check("rejected feed fields are counted", hostile.Report.RejectedFields >= 3);
        Check("Neutralise strips :: and control characters", Text.Neutralise("a::error::b\nc\u001b") == "a:error:b c ");
        Check("Md escapes links, HTML, tables and newlines", Text.Md("[x](y)<b>|\n") == "\\[x\\]\\(y\\)\\<b\\>\\| ");
        Check("ids: version, package and advisory allow-lists anchored", Ids.IsVersion("1.2.3") && Ids.IsVersion("1.0.0-beta.1+b5") && !Ids.IsVersion("1.2.3\n") && !Ids.IsVersion("1.2.3 ") && !Ids.IsVersion("1.2.3.4.5") && !Ids.IsPackageId("a b") && !Ids.IsPackageId("a\n")
            && Ids.IsAdvisoryId("CVE-2026-142212") && Ids.IsAdvisoryId("EUVD-2026-1234") && Ids.IsAdvisoryId("MAL-2026-1") && !Ids.IsAdvisoryId("GHSA-aaaa-bbbb-cccc") && !Ids.IsAdvisoryId("CVE-2026-1234\n"));
        Check("URLs are built from the id with a fixed prefix", Ids.UrlFor("GHSA-5crp-9r3c-p9vr") == "https://github.com/advisories/GHSA-5crp-9r3c-p9vr" && Ids.UrlFor("not an id") is null);

        // Marker.
        var marker = Ids.BuildMarker(["GHSA-5crp-9r3c-p9vr", "EUVD-2026-1234", "CVE-2026-142212", "CVE-2026-142212", "bad --> id"]);
        Check("marker format: CVE, GHSA, EUVD order, deduplicated, bad ids dropped", marker == "<!-- dependency-audit: CVE-2026-142212 GHSA-5crp-9r3c-p9vr EUVD-2026-1234 -->");
        Check("marker round-trips", Ids.ParseMarker(marker!)!.SequenceEqual(["CVE-2026-142212", "GHSA-5crp-9r3c-p9vr", "EUVD-2026-1234"]));
        Check("marker parse rejects an injected id and no ids", Ids.ParseMarker("<!-- dependency-audit: CVE-2026-1 -->") is null && Ids.ParseMarker("<!-- dependency-audit: x -->") is null && Ids.BuildMarker(["x"]) is null);
        Check("finding marker is built from its id", findings[0].Marker == "<!-- dependency-audit: GHSA-5crp-9r3c-p9vr -->");

        // Outdated: only from --outdated or the weekly cron, never red.
        var outdated = Execute(Opts(outdated: true), Fake(dir, "vulnerable.json", "outdated.json"));
        Check("outdated fixture parses to a table", outdated.Report.Outdated is { Count: 2 } t && t[0].Id == "Newtonsoft.Json" && t[0].Latest == "13.0.4" && t[0].Projects == 2 && t[0].Direct);
        Check("outdated is not requested by default", vuln.Report.Outdated is null && vuln.Calls.All(c => !c.Contains("--outdated")));
        Check("the app has no schedule switch: --outdated is the only one", Options.Parse(["--outdated"])!.Outdated && !Options.Parse([])!.Outdated);
        Check("outdated failure exits 2", Execute(Opts(outdated: true), a => a.Contains("--outdated") ? new Proc(1, "", "x") : Fake(dir, "vulnerable.json")(a)).Report.ExitCode == 2);

        // Stable report: same input, any project order, same bytes.
        var again = Execute(Opts(outdated: true), Fake(dir, "vulnerable.json", "outdated.json"), projects: [.. Projects.Reverse()]);
        Check("report is stable across runs", Report.ToJson(outdated.Report) == Report.ToJson(again.Report) && Report.ToMarkdown(outdated.Report) == Report.ToMarkdown(again.Report));
        Check("report JSON parses and has the schema fields", JsonNode.Parse(Report.ToJson(vuln.Report)) is JsonObject o && (int)o["schemaVersion"]! == 1 && (string)o["status"]! == "findings" && o["findings"]!.AsArray().Count == 3);

        ExtrasChecks();

        Console.WriteLine(failed == 0 ? "dependency-audit self-test: OK (" + checks + " checks)" : "dependency-audit self-test: FAILED (" + failed + " of " + checks + " checks)");
        return failed == 0 ? 0 : 1;
    }
}

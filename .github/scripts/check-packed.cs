// check-packed.cs — Fails when a packable project has no .nupkg in the artifacts folder (#2858).
//
// The project set is every *.csproj under src/ (a glob, so it follows the tree) plus
// tools/Encina.Security.ABAC.Cli (the encina-eel dotnet tool). Each project of the set whose
// -getProperty:IsPackable prints true must have exactly {PackageId}.{PackageVersion}.nupkg directly
// in the artifacts folder. A .nupkg that matches no such project also fails, because the publish step
// pushes artifacts/*.nupkg. Clean the folder before packing: a leftover package counts as unexpected.
//
// Usage:
//   dotnet run --file .github/scripts/check-packed.cs -- [--root <repo root>] [--artifacts <dir>]
//   dotnet run --file .github/scripts/check-packed.cs -- --self-test
//
// The repository root is --root, otherwise the nearest ancestor of the current directory that holds
// Encina.slnx, otherwise the current directory. --artifacts defaults to <root>/artifacts.
//
// Exit codes: 0 the packed set is complete and has nothing else; 1 a package is missing or
// unexpected, a project could not be evaluated, or the set is empty (never a vacuous pass);
// 2 invalid arguments.
// Requires: .NET 10+ (C# 14 file-based app).
#pragma warning disable CA1305, CA1310, CA1859, CA1852

using System.Diagnostics;
using System.Text.Json;

string? rootArg = null;
string? artifactsArg = null;
var selfTest = false;

for (var i = 0; i < args.Length; i++)
{
    if (args[i] == "--self-test") selfTest = true;
    else if (args[i] == "--root" && i + 1 < args.Length) rootArg = args[++i];
    else if (args[i] == "--artifacts" && i + 1 < args.Length) artifactsArg = args[++i];
    else
    {
        Console.Error.WriteLine($"Unknown or incomplete argument: {args[i]}");
        return 2;
    }
}

if (selfTest) return SelfTest();

var root = Path.GetFullPath(rootArg ?? FindRoot(Directory.GetCurrentDirectory()));
var artifacts = Path.GetFullPath(artifactsArg ?? Path.Combine(root, "artifacts"));
var result = Check(root, artifacts);

foreach (var p in result.Errors) Console.Error.WriteLine($"ERROR: {p}");
foreach (var m in result.Missing) Console.Error.WriteLine($"MISSING: {m}");
foreach (var u in result.Unexpected) Console.Error.WriteLine($"UNEXPECTED: {u}");

if (result.Passed)
{
    Console.WriteLine($"OK: {result.Expected} packable project(s), each with its package in '{artifacts}'.");
    return 0;
}

Console.Error.WriteLine(
    $"FAILED: {result.Expected} packable project(s); {result.Missing.Count} missing, "
    + $"{result.Unexpected.Count} unexpected, {result.Errors.Count} error(s).");
return 1;

static string FindRoot(string start)
{
    for (var dir = new DirectoryInfo(start); dir is not null; dir = dir.Parent)
    {
        if (File.Exists(Path.Combine(dir.FullName, "Encina.slnx"))) return dir.FullName;
    }

    return start;
}

static CheckResult Check(string root, string artifacts)
{
    var errors = new List<string>();
    var projects = new List<string>();

    var src = Path.Combine(root, "src");
    if (Directory.Exists(src))
    {
        projects.AddRange(Directory.GetFiles(src, "*.csproj", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal));
    }

    if (projects.Count == 0) errors.Add($"no *.csproj under '{src}'.");

    var tool = Path.Combine(root, "tools", "Encina.Security.ABAC.Cli", "Encina.Security.ABAC.Cli.csproj");
    if (File.Exists(tool)) projects.Add(tool);
    else errors.Add($"the shipped tool project '{tool}' does not exist.");

    var evaluated = new Evaluation[projects.Count];
    Parallel.For(0, projects.Count, new ParallelOptions { MaxDegreeOfParallelism = 4 },
        i => evaluated[i] = Evaluate(projects[i]));

    // Package file name to the project that must produce it.
    var expected = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    foreach (var e in evaluated)
    {
        var name = Path.GetRelativePath(root, e.Project).Replace('\\', '/');
        if (e.Error is not null)
        {
            errors.Add($"{name} could not be evaluated: {e.Error}");
        }
        else if (e.PackageFile is not null && !expected.TryAdd(e.PackageFile, name))
        {
            errors.Add($"{name} and {expected[e.PackageFile]} both produce {e.PackageFile}.");
        }
    }

    if (expected.Count == 0) errors.Add("no packable project found; nothing was checked.");

    var packed = Directory.Exists(artifacts)
        ? Directory.GetFiles(artifacts)
            .Where(f => f.EndsWith(".nupkg", StringComparison.OrdinalIgnoreCase))
            .Select(f => Path.GetFileName(f))
            .ToHashSet(StringComparer.OrdinalIgnoreCase)
        : [];

    var missing = expected.Where(p => !packed.Contains(p.Key))
        .Select(p => $"{p.Value} (expected {p.Key})")
        .Order(StringComparer.Ordinal)
        .ToList();
    var unexpected = packed.Where(f => !expected.ContainsKey(f))
        .Order(StringComparer.Ordinal)
        .ToList();

    return new CheckResult(expected.Count, missing, unexpected, errors);
}

// Asks MSBuild for the evaluated values, so Directory.Build.props and csproj overrides both count.
static Evaluation Evaluate(string project)
{
    try
    {
        var psi = new ProcessStartInfo("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            WorkingDirectory = Path.GetDirectoryName(project)!,
        };
        psi.ArgumentList.Add("msbuild");
        psi.ArgumentList.Add(project);
        psi.ArgumentList.Add("-nologo");
        psi.ArgumentList.Add("-nodeReuse:false");
        psi.ArgumentList.Add("-property:Configuration=Release");
        psi.ArgumentList.Add("-getProperty:IsPackable,PackageId,PackageVersion");
        using var proc = Process.Start(psi);
        if (proc is null) return new Evaluation(project, null, "dotnet did not start.");

        var stderr = proc.StandardError.ReadToEndAsync();
        var stdout = proc.StandardOutput.ReadToEnd();
        proc.WaitForExit();
        if (proc.ExitCode != 0)
        {
            return new Evaluation(project, null, $"exit {proc.ExitCode}: {stdout.Trim()} {stderr.Result.Trim()}");
        }

        using var json = JsonDocument.Parse(stdout);
        var properties = json.RootElement.GetProperty("Properties");
        string Get(string name) => properties.GetProperty(name).GetString() ?? "";

        if (!Get("IsPackable").Equals("true", StringComparison.OrdinalIgnoreCase))
        {
            return new Evaluation(project, null, null);
        }

        var id = Get("PackageId");
        // NuGet leaves build metadata (+...) out of the file name.
        var version = Get("PackageVersion").Split('+')[0];
        return id.Length == 0 || version.Length == 0
            ? new Evaluation(project, null, "PackageId or PackageVersion is empty.")
            : new Evaluation(project, $"{id}.{version}.nupkg", null);
    }
    catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or JsonException or KeyNotFoundException)
    {
        return new Evaluation(project, null, $"{ex.GetType().Name}: {ex.Message}");
    }
}

static int SelfTest()
{
    var failures = 0;
    var tmp = Path.Combine(Path.GetTempPath(), "check-packed-" + Guid.NewGuid().ToString("N"));

    static void Project(string root, string folder, string name, bool packable)
    {
        var d = Path.Combine(root, folder, name);
        Directory.CreateDirectory(d);
        File.WriteAllText(
            Path.Combine(d, name + ".csproj"),
            $"<Project><PropertyGroup><IsPackable>{(packable ? "true" : "false")}</IsPackable>"
            + $"<PackageId>{name}</PackageId><PackageVersion>1.0.0-test</PackageVersion></PropertyGroup></Project>");
    }

    void Case(string name, string[] files, Func<CheckResult, bool> verify)
    {
        var dir = Path.Combine(tmp, "artifacts-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        foreach (var f in files) File.WriteAllText(Path.Combine(dir, f), "");
        var r = Check(tmp, dir);
        var ok = verify(r);
        Console.WriteLine($"{(ok ? "PASS" : "FAIL")}: {name}");
        if (ok) return;
        failures++;
        foreach (var line in r.Errors.Concat(r.Missing).Concat(r.Unexpected)) Console.WriteLine($"  {line}");
    }

    try
    {
        Project(tmp, "src", "Fake.A", packable: true);
        Project(tmp, "src", "Fake.A.Sub", packable: true);
        Project(tmp, "src", "Fake.NotShipped", packable: false);
        Project(tmp, "tools", "Encina.Security.ABAC.Cli", packable: true);

        const string A = "Fake.A.1.0.0-test.nupkg";
        const string Sub = "Fake.A.Sub.1.0.0-test.nupkg";
        const string Tool = "Encina.Security.ABAC.Cli.1.0.0-test.nupkg";

        Case("a complete set passes", [A, Sub, Tool],
            r => r.Passed && r.Expected == 3);
        Case("a missing package is detected and named", [A, Tool],
            r => !r.Passed && r.Missing is [var m] && m.StartsWith("src/Fake.A.Sub/", StringComparison.Ordinal));
        Case("the tool package is required", [A, Sub],
            r => !r.Passed && r.Missing is [var m] && m.StartsWith("tools/", StringComparison.Ordinal));
        Case("an unexpected package is reported", [A, Sub, Tool, "Fake.NotShipped.1.0.0-test.nupkg"],
            r => !r.Passed && r.Missing.Count == 0 && r.Unexpected is ["Fake.NotShipped.1.0.0-test.nupkg"]);
        Case("a package of another version does not count", ["Fake.A.0.9.0.nupkg", Sub, Tool],
            r => !r.Passed && r.Missing.Count == 1 && r.Unexpected.Count == 1);

        File.WriteAllText(Path.Combine(tmp, "src", "Fake.A", "Fake.A.csproj"), "<Project>");
        Case("a project that cannot be evaluated fails", [A, Sub, Tool],
            r => !r.Passed && r.Errors.Any(e => e.Contains("could not be evaluated", StringComparison.Ordinal)));

        Directory.Delete(Path.Combine(tmp, "src"), recursive: true);
        Case("an empty project set fails", [Tool],
            r => !r.Passed && r.Errors.Count > 0);
    }
    finally
    {
        try { Directory.Delete(tmp, recursive: true); } catch (IOException) { }
    }

    Console.WriteLine(failures == 0 ? "Self-test passed." : $"Self-test failed: {failures} case(s).");
    return failures == 0 ? 0 : 1;
}

internal sealed record Evaluation(string Project, string? PackageFile, string? Error);

internal sealed record CheckResult(int Expected, List<string> Missing, List<string> Unexpected, List<string> Errors)
{
    public bool Passed => Missing.Count == 0 && Unexpected.Count == 0 && Errors.Count == 0;
}

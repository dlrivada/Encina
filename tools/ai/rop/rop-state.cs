#:property TreatWarningsAsErrors=false
#:property RunAnalyzers=false
#:property PublishAot=false
#:property JsonSerializerIsReflectionEnabledByDefault=true
// rop-state.cs - migration state generator for the ROP union migration (T00a, #4604; parent #3667).
// Derives the migrated ("done") set from the git tree, builds the set M of packages that compile on
// their own, and emits the solution filters and exclusion properties the branch CI builds with.
// See rop-migration/README.md. Run from the repository root:
//   dotnet run --file tools/ai/rop/rop-state.cs -- [options]
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

var cli = Cli.Parse(args);
if (cli.ContainsKey("--help")) { Console.WriteLine(Cli.Usage); return 0; }
if (cli.ContainsKey("--self-test")) return SelfTest.Run();
var root = Cli.Norm(cli.GetValueOrDefault("--root", "."));
var opts = new Options(root, cli.GetValueOrDefault("--base", "origin/main"), cli.ContainsKey("--worktree"),
    Cli.Norm(cli.GetValueOrDefault("--out", Path.Combine(root, "artifacts", "rop"))), cli.ContainsKey("--no-restore"),
    int.Parse(cli.GetValueOrDefault("--fixpoint", "0")),
    cli.GetValueOrDefault("--force-out", "").Split(',', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.OrdinalIgnoreCase),
    new Regex(cli.GetValueOrDefault("--carrier", Cli.DefaultCarrier), RegexOptions.Compiled));
return new Gen(opts, Proc.Run, Console.WriteLine).Run();

sealed record Options(string Root, string BaseRef, bool Worktree, string OutDir, bool NoRestore, int Fixpoint, HashSet<string> ForceOut, Regex Carrier);
delegate (int Code, List<string> Lines) Runner(string exe, string args);

static class Cli
{
    public const string DefaultCarrier = @"LanguageExt|\bEither<|\bOption<|\bRight\(|\bLeft\(|\.Bind\(|\.Match\(";
    public const string Usage = """
        rop-state.cs - ROP migration state generator
          --root <dir>       repository root (default .)
          --base <ref>       merge base the done set is diffed against (default origin/main)
          --worktree         also count uncommitted and untracked files as done
          --out <dir>        output directory (default <root>/artifacts/rop)
          --no-restore       skip the restore that follows the generation (and implicit restores)
          --fixpoint <n>     run the compile loop: build the test projects, exclude the files with errors, repeat (max n)
          --force-out a,b    treat these packages as not compiling (testing aid)
          --carrier <regex>  override the carrier pattern
          --self-test        run the built-in tests
        Exit codes: 0 ok, 2 infrastructure error (NETSDK/NU/MSB, restore, git), 3 loop made no progress, 4 loop not converged.
        """;
    // csproj references use backslashes: both separators map to the OS one so a Linux job resolves them too
    public static string Norm(string p) => Path.GetFullPath(p.Replace('\\', '/').Replace('/', Path.DirectorySeparatorChar));
    public static Dictionary<string, string> Parse(string[] a)
    {
        var d = new Dictionary<string, string>();
        for (int i = 0; i < a.Length; i++)
            if (a[i].StartsWith("--")) d[a[i]] = i + 1 < a.Length && !a[i + 1].StartsWith("--") ? a[++i] : "true";
        return d;
    }
}

static class Proc
{
    public static (int, List<string>) Run(string exe, string a)
    {
        var psi = new ProcessStartInfo(exe, a) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        psi.Environment["DOTNET_CLI_UI_LANGUAGE"] = "en";
        var lines = new List<string>(); var p = Process.Start(psi)!;
        p.OutputDataReceived += (_, e) => { if (e.Data != null) lock (lines) lines.Add(e.Data); };
        p.ErrorDataReceived += (_, e) => { if (e.Data != null) lock (lines) lines.Add(e.Data); };
        p.BeginOutputReadLine(); p.BeginErrorReadLine(); p.WaitForExit();
        return (p.ExitCode, lines);
    }
}

// Pure rules: no I/O, covered by the self-test.
static class Rules
{
    // comments and XML docs are dropped, string and char literals are kept intact
    static readonly Regex CommentRe = new(@"/\*.*?\*/|//[^\r\n]*|(""(?:[^""\\\r\n]|\\.)*""|@""(?:[^""]|"""")*""|'(?:\\.|[^'\\\r\n])')", RegexOptions.Singleline | RegexOptions.Compiled);
    static readonly Regex NsRe = new(@"^\s*namespace\s+([\w.]+)", RegexOptions.Multiline | RegexOptions.Compiled);
    static readonly Regex UsingRe = new(@"^\s*(?:global\s+)?using\s+(?:static\s+)?(?:\w+\s*=\s*)?([\w.]+)\s*;", RegexOptions.Multiline | RegexOptions.Compiled);
    public static string StripComments(string t) => CommentRe.Replace(t, m => m.Groups[1].Success ? m.Value : " ");
    public static bool IsCarrier(string text, Regex carrier) => carrier.IsMatch(StripComments(text));
    public static IEnumerable<string> Namespaces(string text) => NsRe.Matches(text).Select(m => m.Groups[1].Value);
    public static IEnumerable<string> Usings(string text) => UsingRe.Matches(text).Select(m => m.Groups[1].Value);

    // a namespace is unavailable when every package that declares it is outside M; the longest declared prefix decides
    public static bool NsUnavailable(string dotted, Dictionary<string, HashSet<string>> owners, HashSet<string> unavailable)
    {
        var parts = dotted.Split('.');
        for (int i = parts.Length; i > 0; i--)
        {
            var n = string.Join('.', parts.Take(i));
            if (owners.ContainsKey(n)) return unavailable.Contains(n);
        }
        return false;
    }

    // M: packages that did not fail and whose whole ProjectReference closure is in M
    public static HashSet<string> ComputeM(IEnumerable<string> topo, Func<string, IEnumerable<string>> closure, HashSet<string> failed)
    {
        var m = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in topo) if (!failed.Contains(p) && closure(p).All(m.Contains)) m.Add(p);
        return m;
    }

    // rule that excludes a test file (null = keep): package, then using, then carrier, then compile-loop list
    public static string? Classify(string file, string text, bool mappedOutside, Func<string, bool> nsUnavailable, bool isDone, bool anyOutside, Regex carrier, bool inLoopList)
    {
        if (mappedOutside) return "i-package";
        if (Usings(text).Any(nsUnavailable)) return "ii-using";
        if (!isDone && anyOutside && IsCarrier(text, carrier)) return "iii-carrier";
        return inLoopList ? "fixpoint" : null;
    }
}

// Build output parsing.
static class Build
{
    static readonly Regex InfraRe = new(@": error (NETSDK|NU|MSB)\d+", RegexOptions.Compiled);
    static readonly Regex ProjErrRe = new(@": error [A-Z]+\d+:.*\[([^\]]+\.csproj)", RegexOptions.Compiled);
    static readonly Regex FileErrRe = new(@"^\s*(.+?\.cs)\(\d+,\d+\): error", RegexOptions.Compiled);
    static readonly Regex GlobalUsingRe = new(@"GlobalUsings\.g\.cs\(\d+,\d+\): error CS0(?:246|234): (?:The type or namespace name '(\w+)' does not exist in the namespace '([\w.]+)'|.*?'([\w.]+)')", RegexOptions.Compiled);
    // an infrastructure failure (restore, SDK, MSBuild) must never be read as "does not compile"
    public static string? Infra(IEnumerable<string> lines) => lines.FirstOrDefault(InfraRe.IsMatch)?.Trim();
    public static HashSet<string> FailedProjects(IEnumerable<string> lines) =>
        lines.Select(l => ProjErrRe.Match(l)).Where(m => m.Success).Select(m => Cli.Norm(m.Groups[1].Value)).ToHashSet(StringComparer.OrdinalIgnoreCase);
    public static HashSet<string> ErrorFiles(IEnumerable<string> lines, string testsDir) =>
        lines.Select(l => FileErrRe.Match(l)).Where(m => m.Success).Select(m => Cli.Norm(m.Groups[1].Value))
            .Where(f => f.StartsWith(testsDir, StringComparison.OrdinalIgnoreCase) && !Regex.IsMatch(f, @"[\\/]obj[\\/]")).ToHashSet(StringComparer.OrdinalIgnoreCase);
    public static HashSet<string> MissingGlobalUsings(IEnumerable<string> lines) =>
        lines.Select(l => GlobalUsingRe.Match(l)).Where(m => m.Success)
            .Select(m => m.Groups[1].Success ? m.Groups[2].Value + "." + m.Groups[1].Value : m.Groups[3].Value).ToHashSet();
}

sealed class Gen(Options o, Runner run, Action<string> log)
{
    static readonly StringComparer Cmp = StringComparer.OrdinalIgnoreCase;
    readonly StringBuilder logText = new();
    readonly HashSet<string> slnx = new(Cmp), done = new(Cmp), changedPkgs = new(Cmp), M = new(Cmp), unavailableNs = [];
    readonly Dictionary<string, List<string>> refs = new(Cmp);
    readonly Dictionary<string, string> byName = new(Cmp);
    readonly Dictionary<string, HashSet<string>> closure = new(Cmp), nsOwners = new();
    List<string> pkgs = [], tests = [], outside = [];
    List<(string Dir, string Proj)> pkgDirs = [];
    string root = o.Root, testsDir = "";
    string OutFile(string n) => Path.Combine(o.OutDir, n);
    string Rel(string f) => Path.GetRelativePath(root, f).Replace('\\', '/');
    string Name(string p) => Path.GetFileNameWithoutExtension(p);
    void L(string s) { log(s); logText.AppendLine(s); }

    public int Run()
    {
        Directory.CreateDirectory(o.OutDir);
        File.Delete(OutFile("RopMigration.props")); // an aborted run must not leave a stale state that the tests still import
        var rc = Analyse();
        if (rc != 0)
        {
            File.WriteAllText(OutFile("rop-state.log"), logText.ToString() + $"\naborted with exit code {rc}; see the error printed on stderr\n");
            return rc;
        }
        var extra = ReadFileList(OutFile("_fixpoint-excluded.txt")); var usings = ReadList(OutFile("_fixpoint-usings.txt"));
        Emit(extra, usings);
        // the generated ProjectReference removals change project.assets.json: restore must run after the generation
        if (!o.NoRestore)
        {
            var (c, l) = run("dotnet", $"restore \"{OutFile("Encina.rop.slnf")}\"");
            File.WriteAllLines(OutFile("_restore.log"), l);
            if (c != 0) { Console.Error.WriteLine("restore failed: " + (Build.Infra(l) ?? "see _restore.log")); return 2; }
        }
        rc = o.Fixpoint > 0 ? Loop(extra, usings) : 0;
        File.WriteAllText(OutFile("rop-state.log"), logText.ToString());
        return rc;
    }

    int Analyse()
    {
        var sw = Stopwatch.StartNew();
        testsDir = Path.Combine(root, "tests") + Path.DirectorySeparatorChar;
        bool NotBinObj(string p) => !Regex.IsMatch(p, @"[\\/](bin|obj)[\\/]");
        foreach (Match m in Regex.Matches(File.ReadAllText(Path.Combine(root, "Encina.slnx")), "Path=\"([^\"]+\\.csproj)\"")) slnx.Add(Cli.Norm(Path.Combine(root, m.Groups[1].Value)));
        IEnumerable<string> Csprojs(string d) => Directory.Exists(Path.Combine(root, d)) ? Directory.EnumerateFiles(Path.Combine(root, d), "*.csproj", SearchOption.AllDirectories).Where(NotBinObj).Select(Cli.Norm) : [];
        pkgs = new[] { "src", "tools" }.SelectMany(Csprojs).Where(slnx.Contains).ToList();
        tests = Csprojs("tests").ToList();
        foreach (var p in pkgs.Concat(tests)) refs[p] = ReadRefs(p);
        foreach (var p in pkgs) byName[Name(p)] = p;
        pkgDirs = pkgs.Select(p => (Dir: Path.GetDirectoryName(p)! + Path.DirectorySeparatorChar, Proj: p)).OrderByDescending(x => x.Dir.Length).ToList();

        // done set: derived from the tree, never kept in a file
        var changed = new HashSet<string>(Cmp);
        var diff = Git($"diff --name-only {o.BaseRef}...HEAD");
        if (diff == null) return 2;
        foreach (var f in diff) changed.Add(Cli.Norm(Path.Combine(root, f)));
        if (o.Worktree)
            foreach (var f in (Git("diff --name-only HEAD") ?? []).Concat(Git("ls-files --others --exclude-standard") ?? [])) changed.Add(Cli.Norm(Path.Combine(root, f)));
        foreach (var f in changed.Where(f => f.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) && new[] { "src", "tests", "tools" }.Any(d => f.StartsWith(Path.Combine(root, d) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)))) done.Add(f);
        foreach (var p in changed.Select(PkgOf).OfType<string>()) changedPkgs.Add(p);
        L($"done set: {done.Count} .cs files; changed packages: {string.Join(", ", changedPkgs.Select(Name).Order())} ({sw.ElapsedMilliseconds} ms)");

        // M: only packages the change can break are compiled; everything else is in M by construction
        var touched = pkgs.Where(p => changedPkgs.Contains(p) || Closure(p).Any(changedPkgs.Contains) || o.ForceOut.Contains(Name(p))).ToList();
        var failed = new HashSet<string>(touched.Where(p => o.ForceOut.Contains(Name(p))), Cmp);
        var candidates = touched.Where(p => !failed.Contains(p)).ToList();
        if (candidates.Count > 0)
        {
            sw.Restart();
            var slnf = OutFile("_m-candidates.slnf");
            WriteSlnf(slnf, candidates);
            var (code, lines) = run("dotnet", $"build \"{slnf}\" -c Release -warnaserror {(o.NoRestore ? "--no-restore" : "")}");
            File.WriteAllLines(OutFile("_m-build.log"), lines);
            var infra = Build.Infra(lines);
            if (infra != null) { Console.Error.WriteLine("M build infrastructure failure, state not emitted: " + infra); return 2; }
            var own = Build.FailedProjects(lines);
            if (code != 0 && own.Count == 0) { Console.Error.WriteLine("M build failed with no error attributable to a project, state not emitted (see _m-build.log)"); return 2; }
            failed.UnionWith(own);
            L($"M build: {candidates.Count} candidate packages, exit {code}, {failed.Count} with own errors ({sw.Elapsed.TotalSeconds:F1} s)");
        }
        M.UnionWith(Rules.ComputeM(TopoOrder(pkgs), Closure, failed));
        outside = pkgs.Where(p => !M.Contains(p)).ToList();
        L($"M: {M.Count} of {pkgs.Count} packages; outside: {outside.Count}");

        // namespaces declared only by packages outside M are unusable by the tests
        foreach (var p in pkgs)
            foreach (var f in Directory.EnumerateFiles(Path.GetDirectoryName(p)!, "*.cs", SearchOption.AllDirectories).Where(NotBinObj))
                foreach (var ns in Rules.Namespaces(File.ReadAllText(f)))
                    (nsOwners.TryGetValue(ns, out var s) ? s : nsOwners[ns] = new(Cmp)).Add(p);
        foreach (var kv in nsOwners.Where(kv => kv.Value.All(x => !M.Contains(x)))) unavailableNs.Add(kv.Key);
        return 0;
    }

    void Emit(HashSet<string> extra, HashSet<string> extraUsings)
    {
        var excluded = new Dictionary<string, List<(string File, string Rule)>>(Cmp);
        var counts = new Dictionary<string, int> { ["i-package"] = 0, ["ii-using"] = 0, ["iii-carrier"] = 0, ["fixpoint"] = 0 };
        int total = 0;
        foreach (var tp in tests)
        {
            var tdir = Path.GetDirectoryName(tp)!;
            var nested = tests.Where(x => x != tp && Path.GetDirectoryName(x)!.StartsWith(tdir + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)).Select(x => Path.GetDirectoryName(x)! + Path.DirectorySeparatorChar).ToList();
            var list = excluded[tp] = [];
            foreach (var f in Directory.EnumerateFiles(tdir, "*.cs", SearchOption.AllDirectories).Where(f => !Regex.IsMatch(f, @"[\\/](bin|obj)[\\/]")).Select(Cli.Norm))
            {
                if (nested.Any(d => f.StartsWith(d, StringComparison.OrdinalIgnoreCase))) continue;
                total++;
                var mapped = MapTestFile(tp, f);
                var rule = Rules.Classify(f, File.ReadAllText(f), mapped != null && !M.Contains(mapped), ns => Rules.NsUnavailable(ns, nsOwners, unavailableNs), done.Contains(f), outside.Count > 0, o.Carrier, extra.Contains(f));
                if (rule != null) { list.Add((f, rule)); counts[rule]++; }
            }
        }
        int nExcluded = excluded.Values.Sum(v => v.Count);
        L($"test files: {total}, excluded {nExcluded} ({string.Join(", ", counts.Select(kv => kv.Key + "=" + kv.Value))}), included {total - nExcluded}");

        // the filter is Encina.slnx minus the packages outside M, so an unchanged branch builds the whole solution
        WriteSlnf(OutFile("Encina.rop.slnf"), slnx.Where(p => !outside.Contains(p, Cmp)));
        WriteSlnf(OutFile("_tests.slnf"), tests.Where(slnx.Contains));
        var usings = unavailableNs.Concat(extraUsings).Distinct().Order().ToList();
        var props = new StringBuilder("<Project>\n  <!-- Generated by tools/ai/rop/rop-state.cs; never edit or commit (see rop-migration/README.md). -->\n");
        if (outside.Count + usings.Count + nExcluded > 0)
        {
            props.AppendLine($"  <PropertyGroup><RopRepoRoot>$([MSBuild]::NormalizeDirectory('$(MSBuildThisFileDirectory)', '{Path.GetRelativePath(o.OutDir, root)}'))</RopRepoRoot></PropertyGroup>");
            string P(string abs) => "$(RopRepoRoot)" + Path.GetRelativePath(root, abs);
            props.AppendLine("  <ItemGroup>");
            foreach (var p in outside.Order()) props.AppendLine($"    <ProjectReference Remove=\"{P(p)}\" />");
            foreach (var ns in usings) props.AppendLine($"    <Using Remove=\"{ns}\" />");
            props.AppendLine("  </ItemGroup>");
            // unconditional: test projects link files of other test projects, so a file exclusion applies to every project
            props.AppendLine("  <ItemGroup>");
            foreach (var (f, _) in excluded.Values.SelectMany(v => v).OrderBy(e => e.File, Cmp)) props.AppendLine($"    <Compile Remove=\"{P(f)}\" />");
            props.AppendLine("  </ItemGroup>");
            // an exe project whose Program.cs is excluded and that has no xunit-generated entry point gets a stub Main
            var mainRe = new Regex(@"static\s+(async\s+)?[\w<>]+\s+Main\s*\(");
            foreach (var (tp, ex) in excluded.Where(kv => kv.Value.Any(e => Path.GetFileName(e.File).Equals("Program.cs", StringComparison.OrdinalIgnoreCase) || mainRe.IsMatch(File.ReadAllText(e.File)))))
            {
                var csproj = File.ReadAllText(tp);
                bool xunit = csproj.Contains("xunit", StringComparison.OrdinalIgnoreCase) && !csproj.Contains("<XunitAutoGeneratedEntryPoint>false", StringComparison.OrdinalIgnoreCase);
                if (xunit || !csproj.Contains("<OutputType>Exe", StringComparison.OrdinalIgnoreCase)) continue;
                props.AppendLine($"  <ItemGroup Condition=\"'$(MSBuildProjectFullPath)' == '{P(tp)}'\">\n    <Compile Include=\"$(MSBuildThisFileDirectory)RopEntryPoint.cs\" />\n  </ItemGroup>");
            }
            File.WriteAllText(OutFile("RopEntryPoint.cs"), File.ReadAllText(Path.Combine(root, "tools", "ai", "rop", "RopEntryPoint.cs.template")));
        }
        props.AppendLine("</Project>");
        File.WriteAllText(OutFile("RopMigration.props"), props.ToString());
        var state = new
        {
            baseRef = o.BaseRef, worktree = o.Worktree, doneSet = done.Select(Rel).Order().ToList(),
            changedPackages = changedPkgs.Select(Name).Order().ToList(), M = M.Select(Name).Order().ToList(), outside = outside.Select(Name).Order().ToList(),
            unavailableNamespaces = unavailableNs.Order().ToList(), extraUsings = extraUsings.Order().ToList(), testFilesTotal = total, testFilesExcluded = nExcluded, ruleCounts = counts,
            excluded = excluded.SelectMany(kv => kv.Value.Select(e => new { project = Name(kv.Key), file = Rel(e.File), rule = e.Rule })).ToList(),
        };
        File.WriteAllText(OutFile("rop-state.json"), JsonSerializer.Serialize(state, new JsonSerializerOptions { WriteIndented = true }));
        L($"emitted {o.OutDir}");
    }

    // compile loop: build the test projects, exclude the files (and global usings) the errors name, until a build is clean
    int Loop(HashSet<string> extra, HashSet<string> usings)
    {
        for (int it = 1; it <= o.Fixpoint; it++)
        {
            var sw = Stopwatch.StartNew();
            var (code, lines) = run("dotnet", $"build \"{OutFile("_tests.slnf")}\" -c Release -warnaserror --no-restore");
            File.WriteAllLines(OutFile($"_tests-build-{it}.log"), lines);
            if (code == 0) { L($"fixpoint reached after {it} build(s)"); return 0; }
            var infra = Build.Infra(lines);
            if (infra != null) { Console.Error.WriteLine("test build infrastructure failure, loop aborted: " + infra); return 2; }
            var files = Build.ErrorFiles(lines, testsDir); var missing = Build.MissingGlobalUsings(lines);
            files.ExceptWith(extra); missing.ExceptWith(usings);
            L($"fixpoint {it}: exit {code}, {files.Count} new test files with errors, {missing.Count} new global usings missing ({sw.Elapsed.TotalSeconds:F1} s)");
            if (files.Count == 0 && missing.Count == 0)
            {
                foreach (var e in lines.Where(l => l.Contains(": error ")).Distinct().Take(10)) L("  " + e.Trim());
                return 3;
            }
            extra.UnionWith(files); usings.UnionWith(missing);
            File.WriteAllLines(OutFile("_fixpoint-excluded.txt"), extra.Select(Rel).Order());
            File.WriteAllLines(OutFile("_fixpoint-usings.txt"), usings.Order());
            Emit(extra, usings);
        }
        return 4;
    }

    // lists may come from another checkout (a build job artifact): file paths are repo-relative and re-rooted here
    HashSet<string> ReadFileList(string f) => ReadList(f).Select(l => { l = l.Replace('\\', '/'); var i = l.IndexOf("/tests/", StringComparison.OrdinalIgnoreCase); return Cli.Norm(Path.Combine(root, i >= 0 ? l[(i + 1)..] : l)); }).ToHashSet(Cmp);
    static HashSet<string> ReadList(string f) => (File.Exists(f) ? File.ReadAllLines(f) : []).Where(l => l.Trim().Length > 0).Select(l => l.Trim()).ToHashSet();
    string? PkgOf(string file) => pkgDirs.FirstOrDefault(x => file.StartsWith(x.Dir, StringComparison.OrdinalIgnoreCase)).Proj;
    List<string> ReadRefs(string proj) => XDocument.Load(proj).Descendants().Where(e => e.Name.LocalName == "ProjectReference")
        .Select(e => e.Attribute("Include")?.Value).OfType<string>().Select(v => Cli.Norm(Path.Combine(Path.GetDirectoryName(proj)!, v))).ToList();
    HashSet<string> Closure(string p)
    {
        if (closure.TryGetValue(p, out var c)) return c;
        c = new(Cmp);
        foreach (var r in refs[p].Where(refs.ContainsKey)) { c.Add(r); c.UnionWith(Closure(r)); }
        return closure[p] = c;
    }
    IEnumerable<string> TopoOrder(IEnumerable<string> ps)
    {
        var seen = new HashSet<string>(Cmp); var order = new List<string>();
        void Visit(string p) { if (!seen.Add(p)) return; foreach (var r in refs[p].Where(refs.ContainsKey)) Visit(r); order.Add(p); }
        foreach (var p in ps) Visit(p);
        return order;
    }
    // the package a test file exercises: "<X>.Benchmarks" projects map to X, otherwise the longest "Encina.<folders>" match
    string? MapTestFile(string tp, string f)
    {
        var tname = Name(tp);
        if (tname.EndsWith(".Benchmarks")) return byName.GetValueOrDefault(tname[..^".Benchmarks".Length]);
        var parts = Path.GetRelativePath(Path.GetDirectoryName(tp)!, Path.GetDirectoryName(f)!).Split(Path.DirectorySeparatorChar).Where(s => s != ".").ToArray();
        for (int i = parts.Length; i > 0; i--)
            if (byName.TryGetValue("Encina." + string.Join('.', parts.Take(i)), out var p)) return p;
        return null;
    }
    void WriteSlnf(string path, IEnumerable<string> projects)
    {
        var o2 = new { solution = new { path = Path.GetRelativePath(Path.GetDirectoryName(path)!, Path.Combine(root, "Encina.slnx")), projects = projects.Select(p => Path.GetRelativePath(root, p).Replace('\\', '/')).Order().ToArray() } };
        File.WriteAllText(path, JsonSerializer.Serialize(o2, new JsonSerializerOptions { WriteIndented = true }));
    }
    List<string>? Git(string a)
    {
        var (c, l) = run("git", $"-C \"{root}\" -c core.quotepath=false {a}");
        if (c != 0) { Console.Error.WriteLine($"git {a} failed: {string.Join(' ', l)}"); return null; }
        return l.Where(s => s.Length > 0).ToList();
    }
}

static class SelfTest
{
    static int fails;
    static void Check(bool ok, string what) { Console.WriteLine((ok ? "ok   " : "FAIL ") + what); if (!ok) fails++; }
    static void W(string root, string rel, string text) { var f = Path.Combine(root, rel); Directory.CreateDirectory(Path.GetDirectoryName(f)!); File.WriteAllText(f, text); }
    static string Csproj(params string[] refs) => "<Project Sdk=\"Microsoft.NET.Sdk\">" + string.Join("", refs.Select(r => $"<ItemGroup><ProjectReference Include=\"{r}\" /></ItemGroup>")) + "</Project>";
    static HashSet<string> Projects(string slnf) => JsonDocument.Parse(File.ReadAllText(slnf)).RootElement.GetProperty("solution").GetProperty("projects").EnumerateArray().Select(e => e.GetString()!).ToHashSet();

    public static int Run()
    {
        var carrier = new Regex(Cli.DefaultCarrier);
        // carrier rule ignores comments and XML docs, keeps literals
        Check(!Rules.IsCarrier("/// <summary>Either<L,R></summary>\n// Option<int>\n/* .Bind( */ class X {}", carrier), "carrier: comments and XML docs are ignored");
        Check(Rules.IsCarrier("class X { Either<int,int> f; }", carrier), "carrier: code matches");
        Check(Rules.IsCarrier("class X { string s = \"//\"; Either<int,int> f; }", carrier), "carrier: a string with // does not hide the code after it");
        // namespace rule: the longest declared prefix decides
        var owners = new Dictionary<string, HashSet<string>> { ["Encina"] = ["core"], ["Encina.Dapper"] = ["dapper"] };
        var unavail = new HashSet<string> { "Encina.Dapper" };
        Check(Rules.NsUnavailable("Encina.Dapper.Sql", owners, unavail) && !Rules.NsUnavailable("Encina.Messaging", owners, unavail) && !Rules.NsUnavailable("System", owners, unavail), "namespace rule: longest declared prefix");
        // M rule: a failed package and everything that references it leave M
        var refsOf = new Dictionary<string, string[]> { ["A"] = [], ["B"] = ["A"], ["C"] = [] };
        var m = Rules.ComputeM(["A", "B", "C"], p => refsOf[p], ["A"]);
        Check(m.SetEquals(["C"]), "M rule: failure propagates to dependents only");
        // build output parsing
        Check(Build.Infra(["x.csproj : error NU1301: unable to load"]) != null && Build.Infra(["a.cs(1,1): error CS0103: x [p.csproj]"]) == null, "build: NETSDK/NU/MSB errors are infrastructure");
        Check(Build.MissingGlobalUsings(["o\\X.GlobalUsings.g.cs(3,1): error CS0246: The type or namespace name 'Shouldly' could not be found", "o\\X.GlobalUsings.g.cs(4,1): error CS0234: The type or namespace name 'Foo' does not exist in the namespace 'Encina.Bar'"]).SetEquals(["Shouldly", "Encina.Bar.Foo"]), "build: missing global usings");

        var tmp = Path.Combine(Path.GetTempPath(), "rop-state-selftest-" + Guid.NewGuid().ToString("N"));
        try { EndToEnd(tmp); }
        finally { try { Directory.Delete(tmp, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        Console.WriteLine(fails == 0 ? "self-test passed" : $"self-test FAILED ({fails})");
        return fails == 0 ? 0 : 1;
    }

    static void EndToEnd(string root)
    {
        W(root, "Encina.slnx", "<Solution>\n<Project Path=\"src/Encina.A/Encina.A.csproj\" />\n<Project Path=\"src/Encina.B/Encina.B.csproj\" />\n<Project Path=\"src/Encina.C/Encina.C.csproj\" />\n<Project Path=\"tests/Encina.UnitTests/Encina.UnitTests.csproj\" />\n</Solution>");
        W(root, "src/Encina.A/Encina.A.csproj", Csproj()); W(root, "src/Encina.A/A.cs", "namespace Encina.A;\npublic class A { }\n");
        W(root, "src/Encina.B/Encina.B.csproj", Csproj("..\\Encina.A\\Encina.A.csproj")); W(root, "src/Encina.B/B.cs", "namespace Encina.B;\npublic class B { }\n");
        W(root, "src/Encina.C/Encina.C.csproj", Csproj()); W(root, "src/Encina.C/C.cs", "namespace Encina.C;\npublic class C { }\n");
        W(root, "tests/Encina.UnitTests/Encina.UnitTests.csproj", Csproj("..\\..\\src\\Encina.A\\Encina.A.csproj", "..\\..\\src\\Encina.B\\Encina.B.csproj", "..\\..\\src\\Encina.C\\Encina.C.csproj"));
        W(root, "tests/Encina.UnitTests/A/ATests.cs", "class ATests { }"); W(root, "tests/Encina.UnitTests/B/BTests.cs", "class BTests { }");
        W(root, "tests/Encina.UnitTests/C/CTests.cs", "class CTests { }"); W(root, "tests/Encina.UnitTests/C/UsesA.cs", "using Encina.A;\nclass UsesA { }");
        W(root, "tests/Encina.UnitTests/C/Carrier.cs", "class Carrier { Either<int,int> f; }"); W(root, "tests/Encina.UnitTests/C/DocOnly.cs", "// Either<int,int>\nclass DocOnly { }");
        W(root, "tests/Encina.UnitTests/C/Done.cs", "class Done { }");
        W(root, "tools/ai/rop/RopEntryPoint.cs.template", "internal static class RopEntryPoint { private static int Main() => 0; }\n");
        string G(string a) { var (c, l) = Proc.Run("git", $"-C \"{root}\" -c user.name=t -c user.email=t@t -c commit.gpgsign=false -c tag.gpgsign=false {a}"); if (c != 0) throw new InvalidOperationException("git " + a + ": " + string.Join('\n', l)); return string.Join('\n', l); }
        G("init -q"); G("add -A"); G("commit -q -m base");
        var baseSha = G("rev-parse HEAD").Trim();
        var nothing = new Runner((exe, a) => exe == "git" ? Proc.Run(exe, a) : throw new InvalidOperationException("no dotnet call expected on an unchanged branch: " + a));
        var opt = new Options(root, baseSha, false, Path.Combine(root, "artifacts", "rop"), true, 0, new(StringComparer.OrdinalIgnoreCase), new Regex(Cli.DefaultCarrier));
        var rc = new Gen(opt, nothing, _ => { }).Run();
        var outDir = opt.OutDir;
        Check(rc == 0 && Projects(Path.Combine(outDir, "Encina.rop.slnf")).SetEquals(Regex.Matches(File.ReadAllText(Path.Combine(root, "Encina.slnx")), "Path=\"([^\"]+)\"").Select(x => x.Groups[1].Value)), "unchanged branch: filter equals Encina.slnx");
        var emptyProps = File.ReadAllText(Path.Combine(outDir, "RopMigration.props"));
        Check(!emptyProps.Contains("Remove=") && !emptyProps.Contains("Include="), "unchanged branch: exclusion props is empty");

        // changed branch: A broken (B depends on it), one file converted; the compile loop excludes CTests.cs on its first build
        W(root, "src/Encina.A/A.cs", "namespace Encina.A;\npublic class A2 { }\n"); W(root, "tests/Encina.UnitTests/C/Done.cs", "class Done { Either<int,int> f; }");
        G("add -A"); G("commit -q -m change");
        var aProj = Path.Combine(root, "src", "Encina.A", "Encina.A.csproj"); var tProj = Path.Combine(root, "tests", "Encina.UnitTests", "Encina.UnitTests.csproj");
        var cTests = Path.Combine(root, "tests", "Encina.UnitTests", "C", "CTests.cs"); var calls = new List<string>(); int testBuilds = 0;
        var scripted = new Runner((exe, a) =>
        {
            if (exe == "git") return Proc.Run(exe, a);
            calls.Add(a.Split(' ')[0]);
            if (a.StartsWith("restore")) return (0, []);
            if (a.Contains("_m-candidates")) return (1, [$"{Path.Combine(root, "src", "Encina.A", "A.cs")}(2,1): error CS0103: x [{aProj}]"]);
            return ++testBuilds == 1 ? (1, [$"{cTests}(1,1): error CS0103: y [{tProj}]"]) : (0, []);
        });
        opt = opt with { BaseRef = baseSha, NoRestore = false, Fixpoint = 3 };
        rc = new Gen(opt, scripted, _ => { }).Run();
        var state = JsonDocument.Parse(File.ReadAllText(Path.Combine(outDir, "rop-state.json"))).RootElement;
        var by = state.GetProperty("excluded").EnumerateArray().ToDictionary(e => Path.GetFileName(e.GetProperty("file").GetString()!), e => e.GetProperty("rule").GetString());
        Check(rc == 0 && state.GetProperty("M").EnumerateArray().Select(e => e.GetString()).SequenceEqual(["Encina.C"]), "changed branch: M is the package that still compiles");
        Check(by.GetValueOrDefault("ATests.cs") == "i-package" && by.GetValueOrDefault("BTests.cs") == "i-package" && by.GetValueOrDefault("UsesA.cs") == "ii-using" && by.GetValueOrDefault("Carrier.cs") == "iii-carrier", "changed branch: package, using and carrier rules");
        Check(!by.ContainsKey("DocOnly.cs") && !by.ContainsKey("Done.cs"), "changed branch: a comment-only carrier and a done file stay in");
        Check(by.GetValueOrDefault("CTests.cs") == "fixpoint" && testBuilds == 2 && calls.Count(c => c == "restore") == 1, "compile loop: excludes the failing file, converges on the clean build, restores once");
        Check(File.ReadAllText(Path.Combine(outDir, "_fixpoint-excluded.txt")).Contains("tests/Encina.UnitTests/C/CTests.cs") && File.ReadAllText(Path.Combine(outDir, "RopMigration.props")).Contains("<ProjectReference Remove=\"$(RopRepoRoot)src"), "compile loop: repo-relative list and ProjectReference removals");
        Check(!Projects(Path.Combine(outDir, "Encina.rop.slnf")).Contains("src/Encina.A/Encina.A.csproj"), "changed branch: filter drops the packages outside M");

        // infrastructure errors abort instead of shrinking M; a loop that stalls reports no progress
        var infra = new Runner((exe, a) => exe == "git" ? Proc.Run(exe, a) : a.StartsWith("restore") ? (0, []) : (1, ["x.csproj : error NU1301: unable to load the service index"]));
        Check(new Gen(opt, infra, _ => { }).Run() == 2, "M build: an infrastructure error aborts (exit 2)");
        File.Delete(Path.Combine(outDir, "_fixpoint-excluded.txt"));
        var stalled = new Runner((exe, a) => exe == "git" ? Proc.Run(exe, a) : a.StartsWith("restore") ? (0, []) : a.Contains("_m-candidates") ? (1, [$"x.cs(1,1): error CS0103: x [{aProj}]"]) : (1, ["some.cs(1,1): error CS0103: not under tests"]));
        Check(new Gen(opt, stalled, _ => { }).Run() == 3, "compile loop: no progress is reported (exit 3)");
    }
}

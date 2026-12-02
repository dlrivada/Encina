#:package Microsoft.CodeAnalysis.CSharp
#:property TreatWarningsAsErrors=false
#:property RunAnalyzers=false
#:property PublishAot=false
// rop-gate.cs - partial-package gate for the ROP union migration (T00b, #4605; parent #3667).
// A package that is only partly migrated cannot pass a plain `dotnet build`: the files not yet migrated
// are cut out of the compile and leave declaration errors behind, and csc does not analyse method bodies
// while declaration errors exist. This gate compiles the package with Roslyn in-process (csc command line
// from MSBuild, source generators, PublicApiAnalyzers), so the method bodies of the migrated files are checked
// too, and tolerates only the diagnostics that the cut itself explains. See rop-migration/README.md.
// Run from the repository root:
//   dotnet run --file tools/ai/rop/rop-gate.cs -- --package Encina [options]
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

// analyzer and compiler resources follow the thread UI culture: the tolerance rules read English messages
CultureInfo.CurrentUICulture = CultureInfo.DefaultThreadCurrentUICulture = new CultureInfo("en-US");
var cli = Cli.Parse(args);
if (cli.ContainsKey("--help")) { Console.WriteLine(Cli.Usage); return 0; }
try
{
    if (cli.ContainsKey("--self-test")) { SelfTest.Keep = cli.ContainsKey("--keep"); return SelfTest.Run(cli.ContainsKey("--no-e2e"), Cli.Norm(cli.GetValueOrDefault("--root", "."))); }
    if (!cli.TryGetValue("--package", out var package)) { Console.Error.WriteLine("--package <name> is required"); Console.Error.WriteLine(Cli.Usage); return 2; }
    var root = Cli.Norm(cli.GetValueOrDefault("--root", "."));
    var o = new GateOptions(root, package, cli.GetValueOrDefault("--base", "origin/main"), cli.ContainsKey("--worktree"),
        Cli.Norm(cli.GetValueOrDefault("--out", Path.Combine(root, "artifacts", "rop", "gate"))), cli.ContainsKey("--no-restore"),
        cli.ContainsKey("--verbose"), cli.ContainsKey("--format"), new Regex(cli.GetValueOrDefault("--carrier", Cli.DefaultCarrier), RegexOptions.Compiled));
    return Gate.Run(o, Proc.Run, Console.WriteLine);
}
// every failure to even run the gate (IO, git or dotnet missing, a bad --carrier regex, ...) is exit 2, never a pass and never an unhandled crash
catch (Exception e)
{
    Console.Error.WriteLine($"infrastructure error: {e.GetType().Name}: {e.Message}");
    return 2;
}

sealed record GateOptions(string Root, string Package, string BaseRef, bool Worktree, string OutDir, bool NoRestore, bool Verbose, bool Format, Regex Carrier);
sealed record Diag(string File, int Line, string Code, string Msg);
delegate (int Code, List<string> Out, List<string> Err) Runner(string exe, string args, string? cwd);

static class Cli
{
    public const string DefaultCarrier = @"LanguageExt|\bEither<|\bOption<|\bRight\(|\bLeft\(|\.Bind\(|\.Match\(";
    public const string Usage = """
        rop-gate.cs - partial-package gate for the ROP union migration
          --package <name>   package under src/ to check (required), for example Encina
          --root <dir>       repository root (default .)
          --base <ref>       merge base the done set is diffed against (default origin/main)
          --worktree         also count uncommitted and untracked files as done
          --out <dir>        output directory (default <root>/artifacts/rop/gate)
          --no-restore       do not restore the package before reading its csc command line
          --format           also run `dotnet format whitespace --verify-no-changes` over the done files
          --carrier <regex>  override the carrier pattern (must match the one rop-state.cs used)
          --verbose          list every tolerated diagnostic with its reason
          --self-test        run the built-in checks and the probes a-d (--no-e2e: the checks only; --keep: keep the probe worktree)
        Exit codes: 0 pass, 1 fail (a diagnostic is not explained by the cut), 2 infrastructure error.
        """;
    // csproj and csc paths may use backslashes: both separators map to the OS one so a Linux job resolves them too
    public static string Norm(string p) => Path.GetFullPath(p.Replace('\\', '/').Replace('/', Path.DirectorySeparatorChar));
    // file systems differ: Windows and macOS are case-insensitive by default, Linux is not
    public static readonly StringComparer PathCmp = OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;
    public static Dictionary<string, string> Parse(string[] a)
    {
        var d = new Dictionary<string, string>(StringComparer.Ordinal);
        for (int i = 0; i < a.Length; i++)
            if (a[i].StartsWith("--", StringComparison.Ordinal)) d[a[i]] = i + 1 < a.Length && !a[i + 1].StartsWith("--", StringComparison.Ordinal) ? a[++i] : "true";
        return d;
    }
}

static class Proc
{
    public static (int, List<string>, List<string>) Run(string exe, string a, string? cwd)
    {
        var psi = new ProcessStartInfo(exe, a) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        if (cwd != null) psi.WorkingDirectory = cwd;
        // the tolerance rules read compiler messages: they are always read in English
        psi.Environment["DOTNET_CLI_UI_LANGUAGE"] = "en"; psi.Environment["VSLANG"] = "1033"; psi.Environment["DOTNET_NOLOGO"] = "1";
        var o = new List<string>(); var e = new List<string>(); var p = Process.Start(psi)!;
        p.OutputDataReceived += (_, x) => { if (x.Data != null) lock (o) o.Add(x.Data); };
        p.ErrorDataReceived += (_, x) => { if (x.Data != null) lock (e) e.Add(x.Data); };
        p.BeginOutputReadLine(); p.BeginErrorReadLine(); p.WaitForExit();
        return (p.ExitCode, o, e);
    }
}

// What the not-done (cut out) files declare. Built from syntax only, so it works with the files removed from the compile.
sealed class DeclIndex
{
    public readonly HashSet<string> Types = new(StringComparer.Ordinal);                 // simple type names
    public readonly HashSet<string> Namespaces = new(StringComparer.Ordinal);            // namespace segments
    public readonly HashSet<(string Type, string Member)> Members = [];                  // (declaring type, member)
    public readonly HashSet<string> PartialTypesWithRemovedParts = new(StringComparer.Ordinal);
    readonly Dictionary<string, HashSet<string>> bases = new(StringComparer.Ordinal);    // every file: type -> base names

    public static DeclIndex Build(IEnumerable<(string Path, string Text, bool Removed)> files)
    {
        var ix = new DeclIndex();
        foreach (var (_, text, removed) in files) ix.Add(CSharpSyntaxTree.ParseText(text).GetRoot(), removed);
        return ix;
    }

    void Add(SyntaxNode root, bool removed)
    {
        foreach (var t in root.DescendantNodes().OfType<BaseTypeDeclarationSyntax>())
        {
            var name = t.Identifier.Text;
            if (t.BaseList != null)
            {
                if (!bases.TryGetValue(name, out var b)) bases[name] = b = new(StringComparer.Ordinal);
                b.UnionWith(t.BaseList.Types.Select(x => Names.Simple(x.Type.ToString())));
            }
            if (!removed) continue;
            Types.Add(name);
            if (t.Modifiers.Any(m => m.IsKind(SyntaxKind.PartialKeyword))) PartialTypesWithRemovedParts.Add(name);
            if (t is TypeDeclarationSyntax td)
                foreach (var m in td.Members)
                    foreach (var mn in MemberNames(m)) Members.Add((name, mn));
        }
        if (!removed) return;
        foreach (var d in root.DescendantNodes().OfType<DelegateDeclarationSyntax>()) Types.Add(d.Identifier.Text);
        foreach (var n in root.DescendantNodes().OfType<BaseNamespaceDeclarationSyntax>())
            foreach (var s in n.Name.ToString().Split('.')) Namespaces.Add(s);
    }

    // the member is declared on the type, on one of its (partial) parts or on a base in a removed file
    public bool DeclaredOn(string type, string member, int depth = 0)
    {
        if (Members.Contains((type, member))) return true;
        if (depth > 8 || !bases.TryGetValue(type, out var bs)) return false;
        return bs.Any(b => DeclaredOn(b, member, depth + 1));
    }

    static IEnumerable<string> MemberNames(MemberDeclarationSyntax m) => m switch
    {
        MethodDeclarationSyntax x => [x.Identifier.Text],
        PropertyDeclarationSyntax x => [x.Identifier.Text],
        FieldDeclarationSyntax x => x.Declaration.Variables.Select(v => v.Identifier.Text),
        EventFieldDeclarationSyntax x => x.Declaration.Variables.Select(v => v.Identifier.Text),
        EventDeclarationSyntax x => [x.Identifier.Text],
        BaseTypeDeclarationSyntax x => [x.Identifier.Text],
        DelegateDeclarationSyntax x => [x.Identifier.Text],
        _ => [],
    };
}

static class Names
{
    public static string MemberOf(string s)
    {
        s = Regex.Replace(s, @"\(.*$", ""); s = Regex.Replace(s, "<[^<>]*>|\\{[^{}]*\\}", ""); return s.Split('.')[^1];
    }
    public static string Simple(string s)
    {
        s = Regex.Replace(s, @"\?$", "");
        while (Regex.IsMatch(s, "<[^<>]*>")) s = Regex.Replace(s, "<[^<>]*>", "");
        return s.Split('.')[^1].Trim();
    }
    public static IEnumerable<string> TypeTokens(string n) => Regex.Matches(n, @"[A-Za-z_][\w.]*").Select(m => m.Value.Split('.')[^1]);
    public static List<string> Quoted(string msg) => Regex.Matches(msg, "'([^']+)'").Select(m => m.Groups[1].Value).ToList();
    public static string Short(string m) => m.Length > 160 ? m[..160] + "..." : m;
}

// The tolerance rules: pure given the index and a source reader, covered by the self-test.
sealed class Classifier(DeclIndex ix, Func<string, bool> isNotDone, Func<string, string?> readSource)
{
    readonly Dictionary<string, SyntaxTree?> trees = new(Cli.PathCmp);

    // the reason a diagnostic is explained by the cut, or null when it is a real failure
    public List<(Diag D, string? Reason)> Classify(IReadOnlyList<Diag> diags)
    {
        var withReason = diags.Select(d => (D: d, Reason: Tolerate(d))).ToList();
        // lines that carry a tolerated diagnostic, for the CS0165 cascade rule
        var toleratedLines = withReason.Where(x => x.Reason != null).Select(x => (x.D.File, x.D.Line)).ToHashSet();
        return [.. withReason.Select(x => (x.D, x.Reason ?? (x.D.Code == "CS0165" ? Cascade(x.D, toleratedLines) : null)))];
    }

    string? Cascade(Diag d, HashSet<(string File, int Line)> toleratedLines)
    {
        // use of an unassigned local: tolerated when the local is an out argument on a line with a tolerated diagnostic
        var name = Regex.Match(d.Msg, "'([^']+)'").Groups[1].Value;
        if (name.Length == 0 || readSource(d.File) is not { } text) return null;
        var src = text.Split('\n');
        for (int i = 0; i < src.Length; i++)
            if (Regex.IsMatch(src[i], @"\bout\s+(var|[\w<>?,\s]+)\s+" + Regex.Escape(name) + @"\b") && toleratedLines.Contains((d.File, i + 1)))
                return "cascade: out local of a call with a tolerated diagnostic";
        return null;
    }

    string? Tolerate(Diag d)
    {
        // any diagnostic located in an unchanged file is a cascade of the cut: nothing of it is the migration's to fix
        if (d.File.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) && isNotDone(d.File))
            return "located in a not-done file (unchanged; cascade of the removal)";
        var q = Names.Quoted(d.Msg);
        switch (d.Code)
        {
            case "CS0246": case "CS0103":
                return q.Count > 0 && (ix.Types.Contains(Names.Simple(q[0])) || ix.Members.Any(m => m.Member == q[0] && PartialDeclaredIn(d.File, m.Type)))
                    ? "name declared in a not-done file" : null;
            case "CS0234":
                return q.Count > 0 && (ix.Types.Contains(Names.Simple(q[0])) || ix.Namespaces.Contains(q[0])) ? "type/namespace declared in a not-done file" : null;
            case "CS1061": case "CS0117":
                // keyed rule: the (receiver, member) pair must be declared in a removed file. A bare member-name rule
                // would excuse a leftover call on the migrated type whenever any removed type has a member of that name.
                if (q.Count < 2) return null;
                var recv = Names.Simple(q[0]);
                // a partial type with a cut part is declared in a removed file too, but its remaining parts are migrated code: only keyed pairs are excused
                if (ix.Types.Contains(recv) && !ix.PartialTypesWithRemovedParts.Contains(recv)) return "receiver type declared in a not-done file";
                return ix.DeclaredOn(recv, q[1]) ? "member declared on the receiver (or base/partial) in a not-done file" : null;
            case "CS0535": case "CS0534":
                if (q.Count < 2) return null;
                var impl = Names.Simple(q[0]);
                return ix.PartialTypesWithRemovedParts.Contains(impl) && ix.Members.Contains((impl, Names.MemberOf(q[1]))) ? "partial part in a not-done file declares the member" : null;
            case "RS0016": case "RS0017":
                return PublicApi(d, q);
            case "CS1574": case "CS1580": case "CS0118": case "CS1503": case "CS0029": case "CS0266": case "RS0036": case "RS0041":
                if (d.Code is "RS0036" or "RS0041" && SignatureMentionsRemoved(d.File, d.Line))
                    return "the declaration's signature names a type declared in a not-done file";
                return q.Any(n => Names.TypeTokens(n).Any(ix.Types.Contains) || (d.Code is "CS1574" or "CS1580" && ix.Members.Any(m => m.Member == Names.MemberOf(n))))
                    ? "names a type/member declared in a not-done file" : null;
            default:
                return null;
        }
    }

    string? PublicApi(Diag d, List<string> q)
    {
        if (q.Count < 1) return null;
        if (d.Code == "RS0016" && d.File.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) && SignatureMentionsRemoved(d.File, d.Line))
            return "the declaration's signature names a type declared in a not-done file";
        var sym = Regex.Replace(q[0].Split(" -> ")[0], @"^((const|static|override|abstract|virtual|sealed|readonly|implicit|explicit|operator)\s+)+", "");
        sym = Regex.Replace(sym, @"\s*=\s*.*$", "");
        sym = Regex.Replace(sym, @"\(.*$", "");
        var parts = Regex.Replace(sym, "<[^<>]*>", "").Split('.');
        if (parts.Length >= 2 && ix.Members.Contains((parts[^2], parts[^1]))) return "symbol declared in a not-done file";
        bool accessor = parts.Length >= 3 && parts[^1] is "get" or "set" or "init";
        if (accessor && ix.Members.Contains((parts[^3], parts[^2]))) return "symbol declared in a not-done file";
        if (d.Code == "RS0017")
        {
            var declaring = accessor ? parts[^3] : parts.Length >= 2 ? parts[^2] : "";
            if (ix.Types.Contains(declaring) && !ix.PartialTypesWithRemovedParts.Contains(declaring)) return "declaring type declared in a not-done file";
        }
        // the declared signature no longer matches only because a parameter or return type is now an error type
        var full = q[0];
        var sig = (full.Contains('(') ? full[full.IndexOf('(')..] : "") + (full.Contains(" -> ", StringComparison.Ordinal) ? full[full.IndexOf(" -> ", StringComparison.Ordinal)..] : "");
        if (Names.TypeTokens(sig).Any(ix.Types.Contains)) return "signature names a type declared in a not-done file";
        return d.Code == "RS0017" && parts.Length >= 1 && ix.Types.Contains(parts[^1]) ? "type declared in a not-done file" : null;
    }

    bool PartialDeclaredIn(string file, string type) =>
        readSource(file) is { } t && Regex.IsMatch(t, @"\bpartial\s+(class|struct|record)\s+" + Regex.Escape(type) + @"\b");

    SyntaxTree? Tree(string file)
    {
        if (trees.TryGetValue(file, out var t)) return t;
        return trees[file] = readSource(file) is { } s ? CSharpSyntaxTree.ParseText(s) : null;
    }

    // the declaration on the diagnostic's line has a parameter, return or property type declared in a not-done file
    bool SignatureMentionsRemoved(string file, int line)
    {
        if (Tree(file) is not { } tree) return false;
        var text = tree.GetText();
        if (line < 1 || line > text.Lines.Count) return false;
        var span = text.Lines[line - 1].Span;
        var node = tree.GetRoot().DescendantNodes(span).OfType<MemberDeclarationSyntax>().LastOrDefault(m => m.Span.IntersectsWith(span));
        if (node == null) return false;
        var typeTexts = node switch
        {
            MethodDeclarationSyntax m => m.ParameterList.Parameters.Select(p => p.Type?.ToString() ?? "").Append(m.ReturnType.ToString()),
            PropertyDeclarationSyntax p => [p.Type.ToString()],
            FieldDeclarationSyntax f => [f.Declaration.Type.ToString()],
            ConstructorDeclarationSyntax k => k.ParameterList.Parameters.Select(p => p.Type?.ToString() ?? ""),
            TypeDeclarationSyntax t => (t.ParameterList?.Parameters.Select(p => p.Type?.ToString() ?? "") ?? []).Concat(t.Members.OfType<PropertyDeclarationSyntax>().Select(p => p.Type.ToString())),
            _ => [],
        };
        return typeTexts.Any(t => Names.TypeTokens(t).Any(ix.Types.Contains));
    }
}

static class Gate
{
    // Comments and XML docs are dropped, string and char literals are kept intact (same rule as rop-state.cs).
    static readonly Regex CommentRe = new(@"/\*.*?\*/|//[^\r\n]*|(""(?:[^""\\\r\n]|\\.)*""|@""(?:[^""]|"""")*""|'(?:\\.|[^'\\\r\n])')", RegexOptions.Singleline | RegexOptions.Compiled);
    public static bool IsCarrier(string text, Regex carrier) => carrier.IsMatch(CommentRe.Replace(text, m => m.Groups[1].Success ? m.Value : " "));

    public static int Run(GateOptions o, Runner run, Action<string> log)
    {
        var sw = Stopwatch.StartNew();
        var pdir = Path.Combine(o.Root, "src", o.Package);
        var proj = Path.Combine(pdir, o.Package + ".csproj");
        if (!File.Exists(proj)) { Console.Error.WriteLine($"infrastructure error: {proj} does not exist"); return 2; }
        // a --root below the repository gives paths that are not the repository's: the diff would be empty and the gate would pass vacuously
        var (tc, tout, _) = run("git", $"-C \"{o.Root}\" rev-parse --show-toplevel", null);
        if (tc != 0 || tout.FirstOrDefault(s => s.Length > 0) is not { } top
            || !Cli.PathCmp.Equals(Cli.Norm(top).TrimEnd(Path.DirectorySeparatorChar), o.Root.TrimEnd(Path.DirectorySeparatorChar)))
        { Console.Error.WriteLine($"infrastructure error: --root {o.Root} is not the top level of a git repository"); return 2; }
        Directory.CreateDirectory(o.OutDir);
        string Rel(string f) => f.StartsWith(o.Root, OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase) ? Path.GetRelativePath(o.Root, f).Replace('\\', '/') : f;

        // done set of the package, derived from the tree on every run
        var changed = new HashSet<string>(Cli.PathCmp);
        void Git(string a, bool must)
        {
            var (c, so, se) = run("git", $"-C \"{o.Root}\" -c core.quotepath=false {a}", null);
            if (c != 0) { if (must) throw new InvalidOperationException($"git {a} failed: {string.Join(' ', se.Take(3))}"); return; }
            foreach (var f in so.Where(s => s.Length > 0)) changed.Add(Cli.Norm(Path.Combine(o.Root, f)));
        }
        try
        {
            Git($"diff --name-only {o.BaseRef}...HEAD", true);
            if (o.Worktree) { Git("diff --name-only HEAD", true); Git("ls-files --others --exclude-standard", true); }
        }
        catch (InvalidOperationException e) { Console.Error.WriteLine("infrastructure error: " + e.Message); return 2; }

        var files = Directory.EnumerateFiles(pdir, "*.cs", SearchOption.AllDirectories)
            .Where(f => !Regex.IsMatch(Path.GetRelativePath(pdir, f), @"(^|[\\/])(bin|obj)[\\/]")).Select(Path.GetFullPath).ToList();
        var texts = files.ToDictionary(f => f, File.ReadAllText, Cli.PathCmp);
        var done = files.Where(changed.Contains).ToList();
        var removed = new HashSet<string>(files.Where(f => !changed.Contains(f) && IsCarrier(texts[f], o.Carrier)), Cli.PathCmp);
        log($"{o.Package}: {files.Count} files, done {done.Count}, not-done with carrier {removed.Count} (removed from the partial compile)");
        var fileSet = new HashSet<string>(files, Cli.PathCmp);
        var ix = DeclIndex.Build(files.Select(f => (f, texts[f], removed.Contains(f))));

        // the cut: the not-done carrier files leave the compile
        var propsPath = Path.Combine(o.OutDir, $"RopPartial.{o.Package}.props");
        new XDocument(new XElement("Project", new XElement("ItemGroup", removed.Order(StringComparer.Ordinal).Select(f => new XElement("Compile", new XAttribute("Remove", f))))))
            .Save(propsPath);

        // csc command line from MSBuild, without running csc
        var (mc, mout, merr) = run("dotnet",
            $"msbuild \"{proj}\" {(o.NoRestore ? "" : "-restore ")}-p:Configuration=Release -t:Compile -p:SkipCompilerExecution=true -p:ProvideCommandLineArgs=true -p:BuildProjectReferences=false -p:CustomBeforeMicrosoftCSharpTargets=\"{propsPath}\" -getItem:CscCommandLineArgs", o.Root);
        File.WriteAllLines(Path.Combine(o.OutDir, $"_gate-{o.Package}-msbuild.log"), mout.Concat(merr));
        if (mc != 0) { Console.Error.WriteLine($"infrastructure error: msbuild exited {mc}: {mout.Concat(merr).FirstOrDefault(l => l.Contains("error", StringComparison.OrdinalIgnoreCase))?.Trim() ?? "see the msbuild log"}"); return 2; }
        string[] cargs;
        try
        {
            var json = System.Text.Json.JsonDocument.Parse(string.Join('\n', mout.SkipWhile(s => !s.TrimStart().StartsWith('{'))));
            cargs = [.. json.RootElement.GetProperty("Items").GetProperty("CscCommandLineArgs").EnumerateArray().Select(e => e.GetProperty("Identity").GetString()!)];
        }
        catch (Exception e) when (e is System.Text.Json.JsonException or KeyNotFoundException or InvalidOperationException)
        {
            var first = mout.Concat(merr).FirstOrDefault(l => l.Contains(": error ", StringComparison.Ordinal)) ?? "no csc command line in the msbuild output";
            Console.Error.WriteLine($"infrastructure error (msbuild exit {mc}): {first.Trim()}");
            return 2;
        }

        var parsed = CSharpCommandLineParser.Default.Parse(cargs, pdir, sdkDirectory: null);
        if (parsed.Errors.Any(e => e.Id == "CS1617"))
        {
            // the repository's LangVersion can be newer than the Roslyn this tool references (CS1617): compile as preview, said out loud
            var lv = cargs.FirstOrDefault(a => a.StartsWith("/langversion:", StringComparison.OrdinalIgnoreCase) || a.StartsWith("-langversion:", StringComparison.OrdinalIgnoreCase));
            log($"warning: {lv} is not known to the Roslyn of this tool: compiling with /langversion:preview");
            parsed = CSharpCommandLineParser.Default.Parse([.. cargs.Select(a => a == lv ? "/langversion:preview" : a)], pdir, sdkDirectory: null);
        }
        var parseErrors = parsed.Errors.Where(e => e.Severity == DiagnosticSeverity.Error).ToList();
        if (parseErrors.Count > 0) { Console.Error.WriteLine("infrastructure error: the csc command line does not parse: " + string.Join("; ", parseErrors.Take(3).Select(e => e.GetMessage(CultureInfo.InvariantCulture)))); return 2; }
        var trees = parsed.SourceFiles.Select(s => { var p = Cli.Norm(s.Path); return CSharpSyntaxTree.ParseText(File.ReadAllText(p), parsed.ParseOptions, p); }).ToList();
        var mrefs = parsed.MetadataReferences.Select(r => (MetadataReference)MetadataReference.CreateFromFile(Cli.Norm(r.Reference))).ToList();
        var compilation = CSharpCompilation.Create(Path.GetFileNameWithoutExtension(parsed.OutputFileName), trees, mrefs, parsed.CompilationOptions);
        var loader = new Loader();
        var anRefs = parsed.AnalyzerReferences.Select(a => new AnalyzerFileReference(Path.GetFullPath(Cli.Norm(a.FilePath), pdir), loader)).ToList();
        // the same file can arrive twice (a project item and a package item): a raw list gives false RS0025
        var additional = parsed.AdditionalFiles.Select(a => Cli.Norm(Path.GetFullPath(a.Path, pdir))).Distinct(Cli.PathCmp).Select(a => (AdditionalText)new FileText(a)).ToList();
        // an analyzer or generator that cannot be loaded would silently check less: any load failure is an infrastructure error
        var loadFailures = new List<string>();
        foreach (var a in anRefs)
        {
            if (!File.Exists(a.FullPath)) loadFailures.Add("missing file " + a.FullPath);
            a.AnalyzerLoadFailed += (_, e) => { lock (loadFailures) loadFailures.Add($"{Path.GetFileName(a.FullPath)}: {e.ErrorCode} {e.TypeName} {e.Message}"); };
        }
        var generators = anRefs.SelectMany(a => a.GetGenerators(LanguageNames.CSharp)).ToList();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generators, additional, (CSharpParseOptions)parsed.ParseOptions);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var withGen, out var genDiags);
        var all = withGen.GetDiagnostics().ToList();
        // diagnostics the generators report themselves (for example SYSLIB10xx of the LoggerMessage generator) are not in GetDiagnostics()
        all.AddRange(genDiags.Where(g => g.Severity is DiagnosticSeverity.Error or DiagnosticSeverity.Warning));
        // a generator that loads but throws at run time reports only here (CS8785): it must not go unseen
        var genFailures = genDiags.Where(g => g.Id is "CS8784" or "CS8785").Select(g => "generator failed: " + g.GetMessage(CultureInfo.InvariantCulture)).ToList();
        var publicApi = anRefs.Where(a => string.Equals(Path.GetFileName(a.FullPath), "Microsoft.CodeAnalysis.PublicApiAnalyzers.dll", StringComparison.OrdinalIgnoreCase)
                || Path.GetFileName(a.FullPath).StartsWith("Microsoft.CodeAnalysis.PublicApiAnalyzers", StringComparison.OrdinalIgnoreCase))
            .SelectMany(a => a.GetAnalyzers(LanguageNames.CSharp)).ToList();
        if (publicApi.Count > 0)
            all.AddRange(withGen.WithAnalyzers([.. publicApi], new AnalyzerOptions([.. additional])).GetAnalyzerDiagnosticsAsync().GetAwaiter().GetResult());
        else if (additional.Any(a => Path.GetFileName(a.Path).StartsWith("PublicAPI.", StringComparison.OrdinalIgnoreCase)))
            loadFailures.Add("the package has PublicAPI.* files but no PublicApiAnalyzers ran: its public API would go unchecked");
        loadFailures.AddRange(genFailures);
        if (loadFailures.Count > 0)
        {
            foreach (var f in loadFailures.Take(5)) Console.Error.WriteLine("infrastructure error: " + f);
            return 2;
        }
        var nowarn = parsed.CompilationOptions.SpecificDiagnosticOptions.Where(kv => kv.Value == ReportDiagnostic.Suppress).Select(kv => kv.Key).ToHashSet(StringComparer.Ordinal);
        var diags = all.Where(d => d.Severity is DiagnosticSeverity.Error or DiagnosticSeverity.Warning && !nowarn.Contains(d.Id) && !d.IsSuppressed)
            .Select(d => new Diag(d.Location.SourceTree?.FilePath is { Length: > 0 } fp ? Cli.Norm(fp) : d.Location.GetLineSpan().Path ?? "",
                d.Location.GetLineSpan().StartLinePosition.Line + 1, d.Id, d.GetMessage(CultureInfo.InvariantCulture)))
            .Distinct().ToList();
        log($"roslyn: {trees.Count} trees, {generators.Count} generators, {publicApi.Count} public API analyzers, {all.Count} raw diagnostics");

        var classifier = new Classifier(ix, f => fileSet.Contains(f) && !changed.Contains(f), f => texts.TryGetValue(f, out var t) ? t : File.Exists(f) ? File.ReadAllText(f) : null);
        var classified = classifier.Classify(diags);
        int failing = 0;
        var tolerated = new List<(string Code, string Reason)>();
        var report = new List<string>();
        foreach (var (d, reason) in classified)
        {
            var line = $"{d.Code} {Rel(d.File)}({d.Line}) {Names.Short(d.Msg)}";
            if (reason != null) { tolerated.Add((d.Code, reason)); report.Add($"TOLERATED [{reason}] {line}"); if (o.Verbose) log("  TOLERATED " + line + $" [{reason}]"); }
            else { failing++; report.Add("FAIL " + line); log("  FAIL      " + line); }
        }
        File.WriteAllLines(Path.Combine(o.OutDir, $"_gate-{o.Package}.log"), report);
        foreach (var g in tolerated.GroupBy(r => r.Reason))
            log($"  tolerated by [{g.Key}]: {g.Count()} ({string.Join(", ", g.GroupBy(x => x.Code).Select(x => x.Key + "=" + x.Count()))})");
        log($"diagnostics {diags.Count}: tolerated {tolerated.Count}, failing {failing}; {sw.Elapsed.TotalSeconds:F1} s");

        int formatFailing = 0;
        if (o.Format && done.Count > 0)
        {
            var include = string.Join(' ', done.Select(f => $"\"{Path.GetRelativePath(o.Root, f)}\""));
            var (fc, fo, fe) = run("dotnet", $"format whitespace \"{proj}\" --verify-no-changes --no-restore --include {include}", o.Root);
            File.WriteAllLines(Path.Combine(o.OutDir, $"_gate-{o.Package}-format.log"), fo.Concat(fe));
            if (fc != 0) { formatFailing = 1; log("  FAIL      dotnet format whitespace reports changes in the done files (see _gate-" + o.Package + "-format.log)"); }
        }
        var pass = failing == 0 && formatFailing == 0;
        log(pass ? "GATE: PASS" : "GATE: FAIL");
        return pass ? 0 : 1;
    }

    // Used by the self-test: the diagnostics of the last run, by code and tolerated or not.
    public static (int Exit, List<string> Lines) RunCaptured(GateOptions o)
    {
        var lines = new List<string>();
        var rc = Run(o, Proc.Run, lines.Add);
        return (rc, lines);
    }
}

sealed class Loader : IAnalyzerAssemblyLoader
{
    public void AddDependencyLocation(string fullPath) { }
    public System.Reflection.Assembly LoadFromPath(string fullPath) => System.Reflection.Assembly.LoadFrom(fullPath);
}

sealed class FileText(string path) : AdditionalText
{
    public override string Path => path;
    public override SourceText GetText(CancellationToken cancellationToken = default) => SourceText.From(File.ReadAllText(path));
}

// Built-in checks. The rules run on synthetic diagnostics; the probes a-d run the whole gate on a throw-away worktree
// in which the core handler contract of the Encina package is flipped to a stand-in union (the T00-proto state of #4229).
static class SelfTest
{
    static int failures;
    static void Check(string name, bool ok) { if (!ok) failures++; Console.WriteLine($"  {(ok ? "ok  " : "FAIL")} {name}"); }

    public static int Run(bool noE2e, string root)
    {
        Console.WriteLine("rules");
        Rules();
        if (!noE2e) Probes(root);
        Console.WriteLine(failures == 0 ? "self-test: PASS" : $"self-test: FAIL ({failures})");
        return failures == 0 ? 0 : 1;
    }

    static void Rules()
    {
        var removedSrc = """
            namespace Encina.Gone.Deep;
            public partial class Encina : IEncina { public int Send(int x) => x; public int Publish(int x) => x; }
            public class Widget { public int Count; public string Name { get; set; } = ""; }
            public class Derived : Widget { }
            public delegate void Gone();
            """;
        var ix = DeclIndex.Build([("gone.cs", removedSrc, true), ("done.cs", "namespace N; public partial class Encina { void M() { } }", false)]);
        const string done = "/d/done.cs", notDone = "/d/notdone.cs";
        var sources = new Dictionary<string, string> { [done] = "partial class Encina { void M() { Try(out var r); r.ToString(); } }\n[Obsolete] public static void Api(Gone g) { }\n", [notDone] = "x" };
        var cl = new Classifier(ix, f => f == notDone, f => sources.GetValueOrDefault(f));
        string? R(string code, string msg, string file = done, int line = 1) => cl.Classify([new Diag(file, line, code, msg)])[0].Reason;

        Check("CS0246 naming a removed type is tolerated", R("CS0246", "The type or namespace name 'Widget' could not be found") != null);
        Check("CS0246 naming an unknown type fails", R("CS0246", "The type or namespace name 'Nope' could not be found") == null);
        Check("CS0234 naming a removed namespace segment is tolerated", R("CS0234", "The type or namespace name 'Deep' does not exist in the namespace 'Encina.Gone'") != null);
        Check("CS0234 naming an unknown namespace fails", R("CS0234", "The type or namespace name 'Zzz' does not exist in the namespace 'Encina'") == null);
        Check("CS1061 on a removed receiver type is tolerated", R("CS1061", "'Widget' does not contain a definition for 'Frobnicate'") != null);
        Check("CS1061 on a member of a removed part (keyed pair) is tolerated", R("CS1061", "'Encina' does not contain a definition for 'Send' and no accessible extension method") != null);
        Check("CS1061 on a base-declared member is tolerated", R("CS1061", "'Derived' does not contain a definition for 'Count'") != null);
        Check("CS1061 leftover Bind on the migrated type fails (probe a)", R("CS1061", "'EncinaResult<int>' does not contain a definition for 'Bind'") == null);
        Check("CS1061 Send on the migrated type fails: bare member names are not enough (probe b)", R("CS1061", "'EncinaResult<int>' does not contain a definition for 'Send'") == null);
        Check("CS0535 for a member declared by a removed partial part is tolerated (probe d)", R("CS0535", "'Encina' does not implement interface member 'IEncina.Send(int)'") != null);
        Check("CS0535 for a member no removed part declares fails", R("CS0535", "'Encina' does not implement interface member 'IEncina.Other(int)'") == null);
        Check("CS0535 on a type with no removed part fails", R("CS0535", "'Other' does not implement interface member 'IX.Send(int)'") == null);
        Check("RS0016 for a symbol declared in a removed file is tolerated", R("RS0016", "Symbol 'Widget.Count -> int' is not part of the declared public API") != null);
        Check("RS0016 for a new public symbol fails (probe c)", R("RS0016", "Symbol 'RopProbeC.IsFailure(Encina.EncinaResult<int> r) -> bool' is not part of the declared public API") == null);
        Check("RS0016 whose signature names a removed type is tolerated", R("RS0016", "Symbol 'Api(Gone g) -> void' is not part of the declared public API", done, 2) != null);
        Check("RS0017 whose declaring type is removed is tolerated", R("RS0017", "Symbol 'Encina.Gone.Deep.Widget.Name.init -> void' is part of the declared API, but is either not public or could not be found") != null);
        Check("RS0017 of an unrelated symbol fails", R("RS0017", "Symbol 'Encina.Real.Thing.Go() -> void' is part of the declared API, but is either not public or could not be found") == null);
        Check("CS1591 on the migrated file fails", R("CS1591", "Missing XML comment for publicly visible type or member 'RopProbeC'") == null);
        Check("CS1574 cref naming a removed type is tolerated", R("CS1574", "XML comment has cref attribute 'Widget' that could not be resolved") != null);
        Check("CS1503 naming a removed type is tolerated", R("CS1503", "Argument 1: cannot convert from 'Widget' to 'int'") != null);
        Check("CS1503 between ordinary types fails", R("CS1503", "Argument 1: cannot convert from 'string' to 'int'") == null);
        Check("any diagnostic in a not-done file is tolerated", R("CS0019", "Operator '+' cannot be applied", notDone) != null);
        var cascade = cl.Classify([new Diag(done, 1, "CS0246", "The type or namespace name 'Widget' could not be found"), new Diag(done, 1, "CS0165", "Use of unassigned local variable 'r'")]);
        Check("CS0165 for an out local of a call with a tolerated diagnostic is tolerated", cascade[1].Reason != null);
        Check("CS0165 with no tolerated diagnostic on its line fails", cl.Classify([new Diag(done, 1, "CS0165", "Use of unassigned local variable 'r'")])[0].Reason == null);
        // Encina is a partial type with a cut part: a member that no cut part declares is a real failure, whatever the type's tolerance
        Check("CS1061 wrong member on a partial type with a cut part fails through the keyed path", R("CS1061", "'Encina' does not contain a definition for 'Nope' and no accessible extension method") == null);
        Check("CS0117 wrong member on a partial type with a cut part fails through the keyed path", R("CS0117", "'Encina' does not contain a definition for 'Nope'") == null);
        Check("CS1061 right member on a partial type with a cut part is tolerated through the keyed path", R("CS1061", "'Encina' does not contain a definition for 'Publish' and no accessible extension method") != null);
        Check("RS0017 of an unknown member of a partial type with a cut part fails", R("RS0017", "Symbol 'Encina.Gone.Deep.Encina.Nope() -> void' is part of the declared API, but is either not public or could not be found") == null);
        Infrastructure();
        Check("Cli.Norm accepts backslashes", Cli.Norm(@"a\b").EndsWith(Path.Combine("a", "b"), StringComparison.Ordinal));
        Check("carrier text in comments does not count", !Gate.IsCarrier("// uses Either<A,B>\nclass X {}", new Regex(Cli.DefaultCarrier)) && Gate.IsCarrier("var s = \"Either<\";", new Regex(Cli.DefaultCarrier)));
    }

    // exit 2 paths, driven with a scripted runner: none of them may ever look like a pass
    static void Infrastructure()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "rop-gate-infra-" + Guid.NewGuid().ToString("N"));
        var proj = Path.Combine(tmp, "src", "P", "P.csproj");
        Directory.CreateDirectory(Path.GetDirectoryName(proj)!);
        File.WriteAllText(proj, "<Project/>");
        try
        {
            var carrier = new Regex(Cli.DefaultCarrier);
            GateOptions Opts(string root) => new(root, "P", "origin/main", false, Path.Combine(root, "out"), true, false, false, carrier);
            Runner Scripted(string top, int msbuildExit) => (exe, a, _) =>
                exe == "git" && a.Contains("rev-parse", StringComparison.Ordinal) ? (0, [top], [])
                : exe == "git" ? (0, [], [])
                : (msbuildExit, [], ["error MSB1000: scripted"]);
            var quiet = Console.Error;
            Console.SetError(TextWriter.Null);
            int Exit(GateOptions o, Runner r) { try { return Gate.Run(o, r, _ => { }); } finally { Console.SetError(quiet); } }
            Check("exit 2 when the package csproj is missing", Exit(Opts(Path.Combine(tmp, "nowhere")), Scripted(Path.Combine(tmp, "nowhere"), 0)) == 2);
            Console.SetError(TextWriter.Null);
            Check("exit 2 when --root is not the git top level", Exit(Opts(tmp), Scripted(Path.GetDirectoryName(tmp)!, 0)) == 2);
            Console.SetError(TextWriter.Null);
            Check("exit 2 when msbuild fails", Exit(Opts(tmp), Scripted(tmp, 1)) == 2);
            // a csc command line that names an analyzer which does not exist: the gate must not pass with less checking
            var missing = Path.Combine(tmp, "missing-analyzer.dll").Replace("\\", "\\\\");
            Runner withMissingAnalyzer = (exe, a, _) => exe == "dotnet"
                ? (0, ["{\"Items\":{\"CscCommandLineArgs\":[{\"Identity\":\"/analyzer:" + missing + "\"},{\"Identity\":\"/out:P.dll\"}]}}"], [])
                : Scripted(tmp, 0)(exe, a, null);
            Console.SetError(TextWriter.Null);
            Check("exit 2 when an analyzer of the csc command line is missing", Exit(Opts(tmp), withMissingAnalyzer) == 2);
        }
        finally { Directory.Delete(tmp, true); }
    }

    static string Git(string dir, string a)
    {
        var (c, o, e) = Proc.Run("git", $"-C \"{dir}\" {a}", null);
        if (c != 0) throw new InvalidOperationException($"git {a}: {string.Join(' ', e.Concat(o).Take(3))}");
        return string.Join('\n', o).Trim();
    }

    const string FlipResult = """
        using LanguageExt;
        using static LanguageExt.Prelude;

        namespace Encina;

        #pragma warning disable CA1000 // rop-gate self-test: factory methods on the generic union

        /// <summary>Self-test stand-in for the new result union.</summary>
        /// <typeparam name="TValue">Success value type.</typeparam>
        public readonly struct EncinaResult<TValue>
        {
            private readonly TValue? _value;
            private readonly EncinaError _error;

            private EncinaResult(TValue? value, EncinaError error, bool isSuccess)
            {
                _value = value;
                _error = error;
                IsSuccess = isSuccess;
            }

            /// <summary>Gets a value indicating whether the result is a success.</summary>
            public bool IsSuccess { get; }

            /// <summary>Creates a success.</summary>
            /// <param name="value">The value.</param>
            /// <returns>The result.</returns>
            public static EncinaResult<TValue> Success(TValue value) => new(value, default, true);

            /// <summary>Creates a failure.</summary>
            /// <param name="error">The error.</param>
            /// <returns>The result.</returns>
            public static EncinaResult<TValue> Failure(EncinaError error) => new(default, error, false);

            /// <summary>Matches the result.</summary>
            /// <typeparam name="TOut">Output type.</typeparam>
            /// <param name="onSuccess">Success branch.</param>
            /// <param name="onFailure">Failure branch.</param>
            /// <returns>The branch result.</returns>
            public TOut Match<TOut>(Func<TValue, TOut> onSuccess, Func<EncinaError, TOut> onFailure)
            {
                ArgumentNullException.ThrowIfNull(onSuccess);
                ArgumentNullException.ThrowIfNull(onFailure);
                return IsSuccess ? onSuccess(_value!) : onFailure(_error);
            }

            internal Either<EncinaError, TValue> ToEither()
                => IsSuccess ? Right<EncinaError, TValue>(_value!) : Left<EncinaError, TValue>(_error);
        }
        """;

    const string FlipApi = """
        Encina.EncinaResult<TValue>
        Encina.EncinaResult<TValue>.EncinaResult() -> void
        Encina.EncinaResult<TValue>.IsSuccess.get -> bool
        Encina.EncinaResult<TValue>.Match<TOut>(System.Func<TValue, TOut>! onSuccess, System.Func<Encina.EncinaError, TOut>! onFailure) -> TOut
        static Encina.EncinaResult<TValue>.Success(TValue value) -> Encina.EncinaResult<TValue>
        static Encina.EncinaResult<TValue>.Failure(Encina.EncinaError error) -> Encina.EncinaResult<TValue>
        """;

    static void Probes(string root)
    {
        Console.WriteLine("probes (throw-away worktree of HEAD, handler contract of Encina flipped to a stand-in union)");
        var wt = Path.Combine(root, "artifacts", "rop", "gate-selftest", "wt");
        string head;
        try
        {
            head = Git(root, "rev-parse HEAD");
            if (Directory.Exists(wt)) { Proc.Run("git", $"-C \"{root}\" worktree remove --force \"{wt}\"", null); if (Directory.Exists(wt)) Directory.Delete(wt, true); }
            Directory.CreateDirectory(Path.GetDirectoryName(wt)!);
            Git(root, $"worktree add --detach \"{wt}\" {head}");
        }
        catch (InvalidOperationException e) { Check("worktree for the probes: " + e.Message, false); return; }
        try
        {
            var handler = Path.Combine(wt, "src", "Encina", "Abstractions", "IRequestHandler.cs");
            const string oldSig = "Task<Either<EncinaError, TResponse>> Handle(TRequest request, CancellationToken cancellationToken);";
            var src = File.ReadAllText(handler);
            if (!src.Contains(oldSig, StringComparison.Ordinal)) { Check("IRequestHandler.Handle has the contract the probes flip (the self-test needs updating)", false); return; }
            File.WriteAllText(handler, src.Replace(oldSig, "Task<EncinaResult<TResponse>> Handle(TRequest request, CancellationToken cancellationToken);", StringComparison.Ordinal));
            File.WriteAllText(Path.Combine(wt, "src", "Encina", "Abstractions", "EncinaResult.cs"), FlipResult.ReplaceLineEndings("\n") + "\n");
            var api = Path.Combine(wt, "src", "Encina", "PublicAPI.Unshipped.txt");
            const string oldApi = "System.Threading.Tasks.Task<LanguageExt.Either<Encina.EncinaError, TResponse>>!";
            var apiText = File.ReadAllText(api);
            if (!apiText.Contains("Encina.IRequestHandler<TRequest, TResponse>.Handle(", StringComparison.Ordinal)) { Check("PublicAPI.Unshipped.txt lists IRequestHandler.Handle", false); return; }
            var lines = apiText.ReplaceLineEndings("\n").Split('\n').Select(l => l.StartsWith("Encina.IRequestHandler<TRequest, TResponse>.Handle(", StringComparison.Ordinal) ? l.Replace(oldApi, "System.Threading.Tasks.Task<Encina.EncinaResult<TResponse>>!", StringComparison.Ordinal) : l);
            File.WriteAllText(api, string.Join('\n', lines).TrimEnd('\n') + "\n" + FlipApi.ReplaceLineEndings("\n") + "\n");
            Git(wt, "add -A"); Git(wt, "-c user.name=rop-gate -c user.email=rop-gate@localhost commit -q -m selftest-flip");

            var o = new GateOptions(wt, "Encina", head, false, Path.Combine(wt, "artifacts", "rop", "gate"), false, false, false, new Regex(Cli.DefaultCarrier, RegexOptions.Compiled));
            var baseline = Gate.RunCaptured(o);
            var sum = baseline.Lines.FirstOrDefault(l => l.StartsWith("diagnostics ", StringComparison.Ordinal)) ?? "";
            Console.WriteLine("    " + sum);
            Check("baseline: every diagnostic of the flipped state is tolerated (PASS)", baseline.Exit == 0 && sum.Contains("failing 0", StringComparison.Ordinal));

            var wo = o with { Worktree = true };
            // a probe is a new file in the done set (untracked files count with --worktree); `codes` entries are alternatives separated by |
            (int Exit, List<string> Fails, List<string> Lines) Probe(string name, string relDir, string file, string text)
            {
                var path = Path.Combine(wt, "src", "Encina", relDir, file);
                File.WriteAllText(path, text.ReplaceLineEndings("\n"));
                var r = Gate.RunCaptured(wo);
                File.Delete(path);
                var fails = r.Lines.Where(l => l.TrimStart().StartsWith("FAIL", StringComparison.Ordinal)).ToList();
                Console.WriteLine($"    {name}: exit {r.Exit}; failing: {string.Join(", ", fails.Select(f => f.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries)[1]).Distinct())}");
                return (r.Exit, fails, r.Lines);
            }
            static bool Has(List<string> fails, string alternatives) => alternatives.Split('|').Any(c => fails.Any(f => f.Contains(" " + c + " ", StringComparison.Ordinal)));

            // LanguageExt still ships extension methods named Bind, so while it is referenced the same leftover is CS0411/CS1929 instead of CS1061
            var a = Probe("a", "Abstractions", "RopProbeA.cs", "namespace Encina;\ninternal static class RopProbeA { internal static void Run(EncinaResult<int> result) { _ = result.Bind(x => x); } }\n");
            Check("probe a: leftover result.Bind on the new union fails (CS1061, or CS0411/CS1929 while LanguageExt extensions are in scope)", a.Exit == 1 && Has(a.Fails, "CS1061|CS0411|CS1929"));
            var a2 = Probe("a2", "Abstractions", "RopProbeA2.cs", "namespace Encina;\ninternal static class RopProbeA2 { internal static bool Run(EncinaResult<int> result) => result.IsRight; }\n");
            Check("probe a2: leftover result.IsRight on the new union fails with CS1061", a2.Exit == 1 && Has(a2.Fails, "CS1061"));
            var b = Probe("b", "Abstractions", "RopProbeB.cs", "namespace Encina;\ninternal static class RopProbeB { internal static void Run(EncinaResult<int> result) { _ = result.Send(1); } }\n");
            Check("probe b: result.Send (a member of a not-done file) fails under the keyed rule", b.Exit == 1 && Has(b.Fails, "CS1061"));
            var c = Probe("c", "Abstractions", "RopProbeC.cs", "namespace Encina;\npublic static class RopProbeC { public static bool IsFailure(EncinaResult<int> r) => !r.IsSuccess; }\n");
            Check("probe c: a new public symbol without a PublicAPI line fails with RS0016 and CS1591", c.Exit == 1 && Has(c.Fails, "RS0016") && Has(c.Fails, "CS1591"));
            // probe d: a done file adds a part of the partial class Encina whose interface member lives in a part that is cut out
            var d = Probe("d", "Core", "RopProbeD.cs", "#pragma warning disable CS1591, RS0016 // the probe is about CS0535 only\nnamespace Encina;\ninternal interface IRopProbeD { void Send(); }\npublic sealed partial class Encina : IRopProbeD { }\n");
            // probe e: a generator-reported diagnostic (not part of Compilation.GetDiagnostics) in a done file decides the verdict
            var e = Probe("e", "Abstractions", "RopProbeE.cs", "using Microsoft.Extensions.Logging;\nnamespace Encina;\n#pragma warning disable CS1591, RS0016\npublic static partial class RopProbeE\n{\n    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = \"x {Missing}\")]\n    public static partial void Bad(ILogger logger);\n}\n");
            Check("probe e: a generator error in a done file (SYSLIB1014/SYSLIB1015) fails", e.Exit == 1 && Has(e.Fails, "SYSLIB1014|SYSLIB1015"));
            var cs0535 = d.Lines.Where(l => l.Contains("CS0535", StringComparison.Ordinal)).ToList();
            Console.WriteLine($"    d: CS0535 lines: {cs0535.Count}");
            Check("probe d: a partial Encina split across done and not-done files has its CS0535 tolerated (PASS)",
                d.Exit == 0 && cs0535.Count > 0 && cs0535.All(l => !l.TrimStart().StartsWith("FAIL", StringComparison.Ordinal)));
        }
        finally
        {
            if (!Keep) Proc.Run("git", $"-C \"{root}\" worktree remove --force \"{wt}\"", null);
            else Console.WriteLine("    worktree kept: " + wt);
        }
    }
    public static bool Keep;
}

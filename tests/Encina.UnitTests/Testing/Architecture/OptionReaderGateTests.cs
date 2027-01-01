using System.Reflection;
using System.Text.Json;

using Encina.Testing.Architecture;

using Shouldly;

namespace Encina.UnitTests.Testing.Architecture;

/// <summary>
/// The option-reader gate of #3480 (gate A of <c>docs/engineering/ci-gates.md</c>): every public property of a public
/// <c>*Options</c>, <c>*Settings</c> or <c>*Configuration</c> class in a shipped <c>src/</c> assembly has a reader
/// outside its own declaration and its own validator, except the offenders listed in
/// <c>.github/option-reader-baseline.json</c>, which can only shrink.
/// </summary>
/// <remarks>
/// <para>
/// The assemblies are the shipped <c>Encina*.dll</c> files in the test output directory;
/// <see cref="EverySourcePackageIsScanned"/> fails when a <c>src/</c> project is missing from it.
/// </para>
/// <para>
/// When the gate fails on a new property: make the code read it where it takes effect, or delete it. When it fails on
/// a baseline entry that is no longer unread: remove that entry from the baseline and lower its <c>ceiling</c> in the
/// same change.
/// </para>
/// </remarks>
public sealed class OptionReaderGateTests
{
    private const string BaselinePath = ".github/option-reader-baseline.json";

    // src/ projects that Encina.UnitTests does not reference, so they are not scanned; each declares no option type.
    // Encina.Security.ABAC.Analyzers is a Roslyn analyzer loaded by the compiler, not a runtime reference;
    // Encina.Testing.TUnit brings the TUnit test platform, which cannot share a test host with xUnit.
    private static readonly string[] NotScanned = ["Encina.Security.ABAC.Analyzers", "Encina.Testing.TUnit"];

    private static readonly Lazy<IReadOnlyList<OptionPropertyReadResult>> Results =
        new(() => OptionReaderRule.Analyze(LoadShippedAssemblies()));

    [Fact]
    public void UnreadOptionProperties_MatchTheBaselineExactly()
    {
        var baseline = ReadBaseline();
        var switches = baseline.ValidatorSwitches.ToHashSet(StringComparer.Ordinal);
        var unread = Results.Value
            .Where(result => result.IsUnread && !switches.Contains(result.Id))
            .Select(static result => result.Id);

        var violations = OptionReaderRule.CompareWithBaseline(unread, baseline.Items);

        violations.ShouldBeEmpty(string.Join(Environment.NewLine, violations));
    }

    [Fact]
    public void ValidatorSwitches_AreStillReadOnlyByTheirValidator()
    {
        // A validator switch (AllowInsecureHttp, AllowLocalEndpoints) configures the validation itself, so its
        // validator is its only reader by design. An entry that is now read elsewhere, or no longer read at all, is stale;
        // any other property name is not a validator switch and belongs in the unread baseline instead.
        var byId = Results.Value.ToDictionary(static result => result.Id, StringComparer.Ordinal);

        var stale = ReadBaseline().ValidatorSwitches
            .Where(id => !byId.TryGetValue(id, out var result) || result.Kind != OptionPropertyReadKind.ValidatorOnly
                || result.PropertyName is not ("AllowInsecureHttp" or "AllowLocalEndpoints"))
            .ToList();

        stale.ShouldBeEmpty("remove these entries from validatorSwitches: " + string.Join(", ", stale));
    }

    [Fact]
    public void Baseline_CeilingEqualsItsItemCount_AndListsAreSorted()
    {
        var baseline = ReadBaseline();

        baseline.Ceiling.ShouldBe(baseline.Items.Count, "the ceiling is the number of listed items; lower both together");
        baseline.Items.ShouldBe(baseline.Items.Order(StringComparer.Ordinal).ToList(), "keep the baseline items in ordinal order");
        baseline.ValidatorSwitches.ShouldBe(baseline.ValidatorSwitches.Order(StringComparer.Ordinal).Distinct().ToList(),
            "keep the validator switches unique and in ordinal order");
    }

    [Fact]
    public void TheScan_FindsOptionPropertiesAndReaders()
    {
        Results.Value.Count.ShouldBeGreaterThan(1000, "the scan must see the option types of the whole src/ tree");
        Results.Value.Count(static result => result.Kind == OptionPropertyReadKind.Read)
            .ShouldBeGreaterThan(Results.Value.Count / 2, "most option properties have a reader");
        // The rule skips types that fail to load, so a load failure here would let a dead option escape the gate.
        Should.NotThrow(() => LoadShippedAssemblies().ForEach(static assembly => assembly.GetTypes()));
    }

    [Fact]
    public void EverySourcePackageIsScanned()
    {
        var root = FindRepositoryRoot();
        var projects = Directory.EnumerateFiles(Path.Combine(root, "src"), "*.csproj", SearchOption.AllDirectories)
            .Where(static path => !IsBuildOutput(path))
            .Select(Path.GetFileNameWithoutExtension)
            .OfType<string>()
            .Where(IsShippedPackage)
            .ToList();
        var scanned = LoadShippedAssemblies().Select(static assembly => assembly.GetName().Name).ToHashSet(StringComparer.Ordinal);

        var missing = projects.Where(project => !scanned.Contains(project) && !NotScanned.Contains(project, StringComparer.Ordinal))
            .Order(StringComparer.Ordinal)
            .ToList();

        missing.ShouldBeEmpty("These src/ projects are not in the test output, so their option types are not scanned; " +
            "add a ProjectReference from Encina.UnitTests: " + string.Join(", ", missing));
    }

    private static Baseline ReadBaseline()
    {
        using var stream = File.OpenRead(Path.Combine(FindRepositoryRoot(), BaselinePath));
        using var document = JsonDocument.Parse(stream);
        var root = document.RootElement;
        var unread = root.GetProperty("unread");

        return new Baseline(
            unread.GetProperty("ceiling").GetInt32(),
            Strings(unread.GetProperty("items")),
            Strings(root.GetProperty("validatorSwitches").GetProperty("items")));
    }

    private static List<string> Strings(JsonElement array) =>
        array.EnumerateArray().Select(static item => item.GetString()!).ToList();

    private static string FindRepositoryRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Encina.slnx")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException($"Encina.slnx not found above {AppContext.BaseDirectory}.");
    }

    private static bool IsBuildOutput(string path) =>
        path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
        || path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal);

    private static List<Assembly> LoadShippedAssemblies() =>
        Directory.EnumerateFiles(AppContext.BaseDirectory, "Encina*.dll")
            .Select(Path.GetFileNameWithoutExtension)
            .OfType<string>()
            .Where(IsShippedPackage)
            .Order(StringComparer.Ordinal)
            .Select(static name => Assembly.Load(new AssemblyName(name)))
            .ToList();

    private static bool IsShippedPackage(string name) =>
        !name.EndsWith("Tests", StringComparison.Ordinal)
        && !name.Contains(".TestInfrastructure", StringComparison.Ordinal)
        && !name.Contains(".Testing.Examples", StringComparison.Ordinal);

    private sealed record Baseline(int Ceiling, IReadOnlyList<string> Items, IReadOnlyList<string> ValidatorSwitches);
}

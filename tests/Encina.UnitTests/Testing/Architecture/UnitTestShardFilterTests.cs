using System.Buffers;
using System.Reflection;

using Xunit.v3;

using YamlDotNet.RepresentationModel;

namespace Encina.UnitTests.Testing.Architecture;

/// <summary>
/// Keeps every test of this assembly in exactly one shard of the <c>test-unit</c> matrix of
/// <c>ci.yml</c> and <c>ci-full.yml</c> (issue #5432): the <c>Remaining</c> shard is the complement of the
/// other shards, so a new namespace runs without anybody editing a workflow.
/// </summary>
/// <remarks>
/// The filters are evaluated with the VSTest rules they rely on: <c>~</c> is a case-insensitive
/// "contains" on the fully qualified name, <c>|</c> joins inclusions and <c>&amp;</c> joins exclusions.
/// Any other syntax is rejected, so a filter this test cannot evaluate fails instead of passing.
/// </remarks>
public sealed class UnitTestShardFilterTests
{
    private const string RemainingShard = "Remaining";
    private const string Include = "FullyQualifiedName~";
    private const string Exclude = "FullyQualifiedName!~";

    private static readonly SearchValues<char> Operators = SearchValues.Create("|&!~=() ");

    public static TheoryData<string> Workflows => new("ci.yml", "ci-full.yml");

    [Theory]
    [MemberData(nameof(Workflows))]
    public void EveryTestClass_IsSelectedByExactlyOneShard(string workflow)
    {
        var shards = ReadShards(workflow);
        var tests = TestNames();

        // Guards against a reflection scan that finds nothing and passes on an empty list.
        tests.ShouldContain(t => t.Class == typeof(UnitTestShardFilterTests).FullName);

        var violations = tests
            .Select(t => (t.Class, Selected: shards.Where(s => s.Selects(t.FullyQualifiedName)).Select(s => s.Name).ToList()))
            .Where(t => t.Selected.Count != 1)
            .Select(t => t.Selected.Count == 0
                ? $"{workflow}: no shard runs {t.Class}"
                : $"{workflow}: {t.Class} runs in several shards ({string.Join(", ", t.Selected)})")
            .Distinct()
            .Order(StringComparer.Ordinal)
            .ToList();

        violations.ShouldBeEmpty(string.Join(Environment.NewLine, violations));
    }

    [Theory]
    [MemberData(nameof(Workflows))]
    public void RemainingShard_NegatesExactlyTheTermsOfTheOtherShards(string workflow)
    {
        var shards = ReadShards(workflow);
        var remaining = shards.Single(s => s.Name == RemainingShard);
        var others = shards.Where(s => s.Name != RemainingShard).ToList();

        remaining.IsComplement.ShouldBeTrue($"{workflow}: the {RemainingShard} filter must be made of {Exclude} terms joined with &.");
        others.Where(s => s.IsComplement).Select(s => s.Name)
            .ShouldBeEmpty($"{workflow}: only the {RemainingShard} shard may exclude terms.");

        var included = others.SelectMany(s => s.Terms).ToList();
        var violations = included.Except(remaining.Terms, StringComparer.Ordinal)
            .Select(term => $"{workflow}: {RemainingShard} does not exclude '{term}'")
            .Concat(remaining.Terms.Except(included, StringComparer.Ordinal)
                .Select(term => $"{workflow}: {RemainingShard} excludes '{term}', which no other shard includes"))
            .ToList();

        violations.ShouldBeEmpty(string.Join(Environment.NewLine, violations));
    }

    private static List<(string Class, string FullyQualifiedName)> TestNames() =>
    [
        .. from type in typeof(UnitTestShardFilterTests).Assembly.GetTypes()
           where type.IsClass && (!type.IsAbstract || type.IsSealed) && !type.ContainsGenericParameters
           from method in type.GetMethods(
               BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy |
               BindingFlags.Public | BindingFlags.NonPublic)
           where method.GetCustomAttributes(inherit: true).OfType<IFactAttribute>().Any()
           select (type.FullName!, $"{type.FullName}.{method.Name}"),
    ];

    private static List<Shard> ReadShards(string workflow)
    {
        var path = Path.Combine(FindRepositoryRoot(), ".github", "workflows", workflow);
        var yaml = new YamlStream();
        using (var reader = File.OpenText(path))
        {
            yaml.Load(reader);
        }

        var matrix = (YamlSequenceNode)yaml.Documents[0].RootNode["jobs"]["test-unit"]["strategy"]["matrix"]["shard"];
        var shards = matrix
            .Select(node => ParseShard(workflow, ((YamlScalarNode)node["name"]).Value!, ((YamlScalarNode)node["filter"]).Value!))
            .ToList();

        shards.Count(s => s.Name == RemainingShard)
            .ShouldBe(1, $"{workflow}: the test-unit matrix needs one shard named {RemainingShard}.");
        shards.Count.ShouldBeGreaterThan(1, $"{workflow}: the test-unit matrix has no shard besides {RemainingShard}.");

        return shards;
    }

    private static Shard ParseShard(string workflow, string name, string filter)
    {
        var isComplement = filter.StartsWith(Exclude, StringComparison.Ordinal);
        var prefix = isComplement ? Exclude : Include;
        var parts = filter.Split(isComplement ? '&' : '|');
        var valid = parts.All(part =>
            part.StartsWith(prefix, StringComparison.Ordinal)
            && part.Length > prefix.Length
            && part.AsSpan(prefix.Length).IndexOfAny(Operators) < 0);

        valid.ShouldBeTrue($"{workflow}: the filter of shard {name} is not a list of '{prefix}X' terms: {filter}");

        return new Shard(name, isComplement, [.. parts.Select(part => part[prefix.Length..])]);
    }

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

    private sealed record Shard(string Name, bool IsComplement, IReadOnlyList<string> Terms)
    {
        public bool Selects(string fullyQualifiedName)
        {
            var matches = Terms.Where(term => fullyQualifiedName.Contains(term, StringComparison.OrdinalIgnoreCase));
            return IsComplement ? !matches.Any() : matches.Any();
        }
    }
}

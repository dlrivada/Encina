using Shouldly;

namespace Encina.UnitTests.Testing.Architecture.SourceRules;

/// <summary>
/// The source rules of #5166 over <c>src/</c>: a new violation fails, and so does a baseline entry whose violation
/// is gone, so the baseline can only shrink. See <c>docs/engineering/source-rules.md</c> for the rules and for how to
/// burn the baseline down.
/// </summary>
public sealed class SourceRulesArchitectureTests
{
    private const string UpdateVariable = "ENCINA_SOURCE_RULES_UPDATE_BASELINE";
    private const string BaselinePath = "tests/Encina.UnitTests/Testing/Architecture/SourceRules/source-rules-baseline.json";

    private static readonly ISourceRule[] Rules = [new CatchMustNotSwallowCancellationRule()];

    /// <summary>
    /// The most entries each rule may have in the baseline. It is only ever lowered: when a pull request removes
    /// entries it lowers the number in the same change, and adding an entry (or regenerating a bigger file) fails
    /// <see cref="Baseline_CountEqualsTheCeiling"/>.
    /// </summary>
    private static readonly Dictionary<string, int> Ceilings = new(StringComparer.Ordinal) { ["R1"] = 690 };

    private static readonly Lazy<(SourceAnalysis Analysis, SourceRuleBaseline Baseline)> Loaded = new(Analyze);

    private static IReadOnlyList<SourceViolation> Violations => Loaded.Value.Analysis.Violations;

    private static SourceRuleBaseline Baseline => Loaded.Value.Baseline;

    [Fact]
    public void Baseline_CountEqualsTheCeiling()
    {
        // Arrange
        var counts = Rules.ToDictionary(static rule => rule.Id, rule => Baseline.Count(rule.Id), StringComparer.Ordinal);

        // Assert
        counts.ShouldBe(
            Ceilings,
            "the baseline never grows: if you removed entries, lower the ceiling in SourceRulesArchitectureTests to the new count "
            + "(the ceiling is only ever lowered); if you added one, fix the violation instead");
    }

    [Fact]
    public void Src_HasNoSyntaxError()
    {
        Loaded.Value.Analysis.SyntaxErrors.ShouldBeEmpty(
            "a file the parser cannot read would silently hide its violations from every rule");
    }

    [Fact]
    public void Src_HasNoViolationOutsideTheBaseline()
    {
        // Act
        var (added, _) = Baseline.Compare(Violations);

        // Assert
        added.Select(static violation => violation.ToString()).ShouldBeEmpty(
            "fix the new violation (see docs/engineering/source-rules.md); never add it to source-rules-baseline.json");
    }

    [Fact]
    public void Baseline_HasNoStaleEntry()
    {
        // Act
        var (_, stale) = Baseline.Compare(Violations);

        // Assert
        stale.ShouldBeEmpty(
            "the violation is fixed or moved: remove the entry from source-rules-baseline.json (the baseline only shrinks)");
    }

    [Fact]
    public void Baseline_FileIsInCanonicalForm()
    {
        // Arrange
        var path = Path.Combine(SourceRuleEngine.FindRepositoryRoot(), BaselinePath);
        var text = File.ReadAllText(path).ReplaceLineEndings("\n");

        // Act
        var canonical = SourceRuleBaseline.Parse(text).Serialize();

        // Assert
        canonical.ShouldBe(text, "keep the file sorted, one line per file, as Serialize writes it");
    }

    private static (SourceAnalysis, SourceRuleBaseline) Analyze()
    {
        var root = SourceRuleEngine.FindRepositoryRoot();
        var analysis = SourceRuleEngine.AnalyzeRepository(root, Rules);
        var path = Path.Combine(root, BaselinePath);

        // Burn-down helper: regenerates the file from the current state. Review the diff: it must only remove lines,
        // and the ceiling above must be lowered to the new count.
        if (Environment.GetEnvironmentVariable(UpdateVariable) == "1")
        {
            File.WriteAllText(path, SourceRuleBaseline.From(analysis.Violations).Serialize());
        }

        return (analysis, SourceRuleBaseline.Parse(File.ReadAllText(path)));
    }
}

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

    private static readonly Lazy<(IReadOnlyList<SourceViolation> Violations, SourceRuleBaseline Baseline)> Analysis = new(Analyze);

    [Fact]
    public void Src_HasNoViolationOutsideTheBaseline()
    {
        // Arrange
        var (violations, baseline) = Analysis.Value;

        // Act
        var (added, _) = baseline.Compare(violations);

        // Assert
        added.Select(static violation => violation.ToString()).ShouldBeEmpty(
            "fix the new violation (see docs/engineering/source-rules.md); never add it to source-rules-baseline.json");
    }

    [Fact]
    public void Baseline_HasNoStaleEntry()
    {
        // Arrange
        var (violations, baseline) = Analysis.Value;

        // Act
        var (_, stale) = baseline.Compare(violations);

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

    private static (IReadOnlyList<SourceViolation>, SourceRuleBaseline) Analyze()
    {
        var root = SourceRuleEngine.FindRepositoryRoot();
        var violations = SourceRuleEngine.AnalyzeRepository(root, Rules);
        var path = Path.Combine(root, BaselinePath);

        // Burn-down helper: regenerates the file from the current state. Review the diff: it must only remove lines.
        if (Environment.GetEnvironmentVariable(UpdateVariable) == "1")
        {
            File.WriteAllText(path, SourceRuleBaseline.From(violations).Serialize());
        }

        return (violations, SourceRuleBaseline.Parse(File.ReadAllText(path)));
    }
}

namespace Encina.Compliance.BreachNotification.Model;

/// <summary>
/// Outcome of evaluating one <see cref="SecurityEvent"/> against the registered detection rules.
/// </summary>
/// <remarks>
/// A rule that returns an error or throws is listed in <see cref="FailedRuleNames"/>; the breaches found
/// by the other rules are still in <see cref="Breaches"/>. An empty <see cref="Breaches"/> list means
/// "no breach" only when <see cref="HasFailedRules"/> is <c>false</c>.
/// </remarks>
public sealed record BreachDetectionResult
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BreachDetectionResult"/> record.
    /// </summary>
    /// <param name="breaches">The potential breaches found by the rules that completed.</param>
    /// <param name="failedRuleNames">The names of the rules that could not be evaluated.</param>
    public BreachDetectionResult(
        IReadOnlyList<PotentialBreach> breaches,
        IReadOnlyList<string> failedRuleNames)
    {
        ArgumentNullException.ThrowIfNull(breaches);
        ArgumentNullException.ThrowIfNull(failedRuleNames);

        Breaches = breaches;
        FailedRuleNames = failedRuleNames;
    }

    /// <summary>Gets the potential breaches found by the rules that completed.</summary>
    public IReadOnlyList<PotentialBreach> Breaches { get; }

    /// <summary>Gets the names of the rules that returned an error or threw.</summary>
    public IReadOnlyList<string> FailedRuleNames { get; }

    /// <summary>Gets a value indicating whether at least one rule could not be evaluated.</summary>
    public bool HasFailedRules => FailedRuleNames.Count > 0;
}

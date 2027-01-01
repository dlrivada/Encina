using Encina.Compliance.DataResidency.Diagnostics;
using Encina.Compliance.DataResidency.Model;

using Microsoft.Extensions.Logging;

namespace Encina.Compliance.DataResidency;

/// <summary>
/// Applies the one conflict rule of event 8626 to the fluent-configured policies, so both hosted
/// services seed the same set: two fluent policies of one category that disagree on regions or
/// <c>RequireAdequacyDecision</c> seed neither (fail closed); agreeing ones are merged.
/// </summary>
internal static class DataResidencyFluentPolicyReconciler
{
    /// <summary>The source name logged for a fluent-configured policy.</summary>
    internal const string FluentSource = "FluentConfiguration";

    /// <summary>
    /// Reduces the configured policies to one entry per category.
    /// </summary>
    /// <param name="entries">The configured fluent policies.</param>
    /// <param name="logger">The logger that receives event 8626 for each conflicting category.</param>
    /// <returns>
    /// The reconciled policies (agreeing duplicates merged, their transfer bases united) and the
    /// categories left unseeded because of a conflict.
    /// </returns>
    internal static (List<DataResidencyFluentPolicyEntry> Policies, HashSet<string> Conflicted) Reconcile(
        IReadOnlyList<DataResidencyFluentPolicyEntry> entries,
        ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(logger);

        var accepted = new Dictionary<string, DataResidencyFluentPolicyEntry>(StringComparer.OrdinalIgnoreCase);
        var conflicted = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var entry in entries)
        {
            if (conflicted.Contains(entry.DataCategory))
            {
                continue;
            }

            if (!accepted.TryGetValue(entry.DataCategory, out var first))
            {
                accepted[entry.DataCategory] = entry;
            }
            else if (SameDeclaration(first, entry))
            {
                accepted[entry.DataCategory] = first with
                {
                    AllowedTransferBases = [.. first.AllowedTransferBases.Union(entry.AllowedTransferBases)],
                };
            }
            else
            {
                accepted.Remove(entry.DataCategory);
                conflicted.Add(entry.DataCategory);
                logger.ResidencyCategoryConflict(entry.DataCategory, FluentSource, FluentSource);
            }
        }

        return ([.. accepted.Values], conflicted);
    }

    private static bool SameDeclaration(DataResidencyFluentPolicyEntry first, DataResidencyFluentPolicyEntry other) =>
        first.RequireAdequacyDecision == other.RequireAdequacyDecision
        && first.AllowedRegions.Select(r => r.Code).ToHashSet(StringComparer.OrdinalIgnoreCase)
            .SetEquals(other.AllowedRegions.Select(r => r.Code));
}

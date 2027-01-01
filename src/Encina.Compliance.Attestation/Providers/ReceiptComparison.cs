using System.Collections.Frozen;
using System.Security.Cryptography;
using System.Text;

using Encina.Compliance.Attestation.Model;

namespace Encina.Compliance.Attestation.Providers;

/// <summary>
/// Comparison helpers shared by the self-hosted attestation providers when they check
/// a presented receipt against the receipt they stored.
/// </summary>
internal static class ReceiptComparison
{
    /// <summary>
    /// Compares two signatures in constant time.
    /// </summary>
    internal static bool SignaturesEqual(string a, string b)
    {
        var bytesA = Encoding.UTF8.GetBytes(a);
        var bytesB = Encoding.UTF8.GetBytes(b);
        return CryptographicOperations.FixedTimeEquals(bytesA, bytesB);
    }

    /// <summary>
    /// Returns true when the presented receipt is identical to the stored one on every
    /// field a forger would have to reproduce. The signature comparison always runs
    /// (it is evaluated before the field checks) so the timing does not depend on other fields.
    /// </summary>
    internal static bool MatchesStored(AttestationReceipt presented, AttestationReceipt stored)
    {
        var signaturesMatch = SignaturesEqual(presented.Signature, stored.Signature);
        return presented.AttestationId == stored.AttestationId
            && signaturesMatch
            && presented.ContentHash == stored.ContentHash
            && presented.AttestedAtUtc == stored.AttestedAtUtc
            && presented.ProviderName == stored.ProviderName
            && ProofMetadataEquals(presented.ProofMetadata, stored.ProofMetadata);
    }

    /// <summary>
    /// Compares two proof-metadata dictionaries by content (both null counts as equal).
    /// </summary>
    internal static bool ProofMetadataEquals(
        FrozenDictionary<string, string>? left,
        FrozenDictionary<string, string>? right)
    {
        if (ReferenceEquals(left, right)) return true;
        if (left is null || right is null) return false;
        if (left.Count != right.Count) return false;

        return ContainsAllEntries(left, right);
    }

    private static bool ContainsAllEntries(
        FrozenDictionary<string, string> expected,
        FrozenDictionary<string, string> actual)
    {
        foreach (var kvp in expected)
        {
            if (!actual.TryGetValue(kvp.Key, out var value) || value != kvp.Value)
                return false;
        }

        return true;
    }
}

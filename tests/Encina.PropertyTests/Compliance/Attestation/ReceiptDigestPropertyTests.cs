using Encina.Compliance.Attestation.Model;
using Encina.Compliance.Attestation.Providers;

using FsCheck;
using FsCheck.Xunit;

namespace Encina.PropertyTests.Compliance.Attestation;

/// <summary>
/// Property-based tests for <see cref="ReceiptDigest"/>: the digest is deterministic and changes
/// when any bound receipt field changes.
/// </summary>
[Trait("Category", "Property")]
[Trait("Feature", "Attestation")]
public sealed class ReceiptDigestPropertyTests
{
    private static AttestationReceipt Receipt(Guid recordId, string? correlationId, int seconds) => new()
    {
        AttestationId = Guid.Empty,
        AuditRecordId = recordId,
        ContentHash = "hash",
        Signature = "sig",
        ProviderName = "Http",
        CorrelationId = correlationId,
        AttestedAtUtc = DateTimeOffset.UnixEpoch.AddSeconds(seconds)
    };

    [Property(MaxTest = 100)]
    public bool Compute_SameReceipt_IsDeterministicLowerHex(Guid recordId, string? correlationId, int seconds)
    {
        var receipt = Receipt(recordId, correlationId, seconds);
        var digest = ReceiptDigest.Compute(receipt);

        return digest == ReceiptDigest.Compute(receipt with { })
            && digest.Length == 64
            && digest.All(c => char.IsAsciiHexDigitLower(c) || char.IsAsciiDigit(c));
    }

    [Property(MaxTest = 100)]
    public bool Compute_AnyBoundFieldChanged_ChangesTheDigest(
        Guid recordId, string? correlationId, int seconds, PositiveInt milliseconds, byte field)
    {
        var receipt = Receipt(recordId, correlationId, seconds);
        var later = TimeSpan.FromMilliseconds(milliseconds.Get);

        var changed = (field % 7) switch
        {
            0 => receipt with { AuditRecordId = Guid.NewGuid() },
            1 => receipt with { ContentHash = receipt.ContentHash + "0" },
            2 => receipt with { CorrelationId = correlationId + "x" },
            3 => receipt with { CorrelationId = correlationId is null ? "" : null },
            4 => receipt with { AttestedAtUtc = receipt.AttestedAtUtc + later },
            5 => receipt with { ProviderName = receipt.ProviderName + "x" },
            _ => receipt with { ExpiresAtUtc = receipt.AttestedAtUtc + later }
        };

        return ReceiptDigest.Compute(changed) != ReceiptDigest.Compute(receipt);
    }

    [Property(MaxTest = 200)]
    public bool Compute_DifferentCorrelationIds_GiveDifferentDigests(string? first, string? second)
    {
        var id = Guid.Empty;
        var same = string.Equals(first, second, StringComparison.Ordinal);

        return (ReceiptDigest.Compute(Receipt(id, first, 0)) == ReceiptDigest.Compute(Receipt(id, second, 0)))
            == same;
    }
}

using System.Collections.Frozen;

using Encina.Compliance.Attestation.Model;
using Encina.Compliance.Attestation.Providers;

namespace Encina.UnitTests.Compliance.Attestation;

[Trait("Category", "Unit")]
[Trait("Feature", "Attestation")]
public sealed class ReceiptComparisonTests
{
    private static readonly Guid AttestationId = Guid.NewGuid();
    private static readonly Guid RecordId = Guid.NewGuid();
    private static readonly DateTimeOffset At = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static FrozenDictionary<string, string> Meta(params (string Key, string Value)[] items) =>
        items.ToDictionary(i => i.Key, i => i.Value).ToFrozenDictionary();

    private static AttestationReceipt Receipt(
        Guid? id = null,
        string hash = "h",
        DateTimeOffset? at = null,
        string provider = "p",
        string signature = "sig",
        FrozenDictionary<string, string>? meta = null) => new()
        {
            AttestationId = id ?? AttestationId,
            AuditRecordId = RecordId,
            ContentHash = hash,
            AttestedAtUtc = at ?? At,
            ProviderName = provider,
            Signature = signature,
            ProofMetadata = meta ?? Meta(("k", "v"))
        };

    [Theory]
    [InlineData("abc", "abc", true)]
    [InlineData("abc", "abd", false)]
    [InlineData("abc", "abcd", false)]
    [InlineData("", "", true)]
    public void SignaturesEqual_ComparesContent(string a, string b, bool expected) =>
        ReceiptComparison.SignaturesEqual(a, b).ShouldBe(expected);

    [Fact]
    public void ProofMetadataEquals_SameInstance_ReturnsTrue()
    {
        var m = Meta(("a", "1"));
        ReceiptComparison.ProofMetadataEquals(m, m).ShouldBeTrue();
    }

    [Fact]
    public void ProofMetadataEquals_BothNull_ReturnsTrue() =>
        ReceiptComparison.ProofMetadataEquals(null, null).ShouldBeTrue();

    [Fact]
    public void ProofMetadataEquals_LeftNull_ReturnsFalse() =>
        ReceiptComparison.ProofMetadataEquals(null, Meta(("a", "1"))).ShouldBeFalse();

    [Fact]
    public void ProofMetadataEquals_RightNull_ReturnsFalse() =>
        ReceiptComparison.ProofMetadataEquals(Meta(("a", "1")), null).ShouldBeFalse();

    [Fact]
    public void ProofMetadataEquals_DifferentCount_ReturnsFalse() =>
        ReceiptComparison.ProofMetadataEquals(Meta(("a", "1")), Meta(("a", "1"), ("b", "2"))).ShouldBeFalse();

    [Fact]
    public void ProofMetadataEquals_SameCountDifferentKey_ReturnsFalse() =>
        ReceiptComparison.ProofMetadataEquals(Meta(("a", "1")), Meta(("b", "1"))).ShouldBeFalse();

    [Fact]
    public void ProofMetadataEquals_SameKeyDifferentValue_ReturnsFalse() =>
        ReceiptComparison.ProofMetadataEquals(Meta(("a", "1")), Meta(("a", "2"))).ShouldBeFalse();

    [Fact]
    public void ProofMetadataEquals_EqualContentDifferentInstances_ReturnsTrue() =>
        ReceiptComparison.ProofMetadataEquals(Meta(("a", "1"), ("b", "2")), Meta(("b", "2"), ("a", "1"))).ShouldBeTrue();

    [Fact]
    public void MatchesStored_IdenticalReceipts_ReturnsTrue() =>
        ReceiptComparison.MatchesStored(Receipt(), Receipt()).ShouldBeTrue();

    [Fact]
    public void MatchesStored_DifferentAttestationId_ReturnsFalse() =>
        ReceiptComparison.MatchesStored(Receipt(id: Guid.NewGuid()), Receipt()).ShouldBeFalse();

    [Fact]
    public void MatchesStored_DifferentSignature_ReturnsFalse() =>
        ReceiptComparison.MatchesStored(Receipt(signature: "other"), Receipt()).ShouldBeFalse();

    [Fact]
    public void MatchesStored_DifferentContentHash_ReturnsFalse() =>
        ReceiptComparison.MatchesStored(Receipt(hash: "x"), Receipt()).ShouldBeFalse();

    [Fact]
    public void MatchesStored_DifferentAttestedAt_ReturnsFalse() =>
        ReceiptComparison.MatchesStored(Receipt(at: At.AddSeconds(1)), Receipt()).ShouldBeFalse();

    [Fact]
    public void MatchesStored_DifferentProvider_ReturnsFalse() =>
        ReceiptComparison.MatchesStored(Receipt(provider: "q"), Receipt()).ShouldBeFalse();

    [Fact]
    public void MatchesStored_DifferentProofMetadata_ReturnsFalse() =>
        ReceiptComparison.MatchesStored(Receipt(meta: Meta(("k", "other"))), Receipt()).ShouldBeFalse();
}

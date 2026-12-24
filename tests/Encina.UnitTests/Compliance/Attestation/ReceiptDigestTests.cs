using Encina.Compliance.Attestation.Providers;

using Shouldly;

namespace Encina.UnitTests.Compliance.Attestation;

[Trait("Category", "Unit")]
[Trait("Feature", "Attestation")]
public sealed class ReceiptDigestTests
{
    private static readonly Guid RecordId = new("11111111-2222-3333-4444-555555555555");
    private static readonly DateTimeOffset AttestedAt = new(2026, 1, 2, 3, 4, 5, 678, TimeSpan.Zero);

    private const string ContentHash = "015abd7f5cc57a2dd94b7590f04ad8084273905ee33ec5cebeae62276a97f862";

    // The test vector published in docs/features/audit-attestation.md.
    private const string VectorText =
        "{\"v\":1,\"record_id\":\"11111111-2222-3333-4444-555555555555\","
        + "\"content_hash\":\"015abd7f5cc57a2dd94b7590f04ad8084273905ee33ec5cebeae62276a97f862\","
        + "\"correlation_id\":\"corr-1\",\"attested_at_utc\":\"2026-01-02T03:04:05.678Z\","
        + "\"provider_name\":\"Http\",\"expires_at_utc\":null}";

    private static string Encode(
        string? correlationId = "corr-1",
        DateTimeOffset? attestedAt = null,
        DateTimeOffset? expiresAt = null) =>
        ReceiptDigest.Encode(RecordId, ContentHash, correlationId, attestedAt ?? AttestedAt, "Http", expiresAt);

    [Fact]
    public void Encode_DocumentedVector_ProducesTheDocumentedText() => Encode().ShouldBe(VectorText);

    [Fact]
    public void Compute_DocumentedVector_ProducesTheDocumentedDigest() =>
        ReceiptDigest.Compute(RecordId, ContentHash, "corr-1", AttestedAt, "Http", expiresAtUtc: null)
            .ShouldBe("27881d56af7f45e2bb874ae12485f6a41de62cbbeb80783e1ed720332012ea20");

    [Fact]
    public void Encode_NullCorrelationIdAndExpiry_AreJsonNull()
    {
        var text = Encode(correlationId: null);

        text.ShouldContain("\"correlation_id\":null");
        text.ShouldEndWith("\"expires_at_utc\":null}");
    }

    [Fact]
    public void Encode_Expiry_IsWrittenInTheSameInstantFormat() =>
        Encode(expiresAt: AttestedAt.AddDays(1)).ShouldContain("\"expires_at_utc\":\"2026-01-03T03:04:05.678Z\"");

    [Fact]
    public void Encode_SameInstantInAnotherOffset_IsTheSameText() =>
        Encode(attestedAt: AttestedAt.ToOffset(TimeSpan.FromHours(2))).ShouldBe(Encode());

    [Fact]
    public void Encode_ChangeBelowOneMillisecond_IsNotDetected() =>
        Encode(attestedAt: AttestedAt.AddTicks(9_999)).ShouldBe(Encode());

    [Theory]
    [InlineData("a\"b\\c", "a\\\"b\\\\c")]
    [InlineData("\b\t\n\f\r", "\\b\\t\\n\\f\\r")]
    [InlineData("\u0001\u001f", "\\u0001\\u001f")]
    [InlineData("<é+&/>", "<é+&/>")]
    [InlineData("\ud83d\ude00", "\ud83d\ude00")]
    public void Encode_Strings_AreEscapedAsInRfc8785(string value, string escaped) =>
        Encode(correlationId: value).ShouldContain($"\"correlation_id\":\"{escaped}\"");

    [Theory]
    [InlineData(0xD800, "\\ud800")]
    [InlineData(0xDC00, "\\udc00")]
    public void Encode_UnpairedSurrogate_IsEscaped(int codeUnit, string escaped) =>
        Encode(correlationId: "x" + (char)codeUnit).ShouldContain($"\"x{escaped}\"");

    [Fact]
    public void TruncateToMilliseconds_DropsTheRemainderAndKeepsTheOffset()
    {
        var value = new DateTimeOffset(2026, 1, 2, 3, 4, 5, 678, TimeSpan.FromHours(1)).AddTicks(9_999);

        var truncated = ReceiptDigest.TruncateToMilliseconds(value);

        truncated.ShouldBe(new DateTimeOffset(2026, 1, 2, 3, 4, 5, 678, TimeSpan.FromHours(1)));
        truncated.Offset.ShouldBe(TimeSpan.FromHours(1));
    }
}

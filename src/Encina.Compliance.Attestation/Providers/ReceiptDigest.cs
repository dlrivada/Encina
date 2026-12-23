using System.Collections.Frozen;
using System.Globalization;
using System.Text;

using Encina.Compliance.Attestation.Model;

namespace Encina.Compliance.Attestation.Providers;

/// <summary>
/// Versioned digest that binds the fields of an attestation receipt to the value a remote
/// attestation service stores, so that a changed field no longer matches.
/// </summary>
/// <remarks>
/// <para>
/// Version 1 is the lower-case hexadecimal SHA-256 of the UTF-8 bytes of one JSON object without
/// whitespace, with exactly these properties in this order: <c>v</c> (the number 1),
/// <c>record_id</c>, <c>content_hash</c>, <c>correlation_id</c>, <c>attested_at_utc</c>,
/// <c>provider_name</c> and <c>expires_at_utc</c>.
/// </para>
/// <para>
/// Identifiers are written as lower-case hyphenated GUIDs, instants in UTC as
/// <c>yyyy-MM-ddTHH:mm:ss.fffZ</c> (see <see cref="TruncateToMilliseconds"/>) and absent values as
/// <c>null</c>. Strings are escaped as in RFC 8785: only the quotation mark, the backslash and the
/// control characters below U+0020 are escaped, everything else is written literally. RFC 8785
/// rejects an unpaired surrogate; Encina's own rule is to write it as <c>\udxxx</c>.
/// </para>
/// </remarks>
internal static class ReceiptDigest
{
    private const string TimestampFormat = "yyyy-MM-dd'T'HH:mm:ss.fff'Z'";

    private static readonly FrozenDictionary<char, string> ShortEscapes = new Dictionary<char, string>
    {
        ['"'] = "\\\"",
        ['\\'] = "\\\\",
        ['\b'] = "\\b",
        ['\t'] = "\\t",
        ['\n'] = "\\n",
        ['\f'] = "\\f",
        ['\r'] = "\\r"
    }.ToFrozenDictionary();

    /// <summary>
    /// Drops everything below one millisecond. Used both when a receipt is issued and when its
    /// digest is computed, so a receipt read back from a store that keeps milliseconds still matches.
    /// </summary>
    internal static DateTimeOffset TruncateToMilliseconds(DateTimeOffset value) =>
        value.AddTicks(-(value.Ticks % TimeSpan.TicksPerMillisecond));

    /// <summary>
    /// Computes the version 1 digest of a presented receipt.
    /// </summary>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="receipt"/> is null.</exception>
    internal static string Compute(AttestationReceipt receipt)
    {
        ArgumentNullException.ThrowIfNull(receipt);

        return Compute(
            receipt.AuditRecordId,
            receipt.ContentHash,
            receipt.CorrelationId,
            receipt.AttestedAtUtc,
            receipt.ProviderName,
            receipt.ExpiresAtUtc);
    }

    /// <summary>
    /// Computes the version 1 digest from the values a receipt is about to be issued with.
    /// </summary>
    internal static string Compute(
        Guid auditRecordId,
        string? contentHash,
        string? correlationId,
        DateTimeOffset attestedAtUtc,
        string? providerName,
        DateTimeOffset? expiresAtUtc) =>
        ContentHasher.ComputeSha256(Encode(
            auditRecordId, contentHash, correlationId, attestedAtUtc, providerName, expiresAtUtc));

    /// <summary>
    /// Builds the canonical version 1 JSON text that <see cref="Compute(AttestationReceipt)"/> hashes.
    /// </summary>
    internal static string Encode(
        Guid auditRecordId,
        string? contentHash,
        string? correlationId,
        DateTimeOffset attestedAtUtc,
        string? providerName,
        DateTimeOffset? expiresAtUtc)
    {
        var json = new StringBuilder("{\"v\":1,\"record_id\":");
        AppendString(json, auditRecordId.ToString("D"));
        AppendString(json.Append(",\"content_hash\":"), contentHash);
        AppendString(json.Append(",\"correlation_id\":"), correlationId);
        AppendString(json.Append(",\"attested_at_utc\":"), FormatInstant(attestedAtUtc));
        AppendString(json.Append(",\"provider_name\":"), providerName);
        AppendString(
            json.Append(",\"expires_at_utc\":"),
            expiresAtUtc is { } expires ? FormatInstant(expires) : null);
        return json.Append('}').ToString();
    }

    private static string FormatInstant(DateTimeOffset value) =>
        TruncateToMilliseconds(value.ToUniversalTime()).ToString(TimestampFormat, CultureInfo.InvariantCulture);

    private static void AppendString(StringBuilder json, string? value)
    {
        if (value is null)
        {
            json.Append("null");
            return;
        }

        json.Append('"');
        for (var index = 0; index < value.Length; index++)
        {
            AppendCharacter(json, value, index);
        }

        json.Append('"');
    }

    private static void AppendCharacter(StringBuilder json, string value, int index)
    {
        var character = value[index];
        if (ShortEscapes.TryGetValue(character, out var escape))
        {
            json.Append(escape);
        }
        else if (character < ' ' || IsUnpairedSurrogate(value, index))
        {
            json.Append("\\u").Append(((int)character).ToString("x4", CultureInfo.InvariantCulture));
        }
        else
        {
            json.Append(character);
        }
    }

    // UTF-8 would turn any unpaired surrogate into U+FFFD, so two different strings would hash alike.
    private static bool IsUnpairedSurrogate(string value, int index) =>
        char.IsSurrogate(value[index])
        && !char.IsSurrogatePair(value, index)
        && !(index > 0 && char.IsSurrogatePair(value, index - 1));
}

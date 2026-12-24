using System.Text.Json;
using System.Text.Json.Serialization;

namespace Encina.Audit.Marten.Crypto;

/// <summary>
/// Contains information about a temporal encryption key, including its material and lifecycle status.
/// </summary>
/// <remarks>
/// <para>
/// Returned by <see cref="ITemporalKeyProvider"/> operations. The <see cref="KeyMaterial"/>
/// contains the raw AES-256 key bytes (32 bytes) used for encryption and decryption.
/// </para>
/// <para>
/// <b>Security:</b> Key material must never be logged, serialized to disk, or exposed
/// in error messages or diagnostics. <see cref="ToString"/> omits it, and System.Text.Json writes every
/// property except the key material (it cannot be ignored with <c>[JsonIgnore]</c> because the property is
/// <c>required</c>, so the type has a converter, #3853). The type is never read back from JSON: the
/// persisted document is <c>TemporalKeyDocument</c>, not this type.
/// </para>
/// </remarks>
[JsonConverter(typeof(TemporalKeyInfoJsonConverter))]
public sealed record TemporalKeyInfo
{
    /// <summary>
    /// The time period this key covers (e.g., <c>"2026-03"</c>, <c>"2026-Q1"</c>, <c>"2026"</c>).
    /// </summary>
    public required string Period { get; init; }

    /// <summary>
    /// AES-256 key material (32 bytes) used for field-level encryption/decryption.
    /// </summary>
    /// <remarks>
    /// Generated via <see cref="System.Security.Cryptography.RandomNumberGenerator"/> on first use.
    /// Must NEVER be logged or exposed in diagnostics.
    /// </remarks>
    public required byte[] KeyMaterial { get; init; }

    /// <summary>
    /// Version number of this key (monotonically increasing, starting at 1).
    /// </summary>
    public required int Version { get; init; }

    /// <summary>
    /// Current lifecycle status of this key version.
    /// </summary>
    public required TemporalKeyStatus Status { get; init; }

    /// <summary>
    /// Timestamp when this key version was created (UTC).
    /// </summary>
    public required DateTimeOffset CreatedAtUtc { get; init; }

    /// <summary>
    /// Timestamp when this key was destroyed via crypto-shredding (UTC), or <c>null</c> if still active.
    /// </summary>
    public DateTimeOffset? DestroyedAtUtc { get; init; }

    /// <summary>
    /// Formats the key identifier following the convention <c>"temporal:{period}:v{version}"</c>.
    /// </summary>
    public string KeyId => $"temporal:{Period}:v{Version}";

    /// <summary>
    /// Describes the key with its key material masked as <c>***</c>.
    /// </summary>
    /// <returns>A description of the key that masks the key material.</returns>
    public override string ToString() =>
        $"TemporalKeyInfo {{ Period = {Period}, KeyMaterial = ***, Version = {Version}, Status = {Status}, CreatedAtUtc = {CreatedAtUtc:O}, DestroyedAtUtc = {DestroyedAtUtc:O} }}";
}

/// <summary>Writes a <see cref="TemporalKeyInfo"/> without its key material and refuses to read one.</summary>
/// <remarks>
/// The property names, the enum as a string and the date format are fixed on purpose: the shape never changes
/// with <see cref="JsonSerializerOptions"/>, so no naming policy, no converter list and no option can make this
/// type write its key material.
/// </remarks>
internal sealed class TemporalKeyInfoJsonConverter : JsonConverter<TemporalKeyInfo>
{
    public override TemporalKeyInfo Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        throw new NotSupportedException("A TemporalKeyInfo is never read from JSON: its key material is never serialized.");

    public override void Write(Utf8JsonWriter writer, TemporalKeyInfo value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        writer.WriteString("Period", value.Period);
        writer.WriteNumber("Version", value.Version);
        writer.WriteString("Status", value.Status.ToString());
        writer.WriteString("CreatedAtUtc", value.CreatedAtUtc);
        if (value.DestroyedAtUtc is { } destroyed)
        {
            writer.WriteString("DestroyedAtUtc", destroyed);
        }
        else
        {
            writer.WriteNull("DestroyedAtUtc");
        }

        writer.WriteEndObject();
    }
}

using System.Collections.Frozen;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Encina.Compliance.Attestation.Model;

/// <summary>
/// Immutable receipt proving an audit record was attested at a specific time.
/// </summary>
public sealed record AttestationReceipt
{
    /// <summary>
    /// Gets the unique identifier for this attestation.
    /// </summary>
    public required Guid AttestationId { get; init; }

    /// <summary>
    /// Gets the identifier of the attested audit record.
    /// </summary>
    public required Guid AuditRecordId { get; init; }

    /// <summary>
    /// Gets the SHA-256 content hash of the audit record at attestation time.
    /// </summary>
    public required string ContentHash { get; init; }

    /// <summary>
    /// Gets the UTC timestamp when the attestation was created.
    /// </summary>
    public required DateTimeOffset AttestedAtUtc { get; init; }

    /// <summary>
    /// Gets the name identifying which provider created this attestation.
    /// </summary>
    public required string ProviderName { get; init; }

    /// <summary>
    /// Gets the cryptographic signature or proof binding the content hash to the attestation.
    /// </summary>
    public required string Signature { get; init; }

    /// <summary>
    /// Gets provider-specific proof data (e.g., ledger transaction ID, Merkle tree path, chain index).
    /// </summary>
    /// <remarks>
    /// Backed by <see cref="FrozenDictionary{TKey,TValue}"/> to prevent mutation via cast.
    /// </remarks>
    [JsonConverter(typeof(ProofMetadataJsonConverter))]
    public FrozenDictionary<string, string>? ProofMetadata { get; init; }

    /// <summary>
    /// Gets the correlation identifier propagated from the originating <see cref="AuditRecord"/>.
    /// </summary>
    public string? CorrelationId { get; init; }

    /// <summary>
    /// Gets the optional expiration time for the attestation.
    /// Null means the attestation does not expire.
    /// </summary>
    public DateTimeOffset? ExpiresAtUtc { get; init; }
}

/// <summary>
/// Lets <see cref="AttestationReceipt.ProofMetadata"/> round-trip through System.Text.Json,
/// which writes a <see cref="FrozenDictionary{TKey,TValue}"/> but cannot create one when reading.
/// </summary>
internal sealed class ProofMetadataJsonConverter : JsonConverter<FrozenDictionary<string, string>>
{
    /// <inheritdoc />
    public override FrozenDictionary<string, string>? Read(
        ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        JsonSerializer.Deserialize<Dictionary<string, string>>(ref reader, options)?.ToFrozenDictionary();

    /// <inheritdoc />
    public override void Write(
        Utf8JsonWriter writer, FrozenDictionary<string, string> value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize<IReadOnlyDictionary<string, string>>(writer, value, options);
}

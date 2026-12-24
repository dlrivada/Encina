using System.Collections.Immutable;

namespace Encina.Security.Encryption;

/// <summary>
/// Immutable context for encryption operations, carrying key selection, purpose, and tenant isolation data.
/// </summary>
/// <remarks>
/// <para>
/// The encryption context determines which key is used, the purpose chain for key derivation,
/// and optional associated data for authenticated encryption (AEAD).
/// </para>
/// <para>
/// In multi-tenant applications, <see cref="TenantId"/> enables per-tenant key isolation (the encryptor derives a key
/// per tenant and purpose), typically derived from <see cref="IRequestContext.TenantId"/>.
/// </para>
/// <para>
/// The <see cref="Purpose"/> property follows the .NET Data Protection purpose chain convention,
/// enabling hierarchical key derivation for different encryption contexts.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// var context = new EncryptionContext
/// {
///     KeyId = "master-key-2024",
///     Purpose = "UserProfile.Email",
///     TenantId = requestContext.TenantId
/// };
/// </code>
/// </example>
public sealed record EncryptionContext
{
    /// <summary>
    /// The identifier of the encryption key to use.
    /// </summary>
    /// <remarks>
    /// When <c>null</c>, the current default key from <see cref="Abstractions.IKeyProvider"/> is used.
    /// Specify explicitly for key rotation scenarios or when decrypting with a specific key version.
    /// </remarks>
    public string? KeyId { get; init; }

    /// <summary>
    /// The purpose string for key derivation.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Follows the .NET Data Protection purpose chain convention. Keys derived for one purpose
    /// cannot decrypt data encrypted for a different purpose, providing cryptographic isolation.
    /// </para>
    /// <para>
    /// Example purposes: <c>"UserProfile.Email"</c>, <c>"PaymentInfo.CardNumber"</c>.
    /// </para>
    /// </remarks>
    public string? Purpose { get; init; }

    /// <summary>
    /// Additional authenticated data (AAD) for AEAD algorithms.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Associated data is authenticated but not encrypted. It binds the ciphertext to a specific
    /// context (e.g., user ID, record ID) so that ciphertext cannot be moved between records.
    /// </para>
    /// <para>
    /// For AES-256-GCM, this is passed as the <c>associatedData</c> parameter.
    /// </para>
    /// </remarks>
    public ImmutableArray<byte> AssociatedData { get; init; } = [];

    /// <summary>
    /// Optional tenant identifier for multi-tenant key isolation.
    /// </summary>
    /// <remarks>
    /// The key provider is not involved: the field encryptor derives the AES key of a value from the
    /// provider's master key with HKDF-SHA256 per tenant and purpose, so a value encrypted for one
    /// tenant cannot be decrypted under another. A <c>null</c>, empty or blank tenant is its own case
    /// (no tenant), distinct from any named tenant; the same tenant must be supplied to decrypt.
    /// <see cref="EncryptionOptions.RequireTenant"/> decides whether a missing tenant is denied.
    /// Typically derived from <see cref="IRequestContext.TenantId"/>.
    /// </remarks>
    public string? TenantId { get; init; }

    /// <summary>
    /// The reserved purpose the message encryption provider uses for message payloads.
    /// </summary>
    /// <remarks>
    /// Reserved so that a message payload and an <c>[Encrypt]</c> field never derive the same key;
    /// the encryptor rejects it on any context that is not a message payload.
    /// </remarks>
    internal const string MessagePayloadPurpose = "Encina.Messaging.Payload.v1";

    /// <summary>
    /// Marks the context of a message payload encrypted by <c>Encina.Messaging.Encryption</c>, which carries
    /// no tenant until the message pipeline supplies one (#1164): a missing tenant is then allowed even
    /// when <see cref="EncryptionOptions.RequireTenant"/> is on, and the encryptor logs a warning.
    /// </summary>
    internal bool IsMessagePayload { get; init; }
}

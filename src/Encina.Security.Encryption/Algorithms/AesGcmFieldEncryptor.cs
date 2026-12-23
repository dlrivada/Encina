using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;
using Encina.Security.Encryption.Abstractions;
using LanguageExt;
using Encina.Tenancy;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using static LanguageExt.Prelude;

namespace Encina.Security.Encryption.Algorithms;

/// <summary>
/// Field-level encryptor using AES-256 with Galois/Counter Mode (GCM).
/// </summary>
/// <remarks>
/// <para>
/// Provides authenticated encryption with associated data (AEAD), ensuring both
/// confidentiality and integrity of encrypted values. Uses NIST-approved AES-256-GCM
/// (SP 800-38D) with:
/// <list type="bullet">
/// <item><description>256-bit (32-byte) key size</description></item>
/// <item><description>96-bit (12-byte) nonce, generated per operation via <see cref="RandomNumberGenerator"/></description></item>
/// <item><description>128-bit (16-byte) authentication tag</description></item>
/// </list>
/// </para>
/// <para>
/// Keys are obtained from the injected <see cref="IKeyProvider"/>. If the
/// <see cref="EncryptionContext.KeyId"/> is <c>null</c>, the current active key is used.
/// The provider key is a master key: the key that encrypts a value is derived from it with
/// HKDF-SHA256 per <see cref="EncryptionContext.TenantId"/> and <see cref="EncryptionContext.Purpose"/>,
/// so an envelope cannot be decrypted under another tenant or purpose. When
/// <see cref="EncryptionOptions.RequireTenant"/> is <c>true</c> (or unset while <c>Encina.Tenancy</c> is
/// registered), a missing tenant is denied.
/// </para>
/// <para>
/// Thread-safe: all operations are stateless and use new <see cref="AesGcm"/> instances
/// per operation.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// var encryptor = new AesGcmFieldEncryptor(keyProvider);
/// var context = new EncryptionContext { Purpose = "User.Email" };
///
/// var encrypted = await encryptor.EncryptStringAsync("user@example.com", context);
/// var decrypted = await encryptor.DecryptStringAsync(encrypted.Match(r => r, l => default), context);
/// </code>
/// </example>
internal sealed class AesGcmFieldEncryptor : IFieldEncryptor
{
    /// <summary>
    /// AES-GCM nonce size in bytes (96 bits).
    /// </summary>
    private const int NonceSizeInBytes = 12;

    /// <summary>
    /// AES-GCM authentication tag size in bytes (128 bits).
    /// </summary>
    private const int TagSizeInBytes = 16;

    /// <summary>
    /// Required key size in bytes for AES-256 (256 bits).
    /// </summary>
    private const int KeySizeInBytes = 32;

    /// <summary>
    /// Version label of the HKDF <c>info</c> encoding. A change to the encoding changes the label,
    /// so keys of two encodings can never collide.
    /// </summary>
    private const string KeyDerivationLabel = "Encina.Security.Encryption.FieldKey.v1";

    private readonly IKeyProvider _keyProvider;
    private readonly Action<byte[]> _fillNonce;
    private readonly bool _requireTenant;
    private readonly ILogger? _logger;
    private int _messageWithoutTenantLogged;

    /// <summary>
    /// Initializes a new instance of the <see cref="AesGcmFieldEncryptor"/> class.
    /// </summary>
    /// <param name="keyProvider">The key provider used to retrieve encryption keys.</param>
    /// <param name="options">
    /// The encryption options; when <c>null</c>, <see cref="EncryptionOptions.RequireTenant"/> is not set.
    /// </param>
    /// <param name="serviceProviderIsService">
    /// Detects whether <c>Encina.Tenancy</c> is registered (<c>ITenantProvider</c> is a registered service), which
    /// makes <see cref="EncryptionOptions.RequireTenant"/> default to <c>true</c>. It is used instead of the
    /// provider itself because the provider is scoped and this encryptor is a singleton.
    /// </param>
    /// <param name="logger">The logger for the tenant opt-outs; optional.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="keyProvider"/> is null.</exception>
    public AesGcmFieldEncryptor(
        IKeyProvider keyProvider,
        IOptions<EncryptionOptions>? options = null,
        IServiceProviderIsService? serviceProviderIsService = null,
        ILogger<AesGcmFieldEncryptor>? logger = null)
        : this(keyProvider, fillNonce: null, options, serviceProviderIsService, logger)
    {
    }

    /// <summary>
    /// Initializes a new instance with a replaceable nonce source, so tests can make the
    /// encryption primitive fail (no real input makes <c>AesGcm.Encrypt</c> throw).
    /// </summary>
    /// <param name="keyProvider">The key provider used to retrieve encryption keys.</param>
    /// <param name="fillNonce">Fills the nonce buffer; defaults to <see cref="RandomNumberGenerator.Fill(Span{byte})"/>.</param>
    /// <param name="options">The encryption options; when <c>null</c>, <see cref="EncryptionOptions.RequireTenant"/> is not set.</param>
    /// <param name="serviceProviderIsService">Detects whether <c>Encina.Tenancy</c> is registered.</param>
    /// <param name="logger">The logger for the tenant opt-outs; optional.</param>
    internal AesGcmFieldEncryptor(
        IKeyProvider keyProvider,
        Action<byte[]>? fillNonce,
        IOptions<EncryptionOptions>? options = null,
        IServiceProviderIsService? serviceProviderIsService = null,
        ILogger? logger = null)
    {
        _keyProvider = keyProvider ?? throw new ArgumentNullException(nameof(keyProvider));
        _fillNonce = fillNonce ?? (static nonce => RandomNumberGenerator.Fill(nonce));
        _logger = logger;

        var multiTenant = IsTenancyRegistered(serviceProviderIsService);
        var configured = options?.Value.RequireTenant;
        _requireTenant = configured ?? multiTenant;

        // An explicit opt-out in a multi-tenant application is never silent (SPEC-002 DEC-006).
        if (configured == false && multiTenant)
        {
            LogTenantOptOut();
        }
    }

    private static bool IsTenancyRegistered(IServiceProviderIsService? serviceProviderIsService) =>
        serviceProviderIsService?.IsService(typeof(ITenantProvider)) ?? false;

    private void LogTenantOptOut() =>
        _logger?.LogWarning(
            "Encryption tenant enforcement explicitly disabled (RequireTenant=false) while Encina.Tenancy is registered. "
            + "A value without a tenant will be encrypted and decrypted instead of failing closed.");

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, EncryptedValue>> EncryptStringAsync(
        string plaintext,
        EncryptionContext context,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(plaintext);
        ArgumentNullException.ThrowIfNull(context);

        var plaintextBytes = Encoding.UTF8.GetBytes(plaintext);
        return await EncryptCoreAsync(plaintextBytes, context, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, string>> DecryptStringAsync(
        EncryptedValue encryptedValue,
        EncryptionContext context,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);

        var bytesResult = await DecryptCoreAsync(encryptedValue, context, cancellationToken).ConfigureAwait(false);

        return bytesResult.Map(bytes => Encoding.UTF8.GetString(bytes));
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, EncryptedValue>> EncryptBytesAsync(
        ReadOnlyMemory<byte> plaintext,
        EncryptionContext context,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);

        return await EncryptCoreAsync(plaintext.Span.ToArray(), context, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, byte[]>> DecryptBytesAsync(
        EncryptedValue encryptedValue,
        EncryptionContext context,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);

        return await DecryptCoreAsync(encryptedValue, context, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Core encryption logic using AES-256-GCM.
    /// </summary>
    private async ValueTask<Either<EncinaError, EncryptedValue>> EncryptCoreAsync(
        byte[] plaintext,
        EncryptionContext context,
        CancellationToken cancellationToken)
    {
        // Fail closed: a reserved purpose or a missing mandatory tenant never encrypts.
        if (CheckContext(context) is { } contextError)
        {
            return Left<EncinaError, EncryptedValue>(contextError);
        }

        // Resolve key ID
        var keyIdResult = await ResolveKeyIdAsync(context, cancellationToken).ConfigureAwait(false);
        if (keyIdResult.IsLeft)
        {
            return Left<EncinaError, EncryptedValue>(
                keyIdResult.Match(Right: _ => default!, Left: e => e));
        }

        var keyId = keyIdResult.Match(Right: id => id, Left: _ => string.Empty);

        // Retrieve key material
        var keyResult = await _keyProvider.GetKeyAsync(keyId, cancellationToken).ConfigureAwait(false);
        if (keyResult.IsLeft)
        {
            return Left<EncinaError, EncryptedValue>(
                keyResult.Match(Right: _ => default!, Left: e => e));
        }

        var key = keyResult.Match(Right: k => k, Left: _ => []);

        if (key.Length != KeySizeInBytes)
        {
            return Left<EncinaError, EncryptedValue>(
                EncryptionErrors.KeyNotFound(keyId));
        }

        return EncryptWithKey(key, keyId, plaintext, context);
    }

    private Either<EncinaError, EncryptedValue> EncryptWithKey(
        byte[] key,
        string keyId,
        byte[] plaintext,
        EncryptionContext context)
    {
        try
        {
            // Generate cryptographic nonce
            var nonce = new byte[NonceSizeInBytes];
            _fillNonce(nonce);

            var ciphertext = new byte[plaintext.Length];
            var tag = new byte[TagSizeInBytes];

            // Resolve associated data
            var associatedData = context.AssociatedData.IsDefaultOrEmpty
                ? null
                : context.AssociatedData.AsSpan();

            var fieldKey = DeriveFieldKey(key, context);
            try
            {
                using var aesGcm = new AesGcm(fieldKey, TagSizeInBytes);
                aesGcm.Encrypt(nonce, plaintext, ciphertext, tag, associatedData);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(fieldKey);
            }

            var result = new EncryptedValue
            {
                Ciphertext = [.. ciphertext],
                Algorithm = EncryptionAlgorithm.Aes256Gcm,
                KeyId = keyId,
                Nonce = [.. nonce],
                Tag = [.. tag]
            };

            return Right<EncinaError, EncryptedValue>(result);
        }
        catch (CryptographicException ex)
        {
            return Left<EncinaError, EncryptedValue>(
                EncryptionErrors.EncryptionFailed(keyId, ex));
        }
    }

    /// <summary>
    /// Core decryption logic using AES-256-GCM.
    /// </summary>
    private async ValueTask<Either<EncinaError, byte[]>> DecryptCoreAsync(
        EncryptedValue encryptedValue,
        EncryptionContext context,
        CancellationToken cancellationToken)
    {
        if (CheckContext(context) is { } contextError)
        {
            return Left<EncinaError, byte[]>(contextError);
        }

        var validationError = ValidateEncryptedValue(encryptedValue);
        if (validationError is { } invalid)
        {
            return Left<EncinaError, byte[]>(invalid);
        }

        var keyId = encryptedValue.KeyId;

        // Retrieve key material
        var keyResult = await _keyProvider.GetKeyAsync(keyId, cancellationToken).ConfigureAwait(false);
        if (keyResult.IsLeft)
        {
            return Left<EncinaError, byte[]>(
                keyResult.Match(Right: _ => default!, Left: e => e));
        }

        var key = keyResult.Match(Right: k => k, Left: _ => []);

        if (key.Length != KeySizeInBytes)
        {
            return Left<EncinaError, byte[]>(
                EncryptionErrors.KeyNotFound(keyId));
        }

        return DecryptWithKey(key, encryptedValue, context);
    }

    /// <summary>
    /// Checks the context before any key is read: the message payload purpose is reserved for message
    /// payloads, and a missing tenant is denied when a tenant is required, except for a message payload,
    /// which carries no tenant until #1164 and is allowed through a warning logged once.
    /// </summary>
    private EncinaError? CheckContext(EncryptionContext context)
    {
        if (UsesReservedPurposeOnAField(context))
        {
            return EncryptionErrors.ReservedPurpose();
        }

        return CheckTenant(context);
    }

    private static bool UsesReservedPurposeOnAField(EncryptionContext context) =>
        !context.IsMessagePayload &&
        string.Equals(context.Purpose, EncryptionContext.MessagePayloadPurpose, StringComparison.Ordinal);

    private EncinaError? CheckTenant(EncryptionContext context)
    {
        if (!_requireTenant || !string.IsNullOrWhiteSpace(context.TenantId))
        {
            return null;
        }

        if (!context.IsMessagePayload)
        {
            return EncryptionErrors.TenantRequired();
        }

        LogMessageWithoutTenantOnce();
        return null;
    }

    private void LogMessageWithoutTenantOnce()
    {
        if (Interlocked.Exchange(ref _messageWithoutTenantLogged, 1) == 0)
        {
            _logger?.LogWarning(
                "A message payload is encrypted without a tenant although a tenant is required: the message pipeline "
                + "carries no tenant yet (#1164), so the payload key is not tenant-scoped.");
        }
    }

    private static EncinaError? ValidateEncryptedValue(EncryptedValue encryptedValue)
    {
        if (encryptedValue.Algorithm != EncryptionAlgorithm.Aes256Gcm)
        {
            return EncryptionErrors.AlgorithmNotSupported(encryptedValue.Algorithm);
        }

        // A zero-length ciphertext is valid: AES-GCM authenticates an empty plaintext through the tag.
        if (encryptedValue.Ciphertext.IsDefault ||
            !HasValidNonceAndTagLength(encryptedValue))
        {
            return EncryptionErrors.InvalidCiphertext();
        }

        return null;
    }

    // AesGcm.Decrypt throws ArgumentException (not CryptographicException) for a nonce that is
    // not 12 bytes or a tag that is not 16 bytes; reject them here so the Either API never throws.
    // Default and empty arrays have length 0 and are rejected too.
    private static bool HasValidNonceAndTagLength(EncryptedValue encryptedValue) =>
        !encryptedValue.Nonce.IsDefault &&
        !encryptedValue.Tag.IsDefault &&
        encryptedValue.Nonce.Length == NonceSizeInBytes &&
        encryptedValue.Tag.Length == TagSizeInBytes;

    private static Either<EncinaError, byte[]> DecryptWithKey(
        byte[] key,
        EncryptedValue encryptedValue,
        EncryptionContext context)
    {
        try
        {
            var plaintext = new byte[encryptedValue.Ciphertext.Length];

            // Resolve associated data
            var associatedData = context.AssociatedData.IsDefaultOrEmpty
                ? null
                : context.AssociatedData.AsSpan();

            var fieldKey = DeriveFieldKey(key, context);
            try
            {
                using var aesGcm = new AesGcm(fieldKey, TagSizeInBytes);
                aesGcm.Decrypt(
                    encryptedValue.Nonce.AsSpan(),
                    encryptedValue.Ciphertext.AsSpan(),
                    encryptedValue.Tag.AsSpan(),
                    plaintext,
                    associatedData);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(fieldKey);
            }

            return Right<EncinaError, byte[]>(plaintext);
        }
        catch (CryptographicException)
        {
            // Tag verification failures, wrong keys and tampered ciphertext are indistinguishable
            // by design: one generic error with no key id and no exception, so callers get no oracle.
            return Left<EncinaError, byte[]>(EncryptionErrors.InvalidCiphertext());
        }
    }

    /// <summary>
    /// Derives the AES-256 key of one tenant and purpose from the master key with HKDF-SHA256.
    /// </summary>
    /// <remarks>
    /// The HKDF <c>info</c> is the version label followed by the tenant and the purpose, each as a
    /// presence byte (0 = absent, 1 = present) and, when present, a 4-byte big-endian length and
    /// the UTF-8 bytes. A <c>null</c> or blank tenant is absent; a <c>null</c> purpose is absent and
    /// differs from an empty one. The unambiguous encoding makes two different pairs never share an
    /// <c>info</c>, so they never share a key.
    /// </remarks>
    internal static byte[] DeriveFieldKey(byte[] masterKey, EncryptionContext context)
    {
        var info = BuildKeyInfo(context.TenantId, context.Purpose);
        return HKDF.DeriveKey(HashAlgorithmName.SHA256, masterKey, KeySizeInBytes, salt: [], info: info);
    }

    private static byte[] BuildKeyInfo(string? tenantId, string? purpose)
    {
        using var stream = new MemoryStream();
        WriteField(stream, KeyDerivationLabel);
        WriteOptionalField(stream, string.IsNullOrWhiteSpace(tenantId) ? null : tenantId);
        WriteOptionalField(stream, purpose);
        return stream.ToArray();
    }

    private static void WriteOptionalField(MemoryStream stream, string? value)
    {
        if (value is null)
        {
            stream.WriteByte(0);
            return;
        }

        stream.WriteByte(1);
        WriteField(stream, value);
    }

    private static void WriteField(MemoryStream stream, string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        Span<byte> length = stackalloc byte[sizeof(int)];
        System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(length, bytes.Length);
        stream.Write(length);
        stream.Write(bytes);
    }

    /// <summary>
    /// Resolves the key ID to use for encryption, preferring the context's explicit key ID
    /// over the current active key from the provider.
    /// </summary>
    private async ValueTask<Either<EncinaError, string>> ResolveKeyIdAsync(
        EncryptionContext context,
        CancellationToken cancellationToken)
    {
        if (context.KeyId is not null)
        {
            return Right<EncinaError, string>(context.KeyId);
        }

        return await _keyProvider.GetCurrentKeyIdAsync(cancellationToken).ConfigureAwait(false);
    }
}

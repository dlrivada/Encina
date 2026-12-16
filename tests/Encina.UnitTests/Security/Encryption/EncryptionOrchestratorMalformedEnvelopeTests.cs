using System.Security.Cryptography;
using Encina.Security.Encryption;
using Encina.Security.Encryption.Algorithms;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace Encina.UnitTests.Security.Encryption;

/// <summary>
/// Tests that every malformed or unknown-algorithm ENC:v1 envelope is rejected by
/// <see cref="EncryptionOrchestrator.DecryptAsync{T}"/> and never passed through as decrypted.
/// </summary>
public sealed class EncryptionOrchestratorMalformedEnvelopeTests : IDisposable
{
    private readonly InMemoryKeyProvider _keyProvider;
    private readonly EncryptionOrchestrator _sut;
    private readonly IRequestContext _context;

    public EncryptionOrchestratorMalformedEnvelopeTests()
    {
        _keyProvider = new InMemoryKeyProvider();
        var key = new byte[32];
        RandomNumberGenerator.Fill(key);
        _keyProvider.AddKey("test-key", key);
        _keyProvider.SetCurrentKey("test-key");

        _sut = new EncryptionOrchestrator(
            new AesGcmFieldEncryptor(_keyProvider),
            NullLogger<EncryptionOrchestrator>.Instance);
        _context = RequestContext.CreateForTest(tenantId: "tenant-1");

        EncryptedPropertyCache.ClearCache();
    }

    public void Dispose()
    {
        _keyProvider.Clear();
        EncryptedPropertyCache.ClearCache();
    }

    public static TheoryData<string> MalformedEnvelopes => new()
    {
        "",
        "   ",
        "plain-text",
        "enc:v1:0:test-key:AA==:AA==:AA==",
        "ENC:v1:0:test-key:AA==:AA==",
        "ENC:v1:0:test-key:AA==:AA==:AA==:extra",
        "ENC:v1:abc:test-key:AA==:AA==:AA==",
        "ENC:v1::test-key:AA==:AA==:AA==",
        "ENC:v1:99:test-key:AA==:AA==:AA==",
        "ENC:v1:-1:test-key:AA==:AA==:AA==",
        "ENC:v1:0:test-key:***:AA==:AA==",
        "ENC:v1:0:test-key:AA==:***:AA==",
        "ENC:v1:0:test-key:AA==:AA==:***",
    };

    [Theory]
    [MemberData(nameof(MalformedEnvelopes))]
    public async Task DecryptAsync_MalformedEnvelope_WithFailOnError_ReturnsInvalidCiphertextAndLeavesValue(string payload)
    {
        var cmd = new StrictCommand { Secret = payload };

        var result = await _sut.DecryptAsync(cmd, _context);

        result.IsLeft.ShouldBeTrue();
        var error = result.Match(Right: _ => throw new InvalidOperationException("expected Left"), Left: e => e);
        error.GetCode().IfNone(string.Empty).ShouldBe(EncryptionErrors.InvalidCiphertextCode);
        cmd.Secret.ShouldBe(payload);
    }

    [Theory]
    [MemberData(nameof(MalformedEnvelopes))]
    public async Task DecryptAsync_MalformedEnvelope_WithoutFailOnError_ReturnsRightAndLeavesValue(string payload)
    {
        var cmd = new SoftCommand { Secret = payload };

        var result = await _sut.DecryptAsync(cmd, _context);

        result.IsRight.ShouldBeTrue();
        cmd.Secret.ShouldBe(payload);
    }

    [Fact]
    public async Task DecryptAsync_WellFormedEnvelopeWithTamperedCiphertext_ReturnsErrorAndNeverDecrypts()
    {
        var cmd = new StrictCommand { Secret = "top-secret" };
        (await _sut.EncryptAsync(cmd, _context)).IsRight.ShouldBeTrue();

        var parts = cmd.Secret.Split(':');
        var ciphertext = Convert.FromBase64String(parts[6]);
        ciphertext[0] ^= 0xFF;
        parts[6] = Convert.ToBase64String(ciphertext);
        var tampered = string.Join(':', parts);
        cmd.Secret = tampered;

        var result = await _sut.DecryptAsync(cmd, _context);

        result.IsLeft.ShouldBeTrue();
        var error = result.Match(Right: _ => throw new InvalidOperationException("expected Left"), Left: e => e);
        error.GetCode().IfNone(string.Empty).ShouldBe(EncryptionErrors.InvalidCiphertextCode);
        cmd.Secret.ShouldBe(tampered);
    }

    [Fact]
    public async Task DecryptAsync_TamperedEnvelope_WithoutFailOnError_ReturnsRightAndLeavesValue()
    {
        var cmd = new SoftCommand { Secret = "top-secret" };
        (await _sut.EncryptAsync(cmd, _context)).IsRight.ShouldBeTrue();

        var parts = cmd.Secret.Split(':');
        var ciphertext = Convert.FromBase64String(parts[6]);
        ciphertext[0] ^= 0xFF;
        parts[6] = Convert.ToBase64String(ciphertext);
        var tampered = string.Join(':', parts);
        cmd.Secret = tampered;

        var result = await _sut.DecryptAsync(cmd, _context);

        result.IsRight.ShouldBeTrue();
        cmd.Secret.ShouldBe(tampered);
    }

    [Theory]
    [InlineData(1, 16)]
    [InlineData(11, 16)]
    [InlineData(13, 16)]
    [InlineData(12, 1)]
    [InlineData(12, 15)]
    [InlineData(12, 17)]
    public async Task DecryptAsync_ValidBase64WithWrongNonceOrTagLength_ReturnsInvalidCiphertextAndLeavesValue(
        int nonceLength,
        int tagLength)
    {
        var payload = $"ENC:v1:0:test-key:{Convert.ToBase64String(new byte[nonceLength])}:{Convert.ToBase64String(new byte[tagLength])}:{Convert.ToBase64String(new byte[8])}";
        var cmd = new StrictCommand { Secret = payload };

        var result = await _sut.DecryptAsync(cmd, _context);

        result.IsLeft.ShouldBeTrue();
        var error = result.Match(Right: _ => throw new InvalidOperationException("expected Left"), Left: e => e);
        error.GetCode().IfNone(string.Empty).ShouldBe(EncryptionErrors.InvalidCiphertextCode);
        cmd.Secret.ShouldBe(payload);
    }

    private sealed class StrictCommand
    {
        [Encrypt(Purpose = "Strict")]
        public string Secret { get; set; } = string.Empty;
    }

    private sealed class SoftCommand
    {
        [Encrypt(Purpose = "Soft", FailOnError = false)]
        public string Secret { get; set; } = string.Empty;
    }
}

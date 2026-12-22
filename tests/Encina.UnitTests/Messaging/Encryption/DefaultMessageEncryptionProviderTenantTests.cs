using System.Security.Cryptography;
using Encina.Messaging.Encryption;
using Encina.Messaging.Encryption.Model;
using Encina.Security.Encryption;
using Encina.Security.Encryption.Algorithms;
using Shouldly;

namespace Encina.UnitTests.Messaging.Encryption;

/// <summary>Regression tests for #5266 through the real field encryptor: the message tenant derives the key.</summary>
public sealed class DefaultMessageEncryptionProviderTenantTests
{
    private readonly DefaultMessageEncryptionProvider _provider;

    public DefaultMessageEncryptionProviderTenantTests()
    {
        var keys = new InMemoryKeyProvider();
        var key = new byte[32];
        RandomNumberGenerator.Fill(key);
        keys.AddKey("k1", key);
        keys.SetCurrentKey("k1");
        _provider = new DefaultMessageEncryptionProvider(new AesGcmFieldEncryptor(keys), keys);
    }

    [Fact]
    public async Task DecryptAsync_PayloadOfTenantA_UnderTenantB_ReturnsLeft()
    {
        var payload = (await _provider.EncryptAsync(new byte[] { 1, 2, 3 }, new MessageEncryptionContext { TenantId = "a" }))
            .Match(Right: p => p, Left: _ => null!);

        var result = await _provider.DecryptAsync(payload, new MessageEncryptionContext { TenantId = "b" });

        result.IsLeft.ShouldBeTrue();
    }

    [Fact]
    public async Task DecryptAsync_PayloadOfTenantA_UnderTenantA_RoundTrips()
    {
        var payload = (await _provider.EncryptAsync(new byte[] { 1, 2, 3 }, new MessageEncryptionContext { TenantId = "a" }))
            .Match(Right: p => p, Left: _ => null!);

        var result = await _provider.DecryptAsync(payload, new MessageEncryptionContext { TenantId = "a" });

        result.Match(Right: b => b.ToArray(), Left: _ => []).ShouldBe(new byte[] { 1, 2, 3 });
    }
}

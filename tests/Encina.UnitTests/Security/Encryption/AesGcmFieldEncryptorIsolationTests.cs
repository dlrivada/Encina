using System.Security.Cryptography;
using Encina.Security.Encryption;
using Encina.Security.Encryption.Algorithms;
using Microsoft.Extensions.Options;
using Shouldly;

namespace Encina.UnitTests.Security.Encryption;

/// <summary>
/// Regression tests for #5266: the key is derived per tenant and purpose (HKDF-SHA256), so an
/// envelope cannot be decrypted under another tenant or purpose.
/// </summary>
public sealed class AesGcmFieldEncryptorIsolationTests
{
    private const string KeyId = "master-v1";
    private readonly InMemoryKeyProvider _keys = new();

    public AesGcmFieldEncryptorIsolationTests()
    {
        var key = new byte[32];
        RandomNumberGenerator.Fill(key);
        _keys.AddKey(KeyId, key);
        _keys.SetCurrentKey(KeyId);
    }

    private AesGcmFieldEncryptor Create(bool requireTenant = false) =>
        new(_keys, Options.Create(new EncryptionOptions { RequireTenant = requireTenant }));

    private static EncryptionContext Ctx(string? tenant, string? purpose) =>
        new() { TenantId = tenant, Purpose = purpose };

    [Fact]
    public async Task DecryptStringAsync_DifferentPurpose_ReturnsInvalidCiphertext()
    {
        var sut = Create();
        var encrypted = (await sut.EncryptStringAsync("secret", Ctx("t1", "User.Email"))).Match(Right: v => v, Left: _ => default);

        var result = await sut.DecryptStringAsync(encrypted, Ctx("t1", "User.SSN"));

        result.IsLeft.ShouldBeTrue();
        result.Match(Right: _ => "", Left: e => e.GetCode().IfNone("")).ShouldBe(EncryptionErrors.InvalidCiphertextCode);
    }

    [Fact]
    public async Task DecryptStringAsync_DifferentTenant_ReturnsInvalidCiphertext()
    {
        var sut = Create();
        var encrypted = (await sut.EncryptStringAsync("secret", Ctx("t1", "p"))).Match(Right: v => v, Left: _ => default);

        var result = await sut.DecryptStringAsync(encrypted, Ctx("t2", "p"));

        result.IsLeft.ShouldBeTrue();
        result.Match(Right: _ => "", Left: e => e.GetCode().IfNone("")).ShouldBe(EncryptionErrors.InvalidCiphertextCode);
    }

    [Fact]
    public async Task DecryptStringAsync_SameTenantAndPurpose_RoundTrips()
    {
        var sut = Create();
        var encrypted = (await sut.EncryptStringAsync("secret", Ctx("t1", "p"))).Match(Right: v => v, Left: _ => default);

        var result = await sut.DecryptStringAsync(encrypted, Ctx("t1", "p"));

        result.Match(Right: v => v, Left: _ => "").ShouldBe("secret");
    }

    [Fact]
    public async Task DecryptStringAsync_NullPurposeIsDistinctFromEmptyAndFromOthers()
    {
        var sut = Create();
        var encrypted = (await sut.EncryptStringAsync("secret", Ctx("t1", null))).Match(Right: v => v, Left: _ => default);

        (await sut.DecryptStringAsync(encrypted, Ctx("t1", null))).IsRight.ShouldBeTrue();
        (await sut.DecryptStringAsync(encrypted, Ctx("t1", ""))).IsLeft.ShouldBeTrue();
        (await sut.DecryptStringAsync(encrypted, Ctx("t1", "p"))).IsLeft.ShouldBeTrue();
        (await sut.DecryptStringAsync(encrypted, Ctx(null, null))).IsLeft.ShouldBeTrue();
    }

    [Fact]
    public async Task DecryptStringAsync_TenantTunnelledIntoPurpose_DoesNotCollide()
    {
        var sut = Create();
        var encrypted = (await sut.EncryptStringAsync("secret", Ctx("ab", "c"))).Match(Right: v => v, Left: _ => default);

        (await sut.DecryptStringAsync(encrypted, Ctx("a", "bc"))).IsLeft.ShouldBeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task EncryptStringAsync_RequireTenantWithoutTenant_ReturnsTenantRequired(string? tenant)
    {
        var sut = Create(requireTenant: true);

        var result = await sut.EncryptStringAsync("secret", Ctx(tenant, "p"));

        result.IsLeft.ShouldBeTrue();
        result.Match(Right: _ => "", Left: e => e.GetCode().IfNone("")).ShouldBe(EncryptionErrors.TenantRequiredCode);
    }

    [Fact]
    public async Task DecryptStringAsync_RequireTenantWithoutTenant_ReturnsTenantRequired()
    {
        var encrypted = (await Create().EncryptStringAsync("secret", Ctx(null, "p"))).Match(Right: v => v, Left: _ => default);

        var result = await Create(requireTenant: true).DecryptStringAsync(encrypted, Ctx(null, "p"));

        result.Match(Right: _ => "", Left: e => e.GetCode().IfNone("")).ShouldBe(EncryptionErrors.TenantRequiredCode);
    }

    [Fact]
    public async Task EncryptStringAsync_RequireTenantWithTenant_Succeeds()
    {
        var result = await Create(requireTenant: true).EncryptStringAsync("secret", Ctx("t1", "p"));

        result.IsRight.ShouldBeTrue();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AddEncinaEncryption_RequireTenant_ResolvedEncryptorHonorsOption(bool requireTenant)
    {
        var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection();
        Microsoft.Extensions.DependencyInjection.ServiceCollectionExtensions.AddLogging(services);
        services.AddEncinaEncryption(o => o.RequireTenant = requireTenant);
        await using var provider = services.BuildServiceProvider(
            new Microsoft.Extensions.DependencyInjection.ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        var keys = (InMemoryKeyProvider)provider.GetService(typeof(Encina.Security.Encryption.Abstractions.IKeyProvider))!;
        keys.AddKey("k1", new byte[32]);
        keys.SetCurrentKey("k1");

        var encryptor = (Encina.Security.Encryption.Abstractions.IFieldEncryptor)provider.GetService(
            typeof(Encina.Security.Encryption.Abstractions.IFieldEncryptor))!;
        var result = await encryptor.EncryptStringAsync("x", new EncryptionContext());

        result.IsRight.ShouldBe(!requireTenant);
    }

    [Fact]
    public void DeriveFieldKey_DifferentTenantOrPurpose_ProducesDifferentKeys()
    {
        var master = new byte[32];
        RandomNumberGenerator.Fill(master);

        var a = AesGcmFieldEncryptor.DeriveFieldKey(master, Ctx("t1", "p"));
        var sameAsA = AesGcmFieldEncryptor.DeriveFieldKey(master, Ctx("t1", "p"));
        var otherTenant = AesGcmFieldEncryptor.DeriveFieldKey(master, Ctx("t2", "p"));
        var otherPurpose = AesGcmFieldEncryptor.DeriveFieldKey(master, Ctx("t1", "q"));
        var nullPurpose = AesGcmFieldEncryptor.DeriveFieldKey(master, Ctx("t1", null));

        a.ShouldBe(sameAsA);
        a.Length.ShouldBe(32);
        a.ShouldNotBe(master);
        a.ShouldNotBe(otherTenant);
        a.ShouldNotBe(otherPurpose);
        nullPurpose.ShouldNotBe(a);
        nullPurpose.ShouldNotBe(AesGcmFieldEncryptor.DeriveFieldKey(master, Ctx("t1", "")));
    }
}

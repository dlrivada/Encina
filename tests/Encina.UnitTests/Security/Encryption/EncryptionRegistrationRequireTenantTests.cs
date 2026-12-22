using Encina.Security.Encryption;
using Encina.Security.Encryption.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Encina.UnitTests.Security.Encryption;

public sealed class EncryptionRegistrationRequireTenantTests
{
    [Fact]
    public async Task AddEncinaEncryption_RequireTenant_ResolvedEncryptorDeniesMissingTenant()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEncinaEncryption(o => o.RequireTenant = true);
        await using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        var encryptor = provider.GetRequiredService<IFieldEncryptor>();
        var result = await encryptor.EncryptStringAsync("x", new EncryptionContext());

        result.Match(Right: _ => string.Empty, Left: e => e.GetCode().IfNone(string.Empty))
            .ShouldBe(EncryptionErrors.TenantRequiredCode);
    }

    [Fact]
    public async Task AddEncinaEncryption_Default_AllowsMissingTenant()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEncinaEncryption();
        await using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        var keys = (InMemoryKeyProvider)provider.GetRequiredService<IKeyProvider>();
        keys.AddKey("k1", new byte[32]);
        keys.SetCurrentKey("k1");

        var result = await provider.GetRequiredService<IFieldEncryptor>()
            .EncryptStringAsync("x", new EncryptionContext());

        result.IsRight.ShouldBeTrue();
    }
}

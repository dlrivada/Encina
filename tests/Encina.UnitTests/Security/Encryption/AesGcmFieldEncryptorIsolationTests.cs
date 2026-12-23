using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Encina.Messaging.Encryption;
using Encina.Messaging.Encryption.Abstractions;
using Encina.Messaging.Encryption.Health;
using Encina.Messaging.Encryption.Model;
using Encina.Security.Encryption;
using Encina.Security.Encryption.Abstractions;
using Encina.Security.Encryption.Algorithms;
using Encina.Security.Encryption.Health;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Shouldly;

namespace Encina.UnitTests.Security.Encryption;

/// <summary>
/// Regression tests for #5266: the key is derived per tenant and purpose (HKDF-SHA256), so an
/// envelope cannot be decrypted under another tenant or purpose, and a tenant is required in a
/// multi-tenant application unless the application opts out.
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

    private AesGcmFieldEncryptor Create(bool? requireTenant = false) =>
        new(_keys, Options.Create(new EncryptionOptions { RequireTenant = requireTenant }));

    private static EncryptionContext Ctx(string? tenant, string? purpose) =>
        new() { TenantId = tenant, Purpose = purpose };

    private static string Code<T>(LanguageExt.Either<EncinaError, T> result) =>
        result.Match(Right: _ => "", Left: e => e.GetCode().IfNone(""));

    private static async Task<EncryptedValue> EncryptOrFail(AesGcmFieldEncryptor sut, string plaintext, EncryptionContext ctx)
    {
        var result = await sut.EncryptStringAsync(plaintext, ctx);
        result.IsRight.ShouldBeTrue("the encryption itself must succeed before its isolation is judged");
        return result.Match(Right: v => v, Left: _ => default);
    }

    [Fact]
    public async Task DecryptStringAsync_DifferentPurpose_ReturnsInvalidCiphertext()
    {
        var sut = Create();
        var encrypted = await EncryptOrFail(sut, "secret", Ctx("t1", "User.Email"));

        var result = await sut.DecryptStringAsync(encrypted, Ctx("t1", "User.SSN"));

        result.IsLeft.ShouldBeTrue();
        Code(result).ShouldBe(EncryptionErrors.InvalidCiphertextCode);
    }

    [Fact]
    public async Task DecryptStringAsync_DifferentTenant_ReturnsInvalidCiphertext()
    {
        var sut = Create();
        var encrypted = await EncryptOrFail(sut, "secret", Ctx("t1", "p"));

        var result = await sut.DecryptStringAsync(encrypted, Ctx("t2", "p"));

        result.IsLeft.ShouldBeTrue();
        Code(result).ShouldBe(EncryptionErrors.InvalidCiphertextCode);
    }

    [Fact]
    public async Task DecryptStringAsync_SameTenantAndPurpose_RoundTrips()
    {
        var sut = Create();
        var encrypted = await EncryptOrFail(sut, "secret", Ctx("t1", "p"));

        var result = await sut.DecryptStringAsync(encrypted, Ctx("t1", "p"));

        result.Match(Right: v => v, Left: _ => "").ShouldBe("secret");
    }

    [Fact]
    public async Task DecryptStringAsync_NullPurposeIsDistinctFromEmptyAndFromOthers()
    {
        var sut = Create();
        var encrypted = await EncryptOrFail(sut, "secret", Ctx("t1", null));

        (await sut.DecryptStringAsync(encrypted, Ctx("t1", null))).IsRight.ShouldBeTrue();
        (await sut.DecryptStringAsync(encrypted, Ctx("t1", ""))).IsLeft.ShouldBeTrue();
        (await sut.DecryptStringAsync(encrypted, Ctx("t1", "p"))).IsLeft.ShouldBeTrue();
        (await sut.DecryptStringAsync(encrypted, Ctx(null, null))).IsLeft.ShouldBeTrue();
    }

    [Fact]
    public async Task DecryptStringAsync_TenantTunnelledIntoPurpose_DoesNotCollide()
    {
        var sut = Create();
        var encrypted = await EncryptOrFail(sut, "secret", Ctx("ab", "c"));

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
        Code(result).ShouldBe(EncryptionErrors.TenantRequiredCode);
    }

    [Fact]
    public async Task DecryptStringAsync_RequireTenantWithoutTenant_ReturnsTenantRequired()
    {
        var encrypted = await EncryptOrFail(Create(), "secret", Ctx(null, "p"));

        var result = await Create(requireTenant: true).DecryptStringAsync(encrypted, Ctx(null, "p"));

        Code(result).ShouldBe(EncryptionErrors.TenantRequiredCode);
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
        await using var provider = BuildProvider(tenancyRegistered: false, o => o.RequireTenant = requireTenant);

        var result = await provider.GetRequiredService<IFieldEncryptor>()
            .EncryptStringAsync("x", new EncryptionContext());

        result.IsRight.ShouldBe(!requireTenant);
    }

    [Fact]
    public async Task AddEncinaEncryption_TenancyRegisteredAndOptionUnset_RequiresTenant()
    {
        await using var provider = BuildProvider(tenancyRegistered: true, _ => { });
        var encryptor = provider.GetRequiredService<IFieldEncryptor>();

        var withoutTenant = await encryptor.EncryptStringAsync("x", Ctx(null, "p"));
        var withTenant = await encryptor.EncryptStringAsync("x", Ctx("t1", "p"));

        Code(withoutTenant).ShouldBe(EncryptionErrors.TenantRequiredCode);
        withTenant.IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task AddEncinaEncryption_WithAddEncinaTenancyAndOptionUnset_RequiresTenant()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEncinaTenancy();
        services.AddSingleton<IKeyProvider>(_keys);
        services.AddEncinaEncryption();
        await using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        var result = await provider.GetRequiredService<IFieldEncryptor>().EncryptStringAsync("x", Ctx(null, "p"));

        Code(result).ShouldBe(EncryptionErrors.TenantRequiredCode);
    }

    [Fact]
    public async Task AddEncinaEncryption_OnlyTheMultiTenancyMarkerRegisteredAndOptionUnset_RequiresTenant()
    {
        // The application resolves tenants itself and registers only the marker (its contract in Encina core).
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<MultiTenancyMarker>();
        services.AddSingleton<IKeyProvider>(_keys);
        services.AddEncinaEncryption();
        await using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        var result = await provider.GetRequiredService<IFieldEncryptor>().EncryptStringAsync("x", Ctx(null, "p"));

        Code(result).ShouldBe(EncryptionErrors.TenantRequiredCode);
    }

    [Fact]
    public async Task AddEncinaEncryption_TenancyNotRegisteredAndOptionUnset_AllowsNoTenantWithoutWarning()
    {
        var logs = new CapturingLoggerProvider();
        await using var provider = BuildProvider(tenancyRegistered: false, _ => { }, logs);

        var result = await provider.GetRequiredService<IFieldEncryptor>().EncryptStringAsync("x", Ctx(null, "p"));

        result.IsRight.ShouldBeTrue();
        logs.Warnings.ShouldBeEmpty();
    }

    [Fact]
    public async Task AddEncinaEncryption_TenancyRegisteredAndExplicitOptOut_AllowsNoTenantAndLogsTheOptOutOnce()
    {
        var logs = new CapturingLoggerProvider();
        await using var provider = BuildProvider(tenancyRegistered: true, o => o.RequireTenant = false, logs);
        var encryptor = provider.GetRequiredService<IFieldEncryptor>();

        (await encryptor.EncryptStringAsync("x", Ctx(null, "p"))).IsRight.ShouldBeTrue();
        (await encryptor.EncryptStringAsync("y", Ctx(null, "p"))).IsRight.ShouldBeTrue();

        logs.Warnings.Count(m => m.Contains("explicitly disabled", StringComparison.Ordinal)).ShouldBe(1);
    }

    [Fact]
    public async Task AddEncinaEncryption_TenancyNotRegisteredAndExplicitFalse_DoesNotLogAnOptOut()
    {
        var logs = new CapturingLoggerProvider();
        await using var provider = BuildProvider(tenancyRegistered: false, o => o.RequireTenant = false, logs);

        _ = provider.GetRequiredService<IFieldEncryptor>();

        logs.Warnings.ShouldBeEmpty();
    }

    [Fact]
    public async Task EncryptBytesAsync_MessagePayloadWithoutTenantWhenRequired_SucceedsAndLogsAWarningOnce()
    {
        var logs = new CapturingLoggerProvider();
        await using var provider = BuildProvider(tenancyRegistered: true, _ => { }, logs);
        var encryptor = provider.GetRequiredService<IFieldEncryptor>();
        var message = new EncryptionContext
        {
            Purpose = EncryptionContext.MessagePayloadPurpose,
            IsMessagePayload = true
        };

        var first = await encryptor.EncryptBytesAsync(new byte[] { 1, 2 }, message);
        var second = await encryptor.EncryptBytesAsync(new byte[] { 3 }, message);

        first.IsRight.ShouldBeTrue();
        second.IsRight.ShouldBeTrue();
        logs.Warnings.Count(m => m.Contains("message payload", StringComparison.Ordinal)).ShouldBe(1);
    }

    [Fact]
    public async Task EncryptStringAsync_ReservedMessagePurposeOnAField_IsRejectedWithAndWithoutRequiredTenant()
    {
        foreach (var requireTenant in new bool?[] { false, true })
        {
            var sut = Create(requireTenant);
            var field = Ctx("t1", EncryptionContext.MessagePayloadPurpose);

            var encrypted = await sut.EncryptStringAsync("secret", field);
            Code(encrypted).ShouldBe(EncryptionErrors.ReservedPurposeCode);

            var payload = await sut.EncryptBytesAsync(
                new byte[] { 1 },
                new EncryptionContext { TenantId = "t1", Purpose = EncryptionContext.MessagePayloadPurpose, IsMessagePayload = true });
            payload.IsRight.ShouldBeTrue();
            var decrypted = await sut.DecryptBytesAsync(payload.Match(Right: v => v, Left: _ => default), field);
            Code(decrypted).ShouldBe(EncryptionErrors.ReservedPurposeCode);
        }
    }

    [Fact]
    public async Task HealthChecks_WhenATenantIsRequired_ReportHealthy()
    {
        await using var provider = BuildProvider(tenancyRegistered: true, o => o.RequireTenant = true);
        var fieldCheck = new EncryptionHealthCheck(provider);
        var messageProvider = new DefaultMessageEncryptionProvider(
            provider.GetRequiredService<IFieldEncryptor>(), provider.GetRequiredService<IKeyProvider>());
        var messageServices = new ServiceCollection()
            .AddSingleton<IMessageEncryptionProvider>(messageProvider)
            .BuildServiceProvider();
        var messageCheck = new MessageEncryptionHealthCheck(messageServices, NullLogger<MessageEncryptionHealthCheck>.Instance);

        var field = await fieldCheck.CheckHealthAsync(new HealthCheckContext());
        var message = await messageCheck.CheckHealthAsync(new HealthCheckContext());

        field.Status.ShouldBe(HealthStatus.Healthy);
        message.Status.ShouldBe(HealthStatus.Healthy);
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

    [Fact]
    public void DeriveFieldKey_TenantOnlyAndPurposeOnly_DeriveDifferentKeys()
    {
        var master = new byte[32];
        RandomNumberGenerator.Fill(master);

        var tenantOnly = AesGcmFieldEncryptor.DeriveFieldKey(master, Ctx("x", null));
        var purposeOnly = AesGcmFieldEncryptor.DeriveFieldKey(master, Ctx(null, "x"));

        tenantOnly.ShouldNotBe(purposeOnly);
    }

    [Fact]
    public void DeriveFieldKey_V1Encoding_MatchesTheDocumentedInfoLayout()
    {
        var master = Enumerable.Range(0, 32).Select(i => (byte)i).ToArray();

        var key = AesGcmFieldEncryptor.DeriveFieldKey(master, Ctx("tenant-1", "User.Email"));

        // info = label, then tenant and purpose as presence byte + 4-byte big-endian length + UTF-8 bytes
        var info = new List<byte>();
        AppendField(info, "Encina.Security.Encryption.FieldKey.v1");
        info.Add(1);
        AppendField(info, "tenant-1");
        info.Add(1);
        AppendField(info, "User.Email");
        var expected = HKDF.DeriveKey(HashAlgorithmName.SHA256, master, 32, salt: [], info: info.ToArray());

        key.ShouldBe(expected);
        Convert.ToHexString(key).ShouldBe("39E70CB79167E65DD5BF4042F107D2243AFD5E6CE9D8E384B835AB3A34568B51");
    }

    private static void AppendField(List<byte> info, string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        Span<byte> length = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(length, bytes.Length);
        info.AddRange(length.ToArray());
        info.AddRange(bytes);
    }

    private ServiceProvider BuildProvider(
        bool tenancyRegistered,
        Action<EncryptionOptions> configure,
        CapturingLoggerProvider? logs = null)
    {
        var services = new ServiceCollection();
        services.AddLogging(b =>
        {
            if (logs is not null)
            {
                b.AddProvider(logs);
            }
        });
        if (tenancyRegistered)
        {
            services.AddScoped(_ => Substitute.For<ITenantProvider>());
        }

        services.AddSingleton<IKeyProvider>(_keys);
        services.AddEncinaEncryption(configure);
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    private sealed class CapturingLoggerProvider : ILoggerProvider
    {
        private readonly List<string> _warnings = [];

        public IReadOnlyList<string> Warnings
        {
            get
            {
                lock (_warnings)
                {
                    return [.. _warnings];
                }
            }
        }

        public ILogger CreateLogger(string categoryName) => new CapturingLogger(_warnings);

        public void Dispose()
        {
        }

        private sealed class CapturingLogger(List<string> warnings) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                if (logLevel != LogLevel.Warning)
                {
                    return;
                }

                lock (warnings)
                {
                    warnings.Add(formatter(state, exception));
                }
            }
        }
    }
}

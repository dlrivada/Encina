using Encina.Marten.GDPR;
using Encina.Marten.GDPR.Abstractions;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using NSubstitute;

namespace Encina.UnitTests.Marten.GDPR.Nested;

/// <summary>
/// The in-memory subject key store loses every key on restart, so outside Development the host must not start
/// with it (#1191, ADR-050). There is no switch to allow it.
/// </summary>
[Trait("Category", "Unit")]
public sealed class InMemoryKeyStoreStartupTests
{
    private static readonly System.Reflection.Assembly ValidAssembly = typeof(CryptoShredderSerializer).Assembly;

    [Fact]
    public async Task Development_WithInMemoryKeyStore_StartsAndWarns8484()
    {
        using var host = new StartupValidationHost(ValidAssembly, environmentName: Environments.Development);

        await host.StartAsync();

        host.Logs.ShouldContain(r => r.Id.Id == 8484 && r.Level == LogLevel.Warning);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public async Task OutsideDevelopment_WithInMemoryKeyStore_FailsStartup(string environmentName)
    {
        using var host = new StartupValidationHost(ValidAssembly, environmentName: environmentName);

        var exception = await Should.ThrowAsync<CryptoShreddingConfigurationException>(host.StartAsync);

        exception.Problem.ShouldBe(CryptoShreddingConfigurationProblem.InMemoryKeyStoreOutsideDevelopment);
        host.Logs.ShouldContain(r => r.Id.Id == 8471 && r.Level == LogLevel.Critical);
        host.Logs.ShouldNotContain(r => r.Id.Id == 8484);
    }

    [Fact]
    public async Task NoEnvironment_WithInMemoryKeyStore_FailsStartup()
    {
        using var host = new StartupValidationHost(ValidAssembly, environmentName: null);

        var exception = await Should.ThrowAsync<CryptoShreddingConfigurationException>(host.StartAsync);

        exception.Problem.ShouldBe(CryptoShreddingConfigurationProblem.InMemoryKeyStoreOutsideDevelopment);
    }

    [Fact]
    public async Task Production_WithValidateOnStartupOff_StillFailsStartup()
    {
        using var host = new StartupValidationHost(ValidAssembly, validateOnStartup: false, environmentName: Environments.Production);

        var exception = await Should.ThrowAsync<CryptoShreddingConfigurationException>(host.StartAsync);

        exception.Problem.ShouldBe(CryptoShreddingConfigurationProblem.InMemoryKeyStoreOutsideDevelopment);
    }

    [Fact]
    public async Task Development_WithValidateOnStartupOff_StartsAndWarns8484()
    {
        using var host = new StartupValidationHost(ValidAssembly, validateOnStartup: false, environmentName: Environments.Development);

        await host.StartAsync();

        host.Logs.ShouldContain(r => r.Id.Id == 8484);
        host.Logs.ShouldContain(r => r.Id.Id == 8462);
    }

    [Fact]
    public async Task Production_WithCustomKeyProvider_Starts()
    {
        using var host = new StartupValidationHost(
            ValidAssembly,
            before: services => services.AddSingleton(Substitute.For<ISubjectKeyProvider>()),
            environmentName: Environments.Production);

        await host.StartAsync();

        host.Logs.ShouldNotContain(r => r.Id.Id == 8484);
        host.Logs.ShouldNotContain(r => r.Id.Id == 8471);
    }

    // TryAdd keeps the earlier registration even when UsePostgreSqlKeyStore is on, so the resolved store is the
    // in-memory one and the rule applies: the host fails closed instead of running without the durable store.
    [Fact]
    public async Task Production_WithInMemoryStoreRegisteredBeforeAndPostgreSqlRequested_FailsStartup()
    {
        using var host = new StartupValidationHost(
            ValidAssembly,
            before: services =>
            {
                services.AddSingleton(TimeProvider.System);
                services.AddSingleton<ISubjectKeyProvider, InMemorySubjectKeyProvider>();
            },
            environmentName: Environments.Production,
            usePostgreSqlKeyStore: true);

        var exception = await Should.ThrowAsync<CryptoShreddingConfigurationException>(host.StartAsync);

        exception.Problem.ShouldBe(CryptoShreddingConfigurationProblem.InMemoryKeyStoreOutsideDevelopment);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData(null)]
    public async Task OutsideDevelopment_WithPostgreSqlKeyStore_Starts(string? environmentName)
    {
        using var host = new StartupValidationHost(
            ValidAssembly,
            before: services => services.AddSingleton(TimeProvider.System),
            environmentName: environmentName,
            usePostgreSqlKeyStore: true);

        await host.StartAsync();

        host.Logs.ShouldContain(r => r.Id.Id == 8461);
        host.Logs.ShouldNotContain(r => r.Id.Id == 8484);
    }
}

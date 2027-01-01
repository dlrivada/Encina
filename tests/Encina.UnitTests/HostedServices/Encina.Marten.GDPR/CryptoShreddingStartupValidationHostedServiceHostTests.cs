using Encina.Compliance.DataSubjectRights;
using Encina.Marten.GDPR;
using Encina.Marten.GDPR.Abstractions;
using Encina.UnitTests.Marten.GDPR.Nested;

using LanguageExt;

using Marten;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

namespace Encina.UnitTests.HostedServices.MartenGdprHost;

/// <summary>
/// Issue #4311: the crypto-shredding start-up validator on a real host. It disposes its scopes asynchronously, so a
/// scoped dependency that is only <see cref="IAsyncDisposable"/> does not fail the host start, and it stays fail closed.
/// </summary>
[Trait("Category", "Unit")]
public sealed class CryptoShreddingStartupValidationHostedServiceHostTests
{
    private const int InfrastructureInvalid = 8471;

    [Fact]
    public async Task KeyStoreScope_WithAnAsyncOnlyScopedKeyProvider_Starts_AndDisposesIt()
    {
        var keys = Substitute.For<ISubjectKeyProvider, IAsyncDisposable>();
        using var host = Build(before: services => services.AddScoped(_ => keys));

        await host.StartAsync();
        await host.StopAsync();

        await ((IAsyncDisposable)keys).Received().DisposeAsync();
    }

    [Fact]
    public async Task InfrastructureScope_WithAnAsyncOnlyScopedInnerStrategy_Starts_AndDisposesIt()
    {
        var probe = new DisposalProbe();
        using var host = Build(before: services =>
        {
            services.AddSingleton(probe);
            services.AddScoped<IDataErasureStrategy, AsyncOnlyErasureStrategy>();
        });

        await host.StartAsync();
        await host.StopAsync();

        probe.Disposals.ShouldBe(1);
    }

    [Fact]
    public async Task BypassedErasureStrategy_StillFailsTheStart_AfterDisposingItsScope()
    {
        var probe = new DisposalProbe();
        var later = new ProbeHostedService();
        using var host = Build(after: services =>
        {
            services.AddSingleton(probe);
            services.AddScoped<IDataErasureStrategy, AsyncOnlyErasureStrategy>();
            services.AddHostedService(_ => later);
        });

        var ex = await Should.ThrowAsync<CryptoShreddingConfigurationException>(() => host.StartAsync());

        ex.Problem.ShouldBe(CryptoShreddingConfigurationProblem.ErasureStrategyBypassed);
        probe.Disposals.ShouldBe(1);
        later.Started.ShouldBeFalse();
        host.Services.GetFakeLogCollector().GetSnapshot()
            .ShouldContain(r => r.Id.Id == InfrastructureInvalid && r.Level == LogLevel.Critical);
    }

    [Fact]
    public async Task InMemoryKeyStoreOutsideDevelopment_RefusesTheStart_BeforeAnyHostedServiceStarts()
    {
        var later = new ProbeHostedService();
        using var host = Build(after: services => services.AddHostedService(_ => later), environment: Environments.Production);

        var ex = await Should.ThrowAsync<CryptoShreddingConfigurationException>(() => host.StartAsync());

        ex.Problem.ShouldBe(CryptoShreddingConfigurationProblem.InMemoryKeyStoreOutsideDevelopment);
        later.Started.ShouldBeFalse();
    }

    // A real host over a substitute document store whose options are real Marten StoreOptions, configured by the
    // crypto-shredding configurator registered by AddEncinaMartenGdpr.
    private static IHost Build(
        Action<IServiceCollection>? before = null,
        Action<IServiceCollection>? after = null,
        string environment = "Development")
    {
        return new HostBuilder()
            .UseEnvironment(environment)
            .UseDefaultServiceProvider(options =>
            {
                options.ValidateOnBuild = true;
                options.ValidateScopes = true;
            })
            .ConfigureServices(services =>
            {
                services.AddLogging(logging => logging.AddFakeLogging());
                services.AddSingleton<TimeProvider>(new FakeTimeProvider());
                services.AddScoped(_ => Substitute.For<IDocumentSession>());
                services.AddSingleton(CreateStore);
                before?.Invoke(services);
                services.AddEncinaMartenGdpr(o => o.AssembliesToScan.Add(typeof(CryptoShredderSerializer).Assembly));
                after?.Invoke(services);
            })
            .Build();
    }

    private static IDocumentStore CreateStore(IServiceProvider services)
    {
        var options = new StoreOptions();
        foreach (var configure in services.GetServices<IConfigureOptions<StoreOptions>>())
        {
            configure.Configure(options);
        }

        var store = Substitute.For<IDocumentStore>();
        store.Options.Returns(options);
        return store;
    }

    private sealed class DisposalProbe
    {
        public int Disposals { get; set; }
    }

    private sealed class AsyncOnlyErasureStrategy(DisposalProbe probe) : IDataErasureStrategy, IAsyncDisposable
    {
        public ValueTask<Either<EncinaError, LanguageExt.Unit>> EraseFieldAsync(
            PersonalDataLocation location, CancellationToken cancellationToken = default) =>
            ValueTask.FromResult<Either<EncinaError, LanguageExt.Unit>>(LanguageExt.Unit.Default);

        public ValueTask DisposeAsync()
        {
            probe.Disposals++;
            return ValueTask.CompletedTask;
        }
    }

    private sealed class ProbeHostedService : IHostedService
    {
        public bool Started { get; private set; }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            Started = true;
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}

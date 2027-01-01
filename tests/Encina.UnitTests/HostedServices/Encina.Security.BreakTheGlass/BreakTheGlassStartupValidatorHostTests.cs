using Encina.Security.BreakTheGlass;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Encina.UnitTests.HostedServices.SecurityBreakTheGlassHost;

/// <summary>
/// Issue #4320: the break-the-glass start-up validator on a real host. It disposes its scope asynchronously, so
/// a store registered as async-disposable only starts the host, and it still fails closed.
/// </summary>
[Trait("Category", "Unit")]
[Trait("Feature", "BreakTheGlass")]
public sealed class BreakTheGlassStartupValidatorHostTests
{
    [Fact]
    public async Task ScopedStoreThatOnlyDisposesAsynchronously_StartsTheHost_AndDisposesTheScope()
    {
        var disposals = new BreakTheGlassHostRun.Signals();
        var store = new ScriptedStore();
        await using var run = await BreakTheGlassHostRun.StartAsync(services => services
            .AddScoped(_ => new AsyncOnlyProbe(disposals, throwOnDispose: () => false))
            .AddScoped(provider =>
            {
                provider.GetRequiredService<AsyncOnlyProbe>();
                return store.Instance;
            }));

        // The host started, which a synchronous disposal of the validator's scope would have prevented, and
        // the probe was disposed asynchronously.
        disposals.Count.ShouldBeGreaterThanOrEqualTo(1);
    }

    [Fact]
    public async Task MissingAuditStore_RefusesStartup_AndStopStillReturns()
    {
        var store = new ScriptedStore();
        using var host = BreakTheGlassHostRun.Build(
            services => services.AddSingleton(store.Instance),
            auditStore: false);

        var ex = await Should.ThrowAsync<InvalidOperationException>(() => host.StartAsync());

        ex.Message.ShouldStartWith("Break-the-glass start-up validation failed: BreakTheGlass is enabled but no IOperationAuditStore is registered.");
        var validator = host.Services.GetServices<IHostedService>().OfType<BreakTheGlassStartupValidator>().Single();
        using var bound = new CancellationTokenSource(BreakTheGlassHostRun.Safety);
        await validator.StopAsync(bound.Token);
        await host.StopAsync(bound.Token);
        bound.IsCancellationRequested.ShouldBeFalse();
    }
}

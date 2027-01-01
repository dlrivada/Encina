#pragma warning disable CA2012 // NSubstitute ValueTask stubbing pattern

using Encina.Diagnostics;
using Encina.Security.BreakTheGlass;

using LanguageExt;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using static LanguageExt.Prelude;

namespace Encina.UnitTests.HostedServices.SecurityBreakTheGlassHost;

/// <summary>
/// Issue #4320: the opt-in break-the-glass purge on a real host. It purges once at start-up and then at each
/// interval, so a host that restarts more often than the interval still purges; a failing run never stops the
/// host and a stop is not a failure.
/// </summary>
[Trait("Category", "Unit")]
[Trait("Feature", "BreakTheGlass")]
public sealed class BreakTheGlassPurgeServiceHostTests
{
    private const int PurgeCompleted = 52306;
    private const int PurgeFailed = 52307;
    private const int PurgeThrew = 52308;
    private const int IntervalHours = 24;

    [Fact]
    public async Task Start_PurgesOnce_WithoutTheClockMoving_ThenAgainAtEachInterval()
    {
        var store = new ScriptedStore();
        await using var run = await StartAsync(services => services.AddSingleton(store.Instance));

        await store.Purges.Of(1).WaitAsync(BreakTheGlassHostRun.Safety);
        await run.Logged(PurgeCompleted);
        store.Purges.Count.ShouldBe(1);
        store.PurgeCutoffs.Single().ShouldBe(BreakTheGlassHostRun.Start.AddDays(-30));

        await run.AdvancePurgeAsync(IntervalHours);
        await store.Purges.Of(2).WaitAsync(BreakTheGlassHostRun.Safety);

        store.PurgeCutoffs.Last().ShouldBe(BreakTheGlassHostRun.Start.AddHours(IntervalHours).AddDays(-30));
    }

    [Theory]
    [InlineData("left", PurgeFailed)]
    [InlineData("throws", PurgeThrew)]
    public async Task FailingRun_DoesNotStopTheHost_AndTheNextIntervalPurges(string outcome, int expectedEvent)
    {
        var store = new ScriptedStore(purge: (call, _) =>
        {
            if (call > 1)
            {
                return ValueTask.FromResult(Right<EncinaError, int>(0));
            }

            return outcome == "throws"
                ? throw new InvalidOperationException(BreakTheGlassHostRun.Secret)
                : ValueTask.FromResult(Left<EncinaError, int>(EncinaErrors.Create("break_glass.store_failed", BreakTheGlassHostRun.Secret)));
        });
        await using var run = await StartAsync(services => services.AddSingleton(store.Instance));

        await run.Logged(expectedEvent);
        await run.AdvancePurgeAsync(IntervalHours);
        await run.Logged(PurgeCompleted);

        run.IsStopping.ShouldBeFalse();
        run.ShouldNotHaveLoggedTheSecret();
    }

    [Fact]
    public async Task ThrowingScopeDisposal_IsAFailedRun_AndTheNextIntervalPurges()
    {
        var disposals = new BreakTheGlassHostRun.Signals();
        var store = new ScriptedStore();
        // The sweeper shares the scoped store, so every disposal fails; the purge must survive its own.
        await using var run = await StartAsync(services => services
            .AddScoped(_ => new AsyncOnlyProbe(disposals, throwOnDispose: () => true))
            .AddScoped(provider =>
            {
                provider.GetRequiredService<AsyncOnlyProbe>();
                return store.Instance;
            }),
            enableStartupValidation: false);

        await run.Logged(PurgeThrew);
        await run.AdvancePurgeAsync(IntervalHours);
        await store.Purges.Of(2).WaitAsync(BreakTheGlassHostRun.Safety);

        run.IsStopping.ShouldBeFalse();
        run.Records.First(r => r.Id.Id == PurgeThrew).Exception.ShouldBeOfType<RedactedException>();
        run.ShouldNotHaveLoggedTheSecret();
    }

    [Fact]
    public async Task StopDuringTheStartUpPurge_ReturnsWithinItsToken_WithoutLoggingAFailure()
    {
        var store = new ScriptedStore(purge: (_, token) => ScriptedStore.UntilCancelled<int>(token));
        await using var run = await StartAsync(services => services.AddSingleton(store.Instance));
        await store.Purges.Of(1).WaitAsync(BreakTheGlassHostRun.Safety);
        using var bound = new CancellationTokenSource(BreakTheGlassHostRun.Safety);

        await run.Host.StopAsync(bound.Token);

        bound.IsCancellationRequested.ShouldBeFalse();
        var purge = run.Host.Services.GetServices<IHostedService>().OfType<BreakTheGlassPurgeService>().Single();
        purge.ExecuteTask!.IsCompletedSuccessfully.ShouldBeTrue();
        run.Records.ShouldNotContain(r => r.Id.Id == PurgeFailed || r.Id.Id == PurgeThrew);
    }

    private static Task<BreakTheGlassHostRun> StartAsync(Action<IServiceCollection> register, bool enableStartupValidation = true)
        => BreakTheGlassHostRun.StartAsync(
            register,
            options =>
            {
                options.EnableAutoPurge = true;
                options.PurgeIntervalHours = IntervalHours;
                options.RetentionDays = 30;
            },
            enableStartupValidation);
}

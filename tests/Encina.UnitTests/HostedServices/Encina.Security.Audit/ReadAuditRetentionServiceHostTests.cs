#pragma warning disable CA2012 // NSubstitute ValueTask stubbing pattern

using System.Collections.Concurrent;
using System.Diagnostics;

using Encina.Diagnostics;
using Encina.Security.Audit;

using LanguageExt;

using Microsoft.Extensions.DependencyInjection;

using NSubstitute;

using static LanguageExt.Prelude;

namespace Encina.UnitTests.HostedServices.SecurityAuditHost;

/// <summary>
/// Issue #4319: the read audit retention service on a real host. A failing cycle never stops the host and fails its
/// activity, a stop is not a failure, and no error or exception message reaches the log or the activity.
/// </summary>
[Trait("Category", "Unit")]
public sealed class ReadAuditRetentionServiceHostTests
{
    private const string Secret = "secret-payload-4319";
    private const string Code = "audit.test_purge_failed";
    private const string SourceName = "Encina.ReadAudit";
    private const string PurgeActivity = "ReadAudit.Purge";

    private const int ServiceStopped = 50131;
    private const int PurgeCompleted = 50134;
    private const int PurgeFailed = 50136;
    private const int PurgeCancelled = 50137;
    private const int PurgeError = 50138;

    [Fact]
    public async Task AdvancingOneInterval_RunsAPurgeWithASuccessfulActivity()
    {
        using var activities = new PurgeActivities();
        var store = new ScriptedStore((_, _) => Right<EncinaError, int>(1));
        await using var run = await StartAsync(store);

        await run.AdvanceAsync(store.Calls.Call(1));
        await run.NextIntervalAsync();

        store.Calls.Count.ShouldBe(1);
        run.Records.ShouldContain(r => r.Id.Id == PurgeCompleted);
        activities.Stopped.Single().Status.ShouldBe(ActivityStatusCode.Ok);
    }

    [Fact]
    public async Task Left_IsLoggedByErrorCode_FailsTheActivity_AndTheNextIntervalRuns()
    {
        using var activities = new PurgeActivities();
        var store = new ScriptedStore((call, _) => call == 1
            ? Left<EncinaError, int>(EncinaErrors.Create(Code, Secret))
            : Right<EncinaError, int>(0));
        await using var run = await StartAsync(store);

        await run.AdvanceAsync(store.Calls.Call(1));
        await run.AdvanceAsync(store.Calls.Call(2));
        await run.NextIntervalAsync();

        run.Records.Single(r => r.Id.Id == PurgeFailed).Message.ShouldContain(Code);
        run.ShouldNotHaveLoggedTheSecret(Secret);
        activities.Stopped.ShouldBe([(ActivityStatusCode.Error, Code), (ActivityStatusCode.Ok, null)]);
    }

    [Theory]
    [InlineData(typeof(InvalidOperationException))]
    [InlineData(typeof(OperationCanceledException))] // a store timeout, not the host stopping
    public async Task ThrowingStore_DoesNotStopTheHost_AndTheNextIntervalPurgesAgain(Type thrown)
    {
        using var activities = new PurgeActivities();
        var store = new ScriptedStore((call, _) => call == 1
            ? throw (Exception)Activator.CreateInstance(thrown, Secret)!
            : Right<EncinaError, int>(0));
        await using var run = await StartAsync(store);

        await run.AdvanceAsync(store.Calls.Call(1));
        await run.AdvanceAsync(store.Calls.Call(2));

        run.Lifetime.ApplicationStopping.IsCancellationRequested.ShouldBeFalse();
        run.Records.Single(r => r.Id.Id == PurgeError).Exception.ShouldBeOfType<RedactedException>();
        run.ShouldNotHaveLoggedTheSecret(Secret);
        var failed = activities.Stopped[0];
        failed.Status.ShouldBe(ActivityStatusCode.Error);
        (failed.Description ?? string.Empty).ShouldNotContain(Secret);
    }

    [Fact]
    public async Task ThrowingScopeDisposal_FailsTheActivity_AndTheNextIntervalRuns()
    {
        using var activities = new PurgeActivities();
        var store = new ScriptedStore((_, _) => Right<EncinaError, int>(0));
        await using var run = await StartAsync(store, services => services
            .AddScoped<ThrowingDisposable>()
            .AddScoped<IReadAuditStore>(provider =>
            {
                provider.GetRequiredService<ThrowingDisposable>();
                return store.Instance;
            }));

        await run.AdvanceAsync(store.Calls.Call(1));
        await run.AdvanceAsync(store.Calls.Call(2));

        run.Lifetime.ApplicationStopping.IsCancellationRequested.ShouldBeFalse();
        run.Records.First(r => r.Id.Id == PurgeError).Exception.ShouldBeOfType<RedactedException>();
        run.ShouldNotHaveLoggedTheSecret(Secret);
        activities.Stopped[0].Status.ShouldBe(ActivityStatusCode.Error);
    }

    [Theory]
    [InlineData("left")]
    [InlineData("throws")]
    [InlineData("completes")]
    public async Task StopDuringAPurge_ReturnsWithoutLoggingOrRecordingAFailure(string outcome)
    {
        using var activities = new PurgeActivities();
        // The store blocks until the stop cancels its token, then returns a Left, throws because of it or completes.
        var store = new ScriptedStore((_, token) =>
        {
            token.WaitHandle.WaitOne(RunningHost.Safety).ShouldBeTrue("the stop never cancelled the purge token");
            if (outcome == "throws")
            {
                token.ThrowIfCancellationRequested();
            }

            return outcome == "completes"
                ? Right<EncinaError, int>(2)
                : Left<EncinaError, int>(EncinaErrors.Create(Code, Secret));
        });
        await using var run = await StartAsync(store);
        await run.AdvanceAsync(store.Calls.Call(1));

        await run.Host.StopAsync().WaitAsync(RunningHost.Safety);

        run.Service<ReadAuditRetentionService>().ExecuteTask!.IsCompletedSuccessfully.ShouldBeTrue();
        run.Records.ShouldNotContain(r => r.Id.Id == PurgeFailed || r.Id.Id == PurgeError);
        run.Records.ShouldContain(r => r.Id.Id == ServiceStopped);
        // A purge that finished is still reported; one that the stop interrupted is reported as cancelled.
        run.Records.Any(r => r.Id.Id == PurgeCompleted).ShouldBe(outcome == "completes");
        run.Records.Any(r => r.Id.Id == PurgeCancelled).ShouldBe(outcome != "completes");
        run.ShouldNotHaveLoggedTheSecret(Secret);
        var purge = activities.Stopped.Single();
        purge.Status.ShouldBe(outcome == "completes" ? ActivityStatusCode.Ok : ActivityStatusCode.Unset);
    }

    /// <summary>
    /// The status each purge activity had when it stopped, which is what an exporter receives. Only activities of
    /// the capture's own trace are kept, so purges of tests running in parallel never reach the assertions.
    /// </summary>
    private sealed class PurgeActivities : IDisposable
    {
        private readonly ConcurrentQueue<(ActivityStatusCode Status, string? Description)> _stopped = new();
        private readonly Activity _root = new("purge-capture-root");
        private readonly ActivityListener _listener;

        public PurgeActivities()
        {
            _root.SetIdFormat(ActivityIdFormat.W3C).Start();
            _listener = new ActivityListener
            {
                ShouldListenTo = source => source.Name == SourceName,
                Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
                ActivityStopped = activity =>
                {
                    if (activity.TraceId == _root.TraceId && activity.OperationName == PurgeActivity)
                    {
                        _stopped.Enqueue((activity.Status, activity.StatusDescription));
                    }
                },
            };
            ActivitySource.AddActivityListener(_listener);
        }

        public IReadOnlyList<(ActivityStatusCode Status, string? Description)> Stopped => [.. _stopped];

        public void Dispose()
        {
            _listener.Dispose();
            _root.Dispose();
        }
    }

    private static Task<RunningHost> StartAsync(ScriptedStore store, Action<IServiceCollection>? registerStore = null)
        => RunningHost.StartAsync(services =>
        {
            if (registerStore is null)
            {
                services.AddSingleton(store.Instance);
            }
            else
            {
                registerStore(services);
            }

            services.AddEncinaReadAuditing(options =>
            {
                options.EnableAutoPurge = true;
                options.PurgeIntervalHours = 1;
                options.RetentionDays = 30;
            });
        });

    private sealed class ScriptedStore
    {
        public ScriptedStore(Func<int, CancellationToken, Either<EncinaError, int>> script)
        {
            Instance = Substitute.For<IReadAuditStore>();
            Instance.PurgeEntriesAsync(Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>()).Returns(info =>
                new ValueTask<Either<EncinaError, int>>(script(Calls.Signal(), info.ArgAt<CancellationToken>(1))));
        }

        public IReadAuditStore Instance { get; }

        public CallSignals Calls { get; } = new();
    }
}

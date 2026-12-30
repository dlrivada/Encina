using Encina.Messaging.Inbox;
using Encina.Messaging.Sagas;
using Encina.Messaging.Scheduling;
using Encina.TestInfrastructure.Time;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

namespace Encina.UnitTests.HostedServices.MessagingHost;

/// <summary>
/// A started generic host with a fake clock and captured logs, shared by the host tests of the Encina.Messaging
/// hosted services. Time moves only when a test advances it, once the service awaits its next delay.
/// </summary>
internal sealed class MessagingHostRun : IAsyncDisposable
{
    public const string Secret = "secret-payload-4312";
    public const string Code = "messaging.test_cycle_failed";

    public static readonly TimeSpan Interval = TimeSpan.FromHours(1);
    public static readonly TimeSpan Safety = TimeSpan.FromSeconds(10);

    private readonly TimerSignallingTimeProvider _time;
    private readonly Signals _logged;

    private MessagingHostRun(IHost host, TimerSignallingTimeProvider time, Signals logged)
    {
        Host = host;
        _time = time;
        _logged = logged;
    }

    public IHost Host { get; }

    public bool IsStopping => Host.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping.IsCancellationRequested;

    public IReadOnlyList<FakeLogRecord> Records => Host.Services.GetFakeLogCollector().GetSnapshot();

    public static async Task<MessagingHostRun> StartAsync(Action<IServiceCollection> register)
    {
        var time = new TimerSignallingTimeProvider(new DateTimeOffset(2026, 12, 30, 12, 0, 0, TimeSpan.Zero));
        var logged = new Signals();
        var host = new HostBuilder()
            .UseDefaultServiceProvider(options =>
            {
                options.ValidateScopes = true;
                options.ValidateOnBuild = true;
            })
            .ConfigureServices(services =>
            {
                services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddFakeLogging(options =>
                {
                    options.OutputFormatter = record => record.Id.Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    options.OutputSink = id => logged.Signal(int.Parse(id, System.Globalization.CultureInfo.InvariantCulture));
                }));
                services.AddSingleton<TimeProvider>(time);
                register(services);
            })
            .Build();

        await host.StartAsync();

        return new MessagingHostRun(host, time, logged);
    }

    /// <summary>Waits until the service awaits its next delay, so the previous cycle is over.</summary>
    public Task NextDelayAsync() => _time.WaitForTimersAsync(1, TestContext.Current.CancellationToken);

    /// <summary>Ends the awaited delay, on another thread so that a blocking store does not block the test.</summary>
    public Task Advance() => Task.Run(() => _time.Advance(Interval));

    /// <summary>Completes when the log event <paramref name="eventId"/> has been written at least once.</summary>
    public Task Logged(int eventId) => _logged.Of(eventId).WaitAsync(Safety);

    public void ShouldNotHaveLoggedTheSecret() =>
        Records.ShouldNotContain(r => r.Message.Contains(Secret)
            || (r.Exception != null && r.Exception.ToString().Contains(Secret)));

    public async ValueTask DisposeAsync()
    {
        await Host.StopAsync().WaitAsync(Safety);
        Host.Dispose();
    }

    /// <summary>One completion source per number (a call count or an event id).</summary>
    internal sealed class Signals
    {
        private readonly Lock _gate = new();
        private readonly Dictionary<int, TaskCompletionSource> _sources = [];
        private int _count;

        /// <summary>Signals the next call and returns its number.</summary>
        public int Next()
        {
            var number = Interlocked.Increment(ref _count);
            Signal(number);
            return number;
        }

        public void Signal(int number) => Source(number).TrySetResult();

        public Task Of(int number) => Source(number).Task;

        private TaskCompletionSource Source(int number)
        {
            lock (_gate)
            {
                if (!_sources.TryGetValue(number, out var source))
                {
                    source = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                    _sources[number] = source;
                }

                return source;
            }
        }
    }
}

/// <summary>A scoped dependency that only disposes asynchronously and reports, or fails, its disposal.</summary>
internal sealed class ScopedProbe(MessagingHostRun.Signals disposals, bool throws) : IAsyncDisposable
{
    public ValueTask DisposeAsync()
    {
        disposals.Next();
        return throws ? throw new InvalidOperationException(MessagingHostRun.Secret) : ValueTask.CompletedTask;
    }
}

internal sealed class StubInboxFactory : IInboxMessageFactory
{
    public IInboxMessage Create(string messageId, string requestType, DateTime receivedAtUtc, DateTime expiresAtUtc, InboxMetadata? metadata)
        => Substitute.For<IInboxMessage>();
}

internal sealed class StubSagaFactory : ISagaStateFactory
{
    public ISagaState Create(Guid sagaId, string sagaType, string data, string status, int currentStep, DateTime startedAtUtc, DateTime? timeoutAtUtc = null)
        => Substitute.For<ISagaState>();
}

internal sealed class StubScheduledFactory : IScheduledMessageFactory
{
    public IScheduledMessage Create(Guid id, string requestType, string content, DateTime scheduledAtUtc, DateTime createdAtUtc, bool isRecurring, string? cronExpression)
        => Substitute.For<IScheduledMessage>();
}

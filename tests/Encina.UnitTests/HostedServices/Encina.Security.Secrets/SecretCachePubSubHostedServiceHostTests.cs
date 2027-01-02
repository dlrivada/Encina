using Encina.Caching;
using Encina.Security.Secrets;
using Encina.Security.Secrets.Caching;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

namespace Encina.UnitTests.HostedServices.SecuritySecretsHost;

/// <summary>
/// Host tests for <see cref="SecretCachePubSubHostedService"/>: the service is registered by
/// <c>AddEncinaSecrets</c> and run by a real <see cref="IHost"/>, so the start and stop behaviour is
/// observed on the host and not on a hand-built instance. The service is one-shot (no loop, no timer),
/// so no fake clock is involved; <see cref="SafetyTimeout"/> only keeps a regression from hanging.
/// </summary>
public sealed class SecretCachePubSubHostedServiceHostTests
{
    private static readonly TimeSpan SafetyTimeout = TimeSpan.FromSeconds(10);

    private readonly ICacheProvider _cache = Substitute.For<ICacheProvider>();
    private readonly IPubSubProvider _pubSub = Substitute.For<IPubSubProvider>();

    [Fact]
    public async Task StartAsync_WhenTheStartTokenIsCancelledDuringTheSubscribe_PropagatesAndLogsNoFailure()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        SetupSubscribe(async call =>
        {
            entered.TrySetResult();
            await Task.Delay(Timeout.Infinite, call.Arg<CancellationToken>());
            return Substitute.For<IAsyncDisposable>();
        });
        using var host = BuildHost();
        using var startCancellation = new CancellationTokenSource();

        var start = host.StartAsync(startCancellation.Token);
        await entered.Task.WaitAsync(SafetyTimeout);
        await startCancellation.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(() => start.WaitAsync(SafetyTimeout));
        ServiceRecords(host).ShouldNotContain(r => r.Level >= LogLevel.Warning);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StartAsync_WhenTheSubscribeFailsWithoutAStartCancellation_StartsAndLogsTheFailureRedacted(
        bool cancellation)
    {
        // An OperationCanceledException that does not come from the start token is a failed subscribe.
        Exception failure = cancellation
            ? new OperationCanceledException("secret detail")
            : new InvalidOperationException("secret detail");
        SetupSubscribe(_ => Task.FromException<IAsyncDisposable>(failure));
        using var host = BuildHost();

        await host.StartAsync().WaitAsync(SafetyTimeout);
        await host.StopAsync().WaitAsync(SafetyTimeout);

        var logged = ServiceRecords(host).Where(r => r.Exception is not null).ShouldHaveSingleItem();
        logged.Level.ShouldBe(LogLevel.Warning);
        logged.Exception!.ToString().ShouldNotContain("secret detail");
    }

    [Fact]
    public async Task StopAsync_WhenTheStopTokenIsCancelled_AbandonsAnUnsubscribeThatNeverCompletes()
    {
        var unsubscribe = new PendingSubscription();
        SetupSubscribe(_ => Task.FromResult<IAsyncDisposable>(unsubscribe));
        using var host = BuildHost();
        await host.StartAsync().WaitAsync(SafetyTimeout);
        var service = host.Services.GetServices<IHostedService>().OfType<SecretCachePubSubHostedService>().Single();
        using var giveUp = new CancellationTokenSource();

        var stop = service.StopAsync(giveUp.Token);
        stop.IsCompleted.ShouldBeFalse();
        await giveUp.CancelAsync();
        await stop.WaitAsync(SafetyTimeout);

        var logged = ServiceRecords(host).Where(r => r.Level >= LogLevel.Warning).ShouldHaveSingleItem();
        logged.Id.Id.ShouldBe(50319); // PubSubSubscriptionStopError
        logged.Exception.ShouldNotBeNull().ToString().ShouldContain(nameof(TaskCanceledException));
        ServiceRecords(host).ShouldNotContain(r => r.Message.Contains("subscription stopped", StringComparison.Ordinal));

        unsubscribe.Complete();
        await host.StopAsync().WaitAsync(SafetyTimeout);
    }

    [Fact]
    public async Task StopAsync_WhenTheUnsubscribeFails_DoesNotMakeTheHostStopThrow()
    {
        SetupSubscribe(_ => Task.FromResult<IAsyncDisposable>(new ThrowingSubscription()));
        using var host = BuildHost();
        await host.StartAsync().WaitAsync(SafetyTimeout);

        await Should.NotThrowAsync(() => host.StopAsync().WaitAsync(SafetyTimeout));

        var logged = ServiceRecords(host).Where(r => r.Exception is not null).ShouldHaveSingleItem();
        logged.Level.ShouldBe(LogLevel.Warning);
        logged.Exception!.ToString().ShouldNotContain("secret detail");
    }

    [Fact]
    public async Task StopAsync_WhenTheUnsubscribeCompletes_DisposesTheSubscriptionAndLogsNoWarning()
    {
        var subscription = Substitute.For<IAsyncDisposable>();
        SetupSubscribe(_ => Task.FromResult(subscription));
        using var host = BuildHost();

        await host.StartAsync().WaitAsync(SafetyTimeout);
        await host.StopAsync().WaitAsync(SafetyTimeout);

        await subscription.Received(1).DisposeAsync();
        ServiceRecords(host).ShouldNotContain(r => r.Level >= LogLevel.Warning);
    }

    [Fact]
    public async Task InvalidationMessage_WhenTheEvictionFails_IsLoggedRedactedAndDoesNotReachThePubSub()
    {
        Func<SecretCacheInvalidationMessage, Task>? handler = null;
        SetupSubscribe(call =>
        {
            handler = call.Arg<Func<SecretCacheInvalidationMessage, Task>>();
            return Task.FromResult(Substitute.For<IAsyncDisposable>());
        });
        _cache.RemoveByPatternAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new InvalidOperationException("secret detail")));
        using var host = BuildHost();
        await host.StartAsync().WaitAsync(SafetyTimeout);

        await handler.ShouldNotBeNull()(new SecretCacheInvalidationMessage("name", "BulkInvalidate", DateTime.UnixEpoch));

        var logged = ServiceRecords(host).Where(r => r.Exception is not null).ShouldHaveSingleItem();
        logged.Level.ShouldBe(LogLevel.Warning);
        logged.Exception!.ToString().ShouldNotContain("secret detail");
        await host.StopAsync().WaitAsync(SafetyTimeout);
    }

    private void SetupSubscribe(Func<NSubstitute.Core.CallInfo, Task<IAsyncDisposable>> subscribe) =>
        _pubSub.SubscribeAsync(
                Arg.Any<string>(),
                Arg.Any<Func<SecretCacheInvalidationMessage, Task>>(),
                Arg.Any<CancellationToken>())
            .Returns(subscribe);

    private IHost BuildHost()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Logging.ClearProviders();
        builder.Logging.SetMinimumLevel(LogLevel.Information);
        builder.Services.AddFakeLogging();
        builder.Services.AddSingleton(_cache);
        builder.Services.AddSingleton(_pubSub);
        builder.Services.AddEncinaSecrets(options =>
        {
            options.EnableCaching = true;
            options.Caching.EnablePubSubInvalidation = true;
        });

        return builder.Build();
    }

    private static IEnumerable<FakeLogRecord> ServiceRecords(IHost host) =>
        host.Services.GetRequiredService<FakeLogCollector>().GetSnapshot()
            .Where(r => r.Category == typeof(SecretCachePubSubHostedService).FullName);

    /// <summary>A subscription whose unsubscribe completes only when the test says so.</summary>
    private sealed class PendingSubscription : IAsyncDisposable
    {
        private readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Complete() => _released.TrySetResult();

        public ValueTask DisposeAsync() => new(_released.Task);
    }

    private sealed class ThrowingSubscription : IAsyncDisposable
    {
        public ValueTask DisposeAsync() => ValueTask.FromException(new InvalidOperationException("secret detail"));
    }
}

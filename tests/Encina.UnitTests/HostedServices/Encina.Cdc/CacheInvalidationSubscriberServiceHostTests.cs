using Encina.Caching;
using Encina.Cdc;
using Encina.Cdc.Caching;
using Encina.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

namespace Encina.UnitTests.HostedServices.CdcHost;

/// <summary>
/// Host tests for <see cref="CacheInvalidationSubscriberService"/>: the service is resolved and run
/// by a real <see cref="IHost"/> through <c>AddEncinaCdc</c>, so the failure and shutdown behaviour is
/// observed on the host and not on a hand-built instance.
/// </summary>
public sealed class CacheInvalidationSubscriberServiceHostTests
{
    private const int InvalidationFailedEventId = 11810;
    private const int StoppedEventId = 11811;
    private const int UnsubscribeFailedEventId = 11854;

    private readonly ICacheProvider _cache = Substitute.For<ICacheProvider>();
    private readonly IPubSubProvider _pubSub = Substitute.For<IPubSubProvider>();
    private Func<string, Task>? _handler;

    [Fact]
    public async Task StopAsync_WhenUnsubscribingFails_DoesNotMakeTheHostStopThrow()
    {
        Subscribe(new FakeSubscription(new InvalidOperationException("secret detail")));
        using var host = BuildHost();
        await host.StartAsync();

        await Should.NotThrowAsync(() => host.StopAsync());

        var logged = Records(host).Where(r => r.Level >= LogLevel.Warning).ShouldHaveSingleItem();
        logged.Id.Id.ShouldBe(UnsubscribeFailedEventId);
        logged.Level.ShouldBe(LogLevel.Warning);
        logged.Category.ShouldBe(typeof(CacheInvalidationSubscriberService).FullName);
        logged.Exception.ShouldBeOfType<RedactedException>();
        logged.Exception!.ToString().ShouldNotContain("secret detail");
        Records(host).ShouldContain(r => r.Id.Id == StoppedEventId);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StopAsync_CalledAgain_DoesNotDisposeTheSubscriptionAgain(bool disposeFails)
    {
        var subscription = new FakeSubscription(disposeFails ? new InvalidOperationException() : null);
        Subscribe(subscription);
        using var host = BuildHost();
        await host.StartAsync();
        var service = host.Services.GetServices<IHostedService>()
            .OfType<CacheInvalidationSubscriberService>().Single();

        await Should.NotThrowAsync(() => service.StopAsync(CancellationToken.None));
        await Should.NotThrowAsync(() => host.StopAsync());

        subscription.Disposals.ShouldBe(1);
    }

    [Fact]
    public async Task StoppingAHealthyHost_DisposesTheSubscriptionWithoutAWarning()
    {
        var subscription = new FakeSubscription(null);
        Subscribe(subscription);
        using var host = BuildHost();
        await host.StartAsync();

        await host.StopAsync();

        subscription.Disposals.ShouldBe(1);
        Records(host).ShouldNotContain(r => r.Level >= LogLevel.Warning);
        Records(host).ShouldContain(r => r.Id.Id == StoppedEventId);
    }

    [Fact]
    public async Task FailedInvalidation_IsLoggedRedactedAndTheNextMessageIsStillProcessed()
    {
        Subscribe(new FakeSubscription(null));
        _cache.RemoveByPatternAsync("first", Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new InvalidOperationException("secret detail")));
        using var host = BuildHost();
        await host.StartAsync();

        await _handler.ShouldNotBeNull()("first");
        await _handler("second");

        await _cache.Received(1).RemoveByPatternAsync("second", Arg.Any<CancellationToken>());
        host.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping.IsCancellationRequested.ShouldBeFalse();
        var logged = Records(host).Where(r => r.Level >= LogLevel.Warning).ShouldHaveSingleItem();
        logged.Id.Id.ShouldBe(InvalidationFailedEventId);
        logged.Exception.ShouldBeOfType<RedactedException>();
        logged.Exception!.ToString().ShouldNotContain("secret detail");
        await host.StopAsync();
    }

    private void Subscribe(IAsyncDisposable subscription) =>
        _pubSub.SubscribeAsync(Arg.Any<string>(), Arg.Any<Func<string, Task>>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                _handler = call.Arg<Func<string, Task>>();
                return Task.FromResult(subscription);
            });

    private IHost BuildHost()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Logging.ClearProviders();
        builder.Logging.SetMinimumLevel(LogLevel.Information);
        builder.Services.AddFakeLogging();
        builder.Services.AddSingleton(_cache);
        builder.Services.AddSingleton(_pubSub);
        builder.Services.AddEncinaCdc(config => config.WithCacheInvalidation());

        return builder.Build();
    }

    private static IReadOnlyList<FakeLogRecord> Records(IHost host) =>
        host.Services.GetRequiredService<FakeLogCollector>().GetSnapshot();

    private sealed class FakeSubscription(Exception? failure) : IAsyncDisposable
    {
        public int Disposals { get; private set; }

        public ValueTask DisposeAsync()
        {
            Disposals++;
            return failure is null ? ValueTask.CompletedTask : ValueTask.FromException(failure);
        }
    }
}

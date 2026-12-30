using Encina.Diagnostics;
using Encina.MongoDB;
using Encina.MongoDB.Auditing;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

using MongoDB.Driver;

using NSubstitute;

namespace Encina.UnitTests.HostedServices.MongoDBHost;

/// <summary>
/// Issue #4314: the index creator on a real host registered through <c>AddEncinaMongoDB</c>. A real index creation
/// failure fails the start and is logged redacted; a cancelled start is not a failure.
/// </summary>
[Trait("Category", "Unit")]
[Trait("Provider", "MongoDB")]
public sealed class MongoDbIndexCreatorHostTests
{
    private const string Secret = "secret-payload-4314";
    private const int CreatedEventId = 20250;
    private const int FailedEventId = 20251;
    private static readonly TimeSpan Safety = TimeSpan.FromSeconds(20);

    private readonly IMongoIndexManager<AuditLogDocument> _indexes = Substitute.For<IMongoIndexManager<AuditLogDocument>>();

    [Fact]
    public async Task StartAndStop_CreatesTheIndexesAndLogsNoFailure()
    {
        using var host = BuildHost();

        await host.StartAsync();
        await host.StopAsync();

        await _indexes.Received(1).CreateManyAsync(
            Arg.Any<IEnumerable<CreateIndexModel<AuditLogDocument>>>(), Arg.Any<CancellationToken>());
        CreatorRecords(host).ShouldContain(r => r.Id.Id == CreatedEventId);
        CreatorRecords(host).ShouldNotContain(r => r.Level >= LogLevel.Warning);
    }

    [Theory]
    [InlineData(typeof(InvalidOperationException))]
    [InlineData(typeof(OperationCanceledException))] // a driver cancellation, not the startup token
    public async Task IndexCreationFailure_FailsTheStartAndIsLoggedRedacted(Type thrown)
    {
        var failure = (Exception)Activator.CreateInstance(thrown, Secret)!;
        ArrangeCreateMany(_ => Task.FromException<IEnumerable<string>>(failure));
        using var host = BuildHost();

        var ex = await Should.ThrowAsync<Exception>(() => host.StartAsync());

        // The host replaces a canceled StartAsync task's exception with its own TaskCanceledException.
        ex.ShouldBeAssignableTo(thrown);
        var logged = CreatorRecords(host).Single(r => r.Level >= LogLevel.Warning);
        logged.Id.Id.ShouldBe(FailedEventId);
        logged.Level.ShouldBe(LogLevel.Error);
        logged.Exception.ShouldBeOfType<RedactedException>();
        logged.Exception!.ToString().ShouldNotContain(Secret);
        logged.Message.ShouldNotContain(Secret);
    }

    [Fact]
    public async Task CancelledStart_PropagatesTheCancellationWithoutLoggingAFailure()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        ArrangeCreateMany(async token =>
        {
            entered.TrySetResult();
            await Task.Delay(Timeout.Infinite, token);
            return [];
        });
        using var host = BuildHost();
        using var startup = new CancellationTokenSource();
        var start = host.StartAsync(startup.Token);
        await entered.Task.WaitAsync(Safety);

        await startup.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(() => start.WaitAsync(Safety));
        CreatorRecords(host).ShouldNotContain(r => r.Level >= LogLevel.Warning);
        CreatorRecords(host).ShouldNotContain(r => r.Id.Id == CreatedEventId);
    }

    private void ArrangeCreateMany(Func<CancellationToken, Task<IEnumerable<string>>> behavior) =>
        _indexes.CreateManyAsync(Arg.Any<IEnumerable<CreateIndexModel<AuditLogDocument>>>(), Arg.Any<CancellationToken>())
            .Returns(call => behavior(call.Arg<CancellationToken>()));

    private IHost BuildHost()
    {
        var collection = Substitute.For<IMongoCollection<AuditLogDocument>>();
        collection.Indexes.Returns(_indexes);
        var database = Substitute.For<IMongoDatabase>();
        database.GetCollection<AuditLogDocument>(Arg.Any<string>(), Arg.Any<MongoCollectionSettings>()).Returns(collection);
        var client = Substitute.For<IMongoClient>();
        client.GetDatabase(Arg.Any<string>(), Arg.Any<MongoDatabaseSettings>()).Returns(database);

        var builder = Host.CreateApplicationBuilder();
        builder.Logging.ClearProviders();
        builder.Logging.SetMinimumLevel(LogLevel.Debug);
        builder.Services.AddFakeLogging();
        builder.Services.AddSingleton<TimeProvider>(new FakeTimeProvider());
        builder.Services.AddEncinaMongoDB(client, options => options.UseAuditLogStore = true);

        return builder.Build();
    }

    private static IEnumerable<FakeLogRecord> CreatorRecords(IHost host) =>
        host.Services.GetRequiredService<FakeLogCollector>().GetSnapshot()
            .Where(r => r.Category == typeof(MongoDbIndexCreator).FullName);
}

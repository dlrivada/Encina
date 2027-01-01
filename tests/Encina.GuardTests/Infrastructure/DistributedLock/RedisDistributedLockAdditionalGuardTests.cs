using Encina.DistributedLock.Redis;
using Encina.DistributedLock.Redis.Health;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using StackExchange.Redis;
using ProviderHealthCheckOptions = Encina.Messaging.Health.ProviderHealthCheckOptions;

namespace Encina.GuardTests.Infrastructure.DistributedLock;

/// <summary>
/// Additional guard tests for Encina.DistributedLock.Redis covering
/// ServiceCollectionExtensions, HealthCheck, and provider method guards.
/// </summary>
[Trait("Category", "Guard")]
public sealed class RedisDistributedLockAdditionalGuardTests
{
    private static readonly IConnectionMultiplexer Mux = Substitute.For<IConnectionMultiplexer>();

    // ─── ServiceCollectionExtensions overload 1: (services, connectionString) ───

    [Fact]
    public void AddEncinaDistributedLockRedis_String_NullServices_Throws()
    {
        // The connection string is also null: the next call (TryAddSingleton) would throw the same
        // ArgumentNullException("services"), so only the later explicit check tells the member's own check apart.
        var ex = Should.Throw<ArgumentNullException>(() =>
            ((IServiceCollection)null!).AddEncinaDistributedLockRedis((string)null!));
        ex.ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddEncinaDistributedLockRedis_String_NullConnectionString_Throws()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaDistributedLockRedis((string)null!));
        ex.ParamName.ShouldBe("connectionString");
    }

    [Fact]
    public void AddEncinaDistributedLockRedis_String_EmptyConnectionString_Throws()
    {
        var ex = Should.Throw<ArgumentException>(() =>
            new ServiceCollection().AddEncinaDistributedLockRedis(string.Empty));
        ex.ParamName.ShouldBe("connectionString");
    }

    // ─── ServiceCollectionExtensions overload 2: (services, connectionString, configure) ───

    [Fact]
    public void AddEncinaDistributedLockRedis_StringWithConfigure_NullServices_Throws()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            ((IServiceCollection)null!).AddEncinaDistributedLockRedis((string)null!, null!));
        ex.ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddEncinaDistributedLockRedis_StringWithConfigure_NullConnectionString_Throws()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaDistributedLockRedis((string)null!, _ => { }));
        ex.ParamName.ShouldBe("connectionString");
    }

    [Fact]
    public void AddEncinaDistributedLockRedis_StringWithConfigure_EmptyConnectionString_Throws()
    {
        var ex = Should.Throw<ArgumentException>(() =>
            new ServiceCollection().AddEncinaDistributedLockRedis(string.Empty, _ => { }));
        ex.ParamName.ShouldBe("connectionString");
    }

    [Fact]
    public void AddEncinaDistributedLockRedis_StringWithConfigure_NullConfigure_Throws()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaDistributedLockRedis("localhost:6379", null!));
        ex.ParamName.ShouldBe("configure");
    }

    // ─── ServiceCollectionExtensions overload 3: (services, multiplexer) ───

    [Fact]
    public void AddEncinaDistributedLockRedis_Multiplexer_NullServices_Throws()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            ((IServiceCollection)null!).AddEncinaDistributedLockRedis((IConnectionMultiplexer)null!));
        ex.ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddEncinaDistributedLockRedis_Multiplexer_NullMultiplexer_Throws()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaDistributedLockRedis((IConnectionMultiplexer)null!));
        ex.ParamName.ShouldBe("connectionMultiplexer");
    }

    // ─── ServiceCollectionExtensions overload 4: (services, multiplexer, configure) ───

    [Fact]
    public void AddEncinaDistributedLockRedis_MultiplexerWithConfigure_NullServices_Throws()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            ((IServiceCollection)null!).AddEncinaDistributedLockRedis((IConnectionMultiplexer)null!, null!));
        ex.ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddEncinaDistributedLockRedis_MultiplexerWithConfigure_NullMultiplexer_Throws()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaDistributedLockRedis((IConnectionMultiplexer)null!, _ => { }));
        ex.ParamName.ShouldBe("connectionMultiplexer");
    }

    [Fact]
    public void AddEncinaDistributedLockRedis_MultiplexerWithConfigure_NullConfigure_Throws()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaDistributedLockRedis(Mux, null!));
        ex.ParamName.ShouldBe("configure");
    }

    // ─── RedisDistributedLockHealthCheck constructor guards ───

    [Fact]
    public void HealthCheck_NullConnection_Throws()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            new RedisDistributedLockHealthCheck(null!, new ProviderHealthCheckOptions()));
        ex.ParamName.ShouldBe("connection");
    }

    [Fact]
    public void HealthCheck_NullOptions_Throws()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            new RedisDistributedLockHealthCheck(Mux, (ProviderHealthCheckOptions)null!));
        ex.ParamName.ShouldBe("options");
    }

    [Fact]
    public void HealthCheck_ValidArgs_Constructs()
    {
        var sut = new RedisDistributedLockHealthCheck(Mux, new ProviderHealthCheckOptions());
        sut.ShouldNotBeNull();
    }

    // ─── RedisDistributedLockProvider method guards ───

    [Fact]
    public async Task TryAcquireAsync_NullResource_Throws()
    {
        var sut = new RedisDistributedLockProvider(Mux,
            Options.Create(new RedisLockOptions()),
            NullLogger<RedisDistributedLockProvider>.Instance);

        var ex = await Should.ThrowAsync<ArgumentNullException>(
            () => sut.TryAcquireAsync(null!, TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(1), TimeSpan.FromMilliseconds(100), CancellationToken.None));
        ex.ParamName.ShouldBe("resource");
    }

    [Fact]
    public async Task AcquireAsync_NullResource_Throws()
    {
        var sut = new RedisDistributedLockProvider(Mux,
            Options.Create(new RedisLockOptions()),
            NullLogger<RedisDistributedLockProvider>.Instance);

        var ex = await Should.ThrowAsync<ArgumentNullException>(
            () => sut.AcquireAsync(null!, TimeSpan.FromSeconds(10), CancellationToken.None));
        ex.ParamName.ShouldBe("resource");
    }

    [Fact]
    public async Task IsLockedAsync_NullResource_Throws()
    {
        var sut = new RedisDistributedLockProvider(Mux,
            Options.Create(new RedisLockOptions()),
            NullLogger<RedisDistributedLockProvider>.Instance);

        var ex = await Should.ThrowAsync<ArgumentNullException>(
            () => sut.IsLockedAsync(null!, CancellationToken.None));
        ex.ParamName.ShouldBe("resource");
    }

    [Fact]
    public async Task ExtendAsync_NullResource_Throws()
    {
        var sut = new RedisDistributedLockProvider(Mux,
            Options.Create(new RedisLockOptions()),
            NullLogger<RedisDistributedLockProvider>.Instance);

        var ex = await Should.ThrowAsync<ArgumentNullException>(
            () => sut.ExtendAsync(null!, TimeSpan.FromSeconds(10), CancellationToken.None));
        ex.ParamName.ShouldBe("resource");
    }

    // ─── RedisLockOptions defaults ───

    [Fact]
    public void RedisLockOptions_Defaults()
    {
        var options = new RedisLockOptions();

        options.ShouldNotBeNull();
        options.Database.ShouldBe(0);
        options.KeyPrefix.ShouldBe(string.Empty);
        options.DefaultExpiry.ShouldBe(TimeSpan.FromSeconds(30));
        options.DefaultWait.ShouldBe(TimeSpan.FromSeconds(10));
        options.DefaultRetry.ShouldBe(TimeSpan.FromMilliseconds(100));
    }
}

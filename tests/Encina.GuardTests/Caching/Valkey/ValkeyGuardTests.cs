using Encina.Caching.Valkey;

using Microsoft.Extensions.DependencyInjection;

using NSubstitute;

using Shouldly;

using StackExchange.Redis;

namespace Encina.GuardTests.Caching.Valkey;

/// <summary>
/// Guard tests for Encina.Caching.Valkey covering the argument checks of all 4 overloads.
/// </summary>
[Trait("Category", "Guard")]
public sealed class ValkeyGuardTests
{
    private const string ConnectionString = "localhost:6379";

    private static readonly IConnectionMultiplexer Mux = Substitute.For<IConnectionMultiplexer>();

    // ─── Overload 1: (services, connectionString) ───

    [Fact]
    public void AddEncinaValkeyCache_String_NullServices_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            ((IServiceCollection)null!).AddEncinaValkeyCache(ConnectionString))
            .ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddEncinaValkeyCache_String_NullConnectionString_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaValkeyCache((string)null!))
            .ParamName.ShouldBe("connectionString");
    }

    [Fact]
    public void AddEncinaValkeyCache_String_EmptyConnectionString_Throws()
    {
        Should.Throw<ArgumentException>(() =>
            new ServiceCollection().AddEncinaValkeyCache(string.Empty))
            .ParamName.ShouldBe("connectionString");
    }

    // ─── Overload 2: (services, connectionString, cacheOptions, lockOptions) ───

    [Fact]
    public void AddEncinaValkeyCache_StringWithOptions_NullServices_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            ((IServiceCollection)null!).AddEncinaValkeyCache(ConnectionString, _ => { }, _ => { }))
            .ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddEncinaValkeyCache_StringWithOptions_NullConnectionString_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaValkeyCache((string)null!, _ => { }, _ => { }))
            .ParamName.ShouldBe("connectionString");
    }

    [Fact]
    public void AddEncinaValkeyCache_StringWithOptions_EmptyConnectionString_Throws()
    {
        Should.Throw<ArgumentException>(() =>
            new ServiceCollection().AddEncinaValkeyCache(string.Empty, _ => { }, _ => { }))
            .ParamName.ShouldBe("connectionString");
    }

    [Fact]
    public void AddEncinaValkeyCache_StringWithOptions_NullCacheOptions_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaValkeyCache(ConnectionString, null!, _ => { }))
            .ParamName.ShouldBe("configureCacheOptions");
    }

    [Fact]
    public void AddEncinaValkeyCache_StringWithOptions_NullLockOptions_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaValkeyCache(ConnectionString, _ => { }, null!))
            .ParamName.ShouldBe("configureLockOptions");
    }

    // ─── Overload 3: (services, connectionMultiplexer) ───

    [Fact]
    public void AddEncinaValkeyCache_Multiplexer_NullServices_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            ((IServiceCollection)null!).AddEncinaValkeyCache(Mux))
            .ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddEncinaValkeyCache_Multiplexer_NullMultiplexer_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaValkeyCache((IConnectionMultiplexer)null!))
            .ParamName.ShouldBe("connectionMultiplexer");
    }

    // ─── Overload 4: (services, connectionMultiplexer, cacheOptions, lockOptions) ───

    [Fact]
    public void AddEncinaValkeyCache_MultiplexerWithOptions_NullServices_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            ((IServiceCollection)null!).AddEncinaValkeyCache(Mux, _ => { }, _ => { }))
            .ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddEncinaValkeyCache_MultiplexerWithOptions_NullMultiplexer_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaValkeyCache((IConnectionMultiplexer)null!, _ => { }, _ => { }))
            .ParamName.ShouldBe("connectionMultiplexer");
    }

    [Fact]
    public void AddEncinaValkeyCache_MultiplexerWithOptions_NullCacheOptions_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaValkeyCache(Mux, null!, _ => { }))
            .ParamName.ShouldBe("configureCacheOptions");
    }

    [Fact]
    public void AddEncinaValkeyCache_MultiplexerWithOptions_NullLockOptions_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaValkeyCache(Mux, _ => { }, null!))
            .ParamName.ShouldBe("configureLockOptions");
    }
}

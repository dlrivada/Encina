using Encina.Caching.KeyDB;

using Microsoft.Extensions.DependencyInjection;

using NSubstitute;

using Shouldly;

using StackExchange.Redis;

namespace Encina.GuardTests.Caching.KeyDB;

/// <summary>
/// Guard tests for Encina.Caching.KeyDB covering the argument checks of all 4 overloads.
/// </summary>
[Trait("Category", "Guard")]
public sealed class KeyDBGuardTests
{
    private const string ConnectionString = "localhost:6379";

    private static readonly IConnectionMultiplexer Mux = Substitute.For<IConnectionMultiplexer>();

    // ─── Overload 1: (services, connectionString) ───

    [Fact]
    public void AddEncinaKeyDBCache_String_NullServices_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            ((IServiceCollection)null!).AddEncinaKeyDBCache(ConnectionString))
            .ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddEncinaKeyDBCache_String_NullConnectionString_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaKeyDBCache((string)null!))
            .ParamName.ShouldBe("connectionString");
    }

    [Fact]
    public void AddEncinaKeyDBCache_String_EmptyConnectionString_Throws()
    {
        Should.Throw<ArgumentException>(() =>
            new ServiceCollection().AddEncinaKeyDBCache(string.Empty))
            .ParamName.ShouldBe("connectionString");
    }

    // ─── Overload 2: (services, connectionString, cacheOptions, lockOptions) ───

    [Fact]
    public void AddEncinaKeyDBCache_StringWithOptions_NullServices_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            ((IServiceCollection)null!).AddEncinaKeyDBCache(ConnectionString, _ => { }, _ => { }))
            .ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddEncinaKeyDBCache_StringWithOptions_NullConnectionString_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaKeyDBCache((string)null!, _ => { }, _ => { }))
            .ParamName.ShouldBe("connectionString");
    }

    [Fact]
    public void AddEncinaKeyDBCache_StringWithOptions_EmptyConnectionString_Throws()
    {
        Should.Throw<ArgumentException>(() =>
            new ServiceCollection().AddEncinaKeyDBCache(string.Empty, _ => { }, _ => { }))
            .ParamName.ShouldBe("connectionString");
    }

    [Fact]
    public void AddEncinaKeyDBCache_StringWithOptions_NullCacheOptions_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaKeyDBCache(ConnectionString, null!, _ => { }))
            .ParamName.ShouldBe("configureCacheOptions");
    }

    [Fact]
    public void AddEncinaKeyDBCache_StringWithOptions_NullLockOptions_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaKeyDBCache(ConnectionString, _ => { }, null!))
            .ParamName.ShouldBe("configureLockOptions");
    }

    // ─── Overload 3: (services, connectionMultiplexer) ───

    [Fact]
    public void AddEncinaKeyDBCache_Multiplexer_NullServices_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            ((IServiceCollection)null!).AddEncinaKeyDBCache(Mux))
            .ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddEncinaKeyDBCache_Multiplexer_NullMultiplexer_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaKeyDBCache((IConnectionMultiplexer)null!))
            .ParamName.ShouldBe("connectionMultiplexer");
    }

    // ─── Overload 4: (services, connectionMultiplexer, cacheOptions, lockOptions) ───

    [Fact]
    public void AddEncinaKeyDBCache_MultiplexerWithOptions_NullServices_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            ((IServiceCollection)null!).AddEncinaKeyDBCache(Mux, _ => { }, _ => { }))
            .ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddEncinaKeyDBCache_MultiplexerWithOptions_NullMultiplexer_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaKeyDBCache((IConnectionMultiplexer)null!, _ => { }, _ => { }))
            .ParamName.ShouldBe("connectionMultiplexer");
    }

    [Fact]
    public void AddEncinaKeyDBCache_MultiplexerWithOptions_NullCacheOptions_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaKeyDBCache(Mux, null!, _ => { }))
            .ParamName.ShouldBe("configureCacheOptions");
    }

    [Fact]
    public void AddEncinaKeyDBCache_MultiplexerWithOptions_NullLockOptions_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaKeyDBCache(Mux, _ => { }, null!))
            .ParamName.ShouldBe("configureLockOptions");
    }
}

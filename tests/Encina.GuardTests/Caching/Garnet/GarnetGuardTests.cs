using Encina.Caching.Garnet;

using Microsoft.Extensions.DependencyInjection;

using NSubstitute;

using Shouldly;

using StackExchange.Redis;

namespace Encina.GuardTests.Caching.Garnet;

/// <summary>
/// Guard tests for Encina.Caching.Garnet covering the argument checks of all 4 overloads.
/// </summary>
[Trait("Category", "Guard")]
public sealed class GarnetGuardTests
{
    private const string ConnectionString = "localhost:3278";

    private static readonly IConnectionMultiplexer Mux = Substitute.For<IConnectionMultiplexer>();

    // ─── Overload 1: (services, connectionString) ───

    [Fact]
    public void AddEncinaGarnetCache_String_NullServices_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            ((IServiceCollection)null!).AddEncinaGarnetCache(ConnectionString))
            .ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddEncinaGarnetCache_String_NullConnectionString_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaGarnetCache((string)null!))
            .ParamName.ShouldBe("connectionString");
    }

    [Fact]
    public void AddEncinaGarnetCache_String_EmptyConnectionString_Throws()
    {
        Should.Throw<ArgumentException>(() =>
            new ServiceCollection().AddEncinaGarnetCache(string.Empty))
            .ParamName.ShouldBe("connectionString");
    }

    // ─── Overload 2: (services, connectionString, cacheOptions, lockOptions) ───

    [Fact]
    public void AddEncinaGarnetCache_StringWithOptions_NullServices_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            ((IServiceCollection)null!).AddEncinaGarnetCache(ConnectionString, _ => { }, _ => { }))
            .ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddEncinaGarnetCache_StringWithOptions_NullConnectionString_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaGarnetCache((string)null!, _ => { }, _ => { }))
            .ParamName.ShouldBe("connectionString");
    }

    [Fact]
    public void AddEncinaGarnetCache_StringWithOptions_EmptyConnectionString_Throws()
    {
        Should.Throw<ArgumentException>(() =>
            new ServiceCollection().AddEncinaGarnetCache(string.Empty, _ => { }, _ => { }))
            .ParamName.ShouldBe("connectionString");
    }

    [Fact]
    public void AddEncinaGarnetCache_StringWithOptions_NullCacheOptions_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaGarnetCache(ConnectionString, null!, _ => { }))
            .ParamName.ShouldBe("configureCacheOptions");
    }

    [Fact]
    public void AddEncinaGarnetCache_StringWithOptions_NullLockOptions_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaGarnetCache(ConnectionString, _ => { }, null!))
            .ParamName.ShouldBe("configureLockOptions");
    }

    // ─── Overload 3: (services, connectionMultiplexer) ───

    [Fact]
    public void AddEncinaGarnetCache_Multiplexer_NullServices_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            ((IServiceCollection)null!).AddEncinaGarnetCache(Mux))
            .ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddEncinaGarnetCache_Multiplexer_NullMultiplexer_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaGarnetCache((IConnectionMultiplexer)null!))
            .ParamName.ShouldBe("connectionMultiplexer");
    }

    // ─── Overload 4: (services, connectionMultiplexer, cacheOptions, lockOptions) ───

    [Fact]
    public void AddEncinaGarnetCache_MultiplexerWithOptions_NullServices_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            ((IServiceCollection)null!).AddEncinaGarnetCache(Mux, _ => { }, _ => { }))
            .ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddEncinaGarnetCache_MultiplexerWithOptions_NullMultiplexer_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaGarnetCache((IConnectionMultiplexer)null!, _ => { }, _ => { }))
            .ParamName.ShouldBe("connectionMultiplexer");
    }

    [Fact]
    public void AddEncinaGarnetCache_MultiplexerWithOptions_NullCacheOptions_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaGarnetCache(Mux, null!, _ => { }))
            .ParamName.ShouldBe("configureCacheOptions");
    }

    [Fact]
    public void AddEncinaGarnetCache_MultiplexerWithOptions_NullLockOptions_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaGarnetCache(Mux, _ => { }, null!))
            .ParamName.ShouldBe("configureLockOptions");
    }
}

using Encina.Caching.Valkey;

using Microsoft.Extensions.DependencyInjection;

using NSubstitute;

using Shouldly;

using StackExchange.Redis;

namespace Encina.GuardTests.Caching.Valkey;

/// <summary>
/// Guard tests for Encina.Caching.Valkey covering the argument checks of all 4 overloads.
/// </summary>
/// <remarks>
/// Every overload guards its arguments and then delegates to <c>AddEncinaRedisCache</c>, which re-checks
/// the same names and throws the same <see cref="ArgumentNullException"/>. A test therefore only proves
/// the wrapper's own check when a later argument of the wrapper is also invalid: without the check under
/// test, the wrapper's next explicit check throws a different <c>ParamName</c>. The last argument of each
/// overload has no later check, so its test cannot tell the wrapper's check from the delegate's; it is
/// kept for the contract (exception type and parameter name) and does not count as proof of the check.
/// </remarks>
[Trait("Category", "Guard")]
public sealed class ValkeyGuardTests
{
    private const string ConnectionString = "localhost:6379";

    private static readonly IConnectionMultiplexer Mux = Substitute.For<IConnectionMultiplexer>();

    // ─── Overload 1: (services, connectionString) ───

    [Fact]
    public void AddEncinaValkeyCache_String_NullServices_Throws()
    {
        // The connection string is also null, so removing the services check changes the ParamName.
        Should.Throw<ArgumentNullException>(() =>
            ((IServiceCollection)null!).AddEncinaValkeyCache((string)null!))
            .ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddEncinaValkeyCache_String_NullConnectionString_Throws()
    {
        // Last argument: AddEncinaRedisCache throws the same ArgumentNullException("connectionString"), so the
        // wrapper's own check cannot be told apart; the test documents the contract.
        Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaValkeyCache((string)null!))
            .ParamName.ShouldBe("connectionString");
    }

    [Fact]
    public void AddEncinaValkeyCache_String_EmptyConnectionString_Throws()
    {
        // Last argument: the delegate re-checks the same name (see NullConnectionString).
        Should.Throw<ArgumentException>(() =>
            new ServiceCollection().AddEncinaValkeyCache(string.Empty))
            .ParamName.ShouldBe("connectionString");
    }

    // ─── Overload 2: (services, connectionString, cacheOptions, lockOptions) ───

    [Fact]
    public void AddEncinaValkeyCache_StringWithOptions_NullServices_Throws()
    {
        // Every later argument is also invalid, so removing the services check changes the ParamName.
        Should.Throw<ArgumentNullException>(() =>
            ((IServiceCollection)null!).AddEncinaValkeyCache((string)null!, null!, null!))
            .ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddEncinaValkeyCache_StringWithOptions_NullConnectionString_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaValkeyCache((string)null!, null!, null!))
            .ParamName.ShouldBe("connectionString");
    }

    [Fact]
    public void AddEncinaValkeyCache_StringWithOptions_EmptyConnectionString_Throws()
    {
        Should.Throw<ArgumentException>(() =>
            new ServiceCollection().AddEncinaValkeyCache(string.Empty, null!, null!))
            .ParamName.ShouldBe("connectionString");
    }

    [Fact]
    public void AddEncinaValkeyCache_StringWithOptions_NullCacheOptions_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaValkeyCache(ConnectionString, null!, null!))
            .ParamName.ShouldBe("configureCacheOptions");
    }

    [Fact]
    public void AddEncinaValkeyCache_StringWithOptions_NullLockOptions_Throws()
    {
        // Last argument: the delegate re-checks the same name, so the wrapper's own check cannot be told apart.
        Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaValkeyCache(ConnectionString, _ => { }, null!))
            .ParamName.ShouldBe("configureLockOptions");
    }

    // ─── Overload 3: (services, connectionMultiplexer) ───

    [Fact]
    public void AddEncinaValkeyCache_Multiplexer_NullServices_Throws()
    {
        // The multiplexer is also null, so removing the services check changes the ParamName.
        Should.Throw<ArgumentNullException>(() =>
            ((IServiceCollection)null!).AddEncinaValkeyCache((IConnectionMultiplexer)null!))
            .ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddEncinaValkeyCache_Multiplexer_NullMultiplexer_Throws()
    {
        // Last argument: the delegate re-checks the same name, so the wrapper's own check cannot be told apart.
        Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaValkeyCache((IConnectionMultiplexer)null!))
            .ParamName.ShouldBe("connectionMultiplexer");
    }

    // ─── Overload 4: (services, connectionMultiplexer, cacheOptions, lockOptions) ───

    [Fact]
    public void AddEncinaValkeyCache_MultiplexerWithOptions_NullServices_Throws()
    {
        // Every later argument is also invalid, so removing the services check changes the ParamName.
        Should.Throw<ArgumentNullException>(() =>
            ((IServiceCollection)null!).AddEncinaValkeyCache((IConnectionMultiplexer)null!, null!, null!))
            .ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddEncinaValkeyCache_MultiplexerWithOptions_NullMultiplexer_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaValkeyCache((IConnectionMultiplexer)null!, null!, null!))
            .ParamName.ShouldBe("connectionMultiplexer");
    }

    [Fact]
    public void AddEncinaValkeyCache_MultiplexerWithOptions_NullCacheOptions_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaValkeyCache(Mux, null!, null!))
            .ParamName.ShouldBe("configureCacheOptions");
    }

    [Fact]
    public void AddEncinaValkeyCache_MultiplexerWithOptions_NullLockOptions_Throws()
    {
        // Last argument: the delegate re-checks the same name, so the wrapper's own check cannot be told apart.
        Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaValkeyCache(Mux, _ => { }, null!))
            .ParamName.ShouldBe("configureLockOptions");
    }
}

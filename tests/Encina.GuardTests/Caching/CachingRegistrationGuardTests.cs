using Encina.Caching.Hybrid;
using Encina.Caching.Sharding;
using Encina.Caching.Sharding.Configuration;
using Encina.Sharding.Routing;

namespace Encina.GuardTests.Caching;

/// <summary>
/// Guard clause tests for the <c>IServiceCollection</c> registration extensions of
/// <c>Encina.Caching</c> and <c>Encina.Caching.Hybrid</c>, and for the cached shard directory store.
/// The framework registration calls also reject a null <c>services</c> with the same parameter name, so
/// those tests assert that the caller's configure callback did not run, which only the own check prevents.
/// </summary>
public sealed class CachingRegistrationGuardTests
{
    [Fact]
    public void AddEncinaCaching_NullServices_ThrowsBeforeRunningConfigure()
    {
        IServiceCollection services = null!;
        var configureRan = false;

        var ex = Should.Throw<ArgumentNullException>(() => services.AddEncinaCaching(_ => configureRan = true));

        ex.ParamName.ShouldBe("services");
        configureRan.ShouldBeFalse();
    }

    [Fact]
    public void AddCacheConfiguration_NullServices_ThrowsBeforeRunningConfigure()
    {
        IServiceCollection services = null!;
        var configureRan = false;

        var ex = Should.Throw<ArgumentNullException>(
            () => services.AddCacheConfiguration<GuardQuery>(_ => configureRan = true));

        ex.ParamName.ShouldBe("services");
        configureRan.ShouldBeFalse();
    }

    [Fact]
    public void AddEncinaShardingCaching_NullServices_ThrowsBeforeRunningConfigure()
    {
        IServiceCollection services = null!;
        var configureRan = false;

        var ex = Should.Throw<ArgumentNullException>(
            () => services.AddEncinaShardingCaching(_ => configureRan = true));

        ex.ParamName.ShouldBe("services");
        configureRan.ShouldBeFalse();
    }

    [Fact]
    public void DirectoryStore_GetMapping_NullKey_ThrowsArgumentNullException()
    {
        var store = new CachedShardDirectoryStore(
            Substitute.For<IShardDirectoryStore>(),
            Substitute.For<ICacheProvider>(),
            Options.Create(new DirectoryCacheOptions()),
            NullLogger<CachedShardDirectoryStore>.Instance);

        // Equivalent without the own check: the L1 dictionary lookup throws the same type and parameter name.
        var ex = Should.Throw<ArgumentNullException>(() => store.GetMapping(null!));

        ex.GetType().ShouldBe(typeof(ArgumentNullException));
        ex.ParamName.ShouldBe("key");
    }

    [Fact]
    public void AddCacheKeyGenerator_NullServices_ThrowsArgumentNullException()
    {
        IServiceCollection services = null!;

        var ex = Should.Throw<ArgumentNullException>(() => services.AddCacheKeyGenerator<GuardKeyGenerator>());
        ex.ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddCacheConfiguration_NullConfigure_ThrowsArgumentNullException()
    {
        var services = new ServiceCollection();

        var ex = Should.Throw<ArgumentNullException>(() => services.AddCacheConfiguration<GuardQuery>(null!));
        ex.ParamName.ShouldBe("configure");
    }

    [Fact]
    public void AddEncinaHybridCacheWithOptions_NullConfigureHybridCache_ThrowsArgumentNullException()
    {
        var services = new ServiceCollection();

        var ex = Should.Throw<ArgumentNullException>(() => services.AddEncinaHybridCacheWithOptions(null!));
        ex.ParamName.ShouldBe("configureHybridCache");
    }

    private sealed record GuardQuery(Guid Id) : IRequest<string>;

    private sealed class GuardKeyGenerator : ICacheKeyGenerator
    {
        public string GenerateKey<TRequest, TResponse>(TRequest request, IRequestContext context)
            where TRequest : IRequest<TResponse> => "guard";

        public string GeneratePattern<TRequest>(IRequestContext context) => "guard:*";

        public string GeneratePatternFromTemplate<TRequest>(string keyTemplate, TRequest request, IRequestContext context)
            => keyTemplate;
    }
}

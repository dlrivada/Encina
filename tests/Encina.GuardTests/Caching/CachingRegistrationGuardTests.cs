using Encina.Caching.Hybrid;

namespace Encina.GuardTests.Caching;

/// <summary>
/// Guard clause tests for the <c>IServiceCollection</c> registration extensions of
/// <c>Encina.Caching</c> and <c>Encina.Caching.Hybrid</c>. Only the checks that the extension methods
/// own are pinned here: a null <c>services</c> is also rejected by the framework registration calls
/// these methods make first, so such a test would pass without the own check.
/// </summary>
public sealed class CachingRegistrationGuardTests
{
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

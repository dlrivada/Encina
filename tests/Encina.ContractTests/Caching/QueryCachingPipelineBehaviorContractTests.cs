using Encina.Caching;
using Encina.Testing.Fakes.Providers;
using Encina.Testing.Identity;

using LanguageExt;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

using static LanguageExt.Prelude;

namespace Encina.ContractTests.Caching;

/// <summary>
/// Contract tests for <see cref="QueryCachingPipelineBehavior{TRequest, TResponse}"/> as an
/// <see cref="IPipelineBehavior{TRequest, TResponse}"/>: it passes the next step's result through, serves a cached
/// success without running the next step again, and never caches a failure (#4607).
/// </summary>
[Trait("Category", "Contract")]
public sealed class QueryCachingPipelineBehaviorContractTests
{
    [Cache(DurationSeconds = 60)]
    private sealed record CachedQuery(string Value) : IRequest<string>;

    private sealed record PlainQuery(string Value) : IRequest<string>;

    private static IRequestContext Context()
    {
        var context = Substitute.For<IRequestContext>();
        context.TenantId.Returns("tenant-1");
        context.Identity.Returns(TestIdentity.User("user-1"));
        context.CorrelationId.Returns("corr-1");
        return context;
    }

    private static QueryCachingPipelineBehavior<TRequest, string> Behavior<TRequest>(FakeCacheProvider cache, bool enabled)
        where TRequest : IRequest<string>
    {
        var keys = Substitute.For<ICacheKeyGenerator>();
        keys.GenerateKey<TRequest, string>(Arg.Any<TRequest>(), Arg.Any<IRequestContext>()).Returns("encina:query:k");
        return new QueryCachingPipelineBehavior<TRequest, string>(
            cache,
            keys,
            Options.Create(new CachingOptions { EnableQueryCaching = enabled }),
            NullLogger<QueryCachingPipelineBehavior<TRequest, string>>.Instance);
    }

    [Fact]
    public async Task Handle_SuccessfulResult_IsServedFromTheCacheTheSecondTime()
    {
        using var cache = new FakeCacheProvider();
        var sut = Behavior<CachedQuery>(cache, enabled: true);
        var calls = 0;
        ValueTask<Either<EncinaError, string>> Next()
        {
            calls++;
            return ValueTask.FromResult(Right<EncinaError, string>("value"));
        }

        var first = await sut.Handle(new CachedQuery("a"), Context(), Next, CancellationToken.None);
        var second = await sut.Handle(new CachedQuery("a"), Context(), Next, CancellationToken.None);

        first.ShouldBeSuccess().ShouldBe("value");
        second.ShouldBeSuccess().ShouldBe("value");
        calls.ShouldBe(1);
    }

    [Fact]
    public async Task Handle_FailedResult_IsReturnedAndNeverCached()
    {
        using var cache = new FakeCacheProvider();
        var sut = Behavior<CachedQuery>(cache, enabled: true);
        var calls = 0;
        ValueTask<Either<EncinaError, string>> Next()
        {
            calls++;
            return ValueTask.FromResult(Left<EncinaError, string>(EncinaErrors.Create("test.failed", "failed")));
        }

        var first = await sut.Handle(new CachedQuery("a"), Context(), Next, CancellationToken.None);
        var second = await sut.Handle(new CachedQuery("a"), Context(), Next, CancellationToken.None);

        first.IsLeft.ShouldBeTrue();
        second.IsLeft.ShouldBeTrue();
        calls.ShouldBe(2);
    }

    [Fact]
    public async Task Handle_CachingDisabledOrRequestWithoutCacheAttribute_AlwaysRunsTheNextStep()
    {
        using var cache = new FakeCacheProvider();
        var disabled = Behavior<CachedQuery>(cache, enabled: false);
        var plain = Behavior<PlainQuery>(cache, enabled: true);
        var calls = 0;
        ValueTask<Either<EncinaError, string>> Next()
        {
            calls++;
            return ValueTask.FromResult(Right<EncinaError, string>("value"));
        }

        await disabled.Handle(new CachedQuery("a"), Context(), Next, CancellationToken.None);
        await disabled.Handle(new CachedQuery("a"), Context(), Next, CancellationToken.None);
        await plain.Handle(new PlainQuery("a"), Context(), Next, CancellationToken.None);
        await plain.Handle(new PlainQuery("a"), Context(), Next, CancellationToken.None);

        calls.ShouldBe(4);
    }
}

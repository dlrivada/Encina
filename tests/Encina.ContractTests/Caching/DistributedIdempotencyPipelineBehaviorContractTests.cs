using Encina.Caching;
using Encina.Testing.Fakes.Providers;

using LanguageExt;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

using static LanguageExt.Prelude;

namespace Encina.ContractTests.Caching;

/// <summary>
/// Contract tests for <see cref="DistributedIdempotencyPipelineBehavior{TRequest, TResponse}"/> as an
/// <see cref="IPipelineBehavior{TRequest, TResponse}"/>: a repeated key replays the first result without running the
/// next step again, a missing key is rejected, and requests that opt out pass through untouched (#4660).
/// </summary>
[Trait("Category", "Contract")]
public sealed class DistributedIdempotencyPipelineBehaviorContractTests
{
    private sealed record IdempotentCommand(string Value) : IRequest<string>, IDistributedIdempotentRequest;

    private sealed record PlainCommand(string Value) : IRequest<string>;

    private static IRequestContext Context(string? idempotencyKey)
    {
        var context = Substitute.For<IRequestContext>();
        context.TenantId.Returns("tenant-1");
        context.IdempotencyKey.Returns(idempotencyKey);
        context.CorrelationId.Returns("corr-1");
        return context;
    }

    private static DistributedIdempotencyPipelineBehavior<TRequest, string> Behavior<TRequest>(FakeCacheProvider cache, bool enabled)
        where TRequest : IRequest<string>
        => new(
            cache,
            Options.Create(new CachingOptions { EnableDistributedIdempotency = enabled }),
            NullLogger<DistributedIdempotencyPipelineBehavior<TRequest, string>>.Instance);

    [Fact]
    public async Task Handle_RepeatedKeyAfterSuccess_ReplaysTheFirstResultWithoutRunningNextAgain()
    {
        using var cache = new FakeCacheProvider();
        var sut = Behavior<IdempotentCommand>(cache, enabled: true);
        var calls = 0;
        ValueTask<Either<EncinaError, string>> Next()
        {
            calls++;
            return ValueTask.FromResult(Right<EncinaError, string>("value"));
        }

        var first = await sut.Handle(new IdempotentCommand("a"), Context("key-1"), Next, CancellationToken.None);
        var second = await sut.Handle(new IdempotentCommand("a"), Context("key-1"), Next, CancellationToken.None);

        first.ShouldBeSuccess().ShouldBe("value");
        second.ShouldBeSuccess().ShouldBe("value");
        calls.ShouldBe(1);
    }

    [Fact]
    public async Task Handle_RepeatedKeyAfterFailure_ReplaysTheErrorCodeWithoutRunningNextAgain()
    {
        using var cache = new FakeCacheProvider();
        var sut = Behavior<IdempotentCommand>(cache, enabled: true);
        var calls = 0;
        ValueTask<Either<EncinaError, string>> Next()
        {
            calls++;
            return ValueTask.FromResult(Left<EncinaError, string>(EncinaErrors.Create("test.failed", "secret message")));
        }

        var first = await sut.Handle(new IdempotentCommand("a"), Context("key-1"), Next, CancellationToken.None);
        var second = await sut.Handle(new IdempotentCommand("a"), Context("key-1"), Next, CancellationToken.None);

        first.IsLeft.ShouldBeTrue();
        second.ShouldBeErrorWithCode("test.failed");
        calls.ShouldBe(1);
    }

    [Fact]
    public async Task Handle_DifferentKeys_EachRunTheNextStep()
    {
        using var cache = new FakeCacheProvider();
        var sut = Behavior<IdempotentCommand>(cache, enabled: true);
        var calls = 0;
        ValueTask<Either<EncinaError, string>> Next()
        {
            calls++;
            return ValueTask.FromResult(Right<EncinaError, string>("value"));
        }

        await sut.Handle(new IdempotentCommand("a"), Context("key-1"), Next, CancellationToken.None);
        await sut.Handle(new IdempotentCommand("a"), Context("key-2"), Next, CancellationToken.None);

        calls.ShouldBe(2);
    }

    [Fact]
    public async Task Handle_MissingKey_ReturnsMissingKeyErrorWithoutRunningNext()
    {
        using var cache = new FakeCacheProvider();
        var sut = Behavior<IdempotentCommand>(cache, enabled: true);
        var calls = 0;

        var result = await sut.Handle(
            new IdempotentCommand("a"),
            Context(idempotencyKey: null),
            () =>
            {
                calls++;
                return ValueTask.FromResult(Right<EncinaError, string>("value"));
            },
            CancellationToken.None);

        result.ShouldBeErrorWithCode("idempotency.missing_key");
        calls.ShouldBe(0);
    }

    [Fact]
    public async Task Handle_DisabledOrRequestWithoutMarker_AlwaysRunsTheNextStep()
    {
        using var cache = new FakeCacheProvider();
        var disabled = Behavior<IdempotentCommand>(cache, enabled: false);
        var plain = Behavior<PlainCommand>(cache, enabled: true);
        var calls = 0;
        ValueTask<Either<EncinaError, string>> Next()
        {
            calls++;
            return ValueTask.FromResult(Right<EncinaError, string>("value"));
        }

        await disabled.Handle(new IdempotentCommand("a"), Context("key-1"), Next, CancellationToken.None);
        await disabled.Handle(new IdempotentCommand("a"), Context("key-1"), Next, CancellationToken.None);
        await plain.Handle(new PlainCommand("a"), Context("key-1"), Next, CancellationToken.None);
        await plain.Handle(new PlainCommand("a"), Context("key-1"), Next, CancellationToken.None);

        calls.ShouldBe(4);
    }
}

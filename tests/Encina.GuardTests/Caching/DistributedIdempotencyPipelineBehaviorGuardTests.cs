using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Encina.GuardTests.Caching;

/// <summary>
/// Guard clause tests for <see cref="DistributedIdempotencyPipelineBehavior{TRequest, TResponse}"/>.
/// </summary>
public sealed class DistributedIdempotencyPipelineBehaviorGuardTests
{
    private readonly ICacheProvider _cacheProvider = Substitute.For<ICacheProvider>();
    private readonly IOptions<CachingOptions> _options = Options.Create(new CachingOptions());

    [Fact]
    public void Constructor_NullCacheProvider_ThrowsArgumentNullException()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            new DistributedIdempotencyPipelineBehavior<GuardCommand, string>(
                null!, _options, NullLogger<DistributedIdempotencyPipelineBehavior<GuardCommand, string>>.Instance));
        ex.ParamName.ShouldBe("cacheProvider");
    }

    [Fact]
    public void Constructor_NullOptions_ThrowsArgumentNullException()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            new DistributedIdempotencyPipelineBehavior<GuardCommand, string>(
                _cacheProvider, null!, NullLogger<DistributedIdempotencyPipelineBehavior<GuardCommand, string>>.Instance));
        ex.ParamName.ShouldBe("options");
    }

    [Fact]
    public void Constructor_NullLogger_ThrowsArgumentNullException()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            new DistributedIdempotencyPipelineBehavior<GuardCommand, string>(_cacheProvider, _options, null!));
        ex.ParamName.ShouldBe("logger");
    }

    [Fact]
    public void Constructor_NullTimeProvider_UsesTheSystemClock()
    {
        var sut = new DistributedIdempotencyPipelineBehavior<GuardCommand, string>(
            _cacheProvider, _options, NullLogger<DistributedIdempotencyPipelineBehavior<GuardCommand, string>>.Instance, null);

        sut.ShouldNotBeNull();
    }

    [Fact]
    public async Task Handle_NullRequest_ThrowsArgumentNullException()
    {
        var sut = CreateSut();

        var ex = await Should.ThrowAsync<ArgumentNullException>(async () =>
            await sut.Handle(null!, Substitute.For<IRequestContext>(), NextStep, CancellationToken.None));
        ex.ParamName.ShouldBe("request");
    }

    [Fact]
    public async Task Handle_NullContext_ThrowsArgumentNullException()
    {
        var sut = CreateSut();

        var ex = await Should.ThrowAsync<ArgumentNullException>(async () =>
            await sut.Handle(new GuardCommand(), null!, NextStep, CancellationToken.None));
        ex.ParamName.ShouldBe("context");
    }

    [Fact]
    public async Task Handle_NullNextStep_ThrowsArgumentNullException()
    {
        var sut = CreateSut();

        var ex = await Should.ThrowAsync<ArgumentNullException>(async () =>
            await sut.Handle(new GuardCommand(), Substitute.For<IRequestContext>(), null!, CancellationToken.None));
        ex.ParamName.ShouldBe("nextStep");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_BlankIdempotencyKey_ReturnsMissingKeyError(string? idempotencyKey)
    {
        var options = Options.Create(new CachingOptions { EnableDistributedIdempotency = true });
        var sut = new DistributedIdempotencyPipelineBehavior<GuardCommand, string>(
            _cacheProvider, options, NullLogger<DistributedIdempotencyPipelineBehavior<GuardCommand, string>>.Instance);
        var context = Substitute.For<IRequestContext>();
        context.IdempotencyKey.Returns(idempotencyKey);

        var result = await sut.Handle(new GuardCommand(), context, NextStep, CancellationToken.None);

        var error = result.Match<EncinaError>(_ => throw new InvalidOperationException("expected an error"), e => e);
        error.GetCode().IfNone("<none>").ShouldBe("idempotency.missing_key");
        error.GetCategory().ShouldBe(ErrorCategory.InvalidRequest);
    }

    [Fact]
    public async Task Handle_WhenTheKeyIsMissing_ReturnsTheMissingKeyError()
    {
        var sut = CreateEnabledSut();
        var context = Substitute.For<IRequestContext>();
        context.IdempotencyKey.Returns((string?)null);

        var result = await sut.Handle(new GuardCommand(), context, NextStep, CancellationToken.None);

        result.ShouldBeErrorWithCode("idempotency.missing_key");
    }

    [Fact]
    public async Task Handle_WhenTheHandlerFails_ReturnsTheFailureAndWritesTheInProgressAndTheCompletedEntry()
    {
        var sut = CreateEnabledSut();
        var context = Substitute.For<IRequestContext>();
        context.IdempotencyKey.Returns("key-1");
        context.TenantId.Returns("tenant-1");
        context.CorrelationId.Returns("corr-1");

        var result = await sut.Handle(
            new GuardCommand(),
            context,
            () => ValueTask.FromResult<Either<EncinaError, string>>(EncinaErrors.Create("guard.failure", ErrorCategory.Conflict, "m")),
            CancellationToken.None);

        result.ShouldBeErrorWithCode("guard.failure");
        _cacheProvider.ReceivedCalls().Count(call => call.GetMethodInfo().Name == nameof(ICacheProvider.SetAsync)).ShouldBe(2);
    }

    private static ValueTask<Either<EncinaError, string>> NextStep()
        => ValueTask.FromResult<Either<EncinaError, string>>("done");

    private DistributedIdempotencyPipelineBehavior<GuardCommand, string> CreateEnabledSut()
        => new(
            _cacheProvider,
            Options.Create(new CachingOptions { EnableDistributedIdempotency = true }),
            NullLogger<DistributedIdempotencyPipelineBehavior<GuardCommand, string>>.Instance);

    private DistributedIdempotencyPipelineBehavior<GuardCommand, string> CreateSut()
        => new(_cacheProvider, _options, NullLogger<DistributedIdempotencyPipelineBehavior<GuardCommand, string>>.Instance);

    public sealed record GuardCommand : IRequest<string>, IDistributedIdempotentRequest;
}

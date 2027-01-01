using Encina.OpenTelemetry.Behaviors;
using LanguageExt;
using NSubstitute;
using Shouldly;

namespace Encina.GuardTests.Infrastructure.OpenTelemetry;

/// <summary>
/// Guard tests for <see cref="MessagingEnricherPipelineBehavior{TRequest, TResponse}"/> argument validation.
/// </summary>
public sealed class MessagingEnricherPipelineBehaviorGuardTests
{
    private sealed record TestRequest : IRequest<string>;

    private readonly MessagingEnricherPipelineBehavior<TestRequest, string> _behavior = new();

    private static ValueTask<Either<EncinaError, string>> Next() => new("ok");

    [Fact]
    public async Task Handle_NullRequest_ThrowsArgumentNullException()
    {
        var ex = await Should.ThrowAsync<ArgumentNullException>(async () =>
            await _behavior.Handle(null!, Substitute.For<IRequestContext>(), Next, CancellationToken.None));

        ex.ParamName.ShouldBe("request");
    }

    [Fact]
    public async Task Handle_NullContext_ThrowsArgumentNullException()
    {
        var ex = await Should.ThrowAsync<ArgumentNullException>(async () =>
            await _behavior.Handle(new TestRequest(), null!, Next, CancellationToken.None));

        ex.ParamName.ShouldBe("context");
    }

    [Fact]
    public async Task Handle_NullNextStep_ThrowsArgumentNullException()
    {
        var ex = await Should.ThrowAsync<ArgumentNullException>(async () =>
            await _behavior.Handle(new TestRequest(), Substitute.For<IRequestContext>(), null!, CancellationToken.None));

        ex.ParamName.ShouldBe("nextStep");
    }
}

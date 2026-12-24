using Encina.Messaging.ContentRouter;
using LanguageExt;
using Shouldly;
using ContentRouterClass = Encina.Messaging.ContentRouter.ContentRouter;

namespace Encina.GuardTests.Messaging.ContentRouter;

/// <summary>
/// Guard clause tests for ContentRouter, ContentRouterBuilder, ContentRouteBuilder, and RouteDefinition.
/// </summary>
public class ContentRouterGuardTests
{
    #region ContentRouterOptions.MaxDegreeOfParallelism

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    [InlineData(int.MinValue)]
    public void MaxDegreeOfParallelism_OutOfRange_ThrowsArgumentOutOfRangeException(int value)
    {
        var options = new ContentRouterOptions();

        Action act = () => options.MaxDegreeOfParallelism = value;

        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("MaxDegreeOfParallelism");
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void MaxDegreeOfParallelism_InRange_IsStored(int value)
    {
        var options = new ContentRouterOptions { MaxDegreeOfParallelism = value };

        options.MaxDegreeOfParallelism.ShouldBe(value);
    }

    #endregion

    #region ContentRouter Constructor

    [Fact]
    public void ContentRouter_NullOptions_ThrowsArgumentNullException()
    {
        var logger = NullLogger<ContentRouterClass>.Instance;

        var act = () => new ContentRouterClass(null!, logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("options");
    }

    [Fact]
    public void ContentRouter_NullLogger_ThrowsArgumentNullException()
    {
        var options = new ContentRouterOptions();

        var act = () => new ContentRouterClass(options, null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    [Fact]
    public async Task ContentRouter_NullTimeProvider_RoutesWithTheSystemClock()
    {
        var router = new ContentRouterClass(
            new ContentRouterOptions(), NullLogger<ContentRouterClass>.Instance, timeProvider: null);
        var definition = ContentRouterBuilder.Create<TestMessage, string>()
            .When("only", _ => true)
            .RouteTo(_ => Either<EncinaError, string>.Right("ok"))
            .Build();
        var before = DateTime.UtcNow;

        var result = await router.RouteAsync(definition, new TestMessage());

        var routed = result.RightAsEnumerable().First().RouteResults.ShouldHaveSingleItem();
        routed.Result.ShouldBe("ok");
        routed.ExecutedAtUtc.ShouldBeGreaterThanOrEqualTo(before);
    }

    #endregion

    #region ContentRouter.RouteAsync

    [Fact]
    public async Task RouteAsync_UnitOverload_NullDefinition_ThrowsArgumentNullException()
    {
        var router = CreateRouter();

        var act = async () => await router.RouteAsync<TestMessage>(null!, new TestMessage());

        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("definition");
    }

    [Fact]
    public async Task RouteAsync_UnitOverload_NullMessage_ThrowsArgumentNullException()
    {
        var router = CreateRouter();
        var definition = ContentRouterBuilder.Create<TestMessage, Unit>()
            .When(_ => true)
            .RouteTo(_ => Either<EncinaError, Unit>.Right(Unit.Default))
            .Build();

        var act = async () => await router.RouteAsync<TestMessage>(definition, null!);

        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("message");
    }

    [Fact]
    public async Task RouteAsync_NullDefinition_ThrowsArgumentNullException()
    {
        var router = CreateRouter();

        var act = async () => await router.RouteAsync<TestMessage, string>(null!, new TestMessage());

        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("definition");
    }

    [Fact]
    public async Task RouteAsync_NullMessage_ThrowsArgumentNullException()
    {
        var router = CreateRouter();
        var definition = ContentRouterBuilder.Create<TestMessage, string>()
            .When(_ => true)
            .RouteTo(m => Either<EncinaError, string>.Right("ok"))
            .Build();

        var act = async () => await router.RouteAsync<TestMessage, string>(definition, null!);

        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("message");
    }

    [Fact]
    public async Task RouteAsync_ValidArguments_NoMatchWithDefaultRoute_ExecutesTheDefaultRoute()
    {
        var router = CreateRouter();
        var definition = ContentRouterBuilder.Create<TestMessage, string>()
            .When("never", _ => false)
            .RouteTo(_ => Either<EncinaError, string>.Right("matched"))
            .Default(_ => Either<EncinaError, string>.Right("fallback"))
            .Build();

        var result = await router.RouteAsync(definition, new TestMessage());

        var routed = result.RightAsEnumerable().First().RouteResults.ShouldHaveSingleItem();
        routed.Result.ShouldBe("fallback");
    }

    [Fact]
    public async Task RouteAsync_ValidArguments_NoMatchWithThrowOnNoMatch_ReturnsNoMatchingRouteError()
    {
        var router = new ContentRouterClass(
            new ContentRouterOptions { ThrowOnNoMatch = true },
            NullLogger<ContentRouterClass>.Instance);
        var definition = ContentRouterBuilder.Create<TestMessage, string>()
            .When("never", _ => false)
            .RouteTo(_ => Either<EncinaError, string>.Right("matched"))
            .Build();

        var result = await router.RouteAsync(definition, new TestMessage());

        result.IsLeft.ShouldBeTrue();
        result.LeftAsEnumerable().First().GetCode().IfNone(string.Empty)
            .ShouldBe(ContentRouterErrorCodes.NoMatchingRoute);
    }

    [Fact]
    public async Task RouteAsync_ValidArguments_HandlerThrows_ReturnsRouteExecutionFailedError()
    {
        var router = CreateRouter();
        var definition = ContentRouterBuilder.Create<TestMessage, string>()
            .When("boom", _ => true)
            .RouteTo((Func<TestMessage, Either<EncinaError, string>>)(_ => throw new InvalidOperationException("boom")))
            .Build();

        var result = await router.RouteAsync(definition, new TestMessage());

        result.IsLeft.ShouldBeTrue();
    }

    [Fact]
    public async Task RouteAsync_ValidArguments_HandlerCancelled_ReturnsRouterCancelledError()
    {
        var router = CreateRouter();
        var definition = ContentRouterBuilder.Create<TestMessage, string>()
            .When("cancel", _ => true)
            .RouteTo((Func<TestMessage, Either<EncinaError, string>>)(_ => throw new OperationCanceledException()))
            .Build();

        var result = await router.RouteAsync(definition, new TestMessage());

        result.IsLeft.ShouldBeTrue();
        result.LeftAsEnumerable().First().GetCode().IfNone(string.Empty)
            .ShouldBe(ContentRouterErrorCodes.RouterCancelled);
    }

    #endregion

    #region ContentRouterBuilder<TMessage, TResult>.When

    [Fact]
    public void When_NullCondition_ThrowsArgumentNullException()
    {
        var builder = ContentRouterBuilder.Create<TestMessage, string>();

        var act = () => builder.When((Func<TestMessage, bool>)null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("condition");
    }

    [Fact]
    public void When_Named_NullName_ThrowsArgumentException()
    {
        var builder = ContentRouterBuilder.Create<TestMessage, string>();

        var act = () => builder.When(null!, _ => true);

        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("name");
    }

    [Fact]
    public void When_Named_EmptyName_ThrowsArgumentException()
    {
        var builder = ContentRouterBuilder.Create<TestMessage, string>();

        var act = () => builder.When("", _ => true);

        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("name");
    }

    [Fact]
    public void When_Named_WhitespaceName_ThrowsArgumentException()
    {
        var builder = ContentRouterBuilder.Create<TestMessage, string>();

        var act = () => builder.When("   ", _ => true);

        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("name");
    }

    [Fact]
    public void When_Named_NullCondition_ThrowsArgumentNullException()
    {
        var builder = ContentRouterBuilder.Create<TestMessage, string>();

        var act = () => builder.When("route1", null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("condition");
    }

    #endregion

    #region ContentRouterBuilder<TMessage, TResult>.Default

    [Fact]
    public void Default_NullAsyncHandler_ThrowsArgumentNullException()
    {
        var builder = ContentRouterBuilder.Create<TestMessage, string>();

        var act = () => builder.Default(
            (Func<TestMessage, CancellationToken, ValueTask<Either<EncinaError, string>>>)null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("handler");
    }

    [Fact]
    public void Default_NullSyncHandler_ThrowsArgumentNullException()
    {
        var builder = ContentRouterBuilder.Create<TestMessage, string>();

        var act = () => builder.Default((Func<TestMessage, Either<EncinaError, string>>)null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("handler");
    }

    #endregion

    #region ContentRouterBuilder<TMessage, TResult>.Build

    [Fact]
    public void Build_NoRoutes_ThrowsInvalidOperationException()
    {
        var builder = ContentRouterBuilder.Create<TestMessage, string>();

        var act = () => builder.Build();

        Should.Throw<InvalidOperationException>(act);
    }

    #endregion

    #region ContentRouteBuilder<TMessage, TResult>.WithMetadata

    [Fact]
    public void WithMetadata_NullKey_ThrowsArgumentException()
    {
        var builder = ContentRouterBuilder.Create<TestMessage, string>();
        var routeBuilder = builder.When(_ => true);

        var act = () => routeBuilder.WithMetadata(null!, "value");

        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("key");
    }

    [Fact]
    public void WithMetadata_EmptyKey_ThrowsArgumentException()
    {
        var builder = ContentRouterBuilder.Create<TestMessage, string>();
        var routeBuilder = builder.When(_ => true);

        var act = () => routeBuilder.WithMetadata("", "value");

        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("key");
    }

    [Fact]
    public void WithMetadata_NullValue_ThrowsArgumentNullException()
    {
        var builder = ContentRouterBuilder.Create<TestMessage, string>();
        var routeBuilder = builder.When(_ => true);

        var act = () => routeBuilder.WithMetadata("key", null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("value");
    }

    #endregion

    #region ContentRouteBuilder<TMessage, TResult>.RouteTo

    [Fact]
    public void RouteTo_NullAsyncEitherHandler_ThrowsArgumentNullException()
    {
        var builder = ContentRouterBuilder.Create<TestMessage, string>();
        var routeBuilder = builder.When(_ => true);

        var act = () => routeBuilder.RouteTo(
            (Func<TestMessage, CancellationToken, ValueTask<Either<EncinaError, string>>>)null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("handler");
    }

    [Fact]
    public void RouteTo_NullSyncEitherHandler_ThrowsArgumentNullException()
    {
        var builder = ContentRouterBuilder.Create<TestMessage, string>();
        var routeBuilder = builder.When(_ => true);

        var act = () => routeBuilder.RouteTo((Func<TestMessage, Either<EncinaError, string>>)null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("handler");
    }

    [Fact]
    public void RouteTo_NullAsyncHandler_ThrowsArgumentNullException()
    {
        var builder = ContentRouterBuilder.Create<TestMessage, string>();
        var routeBuilder = builder.When(_ => true);

        var act = () => routeBuilder.RouteTo(
            (Func<TestMessage, CancellationToken, ValueTask<string>>)null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("handler");
    }

    [Fact]
    public void RouteTo_NullSyncHandler_ThrowsArgumentNullException()
    {
        var builder = ContentRouterBuilder.Create<TestMessage, string>();
        var routeBuilder = builder.When(_ => true);

        var act = () => routeBuilder.RouteTo((Func<TestMessage, string>)null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("handler");
    }

    #endregion

    #region RouteDefinition Constructor

    [Fact]
    public void RouteDefinition_NullName_ThrowsArgumentException()
    {
        var act = () => new RouteDefinition<TestMessage, string>(
            null!,
            _ => true,
            (_, _) => ValueTask.FromResult(Either<EncinaError, string>.Right("ok")));

        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("name");
    }

    [Fact]
    public void RouteDefinition_EmptyName_ThrowsArgumentException()
    {
        var act = () => new RouteDefinition<TestMessage, string>(
            "",
            _ => true,
            (_, _) => ValueTask.FromResult(Either<EncinaError, string>.Right("ok")));

        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("name");
    }

    [Fact]
    public void RouteDefinition_WhitespaceName_ThrowsArgumentException()
    {
        var act = () => new RouteDefinition<TestMessage, string>(
            "   ",
            _ => true,
            (_, _) => ValueTask.FromResult(Either<EncinaError, string>.Right("ok")));

        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("name");
    }

    [Fact]
    public void RouteDefinition_NullCondition_ThrowsArgumentNullException()
    {
        var act = () => new RouteDefinition<TestMessage, string>(
            "route1",
            null!,
            (_, _) => ValueTask.FromResult(Either<EncinaError, string>.Right("ok")));

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("condition");
    }

    [Fact]
    public void RouteDefinition_NullHandler_ThrowsArgumentNullException()
    {
        var act = () => new RouteDefinition<TestMessage, string>(
            "route1",
            _ => true,
            null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("handler");
    }

    #endregion

    #region Helpers

    private static ContentRouterClass CreateRouter()
    {
        return new ContentRouterClass(
            new ContentRouterOptions(),
            NullLogger<ContentRouterClass>.Instance);
    }

    public sealed class TestMessage
    {
        public string Value { get; set; } = "test";
    }

    #endregion
}

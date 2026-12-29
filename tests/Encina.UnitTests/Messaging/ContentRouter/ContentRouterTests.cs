using Encina.Messaging.ContentRouter;

using LanguageExt;

using Microsoft.Extensions.Logging.Abstractions;

using Shouldly;

using static LanguageExt.Prelude;

namespace Encina.UnitTests.Messaging.ContentRouter;

/// <summary>
/// Unit tests for <see cref="global::Encina.Messaging.ContentRouter.ContentRouter"/>.
/// </summary>
public sealed class ContentRouterTests
{
    private sealed record TestMessage(string Category, int Priority);

    #region Constructor

    [Fact]
    public void Constructor_WithNullOptions_ThrowsArgumentNullException()
    {
        // Arrange
        var logger = NullLogger<global::Encina.Messaging.ContentRouter.ContentRouter>.Instance;

        // Act & Assert
        Should.Throw<ArgumentNullException>(() => new global::Encina.Messaging.ContentRouter.ContentRouter(null!, logger));
    }

    [Fact]
    public void Constructor_WithNullLogger_ThrowsArgumentNullException()
    {
        // Arrange
        var options = new ContentRouterOptions();

        // Act & Assert
        Should.Throw<ArgumentNullException>(() => new global::Encina.Messaging.ContentRouter.ContentRouter(options, null!));
    }

    #endregion

    #region RouteAsync - Basic Routing

    [Fact]
    public async Task RouteAsync_WithNullDefinition_ThrowsArgumentNullException()
    {
        // Arrange
        var router = CreateRouter();
        var message = new TestMessage("A", 1);

        // Act & Assert
        await Should.ThrowAsync<ArgumentNullException>(
            () => router.RouteAsync<TestMessage, string>(null!, message).AsTask());
    }

    [Fact]
    public async Task RouteAsync_WithNullMessage_ThrowsArgumentNullException()
    {
        // Arrange
        var router = CreateRouter();
        var definition = CreateDefinition<TestMessage, string>();

        // Act & Assert
        await Should.ThrowAsync<ArgumentNullException>(
            () => router.RouteAsync(definition, (TestMessage)null!).AsTask());
    }

    [Fact]
    public async Task RouteAsync_WithMatchingRoute_ExecutesHandler()
    {
        // Arrange
        var router = CreateRouter();
        var definition = CreateDefinition<TestMessage, string>(
            routes:
            [
                CreateRoute<TestMessage, string>("CategoryA", m => m.Category == "A", _ => "Result A")
            ]);

        var message = new TestMessage("A", 1);

        // Act
        var result = await router.RouteAsync(definition, message);

        // Assert
        result.IsRight.ShouldBeTrue();
        var routerResult = result.RightAsEnumerable().First();
        routerResult.RouteResults.Count.ShouldBe(1);
        routerResult.RouteResults[0].Result.ShouldBe("Result A");
    }

    [Fact]
    public async Task RouteAsync_WithNoMatchingRouteAndDefaultRoute_UsesDefaultRoute()
    {
        // Arrange
        var router = CreateRouter();
        var defaultRoute = CreateRoute<TestMessage, string>("Default", _ => true, _ => "Default Result");
        var definition = CreateDefinition<TestMessage, string>(
            routes:
            [
                CreateRoute<TestMessage, string>("CategoryA", m => m.Category == "A", _ => "Result A")
            ],
            defaultRoute: defaultRoute);

        var message = new TestMessage("B", 1);

        // Act
        var result = await router.RouteAsync(definition, message);

        // Assert
        result.IsRight.ShouldBeTrue();
        var routerResult = result.RightAsEnumerable().First();
        routerResult.UsedDefaultRoute.ShouldBeTrue();
        routerResult.RouteResults.Count.ShouldBe(1);
        routerResult.RouteResults[0].Result.ShouldBe("Default Result");
    }

    [Fact]
    public async Task RouteAsync_WithNoMatchAndNoDefaultAndThrowOnNoMatchFalse_ReturnsEmptyResult()
    {
        // Arrange
        var options = new ContentRouterOptions { ThrowOnNoMatch = false };
        var router = CreateRouter(options);
        var definition = CreateDefinition<TestMessage, string>(
            routes:
            [
                CreateRoute<TestMessage, string>("CategoryA", m => m.Category == "A", _ => "Result A")
            ]);

        var message = new TestMessage("B", 1);

        // Act
        var result = await router.RouteAsync(definition, message);

        // Assert
        result.IsRight.ShouldBeTrue();
        var routerResult = result.RightAsEnumerable().First();
        routerResult.RouteResults.Count.ShouldBe(0);
        routerResult.HasMatches.ShouldBeFalse();
    }

    [Fact]
    public async Task RouteAsync_WithNoMatchAndNoDefaultAndThrowOnNoMatchTrue_ReturnsError()
    {
        // Arrange
        var options = new ContentRouterOptions { ThrowOnNoMatch = true };
        var router = CreateRouter(options);
        var definition = CreateDefinition<TestMessage, string>(
            routes:
            [
                CreateRoute<TestMessage, string>("CategoryA", m => m.Category == "A", _ => "Result A")
            ]);

        var message = new TestMessage("B", 1);

        // Act
        var result = await router.RouteAsync(definition, message);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = result.LeftAsEnumerable().First();
        error.GetCode().Match(
            code => code.ShouldBe(ContentRouterErrorCodes.NoMatchingRoute),
            () => throw new InvalidOperationException("Expected error code"));
    }

    #endregion

    #region RouteAsync - Multiple Routes

    [Fact]
    public async Task RouteAsync_WithAllowMultipleMatchesFalse_ExecutesOnlyFirstMatch()
    {
        // Arrange
        var options = new ContentRouterOptions { AllowMultipleMatches = false };
        var router = CreateRouter(options);
        var definition = CreateDefinition<TestMessage, string>(
            routes:
            [
                CreateRoute<TestMessage, string>("Route1", _ => true, _ => "Result 1"),
                CreateRoute<TestMessage, string>("Route2", _ => true, _ => "Result 2")
            ]);

        var message = new TestMessage("A", 1);

        // Act
        var result = await router.RouteAsync(definition, message);

        // Assert
        result.IsRight.ShouldBeTrue();
        var routerResult = result.RightAsEnumerable().First();
        routerResult.RouteResults.Count.ShouldBe(1);
        routerResult.RouteResults[0].RouteName.ShouldBe("Route1");
    }

    [Fact]
    public async Task RouteAsync_WithAllowMultipleMatchesTrue_ExecutesAllMatchingRoutes()
    {
        // Arrange
        var options = new ContentRouterOptions { AllowMultipleMatches = true, EvaluateInParallel = false };
        var router = CreateRouter(options);
        var definition = CreateDefinition<TestMessage, string>(
            routes:
            [
                CreateRoute<TestMessage, string>("Route1", _ => true, _ => "Result 1"),
                CreateRoute<TestMessage, string>("Route2", _ => true, _ => "Result 2"),
                CreateRoute<TestMessage, string>("Route3", m => m.Category == "X", _ => "Result 3")
            ]);

        var message = new TestMessage("A", 1);

        // Act
        var result = await router.RouteAsync(definition, message);

        // Assert
        result.IsRight.ShouldBeTrue();
        var routerResult = result.RightAsEnumerable().First();
        routerResult.RouteResults.Count.ShouldBe(2);
        routerResult.RouteResults[0].RouteName.ShouldBe("Route1");
        routerResult.RouteResults[1].RouteName.ShouldBe("Route2");
    }

    [Fact]
    public async Task RouteAsync_WithParallelExecution_ExecutesRoutesInParallel()
    {
        // Arrange
        var options = new ContentRouterOptions { AllowMultipleMatches = true, EvaluateInParallel = true, MaxDegreeOfParallelism = 2 };
        var router = CreateRouter(options);
        var definition = CreateDefinition<TestMessage, string>(
            routes:
            [
                CreateRoute<TestMessage, string>("Route1", _ => true, _ => "Result 1"),
                CreateRoute<TestMessage, string>("Route2", _ => true, _ => "Result 2")
            ]);

        var message = new TestMessage("A", 1);

        // Act
        var result = await router.RouteAsync(definition, message);

        // Assert
        result.IsRight.ShouldBeTrue();
        var routerResult = result.RightAsEnumerable().First();
        routerResult.RouteResults.Count.ShouldBe(2);
    }

    #endregion

    #region RouteAsync - Error Handling

    [Fact]
    public async Task RouteAsync_WhenRouteHandlerReturnsError_ReturnsError()
    {
        // Arrange
        var router = CreateRouter();
        var error = EncinaErrors.Create("TEST_ERROR", "Test error");
        var definition = CreateDefinition<TestMessage, string>(
            routes:
            [
                CreateRouteWithError<TestMessage, string>("Route1", _ => true, error)
            ]);

        var message = new TestMessage("A", 1);

        // Act
        var result = await router.RouteAsync(definition, message);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var resultError = result.LeftAsEnumerable().First();
        resultError.Message.ShouldContain("Test error");
    }

    [Fact]
    public async Task RouteAsync_WhenRouteHandlerThrowsException_ReturnsError()
    {
        // Arrange
        var router = CreateRouter();
        var definition = CreateDefinition<TestMessage, string>(
            routes:
            [
                CreateRouteWithException<TestMessage, string>("Route1", _ => true, new InvalidOperationException("Handler exception"))
            ]);

        var message = new TestMessage("A", 1);

        // Act
        var result = await router.RouteAsync(definition, message);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = result.LeftAsEnumerable().First();
        error.GetCode().Match(
            code => code.ShouldBe(ContentRouterErrorCodes.RouteExecutionFailed),
            () => throw new InvalidOperationException("Expected error code"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RouteAsync_WhenConditionThrows_WithLaterMatchingRoute_FailsAndRunsNoHandler(bool allowMultipleMatches)
    {
        // Arrange
        var handlersRun = 0;
        var laterEvaluations = 0;
        var router = CreateRouter(new ContentRouterOptions { AllowMultipleMatches = allowMultipleMatches, ThrowOnNoMatch = false });
        var definition = CreateDefinition<TestMessage, string>(
            routes:
            [
                CreateRoute<TestMessage, string>("Earlier", _ => allowMultipleMatches, _ => $"{++handlersRun}"),
                CreateRouteWithConditionException<TestMessage, string>("Broken", new InvalidOperationException("secret value")),
                CreateRoute<TestMessage, string>("Later", _ => ++laterEvaluations > 0, _ => $"{++handlersRun}")
            ]);

        // Act
        var result = await router.RouteAsync(definition, new TestMessage("A", 1));

        // Assert
        ShouldBeConditionFailure(result, "Broken", nameof(InvalidOperationException));
        handlersRun.ShouldBe(0);
        laterEvaluations.ShouldBe(0);
    }

    [Fact]
    public async Task RouteAsync_WhenConditionThrows_WithDefaultRoute_FailsAndRunsNoHandler()
    {
        // Arrange
        var handlersRun = 0;
        var router = CreateRouter();
        var definition = CreateDefinition<TestMessage, string>(
            routes:
            [
                CreateRouteWithConditionException<TestMessage, string>("Broken", new InvalidOperationException("secret value"))
            ],
            defaultRoute: CreateRoute<TestMessage, string>("Default", _ => true, _ => $"{++handlersRun}"));

        // Act
        var result = await router.RouteAsync(definition, new TestMessage("A", 1));

        // Assert
        ShouldBeConditionFailure(result, "Broken", nameof(InvalidOperationException));
        handlersRun.ShouldBe(0);
    }

    [Fact]
    public async Task RouteAsync_WhenConditionThrows_WithNoOtherRoute_Fails()
    {
        // Arrange
        var router = CreateRouter(new ContentRouterOptions { ThrowOnNoMatch = false });
        var definition = CreateDefinition<TestMessage, string>(
            routes:
            [
                CreateRouteWithConditionException<TestMessage, string>("Broken", new InvalidOperationException("secret value"))
            ]);

        // Act
        var result = await router.RouteAsync(definition, new TestMessage("A", 1));

        // Assert
        ShouldBeConditionFailure(result, "Broken", nameof(InvalidOperationException));
    }

    [Fact]
    public async Task RouteAsync_WhenConditionIsCancelledByTheCallersToken_ReturnsCancelled()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var router = CreateRouter();
        var definition = CreateDefinition<TestMessage, string>(
            routes:
            [
                CreateRouteWithConditionException<TestMessage, string>("Broken", new OperationCanceledException(cts.Token))
            ]);

        // Act
        var result = await router.RouteAsync(definition, new TestMessage("A", 1), cts.Token);

        // Assert
        var error = result.LeftAsEnumerable().First();
        error.GetCode().IfNone(string.Empty).ShouldBe(ContentRouterErrorCodes.RouterCancelled);
        error.GetCategory().ShouldBe(ErrorCategory.Cancelled);
    }

    [Fact]
    public async Task RouteAsync_WhenConditionThrowsAnotherExceptionWithACancelledToken_IsAConditionFailure()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var router = CreateRouter();
        var definition = CreateDefinition<TestMessage, string>(
            routes:
            [
                CreateRouteWithConditionException<TestMessage, string>("Broken", new InvalidOperationException("secret value"))
            ]);

        // Act
        var result = await router.RouteAsync(definition, new TestMessage("A", 1), cts.Token);

        // Assert
        ShouldBeConditionFailure(result, "Broken", nameof(InvalidOperationException));
    }

    [Fact]
    public async Task RouteAsync_WhenConditionThrowsCancellationWithoutACancelledToken_IsAConditionFailure()
    {
        // Arrange
        var router = CreateRouter();
        var definition = CreateDefinition<TestMessage, string>(
            routes:
            [
                CreateRouteWithConditionException<TestMessage, string>("Broken", new OperationCanceledException())
            ]);

        // Act
        var result = await router.RouteAsync(definition, new TestMessage("A", 1), CancellationToken.None);

        // Assert
        ShouldBeConditionFailure(result, "Broken", nameof(OperationCanceledException));
    }

    [Fact]
    public async Task RouteAsync_WhenDefaultRouteReturnsError_ReturnsError()
    {
        // Arrange
        var router = CreateRouter();
        var error = EncinaErrors.Create("DEFAULT_ERROR", "Default route error");
        var defaultRoute = CreateRouteWithError<TestMessage, string>("Default", _ => true, error);
        var definition = CreateDefinition<TestMessage, string>(
            routes:
            [
                CreateRoute<TestMessage, string>("Route1", m => m.Category == "X", _ => "Result")
            ],
            defaultRoute: defaultRoute);

        var message = new TestMessage("A", 1);

        // Act
        var result = await router.RouteAsync(definition, message);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var resultError = result.LeftAsEnumerable().First();
        resultError.Message.ShouldContain("Default route error");
    }

    [Fact]
    public async Task RouteAsync_WhenDefaultRouteThrowsException_ReturnsError()
    {
        // Arrange
        var router = CreateRouter();
        var defaultRoute = CreateRouteWithException<TestMessage, string>("Default", _ => true, new InvalidOperationException("Default failed"));
        var definition = CreateDefinition<TestMessage, string>(
            routes:
            [
                CreateRoute<TestMessage, string>("Route1", m => m.Category == "X", _ => "Result")
            ],
            defaultRoute: defaultRoute);

        var message = new TestMessage("A", 1);

        // Act
        var result = await router.RouteAsync(definition, message);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = result.LeftAsEnumerable().First();
        error.GetCode().Match(
            code => code.ShouldBe(ContentRouterErrorCodes.RouteExecutionFailed),
            () => throw new InvalidOperationException("Expected error code"));
    }

    [Fact]
    public async Task RouteAsync_WhenCancelled_ReturnsError()
    {
        // Arrange
        var router = CreateRouter();
        var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var definition = CreateDefinition<TestMessage, string>(
            routes:
            [
                CreateRoute<TestMessage, string>("Route1", _ => true, _ =>
                {
                    cts.Token.ThrowIfCancellationRequested();
                    return "Result";
                })
            ]);

        var message = new TestMessage("A", 1);

        // Act
        var result = await router.RouteAsync(definition, message, cts.Token);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = result.LeftAsEnumerable().First();
        error.GetCode().Match(
            code => code.ShouldBe(ContentRouterErrorCodes.RouterCancelled),
            () => throw new InvalidOperationException("Expected error code"));
    }

    [Fact]
    public async Task RouteAsync_WhenMatchedRouteThrowsHandlerTimeout_ReturnsRouteExecutionFailed()
    {
        // Arrange: OperationCanceledException from the handler while the caller's token is still live
        var router = CreateRouter();
        var definition = CreateDefinition<TestMessage, string>(
            routes:
            [
                CreateRouteWithException<TestMessage, string>(
                    "Route1",
                    _ => true,
                    new TaskCanceledException("handler timeout"))
            ]);

        var message = new TestMessage("A", 1);

        // Act
        var result = await router.RouteAsync(definition, message, CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = result.LeftAsEnumerable().First();
        error.GetCode().Match(
            code => code.ShouldBe(ContentRouterErrorCodes.RouteExecutionFailed),
            () => throw new InvalidOperationException("Expected error code"));
    }

    [Fact]
    public async Task RouteAsync_WhenDefaultRouteThrowsHandlerTimeout_ReturnsRouteExecutionFailed()
    {
        // Arrange: same handler timeout on the default route must produce the same code as the matched route
        var router = CreateRouter();
        var defaultRoute = CreateRouteWithException<TestMessage, string>(
            "Default",
            _ => true,
            new TaskCanceledException("handler timeout"));
        var definition = CreateDefinition<TestMessage, string>(defaultRoute: defaultRoute);

        var message = new TestMessage("A", 1);

        // Act
        var result = await router.RouteAsync(definition, message, CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = result.LeftAsEnumerable().First();
        error.GetCode().Match(
            code => code.ShouldBe(ContentRouterErrorCodes.RouteExecutionFailed),
            () => throw new InvalidOperationException("Expected error code"));
    }

    [Fact]
    public async Task RouteAsync_WhenDefaultRouteCancelledByCaller_ReturnsRouterCancelled()
    {
        // Arrange
        var router = CreateRouter();
        var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var defaultRoute = CreateRouteWithException<TestMessage, string>(
            "Default",
            _ => true,
            new OperationCanceledException(cts.Token));
        var definition = CreateDefinition<TestMessage, string>(defaultRoute: defaultRoute);

        var message = new TestMessage("A", 1);

        // Act
        var result = await router.RouteAsync(definition, message, cts.Token);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = result.LeftAsEnumerable().First();
        error.GetCode().Match(
            code => code.ShouldBe(ContentRouterErrorCodes.RouterCancelled),
            () => throw new InvalidOperationException("Expected error code"));
    }

    [Fact]
    public async Task RouteAsync_WhenMultipleRoutesAndFirstFails_StopsOnError()
    {
        // Arrange
        var options = new ContentRouterOptions { AllowMultipleMatches = true, EvaluateInParallel = false };
        var router = CreateRouter(options);
        var error = EncinaErrors.Create("FIRST_ERROR", "First route error");
        var definition = CreateDefinition<TestMessage, string>(
            routes:
            [
                CreateRouteWithError<TestMessage, string>("Route1", _ => true, error),
                CreateRoute<TestMessage, string>("Route2", _ => true, _ => "Result 2")
            ]);

        var message = new TestMessage("A", 1);

        // Act
        var result = await router.RouteAsync(definition, message);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var resultError = result.LeftAsEnumerable().First();
        resultError.Message.ShouldContain("First route error");
    }

    #endregion

    #region RouteAsync - Unit Overload

    [Fact]
    public async Task RouteAsync_UnitOverload_DelegatesToGenericOverload()
    {
        // Arrange
        var router = CreateRouter();
        var definition = CreateDefinition<TestMessage, Unit>(
            routes:
            [
                CreateRoute<TestMessage, Unit>("Route1", _ => true, _ => unit)
            ]);

        var message = new TestMessage("A", 1);

        // Act
        var result = await router.RouteAsync(definition, message);

        // Assert
        result.IsRight.ShouldBeTrue();
        var routerResult = result.RightAsEnumerable().First();
        routerResult.RouteResults.Count.ShouldBe(1);
    }

    #endregion

    #region RouteAsync - Parallel ordering (#3810)

    [Theory]
    [InlineData(0, 1, 2, 3)]
    [InlineData(3, 2, 1, 0)]
    [InlineData(2, 0, 3, 1)]
    public async Task RouteAsync_Parallel_ReturnsResultsInPriorityOrderWhateverTheCompletionOrder(params int[] releaseOrder)
    {
        var result = await RouteInReleaseOrderAsync(releaseOrder, failing: []);

        var routed = result.RightAsEnumerable().First();
        routed.RouteResults.Select(r => r.RouteName).ShouldBe(["Route0", "Route1", "Route2", "Route3"]);
        routed.RouteResults.Select(r => r.Result).ShouldBe([0, 1, 2, 3]);
    }

    [Theory]
    [InlineData(0, 1, 2, 3)]
    [InlineData(3, 2, 1, 0)]
    public async Task RouteAsync_Parallel_WithTwoFailures_ReturnsTheHigherPriorityError(params int[] releaseOrder)
    {
        var result = await RouteInReleaseOrderAsync(releaseOrder, failing: [1, 3]);

        result.LeftAsEnumerable().First().Message.ShouldBe("failed-1");
    }

    [Fact]
    public async Task RouteAsync_Parallel_RunsTheRemainingHandlersAfterOneFails()
    {
        var invoked = 0;
        var error = EncinaErrors.Create("TEST", "first failed");
        var definition = ContentRouterBuilder.Create<TestMessage, int>()
            .When(_ => true).RouteTo(_ => Left<EncinaError, int>(error))
            .When(_ => true).RouteTo(_ => Right<EncinaError, int>(++invoked))
            .Build();
        var router = CreateRouter(new ContentRouterOptions
        {
            AllowMultipleMatches = true,
            EvaluateInParallel = true,
            MaxDegreeOfParallelism = 1
        });

        var result = await router.RouteAsync(definition, new TestMessage("A", 1));

        result.IsLeft.ShouldBeTrue();
        invoked.ShouldBe(1);
    }

    // Holds every handler until all have started, then completes them one by one in releaseOrder.
    private static async Task<Either<EncinaError, ContentRouterResult<int>>> RouteInReleaseOrderAsync(
        int[] releaseOrder,
        int[] failing)
    {
        var count = releaseOrder.Length;

        // The release sources run continuations inline, so SetResult completes a route before the next release.
        var releases = Enumerable.Range(0, count).Select(_ => new TaskCompletionSource()).ToArray();
        var started = Enumerable.Range(0, count)
            .Select(_ => new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously))
            .ToArray();
        var builder = ContentRouterBuilder.Create<TestMessage, int>();

        async Task<Either<EncinaError, int>> HandleAsync(int index)
        {
            await releases[index].Task.ConfigureAwait(false);
            return failing.Contains(index)
                ? Left<EncinaError, int>(EncinaErrors.Create("TEST", $"failed-{index}"))
                : Right<EncinaError, int>(index);
        }

        for (var i = 0; i < count; i++)
        {
            var index = i;
            builder.When($"Route{index}", _ => true).WithPriority(index).RouteTo((_, _) =>
            {
                var pending = HandleAsync(index);
                started[index].SetResult();
                return new ValueTask<Either<EncinaError, int>>(pending);
            });
        }

        var router = CreateRouter(new ContentRouterOptions
        {
            AllowMultipleMatches = true,
            EvaluateInParallel = true,
            MaxDegreeOfParallelism = count
        });
        var routing = router.RouteAsync(builder.Build(), new TestMessage("A", 1)).AsTask();
        await Task.WhenAll(started.Select(s => s.Task)).WaitAsync(TimeSpan.FromSeconds(30));

        // On a pool thread (no synchronization context) so the continuations stay inline.
        await Task.Run(() =>
        {
            foreach (var index in releaseOrder)
            {
                releases[index].SetResult();
            }
        });

        return await routing.WaitAsync(TimeSpan.FromSeconds(30));
    }

    #endregion

    #region Helper Methods

    private static void ShouldBeConditionFailure(
        Either<EncinaError, ContentRouterResult<string>> result,
        string routeName,
        string exceptionType)
    {
        result.IsLeft.ShouldBeTrue();
        var error = result.LeftAsEnumerable().First();
        error.GetCode().IfNone(string.Empty).ShouldBe(ContentRouterErrorCodes.ConditionEvaluationFailed);
        error.GetCategory().ShouldBe(ErrorCategory.Internal);
        error.GetDetails()["routeName"].ShouldBe(routeName);
        error.GetDetails()["exceptionType"].ShouldBe(exceptionType);
        error.Message.ShouldNotContain("secret value");
        error.GetCause().IsNone.ShouldBeTrue();
    }

    private static global::Encina.Messaging.ContentRouter.ContentRouter CreateRouter(ContentRouterOptions? options = null)
    {
        return new global::Encina.Messaging.ContentRouter.ContentRouter(
            options ?? new ContentRouterOptions(),
            NullLogger<global::Encina.Messaging.ContentRouter.ContentRouter>.Instance);
    }

    private static BuiltContentRouterDefinition<TMessage, TResult> CreateDefinition<TMessage, TResult>(
        IReadOnlyList<RouteDefinition<TMessage, TResult>>? routes = null,
        RouteDefinition<TMessage, TResult>? defaultRoute = null)
        where TMessage : class
    {
        // Use reflection to access internal constructor
        var type = typeof(BuiltContentRouterDefinition<TMessage, TResult>);
        var constructor = type.GetConstructor(
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance,
            null,
            [typeof(IReadOnlyList<RouteDefinition<TMessage, TResult>>), typeof(RouteDefinition<TMessage, TResult>)],
            null);

        return (BuiltContentRouterDefinition<TMessage, TResult>)constructor!.Invoke([routes ?? [], defaultRoute]);
    }

    private static RouteDefinition<TMessage, TResult> CreateRoute<TMessage, TResult>(
        string name,
        Func<TMessage, bool> condition,
        Func<TMessage, TResult> handler)
        where TMessage : class
    {
        return new RouteDefinition<TMessage, TResult>(
            name,
            condition,
            (msg, _) => ValueTask.FromResult(Right<EncinaError, TResult>(handler(msg))),
            priority: 0);
    }

    private static RouteDefinition<TMessage, TResult> CreateRouteWithError<TMessage, TResult>(
        string name,
        Func<TMessage, bool> condition,
        EncinaError error)
        where TMessage : class
    {
        return new RouteDefinition<TMessage, TResult>(
            name,
            condition,
            (_, _) => ValueTask.FromResult(Left<EncinaError, TResult>(error)),
            priority: 0);
    }

    private static RouteDefinition<TMessage, TResult> CreateRouteWithException<TMessage, TResult>(
        string name,
        Func<TMessage, bool> condition,
        Exception exception)
        where TMessage : class
    {
        return new RouteDefinition<TMessage, TResult>(
            name,
            condition,
            (_, _) => throw exception,
            priority: 0);
    }

    private static RouteDefinition<TMessage, TResult> CreateRouteWithConditionException<TMessage, TResult>(
        string name,
        Exception exception)
        where TMessage : class
    {
        return new RouteDefinition<TMessage, TResult>(
            name,
            _ => throw exception,
            (_, _) => ValueTask.FromResult(Right<EncinaError, TResult>(default!)),
            priority: 0);
    }

    #endregion
}

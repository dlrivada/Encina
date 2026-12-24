using Encina.Dispatchers.Strategies;
using Encina.IdGeneration;
using Encina.IdGeneration.Configuration;
using Encina.IdGeneration.Generators;
using Encina.Modules.Isolation;
using Encina.Sharding;
using Encina.Sharding.Resharding;
using Encina.Sharding.Resharding.Phases;
using Encina.Sharding.Routing;
using Encina.UnitTests.Core.Identity;
using Encina.UnitTests.Sharding.Resharding;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.Core;

/// <summary>
/// Each case runs the real producer of an error of the core dispatchers, request identity, module isolation,
/// id generation or <c>EitherHelpers</c> and reads the declared category back with <c>GetCategory()</c>
/// (#3718, ADR-062).
/// </summary>
/// <remarks>
/// The identity refusals are produced by the public factories of <c>RequestIdentityErrors</c> (the scope factory
/// calls them with fixed arguments), <c>SequenceExhausted</c> and the <c>IdParseFailure</c> overload that takes
/// an exception have no caller, and <c>InvalidShardId</c> needs no producer: those are asserted through the real
/// public factory. Every other code is reached through its producer, including the id types, the Snowflake
/// generator and the resharding phases and orchestrator (#5296), which also assert the HTTP status and headers
/// of <see cref="ErrorCategoryHttp"/>.
/// </remarks>
public sealed class CoreErrorCategoryTests
{
    #region Helpers

    public sealed record CategoryFeed : IStreamRequest<int>;

    public sealed record CategoryNotification : INotification;

    private static ServiceProvider BuildProvider(Action<IServiceCollection> register)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEncina();
        register(services);
        return services.BuildServiceProvider(validateScopes: true);
    }

    private static EncinaError LeftOf<T>(Either<EncinaError, T> result)
    {
        result.IsLeft.ShouldBeTrue();
        EncinaError? error = null;
        _ = result.IfLeft(e => error = e);
        return (EncinaError)error!;
    }

    private static void AssertError(EncinaError error, string expectedCode, ErrorCategory expectedCategory)
    {
        error.GetCode().IfNone(string.Empty).ShouldBe(expectedCode);
        error.GetCategory().ShouldBe(expectedCategory);
    }

    private static void AssertLeft<T>(Either<EncinaError, T> result, string expectedCode, ErrorCategory expectedCategory) =>
        AssertError(LeftOf(result), expectedCode, expectedCategory);

    #endregion

    #region IdGenerationErrors

    private static string? Header(EncinaError error, string name) =>
        ErrorCategoryHttp.GetResponseHeaders(error, error.GetStatusCode())
            .Where(header => header.Key == name)
            .Select(header => header.Value)
            .SingleOrDefault();

    private static void AssertMapped(EncinaError error, string code, ErrorCategory category, int status)
    {
        AssertError(error, code, category);
        error.GetStatusCode().ShouldBe(status);
    }

    /// <summary>A clock that answers the given instants in order and then repeats the last one.</summary>
    private sealed class ScriptedClock(params DateTimeOffset[] instants) : TimeProvider
    {
        private int _next;

        public override DateTimeOffset GetUtcNow() => instants[Math.Min(_next++, instants.Length - 1)];
    }

    private static readonly DateTimeOffset Now = new(2025, 6, 1, 12, 0, 0, TimeSpan.Zero);

    private static Either<EncinaError, SnowflakeId> GenerateAfterDrift(long driftMs, long toleranceMs)
    {
        var clock = new ScriptedClock(Now, Now.AddMilliseconds(-driftMs), Now);
        var generator = new SnowflakeIdGenerator(new SnowflakeOptions { ClockDriftToleranceMs = toleranceMs }, clock);
        generator.Generate().IsRight.ShouldBeTrue();
        return generator.Generate();
    }

    [Theory]
    [InlineData(100, 5, 95, "1")]
    [InlineData(1500, 500, 1000, "1")]
    [InlineData(61_005, 5, 61_000, "61")]
    [InlineData(1006, 5, 1001, "2")]
    [InlineData(6, 5, 1, "1")]
    public void Snowflake_DriftBeyondTolerance_IsUnavailableWithTheRemainingWait(
        long driftMs, long toleranceMs, long expectedWaitMs, string expectedHeader)
    {
        var error = LeftOf(GenerateAfterDrift(driftMs, toleranceMs));

        AssertMapped(error, IdGenerationErrorCodes.ClockDriftDetected, ErrorCategory.Unavailable, 503);
        error.GetDetails()[EncinaErrorMetadataKeys.RetryAfter].ShouldBe(TimeSpan.FromMilliseconds(expectedWaitMs));
        Header(error, "Retry-After").ShouldBe(expectedHeader);
    }

    [Fact]
    public void Snowflake_DriftEqualToTolerance_IsAbsorbed() =>
        GenerateAfterDrift(5, 5).IsRight.ShouldBeTrue();

    [Theory]
    [InlineData(5, 5)]
    [InlineData(3, 5)]
    public void ClockDriftDetected_WithinTolerance_NeverAsksForANegativeWait(long driftMs, long toleranceMs)
    {
        var error = IdGenerationErrors.ClockDriftDetected(driftMs, toleranceMs);

        error.GetDetails()[EncinaErrorMetadataKeys.RetryAfter].ShouldBe(TimeSpan.Zero);
        Header(error, "Retry-After").ShouldBe("0");
    }

    [Fact]
    public void SequenceExhausted_IsUnavailableWithoutRetryAfter()
    {
        var error = IdGenerationErrors.SequenceExhausted(4095);

        AssertMapped(error, IdGenerationErrorCodes.SequenceExhausted, ErrorCategory.Unavailable, 503);
        error.GetDetails().ContainsKey(EncinaErrorMetadataKeys.RetryAfter).ShouldBeFalse();
        Header(error, "Retry-After").ShouldBeNull();
    }

    [Fact]
    public void InvalidShardId_IsInternal() =>
        AssertError(IdGenerationErrors.InvalidShardId("x", "bad"), IdGenerationErrorCodes.InvalidShardId, ErrorCategory.Internal);

    public static TheoryData<string> IdTypes => ["Snowflake", "Ulid", "UuidV7", "ShardPrefixed"];

    private static EncinaError ParseError(string idType) => idType switch
    {
        "Snowflake" => LeftOf(SnowflakeId.TryParseEither("abc")),
        "Ulid" => LeftOf(UlidId.TryParseEither("abc")),
        "UuidV7" => LeftOf(UuidV7Id.TryParseEither("abc")),
        "ShardPrefixed" => LeftOf(ShardPrefixedId.TryParseEither("abc")),
        _ => throw new ArgumentOutOfRangeException(nameof(idType), idType, null),
    };

    [Theory]
    [MemberData(nameof(IdTypes))]
    public void TryParseEither_OfAnInvalidString_IsValidation(string idType) =>
        AssertMapped(ParseError(idType), IdGenerationErrorCodes.IdParseFailure, ErrorCategory.Validation, 400);

    [Fact]
    public void IdParseFailure_WithException_IsValidation()
    {
        var error = IdGenerationErrors.IdParseFailure("x", "SnowflakeId", new FormatException("bad"));

        AssertMapped(error, IdGenerationErrorCodes.IdParseFailure, ErrorCategory.Validation, 400);
        error.Message.ShouldBe("Failed to parse 'x' as SnowflakeId: bad");
    }

    #endregion

    #region Resharding

    [Fact]
    public async Task Planning_WithIdenticalTopologies_IsValidation()
    {
        var rebalancer = Substitute.For<IShardRebalancer>();
        rebalancer.CalculateAffectedKeyRanges(Arg.Any<ShardTopology>(), Arg.Any<ShardTopology>())
            .Returns(new List<AffectedKeyRange>());
        var phase = new PlanningPhase(rebalancer, Substitute.For<IReshardingServices>());
        var topology = ReshardingTestBuilders.CreateTopology();

        var error = LeftOf(await phase.GeneratePlanAsync(new ReshardingRequest(topology, topology)));

        AssertMapped(error, ReshardingErrorCodes.TopologiesIdentical, ErrorCategory.Validation, 400);
    }

    [Fact]
    public async Task Cutover_VetoedByThePredicate_IsConflict()
    {
        var logger = Substitute.For<ILogger>();
        var executor = new ReshardingPhaseExecutor(Substitute.For<IReshardingStateStore>(), logger);
        var options = new ReshardingOptions { OnCutoverStarting = (_, _) => Task.FromResult(false) };
        var state = ReshardingTestBuilders.CreateState() with { LastCompletedPhase = ReshardingPhase.Verifying };
        var context = new PhaseContext(
            state.Id, state.Plan, options, state.Progress, Checkpoint: null, Substitute.For<IReshardingServices>());
        var phases = new Dictionary<ReshardingPhase, IReshardingPhase>
        {
            [ReshardingPhase.CuttingOver] = new CuttingOverPhase(logger, Substitute.For<IShardTopologyProvider>()),
        };

        var error = LeftOf(await executor.ExecuteAllPhasesAsync(state, phases, context, options));

        AssertMapped(error, ReshardingErrorCodes.CutoverAborted, ErrorCategory.Conflict, 409);
    }

    [Fact]
    public async Task Rollback_WithoutMetadata_IsConflict()
    {
        var orchestrator = new ReshardingOrchestrator(
            Substitute.For<IShardRebalancer>(),
            Substitute.For<IShardTopologyProvider>(),
            Substitute.For<IReshardingStateStore>(),
            Substitute.For<IReshardingServices>(),
            new ReshardingOptions(),
            Substitute.For<ILogger<ReshardingOrchestrator>>());

        var error = LeftOf(await orchestrator.RollbackAsync(ReshardingTestBuilders.CreateResult()));

        AssertMapped(error, ReshardingErrorCodes.RollbackNotAvailable, ErrorCategory.Conflict, 409);
    }

    #endregion

    #region RequestIdentityErrors

    public static TheoryData<string, ErrorCategory> IdentityCases => new()
    {
        { RequestIdentityErrorCodes.ScopeConflict, ErrorCategory.Forbidden },
        { RequestIdentityErrorCodes.TenantConflict, ErrorCategory.Forbidden },
        { RequestIdentityErrorCodes.InboundTenantConflict, ErrorCategory.Forbidden },
        { RequestIdentityErrorCodes.ConflictingTenantClaims, ErrorCategory.Forbidden },
        { RequestIdentityErrorCodes.ConflictingSubjectClaims, ErrorCategory.Forbidden },
        { RequestIdentityErrorCodes.MissingSubjectClaim, ErrorCategory.Forbidden },
        { RequestIdentityErrorCodes.MalformedSubjectClaim, ErrorCategory.Forbidden },
        { RequestIdentityErrorCodes.ReservedSubjectClaim, ErrorCategory.Forbidden },
        { RequestIdentityErrorCodes.UnknownServiceIdentity, ErrorCategory.Internal },
        { RequestIdentityErrorCodes.ReservedServiceIdentity, ErrorCategory.Internal },
        { RequestIdentityErrorCodes.UnsupportedAccessor, ErrorCategory.Internal },
        { RequestIdentityErrorCodes.InvalidPersistedIdentity, ErrorCategory.Internal },
    };

    private static EncinaError IdentityError(string code) => code switch
    {
        RequestIdentityErrorCodes.ScopeConflict => RequestIdentityErrors.ScopeConflict(IdentityKind.User, IdentityKind.Service),
        RequestIdentityErrorCodes.TenantConflict => RequestIdentityErrors.TenantConflict(IdentityKind.User, IdentityKind.Service),
        RequestIdentityErrorCodes.InboundTenantConflict => RequestIdentityErrors.InboundTenantConflict(),
        RequestIdentityErrorCodes.ConflictingTenantClaims => RequestIdentityErrors.ConflictingTenantClaims(),
        RequestIdentityErrorCodes.ConflictingSubjectClaims => RequestIdentityErrors.ConflictingSubjectClaims(),
        RequestIdentityErrorCodes.MissingSubjectClaim => RequestIdentityErrors.MissingSubjectClaim(),
        RequestIdentityErrorCodes.MalformedSubjectClaim => RequestIdentityErrors.MalformedSubjectClaim(),
        RequestIdentityErrorCodes.ReservedSubjectClaim => RequestIdentityErrors.ReservedSubjectClaim(),
        RequestIdentityErrorCodes.UnknownServiceIdentity => RequestIdentityErrors.UnknownServiceIdentity("svc"),
        RequestIdentityErrorCodes.ReservedServiceIdentity => RequestIdentityErrors.ReservedServiceIdentity("encina.x"),
        RequestIdentityErrorCodes.UnsupportedAccessor => RequestIdentityErrors.UnsupportedAccessor(),
        RequestIdentityErrorCodes.InvalidPersistedIdentity => RequestIdentityErrors.InvalidPersistedIdentity("reason"),
        _ => throw new ArgumentOutOfRangeException(nameof(code), code, null),
    };

    [Theory]
    [MemberData(nameof(IdentityCases))]
    public void IdentityError_DeclaresItsCategory(string code, ErrorCategory expected) =>
        AssertError(IdentityError(code), code, expected);

    [Fact]
    public async Task ScopeFactory_WithACancelledToken_ReturnsRequestCancelledAsCancelled()
    {
        var host = new ScopeTestHost();
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var result = await host.Factory.RunAsServiceAsync(
            ScopeTestHost.Job,
            (_, _) => Task.FromResult(Right<EncinaError, int>(1)),
            cancellationToken: cts.Token);

        AssertLeft(result, EncinaErrorCodes.RequestCancelled, ErrorCategory.Cancelled);
    }

    [Fact]
    public async Task ScopeFactory_WithAnUndeclaredService_ReturnsUnknownServiceIdentityAsInternal()
    {
        var host = new ScopeTestHost();

        var result = await host.Factory.RunAsServiceAsync(
            "not-declared",
            (_, _) => Task.FromResult(Right<EncinaError, int>(1)));

        AssertLeft(result, RequestIdentityErrorCodes.UnknownServiceIdentity, ErrorCategory.Internal);
    }

    #endregion

    #region ModuleIsolationViolationException

    [Fact]
    public void ModuleIsolationViolation_ToEncinaError_IsInternal()
    {
        var exception = new ModuleIsolationViolationException("orders", ["billing"], ["orders"]);

        var error = exception.ToEncinaError();

        AssertError(error, ModuleIsolationViolationException.ErrorCode, ErrorCategory.Internal);
    }

    [Fact]
    public void ModuleIsolationViolation_FromValidationResult_IsInternalAndKeepsTheSchemas()
    {
        var validation = SchemaAccessValidationResult.Failure(
            new System.Collections.Generic.HashSet<string> { "billing" },
            new System.Collections.Generic.HashSet<string> { "billing" },
            new System.Collections.Generic.HashSet<string> { "orders" });

        var exception = new ModuleIsolationViolationException("orders", validation);

        exception.UnauthorizedSchemas.ShouldBe(["billing"]);
        AssertError(exception.ToEncinaError(), ModuleIsolationViolationException.ErrorCode, ErrorCategory.Internal);
    }

    #endregion

    #region EitherHelpers

    private const string HelperCode = "test.helper_failed";

    [Fact]
    public async Task TryAsync_Success_ReturnsTheValueOfEveryOverload()
    {
        (await EitherHelpers.TryAsync(() => Task.CompletedTask, HelperCode)).IsRight.ShouldBeTrue();
        (await EitherHelpers.TryAsync(() => Task.CompletedTask, HelperCode, "context")).IsRight.ShouldBeTrue();
        (await EitherHelpers.TryAsync(() => Task.FromResult(1), HelperCode)).IsRight.ShouldBeTrue();
        (await EitherHelpers.TryAsync(() => Task.FromResult(1), HelperCode, "context")).IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task TryAsync_Void_ClassifiesTheFailureAsInternal() =>
        AssertLeft(
            await EitherHelpers.TryAsync(() => Task.FromException(new InvalidOperationException("x")), HelperCode),
            HelperCode,
            ErrorCategory.Internal);

    [Fact]
    public async Task TryAsync_VoidWithMessage_ClassifiesTheFailureAsInternal() =>
        AssertLeft(
            await EitherHelpers.TryAsync(() => Task.FromException(new InvalidOperationException("x")), HelperCode, "context"),
            HelperCode,
            ErrorCategory.Internal);

    [Fact]
    public async Task TryAsync_Value_ClassifiesTheFailureAsInternal() =>
        AssertLeft(
            await EitherHelpers.TryAsync(() => Task.FromException<int>(new InvalidOperationException("x")), HelperCode),
            HelperCode,
            ErrorCategory.Internal);

    [Fact]
    public async Task TryAsync_ValueWithMessage_ClassifiesTheFailureAsInternal() =>
        AssertLeft(
            await EitherHelpers.TryAsync(() => Task.FromException<int>(new InvalidOperationException("x")), HelperCode, "context"),
            HelperCode,
            ErrorCategory.Internal);

    [Fact]
    public async Task TryAsync_Cancellation_IsNotCategorizedAndPropagates()
    {
        var cancelled = new OperationCanceledException();

        await Should.ThrowAsync<OperationCanceledException>(
            () => EitherHelpers.TryAsync(() => Task.FromException(cancelled), HelperCode));
        await Should.ThrowAsync<OperationCanceledException>(
            () => EitherHelpers.TryAsync(() => Task.FromException(cancelled), HelperCode, "context"));
        await Should.ThrowAsync<OperationCanceledException>(
            () => EitherHelpers.TryAsync(() => Task.FromException<int>(cancelled), HelperCode));
        await Should.ThrowAsync<OperationCanceledException>(
            () => EitherHelpers.TryAsync(() => Task.FromException<int>(cancelled), HelperCode, "context"));
    }

    [Fact]
    public async Task TryAsync_NullOperation_ThrowsInsteadOfBecomingAnError()
    {
        await Should.ThrowAsync<ArgumentNullException>(
            () => EitherHelpers.TryAsync((Func<Task>)null!, HelperCode));
        await Should.ThrowAsync<ArgumentNullException>(
            () => EitherHelpers.TryAsync((Func<Task>)null!, HelperCode, "context"));
        await Should.ThrowAsync<ArgumentNullException>(
            () => EitherHelpers.TryAsync((Func<Task<int>>)null!, HelperCode));
        await Should.ThrowAsync<ArgumentNullException>(
            () => EitherHelpers.TryAsync((Func<Task<int>>)null!, HelperCode, "context"));
    }

    // Only the argument check throws: a guard exception raised inside the operation is still captured.
    [Fact]
    public async Task TryAsync_GuardExceptionInsideTheOperation_BecomesAnInternalLeft()
    {
        var failure = new ArgumentNullException("inner");

        AssertLeft(
            await EitherHelpers.TryAsync(() => Task.FromException(failure), HelperCode),
            HelperCode,
            ErrorCategory.Internal);
        AssertLeft(
            await EitherHelpers.TryAsync(() => Task.FromException(failure), HelperCode, "context"),
            HelperCode,
            ErrorCategory.Internal);
        AssertLeft(
            await EitherHelpers.TryAsync(() => Task.FromException<int>(failure), HelperCode),
            HelperCode,
            ErrorCategory.Internal);
        AssertLeft(
            await EitherHelpers.TryAsync(() => Task.FromException<int>(failure), HelperCode, "context"),
            HelperCode,
            ErrorCategory.Internal);
    }

    #endregion

    #region Dispatchers

    [Fact]
    public async Task Stream_WithoutAHandler_ReportsHandlerMissingAsInternal()
    {
        await using var provider = BuildProvider(_ => { });
        using var scope = provider.CreateScope();
        var encina = scope.ServiceProvider.GetRequiredService<IEncina>();

        var results = new List<Either<EncinaError, int>>();
        await foreach (var item in encina.Stream(new CategoryFeed(), CancellationToken.None))
        {
            results.Add(item);
        }

        results.Count.ShouldBe(1);
        AssertLeft(results[0], EncinaErrorCodes.HandlerMissing, ErrorCategory.Internal);
    }

    #endregion

    #region Request and notification dispatchers

    public sealed record CancelledRequest : IRequest<int>;

    public sealed record MissingHandleNotification : INotification;

    public sealed class AnsweringRequestHandler : IRequestHandler<CancelledRequest, int>
    {
        public Task<Either<EncinaError, int>> Handle(CancelledRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(Right<EncinaError, int>(1));
    }

    // PipelineBuilder converts a cancelled handler into encina.handler.cancelled and a cancelled behavior into
    // encina.behavior.cancelled, so the dispatcher's own catch is reached by a step whose construction is cancelled
    // while the pipeline is built.
    public sealed class CancellingBehavior : IPipelineBehavior<CancelledRequest, int>
    {
        public CancellingBehavior() => throw new OperationCanceledException();

        public ValueTask<Either<EncinaError, int>> Handle(
            CancelledRequest request,
            IRequestContext context,
            RequestHandlerCallback<int> nextStep,
            CancellationToken cancellationToken) =>
            nextStep();
    }

    public sealed class CancellingNotificationHandler : INotificationHandler<CategoryNotification>
    {
        public Task<Either<EncinaError, Unit>> Handle(CategoryNotification notification, CancellationToken cancellationToken) =>
            throw new OperationCanceledException(cancellationToken);
    }

    public sealed class ThrowingNotificationHandler : INotificationHandler<CategoryNotification>
    {
        public Task<Either<EncinaError, Unit>> Handle(CategoryNotification notification, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("The handler is broken.");
    }

    public sealed class ExplicitOnlyNotificationHandler : INotificationHandler<MissingHandleNotification>
    {
        // An explicit implementation exposes no public method named Handle, so the dispatcher finds none.
        Task<Either<EncinaError, Unit>> INotificationHandler<MissingHandleNotification>.Handle(
            MissingHandleNotification notification,
            CancellationToken cancellationToken) =>
            Task.FromResult(Right<EncinaError, Unit>(Unit.Default));
    }

    [Fact]
    public async Task Send_WhenTheDispatchIsCancelled_ReportsRequestCancelledAsCancelled()
    {
        var metrics = Substitute.For<IEncinaMetrics>();
        await using var provider = BuildProvider(services =>
        {
            services.AddSingleton(metrics);
            services.AddScoped<IRequestHandler<CancelledRequest, int>, AnsweringRequestHandler>();
            services.AddScoped<IPipelineBehavior<CancelledRequest, int>, CancellingBehavior>();
        });
        using var scope = provider.CreateScope();
        var encina = scope.ServiceProvider.GetRequiredService<IEncina>();
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var result = await encina.Send(new CancelledRequest(), cts.Token);

        AssertLeft(result, EncinaErrorCodes.RequestCancelled, ErrorCategory.Cancelled);
        var error = LeftOf(result);
        error.Message.ShouldBe("The CancelledRequest request was cancelled.");
        error.GetDetails()["handler"].ShouldBe(typeof(AnsweringRequestHandler).FullName);
        error.GetDetails()["stage"].ShouldBe("request");
        metrics.Received(1).TrackFailure("request", nameof(CancelledRequest), Arg.Any<TimeSpan>(), EncinaErrorCodes.RequestCancelled);
    }

    [Fact]
    public async Task Send_WhenTheRegisteredHandlerHasTheWrongType_ReportsTheMismatch()
    {
        var metrics = Substitute.For<IEncinaMetrics>();
        await using var provider = BuildProvider(services =>
        {
            services.AddSingleton(metrics);
            services.Add(new ServiceDescriptor(typeof(IRequestHandler<CancelledRequest, int>), _ => new object(), ServiceLifetime.Transient));
        });
        using var scope = provider.CreateScope();
        var encina = scope.ServiceProvider.GetRequiredService<IEncina>();

        var result = await encina.Send(new CancelledRequest(), CancellationToken.None);

        AssertLeft(result, EncinaErrorCodes.RequestHandlerTypeMismatch, ErrorCategory.Internal);
        metrics.Received(1).TrackFailure("request", nameof(CancelledRequest), Arg.Any<TimeSpan>(), EncinaErrorCodes.RequestHandlerTypeMismatch);
    }

    [Fact]
    public async Task Publish_WhenAHandlerIsCancelled_ReportsNotificationCancelledAsCancelled()
    {
        await using var provider = BuildProvider(services =>
            services.AddScoped<INotificationHandler<CategoryNotification>, CancellingNotificationHandler>());
        using var scope = provider.CreateScope();
        var encina = scope.ServiceProvider.GetRequiredService<IEncina>();
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var result = await encina.Publish(new CategoryNotification(), cts.Token);

        AssertLeft(result, EncinaErrorCodes.NotificationCancelled, ErrorCategory.Cancelled);
        var error = LeftOf(result);
        error.Message.ShouldBe("Notification handler CancellingNotificationHandler was cancelled while processing CategoryNotification.");
        error.GetDetails()["stage"].ShouldBe("handler");
    }

    [Fact]
    public async Task Publish_WhenAHandlerThrows_ReportsNotificationExceptionAsInternal()
    {
        await using var provider = BuildProvider(services =>
            services.AddScoped<INotificationHandler<CategoryNotification>, ThrowingNotificationHandler>());
        using var scope = provider.CreateScope();
        var encina = scope.ServiceProvider.GetRequiredService<IEncina>();

        var result = await encina.Publish(new CategoryNotification(), CancellationToken.None);

        AssertLeft(result, EncinaErrorCodes.NotificationException, ErrorCategory.Internal);
        LeftOf(result).GetDetails()["exception_type"].ShouldBe(typeof(InvalidOperationException).FullName);
    }

    [Fact]
    public async Task Publish_WhenAHandlerExposesNoHandleMethod_ReportsNotificationMissingHandleAsInternal()
    {
        await using var provider = BuildProvider(services =>
            services.AddScoped<INotificationHandler<MissingHandleNotification>, ExplicitOnlyNotificationHandler>());
        using var scope = provider.CreateScope();
        var encina = scope.ServiceProvider.GetRequiredService<IEncina>();

        var result = await encina.Publish(new MissingHandleNotification(), CancellationToken.None);

        AssertLeft(result, EncinaErrorCodes.NotificationMissingHandle, ErrorCategory.Internal);
    }

    #endregion

    #region ParallelWhenAllDispatchStrategy

    private static readonly object FirstHandler = new();
    private static readonly object SecondHandler = new();

    private static Task<Either<EncinaError, Unit>> Succeeds() => Task.FromResult(Right<EncinaError, Unit>(Unit.Default));

    [Fact]
    public async Task ParallelWhenAll_WhenAHandlerIsCancelled_ReportsNotificationCancelledAsCancelled()
    {
        using var cts = new CancellationTokenSource();
        var strategy = new ParallelWhenAllDispatchStrategy();

        var result = await strategy.DispatchAsync<CategoryNotification>(
            [FirstHandler, SecondHandler],
            new CategoryNotification(),
            (handler, _, ct) =>
            {
                // The second handler cancels: the first task has already taken its slot, and a task that starts
                // after the cancellation would fail at the semaphore, outside the strategy's catch.
                if (!ReferenceEquals(handler, SecondHandler))
                {
                    return Succeeds();
                }

                cts.Cancel();
                throw new OperationCanceledException(ct);
            },
            cts.Token);

        AssertLeft(result, EncinaErrorCodes.NotificationCancelled, ErrorCategory.Cancelled);
    }

    [Fact]
    public async Task ParallelWhenAll_WhenAHandlerThrows_ReportsNotificationExceptionAsInternal()
    {
        var strategy = new ParallelWhenAllDispatchStrategy();

        var result = await strategy.DispatchAsync<CategoryNotification>(
            [FirstHandler, SecondHandler],
            new CategoryNotification(),
            (handler, _, _) => ReferenceEquals(handler, FirstHandler)
                ? throw new InvalidOperationException("boom")
                : Succeeds(),
            CancellationToken.None);

        AssertLeft(result, EncinaErrorCodes.NotificationException, ErrorCategory.Internal);
    }

    [Fact]
    public async Task ParallelWhenAll_WhenSeveralHandlersFail_ReportsNotificationMultipleFailuresAsInternal()
    {
        var strategy = new ParallelWhenAllDispatchStrategy();

        var result = await strategy.DispatchAsync<CategoryNotification>(
            [FirstHandler, SecondHandler],
            new CategoryNotification(),
            (_, _, _) => Task.FromResult(Left<EncinaError, Unit>(EncinaErrors.Create("test.failed", ErrorCategory.Conflict, "failed"))),
            CancellationToken.None);

        AssertLeft(result, EncinaErrorCodes.NotificationMultipleFailures, ErrorCategory.Internal);
    }

    #endregion
}

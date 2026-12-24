using Encina.Sharding;
using Encina.Sharding.Resharding;
using Encina.Sharding.Resharding.Phases;
using Encina.Sharding.Routing;
using Microsoft.Extensions.Logging.Abstractions;

namespace Encina.GuardTests.Core;

/// <summary>
/// Guard tests for the methods #5296 touches: the id generation error factories check no argument, so their tests
/// pin the accepted inputs; the resharding planning phase and phase executor reject null arguments and accept the
/// inputs that end in a categorized error.
/// </summary>
public sealed class HeldCoreErrorCategoryGuardTests
{
    private static PlanningPhase Planning(IShardRebalancer? rebalancer = null) =>
        new(rebalancer ?? Substitute.For<IShardRebalancer>(), Substitute.For<IReshardingServices>());

    private static ReshardingState State(ReshardingPhase? lastCompleted = null) =>
        new(
            Guid.NewGuid(),
            ReshardingPhase.CuttingOver,
            new ReshardingPlan(Guid.NewGuid(), [], new EstimatedResources(0, 0, TimeSpan.Zero)),
            new ReshardingProgress(Guid.NewGuid(), ReshardingPhase.CuttingOver, 0, new Dictionary<string, ShardMigrationProgress>()),
            lastCompleted,
            DateTime.UnixEpoch,
            null);

    private static PhaseContext Context(ReshardingState state, ReshardingOptions options) =>
        new(state.Id, state.Plan, options, state.Progress, null, Substitute.For<IReshardingServices>());

    private static ReshardingPhaseExecutor Executor() =>
        new(Substitute.For<IReshardingStateStore>(), NullLogger.Instance);

    private static string CodeOf<T>(LanguageExt.Either<EncinaError, T> result) =>
        result.Match(Right: _ => string.Empty, Left: error => error.GetCode().IfNone(string.Empty));

    #region IdGenerationErrors

    [Fact]
    public void IdParseFailure_NullValue_IsAccepted()
    {
        var error = IdGenerationErrors.IdParseFailure(null, "SnowflakeId");

        error.Message.ShouldContain("(null)");
        error.GetCategory().ShouldBe(ErrorCategory.Validation);
    }

    [Fact]
    public void IdParseFailure_WithException_NullValue_IsAccepted()
    {
        var error = IdGenerationErrors.IdParseFailure(null, "UlidId", new FormatException("bad"));

        error.Message.ShouldContain("(null)");
        error.GetCategory().ShouldBe(ErrorCategory.Validation);
    }

    [Fact]
    public void ClockDriftDetected_ValidValues_ReturnsUnavailable() =>
        IdGenerationErrors.ClockDriftDetected(20, 5).GetCategory().ShouldBe(ErrorCategory.Unavailable);

    [Fact]
    public void SequenceExhausted_ValidValue_ReturnsUnavailable() =>
        IdGenerationErrors.SequenceExhausted(4095).GetCategory().ShouldBe(ErrorCategory.Unavailable);

    #endregion

    #region PlanningPhase

    [Fact]
    public async Task GeneratePlanAsync_NullRequest_Throws() =>
        (await Should.ThrowAsync<ArgumentNullException>(() => Planning().GeneratePlanAsync(null!)))
            .ParamName.ShouldBe("request");

    [Fact]
    public async Task GeneratePlanAsync_IdenticalTopologies_ReturnsTopologiesIdentical()
    {
        var rebalancer = Substitute.For<IShardRebalancer>();
        rebalancer.CalculateAffectedKeyRanges(Arg.Any<ShardTopology>(), Arg.Any<ShardTopology>())
            .Returns(new List<AffectedKeyRange>());
        var topology = new ShardTopology([new ShardInfo("shard-0", "Server=localhost")]);

        var result = await Planning(rebalancer).GeneratePlanAsync(new ReshardingRequest(topology, topology));

        CodeOf(result).ShouldBe(ReshardingErrorCodes.TopologiesIdentical);
    }

    #endregion

    #region ReshardingPhaseExecutor

    [Fact]
    public async Task ExecuteAllPhasesAsync_NullArguments_Throw()
    {
        var executor = Executor();
        var state = State();
        var options = new ReshardingOptions();
        var context = Context(state, options);
        var phases = new Dictionary<ReshardingPhase, IReshardingPhase>();

        (await Should.ThrowAsync<ArgumentNullException>(
            () => executor.ExecuteAllPhasesAsync(null!, phases, context, options))).ParamName.ShouldBe("state");
        (await Should.ThrowAsync<ArgumentNullException>(
            () => executor.ExecuteAllPhasesAsync(state, null!, context, options))).ParamName.ShouldBe("phases");
        (await Should.ThrowAsync<ArgumentNullException>(
            () => executor.ExecuteAllPhasesAsync(state, phases, null!, options))).ParamName.ShouldBe("context");
        (await Should.ThrowAsync<ArgumentNullException>(
            () => executor.ExecuteAllPhasesAsync(state, phases, context, null!))).ParamName.ShouldBe("options");
    }

    [Fact]
    public async Task ExecuteAllPhasesAsync_VetoedCutover_ReturnsCutoverAborted()
    {
        var state = State(ReshardingPhase.Verifying);
        var options = new ReshardingOptions { OnCutoverStarting = (_, _) => Task.FromResult(false) };
        var phases = new Dictionary<ReshardingPhase, IReshardingPhase>
        {
            [ReshardingPhase.CuttingOver] = new CuttingOverPhase(NullLogger.Instance, Substitute.For<IShardTopologyProvider>()),
        };

        var result = await Executor().ExecuteAllPhasesAsync(state, phases, Context(state, options), options);

        CodeOf(result).ShouldBe(ReshardingErrorCodes.CutoverAborted);
    }

    #endregion
}

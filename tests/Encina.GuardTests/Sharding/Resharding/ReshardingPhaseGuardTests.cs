using Encina.Sharding;
using Encina.Sharding.Resharding;
using Encina.Sharding.Resharding.Phases;
using Encina.Sharding.Routing;
using LanguageExt;
using Microsoft.Extensions.Logging.Abstractions;

namespace Encina.GuardTests.Sharding.Resharding;

/// <summary>
/// Argument guards of the cutover phase, and the accepted input of a plan without steps (#5297).
/// </summary>
public sealed class ReshardingPhaseGuardTests
{
    private static CuttingOverPhase CuttingOver() =>
        new(NullLogger.Instance, Substitute.For<IShardTopologyProvider>());

    [Fact]
    public void CuttingOverPhase_Constructor_NullArguments_Throw()
    {
        Should.Throw<ArgumentNullException>(
            () => new CuttingOverPhase(null!, Substitute.For<IShardTopologyProvider>())).ParamName.ShouldBe("logger");
        Should.Throw<ArgumentNullException>(
            () => new CuttingOverPhase(NullLogger.Instance, null!)).ParamName.ShouldBe("topologyProvider");
    }

    [Fact]
    public async Task CuttingOverPhase_ExecuteAsync_NullContext_Throws() =>
        (await Should.ThrowAsync<ArgumentNullException>(() => CuttingOver().ExecuteAsync(null!)))
            .ParamName.ShouldBe("context");

    [Fact]
    public async Task CuttingOverPhase_ExecuteAsync_PlanWithoutSteps_Completes()
    {
        var id = Guid.NewGuid();
        var services = Substitute.For<IReshardingServices>();
        services.SwapTopologyAsync(default!, default)
            .ReturnsForAnyArgs(Either<EncinaError, Unit>.Right(Unit.Default));
        var context = new PhaseContext(
            id,
            new ReshardingPlan(id, [], new EstimatedResources(0, 0, TimeSpan.Zero)),
            new ReshardingOptions(),
            new ReshardingProgress(id, ReshardingPhase.CuttingOver, 0, new Dictionary<string, ShardMigrationProgress>()),
            Checkpoint: null,
            services);

        var result = await CuttingOver().ExecuteAsync(context);

        result.Match(Right: completed => completed.Status, Left: _ => PhaseStatus.Aborted)
            .ShouldBe(PhaseStatus.Completed);
    }
}

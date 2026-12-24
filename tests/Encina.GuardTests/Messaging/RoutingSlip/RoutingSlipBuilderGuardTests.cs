using Encina.Messaging.RoutingSlip;
using LanguageExt;
using Shouldly;

namespace Encina.GuardTests.Messaging.RoutingSlip;

/// <summary>
/// Guard clause tests for <see cref="RoutingSlipBuilder"/>, <see cref="RoutingSlipBuilder{TData}"/>,
/// <see cref="RoutingSlipStepBuilder{TData}"/> and <see cref="RoutingSlipStepDefinition{TData}"/>.
/// </summary>
public class RoutingSlipBuilderGuardTests
{
    #region Create Guards

    [Fact]
    public void Create_NullSlipType_ThrowsArgumentNullException()
    {
        var act = () => RoutingSlipBuilder.Create<TestSlipData>(null!);
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("slipType");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_BlankSlipType_ThrowsArgumentException(string slipType)
    {
        var act = () => RoutingSlipBuilder.Create<TestSlipData>(slipType);
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("slipType");
    }

    #endregion

    #region OnCompletion Guards

    [Fact]
    public void OnCompletion_NullHandlerWithContext_ThrowsArgumentNullException()
    {
        var builder = CreateBuilder();
        var act = () => builder.OnCompletion(
            (Func<TestSlipData, RoutingSlipContext<TestSlipData>, CancellationToken, Task>)null!);
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("onCompletion");
    }

    [Fact]
    public void OnCompletion_NullHandlerWithoutContext_ThrowsArgumentNullException()
    {
        var builder = CreateBuilder();
        var act = () => builder.OnCompletion((Func<TestSlipData, CancellationToken, Task>)null!);
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("onCompletion");
    }

    #endregion

    #region WithTimeout Guards

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void WithTimeout_NonPositive_ThrowsArgumentOutOfRangeException(int minutes)
    {
        var builder = CreateBuilder();
        var act = () => builder.WithTimeout(TimeSpan.FromMinutes(minutes));
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("timeout");
    }

    #endregion

    #region Step Execute Guards

    [Fact]
    public void Execute_NullHandlerWithContext_ThrowsArgumentNullException()
    {
        var stepBuilder = CreateStepBuilder();
        var act = () => stepBuilder.Execute(
            (Func<TestSlipData, RoutingSlipContext<TestSlipData>, CancellationToken, ValueTask<Either<EncinaError, TestSlipData>>>)null!);
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("execute");
    }

    [Fact]
    public void Execute_NullHandlerWithoutContext_ThrowsArgumentNullException()
    {
        var stepBuilder = CreateStepBuilder();
        var act = () => stepBuilder.Execute(
            (Func<TestSlipData, CancellationToken, ValueTask<Either<EncinaError, TestSlipData>>>)null!);
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("execute");
    }

    [Fact]
    public void Execute_NullSynchronousHandler_ThrowsArgumentNullException()
    {
        var stepBuilder = CreateStepBuilder();
        var act = () => stepBuilder.Execute((Func<TestSlipData, Either<EncinaError, TestSlipData>>)null!);
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("execute");
    }

    #endregion

    #region Step Compensate Guards

    [Fact]
    public void Compensate_NullHandlerWithContext_ThrowsArgumentNullException()
    {
        var stepBuilder = CreateStepBuilder();
        var act = () => stepBuilder.Compensate(
            (Func<TestSlipData, RoutingSlipContext<TestSlipData>, CancellationToken, Task>)null!);
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("compensate");
    }

    [Fact]
    public void Compensate_NullHandlerWithoutContext_ThrowsArgumentNullException()
    {
        var stepBuilder = CreateStepBuilder();
        var act = () => stepBuilder.Compensate((Func<TestSlipData, CancellationToken, Task>)null!);
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("compensate");
    }

    [Fact]
    public void Compensate_NullSynchronousAction_ThrowsArgumentNullException()
    {
        var stepBuilder = CreateStepBuilder();
        var act = () => stepBuilder.Compensate((Action<TestSlipData>)null!);
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("compensate");
    }

    #endregion

    #region Step WithMetadata Guards

    // Indistinguishable: the member's own check is shadowed, because the next statement (the Dictionary indexer)
    // throws ArgumentNullException("key") as well. Kept for the observable contract; not proof of the own check.
    [Fact]
    public void WithMetadata_NullKey_ThrowsArgumentNullException()
    {
        var stepBuilder = CreateStepBuilder();
        var act = () => stepBuilder.WithMetadata(null!, "value");
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("key");
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void WithMetadata_BlankKey_ThrowsArgumentException(string key)
    {
        var stepBuilder = CreateStepBuilder();
        var act = () => stepBuilder.WithMetadata(key, "value");
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("key");
    }

    #endregion

    #region Step Definition Guards

    [Fact]
    public void StepDefinition_NullName_ThrowsArgumentNullException()
    {
        var act = () => new RoutingSlipStepDefinition<TestSlipData>(null!, Execute);
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("name");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void StepDefinition_BlankName_ThrowsArgumentException(string name)
    {
        var act = () => new RoutingSlipStepDefinition<TestSlipData>(name, Execute);
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("name");
    }

    [Fact]
    public void StepDefinition_NullExecute_ThrowsArgumentNullException()
    {
        var act = () => new RoutingSlipStepDefinition<TestSlipData>("Step", null!);
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("execute");
    }

    [Fact]
    public void StepDefinition_NullCompensateAndMetadata_AreAccepted()
    {
        var step = new RoutingSlipStepDefinition<TestSlipData>("Step", Execute, compensate: null, metadata: null);

        step.Compensate.ShouldBeNull();
        step.Metadata.ShouldBeEmpty();
    }

    #endregion

    private static ValueTask<Either<EncinaError, TestSlipData>> Execute(
        TestSlipData data,
        RoutingSlipContext<TestSlipData> context,
        CancellationToken cancellationToken)
        => ValueTask.FromResult(LanguageExt.Prelude.Right<EncinaError, TestSlipData>(data));

    private static RoutingSlipBuilder<TestSlipData> CreateBuilder()
        => RoutingSlipBuilder.Create<TestSlipData>("TestSlip");

    private static RoutingSlipStepBuilder<TestSlipData> CreateStepBuilder()
        => CreateBuilder().Step("Step1");

    private sealed class TestSlipData;
}

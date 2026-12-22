using Encina.Compliance.DataResidency;

using Microsoft.Extensions.Logging.Abstractions;

using Shouldly;

namespace Encina.GuardTests.Compliance.DataResidency;

public class DataResidencyFluentPolicyReconcilerGuardTests
{
    [Fact]
    public void Reconcile_NullEntries_ShouldThrow()
    {
        var act = () => { _ = DataResidencyFluentPolicyReconciler.Reconcile(null!, NullLogger.Instance); };
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("entries");
    }

    [Fact]
    public void Reconcile_NullLogger_ShouldThrow()
    {
        var act = () => { _ = DataResidencyFluentPolicyReconciler.Reconcile([], null!); };
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    [Fact]
    public void Reconcile_NoEntries_ShouldReturnNoPoliciesAndNoConflicts()
    {
        var (policies, conflicted) = DataResidencyFluentPolicyReconciler.Reconcile([], NullLogger.Instance);

        policies.ShouldBeEmpty();
        conflicted.ShouldBeEmpty();
    }
}

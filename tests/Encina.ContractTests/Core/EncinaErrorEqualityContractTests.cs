using Shouldly;

namespace Encina.ContractTests.Core;

/// <summary>
/// Contract of the equality members of <see cref="EncinaError"/> (#4977): <see cref="object.Equals(object?)"/> is
/// reflexive, symmetric and false for <see langword="null"/>, and equal errors have equal hash codes.
/// </summary>
public sealed class EncinaErrorEqualityContractTests
{
    public static TheoryData<EncinaError, EncinaError> EqualPairs() => new()
    {
        { EncinaError.New("boom"), EncinaError.New("boom") },
        { EncinaError.New(new TimeoutException("boom")), EncinaError.New(new InvalidOperationException("boom")) },
        {
            EncinaErrors.Create("orders.failed", ErrorCategory.Internal, "boom"),
            EncinaErrors.Create("orders.failed", ErrorCategory.Internal, "boom")
        },
    };

    [Theory]
    [MemberData(nameof(EqualPairs))]
    public void EqualErrors_HonorTheEqualityContract(EncinaError left, EncinaError right)
    {
        left.Equals((object)left).ShouldBeTrue();
        left.Equals((object)right).ShouldBeTrue();
        right.Equals((object)left).ShouldBeTrue();
        left.Equals((object?)null).ShouldBeFalse();
        left.GetHashCode().ShouldBe(right.GetHashCode());
    }

    [Fact]
    public void DifferentMessages_AreNotEqual()
    {
        EncinaError.New("one").Equals((object)EncinaError.New("two")).ShouldBeFalse();
    }
}

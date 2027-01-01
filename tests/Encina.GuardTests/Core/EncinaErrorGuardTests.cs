namespace Encina.GuardTests.Core;

/// <summary>
/// Guard tests for the equality members of <see cref="EncinaError"/> (#4977).
/// </summary>
public class EncinaErrorGuardTests
{
    [Fact]
    public void Equals_NullError_ReturnsFalse()
    {
        var error = EncinaError.New("boom");

        error.Equals((EncinaError?)null).ShouldBeFalse();
        (error == null).ShouldBeFalse();
        (error != null).ShouldBeTrue();
    }

    [Fact]
    public void EqualsAndGetHashCode_ErrorWithoutException_AreConsistent()
    {
        var left = EncinaError.New("boom", exception: null);
        var right = EncinaError.New("boom");

        left.Equals(right).ShouldBeTrue();
        left.GetHashCode().ShouldBe(right.GetHashCode());
    }

    [Fact]
    public void EqualsAndGetHashCode_ErrorWithException_AreConsistent()
    {
        var left = EncinaError.New("boom", new TimeoutException("cause"));
        var right = EncinaError.New("boom", new InvalidOperationException("cause"));

        left.Equals(right).ShouldBeTrue();
        left.GetHashCode().ShouldBe(right.GetHashCode());
    }
}

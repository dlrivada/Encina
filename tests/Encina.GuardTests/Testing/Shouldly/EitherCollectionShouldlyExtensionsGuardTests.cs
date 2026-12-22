using LanguageExt;

namespace Encina.GuardTests.Testing.Shouldly;

/// <summary>
/// Guard tests for <see cref="EitherCollectionShouldlyExtensions"/>: a null results collection
/// is rejected, and the nullable custom message accepts null and still returns the values.
/// </summary>
public sealed class EitherCollectionShouldlyExtensionsGuardTests
{
    private static readonly Either<string, int>[] Mixed = [1, "e1", 3];

    [Fact]
    public void ShouldAllBeSuccess_NullResults_Throws()
    {
        IEnumerable<Either<string, int>> results = null!;

        Should.Throw<ArgumentNullException>(() => results.ShouldAllBeSuccess());
    }

    [Fact]
    public void ShouldAllBeError_NullResults_Throws()
    {
        IEnumerable<Either<string, int>> results = null!;

        Should.Throw<ArgumentNullException>(() => results.ShouldAllBeError());
    }

    [Fact]
    public void ShouldContainSuccess_NullResults_Throws()
    {
        IEnumerable<Either<string, int>> results = null!;

        Should.Throw<ArgumentNullException>(() => results.ShouldContainSuccess());
    }

    [Fact]
    public void ShouldContainError_NullResults_Throws()
    {
        IEnumerable<Either<string, int>> results = null!;

        Should.Throw<ArgumentNullException>(() => results.ShouldContainError());
    }

    [Fact]
    public void GetSuccesses_NullResults_Throws()
    {
        IEnumerable<Either<string, int>> results = null!;

        Should.Throw<ArgumentNullException>(() => results.GetSuccesses());
    }

    [Fact]
    public void GetErrors_NullResults_Throws()
    {
        IEnumerable<Either<string, int>> results = null!;

        Should.Throw<ArgumentNullException>(() => results.GetErrors());
    }

    [Fact]
    public void ShouldAllBeSuccess_NullCustomMessage_ReturnsValues()
    {
        Either<string, int>[] results = [1, 2];

        results.ShouldAllBeSuccess(customMessage: null).ShouldBe([1, 2]);
    }

    [Fact]
    public void ShouldAllBeError_NullCustomMessage_ReturnsErrors()
    {
        Either<string, int>[] results = ["a", "b"];

        results.ShouldAllBeError(customMessage: null).ShouldBe(["a", "b"]);
    }

    [Fact]
    public void ShouldContainSuccess_NullCustomMessage_ReturnsFirstSuccess()
    {
        Mixed.ShouldContainSuccess(customMessage: null).ShouldBe(1);
    }

    [Fact]
    public void ShouldContainError_NullCustomMessage_ReturnsFirstError()
    {
        Mixed.ShouldContainError(customMessage: null).ShouldBe("e1");
    }

    [Fact]
    public void ShouldHaveSuccessCount_NullCustomMessage_ReturnsSuccesses()
    {
        Mixed.ShouldHaveSuccessCount(2, customMessage: null).ShouldBe([1, 3]);
    }

    [Fact]
    public void ShouldHaveErrorCount_NullCustomMessage_ReturnsErrors()
    {
        Mixed.ShouldHaveErrorCount(1, customMessage: null).ShouldBe(["e1"]);
    }

    [Fact]
    public void GetSuccesses_ReturnsOnlySuccesses()
    {
        Mixed.GetSuccesses().ShouldBe([1, 3]);
    }

    [Fact]
    public void GetErrors_ReturnsOnlyErrors()
    {
        Mixed.GetErrors().ShouldBe(["e1"]);
    }
}

using Encina.DomainModeling;

namespace Encina.GuardTests.DomainModeling;

public class RepositoryErrorsPersistenceGuardTests
{
    [Fact]
    public void PersistenceError_NullException_ThrowsWithParamName()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            RepositoryErrors.PersistenceError<RepositoryErrorsPersistenceGuardTests>("Insert", null!));

        ex.ParamName.ShouldBe("exception");
    }

    [Fact]
    public void PersistenceError_WithId_NullException_ThrowsWithParamName()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            RepositoryErrors.PersistenceError<RepositoryErrorsPersistenceGuardTests, Guid>(Guid.NewGuid(), "Insert", null!));

        ex.ParamName.ShouldBe("exception");
    }
}

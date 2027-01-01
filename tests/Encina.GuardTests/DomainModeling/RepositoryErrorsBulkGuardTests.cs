using Encina.DomainModeling;

namespace Encina.GuardTests.DomainModeling;

public class RepositoryErrorsBulkGuardTests
{
    private sealed class Widget;

    [Fact]
    public void BulkInsertFailed_NullException_ThrowsWithParamName()
        => Should.Throw<ArgumentNullException>(() => RepositoryErrors.BulkInsertFailed<Widget>(1, null!))
            .ParamName.ShouldBe("exception");

    [Fact]
    public void BulkUpdateFailed_NullException_ThrowsWithParamName()
        => Should.Throw<ArgumentNullException>(() => RepositoryErrors.BulkUpdateFailed<Widget>(1, null!))
            .ParamName.ShouldBe("exception");

    [Fact]
    public void BulkDeleteFailed_NullException_ThrowsWithParamName()
        => Should.Throw<ArgumentNullException>(() => RepositoryErrors.BulkDeleteFailed<Widget>(1, null!))
            .ParamName.ShouldBe("exception");

    [Fact]
    public void BulkMergeFailed_NullException_ThrowsWithParamName()
        => Should.Throw<ArgumentNullException>(() => RepositoryErrors.BulkMergeFailed<Widget>(1, null!))
            .ParamName.ShouldBe("exception");

    [Fact]
    public void BulkReadFailed_NullException_ThrowsWithParamName()
        => Should.Throw<ArgumentNullException>(() => RepositoryErrors.BulkReadFailed<Widget>(1, null!))
            .ParamName.ShouldBe("exception");
}

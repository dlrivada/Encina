using Encina.DomainModeling;

namespace Encina.GuardTests.DomainModeling;

public class UnitOfWorkErrorsGuardTests
{
    private static readonly InvalidOperationException Failure = new("boom");

    [Fact]
    public void SaveChangesFailed_NullException_ThrowsWithParamName()
        => Should.Throw<ArgumentNullException>(() => UnitOfWorkErrors.SaveChangesFailed(null!))
            .ParamName.ShouldBe("exception");

    [Fact]
    public void SaveChangesFailed_WithEntities_NullException_ThrowsWithParamName()
        => Should.Throw<ArgumentNullException>(() => UnitOfWorkErrors.SaveChangesFailed(null!, ["Order"]))
            .ParamName.ShouldBe("exception");

    [Fact]
    public void SaveChangesFailed_WithDetails_NullException_ThrowsWithParamName()
        => Should.Throw<ArgumentNullException>(() =>
                UnitOfWorkErrors.SaveChangesFailed(null!, ["Order"], new Dictionary<string, object?>()))
            .ParamName.ShouldBe("exception");

    [Fact]
    public void SaveChangesFailed_WithEntities_NullEntities_ReturnsErrorWithEmptyEntityList()
    {
        var error = UnitOfWorkErrors.SaveChangesFailed(Failure, null);

        error.GetCode().IfNone("<none>").ShouldBe(UnitOfWorkErrors.SaveChangesFailedErrorCode);
        error.GetDetails()["ConflictingEntities"].ShouldBeOfType<List<string>>().ShouldBeEmpty();
    }

    [Fact]
    public void SaveChangesFailed_WithDetails_NullOptionalArguments_ReturnsError()
    {
        var error = UnitOfWorkErrors.SaveChangesFailed(Failure, null, null);

        error.GetCode().IfNone("<none>").ShouldBe(UnitOfWorkErrors.SaveChangesFailedErrorCode);
        error.GetDetails()["ConflictingEntities"].ShouldBeOfType<List<string>>().ShouldBeEmpty();
    }

    [Fact]
    public void CommitFailed_NullException_ThrowsWithParamName()
        => Should.Throw<ArgumentNullException>(() => UnitOfWorkErrors.CommitFailed(null!))
            .ParamName.ShouldBe("exception");

    [Fact]
    public void TransactionStartFailed_NullException_ThrowsWithParamName()
        => Should.Throw<ArgumentNullException>(() => UnitOfWorkErrors.TransactionStartFailed(null!))
            .ParamName.ShouldBe("exception");
}

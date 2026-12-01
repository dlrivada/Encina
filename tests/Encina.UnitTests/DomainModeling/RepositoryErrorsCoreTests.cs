using Encina.DomainModeling;

namespace Encina.UnitTests.DomainModeling;

/// <summary>
/// Unit tests for the core <see cref="RepositoryErrors"/> factories (TenantRequired, NotFound,
/// ValidationFailed, PersistenceError, AlreadyExists, InvalidOperation, OperationNotSupported with a reason)
/// and for the error-code properties. The tests read the code, the category, the details and the inner
/// exception; they never assert the message text.
/// </summary>
[Trait("Category", "Unit")]
public sealed class RepositoryErrorsCoreTests
{
    private sealed class TestEntity
    {
        public Guid Id { get; set; }
    }

    private static string CodeOf(EncinaError error)
    {
        var code = error.GetCode();
        code.IsSome.ShouldBeTrue();
        return code.IfNone(string.Empty);
    }

    [Fact]
    public void ErrorCodeProperties_ExposeTheRepositoryCodes()
    {
        RepositoryErrors.TenantRequiredErrorCode.ShouldBe("Repository.TenantRequired");
        RepositoryErrors.NotFoundErrorCode.ShouldBe("Repository.NotFound");
        RepositoryErrors.ConcurrencyConflictErrorCode.ShouldBe("Repository.ConcurrencyConflict");
        RepositoryErrors.ValidationFailedErrorCode.ShouldBe("Repository.ValidationFailed");
        RepositoryErrors.PersistenceErrorErrorCode.ShouldBe("Repository.PersistenceError");
        RepositoryErrors.AlreadyExistsErrorCode.ShouldBe("Repository.AlreadyExists");
        RepositoryErrors.InvalidOperationErrorCode.ShouldBe("Repository.InvalidOperation");
    }

    [Fact]
    public void TenantRequired_CarriesTheTenantRequiredCodeAndTheOperationDetails()
    {
        var error = RepositoryErrors.TenantRequired<TestEntity>("GetById");

        CodeOf(error).ShouldBe(RepositoryErrors.TenantRequiredErrorCode);
        var details = error.GetDetails();
        details["EntityType"].ShouldBe(nameof(TestEntity));
        details["Operation"].ShouldBe("GetById");
    }

    [Fact]
    public void TenantRequired_DeclaresTheCategoryOfTheCode()
    {
        var error = RepositoryErrors.TenantRequired<TestEntity>("Add");

        error.GetCategory().ShouldBe(ErrorCategory.Internal);
    }

    [Fact]
    public void NotFound_ById_CarriesTheNotFoundCodeAndTheId()
    {
        var id = Guid.NewGuid();

        var error = RepositoryErrors.NotFound<TestEntity, Guid>(id);

        CodeOf(error).ShouldBe(RepositoryErrors.NotFoundErrorCode);
        var details = error.GetDetails();
        details["EntityType"].ShouldBe(nameof(TestEntity));
        details["EntityId"].ShouldBe(id.ToString());
    }

    [Fact]
    public void NotFound_ByCriteria_CarriesTheNotFoundCodeAndTheCriteria()
    {
        var error = RepositoryErrors.NotFound<TestEntity>("Name = 'x'");

        CodeOf(error).ShouldBe(RepositoryErrors.NotFoundErrorCode);
        var details = error.GetDetails();
        details["EntityType"].ShouldBe(nameof(TestEntity));
        details["Criteria"].ShouldBe("Name = 'x'");
    }

    [Fact]
    public void ConcurrencyConflict_ById_CarriesTheCodeTheIdAndTheInnerException()
    {
        var id = Guid.NewGuid();
        var inner = new InvalidOperationException("stale row");

        var error = RepositoryErrors.ConcurrencyConflict<TestEntity, Guid>(id, inner);

        CodeOf(error).ShouldBe(RepositoryErrors.ConcurrencyConflictErrorCode);
        error.GetDetails()["EntityId"].ShouldBe(id.ToString());
        error.Exception.IsSome.ShouldBeTrue();
        error.Exception.IfSome(ex => ex.ShouldBeSameAs(inner));
    }

    [Fact]
    public void ConcurrencyConflict_WithoutId_CarriesTheCodeAndNoEntityId()
    {
        var error = RepositoryErrors.ConcurrencyConflict<TestEntity>();

        CodeOf(error).ShouldBe(RepositoryErrors.ConcurrencyConflictErrorCode);
        var details = error.GetDetails();
        details["EntityType"].ShouldBe(nameof(TestEntity));
        details.ShouldNotContainKey("EntityId");
    }

    [Fact]
    public void ValidationFailed_WithSeveralErrors_KeepsEveryErrorInTheDetails()
    {
        var error = RepositoryErrors.ValidationFailed<TestEntity>(["Name is required", "Age is negative"]);

        CodeOf(error).ShouldBe(RepositoryErrors.ValidationFailedErrorCode);
        var errors = error.GetDetails()["ValidationErrors"].ShouldBeAssignableTo<IEnumerable<string>>();
        errors.ShouldBe(["Name is required", "Age is negative"]);
    }

    [Fact]
    public void ValidationFailed_WithOneError_WrapsItInTheErrorList()
    {
        var error = RepositoryErrors.ValidationFailed<TestEntity>("Name is required");

        CodeOf(error).ShouldBe(RepositoryErrors.ValidationFailedErrorCode);
        var errors = error.GetDetails()["ValidationErrors"].ShouldBeAssignableTo<IEnumerable<string>>();
        errors.ShouldBe(["Name is required"]);
    }

    [Fact]
    public void PersistenceError_WithoutId_CarriesTheCodeTheOperationAndTheExceptionType()
    {
        var inner = new TimeoutException("db timeout");

        var error = RepositoryErrors.PersistenceError<TestEntity>("Insert", inner);

        CodeOf(error).ShouldBe(RepositoryErrors.PersistenceErrorErrorCode);
        var details = error.GetDetails();
        details["Operation"].ShouldBe("Insert");
        details["ExceptionType"].ShouldBe(typeof(TimeoutException).FullName);
        details.ShouldNotContainKey("EntityId");
        error.Exception.IsSome.ShouldBeTrue();
        error.Exception.IfSome(ex => ex.ShouldBeSameAs(inner));
    }

    [Fact]
    public void PersistenceError_WithId_AlsoCarriesTheEntityId()
    {
        var id = Guid.NewGuid();
        var inner = new TimeoutException("db timeout");

        var error = RepositoryErrors.PersistenceError<TestEntity, Guid>(id, "Delete", inner);

        CodeOf(error).ShouldBe(RepositoryErrors.PersistenceErrorErrorCode);
        var details = error.GetDetails();
        details["EntityId"].ShouldBe(id.ToString());
        details["Operation"].ShouldBe("Delete");
        details["ExceptionType"].ShouldBe(typeof(TimeoutException).FullName);
    }

    [Fact]
    public void AlreadyExists_ById_CarriesTheCodeAndTheId()
    {
        var id = Guid.NewGuid();

        var error = RepositoryErrors.AlreadyExists<TestEntity, Guid>(id);

        CodeOf(error).ShouldBe(RepositoryErrors.AlreadyExistsErrorCode);
        error.GetDetails()["EntityId"].ShouldBe(id.ToString());
    }

    [Fact]
    public void AlreadyExists_WithReason_CarriesTheCodeAndTheReason()
    {
        var error = RepositoryErrors.AlreadyExists<TestEntity>("unique email");

        CodeOf(error).ShouldBe(RepositoryErrors.AlreadyExistsErrorCode);
        error.GetDetails()["Reason"].ShouldBe("unique email");
    }

    [Fact]
    public void InvalidOperation_CarriesTheCodeTheOperationAndTheReason()
    {
        var error = RepositoryErrors.InvalidOperation<TestEntity>("Remove", "entity is locked");

        CodeOf(error).ShouldBe(RepositoryErrors.InvalidOperationErrorCode);
        var details = error.GetDetails();
        details["Operation"].ShouldBe("Remove");
        details["Reason"].ShouldBe("entity is locked");
    }

    [Fact]
    public void OperationNotSupported_WithReason_CarriesTheCodeTheOperationAndTheReason()
    {
        var error = RepositoryErrors.OperationNotSupported<TestEntity>("Upsert", "no merge support");

        CodeOf(error).ShouldBe(RepositoryErrors.OperationNotSupportedErrorCode);
        var details = error.GetDetails();
        details["OperationName"].ShouldBe("Upsert");
        details["Reason"].ShouldBe("no merge support");
        details.ShouldNotContainKey("RecommendedAlternative");
    }
}

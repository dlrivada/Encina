using Encina.EntityFrameworkCore.BulkOperations;

namespace Encina.GuardTests.EntityFrameworkCore.BulkOperations;

/// <summary>
/// Guard tests for the duplicate-key predicate of <c>BulkOperationsEFMySql</c>.
/// </summary>
[Trait("Category", "Guard")]
public sealed class BulkOperationsEFMySqlGuardTests
{
    private sealed class Row
    {
        public Guid Id { get; set; }
    }

    [Fact]
    public void IsDuplicateKeyException_NullException_ThrowsArgumentNullException()
    {
        var ex = Should.Throw<ArgumentNullException>(() => BulkOperationsEFMySql<Row>.IsDuplicateKeyException(null!));
        ex.ParamName.ShouldBe("ex");
    }
}

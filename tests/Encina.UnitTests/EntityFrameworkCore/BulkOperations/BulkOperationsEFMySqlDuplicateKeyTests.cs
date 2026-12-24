using Encina.EntityFrameworkCore.BulkOperations;
using Encina.UnitTests.Dapper.MySQL.Repository;
using MySqlConnector;
using Shouldly;
using Xunit;

namespace Encina.UnitTests.EntityFrameworkCore.BulkOperations;

/// <summary>
/// Regression tests for #4808: <c>BulkOperationsEFMySql</c> reports a duplicate key only for a real
/// <see cref="MySqlException"/> with <see cref="MySqlException.Number"/> 1062, never because of message text.
/// </summary>
[Trait("Category", "Unit")]
public sealed class BulkOperationsEFMySqlDuplicateKeyTests
{
    private sealed class Row
    {
        public Guid Id { get; set; }
    }

    private static bool IsDuplicate(Exception failure) => BulkOperationsEFMySql<Row>.IsDuplicateKeyException(failure);

    private static MySqlException DuplicateEntry(MySqlErrorCode code = MySqlErrorCode.DuplicateKeyEntry) =>
        MySqlExceptionFactory.Create(code);

    [Fact]
    public void IsDuplicateKeyException_UnrelatedFailureWhoseMessageContains1062_ReturnsFalse()
    {
        IsDuplicate(new InvalidOperationException("Unable to connect to host db:1062 (timeout)")).ShouldBeFalse();
    }

    [Fact]
    public void IsDuplicateKeyException_MySqlDuplicateKey_ReturnsTrue()
    {
        IsDuplicate(DuplicateEntry()).ShouldBeTrue();
    }

    [Fact]
    public void IsDuplicateKeyException_WrappedMySqlDuplicateKey_ReturnsTrue()
    {
        IsDuplicate(new InvalidOperationException("insert failed", DuplicateEntry())).ShouldBeTrue();
    }

    [Fact]
    public void IsDuplicateKeyException_DuplicateKeyInSecondAggregateInner_ReturnsTrue()
    {
        var failure = new AggregateException(new InvalidOperationException("first"), DuplicateEntry());

        IsDuplicate(failure).ShouldBeTrue();
    }

    [Fact]
    public void IsDuplicateKeyException_MySqlExceptionWithOtherNumber_ReturnsFalse()
    {
        IsDuplicate(DuplicateEntry(MySqlErrorCode.NoReferencedRow2)).ShouldBeFalse();
    }
}

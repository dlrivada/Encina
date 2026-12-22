using Encina.Dapper.MySQL.Repository;
using MySqlConnector;
using Shouldly;
using Xunit;

namespace Encina.UnitTests.Dapper.MySQL.Repository;

/// <summary>
/// Unit tests for <see cref="MySqlUniqueViolation"/> (#4808): every branch of the exception-chain walk.
/// </summary>
[Trait("Category", "Unit")]
public sealed class MySqlUniqueViolationTests
{
    [Fact]
    public void IsUniqueViolation_DirectDuplicateKey_ReturnsTrue()
    {
        MySqlUniqueViolation.IsUniqueViolation(MySqlExceptionFactory.Create()).ShouldBeTrue();
    }

    [Fact]
    public void IsUniqueViolation_NestedAggregateWithDuplicateKey_ReturnsTrue()
    {
        var failure = new AggregateException(
            new InvalidOperationException("first"),
            new AggregateException(new InvalidOperationException("inner", MySqlExceptionFactory.Create())));

        MySqlUniqueViolation.IsUniqueViolation(failure).ShouldBeTrue();
    }

    [Fact]
    public void IsUniqueViolation_OtherErrorCode_ReturnsFalse()
    {
        MySqlUniqueViolation.IsUniqueViolation(MySqlExceptionFactory.Create(MySqlErrorCode.NoReferencedRow2)).ShouldBeFalse();
    }

    [Fact]
    public void IsUniqueViolation_MessageOnly_ReturnsFalse()
    {
        MySqlUniqueViolation.IsUniqueViolation(new InvalidOperationException("Duplicate entry 'x' 1062")).ShouldBeFalse();
    }
}

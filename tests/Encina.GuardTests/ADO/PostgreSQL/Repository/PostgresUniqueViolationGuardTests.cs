using Encina.ADO.PostgreSQL.Repository;

namespace Encina.GuardTests.ADO.PostgreSQL.Repository;

/// <summary>
/// Guard tests for <see cref="PostgresUniqueViolation"/>.
/// </summary>
[Trait("Category", "Guard")]
public sealed class PostgresUniqueViolationGuardTests
{
    [Fact]
    public void IsUniqueViolation_NullException_ThrowsArgumentNullException()
    {
        var ex = Should.Throw<ArgumentNullException>(() => PostgresUniqueViolation.IsUniqueViolation(null!));
        ex.ParamName.ShouldBe("exception");
    }
}

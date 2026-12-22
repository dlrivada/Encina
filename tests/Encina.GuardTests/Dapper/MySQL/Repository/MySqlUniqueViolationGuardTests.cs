using Encina.Dapper.MySQL.Repository;

namespace Encina.GuardTests.Dapper.MySQL.Repository;

/// <summary>
/// Guard tests for <see cref="MySqlUniqueViolation"/>.
/// </summary>
[Trait("Category", "Guard")]
public sealed class MySqlUniqueViolationGuardTests
{
    [Fact]
    public void IsUniqueViolation_NullException_ThrowsArgumentNullException()
    {
        var ex = Should.Throw<ArgumentNullException>(() => MySqlUniqueViolation.IsUniqueViolation(null!));
        ex.ParamName.ShouldBe("exception");
    }
}

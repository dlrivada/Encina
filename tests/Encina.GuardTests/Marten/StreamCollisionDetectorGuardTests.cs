using Encina.Marten;
using Npgsql;

namespace Encina.GuardTests.Marten;

/// <summary>
/// Argument tests for the internal <see cref="StreamCollisionDetector"/>. A null exception is not an error, it
/// reports no collision: the helper walks the inner chain and a null chain is empty.
/// </summary>
public sealed class StreamCollisionDetectorGuardTests
{
    private sealed class StreamIdCollisionException(string message, Exception? inner = null) : Exception(message, inner);

    private static PostgresException Postgres(string sqlState) =>
        new("error", "ERROR", "ERROR", sqlState, constraintName: "pkey_mt_streams_id");

    [Fact]
    public void IsStreamCollision_NullException_ReturnsFalse()
    {
        StreamCollisionDetector.IsStreamCollision(null!).ShouldBeFalse();
    }

    [Fact]
    public void IsStreamCollision_MartenCollisionTypeName_ReturnsTrue()
    {
        StreamCollisionDetector.IsStreamCollision(new StreamIdCollisionException("x")).ShouldBeTrue();
    }

    [Fact]
    public void IsStreamCollision_CollisionBehindAnInnerException_ReturnsTrue()
    {
        var wrapped = new InvalidOperationException("outer", new StreamIdCollisionException("inner"));

        StreamCollisionDetector.IsStreamCollision(wrapped).ShouldBeTrue();
    }

    [Fact]
    public void IsStreamCollision_PostgresViolationOfTheStreamsPrimaryKey_ReturnsTrue()
    {
        StreamCollisionDetector.IsStreamCollision(Postgres("23505")).ShouldBeTrue();
    }

    [Fact]
    public void IsStreamCollision_PostgresTimeoutNamingTheStreamsPrimaryKey_ReturnsFalse()
    {
        StreamCollisionDetector.IsStreamCollision(Postgres("55P03")).ShouldBeFalse();
    }

    [Fact]
    public void IsStreamCollision_UnrelatedException_ReturnsFalse()
    {
        StreamCollisionDetector.IsStreamCollision(new InvalidOperationException("boom")).ShouldBeFalse();
    }
}

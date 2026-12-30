using Encina.Marten;
using Npgsql;
using Shouldly;

namespace Encina.UnitTests.Marten;

public class StreamCollisionDetectorTests
{
    private const string StreamKey = "pkey_mt_streams_id";
    private const string ConjoinedStreamKey = "pkey_mt_streams_tenant_id_id";

    [Fact]
    public void IsStreamCollision_StreamIdCollisionTypeName_ReturnsTrue() =>
        StreamCollisionDetector.IsStreamCollision(new StreamIdCollisionException("x")).ShouldBeTrue();

    [Fact]
    public void IsStreamCollision_ExistingStreamTypeName_ReturnsTrue() =>
        StreamCollisionDetector.IsStreamCollision(new ExistingStreamFailure("x")).ShouldBeTrue();

    [Fact]
    public void IsStreamCollision_DuplicateStreamTypeName_ReturnsTrue() =>
        StreamCollisionDetector.IsStreamCollision(new DuplicateStreamException("x")).ShouldBeTrue();

    [Fact]
    public void IsStreamCollision_UniqueViolationOfStreamKey_ReturnsTrue() =>
        StreamCollisionDetector.IsStreamCollision(Postgres("23505", StreamKey)).ShouldBeTrue();

    [Fact]
    public void IsStreamCollision_UniqueViolationOfConjoinedStreamKey_ReturnsTrue() =>
        StreamCollisionDetector.IsStreamCollision(Postgres("23505", ConjoinedStreamKey)).ShouldBeTrue();

    [Fact]
    public void IsStreamCollision_UniqueViolationAtDepthOne_ReturnsTrue() =>
        StreamCollisionDetector.IsStreamCollision(
            new WrapperException(Postgres("23505", StreamKey))).ShouldBeTrue();

    [Fact]
    public void IsStreamCollision_UniqueViolationAtDepthTwo_ReturnsTrue() =>
        StreamCollisionDetector.IsStreamCollision(
            new WrapperException(new WrapperException(Postgres("23505", StreamKey)))).ShouldBeTrue();

    [Fact]
    public void IsStreamCollision_UniqueViolationOfOtherConstraint_ReturnsFalse() =>
        StreamCollisionDetector.IsStreamCollision(
            new WrapperException(Postgres("23505", "other_key"))).ShouldBeFalse();

    [Fact]
    public void IsStreamCollision_UniqueViolationWithoutConstraintName_ReturnsFalse() =>
        StreamCollisionDetector.IsStreamCollision(Postgres("23505", constraintName: null)).ShouldBeFalse();

    [Theory]
    [InlineData("55P03", "canceling statement due to lock timeout")]
    [InlineData("57014", "canceling statement due to statement timeout")]
    public void IsStreamCollision_TimeoutWhoseContextNamesTheStreamKey_ReturnsFalse(string sqlState, string message)
    {
        // The shape PostgreSQL reports when an insert gives up waiting on an uncommitted stream row (#3870):
        // the CONTEXT names the primary key, but nothing says the stream exists.
        var timeout = new PostgresException(
            message,
            "ERROR",
            "ERROR",
            sqlState,
            where: $"while inserting index tuple (0,1) in relation \"{StreamKey}\"");

        StreamCollisionDetector.IsStreamCollision(new WrapperException(timeout)).ShouldBeFalse();
    }

    [Fact]
    public void IsStreamCollision_TimeoutWhoseContextNamesTheConjoinedStreamKey_ReturnsFalse() =>
        StreamCollisionDetector.IsStreamCollision(
            new WrapperException(new PostgresException(
                "canceling statement due to lock timeout",
                "ERROR",
                "ERROR",
                "55P03",
                where: $"while inserting index tuple (0,1) in relation \"{ConjoinedStreamKey}\""))).ShouldBeFalse();

    [Fact]
    public void IsStreamCollision_OtherSqlStateCarryingTheConstraintName_ReturnsFalse() =>
        StreamCollisionDetector.IsStreamCollision(Postgres("55P03", StreamKey)).ShouldBeFalse();

    [Fact]
    public void IsStreamCollision_NonPostgresTypeMentioningConstraint_ReturnsFalse() =>
        StreamCollisionDetector.IsStreamCollision(new InvalidOperationException(StreamKey)).ShouldBeFalse();

    [Fact]
    public void IsStreamCollision_UnrelatedExceptionWithoutInner_ReturnsFalse() =>
        StreamCollisionDetector.IsStreamCollision(new InvalidOperationException("boom")).ShouldBeFalse();

    private static PostgresException Postgres(string sqlState, string? constraintName) =>
        new("error", "ERROR", "ERROR", sqlState, constraintName: constraintName);

    private sealed class StreamIdCollisionException(string message) : Exception(message);

    private sealed class ExistingStreamFailure(string message) : Exception(message);

    private sealed class DuplicateStreamException(string message) : Exception(message);

    private sealed class WrapperException(Exception inner) : Exception("wrapper", inner);
}

using Encina.Sharding;

namespace Encina.GuardTests.Core.Sharding;

/// <summary>
/// Guard tests for <see cref="ShardFailure"/>: its positional constructor rejects a null error.
/// </summary>
public class ShardedQueryResultGuardTests
{
    [Fact]
    public void ShardFailure_NullError_ThrowsArgumentNullException()
    {
        Action act = () => _ = new ShardFailure("shard-1", null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("Error");
    }

    [Fact]
    public void ShardFailure_WithNullError_ThrowsArgumentNullException()
    {
        var failure = new ShardFailure("shard-1", EncinaErrors.Create("test.code", ErrorCategory.NotFound, "message"));

        Func<ShardFailure> act = () => failure with { Error = null! };

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("Error");
    }

    [Fact]
    public void ShardFailure_ValidError_KeepsPositionalShapeAndDeconstructs()
    {
        var error = EncinaErrors.Create("test.code", ErrorCategory.NotFound, "message");

        var failure = new ShardFailure("shard-1", error);
        var (shardId, deconstructed) = failure;

        shardId.ShouldBe("shard-1");
        deconstructed.ShouldBeSameAs(error);
        failure.ShouldBe(new ShardFailure("shard-1", error));
    }
}

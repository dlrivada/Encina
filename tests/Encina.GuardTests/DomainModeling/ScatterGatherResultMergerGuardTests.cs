using Encina.DomainModeling;
using Encina.DomainModeling.Sharding;

namespace Encina.GuardTests.DomainModeling;

/// <summary>
/// Guard tests for <see cref="ScatterGatherResultMerger"/>.
/// </summary>
public class ScatterGatherResultMergerGuardTests
{
    private sealed class AllItems : QuerySpecification<string>;

    private static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> Items =
        new Dictionary<string, IReadOnlyList<string>> { ["shard-1"] = ["a"] };

    [Fact]
    public void MergeAndOrder_NullPerShardItems_Throws()
        => Should.Throw<ArgumentNullException>(() => ScatterGatherResultMerger.MergeAndOrder(null!, new AllItems()))
            .ParamName.ShouldBe("perShardItems");

    [Fact]
    public void MergeAndOrder_NullSpecification_Throws()
        => Should.Throw<ArgumentNullException>(() => ScatterGatherResultMerger.MergeAndOrder(Items, null!))
            .ParamName.ShouldBe("specification");

    [Fact]
    public void MergeOrderAndPaginate_NullPerShardItems_Throws()
        => Should.Throw<ArgumentNullException>(
                () => ScatterGatherResultMerger.MergeOrderAndPaginate(null!, new AllItems(), page: 0, pageSize: 1))
            .ParamName.ShouldBe("perShardItems");

    [Fact]
    public void MergeOrderAndPaginate_NullSpecification_Throws()
        => Should.Throw<ArgumentNullException>(
                () => ScatterGatherResultMerger.MergeOrderAndPaginate(Items, null!, page: 0, pageSize: 1))
            .ParamName.ShouldBe("specification");

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void MergeOrderAndPaginate_PageBelowOne_Throws(int page)
        => Should.Throw<ArgumentOutOfRangeException>(
                () => ScatterGatherResultMerger.MergeOrderAndPaginate(Items, new AllItems(), page, 1))
            .ParamName.ShouldBe("page");

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void MergeOrderAndPaginate_PageSizeBelowOne_Throws(int pageSize)
        => Should.Throw<ArgumentOutOfRangeException>(
                () => ScatterGatherResultMerger.MergeOrderAndPaginate(Items, new AllItems(), 1, pageSize))
            .ParamName.ShouldBe("pageSize");
}

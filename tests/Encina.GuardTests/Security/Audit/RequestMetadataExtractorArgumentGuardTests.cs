using Encina.Security.Audit;

using Shouldly;

namespace Encina.GuardTests.Security.Audit;

/// <summary>
/// Argument tests of <c>RequestMetadataExtractor</c>.
/// </summary>
public sealed class RequestMetadataExtractorArgumentGuardTests
{
    [Fact]
    public void ExtractFromTypeName_NullRequestType_ThrowsArgumentNullException()
    {
        Action act = () => RequestMetadataExtractor.ExtractFromTypeName(null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("requestType");
    }

    [Fact]
    public void TryExtractEntityId_NullRequest_ReturnsNull()
    {
        RequestMetadataExtractor.TryExtractEntityId(null!).ShouldBeNull();
    }

    [Fact]
    public void TryExtractEntityId_RequestWithSuffixId_ReturnsItsValue()
    {
        RequestMetadataExtractor.TryExtractEntityId(new SuffixRequest("order-1")).ShouldBe("order-1");
    }

    private sealed record SuffixRequest(string OrderId);
}

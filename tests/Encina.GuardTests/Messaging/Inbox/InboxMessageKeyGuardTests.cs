using Encina.Messaging.Inbox;

namespace Encina.GuardTests.Messaging.Inbox;

/// <summary>
/// Guard tests for <see cref="InboxMessageKey.Create"/>: the null, empty and whitespace checks.
/// </summary>
public sealed class InboxMessageKeyGuardTests
{
    [Fact]
    public void Create_NullTenantId_ThrowsArgumentNullExceptionWithParamName()
    {
        var act = () => InboxMessageKey.Create(null!, typeof(string), "k");

        act.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("tenantId");
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Create_EmptyOrWhitespaceTenantId_ThrowsArgumentExceptionWithParamName(string tenantId)
    {
        var act = () => InboxMessageKey.Create(tenantId, typeof(string), "k");

        act.ShouldThrow<ArgumentException>().ParamName.ShouldBe("tenantId");
    }

    [Fact]
    public void Create_NullRequestType_ThrowsArgumentNullExceptionWithParamName()
    {
        var act = () => InboxMessageKey.Create("t", null!, "k");

        act.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("requestType");
    }

    [Fact]
    public void Create_NullClientKey_ThrowsArgumentNullExceptionWithParamName()
    {
        var act = () => InboxMessageKey.Create("t", typeof(string), null!);

        act.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("clientKey");
    }

    [Theory]
    [InlineData("")]
    [InlineData("\t")]
    public void Create_EmptyOrWhitespaceClientKey_ThrowsArgumentExceptionWithParamName(string clientKey)
    {
        var act = () => InboxMessageKey.Create("t", typeof(string), clientKey);

        act.ShouldThrow<ArgumentException>().ParamName.ShouldBe("clientKey");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Create_EmptyOrWhitespaceUserId_ThrowsArgumentExceptionWithParamName(string userId)
    {
        var act = () => InboxMessageKey.Create("t", typeof(string), "k", userId);

        act.ShouldThrow<ArgumentException>().ParamName.ShouldBe("userId");
    }

    [Fact]
    public void Create_NullUserId_IsAccepted_AndAddsNoUserSegment()
    {
        var withNull = InboxMessageKey.Create("t", typeof(string), "k", null);

        withNull.Length.ShouldBe(64);
        withNull.ShouldBe(InboxMessageKey.Create("t", typeof(string), "k"));
    }
}

using Encina.Messaging.Encryption;
using Encina.Messaging.Encryption.Attributes;

namespace Encina.GuardTests.Messaging.Encryption;

/// <summary>
/// Guard clause tests for the internal <see cref="EncryptedMessageAttributeCache"/>: a null message type is
/// rejected by the cache itself, and marked, inherited and unmarked types resolve as documented.
/// </summary>
public sealed class EncryptedMessageAttributeCacheGuardTests
{
    [EncryptedMessage(KeyId = "key-1", UseTenantKey = true)]
    private class MarkedMessage;

    private sealed class InheritingMessage : MarkedMessage;

    private sealed class PlainMessage;

    [Fact]
    public void GetEncryptionInfo_NullMessageType_Throws()
    {
        var act = () => EncryptedMessageAttributeCache.GetEncryptionInfo(null!);

        Should.Throw<ArgumentNullException>(act);
    }

    [Fact]
    public void GetEncryptionInfo_MarkedType_ReturnsTheAttributeValues()
    {
        var info = EncryptedMessageAttributeCache.GetEncryptionInfo(typeof(MarkedMessage));

        info.ShouldNotBeNull();
        info.KeyId.ShouldBe("key-1");
        info.UseTenantKey.ShouldBeTrue();
    }

    [Fact]
    public void GetEncryptionInfo_InheritingType_ReturnsTheBaseTypesAttributeValues()
    {
        var info = EncryptedMessageAttributeCache.GetEncryptionInfo(typeof(InheritingMessage));

        info.ShouldNotBeNull();
        info.KeyId.ShouldBe("key-1");
    }

    [Fact]
    public void GetEncryptionInfo_UnmarkedType_ReturnsNull()
    {
        EncryptedMessageAttributeCache.GetEncryptionInfo(typeof(PlainMessage)).ShouldBeNull();
    }

    [Fact]
    public void GetEncryptionInfo_SameTypeTwice_ReturnsTheCachedDescriptor()
    {
        var first = EncryptedMessageAttributeCache.GetEncryptionInfo(typeof(MarkedMessage));
        var second = EncryptedMessageAttributeCache.GetEncryptionInfo(typeof(MarkedMessage));

        second.ShouldBeSameAs(first);
    }
}

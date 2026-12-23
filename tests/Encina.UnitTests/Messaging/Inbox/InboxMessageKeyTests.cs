using Encina.Messaging.Inbox;
using Shouldly;

namespace Encina.UnitTests.Messaging.Inbox;

/// <summary>
/// Unit tests for <see cref="InboxMessageKey"/>.
/// </summary>
public sealed class InboxMessageKeyTests
{
    public sealed class Outer
    {
        public sealed class Inner;

        public sealed class InnerGeneric<T>;
    }

    public sealed class Plain;

    public sealed class Box<T>;

    [Fact]
    public void Create_ReturnsSixtyFourLowerCaseHexCharacters()
    {
        var key = InboxMessageKey.Create("tenant-a", typeof(Plain), "key-1");

        key.Length.ShouldBe(64);
        key.ShouldAllBe(c => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'));
    }

    [Fact]
    public void Create_SameInputs_ReturnsTheSameKey()
    {
        InboxMessageKey.Create("t", typeof(Plain), "k", "u")
            .ShouldBe(InboxMessageKey.Create("t", typeof(Plain), "k", "u"));
    }

    [Fact]
    public void Create_KnownVector_IsStable()
    {
        // Pins the encoding: a change of the tag, the length prefix or the type name changes every stored key.
        // Vectors computed independently of the code under test (SHA-256 of the documented byte layout).
        InboxMessageKey.DefaultTenant.ShouldBe("default");
        InboxMessageKey.Create(InboxMessageKey.DefaultTenant, typeof(List<Guid>), "k")
            .ShouldBe("129f6ba13b8fccffb78c5c278763f3ea0fe6f7207e9bc54785f1025cbeddeb2d");
        InboxMessageKey.Create("tenant-a", typeof(List<Guid>), "key-1", "user-1")
            .ShouldBe("cc07866882b737223fa10c44ae955394d23130104db2a33eea671e781692f0ac");
    }

    [Fact]
    public void Create_DifferentTenants_ReturnDifferentKeys()
    {
        InboxMessageKey.Create("a", typeof(Plain), "k")
            .ShouldNotBe(InboxMessageKey.Create("b", typeof(Plain), "k"));
    }

    [Fact]
    public void Create_DifferentRequestTypes_ReturnDifferentKeys()
    {
        InboxMessageKey.Create("t", typeof(Plain), "k")
            .ShouldNotBe(InboxMessageKey.Create("t", typeof(Outer), "k"));
    }

    [Fact]
    public void Create_DifferentClientKeys_ReturnDifferentKeys()
    {
        InboxMessageKey.Create("t", typeof(Plain), "k1")
            .ShouldNotBe(InboxMessageKey.Create("t", typeof(Plain), "k2"));
    }

    [Fact]
    public void Create_WithUserId_DiffersFromWithoutAndFromAnotherUser()
    {
        var none = InboxMessageKey.Create("t", typeof(Plain), "k");
        var userA = InboxMessageKey.Create("t", typeof(Plain), "k", "a");
        var userB = InboxMessageKey.Create("t", typeof(Plain), "k", "b");

        userA.ShouldNotBe(none);
        userA.ShouldNotBe(userB);
    }

    [Fact]
    public void Create_ShiftedBoundaryBetweenTenantAndClientKey_ReturnsDifferentKeys()
    {
        InboxMessageKey.Create("ab", typeof(Plain), "c")
            .ShouldNotBe(InboxMessageKey.Create("a", typeof(Plain), "bc"));
    }

    [Fact]
    public void Create_DoesNotContainTenantOrUserIdInTheOutput()
    {
        var key = InboxMessageKey.Create("secret-tenant", typeof(Plain), "k", "secret-user");

        key.ShouldNotContain("secret");
    }

    [Fact]
    public void GetStableTypeName_PlainType_IsFullName()
    {
        InboxMessageKey.GetStableTypeName(typeof(Plain)).ShouldBe(typeof(Plain).FullName);
    }

    [Fact]
    public void GetStableTypeName_NestedType_UsesPlusSeparator()
    {
        InboxMessageKey.GetStableTypeName(typeof(Outer.Inner))
            .ShouldBe(typeof(InboxMessageKeyTests).FullName + "+Outer+Inner");
    }

    [Fact]
    public void GetStableTypeName_ClosedGeneric_RendersArgumentsByTheirStableNamesWithoutAssembly()
    {
        var name = InboxMessageKey.GetStableTypeName(typeof(List<Guid>));

        name.ShouldBe("System.Collections.Generic.List`1[System.Guid]");
    }

    [Fact]
    public void GetStableTypeName_ClosedGenericOfLibraryTypes_DoesNotChangeWithTheArgumentAssemblyVersion()
    {
        var type = typeof(Box<Dictionary<string, Plain>>);

        // The CLR name carries the assembly name and version of every argument; the stable name carries none.
        type.AssemblyQualifiedName!.ShouldContain("Version=");
        type.FullName!.ShouldContain("Version=");

        var name = InboxMessageKey.GetStableTypeName(type);

        name.ShouldNotContain("Version=");
        name.ShouldNotContain("Culture=");
        name.ShouldNotContain("PublicKeyToken=");
        name.ShouldBe(
            typeof(Box<>).FullName + "[System.Collections.Generic.Dictionary`2[System.String," + typeof(Plain).FullName + "]]");
    }

    [Fact]
    public void GetStableTypeName_GenericNestedInType_UsesTheDefinitionAndArgumentNames()
    {
        InboxMessageKey.GetStableTypeName(typeof(Outer.InnerGeneric<int>))
            .ShouldBe(typeof(Outer.InnerGeneric<>).FullName + "[System.Int32]");
    }

    [Fact]
    public void GetStableTypeName_Arrays_RenderRankAndElement()
    {
        InboxMessageKey.GetStableTypeName(typeof(int[])).ShouldBe("System.Int32[]");
        InboxMessageKey.GetStableTypeName(typeof(int[,])).ShouldBe("System.Int32[,]");
        InboxMessageKey.GetStableTypeName(typeof(List<Plain>[])).ShouldBe(
            "System.Collections.Generic.List`1[" + typeof(Plain).FullName + "][]");
    }

    [Fact]
    public void GetStableTypeName_GenericDefinition_IsItsFullName()
    {
        InboxMessageKey.GetStableTypeName(typeof(Box<>)).ShouldBe(typeof(Box<>).FullName);
    }

    [Fact]
    public void GetStableTypeName_GenericParameter_FallsBackToItsName()
    {
        var parameter = typeof(Box<>).GetGenericArguments()[0];

        InboxMessageKey.GetStableTypeName(parameter).ShouldBe("T");
    }

    [Fact]
    public void Create_SameGenericWithDifferentArguments_ReturnsDifferentKeys()
    {
        InboxMessageKey.Create("t", typeof(Box<int>), "k")
            .ShouldNotBe(InboxMessageKey.Create("t", typeof(Box<long>), "k"));
    }

    [Fact]
    public void Encode_AbsentUserSegment_DiffersFromEmptyUserSegment()
    {
        var absent = InboxMessageKey.Encode("t", "type", "k", null);
        var empty = InboxMessageKey.Encode("t", "type", "k", "");

        absent.ShouldNotBe(empty);
        empty.Length.ShouldBe(absent.Length + 5);
    }

    [Fact]
    public void Encode_WritesTagLengthAndBigEndianCodeUnits()
    {
        var bytes = InboxMessageKey.Encode("a", "b", "c", null);

        bytes.ShouldBe(new byte[]
        {
            1, 0, 0, 0, 1, 0, (byte)'a',
            2, 0, 0, 0, 1, 0, (byte)'b',
            3, 0, 0, 0, 1, 0, (byte)'c',
        });
    }

    [Fact]
    public void Create_SurrogatePairInClientKey_ReturnsAValidKeyDifferentFromTheSplitHalves()
    {
        var pair = InboxMessageKey.Create("t", typeof(Plain), "\uD83D\uDE00");

        pair.Length.ShouldBe(64);
        pair.ShouldNotBe(InboxMessageKey.Create("t", typeof(Plain), "\uD83D"));
        pair.ShouldBe(InboxMessageKey.Create("t", typeof(Plain), "\uD83D\uDE00"));
    }

    [Fact]
    public void GetStableTypeName_NestedTypeAndNamespaceDotName_AreDifferent()
    {
        InboxMessageKey.GetStableTypeName(typeof(Outer.Inner))
            .ShouldNotBe(InboxMessageKey.GetStableTypeName(typeof(Outer)) + ".Inner");
        InboxMessageKey.GetStableTypeName(typeof(Outer.Inner)).ShouldContain("+Inner");
    }

    [Fact]
    public void Encode_LoneSurrogates_KeepTheirIdentity()
    {
        InboxMessageKey.Encode("t", "type", "\uD800", null)
            .ShouldNotBe(InboxMessageKey.Encode("t", "type", "\uD801", null));
    }
}

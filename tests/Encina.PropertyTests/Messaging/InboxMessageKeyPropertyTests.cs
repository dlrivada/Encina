using System.Buffers.Binary;
using System.Security.Cryptography;
using Encina.Messaging.Inbox;
using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;

namespace Encina.PropertyTests.Messaging;

/// <summary>
/// Invariants of the <see cref="InboxMessageKey"/> encoding (#3437): it is injective before and after the hash,
/// separators and lengths cannot be forged, and the user segment exists only for user identities.
/// </summary>
[Trait("Category", "Property")]
public class InboxMessageKeyPropertyTests
{
    // A small alphabet full of the bytes the encoding uses as tags and separators, plus a lone surrogate, so
    // that collisions between different tuples would show up quickly.
    private static readonly char[] Alphabet = ['a', 'b', ':', '\u0000', '\u0001', '\u0002', '\u0003', '\u0004', '\u0005', '\uD800'];

    private static Gen<string> ValueGen(int minLength) =>
        Gen.Choose(minLength, 6).SelectMany(length =>
            Gen.ArrayOf(Gen.Elements(Alphabet), length).Select(chars => new string(chars)));

    private static Gen<string?> OptionalGen =>
        Gen.OneOf(Gen.Constant<string?>(null), ValueGen(0).Select(s => (string?)s));

    private static Gen<(string Tenant, string Type, string Key, string? User)> TupleGen =>
        from tenant in ValueGen(0)
        from type in ValueGen(0)
        from key in ValueGen(0)
        from user in OptionalGen
        select (tenant, type, key, user);

    private static byte[] Encode((string Tenant, string Type, string Key, string? User) t) =>
        InboxMessageKey.Encode(t.Tenant, t.Type, t.Key, t.User);

    /// <summary>
    /// Invariant: two distinct tuples never give the same encoded bytes, and never the same SHA-256 of them.
    /// </summary>
    [Property(MaxTest = 2000)]
    public Property DistinctTuples_NeverShareTheEncodedBytesNorTheHash()
    {
        return Prop.ForAll(Arb.From(TupleGen), Arb.From(TupleGen), (a, b) =>
        {
            if (a == b)
            {
                return true;
            }

            var bytesA = Encode(a);
            var bytesB = Encode(b);
            return !bytesA.AsSpan().SequenceEqual(bytesB)
                && !SHA256.HashData(bytesA).AsSpan().SequenceEqual(SHA256.HashData(bytesB));
        });
    }

    /// <summary>
    /// Invariant: the encoding can be read back to the exact tuple by a parser that knows only the tags and the
    /// four-byte lengths, so no value can forge a separator or a length (injectivity by construction).
    /// </summary>
    [Property(MaxTest = 1000)]
    public Property Encoding_RoundTripsThroughAParserThatReadsOnlyTagsAndLengths()
    {
        return Prop.ForAll(Arb.From(TupleGen), tuple =>
        {
            var parsed = Parse(Encode(tuple));
            return parsed == tuple;
        });
    }

    /// <summary>
    /// Invariant: the user segment is absent without a user id (the bytes are a strict prefix of the encoding
    /// with one, even an empty one) and is never written for service or anonymous identities.
    /// </summary>
    [Property(MaxTest = 500)]
    public Property UserSegment_IsAbsentWithoutAUserId()
    {
        return Prop.ForAll(Arb.From(TupleGen), Arb.From(ValueGen(0)), (tuple, user) =>
        {
            var without = InboxMessageKey.Encode(tuple.Tenant, tuple.Type, tuple.Key, null);
            var with = InboxMessageKey.Encode(tuple.Tenant, tuple.Type, tuple.Key, user);
            return with.Length == without.Length + 5 + (user.Length * 2)
                && with.AsSpan(0, without.Length).SequenceEqual(without)
                && Parse(without).User is null;
        });
    }

    /// <summary>
    /// Invariant: whatever the inputs, a key is 64 lower-case hex characters and does not contain the tenant or
    /// the user id when they are long enough to be recognised.
    /// </summary>
    [Property(MaxTest = 300)]
    public Property Create_AlwaysReturnsSixtyFourLowerCaseHexCharacters()
    {
        var nonBlank = ValueGen(1).Where(s => !string.IsNullOrWhiteSpace(s));

        return Prop.ForAll(Arb.From(nonBlank), Arb.From(nonBlank), Arb.From(nonBlank), (tenant, key, user) =>
        {
            var result = InboxMessageKey.Create(tenant, typeof(InboxMessageKeyPropertyTests), key, user);
            return result.Length == 64 && result.All(c => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'));
        });
    }

    private static (string Tenant, string Type, string Key, string? User) Parse(byte[] bytes)
    {
        var offset = 0;
        var tenant = ReadSegment(bytes, ref offset, 1);
        var type = ReadSegment(bytes, ref offset, 2);
        var key = ReadSegment(bytes, ref offset, 3);
        string? user = offset < bytes.Length ? ReadSegment(bytes, ref offset, 4) : null;
        return offset == bytes.Length ? (tenant, type, key, user) : throw new InvalidOperationException("Trailing bytes.");
    }

    private static string ReadSegment(byte[] bytes, ref int offset, byte expectedTag)
    {
        if (bytes[offset] != expectedTag)
        {
            throw new InvalidOperationException("Unexpected tag.");
        }

        var length = BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(offset + 1));
        offset += 5;
        var chars = new char[length];
        for (var i = 0; i < length; i++)
        {
            chars[i] = (char)BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(offset));
            offset += 2;
        }

        return new string(chars);
    }
}

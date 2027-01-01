using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Encina.Messaging.Inbox;

/// <summary>
/// Builds the idempotency key that scopes a client-supplied key to a tenant, a request type and, for user
/// identities, a user.
/// </summary>
/// <remarks>
/// <para>
/// The key is the SHA-256 of a length-prefixed tuple of the tenant, the request type, the client key and, only
/// when a user id is given, the user id, rendered as 64 lower-case hexadecimal characters. The hash is
/// fixed-width (it fits every <c>MessageId</c> column), cannot be parsed back and never exposes the tenant or the
/// user id, which are personal data: they appear only as hash input.
/// </para>
/// <para>
/// The encoding before the hash is injective: every segment is a one-byte tag, a four-byte big-endian length
/// (in UTF-16 code units) and the code units themselves, so no value can forge a separator or a length, and an
/// absent user segment (no bytes at all) differs from an empty one (a tag and a zero length).
/// </para>
/// <para>
/// The builder is a pure function. It does not decide what a missing tenant means: the caller passes the
/// tenant of its context, or <see cref="DefaultTenant"/> when multi-tenancy is off, or refuses the request when
/// multi-tenancy is on and the tenant is missing.
/// </para>
/// <para>
/// <see cref="DefaultTenant"/> is an ordinary string, so a real tenant with that id shares keys with single-tenant
/// mode. The inputs are not length-capped: the caller must cap the client key length, because the builder
/// allocates about twice the input size in bytes.
/// </para>
/// </remarks>
public static class InboxMessageKey
{
    /// <summary>
    /// The tenant a caller passes when multi-tenancy is off.
    /// </summary>
    public const string DefaultTenant = "default";

    private const byte TenantTag = 1;
    private const byte RequestTypeTag = 2;
    private const byte ClientKeyTag = 3;
    private const byte UserTag = 4;

    private const int SegmentHeaderSize = 1 + sizeof(int);

    /// <summary>
    /// Builds the idempotency key of a delivery.
    /// </summary>
    /// <param name="tenantId">The tenant of the request, or <see cref="DefaultTenant"/> when multi-tenancy is off.</param>
    /// <param name="requestType">The request type; it is reduced to a stable name without assembly or version.</param>
    /// <param name="clientKey">The key the client sent.</param>
    /// <param name="userId">
    /// The id of the authenticated user, or <see langword="null"/> for service and anonymous identities, which add
    /// no user segment.
    /// </param>
    /// <returns>64 lower-case hexadecimal characters.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="tenantId"/>, <paramref name="requestType"/> or <paramref name="clientKey"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="tenantId"/> or <paramref name="clientKey"/> is empty or whitespace, or
    /// <paramref name="userId"/> is empty or whitespace.
    /// </exception>
    public static string Create(string tenantId, Type requestType, string clientKey, string? userId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tenantId);
        ArgumentNullException.ThrowIfNull(requestType);
        ArgumentException.ThrowIfNullOrWhiteSpace(clientKey);
        if (userId is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        }

        var encoded = Encode(tenantId, GetStableTypeName(requestType), clientKey, userId);
        return Convert.ToHexStringLower(SHA256.HashData(encoded));
    }

    /// <summary>
    /// Builds the stable name of a type: its <see cref="Type.FullName"/> with closed generic arguments rendered by
    /// their own stable names, and no assembly or version.
    /// </summary>
    /// <param name="type">The type to name.</param>
    /// <returns>The stable name, for example <c>Ns.Outer+Inner`1[Ns.Arg,System.Int32[]]</c>.</returns>
    internal static string GetStableTypeName(Type type)
    {
        if (type.IsArray)
        {
            return ArrayName(type);
        }

        if (type.IsGenericType && !type.IsGenericTypeDefinition)
        {
            return ClosedGenericName(type);
        }

        return type.FullName ?? type.Name;
    }

    private static string ArrayName(Type type)
    {
        var element = GetStableTypeName(type.GetElementType()!);
        return type.IsSZArray ? element + "[]" : element + "[" + new string(',', type.GetArrayRank() - 1) + "]";
    }

    private static string ClosedGenericName(Type type)
    {
        var definition = type.GetGenericTypeDefinition().FullName!;
        var arguments = string.Join(',', type.GetGenericArguments().Select(GetStableTypeName));
        return definition + "[" + arguments + "]";
    }

    /// <summary>
    /// Encodes the tuple before it is hashed. The user segment is written only when <paramref name="userId"/> is
    /// not <see langword="null"/>.
    /// </summary>
    internal static byte[] Encode(string tenantId, string requestTypeName, string clientKey, string? userId)
    {
        var size = SegmentSize(tenantId) + SegmentSize(requestTypeName) + SegmentSize(clientKey)
            + (userId is null ? 0 : SegmentSize(userId));
        var buffer = new byte[size];

        var offset = WriteSegment(buffer, 0, TenantTag, tenantId);
        offset = WriteSegment(buffer, offset, RequestTypeTag, requestTypeName);
        offset = WriteSegment(buffer, offset, ClientKeyTag, clientKey);
        if (userId is not null)
        {
            WriteSegment(buffer, offset, UserTag, userId);
        }

        return buffer;
    }

    private static int SegmentSize(string value) => SegmentHeaderSize + (value.Length * sizeof(char));

    // Each UTF-16 code unit is written as two big-endian bytes, so a lone surrogate keeps its identity instead of
    // being replaced by an encoder fallback (which would make two different strings encode alike).
    private static int WriteSegment(byte[] buffer, int offset, byte tag, string value)
    {
        buffer[offset] = tag;
        BinaryPrimitives.WriteInt32BigEndian(buffer.AsSpan(offset + 1), value.Length);
        var position = offset + SegmentHeaderSize;
        foreach (var unit in value)
        {
            BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(position), unit);
            position += sizeof(char);
        }

        return position;
    }
}

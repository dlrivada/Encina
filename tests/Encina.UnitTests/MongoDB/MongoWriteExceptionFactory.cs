using System.Net;
using System.Runtime.CompilerServices;

using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.Core.Clusters;
using MongoDB.Driver.Core.Connections;
using MongoDB.Driver.Core.Servers;

namespace Encina.UnitTests.MongoDB;

/// <summary>
/// Builds the <see cref="MongoWriteException"/> the driver raises for a failed write. <see cref="WriteError"/> has no
/// public constructor (the driver builds it from a server reply), so this is the single place that reaches the internal
/// one, through <see cref="UnsafeAccessorAttribute"/>, and says what to fix when a driver upgrade changes it.
/// </summary>
internal static class MongoWriteExceptionFactory
{
    public static MongoWriteException Create(ServerErrorCategory category)
    {
        WriteError writeError;
        try
        {
            writeError = NewWriteError(category, 11000, "write failed", []);
        }
        catch (MissingMethodException ex)
        {
            throw new InvalidOperationException(
                "MongoDB.Driver no longer has the internal WriteError(ServerErrorCategory, int, string, BsonDocument) " +
                $"constructor; update {nameof(MongoWriteExceptionFactory)} to match the upgraded driver.",
                ex);
        }

        var connectionId = new ConnectionId(new ServerId(new ClusterId(1), new DnsEndPoint("localhost", 27017)));
        return new MongoWriteException(connectionId, writeError, null, null);
    }

    [UnsafeAccessor(UnsafeAccessorKind.Constructor)]
    private static extern WriteError NewWriteError(ServerErrorCategory category, int code, string message, BsonDocument details);
}

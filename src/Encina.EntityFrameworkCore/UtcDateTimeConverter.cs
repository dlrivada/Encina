using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Encina.EntityFrameworkCore;

/// <summary>
/// The value converter of every <see cref="DateTime"/> instant of the messaging entity configurations.
/// </summary>
/// <remarks>
/// Every instant is written as UTC (<see cref="DateTimeKind.Local"/> is converted, <see cref="DateTimeKind.Utc"/> is
/// kept, <see cref="DateTimeKind.Unspecified"/> is taken as UTC and relabelled with the same ticks) and read back with
/// <see cref="DateTimeKind.Utc"/>: SQL Server and MySQL return <see cref="DateTimeKind.Unspecified"/>, and Npgsql
/// rejects <see cref="DateTimeKind.Unspecified"/> for <c>timestamptz</c>. The converter applies to change tracking,
/// <c>Add</c> and the values of <c>ExecuteUpdate</c>, and the same instance serves nullable properties.
/// </remarks>
internal static class UtcDateTimeConverter
{
    /// <summary>The shared converter instance.</summary>
    public static readonly ValueConverter<DateTime, DateTime> Instance = new(
        value => value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : DateTime.SpecifyKind(value, DateTimeKind.Utc),
        value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
}

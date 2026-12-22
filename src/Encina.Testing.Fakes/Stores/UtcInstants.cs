namespace Encina.Testing.Fakes.Stores;

/// <summary>
/// The rule the fake stores apply to every instant they keep or compare: a <see cref="DateTimeKind.Local"/> one
/// becomes its UTC equivalent and an <see cref="DateTimeKind.Unspecified"/> one is taken as UTC, so a stored instant
/// always has the UTC kind and compares correctly whatever the zone of the process.
/// </summary>
internal static class UtcInstants
{
    public static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    public static DateTime? ToUtc(DateTime? value) => value is { } instant ? ToUtc(instant) : null;
}

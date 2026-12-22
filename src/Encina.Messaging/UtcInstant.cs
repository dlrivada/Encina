namespace Encina.Messaging;

/// <summary>
/// Normalizes an instant to UTC before a store writes it, so every provider persists the same instant for the
/// same input.
/// </summary>
/// <remarks>
/// <see cref="DateTimeKind.Local"/> is converted, <see cref="DateTimeKind.Utc"/> is kept and
/// <see cref="DateTimeKind.Unspecified"/> is taken as UTC (relabelled, same ticks), as the fakes and the EF Core
/// dead letter converter do. Some providers (Npgsql for <c>timestamptz</c>) reject an Unspecified value, and
/// writing a Local one unconverted would store a different instant.
/// </remarks>
internal static class UtcInstant
{
    /// <summary>Returns <paramref name="value"/> as a <see cref="DateTimeKind.Utc"/> instant.</summary>
    // crap-exempt: single-question switch — maps the DateTimeKind of an instant to a UTC instant.
    internal static DateTime Utc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    /// <summary>Returns <paramref name="value"/> as a UTC instant, or <see langword="null"/> when it has no value.</summary>
    internal static DateTime? Utc(DateTime? value) => value.HasValue ? Utc(value.Value) : null;
}

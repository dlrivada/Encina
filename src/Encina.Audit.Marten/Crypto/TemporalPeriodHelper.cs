using System.Globalization;

namespace Encina.Audit.Marten.Crypto;

/// <summary>
/// Utility methods for computing temporal key period identifiers from timestamps.
/// </summary>
/// <remarks>
/// <para>
/// Period identifiers are formatted based on the configured <see cref="TemporalKeyGranularity"/>:
/// <list type="bullet">
/// <item><see cref="TemporalKeyGranularity.Monthly"/> — <c>"2026-03"</c> (ISO 8601 year-month)</item>
/// <item><see cref="TemporalKeyGranularity.Quarterly"/> — <c>"2026-Q1"</c> (year-quarter)</item>
/// <item><see cref="TemporalKeyGranularity.Yearly"/> — <c>"2026"</c> (year only)</item>
/// </list>
/// </para>
/// <para>
/// All period identifiers are deterministic: the same timestamp and granularity always
/// produce the same period string. This enables consistent key lookup during both
/// encryption (write path) and decryption (read path).
/// </para>
/// </remarks>
public static class TemporalPeriodHelper
{
    /// <summary>
    /// Computes the period identifier for a given timestamp and granularity.
    /// </summary>
    /// <param name="timestamp">The UTC timestamp to compute the period for.</param>
    /// <param name="granularity">The time-partitioning granularity.</param>
    /// <returns>
    /// A period identifier string (e.g., <c>"2026-03"</c>, <c>"2026-Q1"</c>, or <c>"2026"</c>).
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="granularity"/> is not a valid <see cref="TemporalKeyGranularity"/> value.
    /// </exception>
    /// <example>
    /// <code>
    /// var period = TemporalPeriodHelper.GetPeriod(
    ///     new DateTimeOffset(2026, 3, 15, 10, 30, 0, TimeSpan.Zero),
    ///     TemporalKeyGranularity.Monthly);
    /// // Returns: "2026-03"
    ///
    /// var quarterPeriod = TemporalPeriodHelper.GetPeriod(
    ///     new DateTimeOffset(2026, 3, 15, 10, 30, 0, TimeSpan.Zero),
    ///     TemporalKeyGranularity.Quarterly);
    /// // Returns: "2026-Q1"
    /// </code>
    /// </example>
    public static string GetPeriod(DateTimeOffset timestamp, TemporalKeyGranularity granularity) =>
        granularity switch
        {
            TemporalKeyGranularity.Monthly => timestamp.ToString("yyyy-MM", CultureInfo.InvariantCulture),
            TemporalKeyGranularity.Quarterly => $"{timestamp.Year}-Q{GetQuarter(timestamp.Month)}",
            TemporalKeyGranularity.Yearly => timestamp.Year.ToString(CultureInfo.InvariantCulture),
            _ => throw new ArgumentOutOfRangeException(nameof(granularity), granularity, "Invalid temporal key granularity.")
        };

    /// <summary>
    /// Computes the period identifier for a given <see cref="DateTime"/> and granularity.
    /// </summary>
    /// <param name="timestampUtc">The UTC timestamp to compute the period for.</param>
    /// <param name="granularity">The time-partitioning granularity.</param>
    /// <returns>
    /// A period identifier string (e.g., <c>"2026-03"</c>, <c>"2026-Q1"</c>, or <c>"2026"</c>).
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="granularity"/> is not a valid <see cref="TemporalKeyGranularity"/> value.
    /// </exception>
    public static string GetPeriod(DateTime timestampUtc, TemporalKeyGranularity granularity) =>
        GetPeriod(new DateTimeOffset(timestampUtc, TimeSpan.Zero), granularity);

    /// <summary>
    /// Formats a temporal key identifier following the convention <c>"temporal:{period}:v{version}"</c>.
    /// </summary>
    /// <param name="period">The time period (e.g., <c>"2026-03"</c>).</param>
    /// <param name="version">The key version number.</param>
    /// <returns>The formatted key identifier.</returns>
    public static string FormatKeyId(string period, int version) =>
        $"temporal:{period}:v{version}";

    /// <summary>
    /// Formats the destroyed marker document ID for a time period.
    /// </summary>
    /// <param name="period">The time period (e.g., <c>"2026-03"</c>).</param>
    /// <returns>The formatted destroyed marker identifier.</returns>
    public static string FormatDestroyedMarkerId(string period) =>
        $"temporal-destroyed:{period}";

    /// <summary>
    /// Enumerates all period identifiers between two timestamps (inclusive) for the given granularity.
    /// </summary>
    /// <param name="fromUtc">The start timestamp (inclusive).</param>
    /// <param name="toUtc">The end timestamp (inclusive).</param>
    /// <param name="granularity">The time-partitioning granularity.</param>
    /// <returns>An enumerable of period identifier strings, in chronological order.</returns>
    /// <remarks>
    /// Used by <c>DestroyKeysBeforeAsync</c> to determine which periods need to be destroyed
    /// when given a cutoff date.
    /// </remarks>
    public static IEnumerable<string> EnumeratePeriods(
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        TemporalKeyGranularity granularity)
    {
        var current = GetPeriodStart(fromUtc, granularity);
        var end = toUtc;

        while (current <= end)
        {
            yield return GetPeriod(current, granularity);
            current = AdvancePeriod(current, granularity);
        }
    }

    /// <summary>
    /// Attempts to parse a period string back into its start date as a <see cref="DateTimeOffset"/>.
    /// </summary>
    /// <param name="period">The period string (e.g., <c>"2020-01"</c>, <c>"2026-Q1"</c>, or <c>"2026"</c>).</param>
    /// <param name="granularity">The time-partitioning granularity used to interpret the period string.</param>
    /// <param name="periodStart">
    /// When this method returns <c>true</c>, contains the start of the period as a UTC <see cref="DateTimeOffset"/>.
    /// </param>
    /// <returns><c>true</c> if the period string was successfully parsed; otherwise, <c>false</c>.</returns>
    /// <remarks>
    /// <para>
    /// Parsing rules by granularity:
    /// <list type="bullet">
    /// <item><see cref="TemporalKeyGranularity.Monthly"/> — expects <c>"yyyy-MM"</c> format.</item>
    /// <item><see cref="TemporalKeyGranularity.Quarterly"/> — expects <c>"yyyy-QN"</c> format (N = 1–4).</item>
    /// <item><see cref="TemporalKeyGranularity.Yearly"/> — expects <c>"yyyy"</c> format.</item>
    /// </list>
    /// </para>
    /// </remarks>
    public static bool TryParsePeriodToDate(
        string period,
        TemporalKeyGranularity granularity,
        out DateTimeOffset periodStart)
    {
        periodStart = default;

        if (string.IsNullOrWhiteSpace(period))
        {
            return false;
        }

        switch (granularity)
        {
            case TemporalKeyGranularity.Monthly:
                if (DateTimeOffset.TryParseExact(
                    period, "yyyy-MM", CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                    out periodStart))
                {
                    return true;
                }
                return false;

            case TemporalKeyGranularity.Quarterly:
                // Expected format: "yyyy-QN"
                if (period.Length >= 6 &&
                    period[4] == '-' &&
                    period[5] == 'Q' &&
                    int.TryParse(period.AsSpan(0, 4), out var qYear) &&
                    period.Length >= 7 &&
                    int.TryParse(period.AsSpan(6), out var quarter) &&
                    quarter is >= 1 and <= 4)
                {
                    var month = (quarter - 1) * 3 + 1;
                    periodStart = new DateTimeOffset(qYear, month, 1, 0, 0, 0, TimeSpan.Zero);
                    return true;
                }
                return false;

            case TemporalKeyGranularity.Yearly:
                if (int.TryParse(period, out var year) && year is >= 1 and <= 9999)
                {
                    periodStart = new DateTimeOffset(year, 1, 1, 0, 0, 0, TimeSpan.Zero);
                    return true;
                }
                return false;

            default:
                return false;
        }
    }

    /// <summary>
    /// Attempts to compute the exclusive end of a period: the start of the next one. A retention purge destroys a
    /// period only when this instant is at or before its cutoff.
    /// </summary>
    /// <returns>
    /// <c>false</c> when the period string cannot be parsed or the period starts in year 9999: every period of that
    /// year is rejected, so that none of their ends has to be computed past the representable range.
    /// </returns>
    internal static bool TryParsePeriodEnd(
        string period,
        TemporalKeyGranularity granularity,
        out DateTimeOffset periodEnd)
    {
        periodEnd = default;

        if (!TryParsePeriodToDate(period, granularity, out var start) || start.Year == DateTimeOffset.MaxValue.Year)
        {
            return false;
        }

        periodEnd = AdvancePeriod(start, granularity);
        return true;
    }

    /// <summary>
    /// Returns the calendar quarter (1–4) for a given month.
    /// </summary>
    private static int GetQuarter(int month) => (month - 1) / 3 + 1;

    /// <summary>
    /// Gets the start of the period containing the given timestamp.
    /// </summary>
    private static DateTimeOffset GetPeriodStart(DateTimeOffset timestamp, TemporalKeyGranularity granularity) =>
        granularity switch
        {
            TemporalKeyGranularity.Monthly => new DateTimeOffset(timestamp.Year, timestamp.Month, 1, 0, 0, 0, TimeSpan.Zero),
            TemporalKeyGranularity.Quarterly => new DateTimeOffset(timestamp.Year, (GetQuarter(timestamp.Month) - 1) * 3 + 1, 1, 0, 0, 0, TimeSpan.Zero),
            TemporalKeyGranularity.Yearly => new DateTimeOffset(timestamp.Year, 1, 1, 0, 0, 0, TimeSpan.Zero),
            _ => throw new ArgumentOutOfRangeException(nameof(granularity), granularity, "Invalid temporal key granularity.")
        };

    /// <summary>
    /// Advances a timestamp to the start of the next period.
    /// </summary>
    private static DateTimeOffset AdvancePeriod(DateTimeOffset current, TemporalKeyGranularity granularity) =>
        granularity switch
        {
            TemporalKeyGranularity.Monthly => current.AddMonths(1),
            TemporalKeyGranularity.Quarterly => current.AddMonths(3),
            TemporalKeyGranularity.Yearly => current.AddYears(1),
            _ => throw new ArgumentOutOfRangeException(nameof(granularity), granularity, "Invalid temporal key granularity.")
        };
}

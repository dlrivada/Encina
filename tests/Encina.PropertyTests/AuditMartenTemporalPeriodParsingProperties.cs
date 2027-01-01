using Encina.Audit.Marten;
using Encina.Audit.Marten.Crypto;

using FsCheck.Xunit;

namespace Encina.PropertyTests;

/// <summary>
/// Issue #4507: a period written by <see cref="TemporalPeriodHelper.GetPeriod(DateTimeOffset, TemporalKeyGranularity)"/>
/// parses back to the first instant of that period, for every year the calendar represents (including the unpadded
/// years below 1000 and year 9999).
/// </summary>
[Trait("Category", "Property")]
[Trait("Provider", "Marten")]
public sealed class AuditMartenTemporalPeriodParsingProperties
{
    private const int SecondsPerDay = 86_400;

    [Property(MaxTest = 500)]
    public bool ParsingAWrittenPeriod_ReturnsTheFirstInstantOfThePeriodHoldingTheTimestamp(
        uint yearSeed, uint daySeed, uint secondSeed, byte granularitySeed)
    {
        var year = 1 + (int)(yearSeed % 9999);
        var daysInYear = DateTime.IsLeapYear(year) ? 366 : 365;
        var timestamp = new DateTimeOffset(year, 1, 1, 0, 0, 0, TimeSpan.Zero)
            .AddDays(daySeed % (uint)daysInYear)
            .AddSeconds(secondSeed % SecondsPerDay);
        var granularities = Enum.GetValues<TemporalKeyGranularity>();
        var granularity = granularities[granularitySeed % granularities.Length];
        var period = TemporalPeriodHelper.GetPeriod(timestamp, granularity);

        var parsed = TemporalPeriodHelper.TryParsePeriodToDate(period, granularity, out var start);

        return parsed
            && start.Offset == TimeSpan.Zero
            && start <= timestamp
            && TemporalPeriodHelper.GetPeriod(start, granularity) == period
            && IsFirstInstant(start, granularity, period);
    }

    private static bool IsFirstInstant(DateTimeOffset start, TemporalKeyGranularity granularity, string period) =>
        start == DateTimeOffset.MinValue
        || TemporalPeriodHelper.GetPeriod(start.AddTicks(-1), granularity) != period;
}

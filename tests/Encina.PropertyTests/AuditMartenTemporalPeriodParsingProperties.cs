using Encina.Audit.Marten;
using Encina.Audit.Marten.Crypto;

using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;

using Shouldly;

namespace Encina.PropertyTests;

/// <summary>
/// Issue #4507: a period written by <see cref="TemporalPeriodHelper.GetPeriod(DateTimeOffset, TemporalKeyGranularity)"/>
/// parses back to the first instant of that period, for every year the calendar represents (1 to 9999).
/// </summary>
[Trait("Category", "Property")]
[Trait("Provider", "Marten")]
public sealed class AuditMartenTemporalPeriodParsingProperties
{
    private const int LastSecondOfDay = 86_399;

    // Gen.Choose is not limited by the FsCheck size, so the whole calendar is sampled.
    [Property(MaxTest = 1000)]
    public Property ParsingAWrittenPeriod_ReturnsTheFirstInstantOfThePeriodHoldingTheTimestamp()
    {
        var cases =
            from year in Gen.Choose(1, 9999)
            from day in Gen.Choose(0, 365)
            from second in Gen.Choose(0, LastSecondOfDay)
            from granularity in Gen.Elements(Enum.GetValues<TemporalKeyGranularity>())
            select (Timestamp: Timestamp(year, day, second), Granularity: granularity);

        return Prop.ForAll(cases.ToArbitrary(), c => RoundTrips(c.Timestamp, c.Granularity));
    }

    [Theory]
    [InlineData(1, 0, 0)]
    [InlineData(999, 364, LastSecondOfDay)]
    [InlineData(1000, 0, 0)]
    [InlineData(2024, 59, 0)]
    [InlineData(2026, 364, LastSecondOfDay)]
    [InlineData(9999, 364, LastSecondOfDay)]
    public void ParsingAWrittenPeriod_RoundTripsAtTheCalendarEdges(int year, int day, int second)
    {
        foreach (var granularity in Enum.GetValues<TemporalKeyGranularity>())
        {
            RoundTrips(Timestamp(year, day, second), granularity).ShouldBeTrue($"{year}/{day}/{second} {granularity}");
        }
    }

    private static DateTimeOffset Timestamp(int year, int day, int second) =>
        new DateTimeOffset(year, 1, 1, 0, 0, 0, TimeSpan.Zero)
            .AddDays(day % (DateTime.IsLeapYear(year) ? 366 : 365))
            .AddSeconds(second);

    private static bool RoundTrips(DateTimeOffset timestamp, TemporalKeyGranularity granularity)
    {
        var period = TemporalPeriodHelper.GetPeriod(timestamp, granularity);

        return TemporalPeriodHelper.TryParsePeriodToDate(period, granularity, out var start)
            && start.Offset == TimeSpan.Zero
            && start <= timestamp
            && TemporalPeriodHelper.GetPeriod(start, granularity) == period
            && (start == DateTimeOffset.MinValue
                || TemporalPeriodHelper.GetPeriod(start.AddTicks(-1), granularity) != period);
    }
}

namespace Encina.UnitTests.Support;

/// <summary>
/// The collection of tests that change the time zone of the process, so they never run beside other tests.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ProcessTimeZoneIsolation
{
    /// <summary>The name to pass to <see cref="CollectionAttribute"/>.</summary>
    public const string Name = "ProcessTimeZone";
}

/// <summary>
/// Changes the time zone of the process through <c>TZ</c> (read by .NET on Linux and macOS) until disposed, so a
/// test can tell a real <c>ToUniversalTime()</c> from a relabelled <see cref="DateTimeKind"/> on a UTC runner,
/// where local and UTC ticks are equal. A class that uses it belongs to <see cref="ProcessTimeZoneIsolation"/>.
/// </summary>
internal sealed class ProcessTimeZoneOverride : IDisposable
{
    /// <summary>A zone whose offset (+05:45) is not a whole hour, so no UTC offset arithmetic cancels out.</summary>
    public const string NonUtcZone = "Asia/Kathmandu";

    private readonly string? _previous = Environment.GetEnvironmentVariable("TZ");

    public ProcessTimeZoneOverride(string timeZoneId = NonUtcZone) => Apply(timeZoneId);

    public void Dispose() => Apply(_previous);

    /// <summary>
    /// Skips the test when the local zone still has no offset at <paramref name="utcInstant"/> (Windows ignores
    /// <c>TZ</c>, so on a UTC Windows machine the override cannot show the conversion).
    /// </summary>
    public static void SkipWhenLocalIsUtc(DateTime utcInstant)
        => Assert.SkipWhen(
            utcInstant.ToLocalTime().Ticks == utcInstant.Ticks,
            "The local zone is UTC and this platform ignores TZ, so a missing conversion cannot show.");

    private static void Apply(string? timeZoneId)
    {
        Environment.SetEnvironmentVariable("TZ", timeZoneId);
        TimeZoneInfo.ClearCachedData();
    }
}

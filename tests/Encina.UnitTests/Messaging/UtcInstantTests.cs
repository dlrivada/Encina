using Encina.Messaging;
using Encina.Testing.Shouldly;
using Encina.UnitTests.Support;

namespace Encina.UnitTests.Messaging;

/// <summary>
/// <see cref="UtcInstant"/> converts Local, keeps Utc and takes Unspecified as UTC (#5402). The Local test moves
/// the process zone off UTC, because on a UTC runner local and UTC ticks are equal and a missing conversion would pass.
/// </summary>
[Collection(ProcessTimeZoneIsolation.Name)]
public sealed class UtcInstantTests
{
    private static readonly DateTime Start = new(2026, 3, 10, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Utc_UtcValue_IsKeptUnchanged()
    {
        var result = UtcInstant.Utc(Start);

        result.ShouldBe(Start);
        result.Kind.ShouldBe(DateTimeKind.Utc);
    }

    [Fact]
    public void Utc_UnspecifiedValue_IsRelabelledAsUtcWithTheSameTicks()
    {
        using var zone = new ProcessTimeZoneOverride();
        var unspecified = new DateTime(Start.Ticks, DateTimeKind.Unspecified);

        var result = UtcInstant.Utc(unspecified);

        result.Kind.ShouldBe(DateTimeKind.Utc);
        result.Ticks.ShouldBe(Start.Ticks);
    }

    [Fact]
    public void Utc_LocalValue_IsConvertedToTheEquivalentUtcInstant()
    {
        using var zone = new ProcessTimeZoneOverride();
        ProcessTimeZoneOverride.SkipWhenLocalIsUtc(Start);

        var result = UtcInstant.Utc(Start.ToLocalTime());

        result.Kind.ShouldBe(DateTimeKind.Utc);
        result.ShouldBe(Start);
    }

    [Fact]
    public void Utc_NullableWithoutValue_ReturnsNull()
    {
        UtcInstant.Utc((DateTime?)null).ShouldBeNull();
    }

    [Theory]
    [InlineData(DateTimeKind.Utc)]
    [InlineData(DateTimeKind.Unspecified)]
    public void Utc_NullableWithValue_AppliesTheSameRules(DateTimeKind kind)
    {
        var result = UtcInstant.Utc((DateTime?)new DateTime(Start.Ticks, kind));

        result.ShouldNotBeNull();
        result.Value.Kind.ShouldBe(DateTimeKind.Utc);
        result.Value.Ticks.ShouldBe(Start.Ticks);
    }

    [Fact]
    public void Utc_NullableLocalValue_IsConvertedToTheEquivalentUtcInstant()
    {
        using var zone = new ProcessTimeZoneOverride();
        ProcessTimeZoneOverride.SkipWhenLocalIsUtc(Start);

        var result = UtcInstant.Utc((DateTime?)Start.ToLocalTime());

        result.ShouldBe(Start);
        result!.Value.Kind.ShouldBe(DateTimeKind.Utc);
    }
}

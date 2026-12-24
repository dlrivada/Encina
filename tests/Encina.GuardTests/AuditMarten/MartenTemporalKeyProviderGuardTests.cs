using Encina.Audit.Marten;
using Encina.Audit.Marten.Crypto;
using Marten;

namespace Encina.GuardTests.AuditMarten;

public class MartenTemporalKeyProviderGuardTests
{
    [Fact]
    public void Constructor_NullSession_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new MartenTemporalKeyProvider(
                null!,
                TimeProvider.System,
                NullLogger<MartenTemporalKeyProvider>.Instance));
    }

    [Fact]
    public void Constructor_NullTimeProvider_Throws()
    {
        var session = Substitute.For<IDocumentSession>();

        Should.Throw<ArgumentNullException>(() =>
            new MartenTemporalKeyProvider(
                session,
                null!,
                NullLogger<MartenTemporalKeyProvider>.Instance));
    }

    [Fact]
    public void Constructor_NullLogger_Throws()
    {
        var session = Substitute.For<IDocumentSession>();

        Should.Throw<ArgumentNullException>(() =>
            new MartenTemporalKeyProvider(
                session,
                TimeProvider.System,
                null!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task GetKeyAsync_BlankPeriod_Throws(string? period)
    {
        var sut = new MartenTemporalKeyProvider(
            Substitute.For<IDocumentSession>(), TimeProvider.System, NullLogger<MartenTemporalKeyProvider>.Instance);

        await Should.ThrowAsync<ArgumentException>(async () => await sut.GetKeyAsync(period!));
    }

    [Fact]
    public async Task GetOrCreateKeyAsync_NullPeriod_Throws()
    {
        var session = Substitute.For<IDocumentSession>();
        var sut = new MartenTemporalKeyProvider(
            session, TimeProvider.System, NullLogger<MartenTemporalKeyProvider>.Instance);

        await Should.ThrowAsync<ArgumentException>(async () =>
            await sut.GetOrCreateKeyAsync(null!));
    }

    [Fact]
    public async Task GetOrCreateKeyAsync_EmptyPeriod_Throws()
    {
        var session = Substitute.For<IDocumentSession>();
        var sut = new MartenTemporalKeyProvider(
            session, TimeProvider.System, NullLogger<MartenTemporalKeyProvider>.Instance);

        await Should.ThrowAsync<ArgumentException>(async () =>
            await sut.GetOrCreateKeyAsync(""));
    }

    [Fact]
    public async Task GetOrCreateKeyAsync_WhitespacePeriod_Throws()
    {
        var session = Substitute.For<IDocumentSession>();
        var sut = new MartenTemporalKeyProvider(
            session, TimeProvider.System, NullLogger<MartenTemporalKeyProvider>.Instance);

        await Should.ThrowAsync<ArgumentException>(async () =>
            await sut.GetOrCreateKeyAsync("  "));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task GetKeyAsync_VersionOfAMarkedOrMissingKey_ReturnsLeft(bool marked)
    {
        var session = Substitute.For<IDocumentSession>();
        session.LoadAsync<TemporalKeyDestroyedMarker>(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(marked ? new TemporalKeyDestroyedMarker { Period = "2020-01" } : null);
        var sut = new MartenTemporalKeyProvider(
            session, TimeProvider.System, NullLogger<MartenTemporalKeyProvider>.Instance);

        var result = await sut.GetKeyAsync("2020-01", 1);

        result.IsLeft.ShouldBeTrue();
    }

    [Fact]
    public void TemporalPeriodHelper_UndefinedGranularity_Throws()
    {
        var at = new DateTimeOffset(2020, 1, 1, 0, 0, 0, TimeSpan.Zero);

        Should.Throw<ArgumentOutOfRangeException>(() => TemporalPeriodHelper.GetPeriod(at, (TemporalKeyGranularity)99));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    [InlineData("2020-01")]
    public void TemporalPeriodHelper_TryParseWithABlankPeriodOrUndefinedGranularity_ReturnsFalse(string? period)
    {
        TemporalPeriodHelper.TryParsePeriodToDate(period!, (TemporalKeyGranularity)99, out _).ShouldBeFalse();
    }

    [Fact]
    public async Task InMemoryProvider_UnparsablePeriod_IsNeverDestroyed()
    {
        var sut = new InMemoryTemporalKeyProvider(TimeProvider.System, NullLogger<InMemoryTemporalKeyProvider>.Instance);
        (await sut.GetOrCreateKeyAsync("not-a-period")).IsRight.ShouldBeTrue();

        var result = await sut.DestroyKeysBeforeAsync(
            new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc), TemporalKeyGranularity.Monthly);

        result.Match(Right: count => count, Left: _ => -1).ShouldBe(0);
    }
}

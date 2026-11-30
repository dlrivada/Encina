using System.Text.Json;
using Encina.Caching;
using Encina.Testing;
using LanguageExt;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.Caching;

/// <summary>
/// Pins what the distributed idempotency behavior writes into the cache and what it makes of the
/// entry after the cache serializer has turned it into bytes and back (issue #4558).
/// </summary>
public sealed class DistributedIdempotencyEntryRoundTripTests
{
    private const string Key = "idem:tenant-1:key-1";

    private readonly ICacheProvider _cacheProvider = Substitute.For<ICacheProvider>();
    private readonly CachingOptions _options = new()
    {
        EnableDistributedIdempotency = true,
        IdempotencyKeyPrefix = "idem",
        IdempotencyTtl = TimeSpan.FromHours(1),
        ThrowOnCacheErrors = true
    };

    [Fact]
    public async Task StoredEntry_OfASuccessfulRequest_HoldsNoErrorAndSurvivesTheJsonRoundTrip()
    {
        // Arrange
        var completed = await CaptureCompletedEntryAsync(Right<EncinaError, string>("done"));

        // Act
        var restored = RoundTrip(completed);
        var replay = await ReplayAsync(restored);

        // Assert
        completed.HasError.ShouldBeFalse();
        completed.Error.ShouldBeNull();
        restored.Error.ShouldBeNull();
        restored.IsSuccess.ShouldBeTrue();
        replay.ShouldBeSuccess().ShouldBe("done");
    }

    [Fact]
    public async Task StoredEntry_OfAFailedRequest_HoldsTheErrorAndSurvivesTheJsonRoundTrip()
    {
        // Arrange
        var completed = await CaptureCompletedEntryAsync(Left<EncinaError, string>(EncinaErrors.Create("stored.failure", "stored")));

        // Act
        var restored = RoundTrip(completed);
        var replay = await ReplayAsync(restored);

        // Assert
        completed.HasError.ShouldBeTrue();
        completed.Error.ShouldNotBeNull();
        restored.HasError.ShouldBeTrue();
        restored.Error.ShouldNotBeNull();
        replay.ShouldBeErrorWithCode("stored.failure");
    }

    [Fact]
    public async Task EntryWrittenBeforeTheChange_WithADefaultErrorAndNoErrorFlag_ReplaysTheSuccess()
    {
        // Arrange: the previous shape wrote the default struct under "Error" for a successful request.
        const string legacyJson =
            """{"StartedAtUtc":"2026-01-01T00:00:00Z","CompletedAtUtc":"2026-01-01T00:00:00Z","IsSuccess":true,"Response":"done","HasError":false,"Error":{"Message":"An error occurred","Exception":{},"MetadataException":{}}}""";

        // Act
        var restored = JsonSerializer.Deserialize<IdempotencyEntry<string>>(legacyJson)!;
        var replay = await ReplayAsync(restored);

        // Assert
        restored.HasError.ShouldBeFalse();
        replay.ShouldBeSuccess().ShouldBe("done");
    }

    [Fact]
    public async Task EntryWrittenAfterTheChange_ForASuccess_WritesANullErrorThatReplaysTheSuccess()
    {
        // Arrange
        var completed = await CaptureCompletedEntryAsync(Right<EncinaError, string>("done"));

        // Act
        var json = JsonSerializer.Serialize(completed);

        // Assert
        json.ShouldContain("\"Error\":null");
        var replay = await ReplayAsync(JsonSerializer.Deserialize<IdempotencyEntry<string>>(json)!);
        replay.ShouldBeSuccess().ShouldBe("done");
    }

    private static IdempotencyEntry<string> RoundTrip(IdempotencyEntry<string> entry)
        => JsonSerializer.Deserialize<IdempotencyEntry<string>>(JsonSerializer.Serialize(entry))!;

    private async Task<IdempotencyEntry<string>> CaptureCompletedEntryAsync(Either<EncinaError, string> outcome)
    {
        var stored = new List<IdempotencyEntry<string>>();
        _cacheProvider.SetAsync(Arg.Any<string>(), Arg.Do<IdempotencyEntry<string>>(stored.Add), Arg.Any<TimeSpan?>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        await CreateBehavior().Handle(
            new RoundTripCommand(), CreateContext(), () => ValueTask.FromResult(outcome), CancellationToken.None);

        // The first entry marks the key in progress; the last one holds the completed result.
        return stored[^1];
    }

    private async Task<Either<EncinaError, string>> ReplayAsync(IdempotencyEntry<string> cached)
    {
        _cacheProvider.GetAsync<IdempotencyEntry<string>>(Key, Arg.Any<CancellationToken>()).Returns(cached);

        return await CreateBehavior().Handle(
            new RoundTripCommand(),
            CreateContext(),
            () => throw new InvalidOperationException("handler must not run"),
            CancellationToken.None);
    }

    private DistributedIdempotencyPipelineBehavior<RoundTripCommand, string> CreateBehavior()
        => new(
            _cacheProvider,
            Options.Create(_options),
            NullLogger<DistributedIdempotencyPipelineBehavior<RoundTripCommand, string>>.Instance);

    private static IRequestContext CreateContext()
    {
        var context = Substitute.For<IRequestContext>();
        context.IdempotencyKey.Returns("key-1");
        context.TenantId.Returns("tenant-1");
        context.CorrelationId.Returns("corr-1");
        return context;
    }

    public sealed record RoundTripCommand : IRequest<string>, IDistributedIdempotentRequest;
}

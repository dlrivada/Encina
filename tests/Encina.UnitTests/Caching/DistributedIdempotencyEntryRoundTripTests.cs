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
        IdempotencyTtl = TimeSpan.FromHours(1)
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
        restored.Error.Code.ShouldBe("stored.failure");
        replay.ShouldBeErrorWithCode("stored.failure");
    }

    [Fact]
    public async Task Replay_OfAFailedRequest_KeepsTheCodeAndTheCategoryAndStoresNoMessage()
    {
        // Regression for #4660: the cache serializer lost the code of the stored error, and the
        // original message (which may carry personal data) was written to the cache in plaintext.
        // Arrange
        const string secretMessage = "patient Jane Roe was not found in ward 7";
        var completed = await CaptureCompletedEntryAsync(
            Left<EncinaError, string>(EncinaErrors.Create("stored.failure", ErrorCategory.Conflict, secretMessage)));

        // Act
        var json = JsonSerializer.Serialize(completed);
        var replay = await ReplayAsync(JsonSerializer.Deserialize<IdempotencyEntry<string>>(json)!);

        // Assert
        replay.ShouldBeErrorWithCode("stored.failure");
        replay.IfLeft(error =>
        {
            error.GetCategory().ShouldBe(ErrorCategory.Conflict);
            error.Message.ShouldContain("stored.failure");
            error.Message.ShouldNotContain(secretMessage);
        });
        json.ShouldNotContain(secretMessage);
        json.ShouldNotContain("\"Message\"");
    }

    [Fact]
    public async Task Replay_OfAFailedRequestWithoutACode_ReplaysTheUnknownError()
    {
        // Arrange: an error created from a bare message carries no code and no message may be stored.
        var completed = await CaptureCompletedEntryAsync(Left<EncinaError, string>(EncinaError.New("bare message")));

        // Act
        var json = JsonSerializer.Serialize(completed);
        var replay = await ReplayAsync(JsonSerializer.Deserialize<IdempotencyEntry<string>>(json)!);

        // Assert
        json.ShouldNotContain("bare message");
        replay.ShouldBeErrorWithCode(EncinaErrors.Unknown.GetCode().IfNone(string.Empty));
    }

    [Fact]
    public async Task EntryWrittenBeforeTheChange_WithADefaultErrorAndNoErrorFlag_ReplaysTheSuccess()
    {
        // Arrange: the previous shape held a non-nullable EncinaError and wrote the default struct
        // under "Error" for a successful request; serialize that shape with the real serializer.
        var legacyJson = JsonSerializer.Serialize(new LegacyEntry
        {
            StartedAtUtc = DateTime.UtcNow,
            CompletedAtUtc = DateTime.UtcNow,
            IsSuccess = true,
            Response = "done",
            HasError = false,
            Error = default!
        });

        // Act
        var restored = JsonSerializer.Deserialize<IdempotencyEntry<string>>(legacyJson)!;
        var replay = await ReplayAsync(restored);

        // Assert
        restored.HasError.ShouldBeFalse();
        replay.ShouldBeSuccess().ShouldBe("done");
    }

    [Fact]
    public async Task EntryWrittenBeforeTheChange_ForAFailedRequest_ReplaysALeft()
    {
        // Arrange: the previous shape wrote HasError = true and a struct under "Error".
        var legacyJson = JsonSerializer.Serialize(new LegacyEntry
        {
            StartedAtUtc = DateTime.UtcNow,
            CompletedAtUtc = DateTime.UtcNow,
            IsSuccess = false,
            Response = null,
            HasError = true,
            Error = EncinaErrors.Create("legacy.failure", "legacy")
        });

        // Act
        var restored = JsonSerializer.Deserialize<IdempotencyEntry<string>>(legacyJson)!;
        var replay = await ReplayAsync(restored);

        // Assert
        restored.HasError.ShouldBeTrue();
        replay.ShouldBeErrorWithCode(EncinaErrors.Unknown.GetCode().IfNone(string.Empty));
    }

    [Fact]
    public async Task EntryWrittenBeforeTheChange_StillInProgress_ReplaysTheInProgressError()
    {
        // Arrange: an in-progress marker has neither a success nor an error.
        var legacyJson = JsonSerializer.Serialize(new LegacyEntry
        {
            StartedAtUtc = DateTime.UtcNow,
            CompletedAtUtc = null,
            IsSuccess = false,
            Response = null,
            HasError = false,
            Error = default!
        });

        // Act
        var restored = JsonSerializer.Deserialize<IdempotencyEntry<string>>(legacyJson)!;
        var replay = await ReplayAsync(restored);

        // Assert
        restored.HasError.ShouldBeFalse();
        replay.ShouldBeErrorWithCode("idempotency.in_progress");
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

    [Fact]
    public async Task Handle_WhenAFailedRequestHasAReferenceResponseType_StoresTheErrorAndReplaysIt()
    {
        // Arrange (regression for #4646: Match(Left: _ => default) threw for a null reference response,
        // the cache write was swallowed and the failed outcome never reached the cache)
        var stored = new List<IdempotencyEntry<string>>();
        _cacheProvider.SetAsync(Arg.Any<string>(), Arg.Do<IdempotencyEntry<string>>(stored.Add), Arg.Any<TimeSpan?>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        // Act
        await CreateBehavior().Handle(
            new RoundTripCommand(),
            CreateContext(),
            () => ValueTask.FromResult(Left<EncinaError, string>(EncinaErrors.Create("handler.failed", "m"))),
            CancellationToken.None);

        // Assert
        stored.Count.ShouldBe(2);
        stored[1].HasError.ShouldBeTrue();
        stored[1].IsSuccess.ShouldBeFalse();
        stored[1].Response.ShouldBeNull();
        var replay = await ReplayAsync(stored[1]);
        replay.ShouldBeErrorWithCode("handler.failed");
    }

    private sealed class LegacyEntry
    {
        public DateTime StartedAtUtc { get; init; }
        public DateTime? CompletedAtUtc { get; init; }
        public bool IsSuccess { get; init; }
        public string? Response { get; init; }
        public bool HasError { get; init; }
        public EncinaError Error { get; init; } = default!;
    }

    public sealed record RoundTripCommand : IRequest<string>, IDistributedIdempotentRequest;
}

using Encina.Security.AntiTampering;
using Encina.Security.AntiTampering.Abstractions;
using Encina.Security.AntiTampering.HMAC;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Encina.UnitTests.AspNetCore.RestScenarios;

/// <summary>
/// HMAC rejections over HTTP: a wrong signature, an unknown key id, an expired timestamp or a replay answers 401,
/// a missing signature or nonce header answers 400, and none of them answers 500 (#3422).
/// </summary>
/// <remarks>
/// The behavior, the signer, the nonce store and the key provider are the real registrations of
/// <c>AddEncinaAntiTampering</c>. The endpoint binds no body, so the payload the behavior reads is the one signed.
/// </remarks>
public sealed class SignatureRejectionScenarioTests
{
    private const string Path = "/payments";
    private const string KeyId = "partner-key";

    [RequireSignature]
    public sealed record ChargeCommand : ICommand<int>;

    public sealed class HandlerCounter
    {
        private int _count;

        public int Count => Volatile.Read(ref _count);

        public int Next() => Interlocked.Increment(ref _count);
    }

    public sealed class ChargeHandler(HandlerCounter counter) : IRequestHandler<ChargeCommand, int>
    {
        public Task<Either<EncinaError, int>> Handle(ChargeCommand request, CancellationToken cancellationToken) =>
            Task.FromResult<Either<EncinaError, int>>(counter.Next());
    }

    private static Task<WebApplication> StartAsync(HandlerCounter counter) => RestScenarioHost.StartAsync(
        services =>
        {
            services.AddEncinaAntiTampering(options => options.AddKey(KeyId, "partner-shared-secret"));
            services.AddSingleton(counter);
            services.AddScoped<IRequestHandler<ChargeCommand, int>, ChargeHandler>();
        },
        app => app.MapPost(Path, async (IEncina encina, HttpContext httpContext) =>
            (await encina.Send(new ChargeCommand(), httpContext.RequestAborted)).ToRestResult(httpContext)));

    private static async Task<(string Name, string Value)[]> SignedHeadersAsync(WebApplication app, string nonce)
    {
        var timestamp = app.Services.GetRequiredService<TimeProvider>().GetUtcNow();
        var signer = app.Services.GetRequiredService<IRequestSigner>();
        var signature = await signer.SignAsync(
            ReadOnlyMemory<byte>.Empty,
            new SigningContext
            {
                KeyId = KeyId,
                Nonce = nonce,
                Timestamp = timestamp,
                HttpMethod = "POST",
                RequestPath = Path
            });

        return
        [
            ("X-Signature", signature.Match(Right: value => value, Left: error => throw new InvalidOperationException(error.Message))),
            ("X-Timestamp", timestamp.ToString("O")),
            ("X-Nonce", nonce),
            ("X-Key-Id", KeyId)
        ];
    }

    private static (string Name, string Value)[] Replace((string Name, string Value)[] headers, string name, string value) =>
        [.. headers.Select(header => header.Name == name ? (name, value) : header)];

    [Fact]
    public async Task ACorrectlySignedRequest_IsHandled()
    {
        var counter = new HandlerCounter();
        await using var app = await StartAsync(counter);

        var response = await app.PostAsync(Path, headers: await SignedHeadersAsync(app, "nonce-ok"));

        response.Status.ShouldBe(StatusCodes.Status200OK);
        counter.Count.ShouldBe(1);
    }

    [Fact]
    public async Task AWrongSignature_Answers401()
    {
        var counter = new HandlerCounter();
        await using var app = await StartAsync(counter);
        var headers = Replace(await SignedHeadersAsync(app, "nonce-wrong"), "X-Signature", Convert.ToBase64String(new byte[32]));

        var response = await app.PostAsync(Path, headers: headers);

        response.Status.ShouldBe(StatusCodes.Status401Unauthorized);
        response.ErrorCode.ShouldBe(AntiTamperingErrors.SignatureInvalidCode);
        counter.Count.ShouldBe(0);
    }

    [Fact]
    public async Task ARequestWithoutASignature_Answers400()
    {
        var counter = new HandlerCounter();
        await using var app = await StartAsync(counter);

        var response = await app.PostAsync(Path, headers: [("X-Key-Id", KeyId)]);

        response.Status.ShouldBe(StatusCodes.Status400BadRequest);
        response.ErrorCode.ShouldBe(AntiTamperingErrors.SignatureMissingCode);
        counter.Count.ShouldBe(0);
    }

    [Fact]
    public async Task AnUnknownKeyId_AnswersTheSameAsAWrongSignature()
    {
        var counter = new HandlerCounter();
        await using var app = await StartAsync(counter);
        var headers = Replace(await SignedHeadersAsync(app, "nonce-unknown"), "X-Key-Id", "no-such-key");

        var response = await app.PostAsync(Path, headers: headers);

        response.Status.ShouldBe(StatusCodes.Status401Unauthorized);
        response.ErrorCode.ShouldBe(AntiTamperingErrors.SignatureInvalidCode);
        counter.Count.ShouldBe(0);
    }

    [Fact]
    public async Task AnExpiredTimestamp_Answers401()
    {
        var counter = new HandlerCounter();
        await using var app = await StartAsync(counter);
        var old = app.Services.GetRequiredService<TimeProvider>().GetUtcNow().AddHours(-1).ToString("O");
        var headers = Replace(await SignedHeadersAsync(app, "nonce-expired"), "X-Timestamp", old);

        var response = await app.PostAsync(Path, headers: headers);

        response.Status.ShouldBe(StatusCodes.Status401Unauthorized);
        response.ErrorCode.ShouldBe(AntiTamperingErrors.TimestampExpiredCode);
        counter.Count.ShouldBe(0);
    }

    [Fact]
    public async Task ARequestWithoutANonce_Answers400()
    {
        var counter = new HandlerCounter();
        await using var app = await StartAsync(counter);
        (string Name, string Value)[] headers =
            [.. (await SignedHeadersAsync(app, "unused")).Where(header => header.Name != "X-Nonce")];

        var response = await app.PostAsync(Path, headers: headers);

        response.Status.ShouldBe(StatusCodes.Status400BadRequest);
        response.ErrorCode.ShouldBe(AntiTamperingErrors.NonceMissingCode);
        counter.Count.ShouldBe(0);
    }

    [Fact]
    public async Task AReplayedRequest_Answers401NonceReused()
    {
        var counter = new HandlerCounter();
        await using var app = await StartAsync(counter);
        var headers = await SignedHeadersAsync(app, "nonce-replay");

        var first = await app.PostAsync(Path, headers: headers);
        var replay = await app.PostAsync(Path, headers: headers);

        first.Status.ShouldBe(StatusCodes.Status200OK);
        replay.Status.ShouldBe(StatusCodes.Status401Unauthorized);
        replay.ErrorCode.ShouldBe(AntiTamperingErrors.NonceReusedCode);
        counter.Count.ShouldBe(1);
    }
}

using System.Net;
using System.Text;

using Encina.Compliance.Attestation;
using Encina.Compliance.Attestation.Model;
using Encina.Compliance.Attestation.Providers;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using Shouldly;

namespace Encina.UnitTests.Compliance.Attestation;

[Trait("Category", "Unit")]
[Trait("Feature", "Attestation")]
public sealed class HttpAttestationProviderTests
{
    private static readonly Uri AttestUrl = new("https://attest.example.com/attest");
    private static readonly Uri VerifyUrl = new("https://attest.example.com/verify");

    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero));

    private sealed class StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
        : HttpMessageHandler
    {
        public List<(HttpRequestMessage Request, string Body)> Calls { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
            Calls.Add((request, body));
            return await responder(request, cancellationToken);
        }
    }

    private static HttpResponseMessage Json(HttpStatusCode status, string json) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private HttpAttestationProvider Create(StubHandler handler, Action<HttpAttestationOptions>? configure = null)
    {
        var options = new HttpAttestationOptions { AttestEndpointUrl = AttestUrl, VerifyEndpointUrl = VerifyUrl };
        configure?.Invoke(options);
        return new HttpAttestationProvider(
            new HttpClient(handler),
            _time,
            NullLogger<HttpAttestationProvider>.Instance,
            Options.Create(options));
    }

    private static StubHandler Respond(HttpStatusCode status, string json) =>
        new((_, _) => Task.FromResult(Json(status, json)));

    private static StubHandler Throw(Exception exception) =>
        new((_, _) => throw exception);

    private static AuditRecord Record() => new()
    {
        RecordId = Guid.NewGuid(),
        RecordType = "Decision",
        OccurredAtUtc = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
        SerializedContent = "{\"a\":1}",
        CorrelationId = "corr-1"
    };

    private static AttestationReceipt Receipt() => new()
    {
        AttestationId = Guid.NewGuid(),
        AuditRecordId = Guid.NewGuid(),
        ContentHash = "hash",
        Signature = "sig",
        ProviderName = "Http",
        AttestedAtUtc = DateTimeOffset.UnixEpoch,
        ProofMetadata = System.Collections.Frozen.FrozenDictionary.ToFrozenDictionary(
            new Dictionary<string, string> { ["transport"] = "http" })
    };

    private static string AttestResponse(Guid id, string signature = "ext-sig", string extra = "") =>
        $"{{\"attestation_id\":\"{id}\",\"signature\":\"{signature}\"{extra}}}";

    private static T Right<T>(LanguageExt.Either<EncinaError, T> either) =>
        either.Match(r => r, l => throw new InvalidOperationException("Expected Right but got " + l.GetCode()));

    private static string LeftCode<T>(LanguageExt.Either<EncinaError, T> either) =>
        either.Match(_ => throw new InvalidOperationException("Expected Left"), l => l.GetCode().IfNone("none"));

    #region AttestAsync

    [Fact]
    public void ProviderName_IsHttp() =>
        Create(Respond(HttpStatusCode.OK, "{}")).ProviderName.ShouldBe("Http");

    [Fact]
    public async Task AttestAsync_SuccessfulResponse_ReturnsReceiptWithExternalIdentifierAndSignature()
    {
        var externalId = Guid.NewGuid();
        var handler = Respond(HttpStatusCode.OK, AttestResponse(externalId, "ext-sig"));
        var sut = Create(handler);
        var record = Record();

        var receipt = Right(await sut.AttestAsync(record));

        receipt.AttestationId.ShouldBe(externalId);
        receipt.AuditRecordId.ShouldBe(record.RecordId);
        receipt.Signature.ShouldBe("ext-sig");
        receipt.ProviderName.ShouldBe("Http");
        receipt.CorrelationId.ShouldBe("corr-1");
        receipt.AttestedAtUtc.ShouldBe(_time.GetUtcNow());
        receipt.ContentHash.ShouldBe(AttestationHasher.ComputeContentHash(record));
        receipt.ProofMetadata!["transport"].ShouldBe("http");
    }

    [Fact]
    public async Task AttestAsync_SendsReceiptDigestAndRecordIdentityToConfiguredEndpoint()
    {
        var handler = Respond(HttpStatusCode.OK, AttestResponse(Guid.NewGuid()));
        var sut = Create(handler);
        var record = Record();

        var receipt = Right(await sut.AttestAsync(record));

        var (request, body) = handler.Calls.Single();
        request.Method.ShouldBe(HttpMethod.Post);
        request.RequestUri.ShouldBe(AttestUrl);
        body.ShouldContain(record.RecordId.ToString());
        body.ShouldContain($"\"content_hash\":\"{ReceiptDigest.Compute(receipt)}\"");
        body.ShouldNotContain(AttestationHasher.ComputeContentHash(record));
        body.ShouldNotContain(record.SerializedContent, Case.Sensitive);
    }

    [Fact]
    public async Task AttestAsync_AuthHeaderConfigured_SendsAuthorizationHeader()
    {
        var handler = Respond(HttpStatusCode.OK, AttestResponse(Guid.NewGuid()));
        var sut = Create(handler, o => o.AuthHeader = "Bearer abc");

        await sut.AttestAsync(Record());

        handler.Calls.Single().Request.Headers.GetValues("Authorization").Single().ShouldBe("Bearer abc");
    }

    [Fact]
    public async Task AttestAsync_NoAuthHeader_OmitsAuthorizationHeader()
    {
        var handler = Respond(HttpStatusCode.OK, AttestResponse(Guid.NewGuid()));
        var sut = Create(handler);

        await sut.AttestAsync(Record());

        handler.Calls.Single().Request.Headers.Contains("Authorization").ShouldBeFalse();
    }

    [Fact]
    public async Task AttestAsync_ProofMetadataInResponse_CopiesEntriesAsStrings()
    {
        var extra = ",\"proof_metadata\":{\"log_index\":42,\"ledger\":\"rekor\"}";
        var sut = Create(Respond(HttpStatusCode.OK, AttestResponse(Guid.NewGuid(), extra: extra)));

        var receipt = Right(await sut.AttestAsync(Record()));

        receipt.ProofMetadata!["log_index"].ShouldBe("42");
        receipt.ProofMetadata["ledger"].ShouldBe("rekor");
        receipt.ProofMetadata["transport"].ShouldBe("http");
    }

    [Fact]
    public async Task AttestAsync_ProofMetadataNotAnObject_IgnoresItAndKeepsTransportOnly()
    {
        var extra = ",\"proof_metadata\":\"nope\"";
        var sut = Create(Respond(HttpStatusCode.OK, AttestResponse(Guid.NewGuid(), extra: extra)));

        var receipt = Right(await sut.AttestAsync(Record()));

        receipt.ProofMetadata!.Count.ShouldBe(1);
        receipt.ProofMetadata.ContainsKey("transport").ShouldBeTrue();
    }

    [Fact]
    public async Task AttestAsync_NonSuccessStatus_ReturnsHttpEndpointErrorWithStatusAndExcerpt()
    {
        var sut = Create(Respond(HttpStatusCode.InternalServerError, "server exploded"));

        var result = await sut.AttestAsync(Record());

        var error = result.Match(_ => throw new InvalidOperationException(), l => l);
        error.GetCode().IfNone("").ShouldBe(AttestationErrors.HttpEndpointErrorCode);
        error.GetDetails()["statusCode"].ShouldBe(500);
        error.GetDetails()["responseExcerpt"].ShouldBe("server exploded");
    }

    [Fact]
    public async Task AttestAsync_NonSuccessWithLongBody_TruncatesExcerptTo500CharactersPlusEllipsis()
    {
        var sut = Create(Respond(HttpStatusCode.BadGateway, new string('x', 800)));

        var result = await sut.AttestAsync(Record());

        var error = result.Match(_ => throw new InvalidOperationException(), l => l);
        var excerpt = (string)error.GetDetails()["responseExcerpt"]!;
        excerpt.Length.ShouldBe(501);
        excerpt.ShouldEndWith("…");
    }

    [Theory]
    [InlineData("{\"signature\":\"s\"}")]
    [InlineData("{\"attestation_id\":\"not-a-guid\",\"signature\":\"s\"}")]
    public async Task AttestAsync_MissingOrInvalidAttestationId_ReturnsProviderUnavailable(string json)
    {
        var sut = Create(Respond(HttpStatusCode.OK, json));

        var result = await sut.AttestAsync(Record());

        LeftCode(result).ShouldBe(AttestationErrors.ProviderUnavailableCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData(",\"signature\":\"   \"")]
    public async Task AttestAsync_MissingOrBlankSignature_ReturnsProviderUnavailable(string signatureFragment)
    {
        var json = $"{{\"attestation_id\":\"{Guid.NewGuid()}\"{signatureFragment}}}";
        var sut = Create(Respond(HttpStatusCode.OK, json));

        var result = await sut.AttestAsync(Record());

        LeftCode(result).ShouldBe(AttestationErrors.ProviderUnavailableCode);
    }

    private const string Sentinel = "SENTINEL-payload-text";

    private static HttpResponseMessage Raw(string body, string mediaType) =>
        new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, mediaType) };

    private static StubHandler RespondRaw(string body, string mediaType = "application/json") =>
        new((_, _) => Task.FromResult(Raw(body, mediaType)));

    private static EncinaError LeftError<T>(LanguageExt.Either<EncinaError, T> either) =>
        either.Match(_ => throw new InvalidOperationException("Expected Left"), l => l);

    [Fact]
    public async Task AttestAsync_EmptyBody_ReturnsProviderUnavailableAndDoesNotThrow()
    {
        var sut = Create(RespondRaw(""));

        var result = await sut.AttestAsync(Record());

        LeftCode(result).ShouldBe(AttestationErrors.ProviderUnavailableCode);
    }

    [Theory]
    [InlineData("not json", "application/json")]
    [InlineData("plain text", "text/plain")]
    [InlineData("<html>gateway error</html>", "text/html")]
    [InlineData("[1,2,3]", "application/json")]
    [InlineData("\"just a string\"", "application/json")]
    public async Task AttestAsync_MalformedSuccessBody_ReturnsProviderUnavailable(string body, string mediaType)
    {
        var sut = Create(RespondRaw(body, mediaType));

        var result = await sut.AttestAsync(Record());

        LeftCode(result).ShouldBe(AttestationErrors.ProviderUnavailableCode);
    }

    [Theory]
    [InlineData("{\"attestation_id\":123,\"signature\":\"s\"}")]
    [InlineData("{\"attestation_id\":true,\"signature\":\"s\"}")]
    [InlineData("{\"attestation_id\":\"00000000-0000-0000-0000-000000000001\",\"signature\":42}")]
    [InlineData("{\"attestation_id\":\"00000000-0000-0000-0000-000000000001\",\"signature\":{\"a\":1}}")]
    [InlineData("{\"attestation_id\":null,\"signature\":\"s\"}")]
    [InlineData("{\"attestation_id\":\"00000000-0000-0000-0000-000000000001\",\"signature\":null}")]
    public async Task AttestAsync_WrongTypedOrNullFields_ReturnsProviderUnavailable(string json)
    {
        var sut = Create(Respond(HttpStatusCode.OK, json));

        var result = await sut.AttestAsync(Record());

        LeftCode(result).ShouldBe(AttestationErrors.ProviderUnavailableCode);
    }

    [Fact]
    public async Task AttestAsync_MalformedBody_LeftMessageNamesExceptionTypeButNeverItsMessageOrPayload()
    {
        var sut = Create(RespondRaw(Sentinel));

        var error = LeftError(await sut.AttestAsync(Record()));

        error.Message.ShouldContain("JsonException");
        error.Message.ShouldNotContain(Sentinel);
        (error.GetDetails()["reason"]?.ToString() ?? "").ShouldNotContain(Sentinel);
    }

    [Fact]
    public async Task AttestAsync_UnknownCharset_LeftMessageNamesInvalidOperationException()
    {
        var sut = Create(new StubHandler((_, _) => Task.FromResult(UnsupportedCharset())));

        var error = LeftError(await sut.AttestAsync(Record()));

        error.Message.ShouldContain("InvalidOperationException");
        error.Message.ShouldNotContain(Sentinel);
    }

    [Fact]
    public async Task VerifyAsync_UnknownCharset_ReturnsProviderUnavailable()
    {
        var sut = Create(new StubHandler((_, _) => Task.FromResult(UnsupportedCharset())));

        var error = LeftError(await sut.VerifyAsync(Receipt()));

        error.GetCode().IfNone("").ShouldBe(AttestationErrors.ProviderUnavailableCode);
        error.Message.ShouldContain("InvalidOperationException");
    }

    private static HttpResponseMessage UnsupportedCharset() =>
        new(HttpStatusCode.OK)
        {
            Content = BogusCharsetContent()
        };

    private static StringContent BogusCharsetContent()
    {
        var content = new StringContent(Sentinel, Encoding.UTF8, "application/json");
        content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json")
        {
            CharSet = "bogus-charset"
        };
        return content;
    }

    [Fact]
    public async Task AttestAsync_MalformedBody_IncrementsAttestationFailedAndRecordsFailure()
    {
        // The record type is unique to this test: the counter is process-wide, so a measurement
        // only counts when it is taken inside the activity that carries this record type
        // (the callback runs synchronously on the thread that calls Add).
        var recordType = "metrics-" + Guid.NewGuid();
        var failed = new System.Collections.Concurrent.ConcurrentBag<(long Value, object? Provider)>();
        var finished = new System.Collections.Concurrent.ConcurrentBag<System.Diagnostics.Activity>();

        using var activityListener = new System.Diagnostics.ActivityListener
        {
            ShouldListenTo = source => source.Name == "Encina.Compliance.Attestation",
            Sample = (ref System.Diagnostics.ActivityCreationOptions<System.Diagnostics.ActivityContext> _) =>
                System.Diagnostics.ActivitySamplingResult.AllData,
            ActivityStopped = activity =>
            {
                if (Equals(activity.GetTagItem("attestation.record_type"), recordType))
                {
                    finished.Add(activity);
                }
            }
        };
        System.Diagnostics.ActivitySource.AddActivityListener(activityListener);

        using var listener = new System.Diagnostics.Metrics.MeterListener();
        listener.InstrumentPublished = (instrument, l) =>
        {
            if (instrument.Name == "attestation.attest.failed")
            {
                l.EnableMeasurementEvents(instrument);
            }
        };
        listener.SetMeasurementEventCallback<long>((_, value, tags, _) =>
        {
            if (!Equals(System.Diagnostics.Activity.Current?.GetTagItem("attestation.record_type"), recordType))
            {
                return;
            }

            object? provider = null;
            foreach (var tag in tags)
            {
                if (tag.Key == "attestation.provider")
                {
                    provider = tag.Value;
                }
            }

            failed.Add((value, provider));
        });
        listener.Start();
        var sut = Create(RespondRaw(""));

        await sut.AttestAsync(Record() with { RecordType = recordType });

        failed.Single().ShouldBe((1L, (object?)"Http"));
        var activity = finished.Single();
        activity.Status.ShouldBe(System.Diagnostics.ActivityStatusCode.Error);
        activity.StatusDescription.ShouldBe("Malformed response");
    }

    [Fact]
    public async Task AttestAsync_TransportFailure_ReturnsProviderUnavailable()
    {
        var sut = Create(Throw(new HttpRequestException("connection refused")));

        var result = await sut.AttestAsync(Record());

        LeftCode(result).ShouldBe(AttestationErrors.ProviderUnavailableCode);
    }

    [Fact]
    public async Task AttestAsync_CallerCancels_ReturnsProviderUnavailableMentioningCancellation()
    {
        using var cts = new CancellationTokenSource();
        var handler = new StubHandler((_, _) =>
        {
            cts.Cancel();
            throw new TaskCanceledException();
        });
        var sut = Create(handler);

        var result = await sut.AttestAsync(Record(), cts.Token);

        var error = result.Match(_ => throw new InvalidOperationException(), l => l);
        error.GetCode().IfNone("").ShouldBe(AttestationErrors.ProviderUnavailableCode);
        error.Message.ShouldContain("cancelled");
    }

    [Fact]
    public async Task AttestAsync_HttpClientTimeout_ReturnsProviderUnavailableMentioningTimeout()
    {
        var sut = Create(Throw(new TaskCanceledException("timeout")));

        var result = await sut.AttestAsync(Record());

        var error = result.Match(_ => throw new InvalidOperationException(), l => l);
        error.GetCode().IfNone("").ShouldBe(AttestationErrors.ProviderUnavailableCode);
        error.Message.ShouldContain("timed out");
    }

    #endregion

    #region VerifyAsync

    [Fact]
    public async Task VerifyAsync_NoVerifyEndpoint_ReturnsInvalidWithExplanationWithoutCallingOut()
    {
        var handler = Respond(HttpStatusCode.OK, "{}");
        var sut = Create(handler, o => o.VerifyEndpointUrl = null);
        var receipt = Receipt();

        var verification = Right(await sut.VerifyAsync(receipt));

        verification.IsValid.ShouldBeFalse();
        verification.FailureReason.ShouldNotBeNull().ShouldContain("VerifyEndpointUrl");
        verification.AttestationId.ShouldBe(receipt.AttestationId);
        verification.VerifiedAtUtc.ShouldBe(_time.GetUtcNow());
        handler.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task VerifyAsync_RemoteSaysValid_ReturnsValidAndPostsReceiptFields()
    {
        var handler = Respond(HttpStatusCode.OK, "{\"is_valid\":true}");
        var sut = Create(handler, o => o.AuthHeader = "Bearer t");
        var receipt = Receipt();

        var verification = Right(await sut.VerifyAsync(receipt));

        verification.IsValid.ShouldBeTrue();
        verification.FailureReason.ShouldBeNull();
        verification.ProviderName.ShouldBe("Http");
        var (request, body) = handler.Calls.Single();
        request.RequestUri.ShouldBe(VerifyUrl);
        request.Headers.GetValues("Authorization").Single().ShouldBe("Bearer t");
        body.ShouldContain(receipt.AttestationId.ToString());
        body.ShouldContain("sig");
    }

    [Fact]
    public async Task VerifyAsync_RemoteSaysInvalidWithReason_ReturnsReason()
    {
        var sut = Create(Respond(HttpStatusCode.OK, "{\"is_valid\":false,\"failure_reason\":\"bad sig\"}"));

        var verification = Right(await sut.VerifyAsync(Receipt()));

        verification.IsValid.ShouldBeFalse();
        verification.FailureReason.ShouldBe("bad sig");
    }

    [Fact]
    public async Task VerifyAsync_RemoteSaysInvalidWithoutReason_UsesDefaultReason()
    {
        var sut = Create(Respond(HttpStatusCode.OK, "{\"is_valid\":false}"));

        var verification = Right(await sut.VerifyAsync(Receipt()));

        verification.IsValid.ShouldBeFalse();
        verification.FailureReason.ShouldBe("Remote verification failed.");
    }

    [Fact]
    public async Task VerifyAsync_ResponseMissingIsValid_TreatsAsInvalid()
    {
        var sut = Create(Respond(HttpStatusCode.OK, "{}"));

        var verification = Right(await sut.VerifyAsync(Receipt()));

        verification.IsValid.ShouldBeFalse();
    }

    [Theory]
    [InlineData("not json", "application/json")]
    [InlineData("", "application/json")]
    [InlineData("plain text", "text/plain")]
    [InlineData("[true]", "application/json")]
    [InlineData("{\"is_valid\":\"true\"}", "application/json")]
    [InlineData("{\"is_valid\":1}", "application/json")]
    [InlineData("{\"is_valid\":null}", "application/json")]
    [InlineData("{\"is_valid\":{}}", "application/json")]
    public async Task VerifyAsync_UnknowableSuccessBody_ReturnsProviderUnavailable(string body, string mediaType)
    {
        var sut = Create(RespondRaw(body, mediaType));

        var result = await sut.VerifyAsync(Receipt());

        LeftCode(result).ShouldBe(AttestationErrors.ProviderUnavailableCode);
    }

    [Fact]
    public async Task VerifyAsync_MalformedBody_LeftMessageNeverContainsPayloadOrExceptionMessage()
    {
        var sut = Create(RespondRaw(Sentinel));

        var error = LeftError(await sut.VerifyAsync(Receipt()));

        error.Message.ShouldContain("JsonException");
        error.Message.ShouldNotContain(Sentinel);
    }

    [Theory]
    [InlineData("{\"is_valid\":false,\"failure_reason\":42}")]
    [InlineData("{\"is_valid\":false,\"failure_reason\":null}")]
    [InlineData("{\"is_valid\":false,\"failure_reason\":{\"a\":1}}")]
    public async Task VerifyAsync_InvalidWithWrongTypedFailureReason_UsesDefaultReason(string json)
    {
        var sut = Create(Respond(HttpStatusCode.OK, json));

        var verification = Right(await sut.VerifyAsync(Receipt()));

        verification.IsValid.ShouldBeFalse();
        verification.FailureReason.ShouldBe("Remote verification failed.");
    }

    [Fact]
    public async Task VerifyAsync_NonSuccessStatus_ReturnsInvalidMentioningStatus()
    {
        var sut = Create(Respond(HttpStatusCode.ServiceUnavailable, "down"));

        var verification = Right(await sut.VerifyAsync(Receipt()));

        verification.IsValid.ShouldBeFalse();
        verification.FailureReason.ShouldNotBeNull().ShouldContain("503");
    }

    [Fact]
    public async Task VerifyAsync_DeclaredContentLengthOverLimit_ReturnsResponseTooLarge()
    {
        var handler = new StubHandler((_, _) =>
        {
            var response = Json(HttpStatusCode.OK, "{\"is_valid\":true}");
            response.Content.Headers.ContentLength = 2_000_000;
            return Task.FromResult(response);
        });
        var sut = Create(handler);

        var result = await sut.VerifyAsync(Receipt());

        LeftCode(result).ShouldBe(AttestationErrors.HttpResponseTooLargeCode);
    }

    [Fact]
    public async Task VerifyAsync_TransportFailure_ReturnsProviderUnavailable()
    {
        var sut = Create(Throw(new HttpRequestException("refused")));

        var result = await sut.VerifyAsync(Receipt());

        LeftCode(result).ShouldBe(AttestationErrors.ProviderUnavailableCode);
    }

    [Fact]
    public async Task VerifyAsync_CallerCancels_ReturnsProviderUnavailableMentioningCancellation()
    {
        using var cts = new CancellationTokenSource();
        var handler = new StubHandler((_, _) =>
        {
            cts.Cancel();
            throw new TaskCanceledException();
        });
        var sut = Create(handler);

        var result = await sut.VerifyAsync(Receipt(), cts.Token);

        var error = result.Match(_ => throw new InvalidOperationException(), l => l);
        error.GetCode().IfNone("").ShouldBe(AttestationErrors.ProviderUnavailableCode);
        error.Message.ShouldContain("cancelled");
    }

    [Fact]
    public async Task VerifyAsync_HttpClientTimeout_ReturnsProviderUnavailableMentioningTimeout()
    {
        var sut = Create(Throw(new TaskCanceledException("timeout")));

        var result = await sut.VerifyAsync(Receipt());

        var error = result.Match(_ => throw new InvalidOperationException(), l => l);
        error.Message.ShouldContain("timed out");
    }

    #endregion

    #region Receipt binding (#5241)

    /// <summary>
    /// A remote that stores the four fields it is sent and accepts a verification only when
    /// all four match. It never sees the other receipt fields.
    /// </summary>
    private static StubHandler FourFieldRemote(bool returnProofMetadataOnVerify = true)
    {
        const string Signature = "ext-sig";
        const string Metadata = ",\"proof_metadata\":{\"log_index\":42,\"ledger\":\"main\"}";
        // One entry per attestation id: a repeated record_id is a new attestation and overwrites nothing.
        var attestations = new Dictionary<string, (string RecordId, string ContentHash)>();

        return new StubHandler(async (request, ct) =>
        {
            using var body = System.Text.Json.JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct));
            var root = body.RootElement;
            string Field(string name) => root.GetProperty(name).GetString()!;

            if (request.RequestUri == AttestUrl)
            {
                var id = Guid.NewGuid();
                attestations.Add(id.ToString(), (Field("record_id"), Field("content_hash")));
                return Json(HttpStatusCode.OK, AttestResponse(id, Signature, Metadata));
            }

            var isValid = attestations.TryGetValue(Field("attestation_id"), out var stored)
                && Field("audit_record_id") == stored.RecordId
                && Field("content_hash") == stored.ContentHash
                && Field("signature") == Signature;
            var returned = returnProofMetadataOnVerify ? Metadata : "";
            return Json(HttpStatusCode.OK, $"{{\"is_valid\":{(isValid ? "true" : "false")}{returned}}}");
        });
    }

    private static AttestationReceipt Alter(AttestationReceipt receipt, string field) => field switch
    {
        "AuditRecordId" => receipt with { AuditRecordId = Guid.NewGuid() },
        "ContentHash" => receipt with { ContentHash = receipt.ContentHash + "0" },
        "AttestedAtUtc" => receipt with { AttestedAtUtc = receipt.AttestedAtUtc.AddDays(-30) },
        "AttestedAtUtcByOneMillisecond" => receipt with { AttestedAtUtc = receipt.AttestedAtUtc.AddMilliseconds(1) },
        "CorrelationId" => receipt with { CorrelationId = "another-operation" },
        "CorrelationIdRemoved" => receipt with { CorrelationId = null },
        "ProviderName" => receipt with { ProviderName = "HashChain" },
        "ExpiresAtUtc" => receipt with { ExpiresAtUtc = receipt.AttestedAtUtc.AddYears(10) },
        "ProofMetadata" => receipt with { ProofMetadata = Metadata(receipt, "log_index", "43") },
        "ProofMetadataAdded" => receipt with { ProofMetadata = Metadata(receipt, "extra", "x") },
        "ProofMetadataRemoved" => receipt with { ProofMetadata = null },
        "RemoteEntriesStripped" => receipt with
        {
            ProofMetadata = System.Collections.Frozen.FrozenDictionary.ToFrozenDictionary(
                new Dictionary<string, string> { ["transport"] = "http" })
        },
        "TransportChanged" => receipt with { ProofMetadata = Metadata(receipt, "transport", "file") },
        _ => throw new ArgumentOutOfRangeException(nameof(field), field, "Unknown field")
    };

    private static System.Collections.Frozen.FrozenDictionary<string, string> Metadata(
        AttestationReceipt receipt, string key, string value)
    {
        var copy = new Dictionary<string, string>(receipt.ProofMetadata!) { [key] = value };
        return System.Collections.Frozen.FrozenDictionary.ToFrozenDictionary(copy);
    }

    [Theory]
    [InlineData("AuditRecordId")]
    [InlineData("ContentHash")]
    [InlineData("AttestedAtUtc")]
    [InlineData("AttestedAtUtcByOneMillisecond")]
    [InlineData("CorrelationId")]
    [InlineData("CorrelationIdRemoved")]
    [InlineData("ProviderName")]
    [InlineData("ExpiresAtUtc")]
    [InlineData("ProofMetadata")]
    [InlineData("ProofMetadataAdded")]
    [InlineData("ProofMetadataRemoved")]
    [InlineData("RemoteEntriesStripped")]
    [InlineData("TransportChanged")]
    public async Task VerifyAsync_AlteredReceiptField_IsNotValidAndGivesAReason(string field)
    {
        var sut = Create(FourFieldRemote());
        var receipt = Right(await sut.AttestAsync(Record()));

        var verification = Right(await sut.VerifyAsync(Alter(receipt, field)));

        verification.IsValid.ShouldBeFalse();
        verification.FailureReason.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task VerifyAsync_UnchangedReceipt_IsValid()
    {
        var sut = Create(FourFieldRemote());
        var receipt = Right(await sut.AttestAsync(Record()));

        var verification = Right(await sut.VerifyAsync(receipt));

        verification.IsValid.ShouldBeTrue();
        verification.FailureReason.ShouldBeNull();
    }

    [Fact]
    public async Task VerifyAsync_TwoAttestationsOfTheSameRecord_AreBothValidIndependently()
    {
        var sut = Create(FourFieldRemote());
        var record = Record();

        var first = Right(await sut.AttestAsync(record));
        _time.Advance(TimeSpan.FromSeconds(1));
        var second = Right(await sut.AttestAsync(record));

        second.AttestationId.ShouldNotBe(first.AttestationId);
        ReceiptDigest.Compute(second).ShouldNotBe(ReceiptDigest.Compute(first));
        Right(await sut.VerifyAsync(first)).IsValid.ShouldBeTrue();
        Right(await sut.VerifyAsync(second)).IsValid.ShouldBeTrue();
    }

    [Fact]
    public async Task AttestAsync_TruncatesTheAttestationTimeToMilliseconds()
    {
        _time.Advance(TimeSpan.FromTicks(12_345));
        var sut = Create(FourFieldRemote());

        var receipt = Right(await sut.AttestAsync(Record()));

        (receipt.AttestedAtUtc.Ticks % TimeSpan.TicksPerMillisecond).ShouldBe(0);
        Right(await sut.VerifyAsync(receipt)).IsValid.ShouldBeTrue();
    }

    [Fact]
    public async Task VerifyAsync_ReceiptRoundTrippedThroughJson_IsValid()
    {
        _time.Advance(TimeSpan.FromTicks(12_345));
        var sut = Create(FourFieldRemote());
        var receipt = Right(await sut.AttestAsync(Record()));

        var json = System.Text.Json.JsonSerializer.Serialize(receipt);
        var stored = System.Text.Json.JsonSerializer.Deserialize<AttestationReceipt>(json)!;

        var verification = Right(await sut.VerifyAsync(stored));

        verification.IsValid.ShouldBeTrue();
    }

    [Theory]
    [InlineData("{\"is_valid\":true,\"proof_metadata\":{\"a\":\"\\ud800\"}}")]
    [InlineData("{\"is_valid\":true,\"proof_metadata\":{\"\\ud800\":\"a\"}}")]
    [InlineData("{\"is_valid\":false,\"failure_reason\":\"\\ud800\"}")]
    public async Task VerifyAsync_UndecodableStringInResponse_ReturnsProviderUnavailable(string json)
    {
        var sut = Create(Respond(HttpStatusCode.OK, json));

        var result = await sut.VerifyAsync(Receipt());

        LeftCode(result).ShouldBe(AttestationErrors.ProviderUnavailableCode);
    }

    [Theory]
    [InlineData(",\"proof_metadata\":{\"a\":\"\\ud800\"}")]
    [InlineData(",\"proof_metadata\":{\"\\ud800\":\"a\"}")]
    public async Task AttestAsync_UndecodableProofMetadata_ReturnsProviderUnavailable(string extra)
    {
        var sut = Create(Respond(HttpStatusCode.OK, AttestResponse(Guid.NewGuid(), extra: extra)));

        var result = await sut.AttestAsync(Record());

        LeftCode(result).ShouldBe(AttestationErrors.ProviderUnavailableCode);
    }

    [Fact]
    public async Task VerifyAsync_ProofMetadataNotAnObject_ReturnsProviderUnavailable()
    {
        var sut = Create(Respond(HttpStatusCode.OK, "{\"is_valid\":true,\"proof_metadata\":\"nope\"}"));
        var receipt = Receipt();

        var result = await sut.VerifyAsync(receipt with { ProofMetadata = Metadata(receipt, "log_index", "1") });

        LeftCode(result).ShouldBe(AttestationErrors.ProviderUnavailableCode);
    }

    [Theory]
    [InlineData("{\"is_valid\":true,\"proof_metadata\":null}")]
    [InlineData("{\"is_valid\":true,\"proof_metadata\":{\"transport\":\"http\"}}")]
    public async Task VerifyAsync_RemoteEntriesNotReturned_IsNotValid(string json)
    {
        var sut = Create(Respond(HttpStatusCode.OK, json));
        var receipt = Receipt();

        var verification = Right(await sut.VerifyAsync(
            receipt with { ProofMetadata = Metadata(receipt, "log_index", "1") }));

        verification.IsValid.ShouldBeFalse();
    }

    [Fact]
    public async Task VerifyAsync_RemoteReturnsMetadataTheReceiptLacks_IsNotValid()
    {
        var sut = Create(Respond(HttpStatusCode.OK, "{\"is_valid\":true,\"proof_metadata\":{\"log_index\":1}}"));

        Right(await sut.VerifyAsync(Receipt())).IsValid.ShouldBeFalse();
    }

    [Fact]
    public async Task VerifyAsync_RemoteDoesNotReturnProofMetadata_IsNotValid()
    {
        var sut = Create(FourFieldRemote(returnProofMetadataOnVerify: false));
        var receipt = Right(await sut.AttestAsync(Record()));

        var verification = Right(await sut.VerifyAsync(receipt));

        verification.IsValid.ShouldBeFalse();
        verification.FailureReason.ShouldNotBeNull().ShouldContain("proof_metadata");
    }

    #endregion

    #region Receipt retrieval

    [Fact]
    public async Task GetReceiptAsync_AlwaysReturnsReceiptNotFoundBecauseNothingIsStoredLocally()
    {
        var sut = Create(Respond(HttpStatusCode.OK, "{}"));

        var result = await sut.GetReceiptAsync(Guid.NewGuid());

        LeftCode(result).ShouldBe(AttestationErrors.ReceiptNotFoundCode);
    }

    [Fact]
    public async Task GetReceiptsAsync_ReturnsEmptyList()
    {
        var sut = Create(Respond(HttpStatusCode.OK, "{}"));

        var result = Right(await sut.GetReceiptsAsync([Guid.NewGuid(), Guid.NewGuid()]));

        result.ShouldBeEmpty();
    }

    #endregion
}

using System.Net;
using Encina.Recoverability;
using Encina.Refit;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;
using Refit;

namespace Encina.UnitTests.Refit;

/// <summary>
/// The <see cref="ErrorCategory"/> of every error of <see cref="RestApiRequestHandler{TRequest, TApiClient, TResponse}"/>
/// (ADR-062 R7, #3736), asserted through the real handler.
/// </summary>
public sealed class RestApiRequestHandlerErrorCategoryTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);

    public interface IScriptedApi;

    public sealed class ScriptedRequest : IRestApiRequest<IScriptedApi, string>
    {
        public required Func<CancellationToken, Task<string>> Script { get; init; }

        public Task<string> ExecuteAsync(IScriptedApi apiClient, CancellationToken cancellationToken) => Script(cancellationToken);
    }

    private static async Task<ApiException> Api(HttpStatusCode status, string? retryAfter = null)
    {
        var response = new HttpResponseMessage(status) { Content = new StringContent("body") };
        if (retryAfter is not null)
        {
            response.Headers.TryAddWithoutValidation("Retry-After", retryAfter);
        }

        var request = new HttpRequestMessage(HttpMethod.Get, "http://test.example/x");
        if (response.IsSuccessStatusCode)
        {
            return await ApiException.Create("Failed to deserialize the response", request, HttpMethod.Get, response, new RefitSettings(), new FormatException("bad json"));
        }

        return await ApiException.Create(request, HttpMethod.Get, response, new RefitSettings());
    }

    private static async Task<EncinaError> Fail(Func<CancellationToken, Task<string>> script, CancellationToken token = default)
    {
        var handler = new RestApiRequestHandler<ScriptedRequest, IScriptedApi, string>(
            Substitute.For<IScriptedApi>(),
            new FakeLogger<RestApiRequestHandler<ScriptedRequest, IScriptedApi, string>>(),
            null,
            new FakeTimeProvider(Now));
        var result = await handler.Handle(new ScriptedRequest { Script = script }, token);
        return (EncinaError)result;
    }

    private static string Code(EncinaError error) => error.GetCode().IfNone(string.Empty);

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, OutboundErrorCodes.ClientError, ErrorCategory.UpstreamFailure, 502)]
    [InlineData(HttpStatusCode.NotFound, OutboundErrorCodes.ClientError, ErrorCategory.UpstreamFailure, 502)]
    [InlineData(HttpStatusCode.Redirect, OutboundErrorCodes.ClientError, ErrorCategory.UpstreamFailure, 502)]
    [InlineData(HttpStatusCode.RequestTimeout, OutboundErrorCodes.Timeout, ErrorCategory.Timeout, 504)]
    [InlineData(HttpStatusCode.TooManyRequests, OutboundErrorCodes.RateLimited, ErrorCategory.Unavailable, 503)]
    [InlineData(HttpStatusCode.InternalServerError, OutboundErrorCodes.ServerError, ErrorCategory.UpstreamFailure, 502)]
    [InlineData(HttpStatusCode.BadGateway, OutboundErrorCodes.ServerError, ErrorCategory.UpstreamFailure, 502)]
    [InlineData(HttpStatusCode.ServiceUnavailable, OutboundErrorCodes.ServerError, ErrorCategory.UpstreamFailure, 502)]
    [InlineData(HttpStatusCode.OK, OutboundErrorCodes.UnexpectedResponse, ErrorCategory.UpstreamFailure, 502)]
    public async Task Handle_ApiException_DeclaresItsCategory(HttpStatusCode status, string code, ErrorCategory category, int hostStatus)
    {
        var error = await Fail(async _ => throw await Api(status));

        Code(error).ShouldBe(code);
        error.GetCategory().ShouldBe(category);
        error.GetStatusCode().ShouldBe(hostStatus);
        error.GetMetadata().ContainsKey(EncinaErrorMetadataKeys.RetryAfter).ShouldBeFalse();
    }

    [Theory]
    [InlineData("30", 30)]
    [InlineData("Mon, 21 Dec 2026 12:01:30 GMT", 90)]
    public async Task Handle_RateLimitedWithRetryAfter_WritesBothKeysAndTheHostsHeader(string header, int seconds)
    {
        var error = await Fail(async _ => throw await Api(HttpStatusCode.TooManyRequests, header));

        error.GetCategory().ShouldBe(ErrorCategory.Unavailable);
        error.GetMetadata()[OutboundErrorMetadataKeys.HttpRetryAfter].ShouldBe(TimeSpan.FromSeconds(seconds));
        error.GetMetadata()[EncinaErrorMetadataKeys.RetryAfter].ShouldBe(TimeSpan.FromSeconds(seconds));
        var headers = ErrorCategoryHttp.GetResponseHeaders(error, error.GetStatusCode());
        headers.ShouldHaveSingleItem().ShouldBe(new KeyValuePair<string, string>("Retry-After", seconds.ToString(System.Globalization.CultureInfo.InvariantCulture)));
    }

    [Fact]
    public async Task Handle_RateLimitedWithoutUsableRetryAfter_WritesNeitherKey()
    {
        var error = await Fail(async _ => throw await Api(HttpStatusCode.TooManyRequests, "later"));

        error.GetMetadata().ContainsKey(OutboundErrorMetadataKeys.HttpRetryAfter).ShouldBeFalse();
        error.GetMetadata().ContainsKey(EncinaErrorMetadataKeys.RetryAfter).ShouldBeFalse();
    }

    [Fact]
    public async Task Handle_ServerErrorWithRetryAfter_CarriesBothKeysButTheHostWritesNoHeader()
    {
        var error = await Fail(async _ => throw await Api(HttpStatusCode.ServiceUnavailable, "5"));

        error.GetMetadata()[EncinaErrorMetadataKeys.RetryAfter].ShouldBe(TimeSpan.FromSeconds(5));
        error.GetStatusCode().ShouldBe(502);
        ErrorCategoryHttp.GetResponseHeaders(error, error.GetStatusCode()).ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_HttpRequestExceptionWithStatus_UsesTheCategoryOfThatStatus()
    {
        var error = await Fail(_ => throw new HttpRequestException("x", null, HttpStatusCode.TooManyRequests));

        Code(error).ShouldBe(OutboundErrorCodes.RateLimited);
        error.GetCategory().ShouldBe(ErrorCategory.Unavailable);
        error.GetMetadata().ContainsKey(EncinaErrorMetadataKeys.RetryAfter).ShouldBeFalse();
    }

    [Fact]
    public async Task Handle_HttpRequestExceptionWithoutStatus_IsUnavailable()
    {
        var error = await Fail(_ => throw new HttpRequestException(HttpRequestError.ConnectionError, "x"));

        Code(error).ShouldBe(OutboundErrorCodes.NetworkError);
        error.GetCategory().ShouldBe(ErrorCategory.Unavailable);
        error.GetStatusCode().ShouldBe(503);
    }

    [Fact]
    public async Task Handle_CallerCancellation_IsCancelled()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var error = await Fail(ct => throw new TaskCanceledException("c", null, ct), cts.Token);

        Code(error).ShouldBe(EncinaErrorCodes.RequestCancelled);
        error.GetCategory().ShouldBe(ErrorCategory.Cancelled);
        error.GetStatusCode().ShouldBe(499);
    }

    [Fact]
    public async Task Handle_ClientTimeout_IsTimeout()
    {
        var error = await Fail(_ => throw new TaskCanceledException("t", new TimeoutException()));

        Code(error).ShouldBe(OutboundErrorCodes.Timeout);
        error.GetCategory().ShouldBe(ErrorCategory.Timeout);
        error.GetStatusCode().ShouldBe(504);
    }

    [Theory]
    [InlineData(typeof(InvalidOperationException))]
    [InlineData(typeof(IOException))]
    public async Task Handle_UnexpectedException_IsUpstreamFailure(Type exceptionType)
    {
        var error = await Fail(_ => throw (Exception)Activator.CreateInstance(exceptionType, "text")!);

        Code(error).ShouldBe(OutboundErrorCodes.Unexpected);
        error.GetCategory().ShouldBe(ErrorCategory.UpstreamFailure);
        error.GetStatusCode().ShouldBe(502);
    }
}

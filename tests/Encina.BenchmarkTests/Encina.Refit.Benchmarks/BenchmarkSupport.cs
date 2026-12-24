using System.Net;
using System.Text;
using LanguageExt;

namespace Encina.Refit.Benchmarks;

/// <summary>
/// Local, deterministic HTTP endpoint for the Refit benchmarks: answers <c>GET /todos/{id}</c> from memory so no
/// benchmark depends on a live external service. This file is also linked into the unit tests.
/// </summary>
public sealed class StubTodoHandler : HttpMessageHandler
{
    /// <inheritdoc />
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var segments = request.RequestUri?.AbsolutePath.Trim('/').Split('/') ?? [];
        if (request.Method == HttpMethod.Get
            && segments.Length == 2
            && segments[0] == "todos"
            && int.TryParse(segments[1], out var id))
        {
            var json = $"{{\"userId\":1,\"id\":{id},\"title\":\"todo {id}\",\"completed\":false}}";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json"),
            });
        }

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
    }
}

/// <summary>
/// Unwraps the result of a benchmarked <c>Send</c> so a failing setup is visible instead of ending as NA.
/// </summary>
public static class BenchmarkResult
{
    /// <summary>
    /// Returns the value of a <c>Right</c>; for a <c>Left</c> throws an <see cref="InvalidOperationException"/>
    /// that carries the error code only, never the error message.
    /// </summary>
    public static T Unwrap<T>(Either<EncinaError, T> result) =>
        result.Match(
            Right: value => value,
            Left: error => throw new InvalidOperationException(
                $"The benchmarked request failed with error code '{error.GetCode().IfNone("unknown")}'."));
}

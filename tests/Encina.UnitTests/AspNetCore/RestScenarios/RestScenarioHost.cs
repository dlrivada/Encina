using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Encina.AspNetCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;

namespace Encina.UnitTests.AspNetCore.RestScenarios;

/// <summary>
/// The TestServer host shared by the REST error scenarios (#5885): a minimal-hosting application with the
/// real Encina ASP.NET Core services, <c>UseEncinaContext()</c> and endpoints that answer a
/// <c>Left</c> through <c>ToProblemDetails</c>.
/// </summary>
/// <remarks>
/// Authentication is a stand-in: the <see cref="UserHeader"/> (and optional <see cref="RolesHeader"/>)
/// request headers become an authenticated principal, as an identity provider would. The clock is a
/// <see cref="FakeTimeProvider"/>.
/// </remarks>
internal static class RestScenarioHost
{
    /// <summary>Request header whose value is the subject of the authenticated caller.</summary>
    public const string UserHeader = "X-Test-User";

    /// <summary>Request header with the comma separated roles of the authenticated caller.</summary>
    public const string RolesHeader = "X-Test-Roles";

    public static async Task<WebApplication> StartAsync(
        Action<IServiceCollection> configureServices,
        Action<WebApplication> mapEndpoints)
    {
        // Production is explicit so the problem body never depends on the environment of the test run.
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = Environments.Production });
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton<TimeProvider>(
            new FakeTimeProvider(new DateTimeOffset(2026, 12, 30, 12, 0, 0, TimeSpan.Zero)));
        builder.Services.AddEncinaAspNetCore();
        builder.Services.AddEncina();
        configureServices(builder.Services);

        var app = builder.Build();

        // Fully qualified: LanguageExt's Use extension from the global usings would be ambiguous.
        Microsoft.AspNetCore.Builder.UseExtensions.Use(app, async (context, next) =>
        {
            Authenticate(context);
            await next();
        });
        app.UseEncinaContext();
        mapEndpoints(app);

        await app.StartAsync();
        return app;
    }

    /// <summary>Maps the result of a dispatch the way a REST host does: 200 with the value, or problem details.</summary>
    public static IResult ToRestResult<T>(this Either<EncinaError, T> result, HttpContext httpContext) =>
        result.Match(
            Right: value => Results.Ok(value),
            Left: error => error.ToProblemDetails(httpContext));

    public static async Task<RestResponse> PostAsync(
        this WebApplication app,
        string path,
        object? body = null,
        params (string Name, string Value)[] headers)
    {
        using var client = app.GetTestClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(path, UriKind.Relative))
        {
            Content = body is null ? null : JsonContent.Create(body)
        };
        foreach (var (name, value) in headers)
        {
            request.Headers.Add(name, value);
        }

        using var response = await client.SendAsync(request);
        var content = await response.Content.ReadAsStringAsync();
        return new RestResponse(
            (int)response.StatusCode,
            ReadErrorCode(response.Content.Headers.ContentType?.MediaType, content),
            response.Headers.WwwAuthenticate.ToString(),
            content);
    }

    private static string? ReadErrorCode(string? mediaType, string content)
    {
        if (mediaType != "application/problem+json")
        {
            return null;
        }

        using var document = JsonDocument.Parse(content);
        return document.RootElement.TryGetProperty("errorCode", out var code) ? code.GetString() : null;
    }

    private static void Authenticate(HttpContext context)
    {
        if (!context.Request.Headers.TryGetValue(UserHeader, out var user))
        {
            return;
        }

        List<Claim> claims = [new(ClaimTypes.NameIdentifier, user.ToString())];
        claims.AddRange(context.Request.Headers[RolesHeader].ToString()
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(static role => new Claim(ClaimTypes.Role, role)));
        context.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestScheme"));
    }
}

/// <summary>What a scenario observes of an HTTP response.</summary>
internal sealed record RestResponse(int Status, string? ErrorCode, string WwwAuthenticate, string Body);

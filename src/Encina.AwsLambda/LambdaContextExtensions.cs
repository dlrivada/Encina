using System.Text.Json;
using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;
using LanguageExt;
using Microsoft.Extensions.Logging;

namespace Encina.AwsLambda;

/// <summary>
/// Extension methods for <see cref="ILambdaContext"/> to extract context information.
/// </summary>
/// <remarks>
/// <para>
/// These extension methods provide convenient access to common context values
/// from Lambda context and API Gateway requests.
/// </para>
/// </remarks>
public static class LambdaContextExtensions
{
    /// <summary>
    /// Gets the correlation ID from the Lambda context or API Gateway request headers.
    /// </summary>
    /// <param name="context">The Lambda context.</param>
    /// <param name="request">Optional API Gateway request for header extraction.</param>
    /// <param name="options">Optional configuration options.</param>
    /// <returns>The correlation ID if found, otherwise generates a new one based on AWS Request ID.</returns>
    public static string GetCorrelationId(
        this ILambdaContext context,
        APIGatewayProxyRequest? request = null,
        EncinaAwsLambdaOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(context);

        return ReadCorrelationHeader(request?.Headers, options) ?? context.AwsRequestId;
    }

    private static string? ReadCorrelationHeader(IDictionary<string, string>? headers, EncinaAwsLambdaOptions? options)
    {
        var headerName = options?.CorrelationIdHeader ?? "X-Correlation-ID";

        return headers is not null &&
               headers.TryGetValue(headerName, out var correlationId) &&
               !string.IsNullOrEmpty(correlationId)
            ? correlationId
            : null;
    }

    /// <summary>
    /// Gets the correlation ID from an HTTP API (V2) request.
    /// </summary>
    /// <param name="context">The Lambda context.</param>
    /// <param name="request">The API Gateway HTTP API request.</param>
    /// <param name="options">Optional configuration options.</param>
    /// <returns>The correlation ID if found, otherwise generates a new one based on AWS Request ID.</returns>
    public static string GetCorrelationId(
        this ILambdaContext context,
        APIGatewayHttpApiV2ProxyRequest? request,
        EncinaAwsLambdaOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(context);

        return ReadCorrelationHeader(request?.Headers, options) ?? context.AwsRequestId;
    }

    /// <summary>
    /// The error code of a tenant mismatch: the tenant header disagrees with the verified tenant claim.
    /// </summary>
    public const string TenantMismatchErrorCode = "tenancy.tenant_mismatch";

    /// <summary>
    /// The error code of an unreadable tenant claim: the claim exists but is not a non-empty string, so the
    /// request is denied instead of falling back to a client-supplied header.
    /// </summary>
    public const string InvalidTenantClaimErrorCode = "tenancy.invalid_tenant_claim";

    /// <summary>
    /// Resolves the tenant ID of an API Gateway request: the verified claim wins, a header is a
    /// trusted fallback only when <see cref="EncinaAwsLambdaOptions.TrustTenantIdHeader"/> is set.
    /// </summary>
    /// <param name="context">The Lambda context.</param>
    /// <param name="request">The API Gateway request; <c>null</c> yields no tenant.</param>
    /// <param name="options">The configuration options.</param>
    /// <param name="logger">The logger used for the mismatch and the trusted-header notices.</param>
    /// <returns>
    /// <c>Right(Some(tenant))</c> when a tenant was found, <c>Right(None)</c> when the request carries none
    /// (or only an untrusted header), and <c>Left</c> with <see cref="TenantMismatchErrorCode"/> when the
    /// header disagrees with the claim, or with <see cref="InvalidTenantClaimErrorCode"/> when the claim exists
    /// but is not a non-empty string.
    /// </returns>
    /// <remarks>
    /// <para>The rules, in order:</para>
    /// <list type="number">
    /// <item><description>A claim (the authorizer <c>claims</c> object, then the authorizer entry) is the verified tenant.</description></item>
    /// <item><description>A claim plus a different header is a mismatch (<c>Left</c>, logged as a Warning with the code only).</description></item>
    /// <item><description>No claim, a header and <see cref="EncinaAwsLambdaOptions.TrustTenantIdHeader"/>: the header is the tenant (the opt-out is logged as a Warning).</description></item>
    /// <item><description>No claim, a header that is not trusted: ignored (logged at Debug).</description></item>
    /// </list>
    /// <para>No log entry carries a tenant value.</para>
    /// </remarks>
    public static Either<EncinaError, Option<string>> ResolveTenantId(
        this ILambdaContext context,
        APIGatewayProxyRequest? request,
        EncinaAwsLambdaOptions options,
        ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);

        if (request is null)
        {
            return Option<string>.None;
        }

        return Decide(
            ReadAuthorizerValue(request, options.TenantIdClaimType),
            ReadHeader(request, options.TenantIdHeader),
            options,
            logger);
    }

    private static Either<EncinaError, Option<string>> Decide(ClaimRead claimRead, string? header, EncinaAwsLambdaOptions options, ILogger logger)
    {
        if (claimRead.Present && claimRead.Value is null)
        {
            return InvalidTenantClaim(logger);
        }

        if (claimRead.Value is { } claim)
        {
            return ResolveWithClaim(claim, header, logger);
        }

        return header is null ? Option<string>.None : ResolveHeaderOnly(header, options, logger);
    }

    private static Either<EncinaError, Option<string>> ResolveWithClaim(string claim, string? header, ILogger logger) =>
        header is not null && !string.Equals(header, claim, StringComparison.Ordinal)
            ? TenantMismatch(logger)
            : Option<string>.Some(claim);

    private static Either<EncinaError, Option<string>> InvalidTenantClaim(ILogger logger)
    {
        Log.InvalidTenantClaim(logger, InvalidTenantClaimErrorCode);
        return EncinaErrors.Create(
            InvalidTenantClaimErrorCode,
            category: ErrorCategory.Forbidden,
            "The authenticated tenant claim is present but is not a non-empty string.");
    }

    private static Either<EncinaError, Option<string>> TenantMismatch(ILogger logger)
    {
        Log.TenantMismatch(logger, TenantMismatchErrorCode);
        return EncinaErrors.Create(
            TenantMismatchErrorCode,
            category: ErrorCategory.Forbidden,
            "The tenant supplied by the request does not match the authenticated tenant.");
    }

    private static Either<EncinaError, Option<string>> ResolveHeaderOnly(string header, EncinaAwsLambdaOptions options, ILogger logger)
    {
        if (!options.TrustTenantIdHeader)
        {
            Log.TenantHeaderIgnored(logger, options.TenantIdHeader);
            return Option<string>.None;
        }

        Log.TenantHeaderTrusted(logger, options.TenantIdHeader);
        return Option<string>.Some(header);
    }

    private static string? ReadHeader(APIGatewayProxyRequest request, string headerName) =>
        request.Headers?.TryGetValue(headerName, out var value) is true && !string.IsNullOrEmpty(value)
            ? value
            : null;

    /// <summary>
    /// What the authorizer says about the tenant claim: <see cref="Present"/> is true when the claim exists
    /// at all, and <see cref="Value"/> is null when it exists but is not a non-empty string (unreadable).
    /// </summary>
    private readonly record struct ClaimRead(bool Present, string? Value);

    private static ClaimRead ReadAuthorizerValue(APIGatewayProxyRequest request, string claimType)
    {
        var authorizer = request.RequestContext?.Authorizer;
        if (authorizer is null)
        {
            return default;
        }

        // Authorizer claims object (JWT authorizer), then the authorizer entry itself
        var fromClaims = ReadClaimsObject(authorizer, claimType);
        return fromClaims.Present ? fromClaims : ReadAuthorizerEntry(authorizer, claimType);
    }

    private static ClaimRead ReadClaimsObject(Amazon.Lambda.APIGatewayEvents.APIGatewayCustomAuthorizerContext authorizer, string claimType)
    {
        return authorizer.TryGetValue("claims", out var claimsObj) &&
               claimsObj is JsonElement { ValueKind: JsonValueKind.Object } claims
            ? ReadStringProperty(claims, claimType)
            : default;
    }

    private static ClaimRead ReadStringProperty(JsonElement claims, string name)
    {
        if (!claims.TryGetProperty(name, out var property))
        {
            return default;
        }

        var value = property.ValueKind == JsonValueKind.String ? property.GetString() : null;
        return new ClaimRead(true, string.IsNullOrEmpty(value) ? null : value);
    }

    private static ClaimRead ReadAuthorizerEntry(Amazon.Lambda.APIGatewayEvents.APIGatewayCustomAuthorizerContext authorizer, string claimType) =>
        authorizer.TryGetValue(claimType, out var tenantFromAuth)
            ? new ClaimRead(true, AsNonEmptyString(tenantFromAuth))
            : default;

    // The authorizer dictionary holds plain strings, or JsonElements when DefaultLambdaJsonSerializer
    // deserialized the event; only a non-empty string (or JSON string) is a valid claim.
    private static string? AsNonEmptyString(object? value)
    {
        var text = value switch
        {
            string s => s,
            JsonElement { ValueKind: JsonValueKind.String } element => element.GetString(),
            _ => null
        };

        return string.IsNullOrEmpty(text) ? null : text;
    }

    /// <summary>
    /// Gets the user ID from the API Gateway request JWT claims.
    /// </summary>
    /// <param name="context">The Lambda context.</param>
    /// <param name="request">The API Gateway request.</param>
    /// <param name="options">Optional configuration options.</param>
    /// <returns>The user ID if found, otherwise null.</returns>
    public static string? GetUserId(
        this ILambdaContext context,
        APIGatewayProxyRequest? request = null,
        EncinaAwsLambdaOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(context);

        return request is null
            ? null
            : ReadUserId(request.RequestContext?.Authorizer, options?.UserIdClaimType ?? "sub");
    }

    private static string? ReadUserId(APIGatewayCustomAuthorizerContext? authorizer, string claimType)
    {
        if (authorizer is null) return null;

        // Authorizer claims object first (it wins even when its value is null), then the
        // authorizer entry itself, then principalId.
        return TryReadUserClaim(authorizer, claimType, out var fromClaims)
            ? fromClaims
            : ReadAuthorizerString(authorizer, claimType) ?? ReadAuthorizerString(authorizer, "principalId");
    }

    private static bool TryReadUserClaim(
        APIGatewayCustomAuthorizerContext authorizer,
        string claimType,
        out string? userId)
    {
        userId = null;
        if (authorizer.TryGetValue("claims", out var claimsObj) &&
            claimsObj is JsonElement claims &&
            claims.TryGetProperty(claimType, out var userClaim))
        {
            userId = userClaim.GetString();
            return true;
        }

        return false;
    }

    private static string? ReadAuthorizerString(APIGatewayCustomAuthorizerContext authorizer, string key) =>
        authorizer.TryGetValue(key, out var value) && value is string text ? text : null;

    /// <summary>
    /// Gets the AWS Request ID from the Lambda context.
    /// </summary>
    /// <param name="context">The Lambda context.</param>
    /// <returns>The AWS Request ID.</returns>
    public static string GetAwsRequestId(this ILambdaContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.AwsRequestId;
    }

    /// <summary>
    /// Gets the function name from the Lambda context.
    /// </summary>
    /// <param name="context">The Lambda context.</param>
    /// <returns>The Lambda function name.</returns>
    public static string GetFunctionName(this ILambdaContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.FunctionName;
    }

    /// <summary>
    /// Gets the remaining execution time in milliseconds.
    /// </summary>
    /// <param name="context">The Lambda context.</param>
    /// <returns>The remaining time in milliseconds.</returns>
    public static int GetRemainingTimeMs(this ILambdaContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return (int)context.RemainingTime.TotalMilliseconds;
    }
}

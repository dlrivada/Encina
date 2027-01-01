namespace Encina.AspNetCore;

/// <summary>
/// Configuration options for Encina ASP.NET Core integration.
/// </summary>
/// <remarks>
/// The claim types that map a principal to the request identity (user id, roles, permissions,
/// tenant) are configured once for every entry point through <see cref="RequestIdentityOptions"/>
/// (<c>services.AddEncinaRequestIdentity(options => ...)</c>).
/// </remarks>
public sealed class EncinaAspNetCoreOptions
{
    /// <summary>
    /// HTTP header name for correlation ID.
    /// Default: "X-Correlation-ID"
    /// </summary>
    public string CorrelationIdHeader { get; set; } = "X-Correlation-ID";

    /// <summary>
    /// HTTP header name for tenant ID. The header chooses the tenant only when
    /// <see cref="TrustTenantIdHeader"/> is enabled and the caller's principal carries no tenant claim.
    /// Default: "X-Tenant-ID"
    /// </summary>
    public string TenantIdHeader { get; set; } = "X-Tenant-ID";

    /// <summary>
    /// Whether the tenant header may choose the tenant of a request whose principal has no tenant claim.
    /// Default: false (the header is ignored).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Enable it only when a gateway sets or strips the header and the application is not reachable
    /// around that gateway: any client can send the header, so a directly reachable application would
    /// let the caller pick its tenant. The verified tenant claim always wins, and a header that
    /// disagrees with the claim is refused with 403 whether this option is enabled or not. Enabling
    /// the option is an explicit opt-out of the default and is logged once at startup.
    /// </para>
    /// <para>
    /// An address-based trust list is not offered: <c>UseEncinaContext()</c> must run after
    /// <c>UseForwardedHeaders()</c>, so the peer address a check could use is the forwarded client
    /// address, never the gateway's.
    /// </para>
    /// </remarks>
    public bool TrustTenantIdHeader { get; set; }

    /// <summary>
    /// HTTP header name for idempotency key.
    /// Default: "X-Idempotency-Key"
    /// </summary>
    public string IdempotencyKeyHeader { get; set; } = "X-Idempotency-Key";

    /// <summary>
    /// Whether to include request path in Problem Details.
    /// Default: false
    /// </summary>
    public bool IncludeRequestPathInProblemDetails { get; set; }

    /// <summary>
    /// Whether Problem Details responses may carry the error message (<c>detail</c>) and the
    /// exception type, message and stack trace (<c>exception</c> extension).
    /// Default: false
    /// </summary>
    /// <remarks>
    /// The option is honoured only when <c>IHostEnvironment.IsDevelopment()</c> is true. In any other
    /// environment, or when no host environment can be resolved, it is ignored (fail closed) and a
    /// warning is logged once at startup.
    /// </remarks>
    public bool IncludeErrorMessageInProblemDetails { get; set; }

    /// <summary>
    /// Whether the 400 Problem Details of a validation failure carry an <c>errors</c> member that lists the field
    /// errors. Default: true, in every environment.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The member has the shape of ASP.NET Core <c>ValidationProblemDetails.Errors</c>: an object whose keys are the
    /// field names and whose values are arrays of texts, one per field error. The field name is the property path
    /// exactly as the validation provider reports it (no renaming or camel-casing); an error with no property is
    /// listed under the <c>""</c> key. Each text is a generic one (<c>The value is not valid.</c>) unless
    /// <see cref="IncludeValidationMessagesInProblemDetails"/> is true. Field names are always sent, in every
    /// environment, so never build a property name from data the user submitted.
    /// </para>
    /// <para>
    /// The field errors come only from the validation orchestrator, through
    /// <see cref="Validation.ValidationErrorExtensions.GetValidationErrors(EncinaError)"/>. An error of another
    /// category, or one whose field error list is missing or malformed, is answered with no <c>errors</c> member.
    /// A validation failure of a nested internal request that a handler returns unchanged reaches the endpoint too,
    /// so the field names of that internal request are listed; map such failures in the handler when those names
    /// must stay private.
    /// </para>
    /// <para>
    /// The body is bounded: at most 100 fields, 10 entries per field, field names cut to 256 characters and
    /// messages cut to 512 characters. When any of these caps applies the body also carries
    /// <c>errorsTruncated: true</c>; otherwise that member is absent.
    /// </para>
    /// <para>
    /// A request replayed from the inbox or the idempotency store keeps only the error code and category, so its 400
    /// has no <c>errors</c> member.
    /// </para>
    /// <para>
    /// When false, the 400 has no <c>errors</c> member and <see cref="IncludeValidationMessagesInProblemDetails"/>
    /// has no effect.
    /// </para>
    /// </remarks>
    public bool IncludeValidationErrorsInProblemDetails { get; set; } = true;

    /// <summary>
    /// Whether each entry of the <c>errors</c> member carries the validator's own message instead of the generic
    /// text <c>The value is not valid.</c>. Default: false.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Turn it on only when every validator message is safe to show the caller. Encina cannot know what a message
    /// contains: a message written by the application can quote anything, and several default FluentValidation
    /// messages quote the submitted value, its length or the value of another field. In FluentValidation 12.1.1
    /// the default English templates (<c>LanguageManager</c>) of these rules do so:
    /// </para>
    /// <list type="bullet">
    /// <item><description><c>Equal</c>, <c>NotEqual</c>, <c>GreaterThan</c>, <c>GreaterThanOrEqualTo</c>,
    /// <c>LessThan</c> and <c>LessThanOrEqualTo</c> quote <c>{ComparisonValue}</c>, which is the value of another
    /// field when the rule compares two properties.</description></item>
    /// <item><description><c>InclusiveBetween</c>, <c>ExclusiveBetween</c>, <c>IsInEnum</c> and <c>IsEnumName</c> quote
    /// <c>{PropertyValue}</c>, the submitted value.</description></item>
    /// <item><description><c>Length</c>, <c>MinimumLength</c>, <c>MaximumLength</c> and <c>Length(exact)</c> quote
    /// <c>{TotalLength}</c>, the length of the submitted value, and <c>PrecisionScale</c> quotes its digit and
    /// decimal counts.</description></item>
    /// </list>
    /// <para>
    /// A message longer than 512 characters is cut, and the body then carries <c>errorsTruncated: true</c>. The
    /// option applies in every environment and only when <see cref="IncludeValidationErrorsInProblemDetails"/> is
    /// true. A request replayed from the inbox or the idempotency store keeps only the error code and category, so its 400 has no
    /// <c>errors</c> member and no message.
    /// </para>
    /// </remarks>
    public bool IncludeValidationMessagesInProblemDetails { get; set; }

    /// <summary>
    /// HTTP header name for the data region hint used by the data residency module.
    /// Default: "X-Data-Region"
    /// </summary>
    /// <remarks>
    /// <para>
    /// When present in the incoming request, the middleware stores the header value in
    /// <see cref="IRequestContext"/> metadata so that <c>HttpRegionContextProvider</c> can
    /// resolve the region from the HTTP request without directly accessing
    /// <see cref="Microsoft.AspNetCore.Http.IHttpContextAccessor"/>.
    /// </para>
    /// <para>
    /// The header is optional — if absent, the middleware does not set any region metadata
    /// and region resolution falls back to tenant mapping or the configured default region.
    /// </para>
    /// </remarks>
    public string DataRegionHeaderName { get; set; } = "X-Data-Region";
}

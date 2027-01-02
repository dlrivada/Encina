# Encina.AspNetCore

[![NuGet](https://img.shields.io/nuget/v/Encina.AspNetCore.svg)](https://www.nuget.org/packages/Encina.AspNetCore/)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](../../LICENSE)

ASP.NET Core integration for Encina with Railway Oriented Programming support. This package provides seamless integration between Encina and ASP.NET Core, enabling request context enrichment, authorization, and standardized error handling.

## Features

- ✅ **Request Context Enrichment** - Automatic extraction of CorrelationId, UserId, TenantId, and IdempotencyKey from HttpContext
- ✅ **Request Identity** - One inbound identity scope per request, claim types configured once with `AddEncinaRequestIdentity`
- ✅ **Authorization Pipeline Behavior** - CQRS-aware declarative authorization with `[Authorize]`, `[ResourceAuthorize]`, and auto-applied default policies
- ✅ **RFC 7807 Problem Details** - Intelligent error mapping from `EncinaError` to standardized HTTP responses
- ✅ **Thread-Safe Context Access** - fills the AsyncLocal-based `IRequestContextAccessor` from `Encina` core, which `IEncina.Send`/`Publish`/`Stream` use to seed the `IRequestContext` every pipeline behavior receives
- ✅ **Distributed Tracing** - Automatic correlation ID propagation and Activity integration
- ✅ **.NET 10 Compatible** - Built with latest ASP.NET Core APIs

## Installation

```bash
dotnet add package Encina.AspNetCore
```

## Quick Start

### 1. Register Services

```csharp
var builder = WebApplication.CreateBuilder(args);

// Register Encina with ASP.NET Core integration
builder.Services.AddEncina(cfg =>
{
    cfg.RegisterServicesFromAssemblyContaining<Program>();
}, typeof(Program).Assembly);

builder.Services.AddEncinaAspNetCore(options =>
{
    // Optional: Customize header names
    options.CorrelationIdHeader = "X-Correlation-ID"; // Default
    options.TenantIdHeader = "X-Tenant-ID"; // Default; ignored unless TrustTenantIdHeader is true
    options.IdempotencyKeyHeader = "X-Idempotency-Key"; // Default

    // Optional: Include request path in Problem Details
    options.IncludeRequestPathInProblemDetails = false; // Default

    // Optional: Put the error message in Problem Details (honoured only in Development)
    options.IncludeErrorMessageInProblemDetails = false; // Default
});

// Authorization with CQRS-aware defaults (replaces plain AddAuthorization)
builder.Services.AddEncinaAuthorization(
    auth =>
    {
        auth.AutoApplyPolicies = true; // Auto-apply default policies to commands/queries
    },
    policies =>
    {
        policies.AddRolePolicy("AdminOnly", "Admin");
    });
```

### 2. Configure Middleware Pipeline

```csharp
var app = builder.Build();

app.UseRouting();
app.UseAuthentication(); // Must come before UseEncinaContext
app.UseEncinaContext(); // Runs each request in one inbound identity scope (see "Request identity")
app.UseAuthorization();

app.MapControllers();
app.Run();
```

### 3. Use in Minimal APIs

```csharp
app.MapPost("/api/users", async (CreateUserCommand command, IEncina Encina, HttpContext httpContext) =>
{
    var result = await Encina.Send(command);

    return result.Match(
        Right: user => Results.Created($"/api/users/{user.Id}", user),
        Left: error => error.ToProblemDetails(httpContext)
    );
});
```

### 4. Use in Controllers

```csharp
[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly IEncina _Encina;

    public UsersController(IEncina Encina)
    {
        _Encina = Encina;
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateUserCommand command)
    {
        var result = await _Encina.Send(command);

        return result.Match(
            Right: user => Created($"/api/users/{user.Id}", user),
            Left: error => error.ToActionResult(HttpContext)
        );
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(int id)
    {
        var result = await _Encina.Send(new GetUserQuery(id));

        return result.Match(
            Right: user => Ok(user),
            Left: error => error.ToActionResult(HttpContext)
        );
    }
}
```

## Core Components

### 1. Request Context Middleware

`app.UseEncinaContext()` automatically enriches `IRequestContext` from the incoming HTTP request:

**Extracted Values:**

- **CorrelationId**: From `X-Correlation-ID` header, `Activity.Current.Id`, or auto-generated GUID
- **UserId**: From the authenticated `ClaimsPrincipal`, through `RequestIdentityOptions.UserIdClaimTypes`
- **TenantId**: From the principal's tenant claim (`RequestIdentityOptions.TenantIdClaimTypes`). The `X-Tenant-ID` header is ignored unless `TrustTenantIdHeader` is enabled, and then it applies only when the principal has no tenant claim (see [Tenant resolution](#tenant-resolution))
- **IdempotencyKey**: From `X-Idempotency-Key` header
- **IpAddress**: From `HttpContext.Connection.RemoteIpAddress` only; `X-Forwarded-For` is never read, because the address feeds the audit trail

**Behind a reverse proxy**, register `UseForwardedHeaders()` with the proxies you trust, before `UseEncinaContext()`. ASP.NET Core then rewrites `RemoteIpAddress` from those proxies only:

```csharp
using System.Net;
using Microsoft.AspNetCore.HttpOverrides;

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor;
    options.KnownProxies.Add(IPAddress.Parse("10.0.0.10")); // or add to KnownIPNetworks
});

app.UseForwardedHeaders(); // before UseEncinaContext()
```

**Automatic Features:**

- Sets correlation ID in response headers
- Integrates with distributed tracing (Activity)
- Thread-safe context propagation via AsyncLocal

**Example:**

```csharp
public class CreateOrderHandler : ICommandHandler<CreateOrderCommand, Order>
{
    private readonly IRequestContextAccessor _contextAccessor;

    public CreateOrderHandler(IRequestContextAccessor contextAccessor)
    {
        _contextAccessor = contextAccessor;
    }

    public async ValueTask<Either<EncinaError, Order>> Handle(
        CreateOrderCommand request,
        IRequestContext context,
        CancellationToken cancellationToken)
    {
        // Access context from anywhere in the handler
        var userId = context.UserId; // From authenticated user
        var tenantId = context.TenantId; // For multi-tenancy
        var correlationId = context.CorrelationId; // For tracing

        // ... handler logic
    }
}
```

### 2. Request identity

`app.UseEncinaContext()` runs each request in one inbound identity scope built from `HttpContext.User`. `IRequestContext.Identity` carries the result. Claim types are configured once, for every entry point, with `AddEncinaRequestIdentity`:

| `RequestIdentityOptions` list | Default |
|---|---|
| `UserIdClaimTypes` | `sub`, `ClaimTypes.NameIdentifier`, `RequestIdentityOptions.ObjectIdentifierClaimType` |
| `RoleClaimTypes` | `role`, `ClaimTypes.Role` |
| `PermissionClaimTypes` | `permission` |
| `TenantIdClaimTypes` | `tenant_id`, `tid`, `RequestIdentityOptions.TenantIdentifierClaimType` |

Differing values across the configured tenant claim types (for example an application `tenant_id` and an Entra `tid`), or several different values inside one identity, are a conflict, not a choice: the request is refused with 403 (`encina.identity.inbound_tenant_conflict`) and `IRequestContextScopeFactory.RunAsPrincipalAsync` refuses the principal with `encina.identity.conflicting_tenant_claims`; it never becomes anonymous because of conflicting tenant claims. The same value repeated is not a conflict.

```csharp
builder.Services.AddEncinaRequestIdentity(options =>
{
    options.UserIdClaimTypes.Clear();
    options.UserIdClaimTypes.Add("oid");
    options.PermissionClaimTypes.Add("scope");
    options.PermissionClaimSeparator = ' ';
});
```

**Pipeline order.** `UseRouting`, then `UseRewriter` / `UseStatusCodePagesWithReExecute` / `UseExceptionHandler`, then `UseAuthentication`, then `UseEncinaContext`.

| Misordering | Result |
|---|---|
| A request reaches a SignalR hub endpoint with no endpoint resolved before the middleware and an unchanged path | Logs Critical EventId 202 once; every later request is answered 500 |
| A rewrite inside the middleware re-routes a request to a hub | Logs Warning EventId 203; latches nothing |

**Connection requests run anonymous.** They carry no request identity, so identity gates deny them: WebSocket upgrades, any extended CONNECT, GET with `Accept: text/event-stream`, and SignalR hubs including Blazor's `/_blazor`. Per-invocation hub identity is a follow-up (F2 of issue #1705).

**Streaming POST.** A POST that streams its response (MCP Streamable HTTP) keeps its request identity; the endpoint decides when that principal is stale.

**Server-sent events (opt-in).** Call `RunInboundAsync(context.CreateInboundRequestInfo(), ...)` on `IRequestContextScopeFactory` around one event or one dispatch, never around the whole stream. A tenant resolved from the route or the subdomain is lost on this path. `HttpContext` is pooled: call `CreateInboundRequestInfo` while the request is active and never capture the `HttpContext`.

**Authorization.** `[Authorize]` (`AuthorizationPipelineBehavior`, registered by `AddEncinaAuthorization`) evaluates `IRequestContext.Identity`. An anonymous identity is denied with `encina.authorization.unauthenticated`.

#### Subject refusal

An authenticated principal whose subject is unusable is refused, never opened as anonymous. The refusal applies to `IRequestContextScopeFactory.RunAsPrincipalAsync` and to `RunInboundAsync` and to the internal host adapter `RunHostInboundAsync` (the path `UseEncinaContext()` uses). The work is not invoked, and a Warning (EventId 10067) logs the code only, never a claim value. The cause-specific Warnings 10062 to 10064 precede it; they carry claim types, never values. An unauthenticated principal still opens the anonymous scope.

| Cause | Condition | Code (`RequestIdentityErrorCodes`) |
| --- | --- | --- |
| Missing | No configured `UserIdClaimTypes` claim has a non-blank value on any authenticated identity | `encina.identity.missing_subject_claim` (`MissingSubjectClaim`) |
| Malformed | The subject is not a valid user id: surrounding whitespace, or control or format characters (a blank value counts as missing) | `encina.identity.malformed_subject_claim` (`MalformedSubjectClaim`) |
| Reserved | The subject starts with the `service:` prefix, case-insensitive | `encina.identity.reserved_subject_claim` (`ReservedSubjectClaim`) |
| Conflicting | Different subject values across authenticated identities, or several distinct values of the winning claim type inside one identity | `encina.identity.conflicting_subject_claims` (`ConflictingSubjectClaims`) |

- Per identity, the first claim type of `UserIdClaimTypes` with a non-blank value wins. `sub` and `oid` with different values in one identity are therefore not a conflict: `sub` wins.
- Missing is decided for the whole principal. A principal where only some identities carry a subject is accepted.
- `UseEncinaContext()` answers all four causes like the inbound tenant conflict: 403 `application/problem+json` with a fixed detail and no claim value, without running the rest of the pipeline.
- There is no opt-out. An authenticated principal without a subject (for example a stale cookie identity with only a name claim) is also refused on `[AllowAnonymous]` endpoints, because the middleware runs before the endpoint. Connection requests (see below) are not subject-checked: they run anonymous.
- When both the subject and the tenant are bad, the subject code is returned.

#### Tenant resolution

The verified tenant claim always wins. The tenant header (`TenantIdHeader`, default `X-Tenant-ID`) is ignored by default; it chooses the tenant only when the principal has no tenant claim and `TrustTenantIdHeader` is `true`.

| Request | Result |
| --- | --- |
| Principal has a tenant claim, no header | The claim is the tenant |
| Principal has no tenant claim, `TrustTenantIdHeader = false` (default) | The header is ignored (logged at Debug, EventId 10076, no values); no tenant |
| Principal has no tenant claim, `TrustTenantIdHeader = true` | The header is the tenant |
| Header disagrees with the claim, trusted or not | Refused with 403 |
| The principal's identities carry different tenant claims, including differing values across the default claim types (`tenant_id`, `tid`, ...) and several values inside one identity | Refused with 403 |

A refused request is answered by `UseEncinaContext()` with 403 `application/problem+json`, without running the rest of the pipeline and without tenant values in the body. The refusal code is `encina.identity.inbound_tenant_conflict` (`RequestIdentityErrorCodes.InboundTenantConflict`), logged as a Warning with the code only. On the server-sent-event path, `IRequestContextScopeFactory.RunInboundAsync` returns the same `Left`; the endpoint maps it to a response itself.

Enable `TrustTenantIdHeader` only when a gateway sets or strips the header and the application is not reachable around the gateway. Enabling it logs one Warning at startup (EventId 204). There is no address-based trust list, because `UseEncinaContext()` must run after `UseForwardedHeaders()`.

```csharp
builder.Services.AddEncinaAspNetCore(options =>
{
    options.TrustTenantIdHeader = true; // default: false
});
```

`TrustTenantIdHeader` and the `Encina.Tenancy.AspNetCore` header resolver (`HeaderResolver.Enabled` with `TrustedProxies` or `TrustAnyPeer`) are independent opt-ins. When both `UseEncinaContext()` and `UseTenantResolution()` run, set them consistently: a header trusted by one layer and not by the other gives each layer a different tenant. A tenant claim that disagrees with the header is refused with 403 either way.

`MapDPIAEndpoints` no longer reads `X-Tenant-Id`, and the `DPIAEndpointExtensions.TenantIdHeader` constant is removed: the tenant is the one `UseEncinaContext()` bound (the claim, or the trusted header). `X-Module-Id` is unchanged.

#### DPIA management endpoints (fail closed)

`MapDPIAEndpoints(string authorizationPolicy, string prefix = "/api/dpia")` maps seven endpoints (list, get, assess, approve, reject, templates, expired) and applies `RequireAuthorization(authorizationPolicy)` to the whole group. The policy name is required: there is no anonymous mode and no overload without a policy. The application owns the policy (who may act as the DPO); Encina defines no role.

| Condition | Result |
| --- | --- |
| `authorizationPolicy` is `null` | `ArgumentNullException` |
| `authorizationPolicy` is empty or whitespace | `ArgumentException` |
| `AddAuthorization()` was not called, or the policy is not registered in `AuthorizationOptions` | `InvalidOperationException` at startup |
| Approve or reject without a request context, or with an unauthenticated identity | 401 Problem Details, code `encina.authorization.unauthenticated`; the service is not called |

Approve and reject record `IRequestContextAccessor.RequestContext.Identity.UserId` (bound by `UseEncinaContext()`) as the approver or rejector. The former `"DPO"` fallback is gone, and `DPOName` and `DPOEmail` are never the actor. A denial logs only the code (Warning, EventId 8896); the log messages 8872 and 8873 no longer carry the user id.

Pipeline order matters: `UseAuthentication()`, `UseAuthorization()`, `UseEncinaContext()`, then `MapDPIAEndpoints`.

```csharp
builder.Services.AddEncinaDPIA();
builder.Services.AddAuthorization(options =>
    options.AddPolicy("DPOPolicy", policy => policy.RequireRole("dpo")));

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.UseEncinaContext();

app.MapDPIAEndpoints("DPOPolicy");
```

### 3. Authorization Behavior

The `AuthorizationPipelineBehavior` enforces declarative authorization on requests using ASP.NET Core's native authorization system. It supports standard attributes, CQRS-aware default policies, and resource-based authorization.

**Supported Authorization Types:**

- **Authentication Required**: `[Authorize]`
- **Role-Based**: `[Authorize(Roles = "Admin")]` or `[Authorize(Roles = "Admin,Manager")]`
- **Policy-Based**: `[Authorize(Policy = "RequireElevation")]`
- **Resource-Based**: `[ResourceAuthorize("CanEditOrder")]` — request is passed as the resource
- **Multiple Attributes**: Combine multiple `[Authorize]` attributes (all must pass)
- **CQRS Defaults**: Auto-apply `DefaultCommandPolicy`/`DefaultQueryPolicy` when no attributes present
- **Allow Anonymous**: `[AllowAnonymous]` bypasses all authorization

**Example:**

```csharp
// Requires authentication
[Authorize]
public record GetProfileQuery : IQuery<UserProfile>;

// Requires Admin role
[Authorize(Roles = "Admin")]
public record DeleteUserCommand(int UserId) : ICommand<Unit>;

// Requires custom policy
[Authorize(Policy = "RequireElevation")]
public record PromoteUserCommand(int UserId, string NewRole) : ICommand<Unit>;

// Resource-based authorization (request is the resource)
[ResourceAuthorize("CanEditOrder")]
public record UpdateOrderCommand(OrderId Id, string NewStatus) : ICommand<Order>;

// With AutoApplyPolicies=true, this command gets DefaultCommandPolicy automatically
public record CreateItemCommand(string Name) : ICommand<ItemId>;

// Opt-out of all authorization
[AllowAnonymous]
public record GetPublicStatusQuery : IQuery<ServiceStatus>;
```

**Error Codes:**

| Scenario | Error Code |
|----------|-----------|
| Not authenticated (anonymous identity) | `encina.authorization.unauthenticated` |
| Missing roles | `encina.authorization.forbidden` |
| Policy failed | `encina.authorization.policy_failed` |
| Resource authorization denied | `encina.authorization.resource_denied` |

`ToProblemDetails` and `ToActionResult` choose the HTTP status from the error category (next section): an unauthenticated error answers 401 and the other authorization errors answer 403.

> For full documentation including `IResourceAuthorizer`, policy helpers, and testing patterns, see [Authorization Feature Docs](../../docs/features/authorization.md).

### 4. Problem Details Extensions

Convert `EncinaError` to standardized RFC 7807 Problem Details responses:

**Category-based status mapping:**

The host does not parse error codes. `ToProblemDetails` reads `error.GetCategory()` and looks the status up in the core table `ErrorCategoryHttp` ([ADR-062](../../docs/architecture/adr/062-error-category-contract.md)), so every REST host answers the same status for the same category.

| `ErrorCategory` | HTTP Status | Title |
|-----------------|-------------|-------|
| `Internal` | 500 | Internal Server Error |
| `Validation` | 400 | Bad Request |
| `InvalidRequest` | 400 | Bad Request |
| `Unauthenticated` | 401 | Unauthorized |
| `Forbidden` | 403 | Forbidden |
| `NotFound` | 404 | Not Found |
| `Conflict` | 409 | Conflict |
| `AlreadyExists` | 409 | Conflict |
| `FailedPrecondition` | 400 | Bad Request |
| `RateLimited` | 429 | Too Many Requests |
| `Unavailable` | 503 | Service Unavailable |
| `Timeout` | 504 | Gateway Timeout |
| `UpstreamFailure` | 502 | Bad Gateway |
| `Cancelled` | 499 | Client Closed Request |

- An error without a code answers 500.
- The title is the reason phrase of the effective status.
- `errorCode` stays in the body; the error message is never published, except through the Development-only option described under [EncinaAspNetCoreOptions](#encinaaspnetcoreoptions).

**Response headers:**

| Header | Status | Value |
|--------|--------|-------|
| `Retry-After` | 429, 503 | Delta-seconds, written only when the error carries `EncinaErrorMetadataKeys.RetryAfter` as a `TimeSpan`. It overwrites a `Retry-After` already on the response. |
| `WWW-Authenticate` | 401 | `Bearer` by default, or the value of `EncinaErrorMetadataKeys.AuthenticateChallenge`. A `WWW-Authenticate` already set by the authentication handler is kept. |

The headers are written when the result is executed, not when `ToProblemDetails` returns it.

**Example:**

```csharp
// In Minimal API
app.MapPost("/api/orders", async (CreateOrderCommand cmd, IEncina Encina, HttpContext ctx) =>
{
    var result = await Encina.Send(cmd);

    return result.Match(
        Right: order => Results.Created($"/api/orders/{order.Id}", order),
        Left: error => error.ToProblemDetails(ctx) // Returns IResult
    );
});

// In Controller
[HttpPost]
public async Task<IActionResult> Create(CreateOrderCommand cmd)
{
    var result = await _Encina.Send(cmd);

    return result.Match(
        Right: order => Created($"/api/orders/{order.Id}", order),
        Left: error => error.ToActionResult(HttpContext) // Returns IActionResult
    );
}
```

**Generated Problem Details:**

```json
{
  "type": "https://tools.ietf.org/html/rfc7231#section-6.5.1",
  "title": "Bad Request",
  "status": 400,
  "traceId": "00-a1b2c3d4e5f6g7h8i9j0k1l2m3n4o5p6-q7r8s9t0u1v2w3x4-01",
  "correlationId": "f47ac10b-58cc-4372-a567-0e02b2c3d479",
  "errorCode": "validation.email_required"
}
```

`detail` is omitted by default: `EncinaError.Message` does not reach the response by default (only the Development-only option described under [EncinaAspNetCoreOptions](#encinaaspnetcoreoptions) adds it). The response carries the status, a generic title, `errorCode`, `traceId` and `correlationId` (whenever the Encina context middleware ran: it is the normalized id of the ambient request context, identical to the `Correlation-Id` response header, so a client id that is too long or has control characters is replaced, never echoed; without a request context the field is omitted). A validation failure can also carry [`errors`](#validation-errors).

#### Validation errors

`ToProblemDetails` and `ToActionResult` answer a validation failure (`ErrorCategory.Validation` with the field errors that `ValidationOrchestrator` attaches, read through `GetValidationErrors()`) with a `ValidationProblemDetails`. Its `errors` member maps each field name to an array of strings, the shape of ASP.NET Core `ValidationProblemDetails.Errors`. It is written by default in every environment.

With the default options in Production (abridged):

```json
{
  "title": "Bad Request",
  "status": 400,
  "errors": {
    "Name": ["The value is not valid."]
  },
  "errorCode": "encina.validation.failed"
}
```

- The field name is the property path exactly as the validation provider reports it, with no renaming or camel-casing. An error with no property goes under the `""` key. Field names are always sent, in every environment, so never build a property name from data the user submitted.
- Each field error is one entry, in the order reported.
- At most 100 fields and 10 entries per field are listed. Field names are cut to 256 characters and validator messages to 512. When any cap applies the body carries `errorsTruncated: true`; otherwise that member is absent.
- An error of another category, or a validation failure whose field error list is missing or malformed, keeps its category's status and has no `errors` member. Building the member never throws.
- A request replayed from the inbox or the idempotency store keeps only the error code and category, so its 400 has no `errors` member.

| Option | Default | Effect |
| --- | --- | --- |
| `IncludeValidationErrorsInProblemDetails` | `true` | When `false`, the response has no `errors` member. |
| `IncludeValidationMessagesInProblemDetails` | `false` | When `true`, each entry is the validator's own message instead of `The value is not valid.` (an empty message keeps the generic text). |

```csharp
services.AddEncinaAspNetCore(o => { o.IncludeValidationMessagesInProblemDetails = true; });
```

> **Warning.** Turn messages on only when every validator message is safe to show the caller. A message written by the application can quote anything, and these FluentValidation 12.1.1 default templates quote data:
>
> - `Equal`, `NotEqual`, `GreaterThan`, `GreaterThanOrEqualTo`, `LessThan`, `LessThanOrEqualTo`: `{ComparisonValue}`, which is another field's value when the rule compares two properties.
> - `InclusiveBetween`, `ExclusiveBetween`, `IsInEnum`, `IsEnumName`: `{PropertyValue}`, the submitted value.
> - `Length` (range and exact), `MinimumLength`, `MaximumLength`: `{TotalLength}`, the length of the submitted value.
> - `PrecisionScale`: its digit counts.

#### Optional request path

```csharp
services.AddEncinaAspNetCore(options =>
{
    options.IncludeRequestPathInProblemDetails = true;
});
```

This adds the `instance` field:

```json
{
  "instance": "/api/users",
  "type": "https://tools.ietf.org/html/rfc7231#section-6.5.4",
  "title": "Not Found",
  "status": 404
}
```

#### Development mode error messages

Set `IncludeErrorMessageInProblemDetails = true` and run in the Development environment to get the message in `detail` and the `exception` extension:

```csharp
services.AddEncinaAspNetCore(options =>
{
    options.IncludeErrorMessageInProblemDetails = true; // Ignored outside Development
});
```

```json
{
  "type": "https://tools.ietf.org/html/rfc7231#section-6.6.1",
  "title": "Internal Server Error",
  "status": 500,
  "detail": "Database connection failed",
  "exception": {
    "type": "System.InvalidOperationException",
    "message": "Database connection failed",
    "stackTrace": "at MyApp.OrderHandler.Handle(...)"
  }
}
```

### 5. Request Context Accessor

Thread-safe access to `IRequestContext` anywhere in your application:

```csharp
public class AuditService
{
    private readonly IRequestContextAccessor _contextAccessor;
    private readonly ILogger<AuditService> _logger;

    public AuditService(IRequestContextAccessor contextAccessor, ILogger<AuditService> logger)
    {
        _contextAccessor = contextAccessor;
        _logger = logger;
    }

    public void LogAction(string action)
    {
        var context = _contextAccessor.RequestContext;

        _logger.LogInformation(
            "User {UserId} performed {Action} (CorrelationId: {CorrelationId})",
            context?.UserId ?? "anonymous",
            action,
            context?.CorrelationId);
    }
}
```

**Key Features:**

- Uses `AsyncLocal<T>` for safe context propagation across async calls
- Isolated between concurrent requests
- Null when accessed outside of request context

**Nested dispatches (pre-1.0 behaviour):**

The context set by `UseEncinaContext()` seeds the *first* `Send`, `Publish` or `Stream` of the HTTP request (the entry point) as-is, idempotency key included. A dispatch issued while another one is running (a handler that sends another command, publishes a notification or domain events, or enumerates a stream) gets a derived context instead:

| Property | Nested dispatch |
|---|---|
| `CorrelationId`, `UserId`, `TenantId`, `Metadata` | Same as the outer dispatch |
| `Timestamp` | When the nested dispatch starts (read from the `TimeProvider` given to `Encina`) |
| `IdempotencyKey` | `null`; `context.IsNestedDispatch()` returns `true` |

The key identifies the client's logical request, which the entry point's idempotency check already covers. Passing it on would make the inbox (`InboxPipelineBehavior`) or `DistributedIdempotencyPipelineBehavior` treat the nested command as a duplicate of the outer one; without a key, both behaviors let a nested idempotent request run. To deduplicate a nested request on its own, send it with an explicit context carrying its own key:

```csharp
await encina.Send(
    new ReserveStockCommand(order.Id),
    contextAccessor.RequestContext!.WithIdempotencyKey($"{order.Id}:reserve-stock"),
    cancellationToken);
```

A context passed explicitly to `Send`, `Publish` or `Stream` is always used as-is.

## Configuration Options

### EncinaAspNetCoreOptions

```csharp
services.AddEncinaAspNetCore(options =>
{
    // Header name for correlation ID (default: "X-Correlation-ID")
    options.CorrelationIdHeader = "X-Request-ID";

    // Header name for tenant ID (default: "X-Tenant-ID"); ignored unless TrustTenantIdHeader is true
    options.TenantIdHeader = "X-Customer-ID";

    // Let the tenant header choose the tenant when the principal has no tenant claim (default: false).
    // Enable only behind a gateway that sets or strips the header; see "Tenant resolution".
    options.TrustTenantIdHeader = false;

    // Header name for idempotency key (default: "X-Idempotency-Key")
    options.IdempotencyKeyHeader = "Idempotency-Key";

    // Include request path in Problem Details (default: false)
    options.IncludeRequestPathInProblemDetails = true;

    // Include the error message and exception details in Problem Details
    // (default: false; honoured only when IHostEnvironment.IsDevelopment())
    options.IncludeErrorMessageInProblemDetails = false;
});
```

| Option | Default | Effect |
| --- | --- | --- |
| `IncludeRequestPathInProblemDetails` | `false` | Adds `instance` with the request path. |
| `IncludeErrorMessageInProblemDetails` | `false` | When `true` and the host environment is Development, `detail` carries `EncinaError.Message` and, when the error carries an exception, the `exception` extension (type, message, stack trace) is added. In any other environment, or when no host environment can be resolved, the option is ignored (fail closed) and a warning (EventId 205) is logged once at startup. When honoured in Development, a warning (EventId 206) is logged once at startup because responses expose error messages. |

The two options for the `errors` member of a validation failure are listed under [Validation errors](#validation-errors). Claim types are not configured here; see [Request identity](#2-request-identity).

## Custom Status Codes

Override the category's status for specific errors with the `statusCode` parameter. The title and the headers follow the effective status (a status without a known reason phrase, such as 410, gets the generic title `An error occurred`):

```csharp
app.MapDelete("/api/users/{id}", async (int id, IEncina Encina, HttpContext ctx) =>
{
    var result = await Encina.Send(new DeleteUserCommand(id));

    return result.Match(
        Right: _ => Results.NoContent(),
        Left: error => error.ToProblemDetails(ctx, statusCode: 410) // Custom: 410 Gone
    );
});
```

## Multi-Tenancy Example

```csharp
// The middleware takes the tenant ID from the principal's tenant claim
// (or from the tenant header only when TrustTenantIdHeader is enabled)
public class GetOrdersQueryHandler : IQueryHandler<GetOrdersQuery, IEnumerable<Order>>
{
    private readonly IOrderRepository _repository;

    public async ValueTask<Either<EncinaError, IEnumerable<Order>>> Handle(
        GetOrdersQuery request,
        IRequestContext context,
        CancellationToken cancellationToken)
    {
        // context.TenantId is automatically populated from HttpContext
        if (context.TenantId == null)
            return EncinaErrors.Create("tenant.missing", "Tenant ID is required");

        var orders = await _repository.GetByTenantAsync(context.TenantId, cancellationToken);
        return orders;
    }
}
```

## Idempotency Example

```csharp
// Client sends idempotency key in header
// X-Idempotency-Key: 550e8400-e29b-41d4-a716-446655440000

public class ChargeCustomerHandler : ICommandHandler<ChargeCustomerCommand, Receipt>
{
    private readonly IPaymentService _paymentService;
    private readonly IReceiptRepository _receiptRepository;

    public async ValueTask<Either<EncinaError, Receipt>> Handle(
        ChargeCustomerCommand request,
        IRequestContext context,
        CancellationToken cancellationToken)
    {
        // Check if already processed (implement your own caching/storage)
        if (context.IdempotencyKey != null)
        {
            var existingReceipt = await _receiptRepository
                .GetByIdempotencyKeyAsync(context.IdempotencyKey, cancellationToken);

            if (existingReceipt != null)
                return existingReceipt; // Return cached result
        }

        // Process payment
        var receipt = await _paymentService.ChargeAsync(request.Amount, cancellationToken);

        // Store with idempotency key
        if (context.IdempotencyKey != null)
            await _receiptRepository.SaveAsync(receipt, context.IdempotencyKey, cancellationToken);

        return receipt;
    }
}
```

## Error Handling Best Practices

### 1. Domain-Specific Error Codes

Use consistent error code patterns:

```csharp
// Validation errors
EncinaErrors.Create("validation.email_invalid", "Email address is not valid");
EncinaErrors.Create("validation.password_weak", "Password must be at least 8 characters");

// Not found errors
EncinaErrors.Create("user.not_found", $"User with ID {id} was not found");
EncinaErrors.Create("order.not_found", $"Order with ID {id} was not found");

// Conflict errors
EncinaErrors.Create("user.already_exists", $"User with email {email} already exists");
EncinaErrors.Create("order.already_shipped", "Cannot modify order that has been shipped");

// Authorization errors (handled by library via EncinaErrorCodes constants)
EncinaErrors.Forbidden("RequireElevation"); // encina.authorization.forbidden
EncinaErrors.Unauthorized();                // encina.authorization.unauthorized (403)
EncinaErrors.Unauthenticated();             // encina.authorization.unauthenticated (401)
```

### 2. Rich Error Details

Attach structured details to an `EncinaError` so server-side code (handlers, behaviors, logging that records only safe fields) can read them. The details stay on the `EncinaError`; apart from the validation field errors, they are not copied into the HTTP response:

```csharp
return EncinaErrors.Create(
    code: "validation.failed",
    message: "Request validation failed",
    details: new Dictionary<string, object?>
    {
        ["validationErrors"] = new[]
        {
            new { Field = "Email", Error = "Email is required" },
            new { Field = "Password", Error = "Password must be at least 8 characters" }
        }
    });
```

This metadata is not copied into the Problem Details response. The response carries `traceId`, `correlationId` and `errorCode` (plus `detail` and the `exception` extension in the Development-only case described in [EncinaAspNetCoreOptions](#encinaaspnetcoreoptions)). The exception is the field error list of the validation orchestrator (see [Validation errors](#validation-errors)); expose other structured data to clients through your own response contract.

## Integration with Other Packages

Encina.AspNetCore works seamlessly with other Encina satellite packages:

### With FluentValidation

```csharp
builder.Services.AddEncinaFluentValidation(assemblies); // Validation happens before authorization
builder.Services.AddEncina(cfg => { }, assemblies);
builder.Services.AddEncinaAspNetCore();
```

Pipeline order: Validation → Authorization → Handler

### With GuardClauses

```csharp
public record CreateOrderCommand(int CustomerId, decimal Amount) : ICommand<Order>
{
    public void Validate()
    {
        Guard.Against.NegativeOrZero(CustomerId);
        Guard.Against.NegativeOrZero(Amount);
    }
}
```

Pipeline order: Guard Clauses → Validation → Authorization → Handler

## Testing

### Unit Testing Handlers

```csharp
[Fact]
public async Task Handle_ValidRequest_ReturnsUser()
{
    // Arrange
    var handler = new GetUserHandler(_mockRepository.Object);
    var context = RequestContext.CreateForTest(
        userId: "test-user",
        correlationId: "test-correlation-id"
    );

    // Act
    var result = await handler.Handle(
        new GetUserQuery(123),
        context,
        CancellationToken.None);

    // Assert
    result.IsRight.Should().BeTrue();
}
```

### Integration Testing

```csharp
public class UsersControllerTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public UsersControllerTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CreateUser_ValidCommand_Returns201()
    {
        // Arrange
        var command = new CreateUserCommand("test@example.com", "password123");
        var correlationId = Guid.NewGuid().ToString();

        _client.DefaultRequestHeaders.Add("X-Correlation-ID", correlationId);

        // Act
        var response = await _client.PostAsJsonAsync("/api/users", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Should().ContainKey("X-Correlation-ID");
    }
}
```

## Performance Considerations

- **AsyncLocal Overhead**: Minimal (~10ns per access)
- **Reflection Caching**: Authorization attributes are cached via expression tree compilation
- **Zero Allocations**: Hot paths avoid allocations where possible
- **Thread-Safe**: All components are thread-safe and support high concurrency

## Module Health Checks

For applications using the Modular Monolith pattern, Encina.AspNetCore provides health check integration for modules that implement `IModuleWithHealthChecks`.

### Implementing Health Checks in Modules

```csharp
using Encina.AspNetCore.Modules;
using Encina.Messaging.Health;

public class OrdersModule : IModuleWithHealthChecks
{
    private readonly string _connectionString;

    public OrdersModule(string connectionString)
    {
        _connectionString = connectionString;
    }

    public string Name => "Orders";

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddScoped<IOrderRepository, OrderRepository>();
    }

    public IEnumerable<IEncinaHealthCheck> GetHealthChecks()
    {
        yield return new OrdersDatabaseHealthCheck(_connectionString);
        yield return new OrdersQueueHealthCheck();
    }
}
```

### Registering Module Health Checks

```csharp
// Register all module health checks
builder.Services
    .AddHealthChecks()
    .AddEncinaModuleHealthChecks();

// Or register health checks for a specific module
builder.Services
    .AddHealthChecks()
    .AddEncinaModuleHealthChecks<OrdersModule>();
```

### Exposing Health Check Endpoints

```csharp
// All module health checks
app.MapHealthChecks("/health/modules", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("modules")
});

// All encina health checks (includes modules)
app.MapHealthChecks("/health/encina", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("encina")
});
```

### Default Tags

Module health checks are automatically tagged with:
- `encina` - All Encina health checks
- `ready` - Readiness probe compatible
- `modules` - Module-specific health checks

## Health Checks in Microservices

For microservices architectures, Encina provides health checks for infrastructure dependencies (databases, message brokers, caches) through its provider packages. For checking downstream service dependencies, we recommend combining Encina health checks with existing .NET ecosystem packages.

### Combining Encina with Downstream Service Checks

```csharp
// Install: dotnet add package AspNetCore.HealthChecks.Uris

builder.Services
    .AddHealthChecks()
    // Encina infrastructure health checks
    .AddEncinaHealthChecks()           // All registered IEncinaHealthCheck
    .AddEncinaOutbox()                 // Outbox pattern monitoring
    .AddEncinaSaga()                   // Saga state monitoring
    // Downstream service dependencies
    .AddUrlGroup(
        new Uri("https://orders-api/health"),
        name: "orders-service",
        tags: ["downstream", "ready"])
    .AddUrlGroup(
        new Uri("https://payments-api/health"),
        name: "payments-service",
        tags: ["downstream", "ready"])
    .AddUrlGroup(
        new Uri("https://inventory-api/health"),
        name: "inventory-service",
        tags: ["downstream", "critical"]);
```

### Kubernetes Probes Configuration

```csharp
// Liveness - Is the service alive? (only local checks)
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("live")
});

// Readiness - Can the service handle traffic? (includes dependencies)
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

// Startup - Has the service started? (one-time checks)
app.MapHealthChecks("/health/startup", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("startup")
});
```

### Recommended Packages for Microservices

| Package | Purpose |
|---------|---------|
| `AspNetCore.HealthChecks.Uris` | HTTP endpoint checks for downstream services |
| `Grpc.AspNetCore.HealthChecks` | gRPC service health checks |
| `AspNetCore.HealthChecks.Kubernetes` | Kubernetes API health checks |
| `AspNetCore.HealthChecks.OpenIdConnect` | Identity provider health checks |

### Example: Complete Microservice Health Configuration

```csharp
builder.Services
    .AddHealthChecks()
    // Infrastructure (Encina providers)
    .AddEncinaHealthChecks()                          // All Encina checks
    // Database (from Encina.Dapper.PostgreSQL)
    // Automatically registered when using AddEncinaDapper()
    // Message broker (from Encina.RabbitMQ)
    // Automatically registered when using AddEncinaRabbitMQ()
    // Cache (from Encina.Caching.Redis)
    // Automatically registered when using AddEncinaRedis()
    // Downstream services
    .AddUrlGroup(new Uri("https://auth-service/health"), "auth-service", tags: ["downstream", "critical"])
    .AddUrlGroup(new Uri("https://notification-service/health"), "notification-service", tags: ["downstream"]);

// Expose endpoints
app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready") || check.Tags.Contains("downstream")
});

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false // Empty check = always healthy if service responds
});
```

> **For a comprehensive guide** on integrating Encina health checks with the ASP.NET Core ecosystem, Kubernetes probes, and recommended NuGet packages, see [Health Checks Integration Guide](../../docs/guides/health-checks.md).

## Roadmap

This package does NOT include ORM-specific features. For data access integration, see:

- **Encina.EntityFrameworkCore** - Transaction management, outbox pattern, multi-tenancy query filters
- **Encina.Dapper** - Lightweight data access with minimal overhead
- **Encina.Data** - Pure ADO.NET for maximum performance

## Performance

<!-- docref-table: bench:aspnetcore/* -->
<!-- /docref-table -->

*Auto-generated from benchmark data. See [methodology](../../docs/testing/performance-measurement-methodology.md).*

## Additional Resources

- [Encina Core Documentation](../../README.md)
- [Railway Oriented Programming Guide](../../docs/architecture/adr/ADR-006-Pure-ROP-with-Fail-Fast-Exception-Handling.md)
- [IRequestContext Design](../../docs/architecture/adr/ADR-007-IRequestContext-for-Extensibility.md)
- [RFC 7807 - Problem Details](https://tools.ietf.org/html/rfc7807)

## License

This project is licensed under the MIT License - see the [LICENSE](../../LICENSE) file for details.

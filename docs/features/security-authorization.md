---
title: "Security Authorization in Encina"
layout: default
parent: "Features"
---

# Security Authorization in Encina

This guide explains how to enforce security requirements declaratively at the CQRS pipeline level using the `Encina.Security` package. Authorization operates independently of the transport layer (HTTP, messaging, gRPC, serverless), ensuring consistent enforcement across all entry points.

## Table of Contents

1. [Overview](#overview)
2. [The Problem](#the-problem)
3. [The Solution](#the-solution)
4. [Quick Start](#quick-start)
5. [Security Attributes](#security-attributes)
6. [Security Context](#security-context)
7. [Custom Evaluators](#custom-evaluators)
8. [Configuration Options](#configuration-options)
9. [Observability](#observability)
10. [Health Check](#health-check)
11. [Error Handling](#error-handling)
12. [ABAC Decisions and the Audit Trail](#abac-decisions-and-the-audit-trail)
13. [Best Practices](#best-practices)
14. [Testing](#testing)
15. [FAQ](#faq)

---

## Overview

Encina.Security provides attribute-based, transport-agnostic authorization at the CQRS pipeline level:

| Component | Description |
|-----------|-------------|
| **Security Attributes** | Declarative authorization requirements on request types |
| **SecurityPipelineBehavior** | Pipeline behavior that evaluates attributes and short-circuits on failure |
| **SecurityContext** | Immutable per-request security state (identity, roles, permissions) |
| **Permission/Ownership Evaluators** | Extensible evaluation of permissions and resource ownership |
| **SecurityOptions** | Configuration for claim types, default policies, health checks |

### Why Transport-Agnostic Security?

| Benefit | Description |
|---------|-------------|
| **Consistent enforcement** | Same security rules apply whether the request comes via HTTP, message queue, gRPC, or serverless trigger |
| **Declarative** | Security requirements live with the request type, not scattered across controllers or middleware |
| **Composable** | Combine multiple attributes for layered security (authentication + role + permission + ownership) |
| **Extensible** | Plug in custom evaluators for external auth systems (OPA, Casbin, Azure AD) |
| **Observable** | Built-in OpenTelemetry tracing, metrics, and structured logging |

---

## The Problem

Traditional ASP.NET Core authorization is coupled to the HTTP pipeline:

```csharp
// Problem 1: Security lives in the controller, not with the request
[Authorize(Roles = "Admin")]
[HttpGet("orders/{id}")]
public async Task<IActionResult> GetOrder(Guid id)
{
    // What about the same logic via message queue?
    // What about gRPC? Serverless?
}

// Problem 2: Duplicate security logic across transports
public class OrderMessageHandler
{
    public async Task Handle(GetOrderMessage message)
    {
        // Must re-implement the same role check here
        if (!user.IsInRole("Admin")) throw new UnauthorizedException();
    }
}
```

---

## The Solution

With Encina.Security, authorization lives with the request type and is enforced automatically by the pipeline:

```csharp
// Security declaration lives with the request - enforced everywhere
[DenyAnonymous]
[RequirePermission("orders:read")]
public sealed record GetOrderQuery(Guid OrderId) : IQuery<OrderDto>;

// Works the same via HTTP, messaging, gRPC, or serverless
// No duplicate security logic needed
```

---

## Quick Start

### 1. Install the Package

```bash
dotnet add package Encina.Security
```

### 2. Register Services

```csharp
services.AddEncinaSecurity(options =>
{
    options.RequireAuthenticatedByDefault = false; // default
    options.AddHealthCheck = true;                 // optional
});
```

### 3. Decorate Request Types

```csharp
// Public endpoint - no security
[AllowAnonymous]
public sealed record GetPublicCatalogQuery() : IQuery<CatalogDto>;

// Requires authentication
[DenyAnonymous]
public sealed record GetProfileQuery() : IQuery<ProfileDto>;

// Requires specific role
[DenyAnonymous]
[RequireRole("Admin", "Manager")]
public sealed record ApproveOrderCommand(Guid OrderId) : ICommand;

// Requires specific permission
[DenyAnonymous]
[RequirePermission("orders:create")]
public sealed record CreateOrderCommand(OrderData Data) : ICommand;

// Requires resource ownership: the attribute names the member that holds the RESOURCE ID
[DenyAnonymous]
[RequireOwnership("OrderId")]
public sealed record UpdateOrderCommand(Guid OrderId, OrderData Data) : ICommand;
```

`[RequireOwnership]` also needs an `IResourceOwnerResolver` that you register yourself; see [Resource ownership](#resource-ownership).

### 4. Set Security Context (ASP.NET Core Example)

```csharp
// In middleware or pipeline setup
app.Use(async (httpContext, next) =>
{
    var accessor = httpContext.RequestServices.GetRequiredService<ISecurityContextAccessor>();
    accessor.SecurityContext = new SecurityContext(httpContext.User);
    await next();
});
```

---

## Security Attributes

### Evaluation Order

Attributes are evaluated in priority order. The pipeline short-circuits on the first failure.

| Priority | Attribute | Check |
|----------|-----------|-------|
| 0 (skips the rest) | `[AllowAnonymous]` | Skips all checks |
| 1 | `[DenyAnonymous]` | `IsAuthenticated == true` |
| 2 | `[RequireRole]` | User has any listed role (OR) |
| 3 | `[RequireAllRoles]` | User has all listed roles (AND) |
| 4 | `[RequirePermission]` | Permission check via `IPermissionEvaluator` |
| 5 | `[RequireClaim]` | Claim existence or exact value match |
| 6 | `[RequireOwnership]` | Owner resolved by `IResourceOwnerResolver` from the resource id, compared by `IResourceOwnershipEvaluator` |

### Custom Order

Override default priority with the `Order` property:

```csharp
[RequirePermission("orders:read", Order = 1)]  // Check permission first
[DenyAnonymous(Order = 2)]                      // Then check authentication
public sealed record GetOrderQuery(Guid Id) : IQuery<OrderDto>;
```

### Combining Attributes

Multiple attributes can be combined freely. All must pass (AND logic between attributes):

```csharp
[DenyAnonymous]                              // Must be authenticated
[RequireRole("Manager", "Admin")]            // Must have Manager OR Admin role
[RequirePermission("orders:approve")]        // Must have orders:approve permission
[RequireOwnership("OrderId")]                // Must be the owner stored with the order
public sealed record ApproveOrderCommand(Guid OrderId) : ICommand;
```

---

## Security Context

### Claims Extraction

`SecurityContext` extracts claims from `ClaimsPrincipal` using configurable claim types:

| Property | Default Claim Type | Fallback |
|----------|--------------------|----------|
| `UserId` | `sub` | `ClaimTypes.NameIdentifier` |
| `TenantId` | `tenant_id` | — |
| `Roles` | `role` | `ClaimTypes.Role` |
| `Permissions` | `permission` | — |

### Anonymous Context

```csharp
// For unauthenticated requests
var anonymous = SecurityContext.Anonymous;
// anonymous.IsAuthenticated == false
// anonymous.UserId == null
// anonymous.Roles == empty set
// anonymous.Permissions == empty set
```

---

## Custom Evaluators

### Custom Permission Evaluator

Replace the default in-memory evaluator with a database or external service:

```csharp
public sealed class DatabasePermissionEvaluator : IPermissionEvaluator
{
    private readonly IPermissionRepository _repo;

    public DatabasePermissionEvaluator(IPermissionRepository repo) => _repo = repo;

    public async ValueTask<bool> HasPermissionAsync(
        ISecurityContext context, string permission, CancellationToken ct)
    {
        if (context.UserId is null) return false;
        return await _repo.UserHasPermissionAsync(context.UserId, permission, ct);
    }

    public async ValueTask<bool> HasAnyPermissionAsync(
        ISecurityContext context, IEnumerable<string> permissions, CancellationToken ct)
    {
        if (context.UserId is null) return false;
        return await _repo.UserHasAnyPermissionAsync(context.UserId, permissions, ct);
    }

    public async ValueTask<bool> HasAllPermissionsAsync(
        ISecurityContext context, IEnumerable<string> permissions, CancellationToken ct)
    {
        if (context.UserId is null) return false;
        return await _repo.UserHasAllPermissionsAsync(context.UserId, permissions, ct);
    }
}

// Register BEFORE AddEncinaSecurity (TryAdd won't override)
services.AddScoped<IPermissionEvaluator, DatabasePermissionEvaluator>();
services.AddEncinaSecurity();
```

### Resource ownership

`[RequireOwnership("OrderId")]` names the request member that holds the resource id. The owner is resolved on the server from the resource id by an `IResourceOwnerResolver`, then `IResourceOwnershipEvaluator` compares it with the current user.

`AddEncinaSecurity` registers no `IResourceOwnerResolver`. Register your own; without one, every `[RequireOwnership]` check is denied.

`ResolveOwnerIdAsync(Type requestType, object resourceId, CancellationToken)` returns `Either<EncinaError, Option<string>>`:

| Result | Meaning |
|--------|---------|
| `Right(Some(owner))` | The stored owner id of the resource |
| `Right(None)` | The resource was not found, or has no owner |
| `Left` | The lookup failed |

Every outcome other than an owner equal to the current user returns the same `encina.authorization.not_owner` error. One resolver serves every request type, so it switches on `requestType`. The lookup must respect the tenant of the current context; a resource of another tenant is reported as `None`. The request supplies only the resource id:

`AppDbContext` and `Order` are your own types; `Order` has `Id`, `TenantId` and `OwnerId`.

```csharp
// Needs: using static LanguageExt.Prelude; and using Microsoft.EntityFrameworkCore;
public sealed class OrderOwnerResolver(AppDbContext db, ITenantProvider tenants) : IResourceOwnerResolver
{
    public async ValueTask<Either<EncinaError, Option<string>>> ResolveOwnerIdAsync(
        Type requestType, object resourceId, CancellationToken cancellationToken = default)
    {
        // One switch over the request types that declare [RequireOwnership]
        var isOrderRequest = requestType == typeof(UpdateOrderCommand)
            || requestType == typeof(ApproveOrderCommand);

        if (!isOrderRequest || resourceId is not Guid orderId)
        {
            return Right<EncinaError, Option<string>>(None); // unrecognised request type: denied
        }

        var tenantId = tenants.GetCurrentTenantId();
        if (tenantId is null)
        {
            return Right<EncinaError, Option<string>>(None); // no current tenant: do not query
        }

        var owner = await db.Orders
            .Where(o => o.Id == orderId && o.TenantId == tenantId)
            .Select(o => o.OwnerId)
            .FirstOrDefaultAsync(cancellationToken);

        return Right<EncinaError, Option<string>>(Optional(owner));
    }
}

services.AddScoped<IResourceOwnerResolver, OrderOwnerResolver>();
```

Three rules apply to every resolver:

- **Use the id that was checked.** The handler must use the same resource id the check saw. Read it from the request instance the pipeline received, and never re-read a different value (for example from the route or the body) after the check. Register sanitization before security, so the id the check reads is the sanitized one.
- **A collection id reaches the resolver whole.** The pipeline treats only `null`, a blank string and `Guid.Empty` as a missing resource id; an empty collection is not blank and is passed to the resolver as it is. The resolver must define what an empty or partial collection means (for example `Right(None)` unless every element resolves to the current user's resource).
- **Register security before the cache behavior.** Behaviors run in registration order (see [#2184](https://github.com/dlrivada/Encina/issues/2184) for the execution-order contract). Call `AddEncinaSecurity` before `AddEncinaCaching`, so the security checks run on every request, and do not give the cache behavior an earlier stage than security.

### Custom Ownership Evaluator

`IsOwnerAsync(context, ownerId, ct)` receives the owner id that the resolver returned. The pipeline calls it only when the resolver returned an owner; without one the request is denied first.

```csharp
public sealed class TeamOwnershipEvaluator : IResourceOwnershipEvaluator
{
    private readonly ITeamService _teamService;

    public TeamOwnershipEvaluator(ITeamService teamService) => _teamService = teamService;

    public async ValueTask<bool> IsOwnerAsync(
        ISecurityContext context, string? ownerId, CancellationToken ct)
    {
        // Support team-based ownership
        if (context.UserId is null || ownerId is null) return false;

        // Direct ownership
        if (context.UserId == ownerId) return true;

        // Team ownership: check if user is in the same team as the owner
        return await _teamService.AreInSameTeamAsync(context.UserId, ownerId, ct);
    }
}
```

---

## Configuration Options

```csharp
services.AddEncinaSecurity(options =>
{
    // Require authentication for all requests (even without security attributes)
    // Use [AllowAnonymous] to opt out individual requests
    options.RequireAuthenticatedByDefault = true;

    // Throw error when SecurityContext is not available
    // (useful to catch misconfigured middleware)
    options.ThrowOnMissingSecurityContext = true;

    // Register health check
    options.AddHealthCheck = true;

    // Customize claim types
    options.UserIdClaimType = "sub";           // default
    options.RoleClaimType = "role";            // default
    options.PermissionClaimType = "permission"; // default
    options.TenantIdClaimType = "tenant_id";   // default
});
```

---

## Observability

### OpenTelemetry Tracing

Activity source: `Encina.Security`

| Tag | Description |
|-----|-------------|
| `security.request_type` | Name of the request type being authorized |
| `security.user_id` | User ID from security context |
| `security.outcome` | `allowed` or `denied` |
| `security.denial_reason` | Error code when denied |

Each attribute evaluation emits an activity event: `{AttributeType}.evaluated`.

### Metrics

Meter: `Encina.Security`

| Instrument | Type | Description |
|------------|------|-------------|
| `security.authorization.total` | Counter | Total authorization evaluations |
| `security.authorization.allowed` | Counter | Allowed evaluations |
| `security.authorization.denied` | Counter | Denied evaluations |
| `security.authorization.duration` | Histogram (ms) | Duration of authorization evaluation |

### Structured Logging

| EventId | Level | Message |
|---------|-------|---------|
| 50600 | Debug | Authorization started |
| 50601 | Information | Authorization allowed |
| 50602 | Warning | Authorization denied |
| 50603 | Debug | AllowAnonymous skips the checks |
| 50604 | Warning | Missing security context |
| 50608 | Warning | Ownership check denied (reason and error code only) |

All log messages use `LoggerMessage.Define` for zero-allocation structured logging.

---

## Health Check

Enable via `SecurityOptions.AddHealthCheck = true`. The health check verifies that all core security services are registered and resolvable from DI:

- `ISecurityContextAccessor`
- `IPermissionEvaluator`
- `IResourceOwnershipEvaluator`

The health check does not check `IResourceOwnerResolver`.

```text
GET /health
{
  "status": "Healthy",
  "checks": {
    "encina-security": {
      "status": "Healthy",
      "description": "All security services are registered and resolvable.",
      "tags": ["encina", "security", "ready"]
    }
  }
}
```

---

## Error Handling

Authorization failures return `EncinaError` via Railway Oriented Programming (no exceptions):

| Error Code | Meaning |
|------------|---------|
| `encina.authorization.unauthenticated` | User is not authenticated, or the security context is not available (maps to 401) |
| `encina.authorization.insufficient_roles` | User lacks required roles (403) |
| `encina.authorization.permission_denied` | User lacks required permissions (403) |
| `encina.authorization.claim_missing` | Required claim is missing or has wrong value (403) |
| `encina.authorization.not_owner` | User is not the resource owner (403) |

`Encina.Security` emits only `encina.authorization.*` codes, defined as `EncinaErrorCodes.Authorization*` constants in the core package. A missing security context is treated as unauthenticated.

All errors include structured metadata: `requestType`, `stage` and `requirement`; the 403 errors also include `userId`, except `encina.authorization.not_owner`, whose `userId` is always `null`.

---

## ABAC Decisions and the Audit Trail

`Encina.Security` covers roles, permissions, claims and ownership. Fine-grained, attribute-based rules (XACML 3.0 policies and `[RequireCondition]` expressions) belong to the separate [`Encina.Security.ABAC`](https://github.com/dlrivada/Encina/blob/main/src/Encina.Security.ABAC/README.md) package, which enforces them with its own pipeline behavior. When an application needs evidence of who was allowed or denied what, `Encina.Security.ABAC` can record every ABAC decision it enforces in the operation audit store. It is opt-in (`options.AuditDecisions()`) and fail-closed by default; setup and the points to check are in [How to audit ABAC decisions](abac/audit-decisions.md).

Two rules matter when both packages are used:

- Register `AddEncinaSecurity` before `AddEncinaABAC`. Behaviors run in registration order, so the security gates run first and ABAC rows exist only for requests that passed them. Encina logs no warning for the opposite order; the execution-order contract is tracked in [#2184](https://github.com/dlrivada/Encina/issues/2184).
- The ABAC record is the ABAC decision, not the final outcome of the request. A denial by `SecurityPipelineBehavior` or a failure in the handler is not in the ABAC row; join the rows of `AuditPipelineBehavior` by `CorrelationId` for the handler's own record.

Details of the entry are in the [decision audit reference](abac/reference/decision-audit.md); the design is [ADR-047](../architecture/adr/047-abac-decision-audit.md).

---

## Best Practices

1. **Declare security with the request, not the handler**: Put attributes on the request type, not in handler logic
2. **Register custom evaluators before `AddEncinaSecurity()`**: `TryAdd` semantics mean your registrations take precedence
3. **Use `RequireAuthenticatedByDefault = true`** in production: Opt out public endpoints with `[AllowAnonymous]`
4. **Prefer `[RequirePermission]` over `[RequireRole]`**: Permissions are more granular and easier to manage at scale
5. **Use `[RequireOwnership]` for resource-level access control**: Ensures users can only access their own resources
6. **Monitor `security.authorization.denied` metric**: Alerts on unusual denial patterns can point to unusual access patterns

---

## Testing

Use `FakeLogger<T>` and mock evaluators for unit testing:

```csharp
// Arrange
var accessor = Substitute.For<ISecurityContextAccessor>();
accessor.SecurityContext.Returns(new SecurityContext(authenticatedPrincipal));

var behavior = new SecurityPipelineBehavior<MyCommand, Unit>(
    accessor,
    Substitute.For<IPermissionEvaluator>(),
    Substitute.For<IResourceOwnershipEvaluator>(),
    Options.Create(new SecurityOptions()),
    new FakeLogger<SecurityPipelineBehavior<MyCommand, Unit>>());

// Act
var result = await behavior.Handle(command, context, next, ct);

// Assert
result.IsRight.Should().BeTrue(); // Allowed
```

---

## FAQ

### How does this relate to ASP.NET Core `[Authorize]`?

`Encina.Security` operates at the CQRS pipeline level, not the HTTP middleware level. This means the same security rules apply regardless of whether the request comes from an HTTP controller, a message queue consumer, a gRPC service, or a serverless function trigger.

### Can I use both ASP.NET Core authorization and Encina.Security?

Yes. ASP.NET Core authorization runs at the HTTP middleware level (before the request reaches your handlers), while Encina.Security runs inside the CQRS pipeline. They complement each other.

### What happens when no security attributes are present?

By default, requests without security attributes pass through without checks. Set `RequireAuthenticatedByDefault = true` to require authentication for all requests, then use `[AllowAnonymous]` to opt out specific request types.

### How do I handle admin users who are exempt from ownership checks?

Combine attributes with role checks. The current implementation evaluates all attributes (AND logic between attributes), so you would need a custom `IResourceOwnershipEvaluator` (see [Custom Ownership Evaluator](#custom-ownership-evaluator)) or a separate admin-specific request type. Future versions may support attribute-level exemption policies.

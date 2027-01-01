# Encina.Security

[![NuGet](https://img.shields.io/nuget/v/Encina.Security.svg)](https://www.nuget.org/packages/Encina.Security/)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](../../LICENSE)

Transport-agnostic security abstractions and pipeline behavior for Encina. Provides declarative, attribute-based authorization at the CQRS pipeline level, ensuring consistent enforcement across HTTP, messaging, gRPC, and serverless transports.

## Features

- **Declarative Security** - 7 composable security attributes for authentication, roles, permissions, claims, and ownership
- **Transport-Agnostic** - Same security rules apply regardless of entry point (HTTP, messaging, gRPC, serverless)
- **Railway Oriented Programming** - Authorization failures return `EncinaError`, no exceptions
- **Extensible Evaluators** - Plug in custom permission and ownership evaluators (OPA, Casbin, database-backed)
- **Full Observability** - OpenTelemetry tracing, 4 metric instruments, 5 structured log events
- **Health Check** - Optional DI verification health check
- **.NET 10 Compatible** - Built with latest C# features

## Installation

```bash
dotnet add package Encina.Security
```

## Quick Start

### 1. Register Services

```csharp
services.AddEncinaSecurity(options =>
{
    options.RequireAuthenticatedByDefault = true;
    options.AddHealthCheck = true;
});
```

### 2. Decorate Request Types

```csharp
// Public endpoint - no security
[AllowAnonymous]
public sealed record GetPublicCatalogQuery() : IQuery<CatalogDto>;

// Requires authentication + specific permission
[DenyAnonymous]
[RequirePermission("orders:read")]
public sealed record GetOrderQuery(Guid OrderId) : IQuery<OrderDto>;

// Requires authentication + role + ownership
[DenyAnonymous]
[RequireRole("Manager", "Admin")]
[RequireOwnership("OrderId")]
public sealed record UpdateOrderCommand(Guid OrderId, OrderData Data) : ICommand;
```

`[RequireOwnership]` names the request member that holds the resource id; the owner is resolved on the server from that id by an `IResourceOwnerResolver`. `AddEncinaSecurity` registers none, so register your own (without one the check is denied):

```csharp
services.AddScoped<IResourceOwnerResolver, OrderOwnerResolver>();
```

See [Resource ownership](https://github.com/dlrivada/Encina/blob/main/docs/features/security-authorization.md#resource-ownership) for the resolver contract and an example.

### 3. Set Security Context

```csharp
// In ASP.NET Core middleware
app.Use(async (httpContext, next) =>
{
    var accessor = httpContext.RequestServices
        .GetRequiredService<ISecurityContextAccessor>();
    accessor.SecurityContext = new SecurityContext(httpContext.User);
    await next();
});
```

## Security Attributes

| Attribute | Description | Logic |
|-----------|-------------|-------|
| `[AllowAnonymous]` | Skips all security checks | Skip |
| `[DenyAnonymous]` | Requires authenticated identity | Gate |
| `[RequireRole("A", "B")]` | User needs any listed role | OR |
| `[RequireAllRoles("A", "B")]` | User needs all listed roles | AND |
| `[RequirePermission("x:y")]` | Permission via `IPermissionEvaluator` | OR (or AND with `RequireAll`) |
| `[RequireClaim("type", "value")]` | Claim existence or exact match | Match |
| `[RequireOwnership("ResourceIdProp")]` | Owner resolved by `IResourceOwnerResolver` from the resource id, compared by `IResourceOwnershipEvaluator` | Match |

## Custom Evaluators

Register custom evaluators before `AddEncinaSecurity()` to override defaults (TryAdd semantics):

```csharp
// Custom permission evaluator (e.g., database-backed)
services.AddScoped<IPermissionEvaluator, DatabasePermissionEvaluator>();
services.AddEncinaSecurity(); // Won't override your registration
```

## Error Codes

| Code | Meaning |
|------|---------|
| `encina.authorization.unauthenticated` | User is not authenticated, or the security context is not available (maps to 401) |
| `encina.authorization.insufficient_roles` | User lacks required roles (403) |
| `encina.authorization.permission_denied` | User lacks required permissions (403) |
| `encina.authorization.claim_missing` | Required claim missing or wrong value (403) |
| `encina.authorization.not_owner` | User is not the resource owner (403) |

`Encina.Security` emits only `encina.authorization.*` codes (the `EncinaErrorCodes.Authorization*` constants in the core package). A missing security context is reported as unauthenticated.

## Observability

- **Tracing**: `Encina.Security` ActivitySource with outcome/denial tags
- **Metrics**: `security.authorization.total`, `.allowed`, `.denied` (counters), `.duration` (histogram)
- **Logging**: EventId 50600-50604 and 50608 via `LoggerMessage.Define` (zero-allocation)

## Documentation

- [Security Authorization Guide](../../docs/features/security-authorization.md) - Complete feature documentation
- [API Reference](https://docs.encina.dev/api/Encina.Security) - Full API documentation

## Related Packages

| Package | Description |
|---------|-------------|
| `Encina.Security.Audit` | Audit trail logging with multi-provider support |
| `Encina.AspNetCore` | ASP.NET Core integration with HTTP-level authorization |

## License

This project is licensed under the MIT License - see the [LICENSE](../../LICENSE) file for details.

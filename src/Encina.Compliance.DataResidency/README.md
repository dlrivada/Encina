# Encina.Compliance.DataResidency

[![NuGet](https://img.shields.io/nuget/v/Encina.Compliance.DataResidency.svg)](https://www.nuget.org/packages/Encina.Compliance.DataResidency/)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](../../LICENSE)

GDPR Chapter V (Articles 44-49) data sovereignty and residency enforcement for Encina. Provides declarative, attribute-based data residency controls at the CQRS pipeline level with region-based routing, cross-border transfer validation, data location tracking, and immutable audit trail for transfer accountability.

## Features

- **Declarative Residency Policies** -- `[DataResidency("healthcare-data", AllowedRegions = "DE,FR,NL")]` attribute on request types
- **Cross-Border Transfer Validation** -- Five-step GDPR hierarchy: same country, EU/EEA, adequacy decision, allowed safeguards, deny
- **Pipeline-Level Enforcement** -- `DataResidencyPipelineBehavior` validates residency and transfer compliance before processing
- **Region Registry** -- 50+ pre-defined regions (27 EU, 3 EEA, 15+ adequacy countries) with `RegionRegistry.GetByCode`
- **Fluent Policy Configuration** -- `AddPolicy()` builder API with `AllowEU()`, `AllowEEA()`, `AllowAdequate()`, `RequireAdequacyDecision()`
- **Three Enforcement Modes** -- `Block` (reject), `Warn` (log and proceed), `Disabled` (no-op)
- **Data Location Tracking** -- Record where data is stored for GDPR Article 30 compliance
- **No-Cross-Border Attribute** -- `[NoCrossBorderTransfer]` for same-region-only processing
- **Immutable Audit Trail** -- Every residency decision recorded via `IResidencyAuditStore`
- **Railway Oriented Programming** -- All operations return `Either<EncinaError, T>`, no exceptions
- **Full Observability** -- OpenTelemetry tracing, 7 counters, 2 histograms, 35 structured log events, health check
- **10 Database Providers** -- ADO.NET, Dapper, EF Core (SQL Server, PostgreSQL, MySQL) + MongoDB
- **.NET 10 Compatible** -- Built with latest C# features

## Installation

```bash
dotnet add package Encina.Compliance.DataResidency
```

## Quick Start

### 1. Register Services

```csharp
services.AddEncina(config =>
    config.RegisterServicesFromAssemblyContaining<Program>());

services.AddEncinaDataResidency(options =>
{
    options.DefaultRegion = RegionRegistry.DE;
    options.EnforcementMode = DataResidencyEnforcementMode.Block;
    options.TrackDataLocations = true;
    options.TrackAuditTrail = true;
    options.AutoRegisterFromAttributes = true;
    options.AssembliesToScan.Add(typeof(Program).Assembly);
});
```

If you store the residency aggregates in Marten, also call `services.AddDataResidencyAggregates()`. It registers both aggregate repositories, the `ResidencyPolicyProjection` and `DataLocationProjection` projections, and their read models (`ResidencyPolicyReadModel`, `DataLocationReadModel`), which the policy and data location lookups read. Without the projections the lookups find nothing, and the startup seeding services fail to start if the projection infrastructure is missing.

> **Warning**: while inline projections are enabled (`ProjectionOptions.UseInlineProjections`, the default) the read model stays in step with the event streams. With `UseInlineProjections = false` the read model is not written, so the policy lookup finds nothing and every start adds another policy. Rebuild the read model through `IProjectionManager`.

### 2. Mark Data with Residency Attributes

```csharp
// Healthcare data must stay in EU
[DataResidency("healthcare-data", AllowedRegions = "DE,FR,NL",
    RequireAdequacyDecision = true)]
public sealed record GetPatientRecordsQuery(string PatientId) : IRequest<PatientRecords>;

// Financial data restricted to specific regions
[DataResidency("financial-data", AllowedRegions = "DE,FR,LU,CH")]
public sealed record ProcessPaymentCommand(string OrderId) : IRequest<PaymentResult>;

// Prevent any cross-border transfer
[NoCrossBorderTransfer]
public sealed record GetClassifiedDocumentQuery(string DocId) : IRequest<Document>;
```

### 3. Configure Policies via Fluent API

```csharp
services.AddEncinaDataResidency(options =>
{
    options.DefaultRegion = RegionRegistry.DE;

    options.AddPolicy("healthcare-data", policy =>
    {
        policy.AllowEU();
        policy.RequireAdequacyDecision();
    });

    options.AddPolicy("financial-data", policy =>
    {
        policy.AllowRegions(RegionRegistry.DE, RegionRegistry.FR, RegionRegistry.LU);
        policy.AllowTransferBasis(TransferLegalBasis.StandardContractualClauses);
    });

    options.AddPolicy("general-data", policy =>
    {
        policy.AllowEEA();
        policy.AllowAdequate();
    });
});
```

> **Warning**: startup policies are not seeded when tenant context is required: that is, when `RequireTenantContext = true`, or when `RequireTenantContext` is left at `null` and `Encina.Tenancy` is registered. Startup has no tenant. Each category logs a warning (EventId 8695). Create each tenant's policy with `IResidencyPolicyService.CreatePolicyAsync`, passing `tenantId`, as described in [Startup policies in multi-tenant applications](#startup-policies-in-multi-tenant-applications).

#### Startup policies in multi-tenant applications

Policy queries and data locations are scoped to the ambient tenant (`IRequestContextAccessor`): queries filter by it, an operation by location id on another tenant's location reports `residency.location_not_found`, and a new location is recorded under the ambient tenant (an explicit tenant that contradicts it is refused with `residency.tenant_mismatch`). With `RequireTenantContext` left at `null` (the default), a missing tenant fails closed with `residency.tenant_required` when `Encina.Tenancy` is registered. For data locations a whitespace-only tenant counts as none; policy queries treat only an empty tenant as none. `IDataLocationService.RemoveByEntityAsync` attempts every location of the entity and returns the first failure (removals made before it stay applied) instead of reporting success.

At startup, a policy declared with `AddPolicy` or `[DataResidency]` is created only when the lookup answers `residency.policy_not_found`; any other error creates nothing. Startup has no tenant, so when tenant context is required nothing is seeded, and a warning (EventId 8695) is logged for each category. Startup policies are tenantless, so when the startup scope carries an ambient tenant (an `IRequestContextAccessor` with a `TenantId`), nothing is seeded either, and a warning (EventId 8698) is logged once. Create each tenant's policy yourself and pass `tenantId` explicitly (it is not taken from the ambient tenant):

```csharp
var policyService = scope.ServiceProvider.GetRequiredService<IResidencyPolicyService>();

var created = await policyService.CreatePolicyAsync(
    dataCategory: "healthcare-data",
    allowedRegionCodes: ["DE", "FR", "NL"],
    requireAdequacyDecision: true,
    allowedTransferBases: [],
    tenantId: tenantId,
    cancellationToken: cancellationToken);

created.IfLeft(error => logger.LogError("Policy not created: {Code}", error.GetCode().IfNone("encina.unknown")));
```

`CreatePolicyAsync` does not check for an existing policy, so call it once per tenant and category (for example, when you provision the tenant).

> **Warning**: `CreatePolicyAsync` with an empty `allowedRegionCodes` list creates a policy that allows ALL regions, because `IsAllowedAsync` reads an empty list as "all regions allowed". Always pass at least one region.

With `EnforcementMode` set to `Block`, a tenant without a policy has its `[DataResidency]` requests refused (`residency.policy_not_found`); with the default, `Warn`, a warning is logged and the request proceeds. If you set `RequireTenantContext = false`, startup policies are created without a tenant, and requests that carry a tenant do not see them.

Known limits of startup seeding:

- Two replicas starting at the same time can each seed the policy, and the lookup takes the first policy without a defined order (#5650).
- A policy deleted by the operator can reappear at the next start; in `Block` mode this allows the declared regions again, even if the policy was deleted to stop all processing of a category (#5651).
- Changing an attribute or `AddPolicy` declaration does not change a policy that was already created; the existing policy decides (#1921).

### 4. Cross-Border Transfer Validation

```csharp
var validator = serviceProvider.GetRequiredService<ICrossBorderTransferValidator>();

// Validate a transfer from Germany to the US
var result = await validator.ValidateTransferAsync(
    source: RegionRegistry.DE,
    destination: RegionRegistry.US,
    dataCategory: "healthcare-data",
    cancellationToken);

result.Match(
    Right: transfer => Console.WriteLine(transfer.IsAllowed
        ? $"Transfer allowed: {transfer.LegalBasis}"
        : $"Transfer denied: {transfer.Reason}"),
    Left: error => Console.WriteLine($"Validation error: {error.Message}"));
```

#### Partial Adequacy: US and Canada

The US (EU-US Data Privacy Framework, Commission Implementing Decision (EU) 2023/1795) and Canada (PIPEDA) adequacy decisions are **partial** — they only cover, respectively, US organisations certified under the DPF and Canadian commercial organisations covered by PIPEDA. `Region.RequiresRecipientCertification` flags regions where this applies (`RegionRegistry.US` and `RegionRegistry.CA`).

When `RequiresRecipientCertification` is `true`, `HasAdequacyDecision` alone does not make a transfer adequate. Callers must confirm the specific recipient's certification and pass that confirmation explicitly:

```csharp
// HasAdequacy: only treat the region as adequate once the recipient's certification is confirmed
bool isAdequate = adequacyProvider.HasAdequacy(RegionRegistry.US, isRecipientCertified: true);

// ValidateTransferAsync: same explicit confirmation
var result = await validator.ValidateTransferAsync(
    source: RegionRegistry.DE,
    destination: RegionRegistry.US,
    dataCategory: "healthcare-data",
    isRecipientCertified: true,
    cancellationToken);
```

Without `isRecipientCertified: true`, transfers to the US or Canada are treated as **not adequate** and fall back to SCCs, BCRs, or an Art. 49 derogation.

`DataResidencyPipelineBehavior`, which enforces `[DataResidency(RequireAdequacyDecision = true)]` automatically, has no direct caller to pass `isRecipientCertified` to. It resolves certification through `IRecipientCertificationResolver` instead:

```csharp
public interface IRecipientCertificationResolver
{
    ValueTask<bool> IsCertifiedAsync(
        Region destination,
        string dataCategory,
        CancellationToken cancellationToken = default);
}
```

`AddEncinaDataResidency` registers `NullRecipientCertificationResolver` as the default (`TryAddSingleton`), which always answers `false` — **fail closed**: a US or Canada destination is treated as not adequate until the application registers its own resolver, for example backed by a DPF registry lookup or an internal certified-vendor list:

```csharp
services.AddSingleton<IRecipientCertificationResolver, DpfRegistryCertificationResolver>();

services.AddEncinaDataResidency(options =>
{
    options.EnforcementMode = DataResidencyEnforcementMode.Block;
});
```

> **Known risk**: the EU-US Data Privacy Framework adequacy decision is under appeal before the CJEU (case C-703/25 P). If the decision is annulled or narrowed, US transfers relying on DPF certification are no longer adequate under Art. 45; keep a fallback mechanism such as Standard Contractual Clauses ready.

### 5. Region Routing

```csharp
var router = serviceProvider.GetRequiredService<IRegionRouter>();

// Determine where a request should be processed
var regionResult = await router.DetermineTargetRegionAsync<GetPatientRecordsQuery>(
    new GetPatientRecordsQuery("patient-123"),
    cancellationToken);

regionResult.Match(
    Right: region => Console.WriteLine($"Route to: {region.Code} ({region.Name})"),
    Left: error => Console.WriteLine($"Routing failed: {error.Message}"));
```

## Enforcement Modes

| Mode | Behavior | Use Case |
|------|----------|----------|
| `Block` | Non-compliant transfers/storage are rejected with `EncinaError` | Production (recommended) |
| `Warn` | Log warning, allow response to proceed | Migration/testing phase (default) |
| `Disabled` | Skip all residency checks | Development environments |

## Configuration Options

| Option | Type | Default | Description |
|--------|------|---------|-------------|
| `DefaultRegion` | `Region?` | `null` | Default deployment region (fallback for region resolution) |
| `EnforcementMode` | `DataResidencyEnforcementMode` | `Warn` | How to handle residency violations |
| `TrackDataLocations` | `bool` | `true` | Record data locations via `IDataLocationStore` |
| `TrackAuditTrail` | `bool` | `true` | Record all residency decisions in audit store |
| `BlockNonCompliantTransfers` | `bool` | `true` | Deny transfers without adequate legal basis |
| `AddHealthCheck` | `bool` | `false` | Register health check with `IHealthChecksBuilder` |
| `AutoRegisterFromAttributes` | `bool` | `true` | Scan assemblies for `[DataResidency]` at startup |
| `RequireTenantContext` | `bool?` | `null` | Fail policy and data location operations closed without a tenant (`residency.tenant_required`); `null` (auto-detect) means only when `Encina.Tenancy` is registered, `true` always, `false` never (logged as a warning; only tenantless policies and locations are seen, and startup policies are created without a tenant so tenant requests do not see them) |
| `AssembliesToScan` | `List<Assembly>` | `[]` | Assemblies to scan for `[DataResidency]` attributes |
| `AdditionalAdequateRegions` | `List<Region>` | `[]` | Custom regions to treat as having adequacy decisions |

## Error Codes

| Code | Meaning |
|------|---------|
| `residency.region_not_allowed` | Target region is not allowed for the data category |
| `residency.cross_border_denied` | Cross-border transfer denied (no adequate legal basis) |
| `residency.region_not_resolved` | Could not determine the current deployment region |
| `residency.policy_not_found` | No residency policy defined for the data category |
| `residency.policy_already_exists` | A policy already exists for the data category |
| `residency.store_error` | Persistence store operation failed |
| `residency.transfer_validation_failed` | Transfer validation could not be performed |

## Custom Implementations

Register custom implementations before `AddEncinaDataResidency()` to override defaults (TryAdd semantics):

```csharp
// Custom store implementations (e.g., database-backed)
services.AddSingleton<IResidencyPolicyStore, DatabaseResidencyPolicyStore>();
services.AddSingleton<IDataLocationStore, DatabaseDataLocationStore>();
services.AddSingleton<IResidencyAuditStore, DatabaseResidencyAuditStore>();

// Custom service implementations
services.AddSingleton<IRegionContextProvider, HttpHeaderRegionContextProvider>();
services.AddSingleton<IAdequacyDecisionProvider, CustomAdequacyDecisionProvider>();

services.AddEncinaDataResidency(options =>
{
    options.EnforcementMode = DataResidencyEnforcementMode.Block;
    options.AutoRegisterFromAttributes = false;
});
```

## Database Providers

The core package ships with `InMemoryResidencyPolicyStore`, `InMemoryDataLocationStore`, and `InMemoryResidencyAuditStore` for development and testing. Database-backed implementations for the 10 providers are available via satellite packages:

```csharp
// ADO.NET (SQL Server example)
services.AddEncinaADO(config =>
{
    config.UseDataResidency = true;
});

// Dapper (SQL Server example)
services.AddEncinaDapper(config =>
{
    config.UseDataResidency = true;
});

// EF Core (PostgreSQL example)
services.AddEncinaEntityFrameworkCore<AppDbContext>(config =>
{
    config.UseDataResidency = true;
});
```

## Observability

- **Tracing**: `Encina.Compliance.DataResidency` ActivitySource with 3 activity types (`Residency.Pipeline`, `Residency.TransferValidation`, `Residency.LocationRecord`)
- **Metrics**: 7 counters (`residency.pipeline.executions.total`, `residency.policy.checks.total`, `residency.transfers.total`, `residency.transfers.blocked.total`, `residency.locations.recorded.total`, `residency.violations.total`, `residency.audit.entries.total`) and 2 histograms (`residency.pipeline.duration`, `residency.transfer.validation.duration`)
- **Logging**: 35 structured log events via `[LoggerMessage]` source generator (zero-allocation), event IDs 8600-8674
- **Health Check**: Verifies store connectivity, required services, and options configuration

## Health Check

Enable via `DataResidencyOptions.AddHealthCheck`:

```csharp
services.AddEncinaDataResidency(options =>
{
    options.AddHealthCheck = true;
});
```

The health check (`encina-data-residency`) verifies:
- `DataResidencyOptions` are configured
- `IResidencyPolicyStore` is resolvable
- `IDataLocationStore` is resolvable
- `ICrossBorderTransferValidator` is resolvable
- `IResidencyAuditStore` is resolvable when `TrackAuditTrail` is enabled

Tags: `encina`, `compliance`, `data-residency`, `ready`

## Testing

```csharp
// Use in-memory stores for unit testing (registered by default)
services.AddEncinaDataResidency(options =>
{
    options.DefaultRegion = RegionRegistry.DE;
    options.EnforcementMode = DataResidencyEnforcementMode.Block;
    options.AddPolicy("test-data", p => p.AllowEU().RequireAdequacyDecision());
});
```

## Related Packages

| Package | Description |
|---------|-------------|
| `Encina` | Core CQRS pipeline with `IPipelineBehavior` |
| `Encina.Compliance.GDPR` | GDPR processing activity tracking and RoPA |
| `Encina.Compliance.Consent` | GDPR Article 7 consent management |
| `Encina.Compliance.DataSubjectRights` | GDPR Articles 15-22 data subject rights management |
| `Encina.Compliance.Retention` | GDPR Article 5(1)(e) data retention management |
| `Encina.Compliance.Anonymization` | GDPR Article 4(5) data anonymization and pseudonymization |
| `Encina.Compliance.LawfulBasis` | GDPR Article 6 lawful basis tracking |

## GDPR Compliance

This package implements key GDPR requirements:

| Article | Requirement | Implementation |
|---------|-------------|----------------|
| **44** | General principle for transfers | `DataResidencyPipelineBehavior`, `IDataResidencyPolicy` |
| **45** | Adequacy decisions | `IAdequacyDecisionProvider`, `RegionRegistry.AdequacyCountries` |
| **46** | Appropriate safeguards (SCCs, BCRs) | `ICrossBorderTransferValidator`, `TransferLegalBasis` |
| **47** | Binding corporate rules | `TransferLegalBasis.BindingCorporateRules` |
| **49** | Derogations for specific situations | `TransferLegalBasis.ExplicitConsent`, `.PublicInterest`, `.VitalInterests` |
| **5(2)** | Accountability | `IResidencyAuditStore`, `TrackAuditTrail` option |
| **30** | Records of processing activities | `IDataLocationStore`, `TrackDataLocations` option |

## License

This project is licensed under the MIT License - see the [LICENSE](../../LICENSE) file for details.

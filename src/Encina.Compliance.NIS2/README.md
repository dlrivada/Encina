# Encina.Compliance.NIS2

[![NuGet](https://img.shields.io/nuget/v/Encina.Compliance.NIS2.svg)](https://www.nuget.org/packages/Encina.Compliance.NIS2/)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](../../LICENSE)

NIS2 Directive (EU 2022/2555) compliance for Encina. Provides a stateless rule engine that evaluates the 10 mandatory cybersecurity risk-management measures (Article 21(2)), enforces multi-factor authentication, validates encryption policies, assesses supply chain security, tracks incident notification timelines (24h/72h/1mo), and records management accountability (Article 20). All checks run at the CQRS pipeline level, ensuring consistent enforcement across HTTP, messaging, gRPC, and serverless transports.

## Features

- **10 Mandatory Measures (Art. 21(2))** -- Pluggable `INIS2MeasureEvaluator` for each measure: risk analysis, incident handling, business continuity, supply chain, network security, effectiveness assessment, cyber hygiene, cryptography, HR security, and MFA
- **Pipeline-Level Enforcement** -- `NIS2CompliancePipelineBehavior` evaluates `[NIS2Critical]`, `[RequireMFA]`, and `[NIS2SupplyChainCheck]` attributes before request execution
- **MFA Enforcement (Art. 21(2)(j))** -- `[RequireMFA]` attribute with pluggable `IMFAEnforcer` for identity provider integration
- **Encryption Validation (Art. 21(2)(h))** -- `IEncryptionValidator` verifies data-at-rest and in-transit encryption for declared categories and endpoints
- **Supply Chain Security (Art. 21(2)(d))** -- `[NIS2SupplyChainCheck("supplier-id")]` with configurable risk thresholds and supplier registry
- **Incident Notification Timeline (Art. 23(4))** -- Four-phase process: 24h early warning, 72h notification, intermediate reports, 1-month final report
- **Management Accountability (Art. 20)** -- `ManagementAccountabilityRecord` tracks management body approval and cybersecurity training compliance
- **Three Enforcement Modes** -- `Block` (reject), `Warn` (log and proceed), `Disabled` (no-op)
- **Entity Classification** -- `Essential` vs `Important` entity types with 18 sectors across Annexes I and II
- **Railway Oriented Programming** -- All operations return `Either<EncinaError, T>`, no exceptions
- **Full Observability** -- OpenTelemetry tracing (5 activity types), 9 counters, 4 histograms, structured log events, health check
- **.NET 10 Compatible** -- Built with latest C# features

## Installation

```bash
dotnet add package Encina.Compliance.NIS2
```

NIS2 requires `Encina.Compliance.BreachNotification` ([ADR-050](../../docs/architecture/adr/050-modules-may-require-modules.md)), because every reported incident is recorded as a breach. Register it with `AddEncinaBreachNotification()` and `AddBreachNotificationAggregates()`. Without them the host fails to start (log EventId 9288, `Critical` level), and resolving `INIS2IncidentHandler` throws.

The breach service has its own prerequisites, which the application registers too:

- Marten: `AddMarten(...)` and `services.AddEncinaMarten()`.
- An `IRequestContext`. No package registers it, so add it yourself, as in the sample below. The sample returns the ambient context from `IRequestContextAccessor` (which `AddEncina` registers) when there is one: `EncinaContextMiddleware` in `Encina.AspNetCore` sets it for HTTP requests when the application calls `app.UseEncinaContext()`, and Encina sets it during a dispatch. Outside them, such as in the startup check, the sample returns an anonymous context.

## Quick Start

### 1. Register Services

```csharp
services.AddEncina(config =>
    config.RegisterServicesFromAssemblyContaining<Program>());

// Prerequisites of the breach service
services.AddMarten(options => options.Connection(connectionString));
services.AddEncinaMarten();
services.AddScoped<IRequestContext>(sp =>
    sp.GetRequiredService<IRequestContextAccessor>().RequestContext ?? RequestContext.Create());

// Required by NIS2 (ADR-050)
services.AddEncinaBreachNotification();
services.AddBreachNotificationAggregates();

services.AddEncinaNIS2(options =>
{
    options.EntityType = NIS2EntityType.Essential;
    options.Sector = NIS2Sector.DigitalInfrastructure;
    options.EnforcementMode = NIS2EnforcementMode.Block;
    options.EnforceMFA = true;
    options.EnforceEncryption = true;
    options.CompetentAuthority = "bsi@bsi.bund.de";
    options.AddHealthCheck = true;

    // Declare encryption coverage (Art. 21(2)(h))
    options.EncryptedDataCategories.Add("PII");
    options.EncryptedEndpoints.Add("https://api.example.com");

    // Declare organizational measures
    options.HasRiskAnalysisPolicy = true;
    options.HasIncidentHandlingProcedures = true;
    options.HasBusinessContinuityPlan = true;
    options.HasNetworkSecurityPolicy = true;
    options.HasEffectivenessAssessment = true;
    options.HasCyberHygieneProgram = true;
    options.HasHumanResourcesSecurity = true;

    // Register suppliers (Art. 21(2)(d))
    options.AddSupplier("payment-provider", supplier =>
    {
        supplier.Name = "PayCorp";
        supplier.RiskLevel = SupplierRiskLevel.High;
        supplier.LastAssessmentAtUtc = DateTimeOffset.UtcNow.AddMonths(-3);
        supplier.CertificationStatus = "ISO 27001";
    });

    // Management accountability (Art. 20)
    options.ManagementAccountability = new ManagementAccountabilityRecord
    {
        ApprovedByManagement = true,
        ApprovalDateUtc = new DateTimeOffset(2026, 1, 15, 0, 0, 0, TimeSpan.Zero),
        TrainingCompletedByManagement = true,
        TrainingDateUtc = new DateTimeOffset(2026, 2, 1, 0, 0, 0, TimeSpan.Zero)
    };
});
```

### 2. Mark Critical Operations

```csharp
[NIS2Critical(Description = "Core payment processing — critical infrastructure")]
public sealed record ProcessPaymentCommand(decimal Amount)
    : ICommand<PaymentResult>;
```

### 3. Require MFA for Sensitive Operations

```csharp
[RequireMFA(Reason = "Administrative operation requiring elevated authentication")]
public sealed record DeleteUserCommand(string UserId)
    : ICommand<Unit>;
```

### 4. Validate Supply Chain Security

```csharp
[NIS2SupplyChainCheck("payment-provider")]
public sealed record ProcessExternalPaymentCommand(decimal Amount)
    : ICommand<Unit>;

// Multiple suppliers with custom risk thresholds
[NIS2SupplyChainCheck("cloud-provider")]
[NIS2SupplyChainCheck("data-processor", MinimumRiskLevel = SupplierRiskLevel.Medium)]
public sealed record MigrateDataCommand(string DataSetId)
    : ICommand<Unit>;
```

### 5. Report Incidents (Art. 23)

```csharp
var handler = serviceProvider.GetRequiredService<INIS2IncidentHandler>();

// Report an incident. Success does not prove the breach is in the read model
// (see Breach Notification Forwarding)
var result = await handler.ReportIncidentAsync(incident);

result.Match(
    Right: _ => Console.WriteLine($"Incident '{incident.Id}' reported."),
    Left: error => Console.WriteLine($"Report failed: {error.Message}"));

// Get the next pending notification phase and its deadline
var next = await handler.GetNextDeadlineAsync(incident);
```

### 6. Validate Overall Compliance

```csharp
var validator = serviceProvider.GetRequiredService<INIS2ComplianceValidator>();

var result = await validator.ValidateAsync();

result.Match(
    Right: compliance => Console.WriteLine(
        $"Compliance: {compliance.CompliancePercentage}% — "
        + $"{compliance.MissingCount} measure(s) missing"),
    Left: error => Console.WriteLine($"Validation failed: {error.Message}"));
```

## Attributes

| Attribute | Article | Purpose |
|-----------|---------|---------|
| `[NIS2Critical]` | Art. 21 | Marks a request as a critical infrastructure operation; enables enhanced observability |
| `[RequireMFA]` | Art. 21(2)(j) | Requires MFA before request execution; invokes `IMFAEnforcer` |
| `[NIS2SupplyChainCheck("id")]` | Art. 21(2)(d) | Validates supplier risk level before request execution; supports `AllowMultiple` |

## Enforcement Modes

| Mode | Behavior | Use Case |
|------|----------|----------|
| `Block` | Returns error when a compliance check fails | Production (recommended) |
| `Warn` | Logs warning, allows response through | Migration/testing phase (default) |
| `Disabled` | Skips all NIS2 compliance checks entirely | Development environments |

## The 10 Mandatory Measures (Art. 21(2))

| Measure | Article | Evaluator | NIS2Options Flag |
|---------|---------|-----------|------------------|
| Risk analysis and security policies | (a) | `RiskAnalysisEvaluator` | `HasRiskAnalysisPolicy` |
| Incident handling | (b) | `IncidentHandlingEvaluator` | `HasIncidentHandlingProcedures` |
| Business continuity | (c) | `BusinessContinuityEvaluator` | `HasBusinessContinuityPlan` |
| Supply chain security | (d) | `SupplyChainSecurityEvaluator` | `Suppliers` registry |
| Network and system security | (e) | `NetworkSecurityEvaluator` | `HasNetworkSecurityPolicy` |
| Effectiveness assessment | (f) | `EffectivenessAssessmentEvaluator` | `HasEffectivenessAssessment` |
| Cyber hygiene and training | (g) | `CyberHygieneEvaluator` | `HasCyberHygieneProgram` |
| Cryptography and encryption | (h) | `CryptographyEvaluator` | `EnforceEncryption` |
| HR security and access control | (i) | `HumanResourcesSecurityEvaluator` | `HasHumanResourcesSecurity` |
| Multi-factor authentication | (j) | `MultiFactorAuthenticationEvaluator` | `EnforceMFA` |

## Incident Notification Timeline (Art. 23(4))

| Phase | Deadline | Description |
|-------|----------|-------------|
| `EarlyWarning` | 24 hours | Preliminary alert to CSIRT/competent authority (Art. 23(4)(a)) |
| `IncidentNotification` | 72 hours | Initial assessment with severity, impact, and indicators (Art. 23(4)(b)) |
| `IntermediateReport` | On request | Status updates upon CSIRT/authority request (Art. 23(4)(c)) |
| `FinalReport` | 1 month | Detailed description, root cause, mitigation measures (Art. 23(4)(d)) |

## Cross-Cutting Integrations

[Breach notification forwarding](#breach-notification-forwarding) is required. The other integrations are opt-in: they activate only when the corresponding service is registered in DI.

### Resilience

External service calls, except the breach write described under [Breach Notification Forwarding](#breach-notification-forwarding), are protected by a two-tier resilience strategy:

1. **Polly v8 pipeline** — Register a `ResiliencePipeline` with key `"nis2-external"` for retry, circuit breaker, and timeout
2. **Timeout fallback** — When no Polly pipeline is registered, calls use `NIS2Options.ExternalCallTimeout` (default: 5s)

An exception in one of these calls returns a safe fallback, so compliance evaluation does not fail due to an infrastructure outage.

```csharp
// Optional: register a Polly pipeline for NIS2 external calls
services.AddResiliencePipeline("nis2-external", builder =>
{
    builder.AddRetry(new() { MaxRetryAttempts = 2 })
           .AddCircuitBreaker(new())
           .AddTimeout(TimeSpan.FromSeconds(3));
});
```

### Caching & Multi-Tenancy

When `ICacheProvider` is registered, compliance results are cached for `NIS2Options.ComplianceCacheTTL` (default: 5 min, set to `TimeSpan.Zero` to disable). When `IRequestContext` provides a `TenantId`, cache keys are scoped per-tenant (`nis2:compliance:{tenantId}`).

### Breach Notification Forwarding

NIS2 requires BreachNotification ([ADR-050](../../docs/architecture/adr/050-modules-may-require-modules.md)). The default `INIS2IncidentHandler` records every reported incident, significant or not, through `IBreachNotificationService`, with severity mapping (Critical→Critical, High→High, Medium→Medium, Low→Low). Whether every incident should be a GDPR breach record is tracked in [#5522](https://github.com/dlrivada/Encina/issues/5522).

`ReportIncidentAsync` returns success only when the breach service reports that it recorded the breach:

| Outcome of the breach write | Result of `ReportIncidentAsync` |
|---|---|
| The breach service returns a `Left`, including a store that reports the `ExternalCallTimeout` cancellation as a `Left` | That error, unchanged (log EventId 9281, `Error` level, error code only) |
| It throws, including an `OperationCanceledException` from the timeout | `nis2.incident_report_failed` |
| The caller cancels | `OperationCanceledException` is thrown. If the inline projection turns the cancellation into a success ([#2162](https://github.com/dlrivada/Encina/issues/2162)), the report succeeds |

The breach write is not retried and does not go through the `nis2-external` pipeline, because each call creates a new breach and a retry would duplicate it. An error does not guarantee that nothing was stored, except `breach.tenant_mismatch` (below), which is refused before the write.

**Tenant of the breach.** `NIS2Incident.TenantId` is an optional property that the handler passes to `RecordBreachAsync`. `NIS2Incident.Create` does not take it, so set it with a `with` expression. The request context in the table is the ambient one that `IRequestContextAccessor` holds:

```csharp
var result = await handler.ReportIncidentAsync(incident with { TenantId = "tenant-a" });
```

| Incident `TenantId` | Tenant of the request context | Outcome |
|---|---|---|
| Set | None, or the same | Recorded under the incident's tenant |
| Set | A different one | `breach.tenant_mismatch`, returned unchanged; nothing is recorded |
| `null` or empty | Set | Recorded under the context's tenant |
| `null` or empty | None | Recorded with no tenant |

- Set `TenantId` from trusted server-side data, never bound from the request: with no tenant in the request context it is stored as given.
- The comparison with the context's tenant is exact and case-sensitive, with no trimming or validation.
- On `breach.tenant_mismatch`, retrying or clearing `TenantId` does not help (clearing it would record the breach under the context's tenant): correct the tenant, or report from that tenant's context.

A breach with no tenant logs a Warning only when a tenant is required. `BreachNotificationOptions.RequireTenantContext` decides that; by default a tenant is required when `Encina.Tenancy` is registered. `GetBreachesByTenantAsync` does not return a breach with no tenant, so set the property when you report outside a request (a background monitor, an operator tool).

**Any outcome can leave the breach out of the read model.** After a success, an error (including a timeout) or a cancellation, the breach may be missing from it, because the inline projection runs after the breach event is committed and can fail there ([#2153](https://github.com/dlrivada/Encina/issues/2153), [#2162](https://github.com/dlrivada/Encina/issues/2162), [#5411](https://github.com/dlrivada/Encina/issues/5411)); a timeout can also end in success. The deadline query `GetApproachingDeadlineBreachesAsync`, which the opt-in breach deadline monitor and health check use, reads that model, so for a breach missing from it, nobody gets the 72-hour warning.

**When in doubt, report the incident again.** A duplicate breach ([#5571](https://github.com/dlrivada/Encina/issues/5571)) is better than no record. The read model cannot be repaired today, because the projection rebuild fails ([#1906](https://github.com/dlrivada/Encina/issues/1906)).

- **GDPR 72-hour clock**: the breach deadline runs from when the breach is recorded, not from `DetectedAtUtc`, because `RecordBreachAsync` takes no detection time. The handler puts `DetectedAtUtc` (ISO 8601, UTC) in the breach description. Passing it as an argument is tracked in [#5577](https://github.com/dlrivada/Encina/issues/5577).
- **Repeated reports**: reporting the same incident again (for example at another notification phase) creates another breach with its own deadline ([#5571](https://github.com/dlrivada/Encina/issues/5571)).
- **Cancellation**: when the handler throws `OperationCanceledException` for the caller's cancellation, it logs EventId 9289 (`Warning`).

### Encryption Infrastructure Verification

When `IKeyProvider` is registered, `ValidateEncryptionPolicyAsync` verifies the encryption infrastructure has an active key — catching misconfigured key vaults beyond configuration-only checks.

### GDPR Alignment

When `IProcessingActivityRegistry` is registered, the `RiskAnalysisEvaluator` enriches Art. 21(2)(a) evaluation with DPIA context (Art. 35 processing activity count).

## Configuration Options

| Option | Type | Default | Description |
|--------|------|---------|-------------|
| `ExternalCallTimeout` | `TimeSpan` | `5s` | Timeout for external service calls when no Polly pipeline is registered; always bounds the breach write |
| `ComplianceCacheTTL` | `TimeSpan` | `5min` | Cache TTL for compliance results (`TimeSpan.Zero` disables caching) |
| `EntityType` | `NIS2EntityType` | `Essential` | Entity classification (Essential or Important) per Art. 3 |
| `Sector` | `NIS2Sector` | — | Sector per Annexes I/II (18 sectors) |
| `EnforcementMode` | `NIS2EnforcementMode` | `Warn` | Pipeline behavior enforcement mode |
| `EnforceMFA` | `bool` | `true` | Enable MFA enforcement for `[RequireMFA]` requests (Art. 21(2)(j)) |
| `EnforceEncryption` | `bool` | `true` | Enable encryption validation (Art. 21(2)(h)) |
| `IncidentNotificationHours` | `int` | `24` | Early warning deadline in hours (Art. 23(4)(a)) |
| `CompetentAuthority` | `string?` | `null` | CSIRT/authority contact (Art. 23(1)) |
| `ManagementAccountability` | `ManagementAccountabilityRecord?` | `null` | Management body approval and training (Art. 20) |
| `PublishNotifications` | `bool` | `true` | Publish domain notifications for compliance events |
| `AddHealthCheck` | `bool` | `false` | Register NIS2 compliance health check |
| `HasRiskAnalysisPolicy` | `bool` | `false` | Risk analysis policy in place (Art. 21(2)(a)) |
| `HasIncidentHandlingProcedures` | `bool` | `false` | Incident handling procedures in place (Art. 21(2)(b)) |
| `HasBusinessContinuityPlan` | `bool` | `false` | Business continuity plans in place (Art. 21(2)(c)) |
| `HasNetworkSecurityPolicy` | `bool` | `false` | Network/system security policies in place (Art. 21(2)(e)) |
| `HasEffectivenessAssessment` | `bool` | `false` | Effectiveness assessment procedures in place (Art. 21(2)(f)) |
| `HasCyberHygieneProgram` | `bool` | `false` | Cyber hygiene and training programs in place (Art. 21(2)(g)) |
| `HasHumanResourcesSecurity` | `bool` | `false` | HR security and access control policies in place (Art. 21(2)(i)) |
| `EncryptedDataCategories` | `HashSet<string>` | empty | Data categories confirmed encrypted at rest (Art. 21(2)(h)) |
| `EncryptedEndpoints` | `HashSet<string>` | empty | Endpoints confirmed to use encryption in transit (Art. 21(2)(h)) |

## Error Codes

| Code | Meaning |
|------|---------|
| `nis2.compliance_check_failed` | Overall compliance validation failed |
| `nis2.measure_not_satisfied` | Specific Art. 21(2) measure not satisfied |
| `nis2.measure_evaluation_failed` | Measure evaluator execution failure |
| `nis2.mfa_required` | MFA not enabled for `[RequireMFA]` request |
| `nis2.encryption_required` | Encryption requirements not met |
| `nis2.supplier_risk_high` | Supplier risk level exceeds threshold |
| `nis2.supply_chain_check_failed` | Supply chain validation failure |
| `nis2.supplier_not_found` | Supplier not in configured registry |
| `nis2.deadline_exceeded` | Notification deadline exceeded |
| `nis2.incident_report_failed` | Incident reporting failure |
| `nis2.all_phases_complete` | All notification phases already complete |
| `nis2.management_accountability_missing` | Management accountability not configured |
| `nis2.supply_chain_blocked` | Request denied because a supplier is not acceptable (`Forbidden`, HTTP 403) |
| `nis2.check_failed` | Unexpected exception stopped a NIS2 check in the pipeline behavior (`Internal`) |

## Custom Implementations

Register custom implementations before `AddEncinaNIS2()` to override defaults (TryAdd semantics):

```csharp
// Custom MFA enforcer (e.g., Azure AD MFA integration)
services.AddSingleton<IMFAEnforcer, AzureAdMFAEnforcer>();

// Custom encryption validator (e.g., checks actual infrastructure)
services.AddSingleton<IEncryptionValidator, InfrastructureEncryptionValidator>();

// Custom supply chain validator (e.g., integrates with GRC platform)
services.AddSingleton<ISupplyChainSecurityValidator, GrcSupplyChainValidator>();

// Custom incident handler (e.g., SIEM/SOAR integration)
services.AddScoped<INIS2IncidentHandler, SiemIncidentHandler>();

services.AddEncinaNIS2(options =>
{
    options.EntityType = NIS2EntityType.Essential;
    options.Sector = NIS2Sector.Energy;
    options.EnforcementMode = NIS2EnforcementMode.Block;
});
```

## Observability

- **Tracing**: `Encina.Compliance.NIS2` ActivitySource with 5 activity types (`NIS2.Pipeline`, `NIS2.ComplianceCheck`, `NIS2.MeasureEvaluation`, `NIS2.IncidentReport`, `NIS2.SupplyChainAssessment`)
- **Metrics**: 9 counters (`nis2.pipeline.executions.total`, `nis2.compliance.checks.total`, `nis2.measure.evaluations.total`, `nis2.mfa.checks.total`, `nis2.supply_chain.checks.total`, `nis2.encryption.checks.total`, `nis2.incident.reports.total`, `nis2.incident.deadline_checks.total`, `nis2.supply_chain.assessments.total`) and 4 histograms (`nis2.pipeline.duration.ms`, `nis2.compliance.check.duration.ms`, `nis2.measure.evaluation.duration.ms`, `nis2.supply_chain.assessment.duration.ms`)
- **Logging**: Structured log events via `[LoggerMessage]` source generator (zero-allocation, EventIds 9200-9209)
- **Health Check**: Evaluates all 10 mandatory measures — Healthy (all satisfied), Degraded (gaps exist), Unhealthy (validation failed)

## Health Check

Enable via `NIS2Options.AddHealthCheck`:

```csharp
services.AddEncinaNIS2(options =>
{
    options.AddHealthCheck = true;
});
```

The health check (`encina-nis2-compliance`) resolves `INIS2ComplianceValidator` and runs a full compliance validation:

- **Healthy** — All 10 NIS2 mandatory measures are satisfied
- **Degraded** — Some measures are satisfied but gaps exist (reports compliance percentage and missing measures)
- **Unhealthy** — Compliance validation failed or threw an exception

Tags: `encina`, `nis2`, `compliance`, `security`, `ready`

## Entity Classification

| Type | Supervision | Maximum Fines (Art. 34) | Sectors |
|------|-------------|------------------------|---------|
| **Essential** | Ex-ante (proactive) | EUR 10M or 2% worldwide turnover | Annex I (11 sectors) |
| **Important** | Ex-post (reactive) | EUR 7M or 1.4% worldwide turnover | Annex II (7 sectors) |

## Testing

```csharp
// Use default implementations for unit testing.
// Resolving INIS2IncidentHandler also needs an IBreachNotificationService.
services.AddEncinaNIS2(options =>
{
    options.EntityType = NIS2EntityType.Essential;
    options.Sector = NIS2Sector.DigitalInfrastructure;
    options.EnforcementMode = NIS2EnforcementMode.Block;
    options.HasRiskAnalysisPolicy = true;
    options.HasIncidentHandlingProcedures = true;
    // ... set all measure flags for a fully compliant test scenario
});
```

## Related Packages

| Package | Description |
|---------|-------------|
| `Encina` | Core CQRS pipeline with `IPipelineBehavior` |
| `Encina.Security` | Core security abstractions and authorization pipeline |
| `Encina.Security.Audit` | Immutable audit trail for compliance |
| `Encina.Compliance.BreachNotification` | GDPR Articles 33-34 breach notification |
| `Encina.Compliance.GDPR` | GDPR processing activity tracking and RoPA |
| `Encina.Compliance.Consent` | GDPR Article 7 consent management |

## NIS2 Compliance

This package implements key NIS2 Directive requirements:

| Article | Requirement | Implementation |
|---------|-------------|----------------|
| **20(1)** | Management body approval of cybersecurity measures | `ManagementAccountabilityRecord.ApprovedByManagement` |
| **20(2)** | Management body cybersecurity training | `ManagementAccountabilityRecord.TrainingCompletedByManagement` |
| **21(1)** | Appropriate and proportionate risk-management measures | `INIS2ComplianceValidator.ValidateAsync()`, `NIS2ComplianceResult` |
| **21(2)(a-j)** | 10 mandatory cybersecurity measures | 10 `INIS2MeasureEvaluator` implementations |
| **21(2)(d)** | Supply chain security | `[NIS2SupplyChainCheck]`, `ISupplyChainSecurityValidator` |
| **21(2)(h)** | Cryptography and encryption policies | `IEncryptionValidator`, `EncryptedDataCategories`, `EncryptedEndpoints` |
| **21(2)(j)** | Multi-factor authentication | `[RequireMFA]`, `IMFAEnforcer` |
| **23(1)** | Notify CSIRT/competent authority | `INIS2IncidentHandler`, `CompetentAuthority` option |
| **23(4)(a)** | 24h early warning | `NIS2NotificationPhase.EarlyWarning`, `IncidentNotificationHours` |
| **23(4)(b)** | 72h incident notification | `NIS2NotificationPhase.IncidentNotification` |
| **23(4)(c)** | Intermediate reports on request | `NIS2NotificationPhase.IntermediateReport` |
| **23(4)(d)** | 1-month final report | `NIS2NotificationPhase.FinalReport` |
| **34** | Administrative fines | `NIS2EntityType` (Essential: EUR 10M/2%, Important: EUR 7M/1.4%) |

## License

This project is licensed under the MIT License - see the [LICENSE](../../LICENSE) file for details.

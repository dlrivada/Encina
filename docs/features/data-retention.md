---
title: "Data Retention in Encina"
layout: default
parent: "Features"
---

# Data Retention in Encina

This guide explains how to manage GDPR Article 5(1)(e) storage limitation -- declarative data retention management at the CQRS pipeline level using the `Encina.Compliance.Retention` package. Retention enforcement operates independently of the transport layer, ensuring consistent storage limitation compliance across all entry points.

## Table of Contents

1. [Overview](#overview)
2. [The Problem](#the-problem)
3. [The Solution](#the-solution)
4. [Quick Start](#quick-start)
5. [RetentionPeriod Attribute](#retentionperiod-attribute)
6. [Retention Record Lifecycle](#retention-record-lifecycle)
7. [Retention Policies](#retention-policies)
8. [Multi-Tenancy](#multi-tenancy)
9. [Legal Holds](#legal-holds)
10. [Enforcement Service](#enforcement-service)
11. [Audit Trail](#audit-trail)
12. [Domain Notifications](#domain-notifications)
13. [Configuration Options](#configuration-options)
14. [Enforcement Modes](#enforcement-modes)
15. [Database Providers](#database-providers)
16. [Observability](#observability)
17. [Health Check](#health-check)
18. [Error Handling](#error-handling)
19. [Erasing Expired Data](#erasing-expired-data)
20. [Best Practices](#best-practices)
21. [Testing](#testing)
22. [FAQ](#faq)

---

## Overview

Encina.Compliance.Retention provides attribute-based retention tracking and automated enforcement at the CQRS pipeline level:

| Component | Description |
|-----------|-------------|
| **`[RetentionPeriod]` Attribute** | Declarative retention requirements on response classes and properties |
| **`RetentionValidationPipelineBehavior`** | Pipeline behavior that automatically creates retention records when decorated responses are returned |
| **`IRetentionPolicyService`** | Policy management and period resolution, scoped by tenant under [multi-tenancy](#multi-tenancy) |
| **`IRetentionEnforcer`** | Enforcement orchestration -- finds expired records, checks legal holds, executes deletion |
| **`ILegalHoldManager`** | Full legal hold lifecycle with notifications and audit trail |
| **`IRetentionRecordStore`** | Retention record persistence (lifecycle tracking per data entity) |
| **`IRetentionPolicyStore`** | Policy persistence (one retention policy per data category) |
| **`IRetentionAuditStore`** | Immutable audit trail for all retention operations |
| **`ILegalHoldStore`** | Legal hold persistence (litigation hold management) |
| **`RetentionEnforcementService`** | `BackgroundService` with `PeriodicTimer` for automated enforcement cycles |
| **`RetentionOptions`** | Configuration for enforcement mode, intervals, alerts, and auto-registration |

### Why Pipeline-Level Retention?

| Benefit | Description |
|---------|-------------|
| **Automatic tracking** | Retention records are created whenever a response whose `[RetentionPeriod]` sets `Days` or `Years` is returned from a handler |
| **Declarative** | Retention requirements live with the response types, not scattered across services |
| **Transport-agnostic** | Same retention tracking for HTTP, message queue, gRPC, and serverless |
| **Automated enforcement** | Background service periodically identifies and deletes expired data |
| **Legal hold support** | Litigation holds suspend deletion per Article 17(3)(e), within the limit stated in [How Legal Holds Work](#how-legal-holds-work) |
| **Auditable** | Every retention action is recorded with timestamps, actors, and compliance metadata |

---

## The Problem

GDPR Article 5(1)(e) requires that personal data be kept for no longer than is necessary for the purposes for which it is processed. Organizations face several challenges with storage limitation compliance:

- **No systematic tracking** of when data was created and when it should expire
- **No automated enforcement** of deletion policies, leading to data accumulating indefinitely
- **Legal hold management** is complex when litigation requires suspending deletion for specific entities
- **No audit trail** to demonstrate compliance with the accountability principle (Article 5(2))
- **Inconsistent retention periods** when policies are implemented ad-hoc across teams
- **Manual deletion processes** that are error-prone and difficult to verify during regulatory audits
- **No advance warning** before data reaches its retention deadline, preventing proactive review

---

## The Solution

Encina solves this with a unified retention pipeline covering the full data lifecycle:

```text
Request → [RetentionValidationPipelineBehavior: tracked, tenant required and missing, not Disabled?
|              → tenancy.tenant_required, the handler does not run]
+→ Handler → Response → [RetentionValidationPipelineBehavior]
                                       |
                                       +-- No [RetentionPeriod] with Days or Years? → Skip (zero overhead)
                                       +-- Disabled mode? → Skip
                                       +-- Extract entity ID from response (Id or EntityId property)
                                       +-- Resolve retention period from attribute
                                       +-- Create RetentionRecord in IRetentionRecordStore
                                       |   +-- Success → Return response
                                       |   +-- Failure + Block mode → Return error
                                       |   +-- Failure + Warn mode → Log warning, return response

[RetentionEnforcementService] (periodic background service)
       |
       +-- Check for expiring data → Publish DataExpiringNotification
       +-- Get expired records from IRetentionRecordStore
       +-- For each expired record:
       |   +-- Check ILegalHoldStore.IsUnderHoldAsync
       |   |   +-- Under hold → Update to UnderLegalHold, skip deletion
       |   +-- Delegate erasure of the record's category to IRetentionDataEraser (application)
       |   +-- Update record status to Deleted
       |   +-- Record audit entry
       |   +-- Publish DataDeletedNotification
       +-- Publish RetentionEnforcementCompletedNotification
```

---

## Quick Start

### 1. Install the Package

```bash
dotnet add package Encina.Compliance.Retention
```

### 2. Decorate Response Types with Retention Periods

```csharp
// Class-level: all instances of this response are tracked with a 7-year retention
[RetentionPeriod(Years = 7, DataCategory = "financial-records",
    Reason = "German tax law (AO section 147)")]
public sealed record CreateInvoiceResponse
{
    public string Id { get; init; } = string.Empty;
    public decimal Amount { get; init; }
}

// Property-level: specific fields with different retention periods
public sealed record CreateCustomerResponse
{
    public string Id { get; init; } = string.Empty;

    [RetentionPeriod(Days = 365, DataCategory = "marketing-consent",
        Reason = "Consent validity period", AutoDelete = true)]
    public string? MarketingPreferences { get; init; }
}
```

### 3. Register Services

```csharp
services.AddEncina(config =>
    config.RegisterServicesFromAssemblyContaining<Program>());

services.AddEncinaRetention(options =>
{
    options.EnforcementMode = RetentionEnforcementMode.Warn;
    options.DefaultRetentionPeriod = TimeSpan.FromDays(365);
    options.AlertBeforeExpirationDays = 30;
    options.AddHealthCheck = true;
    options.AssembliesToScan.Add(typeof(Program).Assembly);
});
```

### 4. Configure Policies via Fluent API

These policies are created at startup in applications without multi-tenancy. With [multi-tenancy](#multi-tenancy) in use, create them per tenant; [Startup seeding](#startup-seeding) describes what `RequireTenantContext = false` creates.

```csharp
services.AddEncinaRetention(options =>
{
    options.AddPolicy("user-profiles", policy =>
    {
        policy.RetainForDays(365);
        policy.WithAutoDelete();
        policy.WithReason("GDPR Article 5(1)(e) - storage limitation");
    });

    options.AddPolicy("audit-logs", policy =>
    {
        policy.RetainForYears(7);
        policy.WithAutoDelete(false);
        policy.WithLegalBasis("Legal retention requirement");
    });

    options.AddPolicy("session-logs", policy =>
    {
        policy.RetainFor(TimeSpan.FromDays(90));
        policy.WithAutoDelete();
        policy.WithReason("No business need beyond 90 days");
    });
});
```

### 5. Manage Legal Holds

```csharp
var holdManager = serviceProvider.GetRequiredService<ILegalHoldManager>();

// Apply a legal hold for pending litigation
var hold = LegalHold.Create(
    entityId: "invoice-12345",
    reason: "Pending tax audit for fiscal year 2024",
    appliedByUserId: "legal-counsel@company.com");

await holdManager.ApplyHoldAsync("invoice-12345", hold, cancellationToken);

// Release the hold when litigation concludes
await holdManager.ReleaseHoldAsync(hold.Id, "legal-counsel@company.com", cancellationToken);
```

---

## RetentionPeriod Attribute

The `[RetentionPeriod]` attribute marks response types or properties as subject to retention tracking:

```csharp
// Apply to a class -- all instances retain for 7 years
[RetentionPeriod(Years = 7, DataCategory = "financial-records",
    Reason = "German tax law (AO section 147)")]
public sealed record Invoice(string Id, decimal Amount, DateTimeOffset CreatedAtUtc);

// Apply to a property -- specific field retention
public sealed record CustomerProfile
{
    public string Id { get; init; } = string.Empty;

    [RetentionPeriod(Days = 365, DataCategory = "marketing-consent",
        Reason = "Consent validity period", AutoDelete = true)]
    public string? MarketingPreferences { get; init; }
}

// Minimal usage with days only
[RetentionPeriod(Days = 90)]
public sealed record SessionLog(string SessionId, DateTimeOffset StartedAtUtc);
```

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| `Days` | `int` | `0` | Retention period in days (mutually exclusive with `Years`) |
| `Years` | `int` | `0` | Retention period in years, approximated as 365 days per year (mutually exclusive with `Days`) |
| `DataCategory` | `string?` | `null` | Maps to a `RetentionPolicy` category for policy resolution; defaults to type name if not set |
| `Reason` | `string?` | `null` | Documents the legal or business justification for the retention period (Article 5(2) accountability) |
| `AutoDelete` | `bool` | `true` | Whether data should be automatically deleted when the retention period expires |

The computed `RetentionPeriod` property resolves the appropriate `TimeSpan` from `Days` or `Years`. If both are set, `Days` takes precedence. The pipeline tracks only attributes that set one of them: an attribute that sets only a `DataCategory` is not tracked yet ([#5248](https://github.com/dlrivada/Encina/issues/5248)).

---

## Retention Record Lifecycle

Each retention record progresses through a defined lifecycle tracked by `RetentionStatus`:

```text
Active → Expired → Deleted
  |         ↑
  +→ UnderLegalHold → Active (if within period after hold release)
                    → Expired (if past expiration after hold release)
```

| Status | Description |
|--------|-------------|
| `Active` | Data is within its retention period and must not be deleted |
| `Expired` | Retention period has elapsed; data is eligible for deletion |
| `Deleted` | Data has been successfully deleted by the enforcement process |
| `UnderLegalHold` | The record is under a legal hold and is not selected for erasure, regardless of expiration (Article 17(3)(e)) |

### Creating Retention Records

Retention records are typically created automatically by the `RetentionValidationPipelineBehavior`. They can also be created manually:

```csharp
var store = serviceProvider.GetRequiredService<IRetentionRecordStore>();

var record = RetentionRecord.Create(
    entityId: "order-12345",
    dataCategory: "financial-records",
    createdAtUtc: DateTimeOffset.UtcNow,
    expiresAtUtc: DateTimeOffset.UtcNow.AddYears(7),
    policyId: "policy-001");

await store.CreateAsync(record);
```

### Querying Records

```csharp
// Get all records for an entity
var records = await store.GetByEntityIdAsync("order-12345");

// Get all expired records eligible for deletion
var expired = await store.GetExpiredRecordsAsync();

// Get records expiring within the next 30 days
var expiring = await store.GetExpiringWithinAsync(TimeSpan.FromDays(30));
```

---

## Retention Policies

A retention policy defines how long data of a given category should be retained:

```csharp
var policyService = scope.ServiceProvider.GetRequiredService<IRetentionPolicyService>();

var created = await policyService.CreatePolicyAsync(
    dataCategory: "financial-records",
    retentionPeriod: TimeSpan.FromDays(7 * 365),
    autoDelete: true,
    policyType: RetentionPolicyType.TimeBased,
    reason: "German tax law (AO section 147)",
    legalBasis: "Legal obligation (Art. 6(1)(c))",
    cancellationToken: cancellationToken);
```

### Policy Types

| Type | Description |
|------|-------------|
| `TimeBased` | Retention period measured from data creation timestamp (most common) |
| `EventBased` | Retention starts from a specific business event (contract termination, employee departure) |
| `ConsentBased` | Data retained until consent is withdrawn (Article 7(3)) |

### Policy Resolution

`IRetentionPolicyService.GetRetentionPeriodAsync` resolves the period of a data category:

1. The active policy of the category (under multi-tenancy, the tenant's own policy)
2. Otherwise `RetentionOptions.DefaultRetentionPeriod`, only when multi-tenancy is not in use
3. Otherwise the `retention.no_policy_for_category` error

```csharp
var period = await policyService.GetRetentionPeriodAsync("financial-records", cancellationToken);
```

---

## Multi-Tenancy

Multi-tenancy is in use when a `MultiTenancyMarker` or an `ITenantProvider` is registered, or `RetentionOptions.RequireTenantContext` is `true`. A missing tenant is then refused unless `RequireTenantContext` is `false` (see [Opting out](#opting-out)), in line with the fail-closed rule of [SPEC-002](../specifications/SPEC-002-eu-regulatory-readiness.md) (DEC-006). The contract below covers the policy operations of `IRetentionPolicyService`, the retention pipeline and startup seeding. `IRetentionRecordService` and `ILegalHoldService` are not tenant-scoped; for legal holds, see [#1249](https://github.com/dlrivada/Encina/issues/1249).

### Policy operations

A policy is created under the tenant of the request. Reads, lists, period lookups, updates and deactivations see only that tenant's policies.

| Situation | Result |
| --- | --- |
| A tenant is required and the request has none | `tenancy.tenant_required` (EventId 8597) |
| `CreatePolicyAsync` names a `tenantId` other than the request's | `retention.tenant_mismatch` (EventId 8598) |
| `CreatePolicyAsync` names a `tenantId` and the request has none | Accepted: the policy is created under the named tenant |
| A by-id operation on a policy of another tenant | `retention.policy_not_found` |
| The tenant has no policy of its own for a category | `retention.no_policy_for_category` |
| A by-id operation whose policy cannot be loaded, so its owner is unknown | `retention.service_error` (the store error code is logged, EventId 8566) |

A blank tenant is stored as `null`, and the tenantless scope matches both `null` and empty stored values.

### Pipeline

A tracked request is one whose response carries a `[RetentionPeriod]` that sets `Days` or `Years`; an attribute that sets only a `DataCategory` is not tracked yet ([#5248](https://github.com/dlrivada/Encina/issues/5248)). A tracked request without a tenant returns `tenancy.tenant_required` before its handler runs, and nothing is stored (EventId 8538). This applies in every enforcement mode except `Disabled`.

### Opting out

`RequireTenantContext = false` lets requests run without a tenant. In a multi-tenant application this is logged once as a warning (EventId 8599), and tenant scoping still applies: a request without a tenant works on the tenantless policies.

A record tracked without a tenant reaches the `IRetentionDataEraser` with `RetentionErasureTarget.TenantId` set to `null`. If the eraser returns `Left` for such a target, as [Erasing Expired Data](#erasing-expired-data) advises when the tenant scope cannot be established, the record stays `Expired` and its data is not erased.

### Startup seeding

`RetentionFluentPolicyHostedService` and `RetentionAutoRegistrationHostedService` create the fluent and attribute policies:

- Without multi-tenancy, a policy is created only when its category has none (`retention.no_policy_for_category`). A category whose lookup or creation fails is not seeded: a warning with the error code is logged (EventId 8596; an unexpected exception is logged with EventId 8524 instead), seeding continues with the next category, and the category is retried only at the next start.
- With multi-tenancy in use (unless `RequireTenantContext` is `false`), seeding creates nothing, because no tenant exists at startup. The seeding service logs one warning (EventId 8556) with the number of policies to create. Create the declared `[RetentionPeriod]` and `AddPolicy` policies per tenant, through `IRetentionPolicyService` under each tenant's context.
- With multi-tenancy in use and `RequireTenantContext = false`, seeding creates tenantless policies, following the rule of the first item. No tenant's requests see them.

---

## Legal Holds

Legal holds (litigation holds) suspend data deletion for specific entities per GDPR Article 17(3)(e), within the limit stated in [How Legal Holds Work](#how-legal-holds-work):

```csharp
var holdManager = serviceProvider.GetRequiredService<ILegalHoldManager>();

// Apply a hold
var hold = LegalHold.Create(
    entityId: "invoice-12345",
    reason: "Pending tax audit for fiscal year 2024",
    appliedByUserId: "legal-counsel@company.com");

var applyResult = await holdManager.ApplyHoldAsync("invoice-12345", hold);

// Check hold status
var isHeld = await holdManager.IsUnderHoldAsync("invoice-12345");

// Get all active holds across the system
var activeHolds = await holdManager.GetActiveHoldsAsync();

// Release when litigation concludes
var releaseResult = await holdManager.ReleaseHoldAsync(hold.Id, "legal-counsel@company.com");
```

### How Legal Holds Work

When a hold is **applied**:

1. The `LegalHold` record is persisted via `ILegalHoldStore`
2. Matching `RetentionRecord` entries are updated to `UnderLegalHold` status
3. An audit entry is recorded via `IRetentionAuditStore`
4. A `LegalHoldAppliedNotification` is published

When a hold is **released**:

1. The `LegalHold` record is updated with release metadata
2. Matching records revert to `Expired` (if past expiration) or `Active` (if still within period)
3. An audit entry is recorded
4. A `LegalHoldReleasedNotification` is published

Multiple holds can exist for the same entity. The status remains `UnderLegalHold` until all holds are released.

The enforcement cycle checks for an active hold on the entity before erasing, and does not erase when it finds one or cannot determine whether one exists. A hold placed after the last check, while an erasure of that entity is already under way, is not guaranteed to stop it; [#5773](https://github.com/dlrivada/Encina/issues/5773) tracks that guarantee.

`ILegalHoldService.LiftHoldAsync` never reports a release it did not complete (#1161):

- If whether another hold still applies cannot be determined, no record is released (fail closed): the call returns `retention.hold_release_incomplete` and logs EventId 8589.
- If some records cannot be released, the others still are; the call returns `retention.hold_release_incomplete` whose details list the failed record ids under `failedRecordIds`, and each failure is logged at EventId 8588.
- Calling `LiftHoldAsync` again for the same hold does not lift it twice: it retries the release of the records still held (EventId 8590, which logs the hold id, the entity id and the id of the user who retried) and returns `Right` once all of them are released. Lifting is idempotent: a hold that is already lifted is not an error.
- A record that an earlier call already released counts as released, even when a stale read model still lists it as held: `IRetentionRecordService.ReleaseRecordAsync` checks the event-sourced record and returns `Right` without writing when it is no longer under hold (EventId 8593). Every `RetentionRecordReleased` event carries the id of the hold being lifted.
- `releasedByUserId` is required on every call, retries included: an empty value returns `retention.invalid_parameter` and nothing is lifted or released.

A record that is not released stays `UnderLegalHold`, so the enforcement cycle does not select it for erasure.

---

## Enforcement Service

The `RetentionEnforcementService` is a `BackgroundService` that runs periodic enforcement cycles using `PeriodicTimer`:

```text
Service Start → First cycle immediately → Wait for timer tick → Next cycle → ...
```

Each enforcement cycle:

1. Queries `IRetentionRecordService.GetExpiredRecordsAsync`: `Active` records past their expiry, plus `Expired` records left over by an earlier cycle whose erasure or deletion failed
2. For each record, checks `ILegalHoldService.HasActiveHoldsAsync`. A held entity is marked `UnderLegalHold` and not erased. If the hold status cannot be determined, the record is skipped, logged and counted as failed (fail closed) and retried on the next cycle
3. Otherwise moves the record `Active → Expired`, re-checks `HasActiveHoldsAsync` right before erasing (a hold found now marks the record `UnderLegalHold` and nothing is erased; a failed lookup fails closed; for a hold placed later, see [How Legal Holds Work](#how-legal-holds-work)), asks `IRetentionDataEraser` to erase the record's data category for the record's entity (and nothing else: the entity's other categories keep their own periods) and, only after a successful erasure, moves it `Expired → Deleted`. Any failed step is logged and counted in `retention.records.failed.total`, never as a deletion; the record stays `Expired` and the next cycle retries it. An exception inside one record's processing, including a cancellation that does not come from the service's own stopping token (for example an HTTP timeout during erasure), fails that record only and the cycle continues. `Deleted` records are never selected again, so the same data is not erased twice. If no `IRetentionDataEraser` is registered, nothing is erased and no record reaches `Deleted`: the record stays `Expired`, is counted as failed and a warning (EventId 8519) is logged once per cycle. Before erasing, the cycle also checks the entity's other records of the same data category, tenant and module: while one of them is still retained, erasure is deferred (see [Several records in the same category](#several-records-in-the-same-category))
4. Checks for data expiring within the `AlertBeforeExpirationDays` window and publishes `DataExpiringNotification`, using the injected `TimeProvider` for the current time

### Manual Enforcement

If `EnableAutomaticEnforcement` is `false`, trigger enforcement manually:

```csharp
var enforcer = serviceProvider.GetRequiredService<IRetentionEnforcer>();

var result = await enforcer.EnforceRetentionAsync(cancellationToken);

result.Match(
    Right: deletion => Console.WriteLine(
        $"Enforcement complete: {deletion.RecordsDeleted} deleted, " +
        $"{deletion.RecordsUnderHold} held, {deletion.RecordsFailed} failed"),
    Left: error => Console.WriteLine($"Enforcement failed: {error.Message}"));
```

### Querying Expiring Data

```csharp
var expiring = await enforcer.GetExpiringDataAsync(TimeSpan.FromDays(30));

expiring.Match(
    Right: data =>
    {
        foreach (var item in data)
        {
            Console.WriteLine($"{item.EntityId} expires in {item.DaysUntilExpiration} days");
        }
    },
    Left: error => Console.WriteLine($"Query failed: {error.Message}"));
```

---

## Audit Trail

Every retention action is recorded in an immutable audit trail for compliance evidence:

```csharp
var auditStore = serviceProvider.GetRequiredService<IRetentionAuditStore>();

// Record an audit entry
var entry = RetentionAuditEntry.Create(
    action: "DataDeleted",
    entityId: "order-12345",
    dataCategory: "financial-records",
    detail: "Retention period expired (7 years), auto-deleted by enforcement service",
    performedByUserId: "system");

await auditStore.RecordAsync(entry);

// Retrieve the audit trail for an entity
var trail = await auditStore.GetByEntityIdAsync("order-12345");
```

Typical audit actions: `PolicyCreated`, `RecordTracked`, `EnforcementExecuted`, `RecordDeleted`, `LegalHoldApplied`, `LegalHoldReleased`, `ExpirationAlertSent`.

---

## Domain Notifications

The retention module publishes domain notifications via `INotification` at key lifecycle points:

| Notification | Trigger | Properties |
|-------------|---------|------------|
| `DataExpiringNotification` | Data approaching expiration (within alert window) | EntityId, DataCategory, ExpiresAtUtc, DaysUntilExpiration, OccurredAtUtc |
| `DataDeletedNotification` | Data deleted by enforcement (Art. 5(1)(e)) | EntityId, DataCategory, DeletedAtUtc, PolicyId |
| `LegalHoldAppliedNotification` | Legal hold applied (Art. 17(3)(e)) | HoldId, EntityId, Reason, AppliedAtUtc |
| `LegalHoldReleasedNotification` | Legal hold released | HoldId, EntityId, ReleasedAtUtc |
| `RetentionEnforcementCompletedNotification` | Enforcement cycle completed | Result (DeletionResult), OccurredAtUtc |

Subscribe to notifications using standard Encina notification handlers:

```csharp
public sealed class ExpiringDataNotificationHandler
    : INotificationHandler<DataExpiringNotification>
{
    public Task Handle(DataExpiringNotification notification, CancellationToken cancellationToken)
    {
        // Send alert to data controller, update compliance dashboard, etc.
        return Task.CompletedTask;
    }
}
```

Notifications can be disabled via `options.PublishNotifications = false`.

---

## Configuration Options

```csharp
services.AddEncinaRetention(options =>
{
    // Default period for a category without a policy (not used under multi-tenancy)
    options.DefaultRetentionPeriod = TimeSpan.FromDays(365);

    // Days before expiration to publish DataExpiringNotification
    options.AlertBeforeExpirationDays = 30;

    // Publish domain notifications at lifecycle events
    options.PublishNotifications = true;

    // Record audit trail entries (Article 5(2) accountability)
    options.TrackAuditTrail = true;

    // Enable background enforcement service
    options.EnableAutomaticEnforcement = true;

    // How often enforcement runs
    options.EnforcementInterval = TimeSpan.FromMinutes(60);

    // Pipeline behavior enforcement mode
    options.EnforcementMode = RetentionEnforcementMode.Warn;

    // Auto-scan assemblies for [RetentionPeriod] attributes at startup
    options.AutoRegisterFromAttributes = true;
    options.AssembliesToScan.Add(typeof(Program).Assembly);

    // Register health check
    options.AddHealthCheck = true;

    // Configure policies via fluent API
    options.AddPolicy("user-profiles", p =>
        p.RetainForDays(365).WithAutoDelete().WithReason("Storage limitation"));
});
```

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| `DefaultRetentionPeriod` | `TimeSpan?` | `null` | Fallback retention period when no category-specific policy exists; applies only when [multi-tenancy](#multi-tenancy) is not in use |
| `RequireTenantContext` | `bool?` | `null` | `null` requires a tenant when multi-tenancy is registered; `true` scopes by tenant and requires one; `false` accepts requests without one |
| `AlertBeforeExpirationDays` | `int` | `30` | Days before expiration to publish `DataExpiringNotification` |
| `PublishNotifications` | `bool` | `true` | Publish domain notifications at lifecycle events |
| `TrackAuditTrail` | `bool` | `true` | Record audit trail entries for accountability (Article 5(2)) |
| `AddHealthCheck` | `bool` | `false` | Register health check with `IHealthChecksBuilder` |
| `EnableAutomaticEnforcement` | `bool` | `true` | Enable background enforcement service |
| `EnforcementInterval` | `TimeSpan` | `60 min` | How often enforcement runs |
| `EnforcementMode` | `RetentionEnforcementMode` | `Warn` | Pipeline behavior enforcement mode (Block / Warn / Disabled) |
| `AutoRegisterFromAttributes` | `bool` | `true` | Scan assemblies for `[RetentionPeriod]` attributes at startup |
| `AssembliesToScan` | `List<Assembly>` | `[]` | Assemblies to scan for attribute-based policy discovery |

---

## Enforcement Modes

| Mode | Pipeline Behavior | Use Case |
|------|-------------------|----------|
| `Block` | Returns error if retention record creation fails | Production (GDPR Article 5(1)(e) compliant) |
| `Warn` | Logs warning, allows response through | Migration/testing phase |
| `Disabled` | Skips all retention tracking entirely (no-op) | Development environments |

In `Block` and `Warn`, a tracked request without a required tenant is refused (see [Multi-Tenancy](#multi-tenancy)).

---

## Database Providers

The in-memory stores (`InMemoryRetentionRecordStore`, `InMemoryRetentionPolicyStore`, `InMemoryLegalHoldStore`, `InMemoryRetentionAuditStore`) are suitable for development and testing. For production, use a database-backed provider:

| Provider Category | Providers | Registration |
|-------------------|-----------|-------------|
| ADO.NET | SQL Server, PostgreSQL, MySQL | `config.UseRetention = true` in `AddEncinaADO()` |
| Dapper | SQL Server, PostgreSQL, MySQL | `config.UseRetention = true` in `AddEncinaDapper()` |
| EF Core | SQL Server, PostgreSQL, MySQL | `config.UseRetention = true` in `AddEncinaEntityFrameworkCore()` |
| MongoDB | MongoDB | `config.UseRetention = true` in `AddEncinaMongoDB()` |

Each provider registers `IRetentionRecordStore`, `IRetentionPolicyStore`, `ILegalHoldStore`, and `IRetentionAuditStore` backed by the corresponding database.

All 13 database provider implementations are planned. The in-memory stores are the default fallback when no database provider is registered.

---

## Observability

### OpenTelemetry Tracing

The module creates activities with the `Encina.Compliance.Retention` ActivitySource:

| Activity | Tags |
|----------|------|
| `Retention.Pipeline` | `retention.request_type`, `retention.response_type`, `retention.outcome` |
| `Retention.Enforcement` | `retention.outcome`, `retention.records_processed` |
| `Retention.Deletion` | `retention.entity_id`, `retention.data_category`, `retention.outcome` |
| `Retention.LegalHold` | `retention.hold_id`, `retention.entity_id`, `retention.outcome` |
| `Retention.PolicyResolution` | `retention.data_category`, `retention.outcome` |
| `Retention.Audit` | `retention.action`, `retention.outcome` |

### Metrics

| Metric | Type | Description |
|--------|------|-------------|
| `retention.pipeline.executions.total` | Counter | Total pipeline executions (tagged by `retention.outcome`) |
| `retention.enforcement.cycles.total` | Counter | Total enforcement cycles (tagged by `retention.outcome`) |
| `retention.records.created.total` | Counter | Total retention records created (tagged by `retention.data_category`) |
| `retention.records.deleted.total` | Counter | Total records deleted during enforcement (tagged by `retention.outcome`) |
| `retention.records.held.total` | Counter | Total records skipped due to legal hold |
| `retention.records.failed.total` | Counter | Total deletion failures (tagged by `retention.failure_reason`) |
| `retention.records.deferred.total` | Counter | Expired records whose erasure was deferred because another record of the same entity and category is still retained |
| `retention.legal_holds.applied.total` | Counter | Total legal holds applied |
| `retention.legal_holds.released.total` | Counter | Total legal holds released |
| `retention.policies.resolved.total` | Counter | Total policy resolutions (tagged by `retention.outcome`) |
| `retention.audit.entries.total` | Counter | Total audit entries recorded (tagged by `retention.action`) |
| `retention.enforcement.duration` | Histogram | Duration of enforcement cycle (ms) |
| `retention.pipeline.duration` | Histogram | Duration of pipeline execution (ms) |
| `retention.deletion.duration` | Histogram | Duration of individual record deletion (ms) |

### Structured Logging

Log events using `[LoggerMessage]` source generator for zero-allocation structured logging. Event IDs are allocated in the 8500-8599 range (`EventIdRanges.ComplianceRetention`):

| EventId Range | Category | Key Events |
|---------------|----------|------------|
| 8500-8509 | Pipeline behavior | Pipeline skipped, started, completed, entity ID not found, record creation blocked/warned, pipeline error |
| 8510-8519 | Enforcement service | Service started/disabled, cycle completed/failed/cancelled, expiring data found, data eraser missing |
| 8520-8529 | Auto-registration | Registration completed/skipped, policy discovered, policy already exists, registration failed |
| 8530 | Health check | Health check completed |
| 8538 | Pipeline behavior | Request refused: tenant required |
| 8540-8549 | Legal hold management | Hold applied/released/already active/not found, hold status cascaded, deletion skipped |
| 8550-8555 | Retention policy | Period resolved (from policy/default), no policy for category, expiration checked, record not found, record status recalculated |
| 8556 | Startup seeding | Seeding skipped because a tenant is required |
| 8557-8558 | Erasure | Data erasure failed |
| 8560-8565 | Audit trail | Entry recorded/failed, notification failed, enforcement cancelled, expiring data found/check failed |
| 8566 | Policy service | Policy could not be loaded (owner unknown) |
| 8568-8569 | Legal hold and enforcement | Releasing legal hold, scheduled cycle found no expired records |
| 8570-8585 | Event-sourced services | Service error, cache hit/invalidated, hold placed/lifted, cross-aggregate cascade |
| 8586-8587 | Enforcement lifecycle | Legal hold check failed (fail closed), record state transition failed |
| 8588-8590 | Legal hold release | Record release failed, other-holds check failed (fail closed), release retried on an already lifted hold |
| 8591-8593 | Sibling records | Erasure deferred by a retained record of the same category, sibling lookup failed (fail closed), record already released |
| 8594 | Legal hold placement | Record could not be placed under a new legal hold |
| 8595 | Enforcement service | Enforcement cycle failed (error code) |
| 8596 | Startup seeding | Seeding lookup or creation failed (error code) |
| 8597 | Tenancy | Tenant context missing |
| 8598 | Tenancy | Tenant mismatch |
| 8599 | Tenancy | Tenant enforcement opt-out |

---

## Health Check

Opt-in via `options.AddHealthCheck = true`:

```csharp
services.AddEncinaRetention(options =>
{
    options.AddHealthCheck = true;
});
```

The health check (`encina-retention`) verifies:

- `RetentionOptions` are configured (Unhealthy if missing)
- `IRetentionRecordService` is resolvable from DI (Unhealthy if missing)
- `IRetentionPolicyService` is resolvable from DI (Unhealthy if missing)
- `ILegalHoldService` is resolvable (Degraded if missing)
- An `IRetentionDataEraser` is registered when `EnableAutomaticEnforcement` is `true` (Degraded if missing: expired records would stay `Expired` and never be erased, and EventId 8519 is logged every cycle)

Tags: `encina`, `gdpr`, `retention`, `compliance`, `ready`.

Health check data includes `enforcementMode`, `enableAutomaticEnforcement`, `enforcementInterval`, the concrete type names of the resolved services and, when automatic enforcement is on, `dataEraserRegistered` (plus `dataEraserType` when one is registered).

---

## Error Handling

All operations return `Either<EncinaError, T>`:

```csharp
var enforcer = serviceProvider.GetRequiredService<IRetentionEnforcer>();

var result = await enforcer.EnforceRetentionAsync(cancellationToken);

result.Match(
    Right: deletion =>
    {
        logger.LogInformation("Deleted {Count} records", deletion.RecordsDeleted);
    },
    Left: error =>
    {
        logger.LogError("Enforcement failed: {ErrorCode}", error.GetCode().IfNone("encina.unknown"));
    }
);
```

### Error Codes

| Code | Description |
|------|-------------|
| `retention.policy_not_found` | Retention policy ID does not exist |
| `retention.policy_already_exists` | A policy already exists for the given data category |
| `retention.record_not_found` | Retention record ID does not exist |
| `retention.record_already_exists` | Retention record ID already exists (duplicate) |
| `retention.hold_not_found` | Legal hold ID does not exist |
| `retention.hold_already_active` | An active legal hold already exists for the entity |
| `retention.hold_release_incomplete` | The hold was lifted but some of the entity's records are still under legal hold; details list `failedRecordIds`; lift the hold again to retry |
| `retention.enforcement_failed` | Retention enforcement cycle failed |
| `retention.deletion_failed` | Data deletion failed during enforcement |
| `retention.store_error` | Store persistence operation failed |
| `retention.invalid_parameter` | Invalid parameter provided to a retention operation |
| `retention.no_policy_for_category` | No retention policy defined for the data category |
| `retention.pipeline_record_creation_failed` | Pipeline behavior failed to create a retention record |
| `retention.pipeline_entity_id_not_found` | Could not resolve entity ID from response type |
| `retention.tenant_mismatch` | The tenant passed by the caller does not match the tenant of the request |
| `retention.service_error` | A service operation failed; also a policy load failure whose owner is unknown |
| `tenancy.tenant_required` | A tenant is required and the request has none (`Encina.Tenancy` error) |

---

## Erasing Expired Data

Each retention record carries an entity and a data category, so one entity can be tracked by several records with different periods: a patient's contact data kept for one year and the clinical record kept for five, for example. When one record expires, only the data of that record's category may be erased.

The `RetentionEnforcementService` therefore erases through `IRetentionDataEraser`, a port the application implements. For an expired record that is not under a legal hold, and whose category is not still retained by another record (next section), it calls `EraseAsync` with a `RetentionErasureTarget` (record id, entity id, data category, expiry, tenant id, module id), and marks the record `Deleted` only after `Right`:

```csharp
public sealed class PatientDataEraser(AppDbContext db) : IRetentionDataEraser
{
    public async ValueTask<Either<EncinaError, Unit>> EraseAsync(
        RetentionErasureTarget target, CancellationToken cancellationToken = default)
    {
        // Multi-tenant application: the enforcement service has no ambient tenant,
        // so every statement is scoped to target.TenantId, or the call refuses.
        if (string.IsNullOrEmpty(target.TenantId))
        {
            return EncinaError.New($"Retention record '{target.RecordId}' has no tenant; refusing to erase.");
        }

        switch (target.DataCategory)
        {
            case "patient-contact":
                await db.PatientContacts.IgnoreQueryFilters()
                    .Where(c => c.TenantId == target.TenantId && c.PatientId == target.EntityId)
                    .ExecuteDeleteAsync(cancellationToken);
                return Unit.Default;
            case "clinical-record":
                await db.ClinicalNotes.IgnoreQueryFilters()
                    .Where(n => n.TenantId == target.TenantId && n.PatientId == target.EntityId)
                    .ExecuteDeleteAsync(cancellationToken);
                return Unit.Default;
            default:
                return EncinaError.New($"No eraser for retention category '{target.DataCategory}'.");
        }
    }
}

services.AddScoped<IRetentionDataEraser, PatientDataEraser>();
services.AddEncinaRetention(options => options.EnableAutomaticEnforcement = true);
```

The eraser must erase only the target's category for the target's entity, return `Left` when any of that data could not be erased (the record stays `Expired` and the next cycle retries it) and be idempotent, because a retry can ask again for data that an earlier call already erased.

The eraser must also scope the erasure by `target.TenantId` (and by `target.ModuleId` when modules are isolated). The enforcement service runs in a background scope with no ambient tenant, so tenant query filters and `ITenantContext` do not apply on their own, and entity ids are only unique within a tenant. When the eraser cannot establish the target's tenant scope it must return `Left`, never `Right`: the record stays `Expired` and nothing is erased in the wrong tenant. Records tracked by `RetentionValidationPipelineBehavior` take their tenant from `IRequestContext.TenantId` and their module from the request's module name, so the target carries them.

### Several records in the same category

`TrackEntityAsync` creates a new record on every call, so one entity can have several records in the same category, for example one per clinical episode of the same patient. The eraser erases the category for the entity, so erasing when the first of them expires would destroy data that the others must still keep.

The enforcement cycle therefore looks at the entity's other records with the same data category, tenant and module (its siblings) before erasing:

- While any sibling is still retained (`Active` and not yet past its expiry, or `UnderLegalHold`), the expired record stays `Expired`, nothing is erased and no `DataDeleted` event is raised. The cycle logs EventId 8591 and counts the record in `retention.records.deferred.total` and in the `RecordsDeferred` field of the cycle summary (EventId 8512). If the siblings cannot be read, nothing is erased (fail closed, EventId 8592).
- When the last sibling expires, the category is erased once and every sibling whose period has elapsed is marked `Deleted` together with it, because the same call erased its data.

For a patient with episode 1 expiring in year 5 and episode 2 in year 8, nothing is erased in year 5 (episode 1 stays `Expired`), and in year 8 the clinical record is erased once and both records reach `Deleted`. Records of the same entity id in another tenant are not siblings and never hold the erasure back.

If no `IRetentionDataEraser` is registered, the enforcer never records a deletion it did not perform: expired records are moved to `Expired`, left there without erasure and counted as failed (`retention.records.failed.total`), and a warning is logged at EventId 8519 once per enforcement cycle. They are erased and marked `Deleted` on the first cycle after an eraser is registered.

### Relationship with DataSubjectRights

Earlier versions passed the record's entity id to `IDataErasureExecutor` from `Encina.Compliance.DataSubjectRights` as a data subject id, without a category. That executor erases by data subject and by `PersonalDataCategory`, so every category of the entity was erased as soon as any one record expired (#1160). A retention record identifies an entity, which is not necessarily a data subject, and a free-form retention category, which does not map one-to-one onto a `PersonalDataCategory`; the retention package no longer depends on DataSubjectRights. An `IRetentionDataEraser` can still delegate to `IDataErasureExecutor` when, in your application, the entity is the data subject and you own the mapping from retention categories to personal data categories. The decision is recorded in [ADR-031](../architecture/adr/031-retention-erasure-port.md).

---

## Best Practices

1. **Set `DataCategory` on `[RetentionPeriod]`** -- explicit categories enable proper policy resolution and reporting; without them, the type name is used as a fallback
2. **Use legal holds proactively before litigation** -- apply holds as soon as litigation is anticipated, not just after it begins, to ensure Article 17(3)(e) compliance
3. **Configure `AlertBeforeExpirationDays`** -- advance warning enables data controllers to review upcoming deletions and intervene if necessary
4. **Track the audit trail** -- keep `TrackAuditTrail = true` in production for accountability evidence during regulatory audits (Article 5(2))
5. **Start with `Warn` mode, switch to `Block` when ready** -- `Warn` mode lets you observe retention tracking without breaking existing workflows; switch to `Block` once all policies are defined
6. **Define explicit policies for every data category** -- avoid relying on `DefaultRetentionPeriod` in production; per Article 5(1)(e), controllers should establish explicit retention periods
7. **Register an `IRetentionDataEraser` for physical deletion** -- without it the enforcer cannot erase anything: expired records stay `Expired` and are counted as failed until an eraser is registered. Erase only the target's data category
8. **Monitor the health check** -- enable `AddHealthCheck = true` and configure alerts for degraded status to catch missing stores early
9. **Use `TimeProvider` for testable time-based logic** -- the pipeline behavior and enforcement service accept `TimeProvider` for deterministic testing

---

## Testing

### Unit Tests with In-Memory Stores

```csharp
var recordStore = new InMemoryRetentionRecordStore(
    TimeProvider.System,
    NullLogger<InMemoryRetentionRecordStore>.Instance);

// Create a retention record
var record = RetentionRecord.Create(
    entityId: "order-12345",
    dataCategory: "financial-records",
    createdAtUtc: DateTimeOffset.UtcNow,
    expiresAtUtc: DateTimeOffset.UtcNow.AddYears(7));

await recordStore.CreateAsync(record);

// Verify it exists
var result = await recordStore.GetByIdAsync(record.Id);
Assert.True(result.IsRight);
```

### Full Pipeline Test

```csharp
var services = new ServiceCollection();
services.AddEncina(c => c.RegisterServicesFromAssemblyContaining<CreateInvoiceCommand>());
services.AddEncinaRetention(o =>
    o.EnforcementMode = RetentionEnforcementMode.Block);

var provider = services.BuildServiceProvider();
using var scope = provider.CreateScope();

var encina = scope.ServiceProvider.GetRequiredService<IEncina>();
var result = await encina.Send(new CreateInvoiceCommand("INV-001", 1500.00m));

// Verify retention record was created
var recordStore = scope.ServiceProvider.GetRequiredService<IRetentionRecordStore>();
var records = await recordStore.GetByEntityIdAsync("INV-001");
Assert.True(records.IsRight);
```

### Legal Hold Test

```csharp
var holdManager = serviceProvider.GetRequiredService<ILegalHoldManager>();

// Apply a hold
var hold = LegalHold.Create("entity-001", "Litigation pending", "admin");
var applyResult = await holdManager.ApplyHoldAsync("entity-001", hold);
Assert.True(applyResult.IsRight);

// Verify entity is under hold
var isHeld = await holdManager.IsUnderHoldAsync("entity-001");
isHeld.Match(
    Right: held => Assert.True(held),
    Left: _ => Assert.Fail("Should not fail"));

// Release and verify
var releaseResult = await holdManager.ReleaseHoldAsync(hold.Id, "admin");
Assert.True(releaseResult.IsRight);
```

---

## FAQ

**Q: How does the pipeline behavior decide which responses to track?**
The `RetentionValidationPipelineBehavior` checks for `[RetentionPeriod]` attributes that set `Days` or `Years` on the response type (class level) or its properties. Attribute presence is cached statically per closed generic type, so there is zero reflection overhead after the first resolution.

**Q: How does the pipeline resolve the entity ID from the response?**
The behavior looks for a public readable property named `EntityId` (preferred) or `Id` (fallback) on the response type, using case-insensitive matching. If neither property exists, the behavior returns `PipelineEntityIdNotFound` error in Block mode or logs a warning in Warn mode.

**Q: What happens if no `[RetentionPeriod]` attribute with `Days` or `Years` is present on the response?**
The pipeline behavior skips all retention tracking with zero overhead. Attribute presence is resolved once per closed generic type via a `static readonly` field.

**Q: What is the difference between InMemory and database stores?**
The in-memory stores (`InMemoryRetentionRecordStore`, `InMemoryRetentionPolicyStore`, `InMemoryLegalHoldStore`, `InMemoryRetentionAuditStore`) use `ConcurrentDictionary` for storage. They are suitable for development and testing only. For production, register a database-backed provider that provides durable persistence and survives application restarts.

**Q: Can I register custom implementations before calling `AddEncinaRetention`?**
Yes. All service registrations use `TryAdd`, so existing registrations are preserved. Register your custom `IRetentionRecordStore`, `IRetentionEnforcer`, or `ILegalHoldManager` before calling `AddEncinaRetention()`.

**Q: What happens if the enforcement service encounters an error during a cycle?**
Individual enforcement cycle failures are logged but never crash the host. The service continues running and attempts enforcement again on the next cycle. This ensures that transient errors do not disrupt the entire retention system.

**Q: How does the enforcer handle records under legal hold?**
The `RetentionEnforcementService` checks `ILegalHoldService.HasActiveHoldsAsync` for each expired record before marking it expired and again right before erasing it. A record whose entity is found held by either check is not erased and its status is updated to `UnderLegalHold`; if the hold status cannot be determined, the record is skipped and counted as failed (fail closed). Held records are re-evaluated in subsequent enforcement cycles after the hold is released. For a hold placed while an erasure is under way, see [How Legal Holds Work](#how-legal-holds-work).

**Q: Can I use the retention module without the DSR module?**
Yes. The retention module does not depend on DataSubjectRights. Without a registered `IRetentionDataEraser` the enforcer does not erase data and never marks a record `Deleted`: expired records stay `Expired`, are counted as failed and a warning (EventId 8519) is logged once per enforcement cycle. Register an `IRetentionDataEraser` (see [Erasing Expired Data](#erasing-expired-data)) to complete the lifecycle.

**Q: How are retention policies auto-registered from attributes?**
When `AutoRegisterFromAttributes` is `true`, the `RetentionAutoRegistrationHostedService` scans the configured assemblies for types and properties decorated with `[RetentionPeriod]`. For each discovered `DataCategory` without an existing policy, a policy is created at startup. A category whose lookup or creation fails is not seeded: a warning with the error code is logged (EventId 8596; an unexpected exception is logged with EventId 8524 instead), and it is retried only at the next start. With multi-tenancy in use, nothing is created; with `RequireTenantContext = false`, tenantless policies are created instead (see [Startup seeding](#startup-seeding)).

**Q: How often does the enforcement service run?**
By default, every 60 minutes (`EnforcementInterval = TimeSpan.FromMinutes(60)`). The first cycle runs immediately at service startup, then subsequent cycles are triggered by `PeriodicTimer`. Shorter intervals increase enforcement responsiveness but may add database load.

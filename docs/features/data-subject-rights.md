---
title: "Data Subject Rights in Encina"
layout: default
parent: "Features"
---

# Data Subject Rights in Encina

This guide explains how to manage GDPR Data Subject Rights (Articles 15-22) declaratively at the CQRS pipeline level using the `Encina.Compliance.DataSubjectRights` package. Processing restriction enforcement operates independently of the transport layer, ensuring consistent Article 18 compliance across all entry points.

## Table of Contents

1. [Overview](#overview)
2. [The Problem](#the-problem)
3. [The Solution](#the-solution)
4. [Quick Start](#quick-start)
5. [PersonalData Attribute](#personaldata-attribute)
6. [RestrictProcessing Attribute](#restrictprocessing-attribute)
7. [DSR Request Lifecycle](#dsr-request-lifecycle)
8. [Data Access (Article 15)](#data-access-article-15)
9. [Data Erasure (Article 17)](#data-erasure-article-17)
10. [Data Portability (Article 20)](#data-portability-article-20)
11. [Processing Restriction (Article 18)](#processing-restriction-article-18)
12. [Audit Trail](#audit-trail)
13. [Domain Notifications](#domain-notifications)
14. [Configuration Options](#configuration-options)
15. [Enforcement Modes](#enforcement-modes)
16. [Multi-tenancy](#multi-tenancy)
17. [Database Providers](#database-providers)
18. [Observability](#observability)
19. [Health Check](#health-check)
20. [Error Handling](#error-handling)
21. [Best Practices](#best-practices)
22. [Testing](#testing)
23. [FAQ](#faq)

---

## Overview

Encina.Compliance.DataSubjectRights provides attribute-based personal data discovery and processing restriction enforcement at the CQRS pipeline level:

| Component | Description |
|-----------|-------------|
| **`[PersonalData]` Attribute** | Declarative personal data field marking on entity properties |
| **`[RestrictProcessing]` Attribute** | Declarative processing restriction check on request types |
| **`ProcessingRestrictionPipelineBehavior`** | Pipeline behavior that blocks/warns when a restricted subject is targeted |
| **`IDataSubjectRightsHandler`** | Central orchestrator for access, erasure, restriction, portability, and recording objections; rectification is the application's job |
| **`IDSRRequestStore`** | Full DSR request lifecycle management (create, track, complete, extend) |
| **`IDSRAuditStore`** | Immutable audit trail for all DSR actions |
| **`IPersonalDataLocator`** | Automatic personal data discovery across entities |
| **`IDataErasureExecutor`** | Field-level erasure with Article 17(3) exemption support |
| **`IDataPortabilityExporter`** | JSON/CSV/XML data export for Article 20 portability |
| **`DataSubjectRightsOptions`** | Configuration for enforcement mode, deadlines, auto-registration |

### Why Pipeline-Level DSR?

| Benefit | Description |
|---------|-------------|
| **Automatic enforcement** | Processing restrictions are checked whenever a request processes personal data |
| **Declarative** | Personal data metadata and restriction requirements live with the types, not scattered across controllers |
| **Transport-agnostic** | Same restriction enforcement for HTTP, message queue, gRPC, and serverless |
| **Auditable** | DSR requests are recorded with timestamps, actors, and compliance metadata (a refused rectification call stores nothing) |
| **Deadline-aware** | 30-day deadlines are tracked automatically with overdue monitoring |

---

## The Problem

GDPR Articles 15-22 grant data subjects rights over their personal data. Organizations receive Subject Access Requests (SARs), erasure requests ("right to be forgotten"), data portability requests, and processing restriction requests. Without a framework, applications typically struggle with:

- **Ad-hoc implementations** per team, leading to inconsistent handling of DSR requests
- **Missed deadlines** (30 days per GDPR Article 12(3)), with no systematic tracking or alerting
- **No audit trail** to demonstrate compliance with the accountability principle (Article 5(2))
- **Incomplete data discovery** when personal data is scattered across multiple entities and databases
- **Inconsistent restriction enforcement** where some code paths process restricted data while others block
- **No exemption handling** for Article 17(3) scenarios (legal retention, public health, legal claims)
- **Manual portability exports** requiring developers to build one-off scripts for each data subject request

---

## The Solution

Encina solves this with a unified DSR pipeline covering the full request lifecycle:

```text
DSR Request → [IDataSubjectRightsHandler] → Fulfillment
                       |
                       +-- Access (Art. 15): IPersonalDataLocator → data inventory
                       +-- Rectification (Art. 16): refused (your application changes its own data)
                       +-- Erasure (Art. 17): IDataErasureExecutor → exemption-aware erasure through your IDataErasureStrategy
                       +-- Restriction (Art. 18): IDSRRequestStore → active restriction flag
                       +-- Portability (Art. 20): IDataPortabilityExporter → JSON/CSV/XML
                       +-- Objection (Art. 21): persisted as a DSR request; your application decides

Request → [ProcessingRestrictionPipelineBehavior] → Handler
                       |
                       +-- No personal data attributes? → Skip (zero overhead)
                       +-- Disabled mode? → Skip
                       +-- Extract SubjectId via cached reflection
                       +-- Check IDSRRequestStore.HasActiveRestrictionAsync
                       |   +-- No restriction → Proceed to handler
                       |   +-- Restriction + Block mode → Return DSRErrors.RestrictionActive
                       |   +-- Restriction + Warn mode → Log warning, proceed
                       +-- Store error + Block mode → Deny with dsr.store_error
                       +-- Store error + Warn mode → Log by error code, proceed
```

---

## Quick Start

### 1. Install the Package

```bash
dotnet add package Encina.Compliance.DataSubjectRights
```

### 2. Mark Entity Properties with Personal Data Metadata

```csharp
public class Customer
{
    public Guid Id { get; set; }

    [PersonalData(Category = PersonalDataCategory.Identity)]
    public string FullName { get; set; } = string.Empty;

    [PersonalData(Category = PersonalDataCategory.Contact)]
    public string Email { get; set; } = string.Empty;

    [PersonalData(Category = PersonalDataCategory.Financial, LegalRetention = true,
        RetentionReason = "Tax records must be retained for 7 years per local law")]
    public string TaxId { get; set; } = string.Empty;
}
```

### 3. Register Services

```csharp
services.AddEncina(config =>
    config.RegisterServicesFromAssemblyContaining<Program>());

// Required for erasure: the default strategy erases nothing
services.AddScoped<IPersonalDataWriter, SqlPersonalDataWriter>(); // your own writer
services.AddScoped<IDataErasureStrategy, AnonymizationErasureStrategy>();

services.AddEncinaDataSubjectRights(options =>
{
    options.RestrictionEnforcementMode = DSREnforcementMode.Block;
    options.DefaultDeadlineDays = 30;
    options.AddHealthCheck = true;
    options.AssembliesToScan.Add(typeof(Program).Assembly);
});
```

`AnonymizationErasureStrategy` and `SqlPersonalDataWriter` are your own classes; see [Custom Erasure Strategies](#custom-erasure-strategies).

### 4. Submit a DSR Request

```csharp
var handler = serviceProvider.GetRequiredService<IDataSubjectRightsHandler>();

// Access request (Article 15)
var accessResult = await handler.HandleAccessAsync(
    new AccessRequest("subject-123", IncludeProcessingActivities: true));

accessResult.Match(
    Right: response => Console.WriteLine($"Found {response.Data.Count} data locations"),
    Left: error => Console.WriteLine($"Access failed: {error.GetCode().IfNone("encina.unknown")}"));
```

### 5. Decorate Requests for Restriction Enforcement

```csharp
[RestrictProcessing(SubjectIdProperty = nameof(CustomerId))]
public record UpdateCustomerProfileCommand(string CustomerId, string NewEmail) : ICommand;

// No attribute: pipeline skips restriction checks entirely
public record GetPublicCatalogQuery() : IQuery<CatalogDto>;
```

### 6. Execute Erasure or Export

```csharp
// Erasure (Article 17)
var erasureResult = await handler.HandleErasureAsync(
    new ErasureRequest("subject-123", ErasureReason.ConsentWithdrawn, Scope: null));

// Portability export (Article 20)
var exportResult = await handler.HandlePortabilityAsync(
    new PortabilityRequest("subject-123", ExportFormat.JSON, Categories: null));
```

---

## PersonalData Attribute

The `[PersonalData]` attribute marks entity properties as containing personal data subject to GDPR rights:

```csharp
public class Customer
{
    public Guid Id { get; set; }

    [PersonalData(Category = PersonalDataCategory.Identity)]
    public string FullName { get; set; } = string.Empty;

    [PersonalData(Category = PersonalDataCategory.Contact)]
    public string Email { get; set; } = string.Empty;

    [PersonalData(Category = PersonalDataCategory.Financial,
        LegalRetention = true,
        RetentionReason = "Tax records retained per Directive 2006/112/EC")]
    public string TaxId { get; set; } = string.Empty;

    [PersonalData(Category = PersonalDataCategory.Health,
        Erasable = true,
        Portable = false)]
    public string BloodType { get; set; } = string.Empty;
}
```

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| `Category` | `PersonalDataCategory` | `Other` | Classification for scoped operations (Identity, Contact, Financial, Health, etc.) |
| `Erasable` | `bool` | `true` | Whether the field can be erased under Article 17 |
| `Portable` | `bool` | `true` | Whether the field is included in portability exports (Article 20) |
| `LegalRetention` | `bool` | `false` | Whether legal retention prevents erasure (Article 17(3)) |
| `RetentionReason` | `string?` | `null` | Legal basis for retention (documented in erasure results) |

### Personal Data Categories

| Category | Description |
|----------|-------------|
| `Identity` | Name, date of birth, national ID, passport number |
| `Contact` | Email address, phone number, postal address |
| `Financial` | Bank account, payment information, salary, tax records |
| `Health` | Medical records, health conditions (Article 9 special category) |
| `Biometric` | Fingerprints, facial recognition (Article 9 when used for identification) |
| `Genetic` | DNA sequences, genetic test results (Article 9) |
| `Location` | GPS coordinates, travel history, geofencing data |
| `Online` | IP addresses, cookies, browsing history, device IDs (Recital 30) |
| `Employment` | Job title, employment history, performance reviews |
| `Education` | Academic records, qualifications, training history |
| `Other` | Data not fitting predefined categories |

---

## RestrictProcessing Attribute

The `[RestrictProcessing]` attribute declares that a request should be subject to processing restriction checks (Article 18):

```csharp
// With explicit subject ID property
[RestrictProcessing(SubjectIdProperty = nameof(CustomerId))]
public record UpdateCustomerProfileCommand(string CustomerId, string NewEmail) : ICommand;

// Using default subject ID extraction (via IDataSubjectIdExtractor)
[RestrictProcessing]
public record SendMarketingEmailCommand(string SubjectId) : ICommand;
```

| Property | Type | Required | Description |
|----------|------|----------|-------------|
| `SubjectIdProperty` | `string?` | No | Property name on the request containing the subject ID |

The pipeline behavior also detects `[ProcessesPersonalData]` and `[ProcessingActivity]` attributes from the GDPR module, triggering restriction checks when any personal data attribute is present.

The subject-id property can be a `string`, a `Guid`, an integer type, a strongly-typed id that implements `IFormattable`, or a wrapper (record struct, record class or struct) with a public `Value` property of one of those types. A `null`, `Guid.Empty` or empty value means the subject is missing; `0` is a valid id; any other type throws `InvalidOperationException` as a configuration error, and so does a `SubjectIdProperty` that names no public instance property of the request (the behavior never falls back to another property or to the caller in that case). When the subject of a `[RestrictProcessing]` request is missing, its restriction status is unknown, so the request fails closed with `dsr.subject_id_missing` in `Block` mode (a warning in `Warn` mode). Set `DataSubjectRightsOptions.FailClosedOnMissingSubjectId = false` to skip the check instead.

---

## DSR Request Lifecycle

Each DSR request progresses through a defined lifecycle tracked by `DSRRequestStatus`:

```text
Received → IdentityVerified → InProgress → Completed
                                         → Rejected
         → Extended (deadline extension)
         → Expired (deadline exceeded)
```

| Status | Description |
|--------|-------------|
| `Received` | Request received; 30-day clock starts (Article 12(3)) |
| `IdentityVerified` | Subject identity confirmed (Article 12(6)) |
| `InProgress` | Request actively being processed |
| `Completed` | Request fulfilled successfully |
| `Rejected` | Request refused with a reason code and an explanation (Article 12(4) and 12(5)); see [Refusing a Request](#refusing-a-request) |
| `Extended` | Deadline extended by up to 2 additional months (Article 12(3)) |
| `Expired` | Deadline passed without completion (potential compliance violation) |

### Rectification and Objection

These two handlers of the default `IDSRService` do less than their names suggest (both are breaking changes, pre-1.0):

| Method | What it does | What stays with your application |
| --- | --- | --- |
| `HandleRectificationAsync` (Art. 16) | Always returns `Left` with `dsr.rectification_not_configured`. It changes no data, stores no request and publishes no `DataRectifiedNotification`. The package has no rectification abstraction. | Rectify the data in your own store and notify recipients (Art. 19). |
| `HandleObjectionAsync` (Art. 21) | Persists a DSR request (right `Objection`, status `Received`, purpose and reason in the request details; "no reason stated" when none is given) under the ambient tenant. Returns `Left` if the store fails or a required tenant context is missing. | Accept or reject the objection, and stop or restrict processing. Persisting it enforces nothing. |

`HandleObjectionAsync` returns `Left` with `dsr.invalid_request` when the subject or the processing purpose is null, empty or whitespace, before anything is persisted; the rejection is logged as a failed DSR request with the error code only. The reason is optional because an objection to direct marketing needs no grounds (GDPR Art. 21(2-3)): a blank or missing reason is accepted and recorded as "no reason stated".

Do not also call `SubmitRequestAsync` for the same objection: it would create a second request. To get the request id, call `GetRequestsBySubjectAsync`.

Warning: the objection reason is stored in clear in the event, the read model and the cache. There is no erasure path for it today, so do not put personal data you cannot keep there.

```csharp
var objection = await dsrService.HandleObjectionAsync(
    new ObjectionRequest("subject-123", "profiling", "Grounds relating to my particular situation"));

// objection: Either<EncinaError, Unit>
```

### Refusing a Request

A refusal records a standardised reason code and the free-text explanation given to the data subject (Article 12(4)). The request moves to `Rejected` and the event stream keeps both values.

```csharp
var dsrService = serviceProvider.GetRequiredService<IDSRService>();

var denied = await dsrService.DenyRequestAsync(
    requestId,
    DSRRejectionReason.Excessive,
    "Fourth identical access request in two months; see the request history.");

// denied: Either<EncinaError, Unit>
```

The reason and the explanation are readable afterwards from `DSRRequestAggregate.RejectionReason` / `RejectionExplanation` and from the `DSRRequestReadModel` with the same property names.

#### Refusal reasons

`DSRRejectionReasonExtensions` exposes `LegalBasis` (the citation text) and `IsDraftLawGround` for each code.

| Code | Value | Article | Law | Option |
|------|-------|---------|-----|--------|
| `ManifestlyUnfounded` | 1 | GDPR Art. 12(5) | Current | None |
| `Excessive` | 2 | GDPR Art. 12(5) | Current | None |
| `IdentityNotVerifiable` | 3 | GDPR Art. 12(2) with Art. 11(2) | Current | None |
| `RestrictedByLaw` | 4 | GDPR Art. 23 | Current | None |
| `RightNotApplicable` | 5 | GDPR Art. 17(3), 20(1) or 21(1) | Current | None |
| `Other` | 99 | GDPR Art. 12(4) | Current | None |
| `AbusiveIntent` | 100 | Draft Art. 12(5), COM(2025) 837 | Draft law, not adopted | `EnableOmnibusArticle12RefusalGrounds` |

- `AbusiveIntent` is refused with the error code `dsr.rejection_reason_not_enabled` unless `DataSubjectRightsOptions.EnableOmnibusArticle12RefusalGrounds` is `true` (default `false`).
- Encina only records `Excessive`: the controller judges repetition from the subject's request history and bears the burden of demonstration (Article 12(5)).
- The per-category erasure refusal (#1188) reuses these codes, so a whole-request refusal and a per-category refusal share one vocabulary.

#### Observability of a refusal

A refusal increments the `dsr.requests.denied.total` counter (tags `dsr.right_type` and `dsr.rejection_reason`), runs inside a `DSR.AggregateCommand` activity tagged with the reason, and logs EventId 8311. A draft-law reason that is not enabled logs EventId 8312.

### Monitoring Deadlines

```csharp
// Get all overdue requests
var overdue = await dsrService.GetOverdueRequestsAsync();

// Get all pending (active) requests
var pending = await dsrService.GetPendingRequestsAsync();
```

---

## Data Access (Article 15)

The `IDataSubjectRightsHandler.HandleAccessAsync` method fulfills Subject Access Requests:

```csharp
var handler = serviceProvider.GetRequiredService<IDataSubjectRightsHandler>();

var result = await handler.HandleAccessAsync(
    new AccessRequest("subject-123", IncludeProcessingActivities: true));

result.Match(
    Right: response =>
    {
        foreach (var location in response.Data)
        {
            Console.WriteLine($"{location.EntityType.Name}.{location.FieldName}: {location.CurrentValue}");
        }
    },
    Left: error => Console.WriteLine($"Access request failed: {error.GetCode().IfNone("encina.unknown")}"));
```

The handler uses `IPersonalDataLocator` to discover all personal data fields decorated with `[PersonalData]` and returns their locations and current values. Each `PersonalDataLocation` also says whose data it is and which store holds it (see [what a locator must set](#what-a-locator-must-set)).

---

## Data Erasure (Article 17)

The erasure workflow respects legal retention requirements and Article 17(3) exemptions:

```csharp
// Full erasure of all erasable data
var result = await handler.HandleErasureAsync(
    new ErasureRequest("subject-123", ErasureReason.ConsentWithdrawn, Scope: null));

// Scoped erasure targeting specific categories
var result = await handler.HandleErasureAsync(
    new ErasureRequest("subject-123", ErasureReason.NoLongerNecessary,
        new ErasureScope
        {
            Reason = ErasureReason.NoLongerNecessary,
            Categories = [PersonalDataCategory.Contact, PersonalDataCategory.Identity]
        }));

result.Match(
    Right: r => Console.WriteLine(
        $"Erased: {r.FieldsErased}, Retained: {r.FieldsRetained}"),
    Left: error => Console.WriteLine($"Erasure failed: {error.GetCode().IfNone("encina.unknown")}"));
```

Erasure needs an `IDataErasureStrategy` of your own ([Custom Erasure Strategies](#custom-erasure-strategies)). The outcome of `IDSRService.HandleErasureAsync` depends on what the strategy could erase:

| Outcome | Result |
|---------|--------|
| The executor itself failed | `Left` with `dsr.erasure_failed`; no `DataErasedNotification` is published |
| At least one field could not be erased (`FieldsFailed > 0`) | `Left` with `dsr.erasure_incomplete`. If `FieldsErased > 0`, the Article 19 `DataErasedNotification` for the erased fields is published first. The error details carry the counts `fieldsErased`, `fieldsRetained` and `fieldsFailed`, and `retentionReasons` (one `Type.Field: reason` text per retained field), never a value or an identifier. `DefaultDSRService` records the request as failed (the `RequestsTotal` outcome, the request activity status and the `DSRRequestFailed` log with `dsr.erasure_incomplete`). The executor's own erasure span and its `Erasure completed` log line still use the "completed" wording and carry `FieldsFailed=N`, so read `FieldsFailed` or the `Left` code, not that line |
| Every field erased or retained | `Right`; fields retained with a reason are a reasoned refusal, not a failure |

### What a Locator Must Set

Every `IPersonalDataLocator` sets two required properties on each `PersonalDataLocation`:

| Property | Value |
|----------|-------|
| `SubjectId` | The subject identifier the locator reads from the stored record, in its canonical string form; never copy it from the `subjectId` parameter. The executor compares it ordinally with the requested subject. It is personal data: never log it |
| `Origin` | `PersonalDataOrigin.EventStore` for the Marten event store, `PersonalDataOrigin.ApplicationStore` for your own tables or collections. Use `EventStore` only for `[CryptoShredded]` fields. With `Encina.Marten.GDPR`, an `EventStore` location whose `EntityType` neither declares a `[CryptoShredded]` property nor reaches one through its properties and their declared types, including `[JsonDerivedType]`, is refused with `dsr.location_not_crypto_shredded`: no key is destroyed, the location is not rerouted to your application strategy, and it counts in `FieldsFailed`. A type that mixes encrypted and plain fields still passes this check. Only owners reachable through declared types count: an owner behind an `object` member or an undeclared derived type is refused. The Marten locator does not locate data it reads back as an untyped value or as the base type. A `[CryptoShredded]` owner reached only through a `[JsonInclude]` field, a resolver modifier or a private `[JsonInclude]` base property is refused today and counted as failed ([#5747](https://github.com/dlrivada/Encina/issues/5747)). |

On erasure, `DefaultDataErasureExecutor` refuses a location whose `SubjectId` is not ordinal-equal to the requested subject (`dsr.location_subject_mismatch`) or whose `Origin` is not a defined value (`dsr.location_origin_unknown`). A refused field is neither erased nor listed as retained: it counts in `FieldsFailed`. Access and portability do not apply this check. With `Encina.Marten.GDPR`, `Origin` also decides how a field is erased ([ADR-034](../architecture/adr/034-crypto-shredding-through-the-stj-contract.md)).

### Erasure Reasons (Article 17(1))

| Reason | Article | Description |
|--------|---------|-------------|
| `NoLongerNecessary` | 17(1)(a) | Data no longer needed for original purpose |
| `ConsentWithdrawn` | 17(1)(b) | Consent withdrawn, no other legal basis |
| `ObjectionToProcessing` | 17(1)(c) | Subject objects under Article 21 |
| `UnlawfulProcessing` | 17(1)(d) | Data processed unlawfully |
| `LegalObligation` | 17(1)(e) | Legal obligation requires erasure |
| `ChildData` | 17(1)(f) | Data collected from a child (Article 8(1)) |

### Erasure Exemptions (Article 17(3))

| Exemption | Article | Description |
|-----------|---------|-------------|
| `FreedomOfExpression` | 17(3)(a) | Freedom of expression and information |
| `LegalObligation` | 17(3)(b) | Compliance with legal obligation or public task |
| `PublicHealth` | 17(3)(c) | Public health reasons (Article 9(2)(h)(i)) |
| `Archiving` | 17(3)(d) | Archiving, scientific research, statistics (Article 89(1)) |
| `LegalClaims` | 17(3)(e) | Establishment, exercise, or defence of legal claims |

### Custom Erasure Strategies

You must register your own `IDataErasureStrategy`. The default registration, `HardDeleteErasureStrategy`, fails closed despite its name: it erases nothing and returns `dsr.erasure_strategy_not_configured` for every field, which the executor counts in `FieldsFailed`. A `PersonalDataLocation` does not say how to write to your data store, so only your application can persist the erasure.

Return `Unit` only after the change is persisted:

```csharp
// Your own data access: it persists the new value
public interface IPersonalDataWriter
{
    ValueTask<Either<EncinaError, Unit>> OverwriteAsync(
        Type entityType, string entityId, string fieldName, string? value,
        CancellationToken cancellationToken);
}

public class AnonymizationErasureStrategy(IPersonalDataWriter writer) : IDataErasureStrategy
{
    public ValueTask<Either<EncinaError, Unit>> EraseFieldAsync(
        PersonalDataLocation location, CancellationToken cancellationToken)
    {
        var anonymized = location.FieldName switch
        {
            "Email" => "anonymized@example.com",
            "FullName" => "REDACTED",
            _ => null
        };

        return writer.OverwriteAsync(
            location.EntityType, location.EntityId, location.FieldName,
            anonymized, cancellationToken);
    }
}

// Register your writer and your strategy (TryAdd keeps your registration)
services.AddScoped<IPersonalDataWriter, SqlPersonalDataWriter>();
services.AddScoped<IDataErasureStrategy, AnonymizationErasureStrategy>();
services.AddEncinaDataSubjectRights();
```

With `Encina.Marten.GDPR`, data found in Marten event streams is crypto-shredded without a strategy of yours; you need one only for other data. Register it before `AddEncinaMartenGdpr`; see [DSR Integration](crypto-shredding.md#dsr-integration).

---

## Data Portability (Article 20)

The portability exporter generates structured, machine-readable exports in JSON, CSV, or XML:

```csharp
// Export all portable data as JSON
var result = await handler.HandlePortabilityAsync(
    new PortabilityRequest("subject-123", ExportFormat.JSON, Categories: null));

// Export specific categories as CSV
var result = await handler.HandlePortabilityAsync(
    new PortabilityRequest("subject-123", ExportFormat.CSV,
        Categories: [PersonalDataCategory.Contact, PersonalDataCategory.Identity]));

result.Match(
    Right: response =>
    {
        var exported = response.ExportedData;
        File.WriteAllBytes(exported.FileName, exported.Content);
        Console.WriteLine($"Exported {exported.FieldCount} fields as {exported.ContentType}");
    },
    Left: error => Console.WriteLine($"Export failed: {error.GetCode().IfNone("encina.unknown")}"));
```

### Supported Export Formats

| Format | Content Type | Description |
|--------|-------------|-------------|
| `JSON` | `application/json` | Structured, widely supported, machine-readable |
| `CSV` | `text/csv` | Tabular format, RFC 4180 compliant |
| `XML` | `application/xml` | Structured with schema support |

Only fields marked with `Portable = true` in the `[PersonalData]` attribute are included in portability exports.

---

## Processing Restriction (Article 18)

The `ProcessingRestrictionPipelineBehavior` checks whether the target data subject has an active restriction before allowing requests to proceed:

```csharp
// This command is blocked when subject-123 has an active restriction
[RestrictProcessing(SubjectIdProperty = nameof(CustomerId))]
public record UpdateCustomerProfileCommand(string CustomerId, string NewEmail) : ICommand;

var encina = serviceProvider.GetRequiredService<IEncina>();
var result = await encina.Send(new UpdateCustomerProfileCommand("subject-123", "new@email.com"));

result.Match(
    Right: _ => Console.WriteLine("Profile updated"),
    Left: error => Console.WriteLine($"Blocked: {error.GetCode().IfNone("encina.unknown")}")  // "dsr.restriction_active"
);
```

### How Restriction Checking Works

1. The behavior checks for `[RestrictProcessing]`, `[ProcessesPersonalData]`, or `[ProcessingActivity]` attributes on the request type (cached per generic type, resolved once)
2. If no personal data attribute is present, the check is skipped with zero overhead
3. The subject ID is extracted via `SubjectIdProperty` reflection or `IDataSubjectIdExtractor` fallback
4. `IDSRRequestStore.HasActiveRestrictionAsync` is called to check for active restriction requests
5. Based on the enforcement mode, the request is blocked, warned, or allowed
6. If the lookup itself fails (a `Left`, an exception), the restriction status is unknown and the mode decides the outcome; see [Enforcement Modes](#enforcement-modes). A cancellation requested by the caller is not a failure and propagates

### Applying a Restriction

```csharp
// Submit a restriction request through the handler
var result = await handler.HandleRestrictionAsync(
    new RestrictionRequest("subject-123", "Accuracy of data contested"));
```

---

## Audit Trail

Stored DSR actions form an immutable audit trail for compliance evidence (a refused rectification call stores nothing):

```csharp
var auditStore = serviceProvider.GetRequiredService<IDSRAuditStore>();

// Record an audit entry
var entry = new DSRAuditEntry
{
    Id = Guid.NewGuid().ToString(),
    DSRRequestId = "req-001",
    Action = "ErasureExecuted",
    Detail = "Erased 12 fields across 3 entities",
    PerformedByUserId = "admin-456",
    OccurredAtUtc = DateTimeOffset.UtcNow
};

await auditStore.RecordAsync(entry);

// Retrieve the audit trail for a request
var trail = await auditStore.GetAuditTrailAsync("req-001");
```

Typical audit actions: `RequestReceived`, `IdentityVerified`, `ErasureExecuted`, `ThirdPartyNotified`, `RequestCompleted`, `RequestRejected`, `DeadlineExtended`.

---

## Domain Notifications

The DSR module publishes domain notifications via `INotification` at key lifecycle points:

| Notification | Trigger | Properties |
|-------------|---------|------------|
| `DataErasedNotification` | At least one field erased (Art. 17) | SubjectId, AffectedFields, DSRRequestId, OccurredAtUtc |
| `DataRectifiedNotification` | Not published by `DefaultDSRService`, which rectifies nothing (Art. 16) | SubjectId, FieldName, DSRRequestId, OccurredAtUtc |
| `ProcessingRestrictedNotification` | Restriction applied (Art. 18) | SubjectId, DSRRequestId, OccurredAtUtc |
| `RestrictionLiftedNotification` | Restriction lifted (Art. 18(3)) | SubjectId, DSRRequestId, OccurredAtUtc |

Subscribe to notifications using standard Encina notification handlers:

```csharp
public sealed class ErasureNotificationHandler : INotificationHandler<DataErasedNotification>
{
    public Task Handle(DataErasedNotification notification, CancellationToken cancellationToken)
    {
        // Propagate erasure to downstream systems and third-party processors (Article 19)
        return Task.CompletedTask;
    }
}
```

Notifications can be disabled via `options.PublishNotifications = false`.

---

## Configuration Options

```csharp
services.AddEncinaDataSubjectRights(options =>
{
    // Processing restriction enforcement mode
    options.RestrictionEnforcementMode = DSREnforcementMode.Block;

    // Default deadline for DSR requests (Article 12(3): 30 days)
    options.DefaultDeadlineDays = 30;

    // Maximum extension for complex requests (Article 12(3): 2 months)
    options.MaxExtensionDays = 60;

    // Track immutable audit trail (Article 5(2) accountability)
    options.TrackAuditTrail = true;

    // Publish domain notifications at lifecycle events
    options.PublishNotifications = true;

    // Auto-scan assemblies for [PersonalData] attributes at startup
    options.AutoRegisterFromAttributes = true;
    options.AssembliesToScan.Add(typeof(Program).Assembly);

    // Register health check
    options.AddHealthCheck = true;

    // Default erasable and portable categories
    options.DefaultErasableCategories.Add(PersonalDataCategory.Contact);
    options.DefaultErasableCategories.Add(PersonalDataCategory.Identity);
    options.DefaultPortableCategories.Add(PersonalDataCategory.Contact);
    options.DefaultPortableCategories.Add(PersonalDataCategory.Identity);
});
```

---

## Enforcement Modes

| Mode | Active Restriction | Lookup fails (store error or exception) | Use Case |
|------|-------------------|------------------------------------------|----------|
| `Block` | Returns `DSRErrors.RestrictionActive` error | Denies with `dsr.store_error` (`DSRErrors.StoreErrorCode`); a `dsr.tenant_required` result keeps that code | Production (GDPR Article 18 compliant) |
| `Warn` | Logs warning at `Warning` level, proceeds | Logs the error code only (an exception through `ForLogging()`: type and stack trace, never its message) and proceeds | Migration/testing phase |
| `Disabled` | Skips all restriction checks (no-op) | No check runs | Development environments |

---

## Multi-tenancy

`DefaultDSRService` reads the ambient tenant from `IRequestContextAccessor.RequestContext.TenantId` and scopes the request-store and restriction operations in the table below to it (#1963; see [SPEC-002](../specifications/SPEC-002-eu-regulatory-readiness.md) DEC-006 and DEC-009 for the fail-closed rule). `HandleAccessAsync`, `HandleErasureAsync` and `HandlePortabilityAsync` are not scoped by the service: they neither check the ambient tenant nor pass it to the locator, the erasure executor or the portability exporter.

| Operation | Tenant behavior |
|-----------|-----------------|
| `GetRequestsBySubjectAsync`, `GetPendingRequestsAsync`, `GetOverdueRequestsAsync`, `HasActiveRestrictionAsync` | Filter `DSRRequestReadModel.TenantId` by the ambient tenant |
| `GetRequestAsync`, `VerifyIdentityAsync`, `StartProcessingAsync`, `CompleteRequestAsync`, `DenyRequestAsync`, `ExtendDeadlineAsync`, `ExpireRequestAsync` | Another tenant's request is `dsr.request_not_found` and is never changed |
| `SubmitRequestAsync` | Uses the ambient tenant when `tenantId` is `null`; a `tenantId` that contradicts it is refused with `dsr.tenant_required` |
| `HandleRestrictionAsync`, `HandleObjectionAsync` | Record the request under the ambient tenant |

Cache keys are tenant-scoped: `dsr:tenant:{tenantId|-}:request:{id}` and `dsr:tenant:{tenantId|-}:restriction:{subjectId}` (`-` when there is no tenant).

`DataSubjectRightsOptions.RequireTenantContext` controls a missing ambient tenant:

| Value | Behavior |
|-------|----------|
| `null` (default) | Auto-detect: fail closed with `dsr.tenant_required` when `Encina.Tenancy` is registered (`ITenantProvider` resolves), otherwise run unscoped. Single-tenant applications need no configuration. |
| `true` | Always fail closed with `dsr.tenant_required` |
| `false` | Explicit opt-out, logged each time the DSR service is constructed (once per scope) when `Encina.Tenancy` is registered |

```csharp
services.AddEncinaDataSubjectRights(options =>
{
    options.RequireTenantContext = true; // fail closed even without Encina.Tenancy
});
```

In `Block` mode, `ProcessingRestrictionPipelineBehavior` denies a request whose restriction lookup returns `dsr.tenant_required` and keeps that code; every other lookup failure is also denied, with `dsr.store_error` (see [Enforcement Modes](#enforcement-modes)); in `Warn` mode the request proceeds. `DataSubjectRightsHealthCheck` reports `Degraded` (warning "Overdue DSR requests were not checked: the health probe has no tenant context.", data key `overdueRequestCheck` = `skipped: no tenant context`) when the probe has no tenant in a multi-tenant application, because the tenant-scoped overdue query is refused and the Article 12(3) deadline signal is unknown (fail closed for monitoring); single-tenant applications are unaffected. A deadline sweep across tenants needs a per-tenant probe or a system-scope path, which does not exist yet and is tracked as follow-up work.

---

## Database Providers

The in-memory stores (`InMemoryDSRRequestStore`, `InMemoryDSRAuditStore`) are suitable for development and testing. For production, use a database-backed provider:

| Provider Category | Providers | Registration |
|-------------------|-----------|-------------|
| ADO.NET | SQL Server, PostgreSQL, MySQL | `config.UseDataSubjectRights = true` in `AddEncinaADO()` |
| Dapper | SQL Server, PostgreSQL, MySQL | `config.UseDataSubjectRights = true` in `AddEncinaDapper()` |
| EF Core | SQL Server, PostgreSQL, MySQL | `config.UseDataSubjectRights = true` in `AddEncinaEntityFrameworkCore()` |
| MongoDB | MongoDB | `config.UseDataSubjectRights = true` in `AddEncinaMongoDB()` |

Each provider registers `IDSRRequestStore` and `IDSRAuditStore` backed by the corresponding database.

All 13 database provider implementations are planned. The in-memory stores are the default fallback when no database provider is registered.

---

## Observability

### OpenTelemetry Tracing

The module creates activities with the `Encina.Compliance.DataSubjectRights` ActivitySource:

| Activity | Tags |
|----------|------|
| `DSR.Request` | `dsr.right_type`, `dsr.subject_id`, `dsr.outcome` |
| `DSR.Erasure` | `dsr.subject_id`, `dsr.outcome`, `dsr.failure_reason` |
| `DSR.Portability.Export` | `dsr.subject_id`, `dsr.format`, `dsr.outcome` |
| `DSR.Restriction.Check` | `dsr.request_type`, `dsr.outcome`, `dsr.enforcement_mode` |

### Metrics

| Metric | Type | Description |
|--------|------|-------------|
| `dsr.requests.total` | Counter | Total DSR requests processed (tagged by `right_type`, `outcome`) |
| `dsr.erasure.fields_erased.total` | Counter | Total personal data fields erased |
| `dsr.erasure.fields_retained.total` | Counter | Total fields retained due to legal requirements |
| `dsr.portability.exports.total` | Counter | Total portability export operations (tagged by `format`, `outcome`) |
| `dsr.restriction.checks.total` | Counter | Total processing restriction checks (tagged by `outcome`) |
| `dsr.request.duration` | Histogram | Duration of DSR request handling (ms) |
| `dsr.erasure.duration` | Histogram | Duration of erasure operations (ms) |
| `dsr.portability.duration` | Histogram | Duration of portability export operations (ms) |

### Structured Logging

Log events using `[LoggerMessage]` source generator for zero-allocation structured logging:

| EventId | Level | Message |
|---------|-------|---------|
| 8300 | Information | DSR auto-registration completed |
| 8320 | Information | DSR request started |
| 8321 | Information | DSR request completed |
| 8322 | Warning | DSR request failed |
| 8325 | Information | Erasure started |
| 8326 | Information | Erasure completed |
| 8330 | Information | Portability export started |
| 8331 | Information | Portability export completed |
| 8335 | Information | Processing restriction applied |
| 8336 | Warning | Processing blocked (Block mode) |
| 8337 | Warning | Processing allowed despite restriction (Warn mode) |
| 8344 | Warning | Audit entry recording failed |
| 8346 | Warning | Restriction lookup failed, status unknown (Block denies, Warn proceeds) |

---

## Health Check

Opt-in via `options.AddHealthCheck = true`:

```csharp
services.AddEncinaDataSubjectRights(options =>
{
    options.AddHealthCheck = true;
});
```

The health check (`encina-dsr`) verifies:

- `DataSubjectRightsOptions` are configured
- `IDSRRequestStore` is resolvable from DI
- `IPersonalDataLocator` is resolvable (Degraded if missing)
- `IDataErasureExecutor` is resolvable (Degraded if missing)
- No overdue DSR requests exist (Degraded if any found)

Overdue request monitoring is a key compliance signal. The health check reports the count of overdue requests as structured data, enabling alerting on potential Article 12(3) deadline violations.

---

## Error Handling

All operations return `Either<EncinaError, T>`:

```csharp
var result = await handler.HandleErasureAsync(
    new ErasureRequest("subject-123", ErasureReason.ConsentWithdrawn, Scope: null));

result.Match(
    Right: erasureResult =>
    {
        // A Right means no field failed; retained fields may remain (FieldsRetained)
        logger.LogInformation("Erased {Erased} fields, retained {Retained}",
            erasureResult.FieldsErased, erasureResult.FieldsRetained);
    },
    Left: error =>
    {
        // dsr.erasure_incomplete: some fields were erased, at least one could not be
        logger.LogError("Failed: {ErrorCode}", error.GetCode().IfNone("encina.unknown"));
        // error.Details contains structured metadata such as dsrRequestId, rightType and
        // requirement — never the data subject's own identifier (see DSRErrors)
    }
);
```

### Error Codes

| Code | Description |
|------|-------------|
| `dsr.request_not_found` | DSR request ID does not exist (or belongs to another tenant) |
| `dsr.tenant_required` | Tenant isolation is required and the ambient tenant is missing, or a submitted `tenantId` contradicts it |
| `dsr.request_already_completed` | Request is in a terminal state |
| `dsr.identity_not_verified` | Identity verification required (Article 12(6)) |
| `dsr.restriction_active` | Processing restriction blocks the request (Article 18) |
| `dsr.erasure_failed` | The erasure executor itself failed |
| `dsr.erasure_incomplete` | The erasure ran and at least one field could not be erased (`FieldsFailed > 0`). Details: `fieldsErased`, `fieldsRetained`, `fieldsFailed`, `retentionReasons` |
| `dsr.erasure_strategy_not_configured` | Per-field error of the default strategy, seen in the logs; the caller gets `dsr.erasure_incomplete`. Register your own `IDataErasureStrategy` |
| `dsr.location_subject_mismatch` | Per-field error: the location belongs to another subject, or names none; the caller gets `dsr.erasure_incomplete` |
| `dsr.location_origin_unknown` | Per-field error: `PersonalDataLocation.Origin` is not a defined value; the caller gets `dsr.erasure_incomplete` |
| `dsr.location_origin_not_event_store` | Per-field error of `CryptoShredErasureStrategy`: the location is not from the event store, so no key was destroyed |
| `dsr.location_not_crypto_shredded` | Per-field error of `CryptoShredErasureStrategy`: the `EntityType` of an event-store location neither declares nor reaches a `[CryptoShredded]` property, so no key was destroyed; the caller gets `dsr.erasure_incomplete` |
| `dsr.export_failed` | Data export failed |
| `dsr.format_not_supported` | No `IExportFormatWriter` for the requested format |
| `dsr.deadline_expired` | DSR request deadline exceeded (Article 12(3)) |
| `dsr.exemption_applies` | An Article 17(3) exemption prevents the operation |
| `dsr.subject_not_found` | Data subject not found in the system |
| `dsr.locator_failed` | Personal data locator failed |
| `dsr.store_error` | DSR store persistence error |
| `dsr.rectification_failed` | Data rectification failed; not returned by the default service |
| `dsr.rectification_not_configured` | The default `HandleRectificationAsync` cannot rectify; change the data in your own store |
| `dsr.objection_rejected` | Objection rejected (compelling legitimate grounds) |
| `dsr.invalid_request` | DSR request is structurally invalid |

---

## Best Practices

1. **Use `Block` mode in production** -- `Warn` mode is only for migration periods; production systems must enforce Article 18 restrictions
2. **Register a real `IPersonalDataLocator`** -- the InMemory stores are for development/testing only; production requires a locator that queries actual data stores
3. **Register your own `IDataErasureStrategy`** -- the default, `HardDeleteErasureStrategy`, erases nothing and fails closed; persist nullification, anonymization or crypto-shredding in your strategy
4. **Set up health check monitoring** -- enable `AddHealthCheck = true` and configure alerts for overdue DSR requests to prevent Article 12(3) deadline violations
5. **Subscribe to domain notifications** -- react to `DataErasedNotification` and `ProcessingRestrictedNotification` to propagate changes to third-party recipients (Article 19)
6. **Mark all personal data fields** -- use `[PersonalData]` on every entity property that contains personal data; missing attributes mean missing data in access and portability responses
7. **Document retention reasons** -- set `LegalRetention = true` and provide a `RetentionReason` string referencing the specific legal basis
8. **Configure deadline monitoring** -- use `GetOverdueRequestsAsync()` in scheduled jobs or the health check to catch approaching deadlines early
9. **Test with InMemory stores first** -- `InMemoryDSRRequestStore` and `InMemoryDSRAuditStore` provide fast, deterministic unit tests with `TimeProvider` injection

---

## Testing

### Unit Tests with In-Memory Stores

```csharp
var requestStore = new InMemoryDSRRequestStore(
    TimeProvider.System,
    NullLogger<InMemoryDSRRequestStore>.Instance);

// Create a DSR request
var request = DSRRequest.Create("req-001", "subject-123",
    DataSubjectRight.Erasure, DateTimeOffset.UtcNow);
await requestStore.CreateAsync(request);

// Verify it exists
var result = await requestStore.GetByIdAsync("req-001");
Assert.True(result.IsRight);

// Check for active restrictions
var hasRestriction = await requestStore.HasActiveRestrictionAsync("subject-123");
Assert.True(hasRestriction.IsRight);
```

### Full Pipeline Test

```csharp
var services = new ServiceCollection();
services.AddEncina(c => c.RegisterServicesFromAssemblyContaining<MyCommand>());
services.AddEncinaDataSubjectRights(o =>
    o.RestrictionEnforcementMode = DSREnforcementMode.Block);

// Seed an active restriction for the subject
var provider = services.BuildServiceProvider();
using var scope = provider.CreateScope();
var store = scope.ServiceProvider.GetRequiredService<IDSRRequestStore>();

var restriction = DSRRequest.Create("restriction-001", "restricted-user",
    DataSubjectRight.Restriction, DateTimeOffset.UtcNow);
await store.CreateAsync(restriction);

var encina = scope.ServiceProvider.GetRequiredService<IEncina>();
var result = await encina.Send(new UpdateProfileCommand("restricted-user"));
Assert.True(result.IsLeft); // Blocked due to active restriction
```

### Integration Tests via DI Container

```csharp
var services = new ServiceCollection();
services.AddEncinaDataSubjectRights(options =>
{
    options.AddHealthCheck = true;
    options.AutoRegisterFromAttributes = true;
    options.AssembliesToScan.Add(typeof(Customer).Assembly);
});

var provider = services.BuildServiceProvider();
var handler = provider.GetRequiredService<IDataSubjectRightsHandler>();
var auditStore = provider.GetRequiredService<IDSRAuditStore>();

// Execute an access request
var accessResult = await handler.HandleAccessAsync(
    new AccessRequest("subject-123", IncludeProcessingActivities: false));
Assert.True(accessResult.IsRight);

// Verify audit trail was recorded
var trail = await auditStore.GetAuditTrailAsync("subject-123");
Assert.True(trail.IsRight);
```

---

## FAQ

**Q: How do I handle Article 17(3) exemptions for erasure?**
Mark the relevant entity properties with `LegalRetention = true` and `RetentionReason = "..."` on the `[PersonalData]` attribute. The erasure executor automatically skips these fields and documents them in the `ErasureResult.RetentionReasons` collection.

**Q: How do I extend the deadline (Article 12(3))?**
Call `store.UpdateStatusAsync(requestId, DSRRequestStatus.Extended, reason: "Complex request requiring cross-system coordination")`. The `ExtendedDeadlineAtUtc` can be set up to 60 additional days (2 months) beyond the original 30-day deadline.

**Q: What is the difference between InMemory and database stores?**
The `InMemoryDSRRequestStore` and `InMemoryDSRAuditStore` use `ConcurrentDictionary` for storage. They are suitable for development and testing only. For production, register a database-backed provider (ADO.NET, Dapper, EF Core, or MongoDB) that provides durable persistence and survives application restarts.

**Q: How does restriction enforcement work at the pipeline level?**
The `ProcessingRestrictionPipelineBehavior` runs before request handlers. It detects `[RestrictProcessing]`, `[ProcessesPersonalData]`, or `[ProcessingActivity]` attributes on the request type (cached per generic type). It extracts the subject ID and calls `IDSRRequestStore.HasActiveRestrictionAsync`. If a restriction exists, the behavior applies the configured enforcement mode (Block, Warn, or Disabled); if the lookup itself fails, `Block` denies the request and `Warn` logs the error code and proceeds.

**Q: What happens if no `[RestrictProcessing]` or personal data attribute is present?**
The pipeline behavior skips all restriction checks with zero overhead. Attribute presence is cached statically per closed generic type.

**Q: Can I register custom implementations before calling `AddEncinaDataSubjectRights`?**
Yes. All service registrations use `TryAdd`, so existing registrations are preserved. Register your custom `IDSRRequestStore`, `IDataErasureStrategy`, or `IPersonalDataLocator` before calling `AddEncinaDataSubjectRights()`. For erasure this is not optional: the default strategy erases nothing.

**Q: What happens if the restriction store fails during a pipeline check?**
The outcome depends on the enforcement mode. In `Block` mode the restriction status is unknown, so the behavior denies the request with the error code `dsr.store_error`; `Block` is the production mode. In `Warn` mode it logs a warning at event ID 8346 (by error code, never the error message) and lets the request proceed. In `Disabled` mode no check runs. A missing tenant keeps its own code, `dsr.tenant_required`. Cancellation by the caller propagates and is not treated as a store error.

**Q: How are the 8 data subject rights mapped?**
The `DataSubjectRight` enum covers all eight rights: `Access` (Art. 15), `Rectification` (Art. 16), `Erasure` (Art. 17), `Restriction` (Art. 18), `Portability` (Art. 20), `Objection` (Art. 21), `AutomatedDecisionMaking` (Art. 22), and `Notification` (Art. 19).

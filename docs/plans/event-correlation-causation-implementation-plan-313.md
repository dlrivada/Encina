# Implementation Plan: event correlation and causation tracking, the residue not owned elsewhere (#313)

> **Issue**: [#313](https://github.com/dlrivada/Encina/issues/313)
> **Type**: Feature
> **Verified against**: origin/main `3a6b170cb` (2026-12-11)
> **Related plans**: #175 (causation rule and messaging span tags), #1164 (persisted context envelope); #321 delivered the Marten side
> **Complexity**: Low (one factory method, tests, one documentation section, one pull request)
> **Estimated Scope**: ~30 lines of production code + ~120 lines of tests and documentation

---

## Summary

Most of #313 is delivered by #321 or planned by #175 and #1164. One piece is owned by nobody: `IDomainEventMetadata` and `DomainEventEnvelope<TEvent>` exist in `Encina.DomainModeling`, but no code builds them from the ambient `IRequestContext`, so an application copies the correlation, causation, user and tenant ids by hand. `DomainEventEnvelope.Create(@event)` attaches `DomainEventMetadata.Empty`. This plan covers only that piece, if Design Choice 1 keeps it.

### Requirement coverage

| #313 requirement or acceptance item | State | Evidence or owner |
|---|---|---|
| Correlation and causation ids on the pipeline context | Delivered | `IRequestContext.CorrelationId`, `CausationId` (`src/Encina/Abstractions/IRequestContext.cs`); copies and nested dispatches keep them |
| `IEventMetadata` interface | Delivered under another name, for domain events | `IDomainEventMetadata`, `DomainEventMetadata` (`src/Encina.DomainModeling/DomainEventEnvelope.cs`): correlation, causation, user, tenant, additional metadata. Differences from the sketch: string ids, no event id (it is `IDomainEvent.EventId`), no timestamp on the metadata (`OccurredAtUtc`, `EnvelopeCreatedAtUtc`) |
| `EventEnvelope<TEvent>` | Delivered for `IDomainEvent`, not for every `INotification` | `DomainEventEnvelope<TEvent>` |
| `IEventMetadataAccessor`: current, create for a new event, create for a caused event | **Residue** | The ambient context is read through `IRequestContextAccessor`; nothing turns it into event metadata |
| `EventCorrelationPipelineBehavior`, automatic propagation | Covered without a new behavior for the two ids on the context; the causation rule is **pending** | The context carries both ids through the pipeline; the rule "the message under dispatch is the cause" is #175 Design Choice 3, a pending Dilemma (its phase 2 implements the recommendation) |
| Integration with `IRequestContext` | Delivered for Marten; residue for the envelope | `src/Encina.Marten/EventMetadataEnrichmentService.cs` |
| Outbox, inbox and scheduled message enrichment | Planned | #1164 (`ContextEnvelope` on the 10 database providers) |
| OpenTelemetry span enrichment | Planned for messaging; delivered names for events | #175 phases 1 and 3; `ActivityTagNames.EventMetadata` (`event.message_id` is the sketch's `event.id`) |
| Causation chain query | Delivered | #321: `src/Encina.Marten/IEventMetadataQuery.cs` |
| Ids in the log scope | **Pending**; delivered by nobody under the current recommendation | #175 Design Choice 5 is a pending Dilemma and recommends no log scope; if it keeps that recommendation, the issue's item is dropped |
| Transport publishers propagate the ids in headers | **Not planned anywhere** | Publishers send message type and id only (for example `src/Encina.Kafka/KafkaMessagePublisher.cs`); #132 carries `traceparent` and `tracestate`; consumption is missing on five transports (#1609). Design Choice 1 option B |
| Tenant in metadata | Delivered and planned | Marten metadata, `IDomainEventMetadata.TenantId`, #1164 |
| Source module in metadata | Planned | #2442 puts the module on the persisted identity |
| Audit trail reads the correlation id | Delivered | The audit stores read the context |
| Idempotency by event id | Deferred by the issue | #124 owns deduplication keys |
| Documentation and examples | Delivered for Marten, planned for messaging, residue for the envelope | `docs/features/event-metadata-tracking.md`; #175 plans `docs/features/messaging-correlation.md` |
| Unit tests and per-file coverage targets | Residue for the envelope | `DomainEventEnvelope.cs` has no test that names its types and no per-file target |

**Residue**: `DomainEventMetadata` built from `IRequestContext` (with an optional causing event id), its unit and guard tests, per-file targets for `DomainEventEnvelope.cs`, a documentation section and a changelog fragment.

**Affected packages**: `Encina.DomainModeling`. **Provider category**: none (no store, no SQL, no transport).

---

## Design Choices

<details>
<summary><strong>1. D1 of the issue: close #313 as covered, or deliver a residue</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Close as covered by #321, #175 and #1164** | No new API; the ids on the context, the persisted envelope and the Marten queries are enough | The envelope of `Encina.DomainModeling` keeps empty metadata unless the application fills it |
| **B) Narrow to both ids in transport headers, restored on consumption** | Cross-service flows keep the chain | Five transports cannot consume (#1609); ADR-054 D4 says Encina propagates only `traceparent` and `tracestate`, and the plan of #424 reads that as no custom correlation header, so an ADR decision comes first |
| **C) Narrow to provider-neutral metadata for published events: build `DomainEventMetadata` from the request context** | Small; applications without Marten get typed metadata; no new package or type family | Covers `IDomainEvent` only, not every `INotification` |
| **D) The full original scope** | One metadata model as written | A second model beside `IRequestContext`, the envelope of #1164 and Marten metadata |

### Chosen Option: **C — build the metadata from the request context** (recommended, pending the maintainer)

### Rationale

A wins when applications read the ids from the context where they need them. B wins when cross-service flows must keep the chain before consumer support is designed. C wins when events are published or stored by application code without Marten. D wins only if a single metadata model is to replace the context-based one. This plan describes C; under A there is no pull request, and B or D need a new plan.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Shape of the residue under D1 C</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Static `DomainEventMetadata.FromRequestContext(IRequestContext context, Guid? causationEventId = null)`** | One method on an existing type; no registration; works with every envelope factory that takes metadata | The caller passes the context |
| **B) `IEventMetadataAccessor` service over `IRequestContextAccessor`, as the issue sketches** | Matches the issue; the caller needs no context | A new interface, implementation, registration and DI test for one mapping |
| **C) Envelope extension `ToEnvelope(this TEvent, IRequestContext)`** | One call | Hides the metadata type; a second overload for a causing event |

### Chosen Option: **A — static factory** (recommended, pending the maintainer)

### Rationale

A wins when callers already hold the context, as handlers and behaviors do. B wins when code far from the pipeline must create metadata. C wins when the envelope is the only use.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Causation id of the produced metadata</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The causing event id when given, else `context.CausationId`, else null** | Gives `PaymentRequested.CausationId == OrderPlaced.EventId` of the issue's example | The caller must pass the id for an in-process chain |
| **B) Always `context.CausationId`** | One source for the cause | In-process handling of an event leaves the cause of the outer message or null |

### Chosen Option: **A — the explicit causing event wins** (recommended, pending the maintainer)

### Rationale

A wins for in-process chains, which no restore covers: #175 sets the cause only when a persisted message is dispatched. B wins if the context must be the only source of causation.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Which context values reach <code>AdditionalMetadata</code></strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) None: correlation, causation, user and tenant only** | `context.Metadata` can hold anything an application put there and the envelope may be stored | The caller adds custom entries with `with` |
| **B) Copy the string entries of `context.Metadata`** | Custom metadata travels | Values nobody reviewed for storage are copied |

### Chosen Option: **A — the four ids only** (recommended, pending the maintainer)

### Rationale

A wins under data minimisation; B wins when the application treats the context metadata as public.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. No second metadata model on persisted message rows</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Rows carry the context envelope of #1164 only** | One schema change on 10 providers | The envelope of this plan is not what a row stores |
| **B) Persist `IDomainEventMetadata` on outbox rows too** | Rows carry the event metadata type | Two representations of the same ids on one row |

### Chosen Option: **A — the envelope of #1164**

### Rationale

#1164 already specifies `UserId`, `TenantId`, `CorrelationId` and `CausationId` on the outbox, inbox and scheduled rows.

**Class:** Settled
**Settled by:** #1164 (acceptance criteria and the maintainer comment of 2026-10-17, "implement as written"); B stores the same ids twice

</details>

---

## Implementation Phases

### Phase 1: Metadata from the request context (one pull request, only under D1 C)

<details>
<summary><strong>Tasks</strong></summary>

**Ordering with #5107.** #5107 (open) reports that `DomainEventEnvelope.cs` (line 116) and the `DomainEvent` record read `TimeProvider.System`, and proposes a `TimeProvider?` parameter on both `Create` overloads and `WithCorrelation`. It edits the same file and the same factories that this phase tests. #5107 merges first; this phase starts from a `main` that contains it, writes its guard tests and targets against the resulting signatures, and leaves every clock read to #5107. `FromRequestContext` reads no clock.

Eleven files:

1. `src/Encina.DomainModeling/DomainEventEnvelope.cs`: on `DomainEventMetadata`, add `public static DomainEventMetadata FromRequestContext(IRequestContext context, Guid? causationEventId = null)`. `ArgumentNullException.ThrowIfNull(context)`; `CorrelationId = context.CorrelationId`; `CausationId = causationEventId?.ToString() ?? context.CausationId`; `UserId = context.UserId`; `TenantId = context.TenantId`. XML docs with the caused-event example.
2. `src/Encina.DomainModeling/PublicAPI.Unshipped.txt`
3. `.github/coverage-manifest/Encina.DomainModeling.json`: per-file targets of `DomainEventEnvelope.cs`
4. `tests/Encina.UnitTests/DomainModeling/DomainEventMetadataFromContextTests.cs`: each id is copied; a causing event id wins over `context.CausationId`; an anonymous context gives a null user; a context without tenant gives a null tenant; additional metadata is empty; the existing factories and `Map` keep the metadata
5. `tests/Encina.GuardTests/DomainModeling/DomainEventEnvelopeGuardTests.cs`: null `context`; null event and null metadata on every factory of the file; null envelope and mapper on `Map`
6. `docs/features/event-metadata-tracking.md`: section for the envelope without Marten (`docs-writer`)
7. `src/Encina.DomainModeling/README.md` (`docs-writer`)
8. `changelog.d/313-domain-event-metadata-from-context.added.md`
9. `tests/Encina.IntegrationTests/DomainModeling/DomainEventMetadata.md`: justification (a field copy with no database, transport or other infrastructure; the unit tests run the real types)
10. `tests/Encina.LoadTests/DomainModeling/DomainEventMetadata.md`: justification (a pure static factory with no shared state or concurrency)
11. `tests/Encina.BenchmarkTests/DomainModeling/DomainEventMetadata.md`: justification (one record allocation per explicit call, not a hot path of the library)

Contract tests apply to transports only under D1 B, and property tests are not added: the factory has no logic beyond a field copy and one null fallback, which the unit tests cover.

Per-file coverage targets:

| File | Unit | Guard | Contract | Property | Integration | Justification |
|---|--:|--:|--:|--:|--:|---|
| `DomainEventEnvelope.cs` | 95 | 20 | 0 | 0 | 0 | Unit tests run the factories and the mapping; the guard tests of file 5 reach only the argument checks and the extensions that forward to them; the factory implements no interface member, and there is no invariant beyond a field copy and no infrastructure |

The guard figure is an estimate, equal to the package guard target; the worker measures it and raises it to what the guard tests reach. Package targets of the manifest are not changed.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina issue #313, plan docs/plans/event-correlation-causation-implementation-plan-313.md. Pre-1.0, .NET 10.
IDomainEventMetadata and DomainEventEnvelope<TEvent> exist; nothing builds them from IRequestContext. Start only if the
maintainer chose option C of Design Choice 1; Design Choices 2 to 4 must be answered.
TASK: Add DomainEventMetadata.FromRequestContext with unit and guard tests, per-file targets, documentation and a
changelog fragment: exactly the eleven files of the task list.
ORDER: #5107 (clock reads of DomainEvent and DomainEventEnvelope) merges first. Stop if it has not; do not change the
clock reads here.
KEY RULES: no new interface or registration; copy only correlation, causation, user and tenant; no logging of ids;
XML docs; PublicAPI line; guard tests in Encina.GuardTests; CRAP at most 10 on changed methods; docs through
docs-writer; manifest, PublicAPI and changelog through mechanical-fixer.
REFERENCE FILES: src/Encina.DomainModeling/DomainEventEnvelope.cs, src/Encina/Abstractions/IRequestContext.cs,
src/Encina/Identity/RequestContextIdentityExtensions.cs, docs/features/event-metadata-tracking.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Provision | Use |
|---|---|---|
| Correlation and causation ids in evented systems (Arkency, cited by #175) | A caused message keeps the correlation id and names its cause | Design Choice 3 |
| ADR-054 D4 | Only `traceparent` and `tracestate` are propagated, no baggage | Constrains D1 option B |
| AGENTS.md section 1 | Pay for what you use | A static factory, no registration |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|---|---|---|
| `IDomainEventMetadata`, `DomainEventEnvelope<TEvent>` | `src/Encina.DomainModeling/DomainEventEnvelope.cs` | The type that gains the factory |
| `IRequestContext`, `context.UserId` | `src/Encina/Abstractions/IRequestContext.cs`, `src/Encina/Identity/RequestContextIdentityExtensions.cs` | Source of the ids |
| `IDomainEvent.EventId` | `src/Encina.DomainModeling/IDomainEvent.cs` | Causing event id |

### Event ID Allocation

| Package | Range | Notes |
|---|---|---|
| `Encina.DomainModeling` | none | No logging is added |

### Estimated File Count

| Category | Files |
|---|---|
| Production | 1 |
| Tests | 2 |
| Test justifications | 3 |
| Metadata (PublicAPI, manifest, changelog) | 3 |
| Documentation | 2 |
| **Total (one pull request)** | **11** |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10, C# 14, pre-1.0, Railway Oriented Programming; rules in AGENTS.md.
IMPLEMENTATION OVERVIEW: one pull request for #313 under Design Choice 1 option C:
DomainEventMetadata.FromRequestContext(context, causationEventId), tests, per-file targets, docs, changelog.
KEY PATTERNS: no second metadata model on message rows (#1164); the causing event id wins over the context cause;
only correlation, causation, user and tenant are copied; no new interface, registration or EventId.
ORDER: after #5107 merges; the clock reads belong to #5107.
REFERENCE FILES: docs/plans/event-correlation-causation-implementation-plan-313.md,
src/Encina.DomainModeling/DomainEventEnvelope.cs, src/Encina/Abstractions/IRequestContext.cs
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | A field copy, nothing read |
| 2 | OpenTelemetry | ❌ N/A | Span tags for the ids are #175 |
| 3 | Structured Logging | ⏭️ Pending (#175) | This phase logs nothing. The issue's "ids in the log scope" is #175 Design Choice 5, a pending Dilemma; if it keeps its recommendation (no log scope), the item is dropped and nobody delivers it |
| 4 | Health Checks | ❌ N/A | No dependency |
| 5 | Validation | ❌ N/A | The context values are already bounded on entry (`InboundRequestNormalizer`); the argument is null-checked |
| 6 | Resilience | ❌ N/A | No external call |
| 7 | Distributed Locks | ❌ N/A | No shared state |
| 8 | Transactions | ❌ N/A | Nothing persisted |
| 9 | Idempotency | ❌ N/A | `EventId` is not used as a key here |
| 10 | Multi-Tenancy | ✅ | `TenantId` is copied; the factory is not a gate, so a missing tenant stays null |
| 11 | Module Isolation | ⏭️ | The module on the context is #2442 |
| 12 | Audit Trail | ❌ N/A | No state change |

---

## Prerequisites & Dependencies

| Issue | Relation | Notes |
|---|---|---|
| #5107 | Merges before phase 1 | Clock reads in `DomainEventEnvelope.cs` and `DomainEvent`; same file and factories |
| #5108 | Related, no ordering | Same clock rule in the inbox and scheduled message entities; touches no file of this plan |
| #175 | Related | Sets the cause for persisted dispatch; no code dependency |
| #1164 | Related | Persists the ids; no code dependency |
| #2442 | Related | Module on the context |
| #1609 | Blocks D1 option B only | Consumption on five transports |

---

## Next Steps

1. At pick-up, ask the maintainer Design Choices 1 to 4 and record the answers in `## Maintainer Decisions`.
2. Under D1 A, close #313 with the coverage table above as the closing comment; under C, run phase 1 after #5107 has merged.

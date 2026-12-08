# Implementation Plan: idempotency for write requests forwarded through the BFF

> **Issue**: [#3620](https://github.com/dlrivada/Encina/issues/3620) - [FEATURE] Idempotency for write requests forwarded through the BFF (deferred from #383)
> **Type**: Feature
> **Complexity**: Medium (4 pull requests after #383, no database provider)
> **Estimated Scope**: ~300-400 lines of production code, ~900-1,100 lines of tests

---

## Summary

A client that retries a write can reach a backend twice. This plan lets a write step of an `Encina.BFF` aggregation receive an idempotency key derived from the client's `X-Idempotency-Key`, use it with the existing idempotency behaviors, and send it to the backend as the same header.

`Encina.BFF` does not exist yet: it is created by [the #383 plan](bff-api-gateway-implementation-plan-383.md). Nothing here starts before the sub-issues of #383 are merged.

Facts checked on `origin/main` (`736681995`):

- The #383 plan composes reads. Its endpoints bind route values only (no body), and `[BffRoute]` has an optional `Method`.
- A request sent from inside a handler is a nested dispatch with **no** idempotency key (`RequestContext.ForNestedDispatch`). `DistributedIdempotencyPipelineBehavior` and `InboxPipelineBehavior` then run it without deduplication. A key reaches a step only through an explicit context.
- A non-empty key allows automatic retry of ambiguous failures (`OutboundRetryRules.AllowsAutomaticRetry`, used by `Encina.Polly`'s `RetryPipelineBehavior`). A key on a step whose backend never receives it can therefore duplicate a write.
- The distributed entry is `{prefix}:{tenant}:{key}`, with no request type, user or payload (#3438, open, `needs-decision`).
- An exception or cancellation leaves a stuck in-progress entry, the claim is not atomic and cache errors fail open (#3439, open).
- An inbound key longer than 255 characters is dropped silently (`InboundRequestInfo.MaxIdempotencyKeyLength`), so the issue's `<clientKey>:<stepName>` can switch deduplication off on an Encina backend. That form is also ambiguous (`a:b` + `c` equals `a` + `b:c`).

**Standards**: IETF draft "The Idempotency-Key HTTP Header Field"; ADR-001, ADR-006, ADR-062, ADR-054.

**Affected packages**: `Encina.BFF` only. `Encina.Caching`, `Encina.Messaging`, `Encina.Refit` and `Encina.AspNetCore` are referenced or used, not changed.

**Provider category**: none. Entries live in the existing idempotency behaviors (cache providers through `ICacheProvider`, or the Inbox).

---

## Design Choices

<details>
<summary><strong>1. What counts as a forwarded write (Dilemma D1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Steps of routes mapped with an unsafe method, with #383's route-value binding only** | Small; works for commands addressed by route (`POST /orders/{id}/confirm`) | A write with a request body cannot be expressed |
| **B) Also add body binding to BFF endpoints** | Covers the common write | New binding surface with over-posting risk and validation work |
| **C) Wait for a separate write pass-through feature** | Designs writes once | No owner issue exists today; this issue stays blocked |

### Chosen Option: **A - unsafe-method routes, route values only** (recommended, pending the maintainer)

### Rationale

A wins while commands are addressed by route. B wins as soon as a write carries a payload. C wins if writes through a gateway are not wanted before 1.0.

- Class: Dilemma

</details>

<details>
<summary><strong>2. Which key a step receives (Dilemma D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A key derived per step** | Two write steps never share an entry; a retry of the client request derives the same keys | A backend cannot correlate it with the client's value |
| **B) The client key unchanged** | Backend sees the client's key; nothing to derive | Two steps against one store collide |

### Chosen Option: **A - derived per step** (recommended, pending the maintainer)

### Rationale

This is the issue's own Dilemma. A wins with several write steps. B wins when exactly one write step exists and the backend owns deduplication. Choices 3 and 4 apply only under A.

- Class: Dilemma

</details>

<details>
<summary><strong>3. Inputs of the derived key (Dilemma D3)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Tenant segment (`default` when tenancy is off), user id, aggregator type, step name, client key** | Two users, tenants or routes never share an entry, whatever #3438 decides | A second caller cannot deliberately share a key |
| **B) Step name and client key, as in the issue** | Matches the issue text | Two users or two routes with the same key replay each other's result until #3438 is fixed |

### Chosen Option: **A - tenant, user, aggregator, step, client key** (recommended, pending the maintainer)

### Rationale

A wins for any multi-user API. B wins when the maintainer wants key composition decided only once, in #3438. The `default` segment follows the recommendation of #1257's plan, itself pending.

- Class: Dilemma

</details>

<details>
<summary><strong>4. Format of the derived key (Dilemma D4)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `bff1-` plus the base64url SHA-256 of the length-prefixed inputs (48 characters)** | Injective in practice; never over 255; holds no user id in clear | Not readable in a log or store |
| **B) Escaped concatenation, refusing a request whose result exceeds 255** | Readable | Long client keys are rejected; user and tenant ids appear in keys and logs |

### Chosen Option: **A - fixed-length hash** (recommended, pending the maintainer)

### Rationale

A wins because the existing distributed behavior logs the key (EventIds 30005-30007 in `Encina.Caching`). B wins when operators must read keys in the store.

- Class: Dilemma

</details>

<details>
<summary><strong>5. A write step when the client sent no key (Dilemma D5)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Refuse before any step runs: `encina.bff.idempotency_key_required` (`InvalidRequest`, ADR-062 R3)** | A declared protection never silently disappears | Every client of the route must send the header |
| **B) Run without deduplication and count it** | Old clients keep working | The retry the feature exists for is unprotected |

### Chosen Option: **A - refuse** (recommended, pending the maintainer)

### Rationale

A wins for payment-like writes. B wins when clients adopt the header gradually.

- Class: Dilemma

</details>

<details>
<summary><strong>6. An anonymous caller on a write step (Dilemma D6)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Refuse: `encina.bff.idempotency_identity_required` (`Unauthenticated`, ADR-062 R6)** | No two anonymous callers share an entry | Public write routes cannot use the feature |
| **B) Derive without a user id** | Works on `AllowAnonymous()` groups | Anyone who guesses a key reads the cached result |

### Chosen Option: **A - refuse** (recommended, pending the maintainer)

### Rationale

A wins unless public writes (a sign-up form) need deduplication, where B wins if client keys are random.

- Class: Dilemma

</details>

<details>
<summary><strong>7. How forwarding is enabled (Dilemma D7)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `BffOptions.ForwardIdempotencyKey` plus a per-step `.Idempotent(backend)`; a declaration while the option is off fails at startup** | Reads are never keyed; the backend is named | Two things to set |
| **B) The global option only: every step of a write route is keyed** | One line, as in the issue | Keys reads and backends that ignore the header |

### Chosen Option: **A - option plus per-step declaration** (recommended, pending the maintainer)

### Rationale

A wins with mixed read and write steps. B wins when a route has a single write step.

- Class: Dilemma

</details>

<details>
<summary><strong>8. Where the header is added (Dilemma D8)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A `DelegatingHandler` in `Encina.BFF`, added to the named client of each declared backend** | Request types need no change; forwards only keys the BFF set | Works only for `IHttpClientFactory` clients |
| **B) A generic handler in `Encina.Refit`** | Also useful outside a BFF | Widens the issue; forwards any ambient key to that backend |
| **C) Each backend request passes the header itself** | No handler | One forgotten request means unprotected retries |

### Chosen Option: **A - handler in `Encina.BFF`** (recommended, pending the maintainer)

### Rationale

A wins for BFF-only forwarding. B wins if applications need it for plain `Encina.Refit` calls too. C wins for non-HTTP backends.

- Class: Dilemma

</details>

<details>
<summary><strong>9. When a step may be given a key (Dilemma D9)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Only when its declared backend has the forwarding handler; otherwise fail at startup, and at run time return `encina.bff.idempotency_backend_unconfigured` (`Internal`, ADR-062 R1) before any step** | The automatic retry that a key allows always reaches a backend that received the key | The BFF cannot prove the step request really uses that named client |
| **B) Always, relying on the in-process behaviors** | No backend configuration | A retry inside the step can duplicate the write at the backend |

### Chosen Option: **A - only with forwarding** (recommended, pending the maintainer)

### Rationale

A wins because of the retry rule in the Summary. B wins when every step handler is local and deduplicated in the same process.

- Class: Dilemma

</details>

<details>
<summary><strong>10. <code>Optional()</code> on an idempotent write step (Dilemma D10)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Refused at startup** | A write is never reported as part of a success while its outcome is unknown | Less flexible |
| **B) Allowed, with #383's availability rule** | A non-critical write (a view counter) does not fail the screen | A timed-out write may have happened and the response hides it |

### Chosen Option: **A - refused** (recommended, pending the maintainer)

### Rationale

A wins for writes that matter. B wins for best-effort writes. `Optional()` itself is #383's Dilemma D2.

- Class: Dilemma

</details>

<details>
<summary><strong>11. A sibling failure while a write step runs (Dilemma D11)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Same as every step: cancelled by the first mandatory failure; the client retries with the same key** | One execution model | The write's outcome is unknown until the retry; needs #3439 so the entry is released |
| **B) Write steps ignore sibling cancellation and run to completion or timeout** | The outcome is known | A second cancellation rule in the executor |

### Chosen Option: **A - same execution model** (recommended, pending the maintainer)

### Rationale

A wins once retries are safe. B wins for backends that cannot be retried safely. The parallel model is #383's Dilemma D6.

- Class: Dilemma

</details>

<details>
<summary><strong>12. The same client key with a different payload (Dilemma D12)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The derived key ignores the payload; mismatch detection is left to #3438** | One owner of the rule | Until then a reused key replays the first result |
| **B) Add a hash of the serialized step request to the derived key** | A changed payload is a new write | Silently runs a second write where the IETF draft rejects the request |

### Chosen Option: **A - leave to #3438** (recommended, pending the maintainer)

### Rationale

A wins when clients generate a key per operation. B wins when clients are known to reuse keys.

- Class: Dilemma

</details>

<details>
<summary><strong>13. Which counter the BFF emits (Dilemma D13)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `encina.bff.idempotent_steps` (keyed or refused) now; replay counts come with the outcome accessor of #334** | No dependency on #334 | The issue's "deduplicated" number is not available yet |
| **B) Wait for #334 and emit `encina.bff.forwarded_writes_deduplicated`** | The number the issue asks for | Blocks the feature on #334; only sees in-process replays |

### Chosen Option: **A - count keyed steps** (recommended, pending the maintainer)

### Rationale

A wins now; B wins if the replay rate is the acceptance signal. The issue's `_total` suffix is not used under either (ADR-054 decision 4).

- Class: Dilemma

</details>

<details>
<summary><strong>14. Opt-in and no second deduplication store</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Off by default; reuse the existing idempotency behaviors** | No cost unless asked; one mechanism | Needs `Encina.Caching` or the Inbox for in-process replay |
| **B) On by default, or a BFF-owned store** | Self-contained | Costs every user; duplicates existing behaviors |

### Chosen Option: **A**

### Rationale

Features are opt-in, and the #383 plan already reuses existing behaviors instead of reimplementing them.

- Class: Settled
- Settled by: AGENTS.md section 1 (pay for what you use); #383 plan, design choice 7

</details>

<details>
<summary><strong>15. What the BFF logs</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Route template, client type, step name and error code** | No client value or identity in logs | Harder to match one key |
| **B) Also the client key** | Easier support | Logs a caller-controlled value |

### Chosen Option: **A**

### Rationale

It is the argument rule of the #383 log class.

- Class: Trivial
- Settled by: #383 plan, Phase 5 task 1

</details>

---

## Implementation Phases

Written for the recommended options. A different answer to D1, D2, D8 or D9 changes the file list, so re-plan then. Type names of `Encina.BFF` are those of the #383 plan. Each phase is one pull request, merged in order.

### Phase 1: Key derivation and forwarding handler (PR 1, 7 files)

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.BFF/Idempotency/BffStepKey.cs`: `internal static class BffStepKey` with `string Derive(string tenantSegment, string userId, string aggregator, string step, string clientKey)`.
2. `src/Encina.BFF/Idempotency/BffIdempotencyHeaderHandler.cs`: `internal sealed class : DelegatingHandler`; constructor `(IRequestContextAccessor accessor, string backend, string headerName)`. It sets the header only when the ambient context has a key **and** its metadata `Encina.BFF.IdempotencyBackend` equals `backend`; it replaces any existing value.
3. Tests: `BffStepKeyTests.cs`, `BffIdempotencyHeaderHandlerTests.cs` (unit), `BffStepKeyPropertyTests.cs` (deterministic; any changed input changes the key; length 48), `BffIdempotencyGuardTests.cs` (guard).
4. `.github/coverage-manifest/Encina.BFF.json` (unit, guard, property rows).

Nothing is wired, so no behavior changes.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Issue #3620, after #383 is merged. Dilemmas D1-D13 must be answered first.
TASK: Execute the Phase 1 "Tasks" list.
KEY RULES: length-prefix every input before hashing; no random salt; never log a key; guard tests in Encina.GuardTests; CRAP <= 10; at most 15 files and 1500 lines.
REFERENCE FILES: src/Encina/Identity/InboundRequestInfo.cs, src/Encina.Refit/Handlers/OutboundMethodCapture.cs
```

</details>

### Phase 2: The adapter honors a step key (PR 2, 7 files)

<details>
<summary><strong>Tasks</strong></summary>

1. `Abstractions/BffContext.cs`: `string? IdempotencyKey` and `string? IdempotencyBackend`, both init-only.
2. `Adapters/DefaultBffRequestAdapter.cs`: when `IdempotencyKey` is set, send with `accessor.RequestContext.WithIdempotencyKey(key).WithMetadata("Encina.BFF.IdempotencyBackend", backend)` through `IEncina.Send(request, context, ct)`; a missing ambient context is `Left` (`encina.bff.idempotency_identity_required`), never an anonymous send.
3. `BffErrors.cs` (`encina.bff.idempotency_identity_required`, `Unauthenticated`), `PublicAPI.Unshipped.txt`, manifest.
4. Tests: adapter unit test (key and metadata reach the handler; without a key nothing changes) and an addition to the `IBffRequestAdapter` contract test.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Phase 1 added the key and handler. Nested dispatches carry no key unless sent with an explicit context.
TASK: Execute the Phase 2 "Tasks" list.
KEY RULES: send the explicit context copied from the ambient one (same identity and tenant); Either everywhere; a custom adapter that ignores the property forwards nothing and enables no retry.
REFERENCE FILES: src/Encina/Abstractions/IEncina.cs, src/Encina/Core/AmbientRequestContext.cs
```

</details>

### Phase 3: Declaration, checks and wiring (PR 3, 15 files)

<details>
<summary><strong>Tasks</strong></summary>

1. `BffOptions.cs` (`ForwardIdempotencyKey`, a per-backend forwarding flag) and `BffOptionsValidator.cs`.
2. `Aggregation/AggregationBuilder.cs`, `AggregationStep.cs`: `Idempotent(string backend)`; combined with `Optional()` it throws at configuration (D10).
3. `Aggregation/ParallelAggregationExecutor.cs`: before starting any step, check key (D5), user (D6) and backend (D9); then set `BffContext.IdempotencyKey` for declared steps only.
4. `Routing/BffRouteDiscovery.cs`: a declared step on a `GET` or `HEAD` route, with the option off, or naming a backend without forwarding fails startup.
5. `ServiceCollectionExtensions.cs`: add the handler to each forwarding backend's named client, with the header name from `EncinaAspNetCoreOptions.IdempotencyKeyHeader`.
6. `BffErrors.cs` (the two other categorized codes), `Diagnostics/BffLog.cs` (6861-6864).
7. `PublicAPI.Unshipped.txt`, manifest (integration rows land here), changelog fragment `3620-bff-write-idempotency.added.md`.
8. Tests: `BffIdempotencyExecutorTests.cs` (unit, plus a `ValidateOnBuild` and `ValidateScopes` registration), additions to `BffIdempotencyGuardTests.cs` (`Idempotent` null and blank), `BffIdempotencyIntegrationTests.cs` (TestServer, WireMock backend, memory cache: two client retries reach the backend once and the header is present; no key and anonymous are refused with zero backend calls).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: Key, handler and adapter exist. #3439 should be merged so a cancelled step does not leave a stuck entry; report if it is not.
TASK: Execute the Phase 3 "Tasks" list.
KEY RULES: every check runs before any backend call; opt-in; ADR-062 categories at the call site; no key, user id or EncinaError.Message in logs; exactly 15 files, no more.
REFERENCE FILES: docs/plans/bff-api-gateway-implementation-plan-383.md, src/Encina/Recoverability/OutboundRetryRules.cs, src/Encina.Caching/Behaviors/DistributedIdempotencyPipelineBehavior.cs
```

</details>

### Phase 4: Observability and documentation (PR 4, up to 8 files)

<details>
<summary><strong>Tasks</strong></summary>

1. `Diagnostics/BffDiagnostics.cs`: counter `encina.bff.idempotent_steps` (tags `step`, `client_type`, `outcome`; tenant tag only when tenancy is on, ADR-054 D4) and span attribute `bff.idempotent`; its unit test; manifest.
2. `src/Encina.BFF/README.md` and the BFF guide (`docs-writer`): setup, the refusals, that the backend must deduplicate on the header, that cache-based deduplication inherits #3439.
3. `tests/Encina.LoadTests/BFF/BffIdempotency.md`, `tests/Encina.BenchmarkTests/BFF/BffIdempotency.md`, `docs/INVENTORY.md` row.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: The feature works.
TASK: Execute the Phase 4 "Tasks" list.
KEY RULES: no hand-typed figures in documentation; justification files follow AGENTS.md section 9.
REFERENCE FILES: docs/en/guides/TESTING.md, src/Encina.BFF/Diagnostics/BffDiagnostics.cs
```

</details>

### Per-file coverage targets

Modified files keep the targets of the #383 plan. New files (`-` = flag not applicable):

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|:----:|:-----:|:--------:|:--------:|:-----------:|---------------|
| `Idempotency/BffStepKey.cs` | 100 | 90 | - | 95 | - | Pure function; `BffIdempotencyGuardTests` covers its argument checks |
| `Idempotency/BffIdempotencyHeaderHandler.cs` | 95 | 80 | - | - | 70 | Constructor checks in `BffIdempotencyGuardTests`; the WireMock test sends through it (row added in PR 3) |

---

## Research

### Relevant Standards & Specifications

| Standard | Reference | Relevance |
|----------|-----------|-----------|
| Idempotency-Key header (IETF draft) | datatracker `draft-ietf-httpapi-idempotency-key-header` | Header semantics; payload mismatch is rejected |
| RFC 9110 section 9.2 | Safe and idempotent methods | Which routes are writes |
| ADR-062 | `docs/architecture/adr/062-error-category-contract.md` | R1, R3, R6 for the three codes |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `IRequestContext.WithIdempotencyKey`, `WithMetadata` | `src/Encina/Abstractions/IRequestContext.cs` | Explicit step context |
| `DistributedIdempotencyPipelineBehavior`, `IDistributedIdempotentRequest` | `src/Encina.Caching/Behaviors` | In-process replay |
| `InboxPipelineBehavior`, `IIdempotentRequest` | `src/Encina.Messaging/Inbox` | Durable alternative |
| `OutboundRetryRules` | `src/Encina/Recoverability` | Why D9 matters |
| `EncinaAspNetCoreOptions.IdempotencyKeyHeader` | `src/Encina.AspNetCore` | Header name |
| `Encina.Testing.WireMock` | `src/Encina.Testing.WireMock` | Backend double |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.BFF` | `EventIdRanges.BFF` (6850-6879, registered by #383) | 6861 step keyed, 6862 key missing, 6863 identity missing, 6864 backend unconfigured. 6850-6858 are #383, 6859-6860 #199. No new range. If another BFF work has taken these ids, use the next free ids of the range |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Production | 12 | 2 new, 10 modified |
| Tests | 9 | unit, guard, contract, property, integration, 2 justifications |
| PublicAPI, manifest, changelog, docs | 6 | |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10 / C# 14, pre-1.0, Either<EncinaError,T>, rules in AGENTS.md. Encina.BFF comes from #383.
IMPLEMENTATION OVERVIEW: (1) derived key and header handler; (2) adapter sends an explicit context; (3) per-step declaration, checks before any call, DI and integration test; (4) counter and documentation.
KEY PATTERNS: Dilemmas D1-D13 are pending the maintainer; key = bff1- plus SHA-256 of length-prefixed inputs; a key only where the backend receives it; EventIds 6861-6864; never log keys or EncinaError.Message; guard tests in Encina.GuardTests.
REFERENCE FILES: docs/plans/bff-api-gateway-implementation-plan-383.md, docs/plans/bff-client-profiles-implementation-plan-199.md, src/Encina.Caching/Behaviors/DistributedIdempotencyPipelineBehavior.cs
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ✅ | In-process replay through the existing behavior and `ICacheProvider` (8 caches, no provider code) |
| 2 | OpenTelemetry | ✅ | Counter and span attribute (Phase 4) |
| 3 | Structured Logging | ✅ | EventIds 6861-6864 (Phase 3) |
| 4 | Health Checks | ❌ | No new dependency |
| 5 | Validation | ✅ | Options and step declarations validated at startup (Phase 3) |
| 6 | Resilience | ✅ | A key allows the existing retry; D9 keeps it safe |
| 7 | Distributed Locks | ❌ | The claim belongs to the idempotency behaviors (#3439) |
| 8 | Transactions | ❌ | Each backend owns its write |
| 9 | Idempotency | ✅ | The feature |
| 10 | Multi-Tenancy | ✅ | Tenant is part of the derived key (D3) and #383 denies a missing tenant |
| 11 | Module Isolation | ❌ | The BFF aggregates across modules |
| 12 | Audit Trail | ⏭️ | Gateway audit is #3619 |

---

## Prerequisites & Dependencies

| Prerequisite | State | Effect |
|--------------|-------|--------|
| #383 and its D1, D2, D5, D6, D9 | Not started, pending the maintainer | Hard prerequisite |
| #3439 | Open | Merge before Phase 3: sibling cancellation can leave a stuck entry |
| #3438 | Open, `needs-decision` | Not blocking under D3 A; align the payload rule |
| #334 | Planned | Only for a replay counter (D13) |
| #3426 | Open | Which error codes a client sees |

---

## Next Steps

1. The maintainer answers D1-D13 when work starts; record them in `## Maintainer Decisions`.
2. Open the four sub-issues after #383 merges.

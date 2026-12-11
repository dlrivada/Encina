# Implementation Plan: Upgrading old request versions with the message upcaster chain

> **Issue**: [#307](https://github.com/dlrivada/Encina/issues/307)
> **Type**: Feature
> **Verified against**: origin/main `04ff8106a` (2026-12-10)
> **Complexity**: Low (3 phases, 3 pull requests of at most 15 files)
> **Estimated Scope**: about 250 lines of production code and 700 lines of tests and documentation

---

## Summary

The issue asks to upgrade old request versions to the current one before the handler runs. Most of it is owned elsewhere:

| Part of the issue | Owner |
| --- | --- |
| HTTP version strategies, routing, deprecation headers, `IApiVersionContext` | #192, #348 (plans on `main`) |
| Persisted payloads, their chained upcasters `IMessageUpcaster<TFrom,TTo>`, versioned type names | #1221 (plan on `main`), #134 |
| Event upcasting | `Encina.Marten` (`IEventUpcaster`) |
| Translate an old request into the new one on `Send` and re-dispatch it; V1 to V2 to V3 follows from successive re-dispatch of registered pairs | #243 (plan on `main`, its choices 1 and 8, pending) |
| HTTP-version-aware caching, tenant version policies, deprecated-version audit for HTTP versions | #4845 |
| Module versioning | #366 |

The #243 plan's recommended behavior (`TranslatorPipelineBehavior`) already upgrades old requests that arrive from any source through `Send`, and its registration rules (one translation per source, cycles rejected) cover chains. Only composing two translators inside one translator is manual there (its choice 4).

What is left for this issue under that recommendation, and what choice 1 weighs:

- upgrading an object **without dispatching it**: an adapter that has to read, log or key the current shape before it calls `Send`, or that handles a payload that is not an `IRequest<TResponse>`;
- **one upcaster contract** (`IMessageUpcaster<TFrom,TTo>` of #1221) for stored shapes and live shapes, instead of an upcaster and a translator for the same change;
- source and target types with different response types, which the #243 behavior cannot translate.

Affected packages: `Encina.Messaging`, `Encina` (EventId range). Provider category: none.

Acceptance criteria of the issue:

| Criterion | State under the recommended choices |
| --- | --- |
| `[RequestVersion]` attribute | Dropped under choice 3 C; the issue is to be amended (kept under 3 A, which re-plans) |
| `IVersionedRequest` interface | Dropped under choice 3 C; the issue is to be amended (kept under 3 B, which re-plans) |
| Upcaster chain V1 to V2 to V3 | Phase 1, over the `IMessageUpcaster<TFrom,TTo>` contract of #1221 |
| Old versions upgraded before the handler | Phase 1 by an explicit call; automatic upgrade on `Send` is #243 (pending its choice 1) |
| ASP.NET Core routing (optional) | #192 and #348 |
| Deprecation warnings and metrics | Only an upgrade counter by source type (Phase 2); warnings and `[DeprecatedRequest]` are choice 10 |
| Documentation with examples | Phases 2 and 3 |
| Unit tests and per-file targets | Phases 1 and 2 |

---

## Design Choices

<details>
<summary><strong>1. Whether a separate request versioning feature is still wanted (Dilemma D1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Close as covered: HTTP endpoints (#192, #348) map old contracts, persisted messages use #1221/#134, other old contracts use the #243 behavior** | No code | No upgrade without dispatch; an old shape that is both stored and live needs an upcaster and a translator |
| **B) A small upgrader that walks the upcaster chain, called before dispatch** | One contract for stored and live shapes; upgrade without dispatch | Another public interface next to #243; a second way to do the same upgrade on `Send` |
| **C) The full original scope, with deprecation attribute, metrics and analyzer** | Versioning becomes a headline capability | Large; the analyzer is a separate effort |

### Chosen Option: **B — narrow upgrader** (recommended, pending the maintainer)

### Rationale

- A wins when old requests only need to run: HTTP, storage and the #243 behavior cover them. B wins when the current shape is needed before or without a `Send`, or when one change must serve stored and live data with one upcaster. C wins when versioned requests are a headline capability of 1.0. B is the narrowest choice that keeps the issue's chain requirement, and it is weaker than it looked: if #243 ships its behavior and no caller needs the upgrade without dispatch, A is the better answer.
- If the answer is C, the plan is amended before any brief.
- **Class:** Dilemma

</details>

<details>
<summary><strong>2. Where the upgrade runs (Dilemma D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) An explicit call before `Send`** | Transparent; no cost for other requests; no overlap with a behavior | Every entry point calls it |
| **B) A step inside the pipeline that upgrades and re-dispatches** | Callers need not know a request is old | The #243 behavior already does this; a second mechanism with the same job |

### Chosen Option: **A — explicit call** (recommended, pending the maintainer)

### Rationale

- A wins for the cases B of choice 1 exists for, where the caller wants the upgraded object. B wins when callers must not know a request is old, and then #243's behavior (register each pair) is the mechanism, not a new step here. If the answer is B, the plan is amended before any brief.
- **Class:** Dilemma

</details>

<details>
<summary><strong>3. How a version is declared (Dilemma D3)</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) `[RequestVersion(n)]`** | The version belongs to the type | A second version declaration next to `[MessageType]` |
| **B) `IVersionedRequest.Version`** | One type carries several payload shapes | The chain cannot be typed |
| **C) No number: the registered upcaster type pairs define the chain** | Nothing new to declare, as `IEventUpcaster` does | No number to report |
| **D) Reuse `[MessageType("name.vN")]` of #1221** | One version declaration for stored and in-memory shapes | A request that is never stored needs a stored-name attribute |

### Chosen Option: **C — type pairs** (recommended, pending the maintainer)

### Rationale

- C wins when chains follow types, as they do in the #1221 and Marten upcasters. A wins when callers need the latest version number. B wins when one type carries several payload versions. D wins when most versioned requests are also persisted. Option D is an addition found while reading the #1221 plan. If the answer is not C, the plan is amended before any brief.
- **Class:** Dilemma

</details>

<details>
<summary><strong>4. Which contract and package</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) `Encina.Messaging`, reusing `IMessageUpcaster<TFrom,TTo>` of #1221** | One upcaster contract for stored and live shapes | Requests that never persist still depend on the messaging package |
| **B) Core `Encina` with its own `IRequestUpcaster<TFrom,TTo>`** | No messaging reference | A second interface with the same shape |
| **C) Reuse the translators of #243** | One transformation contract | #243 translators are async and tied to requests with one response type; #243 resolves no chain from registrations |

### Chosen Option: **A — reuse the #1221 upcasters** (recommended, pending the maintainer)

### Rationale

- A wins while applications already reference the messaging package. B wins when versioned requests must work with core only. C wins if #243 ends up resolving paths from registrations (its choice 4 option B).
- **Class:** Dilemma

</details>

<details>
<summary><strong>5. Opt-in</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Only when the application registers it** | No cost for others | One call per pair |
| **B) Always on with messaging** | No setup | A service nobody asked for |

### Chosen Option: **A — opt-in**

### Rationale

- Every feature is opt-in.
- **Class:** Settled
- **Settled by:** AGENTS.md section 1 (pay-for-what-you-use)

</details>

<details>
<summary><strong>6. A missing or failing upcaster</strong></summary>

This choice applies only under choice 1 B.

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) A `Left`: `request_upgrade.no_path` when no chain reaches the target, the upcaster's own `Left` when a step fails** | The request is never dispatched half-converted | A startup check is needed to catch gaps early |
| **B) Return `default` or the old object** | No error | The handler runs with wrong data (the issue's sample did this) |

### Chosen Option: **A — a Left**

### Rationale

- Errors are results. A missing link is a wiring fault, so the code uses `ErrorCategory.Internal`; an exception from an upcaster becomes `request_upgrade.failed` (`Internal`) and cancellation propagates.
- **Class:** Settled
- **Settled by:** AGENTS.md section 3 (Railway Oriented Programming; errors are never swallowed); ADR-062; issue #307 implicit choice 2

</details>

<details>
<summary><strong>7. HTTP routing by version</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Left to the HTTP layer** | One owner | The upgrader does not read headers |
| **B) Route by header here** | One place | Duplicates #192 and #348 |

### Chosen Option: **A — HTTP layer**

### Rationale

- API versioning is handled by the HTTP layer.
- **Class:** Settled
- **Settled by:** #54 (HTTP-layer decision, recorded in `docs/engineering/PROJECT-HISTORY.md`); issue #307 implicit choice 3

</details>

<details>
<summary><strong>8. Cycles and ambiguous chains</strong></summary>

This choice applies only under choices 1 B, 3 C and 4 A.

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Two upcasters from one type, or a cycle, fail the host start** | Deterministic chains; faults appear in the DI test | A registration error stops the host |
| **B) Return a `Left` on the first upgrade of an ambiguous or cyclic type** | The host always starts | The fault shows only when that type is first sent |

### Chosen Option: **A — fail at startup** (recommended, pending the maintainer)

### Rationale

- A wins for startup validation; B wins when modules register pairs independently and the container must build whatever the wiring. #243 choice 8 treats the same question as a Dilemma. In both options two paths from one type are never resolved by picking one.
- **Class:** Dilemma

</details>

<details>
<summary><strong>9. How the upgrader finds the upcasters</strong></summary>

This choice applies only under choices 1 B and 4 A. Microsoft DI cannot enumerate registrations of an open generic interface, and the #1221 registry and chain are internal and keyed by stored names, so a seam is needed.

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) One registration call per pair, which records a typed step the upgrader enumerates** | No dependency on #1221 internals; no reflection; DI can enumerate the steps | An upcaster used for stored and live data is registered twice |
| **B) Ask the #1221 registry for the chain, with an amendment to the #1221 plan that exposes it** | One registration for stored and live shapes | Ties this feature to the stored-name registry; needs #1221 amended and shipped first |

### Chosen Option: **A — per-pair registration** (recommended, pending the maintainer)

### Rationale

- A wins when requests that are never stored are versioned; B wins when almost every versioned request is also persisted.
- **Class:** Dilemma

</details>

<details>
<summary><strong>10. Deprecation signals</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) The upgrade counter and a Debug log only; the deprecation attribute and warning are dropped and the issue is amended** | No new surface | Operators watch a metric to find old callers |
| **B) A Warning log once per source type and process, naming source and target** | Visible without an attribute | A log line some applications treat as noise |
| **C) `[DeprecatedRequest]` with a message and replacement type, and a Warning when upgraded** | Deprecation is declared on the contract | A new public attribute and its documentation |

### Chosen Option: **A — counter only** (recommended, pending the maintainer)

### Rationale

- A wins when old versions are known and tracked by metrics; B wins when logs are where operators look; C wins when contracts must say when they will be removed. Under B or C the plan is amended with the EventId in the same slot.
- **Class:** Dilemma

</details>

---

## Implementation Phases

### Phase 1: Upgrader and registration (pull request 1, after the #1221 contracts)

<details>
<summary><strong>Tasks</strong></summary>

Prerequisite: Phase 1 of the #1221 plan (pull request A1), which adds `IMessageUpcaster<TFrom,TTo>`. The chain walk follows the chained-step model of #1221 choice 4 option A, which is still pending there. Under its option B (one direct upcaster per old version) the same code works with one-step chains and the chain is not exercised; the tests that cover three versions are then dropped.

In `src/Encina.Messaging/RequestUpgrade/`, namespace `Encina.Messaging.RequestUpgrade`, assuming choice 9 A:

1. `IRequestUpgrader.cs`: `Either<EncinaError, TTarget> Upgrade<TTarget>(object request) where TTarget : class` and `Either<EncinaError, object> UpgradeToLatest(object request)` (latest means no registered step starts from the type).
2. `RequestUpgradeMap.cs`: `RequestUpgradeStep` (source type, target type, upcaster type and a typed delegate over the scope's `IServiceProvider`), `RequestUpgradeMap` (singleton built from `IEnumerable<RequestUpgradeStep>`), `RequestUpgradeOptions` and `RequestUpgradeOptionsValidator` (`IValidateOptions`), which reports two steps from one source type and cycles.
3. `RequestUpgrader.cs`: `internal sealed class`, registered scoped, walks the map; an object that needs no upgrade is returned as is; the XML docs state that authorization and validation run on the new type when the caller sends it.
4. `RequestUpgradeErrorCodes.cs`: `request_upgrade.no_path`, `request_upgrade.failed` (`ErrorCategory.Internal`).
5. `RequestUpgradeServiceCollectionExtensions.cs`: `AddEncinaRequestUpgrade<TFrom, TTo, TUpcaster>(this IServiceCollection services)`: `TryAddScoped<TUpcaster>()`, adds the step once for the same triple, `TryAddSingleton` of the map, `TryAddScoped<IRequestUpgrader, RequestUpgrader>()`, and `AddOptions<RequestUpgradeOptions>().ValidateOnStart()` with the validator.
6. `Diagnostics/RequestUpgradeLog.cs`: 14600 upgraded (Debug, source and target type names), 14601 upgrade failed (Warning, error code).
7. `src/Encina/Diagnostics/EventIdRanges.cs` (`MessagingRequestUpgrade = (14600, 14649)`), the registry rows, `EncinaEventIdAllocationTests.cs`, both `PublicAPI.Unshipped.txt` files, `.github/coverage-manifest/Encina.Messaging.json`, `changelog.d/307-request-upgrade.added.md`.
8. Tests: `tests/Encina.UnitTests/Messaging/RequestUpgrade/RequestUpgraderTests.cs` (chain, failing step, throwing step, no path, ambiguity and cycle stop the host start, DI with `ValidateOnBuild` and `ValidateScopes`), `tests/Encina.GuardTests/Messaging/RequestUpgrade/RequestUpgraderGuardTests.cs` (null request; null `services` on the registration; null constructor arguments of the upgrader, map and validator; a valid registration).

This pull request is 15 files: 6 production, 7 repository metadata (`EventIdRanges.cs`, block registry, allocation test, two PublicAPI files, manifest, changelog), 2 tests.

Targets:

| File | Targets | Justification |
| --- | --- | --- |
| `RequestUpgrader.cs` | unit 100, guard 20 | Guard tests reach the constructor and argument checks only |
| `RequestUpgradeMap.cs` | unit 100, guard 20 | As above |
| `RequestUpgradeServiceCollectionExtensions.cs` | unit 100, guard 30 | One null check and one valid registration |
| `Diagnostics/RequestUpgradeLog.cs` | unit 0, guard 0 | Source-generated logging, no hand-written logic |
| `EventIdRanges.cs` | unit 95 | Current manifest |
| `IRequestUpgrader.cs`, `RequestUpgradeErrorCodes.cs` | unit 0, guard 0 | Interface and constants, no executable code |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina.Messaging, .NET 10 / C# 14, pre-1.0, Railway Oriented Programming. #1221 provides
IMessageUpcaster<TFrom,TTo>. Issue #307; plan docs/plans/request-upcasting-implementation-plan-307.md.
Read the maintainer's answers to choices 1 to 4, 8 and 9 first.
TASK: Add IRequestUpgrader, the step map with its startup validator, registration, logs and the EventId range.
KEY RULES: no second upcaster interface; two steps from one type or a cycle fail the host start (choice 8 A);
every failure is a Left; cancellation propagates; no request content in logs; EventIds 14600-14601,
re-check docs/plans for claims first.
REFERENCE FILES: src/Encina.Messaging (after #1221), src/Encina/Diagnostics/EventIdRanges.cs
```

</details>

### Phase 2: Contract and property proof, metric and README (pull request 2)

<details>
<summary><strong>Tasks</strong></summary>

1. `tests/Encina.ContractTests/Messaging/RequestUpgraderContractTests.cs` (the real upgrader) and `tests/Encina.PropertyTests/Messaging/RequestUpgradePropertyTests.cs` (a chain always ends at a type no step starts from).
2. The counter `encina.messaging.request.upgrades` (tags source type, target type, outcome; tenant only with multi-tenancy) in `RequestUpgrader.cs`, with `MultiTenancyMarker` and `IRequestContextAccessor` as optional dependencies, and its unit and guard test edits.
3. `src/Encina.Messaging/README.md` example: register the pairs, upgrade at the adapter, then `Send`.
4. Manifest targets: `RequestUpgrader.cs` adds contract 70 and property 60.

This pull request is 7 files (contract test, property test, upgrader, unit test, guard test, README, manifest).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: issue #307 Phase 2; Phase 1 merged.
TASK: Add contract and property tests, the metric with its tenant tag rule, and the README example.
KEY RULES: ADR-054 naming, no _total, tenant tag only when multi-tenancy is registered.
REFERENCE FILES: src/Encina.Messaging/RequestUpgrade/RequestUpgrader.cs
```

</details>

### Phase 3: Documentation (pull request 3)

<details>
<summary><strong>Tasks</strong></summary>

1. Via `docs-writer`: `docs/features/request-upcasting.md` (register pairs, upgrade before `Send`, how it differs from the #243 behavior, authorization on the new type), its link in `docs/features/index.md`, and `docs/INVENTORY.md`.
2. An ADR recording the maintainer's answers to choices 1, 2 and 4, with its row in `docs/architecture/adr/index.md` (ADR number assigned when the ADR pull request opens).
3. `tests/Encina.LoadTests/Messaging/RequestUpgrade/RequestUpgrade.md` and `tests/Encina.BenchmarkTests/Messaging/RequestUpgrade/RequestUpgrade.md`: justifications (stateless, no shared state, a delegate call per step).

This pull request is 7 files and touches no `src/` file.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: issue #307 Phase 3; Phases 1 and 2 merged.
TASK: Write the guide, the ADR, the inventory entry and the two skip justifications.
KEY RULES: one Diataxis quadrant per page; every identifier verified in src/; no hand-typed figures.
REFERENCE FILES: docs/features/index.md, docs/INVENTORY.md, docs/architecture/adr/index.md
```

</details>

---

## Research

### Standards and Specifications

| Standard | Relevance | Where |
| --- | --- | --- |
| EIP Message Translator | Boundary with #243 | Design Choices 1 and 4 |
| ADR-001, ADR-006 | Failures are `Either` | Upgrader |
| ADR-062 | Error category | `Internal` codes |
| ADR-054 | Metric naming and tenant tag | Phase 2 |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
| --- | --- | --- |
| `IMessageUpcaster<TFrom,TTo>` | #1221 (planned) | The step contract |
| `IEncina.Send` | `src/Encina/` | Dispatch after upgrade |
| `IRequestContextAccessor`, `MultiTenancyMarker` | `src/Encina/` | Tenant tag |
| `IEventUpcaster` | `src/Encina.Marten/Versioning/` | Reference for the style |

### Event ID Allocation

| Package | Range | Notes |
| --- | --- | --- |
| `Encina.Messaging` | `MessagingRequestUpgrade` 14600-14649, ids 14600-14601 | First free 50-id slot of the Core and messaging tail after the plan claims on `main`; the #4993 plan records 14600-14649 as free and unreserved |

### Estimated File Count

| Category | Files | Notes |
| --- | --- | --- |
| Production, new | 6 | Interface, upgrader, map and validator, codes, registration, log |
| Production, modified | 1 | `EventIdRanges.cs` |
| Tests | 5 | Unit, guard, contract, property, allocation map |
| Docs and metadata | 12 | PublicAPI, manifest, changelog, README, registry, guide, index, inventory, ADR, ADR index, justifications |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10 / C# 14, pre-1.0, Railway Oriented Programming; persisted message upcasting is #1221,
request translation on Send is #243.

IMPLEMENTATION OVERVIEW: PR1 upgrader over typed upcaster steps, startup validation, logs; PR2 contract, property,
metric, README; PR3 guide, ADR, inventory, justifications.

KEY PATTERNS: explicit call before Send; no second upcaster interface; per-pair registration; every failure a Left;
opt-in with TryAdd.

REFERENCE FILES: docs/plans/stable-message-type-names-implementation-plan-1221.md,
docs/plans/message-translator-implementation-plan-243.md, src/Encina.Messaging
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
| --- | --- | --- | --- |
| 1 | Caching | ❌ | The upgraded type is the one dispatched, so cache keys follow it; version-aware HTTP keys are #4845 |
| 2 | OpenTelemetry | ✅ | Upgrade counter in Phase 2, tenant tag only with multi-tenancy |
| 3 | Structured Logging | ✅ | 14600-14601, type names and codes only |
| 4 | Health Checks | ❌ | No dependency |
| 5 | Validation | ✅ | The upgraded request is validated by the pipeline when sent |
| 6 | Resilience | ❌ | In-process transform |
| 7 | Distributed Locks | ❌ | Stateless |
| 8 | Transactions | ❌ | No data change |
| 9 | Idempotency | ❌ | The inbox key is the caller's, set before the upgrade |
| 10 | Multi-Tenancy | ✅ | Tenant tag on the metric; upcasters receive no tenant data. Per-tenant version policies, which the issue defers, are not planned here (#4845 covers HTTP versions only) |
| 11 | Module Isolation | ❌ | Module versioning is #366 |
| 12 | Audit Trail | ❌ | The issue defers a version migration audit; no plan owns it for request types, and #4845 audits HTTP versions only |

## Prerequisites & Dependencies

| Item | Kind | Needed by |
| --- | --- | --- |
| #1221 Phase 1 (pull request A1) | Blocks | All phases |
| #243 | Related | Translation of request types on `Send` |
| #192, #348 | Related | HTTP versioning |

## Next Steps

1. The maintainer answers D1, D2, D3 and choices 4, 8, 9 and 10, and the issue is amended for the dropped criteria.
2. Brief Phase 1 after #1221 pull request A1 merges.

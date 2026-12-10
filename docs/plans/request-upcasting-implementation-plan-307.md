# Implementation Plan: Upgrading old request versions with the message upcaster chain

> **Issue**: [#307](https://github.com/dlrivada/Encina/issues/307)
> **Type**: Feature
> **Verified against**: origin/main `04ff8106a` (2026-12-10)
> **Complexity**: Low (2 phases, 2 pull requests of at most 14 files)
> **Estimated Scope**: about 200 lines of production code and 600 lines of tests and documentation

---

## Summary

The issue asks to upgrade old request versions to the current one before the handler runs. Most of it is owned elsewhere:

| Part of the issue | Owner |
| --- | --- |
| HTTP version strategies, routing, deprecation headers, `IApiVersionContext` | #192, #348 (plans on `main`) |
| Persisted payloads, their chained upcasters `IMessageUpcaster<TFrom,TTo>`, versioned type names | #1221 (plan on `main`), #134 |
| Event upcasting | `Encina.Marten` (`IEventUpcaster`) |
| Translate one request type into another and re-dispatch it, composed by the caller | #243 (plan on `main`) |
| Version-aware caching, tenant version policies, deprecated-version audit | #4845 |
| Module versioning | #366 |

What no plan covers: **upgrading an in-memory request object along a chain** (v1 to v2 to v3) for requests that arrive from transports, hubs, gRPC or application code, without composing the chain by hand. This plan adds that on top of the #1221 upcasters. A pipeline behavior cannot do it, because `RequestHandlerCallback<TResponse>` takes no request. Affected packages: `Encina.Messaging`, `Encina` (EventId range). Provider category: none.

---

## Design Choices

<details>
<summary><strong>1. Whether a separate request versioning feature is still wanted (Dilemma D1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Close as covered: HTTP endpoints (#192, #348) map old contracts, persisted messages use #1221/#134** | No code | Old contracts from transports, hubs and gRPC need hand-composed translators (#243) |
| **B) A small upgrader that walks the upcaster chain, called before dispatch** | One mapping for every entry point; reuses #1221 | Another public interface |
| **C) The full original scope, with deprecation attribute, metrics and analyzer** | Versioning becomes a headline capability | Large; the analyzer is a separate effort |

### Chosen Option: **B — narrow upgrader** (recommended, pending the maintainer)

### Rationale

- A wins when every old contract enters through HTTP or storage. B wins when old contracts also arrive from other sources. C wins when versioned requests are a headline capability of 1.0.
- **Class:** Dilemma

</details>

<details>
<summary><strong>2. Where the upgrade runs (Dilemma D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) An explicit call before `Send`** | Transparent; no cost for other requests | Every entry point calls it |
| **B) A dispatch step inside `Encina` that upgrades before the pipeline** | Callers need not know a request is old | #243 already re-dispatches translated requests; this adds a second hidden mechanism in core dispatch |

### Chosen Option: **A — explicit call** (recommended, pending the maintainer)

### Rationale

- A wins for transport and hub adapters, which are the places that receive old shapes and can call it once. B wins when callers must not know a request is old, and then the #243 behavior is the mechanism to extend.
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

- C wins when chains follow types, as they do in the #1221 and Marten upcasters. A wins when callers need the latest version number. B wins when one type carries several payload versions. D wins when most versioned requests are also persisted. Option D is an addition found while reading the #1221 plan.
- **Class:** Dilemma

</details>

<details>
<summary><strong>4. Which engine and package</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) `Encina.Messaging`, reusing `IMessageUpcaster<TFrom,TTo>` and the chain rules of #1221** | One upcaster contract for stored and live shapes | Requests that never persist still depend on the messaging package |
| **B) Core `Encina` with its own `IRequestUpcaster<TFrom,TTo>`** | No messaging reference | A second interface with the same shape |
| **C) Reuse the translators of #243** | One transformation contract | The chain is composed by hand under #243's recommended choice |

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
| **A) Only when the application registers it** | No cost for others | One call to add |
| **B) Always on with messaging** | No setup | A service nobody asked for |

### Chosen Option: **A — opt-in**

### Rationale

- Every feature is opt-in.
- **Class:** Settled
- **Settled by:** AGENTS.md section 1 (pay-for-what-you-use)

</details>

<details>
<summary><strong>6. A missing or failing upcaster</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) A `Left`: `request_upgrade.no_path` when no chain reaches the target, the upcaster's own `Left` when a step fails** | The request is never dispatched half-converted | A startup check is needed to catch gaps early |
| **B) Return `default` or the old object** | No error | The handler runs with wrong data (the issue's sample did this) |

### Chosen Option: **A — a Left**

### Rationale

- Errors are results. The code uses `ErrorCategory.Internal`: a missing link is a wiring fault.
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

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Two upcasters from one type, or a cycle, fail at startup** | Deterministic chains | A registration error stops the host |
| **B) Pick a path at run time** | Starts anyway | The result depends on registration order |

### Chosen Option: **A — fail at startup**

### Rationale

- A silent choice between two paths is a data change nobody asked for.
- **Class:** Settled
- **Settled by:** AGENTS.md section 3 (registration completeness proven with `ValidateOnBuild`; fail closed)

</details>

---

## Implementation Phases

### Phase 1: Upgrader and registration (pull request 1, after #1221 Phases 1 and 3)

<details>
<summary><strong>Tasks</strong></summary>

In `src/Encina.Messaging/RequestUpgrade/`, namespace `Encina.Messaging.RequestUpgrade`:

1. `IRequestUpgrader.cs`: `Either<EncinaError, TTarget> Upgrade<TTarget>(object request) where TTarget : class` and `Either<EncinaError, object> UpgradeToLatest(object request)` (latest means no registered upcaster starts from the type).
2. `RequestUpgrader.cs`: `internal sealed class` over the chain map built from the registered `IMessageUpcaster<,>` services (the resolution #1221 provides), with `ILogger<RequestUpgrader>`; an object that needs no upgrade is returned as is.
3. `RequestUpgradeErrorCodes.cs`: `request_upgrade.no_path`, `request_upgrade.cycle`.
4. `RequestUpgradeServiceCollectionExtensions.cs`: `AddEncinaRequestUpgrades(this IServiceCollection services)` with `TryAddSingleton`, validating cycles and ambiguity at startup.
5. `Diagnostics/RequestUpgradeLog.cs`: 14650 upgraded (Debug, source and target type names), 14651 upgrade failed (Warning, error code).
6. `src/Encina/Diagnostics/EventIdRanges.cs` (`MessagingRequestUpgrade = (14650, 14699)`), the registry rows, `EncinaEventIdAllocationTests.cs`, both `PublicAPI.Unshipped.txt` files, `.github/coverage-manifest/Encina.Messaging.json`, `changelog.d/307-request-upgrade.added.md`.
7. Tests: `tests/Encina.UnitTests/Messaging/RequestUpgrade/RequestUpgraderTests.cs` (chain, failing step, no path, DI with `ValidateOnBuild` and `ValidateScopes`), `tests/Encina.GuardTests/Messaging/RequestUpgrade/RequestUpgraderGuardTests.cs` (null request, null services).

This pull request is 14 files. Targets: `RequestUpgrader.cs` unit 100, guard 30; the registration unit 100, guard 60; interface and constants 0.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina.Messaging, .NET 10 / C# 14, pre-1.0, Railway Oriented Programming. #1221 provides
IMessageUpcaster<TFrom,TTo> and chain resolution for persisted payloads. Issue #307; plan
docs/plans/request-upcasting-implementation-plan-307.md.
TASK: Add IRequestUpgrader, its implementation, registration, logs and the EventId range.
KEY RULES: reuse the #1221 chain, no second upcaster interface; cycles and two paths fail at startup; every failure
is a Left; no request content in logs; EventIds 14650-14651, re-check docs/plans for claims first.
REFERENCE FILES: src/Encina.Messaging (after #1221), src/Encina/Diagnostics/EventIdRanges.cs
```

</details>

### Phase 2: Contract and property proof, metric and README (pull request 2)

<details>
<summary><strong>Tasks</strong></summary>

1. `tests/Encina.ContractTests/Messaging/RequestUpgraderContractTests.cs` (the real upgrader) and `tests/Encina.PropertyTests/Messaging/RequestUpgradePropertyTests.cs` (a chain always ends at a type no upcaster starts from).
2. The counter `encina.messaging.request.upgrades` (tags source type, target type, outcome; tenant only with multi-tenancy) in `RequestUpgrader.cs`, with `MultiTenancyMarker` and `IRequestContextAccessor` as optional dependencies, and its unit and guard test edits.
3. `src/Encina.Messaging/README.md` example: upgrade at the transport adapter, then `Send`. Manifest targets: `RequestUpgrader.cs` contract 70, property 60 (about 8 files).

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

---

## Research

### Standards and Specifications

| Standard | Relevance | Where |
| --- | --- | --- |
| EIP Message Translator | Boundary with #243 | Design Choice 4 |
| ADR-001, ADR-006 | Failures are `Either` | Upgrader |
| ADR-062 | Error category | `Internal` codes |
| ADR-054 | Metric naming and tenant tag | Phase 2 |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
| --- | --- | --- |
| `IMessageUpcaster<TFrom,TTo>` | #1221 (planned) | The chain |
| `IEncina.Send` | `src/Encina/` | Dispatch after upgrade |
| `IRequestContextAccessor`, `MultiTenancyMarker` | `src/Encina/` | Tenant tag |
| `IEventUpcaster` | `src/Encina.Marten/Versioning/` | Reference for the style |

### Event ID Allocation

| Package | Range | Notes |
| --- | --- | --- |
| `Encina.Messaging` | `MessagingRequestUpgrade` 14650-14699, ids 14650-14651 | `Messaging` 11550-11749 holds sibling claims; first 50-id slot after every claim up to 14649 in `docs/plans` and the open plan heads |

### Estimated File Count

| Category | Files | Notes |
| --- | --- | --- |
| Production, new | 5 | Interface, upgrader, codes, registration, log |
| Production, modified | 1 | `EventIdRanges.cs` |
| Tests | 5 | Unit, guard, contract, property, allocation map |
| Docs and metadata | 6 | PublicAPI, manifest, changelog, README, registry |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10 / C# 14, pre-1.0, Railway Oriented Programming; persisted message upcasting is #1221.

IMPLEMENTATION OVERVIEW: PR1 upgrader over the #1221 chain, registration, logs; PR2 contract, property, metric, README.

KEY PATTERNS: explicit call before Send; no second upcaster interface; every failure a Left; opt-in with TryAdd.

REFERENCE FILES: docs/plans/stable-message-type-names-implementation-plan-1221.md,
docs/plans/message-translator-implementation-plan-243.md, src/Encina.Messaging
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
| --- | --- | --- | --- |
| 1 | Caching | ❌ | Version-aware caching is #4845 |
| 2 | OpenTelemetry | ✅ | Upgrade counter in Phase 2, tenant tag only with multi-tenancy |
| 3 | Structured Logging | ✅ | 14650-14651, type names and codes only |
| 4 | Health Checks | ❌ | No dependency |
| 5 | Validation | ✅ | The upgraded request is validated by the pipeline when sent |
| 6 | Resilience | ❌ | In-process transform |
| 7 | Distributed Locks | ❌ | Stateless |
| 8 | Transactions | ❌ | No data change |
| 9 | Idempotency | ❌ | The inbox key is the caller's, set before the upgrade |
| 10 | Multi-Tenancy | ✅ | Tenant tag on the metric; upcasters receive no tenant data |
| 11 | Module Isolation | ❌ | Module versioning is #366 |
| 12 | Audit Trail | ❌ | Deprecated-version audit is #4845 |

## Prerequisites & Dependencies

| Item | Kind | Needed by |
| --- | --- | --- |
| #1221 | Blocks | Both phases |
| #243 | Related | Translation of request types |
| #192, #348 | Related | HTTP versioning |

## Next Steps

1. The maintainer answers D1, D2, D3 and choice 4.
2. Brief Phase 1 after #1221 merges.

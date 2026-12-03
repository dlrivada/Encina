# Implementation Plan: Per-invocation identity for SignalR hub calls (F2 of #1705)

> **Issue**: [#3367](https://github.com/dlrivada/Encina/issues/3367)
> **Type**: Feature (labels: `enhancement`, `area-realtime`, `area-security`, `area-authorization`, `p1-recommended`)
> **Milestone**: v0.14.0 — Hardening
> **Depends on**: none open. `IRequestContextScopeFactory`, the anonymous connection marker (#1705) and the hub allow-list (#3677) are on `main`.
> **Complexity**: Medium (3 phases, 3 pull requests, no database code)

**Premise corrections against today's code**

1. The hub no longer executes any resolvable type for anonymous visitors: `EncinaHub` runs only host-registered types, and only for authenticated callers unless registered with `allowAnonymous: true` (`src/Encina.SignalR/MediatorHub.cs`, #3677). The dispatched request still runs anonymous, so gated request types are denied.
2. `IRequestContext` has no deadline member, so there is no deadline to carry.
3. `RunInboundAsync` already builds the `RequestIdentity`; neither `RequestContext` nor a new construction path in core is needed.
4. GraphQL subscriptions do not exist in `Encina.GraphQL` (`EncinaGraphQLOptions.EnableSubscriptions` only selects a not-implemented error), and Encina has no raw WebSocket endpoint. Both are out of scope; application code already opts in with `HttpContext.CreateInboundRequestInfo()` and `RunInboundAsync`.
5. `ITenantContext` (issue matrix) does not exist; multi-tenancy is signalled by `MultiTenancyMarker` and the tenant travels in `IRequestContext.TenantId`.
6. The filter cannot know which request types require a principal or a tenant; it opens the scope and the gates deny.
7. The issue's span attribute `identity.user` would put personal data in telemetry; only the identity kind is recorded.

---

## Summary

A hub filter in `Encina.SignalR` opens one inbound identity scope per hub invocation from `HubCallerContext.User`, so `IEncina.Send`, `Publish` and `Stream` inside the hub method see the caller's `RequestIdentity` and tenant, and every gate (authorization, ABAC, audit actor, tenancy) behaves as on HTTP. Streamed items of a returned `IAsyncEnumerable<T>` each run in their own scope.

**Scope**: about 300 lines of production code and 700 of tests. **Affected packages**: `Encina.SignalR`, `Encina.OpenTelemetry` (source and meter registration). **Provider category**: none.

---

## Design Choices

<details>
<summary><strong>1. Mechanism: a hub filter registered by <code>AddEncinaSignalR</code></strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `IHubFilter` registered once by `AddEncinaSignalR`** | Wraps every invocation, including custom methods of derived hubs; no code in the application | A new registration |
| **B) Scope inside `EncinaHub.SendCommand`/`SendQuery`/`PublishNotification`** | No filter | Custom hub methods stay anonymous |
| **C) Let `UseEncinaContext()` bind the connection's identity** | No change in SignalR | The identity would outlive the request that opened the connection, which #1705 removed on purpose |

### Chosen Option: **A**

### Rationale

The scope-shape decision of #1705 names this design: a hub filter that calls `RunInboundAsync` per invocation. The filter is internal and registered through one `IConfigureOptions<HubOptions>` added with `TryAddEnumerable`, so calling `AddEncinaSignalR` twice does not add it twice (a second filter would open a scope inside a scope and be refused with a scope conflict).

Class: Settled
Settled by: #1705 (`docs/plans/request-identity-phase2-scope-shape-1705.md`, "an F2 hub filter calls `RunInboundAsync` per hub invocation")

</details>

<details>
<summary><strong>2. Scope entry point: the public <code>IRequestContextScopeFactory.RunInboundAsync</code></strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Public `RunInboundAsync`** | No new `InternalsVisibleTo`; the path #1705 names for F2 | Logs EventId 10075 at Information for each invocation |
| **B) Internal `RunHostInboundAsync`** (used by the HTTP middleware and Blazor) | Debug-level log | Requires `InternalsVisibleTo` for `Encina.SignalR`, against the #1705 allocation |

### Chosen Option: **A**

### Rationale

The #1705 plan assigns the public member to the F2 hub filter and the internal twin to the middleware and Blazor. The log volume is documented; the logging category can be filtered.

Class: Settled
Settled by: #1705 (`docs/plans/security-context-population-implementation-plan-1705.md`, Design 3, "application code: SSE opt-in (D2), F2 hub filter")

</details>

<details>
<summary><strong>3. A refused scope: the method is not invoked and the client gets the error code only</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Throw `HubException` whose message is the error code** | Works for any method signature; fail closed; no claim value or message leaks | Custom methods surface an exception, not a result object |
| **B) Run the method anonymous** | Never breaks a call | An ambiguous identity (conflicting tenant claims) becomes a silent anonymous call |
| **C) Return the `EncinaHub` error object** | Matches `SendCommand` | Wrong return type for every other method |

### Chosen Option: **A**

### Rationale

`UseEncinaContext()` answers the same refusals with 403 or 500 without running the pipeline. A principal that is not authenticated is not a refusal: it opens the anonymous scope and the gates deny.

Class: Settled
Settled by: AGENTS.md section 3 (gates fail closed; `EncinaError.Message` never leaves)

</details>

<details>
<summary><strong>4. The connection's idempotency key is never copied</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) No idempotency key from the connection request** | Each invocation is its own operation | A hub client cannot supply a key this way |
| **B) Copy the header of the request that opened the connection** | Reuses `InboundRequestInfo` fully | Every command of the connection carries the same key: the inbox would answer all of them with the first response |

### Chosen Option: **A**

### Rationale

B is a correctness defect with `InboxPipelineBehavior`.

Class: Settled
Settled by: AGENTS.md section 6, function 9 (idempotency); #1705 (one scope per unit of work)

</details>

<details>
<summary><strong>5. Streaming methods: one scope per item of a returned <code>IAsyncEnumerable&lt;T&gt;</code></strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Wrap the returned enumerable: each `MoveNextAsync` runs inside its own inbound scope** | Items see the identity; scope per unit of work | Reflection over `T`, cached per type; one scope and one log per item |
| **B) Leave streams anonymous** | No code | F2 includes streamed items; a protected stream query is always denied |

### Chosen Option: **A**

### Rationale

SignalR enumerates the stream after the filter has returned, so the invocation scope is already closed. A `ChannelReader<T>` has its producer started inside the method: the producer outlives the scope and reads anonymous (fail closed); it opens its own scope with `RunInboundAsync`. This limit is documented and pinned by a test.

Class: Settled
Settled by: #1705 (F2 includes streamed items; `IRequestContextScopeFactory` requires streams to be consumed inside the work delegate)

</details>

<details>
<summary><strong>6. Telemetry carries no identity values</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Span and counter with hub name, method name, identity kind, outcome and error code** | No personal data in telemetry | Correlating to a user needs the audit trail |
| **B) Add user and tenant ids as span attributes** | Easier debugging | Personal data in traces |

### Chosen Option: **A**

### Rationale

The audit trail, not telemetry, records who did what.

Class: Settled
Settled by: AGENTS.md section 3; SPEC-002 DEC-006

</details>

<details>
<summary><strong>7. Which hubs get the identity</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Every hub of the application** | A plain `Hub` that injects `IEncina` works too: one rule, no silent anonymous calls | `AddEncinaSignalR` changes the behavior of hubs that do not derive from `EncinaHub` (a refused identity now rejects their calls) |
| **B) Only hubs derived from `EncinaHub`** | Third-party hubs are untouched | An application hub that uses `IEncina` without deriving from `EncinaHub` stays anonymous and every gate denies |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

`UseEncinaContext()` applies to every HTTP request, not only to Encina endpoints.

Class: Dilemma

</details>

<details>
<summary><strong>8. Tenant and client metadata: claim only, or reuse the HTTP options</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The filter builds `InboundRequestInfo` itself: principal, correlation, IP address, user agent; the tenant comes from the claim only** | No new package dependency | A deployment whose gateway sets the tenant header gets no tenant on hub calls (tenancy gates deny) |
| **B) `Encina.SignalR` references `Encina.AspNetCore` and uses `CreateInboundRequestInfo()`** | Same header names and `TrustTenantIdHeader` switch as HTTP | SignalR users pull `Encina.AspNetCore` and its references (DPIA, data residency, ID generation, audit) |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

A fails closed in the header-only deployment. Neither option restores a tenant resolved from the route or subdomain, which `CreateInboundRequestInfo` also loses. The tenant header is never copied under A.

Class: Dilemma

</details>

<details>
<summary><strong>9. Connection lifecycle callbacks</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Also wrap `OnConnectedAsync` and `OnDisconnectedAsync`** | A hub that adds the connection to tenant or user groups through a query works | A refused identity aborts the connection; one more scope per connect |
| **B) Only invocations** | Smallest change | A protected query in `OnConnectedAsync` is denied |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

`IHubFilter` exposes both callbacks and the #1705 scope shape is designed for them.

Class: Dilemma

</details>

<details>
<summary><strong>10. Role changes on a long-lived connection</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Use `Context.User` as it is on each invocation; document `CloseOnAuthenticationExpiration` for expiry** | No new abstraction; the ASP.NET Core model | A revoked role stays until the connection closes |
| **B) An optional principal revalidator called before each invocation** | Revocation takes effect at once (a clinician removed from a case) | New public abstraction; a lookup per invocation; must fail closed |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

B can be added later without changing A.

Class: Dilemma

</details>

<details>
<summary><strong>11. Correlation id of an invocation</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A new one per invocation (the current activity id, else a new GUID)** | Audit rows of two commands are distinct operations | A connection's calls are not joined by one id |
| **B) The correlation header of the request that opened the connection** | Matches the Blazor circuit, whose activities share the circuit's id | Hours of unrelated commands share one id |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

A leaves `InboundRequestNormalizer` to produce the id.

Class: Dilemma

</details>

---

## Implementation Phases

### Phase 1: Filter, registration and telemetry (PR 1, 12 files)

<details>
<summary>Tasks</summary>

1. New `src/Encina.SignalR/EncinaHubIdentityFilter.cs` (internal sealed, `IHubFilter`): constructor `(IRequestContextScopeFactory, ILogger<EncinaHubIdentityFilter>)`; `InvokeMethodAsync` builds `new InboundRequestInfo(invocationContext.Context.User, CorrelationId: null, IpAddress, UserAgent)` (from `Context.GetHttpContext()`, when present) and runs `next` inside `RunInboundAsync` with `Context.ConnectionAborted`; a `Left` throws `HubException(code)`; lifecycle callbacks per choice 9. An exception from the method propagates unchanged. Helpers keep CRAP <= 10.
2. New `src/Encina.SignalR/SignalRDiagnostics.cs`: `ActivitySource` and `Meter` `Encina.SignalR`; span `encina.signalr.invocation` (`hub.name`, `hub.method`, `encina.identity.kind`, `error.type`); counter `encina.signalr.invocations` (tags `outcome`, `encina.identity.kind`).
3. `Log.cs`: 4615 (Debug, invocation refused: hub, method, code).
4. `ServiceCollectionExtensions.cs`: `AddEncinaSignalR` calls `services.AddEncinaRequestIdentity()`, `TryAddSingleton<EncinaHubIdentityFilter>()` and `TryAddEnumerable` of an internal `IConfigureOptions<HubOptions>` (in the filter file) that adds the filter first.
5. `src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs`: `AddSource("Encina.SignalR")`, `AddMeter("Encina.SignalR")`.
6. New `src/Encina.SignalR/README.md` (the package has none), `.github/coverage-manifest/Encina.SignalR.json`, `Encina.OpenTelemetry.json`, changelog fragment `changelog.d/3367-signalr-identity.security.md`.
7. Tests: `tests/Encina.UnitTests/SignalR/EncinaHubIdentityFilterTests.cs` (user, anonymous, refused, ambient connection marker, method exception, double registration), `ServiceCollectionExtensionsTests.cs` (`ValidateOnBuild` and `ValidateScopes`, filter registered once), `tests/Encina.GuardTests/SignalR/SignalRGuardTests.cs` (constructor and `InvokeMethodAsync` null arguments, one accepted and one refused call).

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: src/Encina.SignalR dispatches hub calls anonymous: UseEncinaContext() runs connection requests under the anonymous connection marker, and nothing opens a per-invocation scope.
TASK: Add the internal EncinaHubIdentityFilter, SignalRDiagnostics, the idempotent registration in AddEncinaSignalR and the OpenTelemetry source/meter.
KEY RULES: use IRequestContextScopeFactory.RunInboundAsync, never RunHostInboundAsync; never copy an idempotency key; refusal = HubException(code), method not invoked; no identity values in logs or telemetry; EventId 4615 (EventIdRanges.SignalR); a scope-conflict test with the filter added twice; CRAP <= 10; no new public API.
REFERENCE FILES: src/Encina/Identity/IRequestContextScopeFactory.cs; InboundRequestInfo.cs; RequestContextScopeFactory.cs; src/Encina.AspNetCore/EncinaContextMiddleware.cs; src/Encina.AspNetCore.Blazor/RequestIdentityCircuitHandler.cs; tests/Encina.UnitTests/AspNetCore/ConnectionFlowIdentityTests.cs.
```

</details>

---

### Phase 2: Streamed items (PR 2, 6 files)

<details>
<summary>Tasks</summary>

1. New `src/Encina.SignalR/HubStreamIdentity.cs` (internal): wraps a returned `IAsyncEnumerable<T>` (the generic wrapper is built once per `T` and cached in a `ConcurrentDictionary`), running each `MoveNextAsync` inside `RunInboundAsync`; a `Left` ends the stream with `HubException(code)`; disposal and cancellation are forwarded.
2. `EncinaHubIdentityFilter.cs`: apply the wrapper to the result of `next`. `ChannelReader<T>` results pass through.
3. `Log.cs`: 4616 (Warning, stream item scope refused: code).
4. Unit tests `HubStreamIdentityTests.cs` (identity per item, refusal, cancellation, disposal, `ChannelReader` producer anonymous), manifest, changelog fragment.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Phase 1 merged. SignalR enumerates a returned IAsyncEnumerable<T> after the filter returned, so items run anonymous.
TASK: Add the per-item scope wrapper and apply it in the filter.
KEY RULES: one scope per item; no scope held between items; EventId 4616; never swallow an exception of the inner enumerator.
REFERENCE FILES: src/Encina.SignalR/EncinaHubIdentityFilter.cs; src/Encina/Identity/RequestContextScopeFactory.cs.
```

</details>

---

### Phase 3: End-to-end tests, targets and documentation (PR 3, 6 files)

<details>
<summary>Tasks</summary>

1. `tests/Encina.IntegrationTests/Encina.IntegrationTests.csproj`: reference `Encina.SignalR` and the `Microsoft.AspNetCore.SignalR.Client` package (already in `Directory.Packages.props`).
2. New `tests/Encina.IntegrationTests/SignalR/HubIdentityEndToEndTests.cs` (`[Trait("Category", "Integration")]`, real Kestrel host, no Docker, so no database collection): authenticated call to a protected command succeeds with the user and tenant claim; anonymous is denied; conflicting tenant claims are refused; long polling and WebSockets; a streamed query; with and without `UseEncinaContext()`; two invocations get two correlation ids.
3. Via `docs-writer`: `src/Encina.SignalR/README.md` (ordering, `CloseOnAuthenticationExpiration`, `ChannelReader` limit, tenant source), a note in `src/Encina.AspNetCore/README.md` on the connection marker, `docs/features/abac/reference/errors.md` entry-point table.
4. Add the `integration` targets of the filter and the stream adapter to `.github/coverage-manifest/Encina.SignalR.json`, then measure with `coverage-report.cs`.

**Per-file, per-flag targets** (current manifest in brackets; each reached by tests of its own PR, and the `integration` ones added by PR 3 together with the integration suite):

| File | Targets after this plan | Justification |
|------|-------------------------|---------------|
| `Encina.SignalR/EncinaHubIdentityFilter.cs` (new) | unit 95, guard 70, integration 70 | Unit covers every branch; guard calls the constructor and both invocation paths (`InternalsVisibleTo` for `Encina.GuardTests` exists); the integration suite drives it |
| `Encina.SignalR/HubStreamIdentity.cs` (new) | unit 95, guard 0, integration 60 | Internal generic adapter reached only through the filter; the stream behavior is a unit and integration concern |
| `Encina.SignalR/SignalRDiagnostics.cs` (new) | unit 90, guard 50 | Listener tests read the span and counter; the guard calls run the recording path |
| `Encina.SignalR/ServiceCollectionExtensions.cs` [unit 95, guard 80] | unit 95, guard 80 | The new lines run in the existing registration tests |
| `Encina.SignalR/Log.cs` [unit 0] | unit 0 | Source-generated delegates |
| `Encina.OpenTelemetry/ServiceCollectionExtensions.cs` [unit 90, guard 35] | unit 90, guard 35 | Two registration lines inside the existing registration |

The package-level `guard: 0` of `Encina.SignalR` (its justification cites #3804) is unaffected.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Phases 1-2 merged.
TASK: Add the Kestrel + SignalR client integration tests, the docs and the manifest verification.
KEY RULES: no Thread.Sleep; dynamic port; the principal comes from a test authentication handler; docs go through docs-writer.
REFERENCE FILES: tests/Encina.UnitTests/AspNetCore/ConnectionFlowIdentityTests.cs; src/Encina.SignalR/README.md.
```

</details>

---

## Research

### Standards and specifications

| Source | Relevance |
|--------|-----------|
| SPEC-002 DEC-006 | Gates fail closed |
| #1705 plan, F2 | Hub filter, streamed items, role changes |
| ASP.NET Core hub filters (`IHubFilter`) | `InvokeMethodAsync`, `OnConnectedAsync`, `OnDisconnectedAsync` |

### Existing Encina infrastructure to leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `IRequestContextScopeFactory.RunInboundAsync` | `src/Encina/Identity/` | Opens the per-invocation scope |
| `InboundRequestInfo` | same | Normalizes client values |
| `AddEncinaRequestIdentity` | `src/Encina/Identity/RequestIdentityServiceCollectionExtensions.cs` | Registration completeness |
| Connection marker | `src/Encina.AspNetCore/EncinaContextMiddleware.cs` | Permits one inbound scope per invocation |
| Hub allow-list | `src/Encina.SignalR/SignalROptions.cs` | Unchanged; still gates which types run |

### Event ID Allocation

| Package | Range | Ids | Notes |
|---------|-------|-----|-------|
| `Encina.SignalR` | `EventIdRanges.SignalR` (4600-4649) | 4615-4616 | Used today: 4600-4614; no claim found in `docs/plans`. The block moves to 40500-40549 in #4007 TR-2: if that lands first, use the translated ids. |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| New production files | 3 | filter, stream adapter, diagnostics |
| Modified production files | 4 | registration, logs, OpenTelemetry registration, csproj of tests |
| Tests | 5 | unit, guard, integration |
| Docs, manifest, changelog | ~7 | across the 3 PRs |

---

## Combined AI Agent Prompts

<details>
<summary>Full combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina, .NET 10 / C# 14. #1705 gives every entry point a RequestIdentity; SignalR hub invocations are the missing one.

IMPLEMENTATION OVERVIEW: (1) internal IHubFilter that opens RunInboundAsync per invocation, registered once by AddEncinaSignalR, with span, counter and a log; (2) per-item scope for streamed results; (3) Kestrel integration tests and docs. Three PRs.

KEY PATTERNS: fail closed (HubException with the code only); no identity values in logs or telemetry; no idempotency key from the connection; EventIds 4615-4616; per-file targets from Phase 3; choices 7-11 are Dilemmas the maintainer answers before briefing.

REFERENCE FILES: src/Encina.SignalR/*.cs; src/Encina/Identity/*.cs; src/Encina.AspNetCore/EncinaContextMiddleware.cs; src/Encina.AspNetCore.Blazor/RequestIdentityCircuitHandler.cs.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | The filter reads nothing cacheable |
| 2 | OpenTelemetry | ✅ | Span and counter `Encina.SignalR`, registered in `Encina.OpenTelemetry` |
| 3 | Structured Logging | ✅ | 4615-4616; the factory already logs 10067 and 10075 |
| 4 | Health Checks | ❌ | No dependency to check; `SignalRHealthCheck` is unchanged |
| 5 | Validation | ❌ | Request validation is unchanged; client metadata is normalized by `InboundRequestNormalizer` |
| 6 | Resilience | ❌ | No external call |
| 7 | Distributed Locks | ❌ | No shared state |
| 8 | Transactions | ❌ | Handlers keep their own transaction behavior |
| 9 | Idempotency | ✅ | The connection's idempotency key is not copied (choice 4) |
| 10 | Multi-Tenancy | ✅ | Tenant claim reaches `IRequestContext.TenantId`; choice 8 decides the header |
| 11 | Module Isolation | ❌ | Module context is set by the module pipeline, not by the entry point |
| 12 | Audit Trail | ✅ | The audit actor is the invocation's identity, verified by the integration test |

---

## Prerequisites & Dependencies

- No open prerequisite. #1705 stays open as the umbrella; #194 (proposed SignalR package) keeps its own "context propagation" task, which this plan covers for identity, tenant and correlation.
- #3368 covers identity on bridged gRPC and GraphQL calls; #3366 removes the unread `SignalROptions.AuthorizationPolicy`.
- #4007 TR-2 may move the EventId block.
- Risk: an application that already opens its own scope in a hub filter is refused with a scope conflict; the README says to remove it.

## Next Steps

1. Adversarial review of this plan, then the maintainer answers choices 7-11 when work starts.
2. Brief PR 1.

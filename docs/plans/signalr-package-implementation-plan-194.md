# Implementation Plan: Encina.SignalR real-time communication package

> **Issue**: [#194](https://github.com/dlrivada/Encina/issues/194)
> **Type**: Feature (labels: `enhancement`, `area-realtime`, `area-messaging`, `p1-recommended`, `status:proposal`)
> **Milestone**: v0.18.0 — Integration & Platform Capabilities
> **Status**: **BLOCKED by [#3377](https://github.com/dlrivada/Encina/issues/3377)** (spike: product shape, failure semantics of the push, scale-out; `needs-decision`). No phase below may be briefed before the maintainer answers choices 1 to 3.
> **Complexity**: Medium (4 phases, 4 pull requests, no database code)

**Premise corrections against today's code** (`origin/main` 6e779becf)

1. The package exists in `src/Encina.SignalR`; "documented but missing" is no longer true. `ROADMAP.md:658` still says "documented but not implemented" while `docs/INVENTORY.md` marks it complete.
2. `EncinaHub` (file `MediatorHub.cs`) no longer executes any named type: it runs only host-registered types, deny-all by default, authenticated unless `allowAnonymous: true` (#3677). The dispatched request still runs with no identity (#3367).
3. A `[BroadcastToSignalR]` notification with no targets is refused unless registered with `AllowBroadcastToAll` (#3678, EventId 4614). Delivery is still broken: the broadcaster resolves `IHubContext<Hub>`, so nothing arrives (#3371).
4. The broadcast handler is `SignalRBroadcastHandler<TNotification>` (file `SignalRNotificationBehavior.cs`), not a pipeline behavior.
5. `ISignalRNotificationBroadcaster` has only `BroadcastAsync`, returns `Task` and swallows every exception.
6. The option is `EnableNotificationBroadcast`; there is no `AutoJoinUserGroup`. Core members are `IEncina.Send` and `Publish`.
7. `EncinaHub.PublishNotification` discards the `Either` returned by `Publish`.
8. `SignalRHealthCheck` exists but nothing registers it (#3413). The package has no README.

**What owns each task of #194** (this plan does not re-plan work that already has an issue)

| Task in #194 | Today | Owner |
|--------------|-------|-------|
| Broadcaster implementation | Exists, delivers to nobody | #3371 (delivery), #3373 (personal data), #3374 (placeholders); push result and targeted sends: **this plan** |
| `EncinaHub` base class | Exists | Done by #3677; camelCase #3372; client error text #3370; error contract: **this plan** |
| Per-type authorization of inbound calls | Nothing (only authenticated or anonymous) | #2404 (open; slices #3677 and #3678 are done, this part has no slice issue yet); needs the identity of #3367. Not planned here |
| Group management with tenant isolation | Nothing | #3376 (spike, `needs-decision`) |
| `[BroadcastToSignalR]` | Exists | #3371, #3374, #3375 (registration), #3791 |
| Error handling mapped to `HubException` | Result envelope | **This plan** (choice 5), after #3370 |
| Context propagation | Nothing | #3367 (plan merged: `signalr-invocation-identity-implementation-plan-3367.md`) |
| Health check | Unregistered | #3413, #3375 |
| Unit and integration tests | Mock-level | #3378, #3790; tests of new behavior: **this plan** |
| Documentation with chat example | None | **This plan** (Phase 4), coordinated with #905 |

---

## Summary

The plan finishes what remains of #194 after the real-time bug and test issues: a push that reports its outcome, targeted sends to a user or a group, a defined client error contract for the inbound hub, real-host tests of the new behavior and a guide with a chat example. What survives of this depends on #3377.

**Scope**: about 350 lines of production code and 700 of tests. **Affected packages**: `Encina.SignalR`, `Encina.OpenTelemetry` (source and meter registration). **Provider category**: none. The database, caching and transport matrices do not apply to the code; how SignalR is classified in `AGENTS.md` section 5 is open in #3379.

**Dependence on #3377 (choice 1)**: no phase is independent of it, because option D (defer after 1.0) cancels all four. The phases of each option, in order:

| Option | Phases | Notes |
|--------|--------|-------|
| A (harden all) | 1, 2, 3 (error contract), 4 | Per-type authorization (#2404) must also land before the inbound hub counts as hardened |
| B (broadcast-only package) | A package-split PR first, then 1 and 2 in the new package, then 4 for the push side | The plan is re-planned after the decision: package name, file lists and where the inbound code lives are left open. Nothing is deleted on the strength of this plan, and Phase 3 is not run as written |
| C (remove inbound) | 1, 2, 3 (removal), 4 without hub calls | The inbound dispatch is deleted |
| D (defer) | none | SPEC-000 amendment instead |

---

## Design Choices

<details>
<summary><strong>1. Product shape of Encina.SignalR for 1.0 (#3377, D-1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Harden everything for 1.0**: inbound dispatch and push, with allow-list, per-type authorization, identity, tenancy, personal data handling and scale-out guidance | Browser clients call commands and queries through Encina, as #194 describes; the allow-list and authentication gate already exist (#3677) and identity is planned (#3367) | Largest scope (rated XL by the spike); many dependencies |
| **B) Split a broadcast-only package**, inbound dispatch a later opt-in | Wins when the real need is pushing events to browsers; inbound security work leaves the push package | A second package; inbound is built later or never |
| **C) Remove the inbound dispatch now**, keep `IHubContext` broadcasting | Wins when the smallest change and least risk matter | The commands-over-WebSocket story of #194 is lost; merged work (#3677) is deleted |
| **D) Defer the package after 1.0** with an exclusion in SPEC-000 section 6 | Wins when 1.0 capacity is needed elsewhere | Contradicts SPEC-000 DEC-009 unless the spec is amended; the existing package must be shipped or hidden |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

The deny-all allow-list is already merged and the identity design is written, so A costs less than when the spike was drafted (per-type authorization, #2404, is still to be built), and it is the only option that keeps #194's "bidirectional" purpose. B is better if no known application calls commands over the hub.

Class: Dilemma

</details>

<details>
<summary><strong>2. Failure semantics of a push (#3377, D-6)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Best-effort push, written as an ADR exception to `AGENTS.md` section 3**; the failure is returned to direct callers, logged and counted | Wins when the push is a UI refresh: an offline client must not make the outbox retry and re-run every other handler | Needs the written exception; a lost push is seen only in logs and metrics |
| **B) The handler returns `Left`**, so the outbox or caller retries | Wins when a missed push is a business failure | Duplicate pushes and re-run handlers; clients must be idempotent; an offline client still gets no error, because SignalR does not acknowledge delivery |
| **C) Buffered retry per user or group** | Wins when reconnecting clients must catch up | Needs storage, ordering and, for stores, all 10 database providers |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

SignalR sends without acknowledgement, so B can only retry server-side faults, at the price of repeating the other handlers. Under any option the broadcaster itself returns the failure (choice 8); this choice is only about what the notification handler does with it.

Class: Dilemma

</details>

<details>
<summary><strong>3. Scale-out (#3377, D-5)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Document sticky sessions and the StackExchange.Redis backplane as host configuration** | Wins when the least code is wanted; the host already owns `AddSignalR()` | Not tested against Valkey, Dragonfly, Garnet or KeyDB |
| **B) Ship an `Encina.SignalR.Redis` helper package** | Wins when a one-line, tested registration per supported cache is wanted | A new package, new tests per cache |
| **C) Declare scale-out out of 1.0 in SPEC-000** | Wins when single-node is the 1.0 promise | The limit must be repeated wherever the package is named; needs a spec amendment |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

The backplane is a host setting on the SignalR builder; Encina adds nothing to it. The guide must state that the other Redis-protocol caches are untested.

Class: Dilemma

</details>

<details>
<summary><strong>4. Targeted sends to a user or a group</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Add `SendToUserAsync` and `SendToGroupAsync` to `ISignalRNotificationBroadcaster`** | Wins when the recipient is known only at run time; the send passes through the same payload rule, logging and failure handling as `BroadcastAsync` | Public API grows; a caller-supplied group name must respect tenant isolation (#3376) |
| **B) Attribute only; ad-hoc sends use `IHubContext<THub>` directly** | Wins when recipients are always properties of the notification; no new API | Direct sends skip the package's payload and logging rules |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

#194 asks for both methods. No `AutoJoinUserGroup` option is added under either choice: `Clients.User` already addresses all connections of a user.

Class: Dilemma

</details>

<details>
<summary><strong>5. Client error contract of the inbound hub (applies when choice 1 keeps inbound dispatch)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `SendCommand` and `SendQuery` keep the `{ success, data / error }` envelope with the error code and a fixed text; `PublishNotification` throws `HubException` with the code on a `Left`** | Wins when clients branch on a result, as REST problem details do; smallest change | Two failure styles on one hub |
| **B) Every failure throws `HubException` whose message is the code** | Wins when clients use `try`/`catch` and one style; matches the refused-scope behavior of #3367 | Every existing client branch on `success` is rewritten; a business outcome travels as an exception on the wire |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

The envelope carries business outcomes without exceptions, in line with the Railway style of the server side; `PublishNotification` has no return value, so an exception is its only channel.

Class: Dilemma

</details>

<details>
<summary><strong>6. Inbound dispatch, where present, is deny-all and authenticated</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Host allow-list, deny-all by default, authentication required unless a type opts out and the opt-out is logged, plus per-type authorization** | Fails closed; the allow-list and authentication parts are merged (#3677) | The host lists every type; per-type authorization is not built yet (#2404) and needs #3367 |
| **B) Execute any type name an anonymous client sends** (the behavior before #3677) | No registration | Eliminated: any caller runs any request |

### Chosen Option: **A**

### Rationale

The rules eliminate B under every option of choice 1; where no inbound path exists, the rule has nothing to apply to. No later work may reintroduce name-based type resolution. Per-type authorization is owned by #2404, not by this plan.

Class: Settled
Settled by: `AGENTS.md` section 3 (gates fail closed); the elimination comment of 2026-10-17 on #2404 (allow-list plus per-type authorization)

</details>

<details>
<summary><strong>7. The audience is explicit and data never widens it</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Explicit targets; everyone only by registered opt-in; empty or unresolved targets refuse the send** | Fails closed; no cross-tenant spill | A forgotten target means no message (and an error log) |
| **B) Fall back to every client, or use an unresolved placeholder literally** | Something is always sent | Eliminated: data or an omission picks the recipients |

### Chosen Option: **A**

### Rationale

The same rule binds the targeted sends of choice 4: a null, empty or whitespace user or group is an argument error. The placeholder defect that remains is #3374.

Class: Settled
Settled by: `AGENTS.md` section 3 (gates fail closed); #2404 (broadcast without targets is an explicit choice)

</details>

<details>
<summary><strong>8. A failed push is visible and carries no personal data</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The broadcaster returns `Either<EncinaError, Unit>`; cancellation propagates; logs and tags carry type names and error codes only** | Callers and operators see failures; no recipient or payload in telemetry | A public signature change |
| **B) Keep `Task` and catch everything** (today) | No change | Eliminated: a failure, cancellation included, reports success |

### Chosen Option: **A**

### Rationale

User ids and group names can identify a person or a tenant, so they are never logged, tagged or put in an error message. Returning `Either` from the broadcaster does not decide choice 2.

Class: Settled
Settled by: `AGENTS.md` section 3 (Railway Oriented Programming; errors never swallowed; `EncinaError.Message` never reaches logs; cancellation propagates)

</details>

<details>
<summary><strong>9. By default the client receives no handler error text</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Code plus fixed text** | No internal or personal data leaves | The client cannot show the handler's sentence |
| **B) Send `EncinaError.Message` and exception text** (today) | Easier debugging | Eliminated: free text and stack traces reach any client |

### Chosen Option: **A**

### Rationale

Holds under every option (without inbound dispatch there is no response). The fix is #3370; Phase 3 builds on it. #3370 expects an explicit development-only opt-in for details; its shape is that issue's work.

Class: Settled
Settled by: #3370 (expected behavior); #2649 (closed: REST precedent, the same defect class fixed for the HTTP API template)

</details>

<details>
<summary><strong>10. Error categories of the push errors</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The categorized `EncinaErrors.Create` overload, one category per code** | Hosts map the error without reading the code text | One more value to choose per code |
| **B) The category-less overload** | Shorter | The category is guessed from the code text and the overload is being removed |

### Chosen Option: **A**

### Rationale

| Code | Category | Why |
|------|----------|-----|
| `signalr.push_refused` (no or empty targets) | `Internal` | A wiring or configuration fault of the server |
| `signalr.hub_unavailable` (no hub context) | `Internal` | A wiring fault |
| `signalr.serialization_failed` | `Internal` | A serialization failure |
| `signalr.push_failed` (the send threw) | `Unavailable` | A dependency (connection or backplane) failed |

Class: Trivial
Settled by: ADR-062 (the category definitions of `ErrorCategory`)

</details>

---

## Implementation Phases

Common prerequisites for every phase: choices 1 to 3 answered; #3378 (real-host tests) and #3371 (delivery) merged. Every PR stays within 15 files and 1500 changed lines.

### Phase 1: Push result and observability (PR 1, 15 files). Blocked by choices 1 and 2 and by #3371 D-4

<details>
<summary>Tasks</summary>

1. `src/Encina.SignalR/SignalRNotificationBroadcaster.cs`: `Task<Either<EncinaError, Unit>> BroadcastAsync<TNotification>(TNotification notification, CancellationToken cancellationToken = default) where TNotification : notnull` on the interface and the class. A skipped broadcast (disabled, no attribute, condition false) is `Right`; refused targets, a missing hub context and a send exception are `Left`; `OperationCanceledException` from the caller's token propagates. Add `ArgumentNullException.ThrowIfNull` for the constructor arguments and `notification`. Keep every method at CRAP <= 10.
2. New `src/Encina.SignalR/SignalRErrorCodes.cs` (public static class): `signalr.push_refused`, `signalr.hub_unavailable`, `signalr.serialization_failed`, `signalr.push_failed`. Errors are built with the categorized `EncinaErrors.Create` overload (categories in choice 10) and carry the type name only.
3. `SignalRNotificationBehavior.cs` (`SignalRBroadcastHandler<TNotification>`): add `ArgumentNullException.ThrowIfNull` for `broadcaster`, `logger` and `notification`; consume the `Either`. Choice 2 A: record and return `Right`; B: return the `Left`; C: this phase is re-planned (storage).
4. `SignalRDiagnostics.cs` (new, or extended if #3367 created it): `ActivitySource` and `Meter` `Encina.SignalR`; counter `encina.signalr.pushes` with tags `outcome` and `error.code`; span `encina.signalr.push`.
5. `src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs`: `AddSource("Encina.SignalR")`, `AddMeter("Encina.SignalR")` (skip if #3367 added them).
6. `PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.SignalR.json`, `Encina.OpenTelemetry.json`, changelog fragment `changelog.d/194-signalr-push-result.changed.md`, and under choice 2 A a new ADR (next free number) recording the exception, with its row in `docs/architecture/adr/index.md`. `Log.cs` keeps 4601, 4603, 4611 and 4614 and logs through `ForLogging()`.
7. Tests: `SignalRNotificationBroadcasterTests.cs`, `SignalRBroadcastHandlerTests.cs` (every outcome, cancellation, no target value in any log record), `tests/Encina.GuardTests/SignalR/SignalRGuardTests.cs` (null `serviceProvider`, `options`, `logger` and `notification` of the broadcaster; null `broadcaster`, `logger` and `notification` of the handler; one valid construction of each and one `BroadcastAsync` of a notification without the attribute).

The 15 files are: the 5 production sources (broadcaster, error codes, handler, diagnostics, `Log.cs`), the OpenTelemetry registration, PublicAPI, 2 manifests, the changelog fragment, the ADR, the ADR index and 3 test files. That is the limit: if another file is needed, move the diagnostics, the OpenTelemetry registration and its manifest into a PR 1b.

**Callers of the changed interface, all in this PR**: `SignalRBroadcastHandler<TNotification>` and the tests above. `SignalRHealthCheck` only resolves the interface. Grep `ISignalRNotificationBroadcaster` again before starting: #248 and #4595 plan work in this package.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina, .NET 10 / C# 14. SignalRNotificationBroadcaster catches every exception and returns Task, so a lost push reports success. Plan: docs/plans/signalr-package-implementation-plan-194.md. #3377 must be decided and #3371 merged first.
TASK: Make BroadcastAsync return Either<EncinaError, Unit>, add SignalRErrorCodes, the handler behavior of choice 2, the push span and counter, the OpenTelemetry registration, the ADR if choice 2 is A, and the tests.
KEY RULES: cancellation propagates; never log or tag a user id, group name, payload or EncinaError.Message; exceptions through ForLogging(); failed pushes never reported as success; EventIds inside EventIdRanges.SignalR; per-file targets of the plan; CRAP <= 10; PublicAPI updated.
REFERENCE FILES: src/Encina.SignalR/SignalRNotificationBroadcaster.cs; SignalRNotificationBehavior.cs; Log.cs; src/Encina/Results/EncinaErrors.cs; tests/Encina.UnitTests/SignalR/SignalRNotificationBroadcasterTests.cs.
```

</details>

---

### Phase 2: Targeted sends (PR 2, 7 files). Blocked by choices 1 and 4, #3371 D-4, #3373 and #3376

<details>
<summary>Tasks</summary>

1. `SignalRNotificationBroadcaster.cs`: add to the interface and the class `Task<Either<EncinaError, Unit>> SendToUserAsync<TNotification>(string userId, TNotification notification, CancellationToken cancellationToken = default)` and `SendToGroupAsync<TNotification>(string groupName, ...)`. `ArgumentException.ThrowIfNullOrWhiteSpace` on the target. The payload goes through the rule #3373 decides; the tenant rule is the one #3376 decides, and with tenancy on and no tenant the send is refused. The method name comes from `BroadcastToSignalRAttribute.Method`, else the default name.
2. `Log.cs`: 4619 (targeted send failed or refused: notification type and error code).
3. `PublicAPI.Unshipped.txt`, manifest, changelog `changelog.d/194-signalr-targeted-send.added.md`.
4. Tests: `SignalRNotificationBroadcasterTests.cs`, `SignalRGuardTests.cs` (null and whitespace target, null notification).

The interface has one implementation in `src/`; the test substitutes need no change for added members. Under choice 4 B this phase is dropped.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Phase 1 merged; #3373 and #3376 decided and implemented. Choice 4 is A.
TASK: Add SendToUserAsync and SendToGroupAsync with guard checks, the 4619 log and tests.
KEY RULES: same payload and tenant rules as BroadcastAsync; fail closed with tenancy on and no tenant; target values never in logs, tags or error messages; a null/whitespace target throws.
REFERENCE FILES: src/Encina.SignalR/SignalRNotificationBroadcaster.cs; BroadcastToSignalRAttribute.cs; Log.cs; src/Encina.SignalR/PublicAPI.Unshipped.txt.
```

</details>

---

### Phase 3: Inbound hub, error contract (option A) or removal (option C) (PR 3, 8 files for A; 15 for C). Blocked by choice 1; option A also by choice 5, #3370 and #3367

<details>
<summary>Tasks</summary>

**Choice 1 A** (error contract):

1. `MediatorHub.cs`: `PublishTypedAsync` returns the `Either`; a `Left` or an exception makes `PublishNotification` fail with `HubException(code)` (choice 5 A). Under 5 B, `SendCommand` and `SendQuery` throw too. Cancellation of `Context.ConnectionAborted` is not an error. A denied or unknown name keeps today's answer (no type-existence oracle).
2. `Log.cs`: 4620 (Warning, hub publish failed: registered type name and error code).
3. `PublicAPI.Unshipped.txt` (only if a signature changes), manifest, changelog `changelog.d/194-signalr-hub-errors.changed.md`.
4. Tests: `EncinaHubTests.cs`, `EncinaHubAllowListTests.cs`, `SignalRGuardTests.cs`. Close the `MediatorHub` part of #1796 if it is still open.

**Choice 1 C** (removal; choice 5 does not apply, #3370 and #3367 are not needed for it):

1. Delete `MediatorHub.cs`, `HubTypeRegistration.cs`, `SignalRAllowListStartupCheck.cs`.
2. `Log.cs`: remove the hub and allow-list messages (4606-4610, 4612, 4613); two of them take `HubMessageKind`, declared in the deleted file. 4611 stays.
3. `SignalROptions.cs` (remove `AllowRequest`, `AllowNotification`, `IncludeDetailedErrors`), `ServiceCollectionExtensions.cs`, `PublicAPI.Unshipped.txt`, the manifest, a `removed` fragment.
4. Tests: `EncinaHubTests.cs`, `EncinaHubAllowListTests.cs`, `ServiceCollectionExtensionsTests.cs`, `SignalROptionsTests.cs`, `SignalRNotificationBroadcasterTests.cs` (it calls `AllowNotification`), `SignalRGuardTests.cs`. No `[Obsolete]`, no shim.

Deleting the startup check removes the natural place for the #3791 startup log of `AllowBroadcastToAll`. That opt-out must still be logged (`AGENTS.md` section 3): if #3791 has landed, keep the class reduced to that log instead of deleting it; if not, #3791 needs a new home.

**Choice 1 B**: not run. Where the inbound code goes is decided with B and re-planned then. **Choice 1 D**: not run.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: EncinaHub.PublishNotification discards the Either of IEncina.Publish. Under option A, #3370 and #3367 are merged (option C does not need them). Read the maintainer's answers to choices 1 and 5.
TASK: Choice 1 A: surface publish failures per choice 5 and add log 4620. Choice 1 C: remove the inbound dispatch completely, including its Log.cs messages. Choice 1 B or D: stop; this phase does not run.
KEY RULES: no handler message or exception text to the client; resolve against the allow-list before deserializing; denied and unknown names answer alike; no [Obsolete]; grep every use of removed types.
REFERENCE FILES: src/Encina.SignalR/MediatorHub.cs; SignalROptions.cs; Log.cs; tests/Encina.UnitTests/SignalR/EncinaHubTests.cs.
```

</details>

---

### Phase 4: Real-host tests, guide and records (PR 4, 9 files). Blocked by choices 1 and 3

<details>
<summary>Tasks</summary>

1. `tests/Encina.IntegrationTests`: new `SignalR/SignalRPushEndToEndTests.cs` (`[Trait("Category", "Integration")]`, Kestrel and `SignalR.Client`, no Docker so no database collection): user send reaches only that user, group send only that group, a refused send reaches nobody, a publish failure reaches the client (choice 1 A). The project reference and package are added by #3367 Phase 3; add them here only if missing. Reuse the host of #3378.
2. Via `docs-writer`: `src/Encina.SignalR/README.md` (registration, targets, push semantics of choice 2, scale-out of choice 3), `docs/features/signalr.md` with the chat example (coordinate with #905: one page, not two).
3. `ROADMAP.md:658`, `docs/INVENTORY.md`, manifest `integration` targets, changelog fragment. Choice 3 B adds the helper package as a separate plan; C adds a SPEC-000 amendment.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: Phases 1 to 3 merged.
TASK: Add the end-to-end tests, the manifest integration targets, the README, the guide with a chat example and the ROADMAP/INVENTORY corrections.
KEY RULES: no Thread.Sleep; dynamic port; test authentication handler; every sample compiles; docs through docs-writer; no coverage figures typed by hand.
REFERENCE FILES: tests/Encina.UnitTests/AspNetCore/ConnectionFlowIdentityTests.cs; src/Encina.SignalR/*.cs; docs/plans/signalr-invocation-identity-implementation-plan-3367.md.
```

</details>

---

### Per-file, per-flag targets

Current manifest values in brackets. Each target is reached by tests in the PR that sets it; targets never go down. Flags not listed are not applicable (no contract or property logic; the integration flag is added only in PR 4).

| File | PR | unit | guard | integration (PR 4) | Justification |
|------|----|------|-------|--------------------|---------------|
| `SignalRNotificationBroadcaster.cs` [unit 95] | 1, 2 | 95 | 15 | 60 | Argument calls reach the constructor, the argument checks and one skipped broadcast, a small part of the file; the send paths are unit and integration behavior |
| `SignalRNotificationBehavior.cs` [unit by default] | 1 | 95 | 30 | 50 | Guard calls reach the constructor and the `notification` check added in Phase 1; the outcome handling is unit behavior |
| `SignalRErrorCodes.cs` (new) | 1 | 0 | 0 | 0 | Constants only, no executable code |
| `SignalRDiagnostics.cs` (new or from #3367) | 1 | 90 | 0 | 0 | Static instruments and recording methods without argument checks: nothing for an argument test to call |
| `Log.cs` [unit 0] | 1, 2, 3 | 0 | 0 | 0 | Source-generated delegates, excluded from coverage |
| `MediatorHub.cs` [unit 95, guard 15] | 3 | 95 | 15 | 50 | Unit covers every path; guard covers the constructor |
| `Encina.OpenTelemetry/ServiceCollectionExtensions.cs` [unit 90, guard 35] | 1 | 90 | 35 | 0 | Two registration lines in an existing method |

The guard values 15 and 30 are estimates, not measurements: each PR measures with `coverage-report.cs` and sets a higher value if its argument calls reach more.

---

## Research

### Standards and specifications

| Source | Relevance |
|--------|-----------|
| SPEC-000 DEC-009, REQ-006, REQ-007, REQ-010 | The package is in 1.0 scope unless the spec is amended |
| SPEC-002 DEC-006 | Gates fail closed |
| #3377, #3402 | Product-shape spike and real-time epic |
| ADR-018 | Twelve cross-cutting functions |
| ASP.NET Core SignalR | `IHubContext<THub>`, users and groups, backplane; sends are not acknowledged |

### Existing Encina infrastructure to leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `SignalRNotificationBroadcaster`, `SignalRBroadcastHandler<>` | `src/Encina.SignalR/` | Extended |
| `SignalROptions` allow-list and `AllowBroadcastToAll` | `src/Encina.SignalR/SignalROptions.cs` | Unchanged gates |
| `EncinaErrors.Create` | `src/Encina/Results/EncinaErrors.cs` | Typed push errors |
| Real-host pattern | `tests/Encina.UnitTests/AspNetCore/ConnectionFlowIdentityTests.cs` | End-to-end tests |
| Identity filter (planned) | #3367 | Identity of invocations |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.SignalR` | `EventIdRanges.SignalR` (4600-4649): 4619, 4620 | Used today 4600-4614; #3367 claims 4615-4616; the #248 plan claims 4617-4618. No other claim found in `docs/plans`, the remote `docs/plan-*` branches or open PR diffs (2026-12-07). #4007 TR-2 (#4123) moves the block to 40500-40549: if it lands first, translate the ids. #3791 takes "the next free id": it must not reuse these. |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| New production files | 1 to 2 | error codes; diagnostics if #3367 has not landed |
| Modified production files | 6 | broadcaster, handler, hub, logs, OpenTelemetry registration, PublicAPI |
| Tests | 6 | unit, guard, integration |
| Docs, ADR, manifest, changelog | about 12 | across the 4 PRs |

---

## Combined AI Agent Prompts

<details>
<summary>Full combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina, .NET 10 / C# 14, pre-1.0, no compatibility. Encina.SignalR exists; #194 asks for what is left. Blocked by #3377: read the maintainer's answers to choices 1 to 5 first.

IMPLEMENTATION OVERVIEW (option A or C of choice 1; B is re-planned, D drops all): (1) BroadcastAsync returns Either and the push is traced and counted; (2) SendToUserAsync and SendToGroupAsync; (3) inbound hub error contract (A) or removal of inbound dispatch (C); (4) real-host tests, README, guide with chat example, records. Four pull requests.

KEY PATTERNS: fail closed; explicit audience; no user ids, group names, payloads or error messages in logs, tags or client responses; cancellation propagates; every implementer and caller of a changed interface in the same PR; EventIds 4619-4620; per-file targets of the plan.

REFERENCE FILES: src/Encina.SignalR/*.cs; tests/Encina.UnitTests/SignalR/*.cs; tests/Encina.GuardTests/SignalR/SignalRGuardTests.cs; .github/coverage-manifest/Encina.SignalR.json.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Nothing cacheable is read |
| 2 | OpenTelemetry | ✅ | Push span and counter (Phase 1); hub-call metrics are #3805, invocation spans #3367 |
| 3 | Structured Logging | ✅ | 4619-4620, type names and codes only |
| 4 | Health Checks | ⏭️ | #3413 and #3375 (unregistered check that probes the base `Hub`) |
| 5 | Validation | ⏭️ | Unbound members are #3372; targets are guarded in Phase 2 |
| 6 | Resilience | ❌ | No retry under choice 2 A; B relies on the outbox; C is re-planned |
| 7 | Distributed Locks | ❌ | No shared state in the package |
| 8 | Transactions | ❌ | A push is not transactional; publish through the outbox for atomicity |
| 9 | Idempotency | ❌ | No key under choice 2 A; B requires idempotent clients and is documented then |
| 10 | Multi-Tenancy | ⏭️ | #3376 decides isolation; Phase 2 waits for it |
| 11 | Module Isolation | ⏭️ | #3376 decides whether the path is module-aware |
| 12 | Audit Trail | ⏭️ | Hub-call audit events are #3805; the actor comes from #3367 |

---

## Prerequisites & Dependencies

- **Blocking**: #3377 (all phases). Phase 2 also #3373 and #3376. Phase 3 under option A also #3370 and #3367. All phases #3378 and #3371. Under option A, per-type authorization (#2404) must land before the inbound hub counts as hardened.
- **#3371 D-4 (open, how the broadcaster learns the hub type)**: option (d) drops the declarative broadcaster, so Phases 1 and 2 are dropped or reshaped; option (a), `AddEncinaSignalR<THub>()` with a broadcaster per hub type, changes the registration, the constructor and the DI tests of Phase 1 and makes the targeted sends of Phase 2 per hub; (b) and (c) change the resolution inside the broadcaster.
- **Advisable before**: #3374, #3375, #3372.
- **Overlaps to re-check**: #248 (adds a SignalR observer), #4595 (clears the broadcaster caches), #4322 and the #3667 result-union migration (ADR-064: `Either` signatures here may change), #4859 (edits the PublicAPI file), #3379 (classification of the bridge packages).
- After the maintainer decides #3377, rewrite the body of #194 against these answers.

## Next Steps

1. Adversarial review of this plan.
2. The maintainer answers #3377 (choices 1 to 3), then choices 4 and 5 when work starts.
3. Brief PR 1.

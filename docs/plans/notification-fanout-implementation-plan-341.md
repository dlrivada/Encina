# Implementation Plan: Advanced notification fanout strategies

> **Issue**: [#341](https://github.com/dlrivada/Encina/issues/341)
> **Type**: Feature (in-process notification fanout; the issue has open Dilemmas and is oversized for one pull request)
> **Complexity**: High (a hot spot of the core dispatcher, six behaviors, 14 pull requests, two of them gated on other work)
> **Estimated Scope**: ~1200 lines of production code + ~2900 lines of tests, manifests and documentation; about 140 file touches (more if Dilemma 3 option A is chosen)
> **Affected packages**: `Encina` (core), `Encina.Messaging` (dead-letter adapter), later `Encina.Resilience` (#4380)
> **Provider category**: none (in-process and transport-agnostic); the 10 database providers only if Dilemma 3 option A is chosen
> **Family**: msg-backpressure. Siblings are cited by issue number only: #144 and #131 (backpressure), #153, #154, #342 (query composition), #358 (inter-module events), #733 (per-handler idempotency), #1220 (handler completion gate), #729 (notification validation), #310 (event mesh), #123 and #138 (priority vocabularies), #139 (adaptive concurrency), #583 (dead-letter stores, closed), #4380 (`Encina.Resilience`), #2278 and #2414 (resilience decisions), #4382 (deadline)

---

## Summary

### What exists today (read on 2026-12-03, `origin/main` `11eac770c`)

- `NotificationDispatchStrategy` (`src/Encina/Options/NotificationDispatchOptions.cs`) has `Sequential = 0`, `Parallel = 1`, `ParallelWhenAll = 2`; the options carry `Strategy` and `MaxDegreeOfParallelism` (default -1, which the parallel strategies read as the processor count).
- `Encina` builds one strategy object from `IOptions` in its constructor (`src/Encina/Core/Encina.cs`). Its two `Publish` overloads take `(notification, cancellationToken)` and `(notification, context, cancellationToken)`; **there is no per-publish options callback**.
- The strategies are internal implementations of `INotificationDispatchStrategy`; the fanout runs in the nested class of `src/Encina/Dispatchers/Encina.NotificationDispatcher.cs`, which creates a DI scope, resolves `INotificationHandler<T>` and starts one `Encina.Publish` activity. Zero handlers is `Right`. Notifications have no pipeline behaviors and there are no per-handler spans.
- `ParallelWhenAll` returns `encina.notification.multiple_failures` without an `ErrorCategory`, and copies each handler's error message into its details (open bug #2112).
- The dead-letter queue lives in `Encina.Messaging`: `DeadLetterSourceCapture`, `DeadLetterSourcePatterns` (six patterns; five have an `IntegrateWith*` flag in `DeadLetterOptions`, `Choreography` has none), and an idempotent key `(SourcePattern, SourceMessageId)` (limits 64 and 256 characters in `DeadLetterStoreLimits`). The record keeps the error code, the exception type and stack trace, never the error message. Replay of a notification calls `IEncina.Publish`, which reaches **every** handler. Core `Encina` does not reference `Encina.Messaging`.
- `ITenantContext` and `IModuleContext` do not exist (`ITenantProvider`, `IRequestContext.TenantId`, `IModuleExecutionContext`). No circuit-state query and no shared rate-limiting core exist yet (#4380).
- `tests/Encina.UnitTests/Core/ErrorCategoryPending.txt` lists `src/Encina/Dispatchers/` (slice C2): every call this plan adds declares an ADR-062 category from the start.

### Corrections to the issue text

- `config.UseNotificationThrottling` and `encina.Publish(notification, options => ...)` do not exist. Where the settings live is Dilemma 6.
- `NotificationStrategy` is `NotificationDispatchStrategy`; `BroadcastWithAck` is `ParallelWhenAll`.
- "Circuit-breaker awareness" cannot be built today: nothing answers "is this circuit open" (#4380; #2278 decision A keeps rate limiting and circuit breaking separate).
- "Replay of one failed handler" needs more than a dead-letter row, because replay publishes to all handlers (Dilemma 3). Automatic per-handler retry before the capture is not part of this plan; it belongs to the resilience family (#4380). Manual replay is the existing `IDeadLetterManager`.
- #131 and #144 backpressure is about streams and queues. Fanout throttling is the concurrency cap and a delay between handler starts and does not consume them.
- **Option letters differ from the issue.** Answer by the letters of this plan. The issue's D1 (A, B) and D2 (A, B) are Dilemmas 1 and 2 with the same letters. The issue's D3 option A is Dilemma 3 option A and its option B (no new store) is Dilemma 3 option C; this plan's option B is not in the issue. The issue's D4 option A is Dilemma 4 option A; its option B (let them finish, only stop waiting) is closest to Dilemma 4 option C, and this plan's option B (let them finish, still await them) is a variant of it. The issue's D5 option A (`IHasCapabilities`) is Dilemma 5 option B and its option B (predicate) is Dilemma 5 option C.
- The acceptance criterion says "`IHasCapabilities` or predicate". The recommended Dilemma 5 option A (an attribute) is neither mechanism; choosing it changes that criterion. The predicate of Dilemma 11 option A is a separate, additional rule.
- Feature 4 of the issue also asks for tenant-aware delivery and environment filtering; whether and how they are delivered is Dilemma 11.

### What this plan delivers

- A fanout plan per notification type, applied by the existing dispatcher: selection, priority order (with a resolver), execution strategy with a completion mode (all handlers, quorum, first success), and a failure handler. Everything is opt-in; a type with no configuration dispatches exactly as today.
- Coded `Left` results with categories, a log range, two instruments and two spans.
- A dead-letter port in core (`INotificationDeadLetterHandler`, the name of the issue) and its adapter in `Encina.Messaging`.
- A per-type handler filter for tenant and environment rules (Dilemma 11 option A).
- Circuit-breaker awareness and per-handler rate limits as two gated pull requests (core port, then resilience adapter).

The phases below follow the recommended options. A phase that rests on a Dilemma is briefed only after the maintainer answers it.

---

## Design Choices

<details>
<summary><strong>1. How the new behaviors are expressed</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) New values of `NotificationDispatchStrategy`** | One setting; extends the existing factory | The behaviors are orthogonal (priority, throttle, selection); combinations multiply or are impossible |
| **B) The enum stays the execution shape; priority, throttle, selection, completion mode and dead-letter capture are orthogonal settings** | Combinations work; each piece is small and testable; #358 extends the same surface | More public concepts; a fixed order of steps must be documented |

### Chosen Option: **B — orthogonal settings** (recommended, pending the maintainer)

### Rationale

- A wins when an application picks one fixed behavior; B wins when priority and throttling are needed together.
- Order under B: selection, priority order, execution with delay and completion mode, then per handler the completion gate of #1220 around the invocation, then the dead-letter capture.
- Quorum and first success need concurrent execution: with `Sequential` they stop at the condition in order.

</details>

<details>
<summary><strong>2. Which type carries a handler's priority</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Reuse `MessagePriority` of the #123 plan** | One priority scale for messages | Describes message urgency, not handler order; adds a dependency on #123, which is not in `src/` |
| **B) Own `NotificationHandlerPriority` enum and `[NotificationPriority]` attribute** | Independent semantics; no dependency | A third priority scale to explain |

### Chosen Option: **B — own type** (recommended, pending the maintainer)

### Rationale

- A wins when handler order must follow message priority; B wins when order is a property of the handler.
- Values `Background = 0, Low = 1, Normal = 2, High = 3, Critical = 4` use the numbers of the `MessagePriority` recommended by the #123 plan, so a later unification is a rename. An unmarked handler is `Normal`; equal priorities keep registration order. In the parallel shapes priority orders the starts, not the finishes.
- The "configurable resolver" of the issue is `INotificationHandlerPriorityResolver`; the default reads the attribute.

</details>

<details>
<summary><strong>3. Where a failed handler goes</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A per-handler dimension in `IDeadLetterStore`, replayable per handler** | A failed side effect can be replayed alone | A column and a replay filter on the 10 database providers; needs per-handler idempotency (#733) anyway |
| **B) No store change: an opt-in port captures the notification into the existing queue with a new source pattern, one record per publish and handler; replay publishes to all handlers** | Visible record per failed handler; no schema change | Replay re-runs healthy handlers, which rely on idempotency (#733); an outbox-delivered notification may also be dead-lettered as a whole by the outbox |
| **C) No capture: only the coded `Left`** | No code | A failure under `ParallelWhenAll` or after a quorum leaves only a log line |

### Chosen Option: **B — new source pattern, no store change** (recommended, pending the maintainer)

### Rationale

- A wins when handlers have side effects that must be retried one by one; B wins when handlers are idempotent; C wins when the outbox already retries the whole notification.
- `SourceMessageId` is the SHA-256 hex (64 characters) of a length-prefixed encoding of three segments: the tenant id (the reserved `default` segment when no tenant exists; a tenant literally named `default` is rejected with a coded `Left` when tenancy is on), the publish identity, and the handler `FullName`. Length prefixes make the encoding injective, so no two tenant, publish and handler triples map to one input. The publish identity is a new id per publish; on an outbox-marked dispatch of #1220, if that is on `main`, it is the outbox message id, so retries keep one record. A replay is a new publish; what it records when it fails again is Dilemma 12.
- Caller cancellation is never captured (ADR-062 R5): a handler outcome of `encina.notification.cancelled` while the caller's token is cancelled is not a handler failure, so a shutdown writes no dead letters.
- The adapter stores the notification through the existing capture path (its serialization and protection rules) with the error code and exception type only, never `EncinaError.Message`. A failed capture turns the publish into a `Left`; it is never swallowed, and a successful capture never turns a failure into success.
- Pull requests 7 and 8 exist only under B (they grow under A, see below) and are dropped under C.

</details>

<details>
<summary><strong>4. What happens to the other handlers once quorum or first success is reached</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Cancel them through a linked token** | Frees resources; scatter-gather meaning | A handler with a side effect may stop half-way; adds a `cancelled` value to the `encina.notification.outcome` tag, which the issue's table does not list |
| **B) Let them finish; `Publish` still awaits them before disposing the DI scope, and the result is fixed at the condition** | No half-done side effects; no work outliving the scope | The caller does not get the result earlier |
| **C) Let them finish in the background in their own scope and return at once** | Early return | Untracked work, lost on shutdown, errors with no caller |

### Chosen Option: **A — cancel** (recommended, pending the maintainer)

### Rationale

- A wins when the handlers are redundant readers or probes, which is what quorum and first success describe; B wins when they write or send; C wins only with a hosted queue to own the work.
- A completion mode other than all handlers is set per notification type, so the author of that type states that its handlers tolerate cancellation. Cancellations caused by the condition are not failures and are not captured.

</details>

<details>
<summary><strong>5. How selective delivery chooses handlers</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A `[NotificationCapabilities("sms")]` attribute on the handler; the required capability is configured per notification type (and per call if Dilemma 6 allows)** | Visible and inspectable; same style as the priority attribute | A string vocabulary to govern; tenant and environment rules of the issue are not covered (a handler checks its tenant itself, environment is a registration decision) |
| **B) The `IHasCapabilities` interface of the issue sample** | Capabilities can be computed at run time | A new interface on every participating handler; needs the instance to be asked |
| **C) A predicate over the handler type and the request context, configured per notification type** | No change to handlers; covers tenant and environment rules | Rules live away from handlers and cannot be listed per handler; a predicate needing a tenant must fail closed with a coded `Left` (SPEC-002 DEC-006) |

### Chosen Option: **A — attribute** (recommended, pending the maintainer)

### Rationale

- A wins when routes are static and per handler; B wins when a handler's capabilities depend on its configuration; C wins when selection depends on runtime context (tenant-aware delivery and environment filtering, features of the issue).
- Under A, a selection that leaves zero of a non-empty handler set is `Right` and logged, except under quorum or first success, where it is `quorum_unreachable`. A type with no registered handler at all is Dilemma 14; tenant and environment rules are Dilemma 11.

</details>

<details>
<summary><strong>6. Where the fanout settings live</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Global only, on `NotificationDispatchOptions`** | Smallest change | A quorum for one notification type would apply to all |
| **B) Global defaults plus per notification type (`options.For<TNotification>(...)`)** | Matches the need; validated at startup; transports and the outbox get it without new parameters | No per-call variation |
| **C) B plus a `Publish` overload with per-call options** | The issue's samples | A new member on the public publisher interface and on every fake; replayed and outbox-delivered notifications lose the call options |

### Chosen Option: **B — per notification type** (recommended, pending the maintainer)

### Rationale

- A wins when the application has one kind of notification; C wins when the same type needs different guarantees per call site.
- The type-level setting is part of the same options object, so #358 keeps one configuration surface.

</details>

<details>
<summary><strong>7. What the fanout settings do on an outbox-marked dispatch (#1220)</strong></summary>

**Class:** Dilemma

The #1220 plan (its own design choices still pending) makes a dispatch that carries the outbox marker skip completed handlers and attempt all the others one after another, whatever the global strategy.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Selection and priority order apply; completion mode and start delay do not** | Keeps the guarantee that every selected handler completes before the outbox row is processed | A type with a quorum behaves differently when delivered through the outbox |
| **B) The completion mode applies too: once met, the remaining handlers are not run and the row is processed** | Same semantics on every path | The remaining handlers never run |
| **C) A marked dispatch of a type with a completion mode is a coded `Left`** | No silent difference | Such types cannot use the outbox |

### Chosen Option: **A — selection and order only** (recommended, pending the maintainer)

### Rationale

- A wins when the outbox is the delivery guarantee; B wins when "enough handlers" is the whole contract; C wins when a difference in behavior must never be silent.
- This choice matters only once #1220 is on `main`; whichever of the two lands second implements and tests it.

</details>

<details>
<summary><strong>8. Result and error semantics</strong></summary>

**Class:** Settled
**Settled by:** ADR-001, ADR-006, ADR-062 (R4, R5), AGENTS.md section 3

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Coded `Left` with a declared category, constant messages, details with codes and counts only** | Follows the rules | Each code must be documented |
| **B) Exceptions, uncategorized errors or handler messages in details** | None | Forbidden for new code |

### Chosen Option: **A — coded `Left`**

### Rationale

- Every new failure is a `Left` with a category; caller cancellation is `Cancelled` (R5). The new paths never copy a handler's error message into details (the existing aggregate does, #2112). The codes and categories of each phase are listed in its tasks; which of them exist depends on the Dilemmas above.

</details>

<details>
<summary><strong>9. Throttling and rate limits</strong></summary>

**Class:** Settled
**Settled by:** the issue (Alternatives Considered 5), #2414 decision D1 (1a, 2026-10-23), ADR-055 R1, #2278 decision A

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `MaxDegreeOfParallelism` for concurrency, a delay between starts, per-handler limits from the shared core when it exists** | No second limiter | Per-handler limits wait for #4380 |
| **B) A limiter inside the dispatcher** | Available now | A second limiter, ruled out |

### Chosen Option: **A — reuse and wait**

### Rationale

- The delay uses `TimeProvider` and the caller's token.

</details>

<details>
<summary><strong>10. Telemetry names and tags</strong></summary>

**Class:** Settled
**Settled by:** the issue (Observability Details table), ADR-054 point 4, D3 and D4, SPEC-002 AC-044

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The issue's two instruments (`encina.notification.fanout.handlers`, `encina.notification.fanout.duration` in `s`) and two spans, on the core `Encina` source and meter** | The issue's names; ADR-054 naming; no `_total` | Tenant tag cardinality grows with tenants, as D4 accepts |
| **B) Different names or a new meter** | None | Contradicts the issue and the one-name-per-package rule |

### Chosen Option: **A — the issue's names**

### Rationale

- Tags: `encina.notification.strategy`, `encina.notification.outcome` (`succeeded`, `failed`, `skipped`) and, only when multi-tenancy is on, the tenant id as span attribute and metric tag (D4). Notification and handler type names go on spans only.

</details>

<details>
<summary><strong>11. Tenant-aware delivery and environment filtering</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A handler filter per notification type: a predicate over the handler type and the request context, returning `Either<EncinaError, bool>`, delivered by this plan as phase 5b** | One mechanism for both features; no change to handlers; a rule that lacks a tenant returns a `Left` and fails closed (SPEC-002 DEC-006) | Rules live away from handlers; a second selection mechanism beside the capability attribute |
| **B) No mechanism: a handler checks its tenant itself and the environment is a registration decision** | No code | Feature 4 of the issue is not delivered; this plan states it as out of scope |
| **C) Declarative tenant and environment attributes on the handler** | Visible per handler | Tenants are runtime data a static attribute cannot list; core would need the environment name injected |

### Chosen Option: **A — handler filter** (recommended, pending the maintainer)

### Rationale

- A wins when tenant or environment rules must be enforced by the library; B wins when the application already handles both; C wins when the sets are small and fixed.
- If Dilemma 5 option C is chosen, its predicate is this filter and phase 5b merges into phase 5. Under B or C here, phase 5b is dropped or rewritten.

</details>

<details>
<summary><strong>12. What a failed replay of a captured notification records</strong></summary>

**Class:** Dilemma

`IDeadLetterManager` replays a notification through `IEncina.Publish`, and a failed replay is also recorded as replayed on the original message, which cannot be replayed again (`src/Encina.Messaging/DeadLetter/DeadLetterManager.cs`). This choice exists only under Dilemma 3 option A or B.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The replay is a new publish identity, so a handler that fails again gets a new record** | The failure stays replayable; no new mechanism | One record accumulates per failed replay, under a different `SourceMessageId` each time |
| **B) The replay suppresses the capture (a marker the replay sets and the dispatcher honors)** | No chain of records | The original is closed, so the handler cannot be replayed again; a handler that first fails during a replay leaves only the replay outcome; core needs a marker `Encina.Messaging` can set |

### Chosen Option: **A — new record** (recommended, pending the maintainer)

### Rationale

- A wins when an operator must be able to retry until the handler succeeds; B wins when the number of records matters more than a later replay.
- Keeping the original identity through the replay is not listed as its own option: the idempotent key would return the already closed record, which has the effect of B and also requires storing the publish identity (the `SourceMessageId` is a hash).

</details>

<details>
<summary><strong>13. Whether per-type settings apply to derived notification types</strong></summary>

**Class:** Dilemma

The dispatcher resolves handlers for the closed runtime type only (`GetServices` of `INotificationHandler<>` made with `notification.GetType()`).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Exact runtime type only** | Matches handler resolution; no precedence rule | Settings of a base type are not applied to a derived one, which dispatches as today |
| **B) The most specific configured base class applies** | A family of notifications is configured once | Precedence rules; a quorum reaches types its author did not see |

### Chosen Option: **A — exact type** (recommended, pending the maintainer)

### Rationale

- A wins when each notification type is configured on purpose; B wins when applications model families of notifications by inheritance.
- Whichever is chosen is stated in the XML documentation of `For<TNotification>` and tested in phase 2.

</details>

<details>
<summary><strong>14. A quorum or first-success type with no registered handler</strong></summary>

**Class:** Dilemma

Today the dispatcher returns `Right` early when a type has no handlers, before any strategy runs.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Left` `encina.notification.quorum_unreachable`** | A completion condition that cannot be met is never reported as met; same outcome as a selection that empties the set | A type with a completion mode no longer tolerates having no subscribers |
| **B) `Right`, as today** | Zero handlers keeps one meaning for every type | A publish that required N successes reports success with none |

### Chosen Option: **A — coded `Left`** (recommended, pending the maintainer)

### Rationale

- A wins when quorum states a delivery guarantee; B wins when handlers are plug-ins that may be absent.

</details>

<details>
<summary><strong>15. A type enables capture while `IntegrateWithNotificationFanout` is off</strong></summary>

**Class:** Dilemma

`DeadLetterSourceCapture` returns `Right` without storing anything when a source's flag is off. This choice exists only under Dilemma 3 option A or B.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Startup validation in `Encina.Messaging` rejects the combination** | An opted-in capture is never skipped silently | The global flag cannot switch the capture off while a type still asks for it; core exposes a read-only property saying whether any type asks for capture |
| **B) The flag is the global off switch, like its five siblings (ADR-046), and the documentation says so** | Consistent with the other sources; no validator | The publish still fails with the handler's own `Left`, and no record is written for a type that asked for one |

### Chosen Option: **A — reject at startup** (recommended, pending the maintainer)

### Rationale

- A wins when the per-type opt-in is a guarantee; B wins when operators need one switch to stop capture without changing code.

</details>

---

## Implementation Phases

Fourteen pull requests (phases 1 to 12, with phase 5b and phase 10 split in two); each compiles and passes alone, with at most 15 files and 1500 lines. They are one declared split of #341, merged in this order. Coverage manifest, `PublicAPI.Unshipped.txt` and the changelog fragment are written through `mechanical-fixer`.

**Merge order for shared files.** `Encina.NotificationDispatcher.cs`, `EncinaErrorCodes.cs`, `coverage-manifest/Encina.json` and `PublicAPI.Unshipped.txt` are shared with #1220, #733 and #729: if #1220's dispatcher pull request is in flight, it merges before pull request 2 here; otherwise the one that merges second rebases and keeps the gate around each handler invocation. `EventIdRanges.cs`, the block registry and the allocation test are shared with the family (#144, #153, #342): second to merge rebases. If the C2 category slice of ADR-062 categorizes `multiple_failures` first, use its category; if this plan lands first, C2 uses `Internal` (the completeness scan rejects two categories for one code).

### Phase 1: EventId range (PR-1, 4 files, ~15 lines)

<details>
<summary><strong>Tasks</strong></summary>

1. **Modify** `src/Encina/Diagnostics/EventIdRanges.cs`: `NotificationFanout = (12780, 12789)`.
2. **Modify** `src/Encina/PublicAPI.Unshipped.txt` (one line), `docs/engineering/eventid-block-registry.md` (field row and block row) and `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs` (add the range to `["Encina"]`).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```
CONTEXT:
- Issue #341, plan docs/plans/notification-fanout-implementation-plan-341.md. The 12750-12799 slot is shared by the msg-backpressure family: #144 12750-12759, #153 and #154 12760-12779, #341 12780-12789, #342 12790-12799.

TASK:
Register EventIdRanges.NotificationFanout (12780, 12789) in the four files.

KEY RULES:
- Re-read the registry and EventIdRanges.cs on origin/main first; if the ids are taken, take the next free 50 slot of the area's current block (fill its unused tail first, per AGENTS.md section 7; open the next 1000 block only when it is full) and say so in the PR.

REFERENCE FILES:
- src/Encina/Diagnostics/EventIdRanges.cs
- docs/engineering/eventid-block-registry.md
```

</details>

### Phase 2: Fanout plan and per-type options (PR-2, 13 files, ~550 lines)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina/Options/NotificationFanoutOptions.cs` (per-type settings: strategy and `MaxDegreeOfParallelism` overrides), `src/Encina/Options/NotificationFanoutOptionsValidator.cs` (`IValidateOptions`), `src/Encina/Dispatchers/Fanout/NotificationFanoutPlanner.cs` (internal planner and its plan record; handler descriptors cached per type; a type with no configuration keeps today's path).
2. **Modify** `src/Encina/Options/NotificationDispatchOptions.cs` (`For<TNotification>(Action<NotificationFanoutOptions>)`), `src/Encina/Dispatchers/Encina.NotificationDispatcher.cs`, `src/Encina/Core/Encina.cs` (strategy per type), `src/Encina/Core/ServiceCollectionExtensions.cs` (validator, `ValidateOnStart`, and **copy the per-type map** inside the `services.Configure<NotificationDispatchOptions>` delegate of `AddEncina`, which today copies only `Strategy` and `MaxDegreeOfParallelism`, so settings made through `config.NotificationDispatch.For<T>(...)` would be dropped; every later per-type setting travels in that map).
3. **Tests:** `tests/Encina.UnitTests/Core/NotificationFanoutPlanTests.cs` (including a test that configures through `AddEncina` and reads the resolved options, the derived-type behavior of Dilemma 13, and a DI test with `ValidateOnBuild` and `ValidateScopes`), `tests/Encina.GuardTests/Core/NotificationFanoutGuardTests.cs` (null `For<T>` action, validator and planner arguments, a configured publish through a real `Encina`), `tests/Encina.PropertyTests/Core/NotificationFanoutPlanPropertyTests.cs` (the plan holds every resolved handler exactly once).
4. **Modify** `.github/coverage-manifest/Encina.json`, `src/Encina/PublicAPI.Unshipped.txt`; **create** `changelog.d/341-notification-fanout-strategies.added.md`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```
CONTEXT:
- Core Encina; Core/Encina.cs builds one strategy from options today; the dispatcher is a private nested class. Dilemmas 1, 6 and 13 must be answered (plan assumes B, B and A).
- AddEncina copies NotificationDispatchOptions field by field; copy the per-type map too.

TASK:
Add per-notification-type options and an internal plan the dispatcher applies; no behavior change without configuration.

KEY RULES:
- Hot spot shared with #1220, #733, #729: follow the merge order of the plan.
- Validate at startup; no [Obsolete]; CRAP at most 10 on changed methods.

REFERENCE FILES:
- src/Encina/Options/NotificationDispatchOptions.cs
- src/Encina/Dispatchers/Encina.NotificationDispatcher.cs
- src/Encina/Core/Encina.cs
```

</details>

### Phase 3: Observability (PR-3, 6 files, ~250 lines)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina/Diagnostics/NotificationFanoutDiagnostics.cs` (`Meter` named `Encina`, the two instruments, spans `encina.notification.fanout` and `encina.notification.handler` on `EncinaDiagnostics.ActivitySource`) and `NotificationFanoutLog.cs` (12780 fanout started, 12781 handler failed; later phases add the next ids in order).
2. **Modify** `Encina.NotificationDispatcher.cs`; **test** `tests/Encina.UnitTests/Core/NotificationFanoutDiagnosticsTests.cs` (listeners, tenant tag on and off).
3. **Modify** manifest and changelog fragment. If #1220 already added a per-handler span, reuse it and do not add a second one.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```
CONTEXT:
- ADR-054 point 4, D3, D4. The core ActivitySource and meters are named "Encina"; Encina.OpenTelemetry already adds both.

TASK:
Instrument the fanout.

KEY RULES:
- Error codes only, never EncinaError.Message; exceptions through ForLogging().
- Tenant id as span attribute and metric tag only when multi-tenancy is on; seconds; no _total.

REFERENCE FILES:
- src/Encina/Dispatchers/Encina.NotificationDispatcher.cs
- docs/architecture/adr/054-observability-conventions-and-trace-propagation.md
```

</details>

### Phase 4: Priority order (PR-4, 15 files, ~450 lines)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina/Notifications/NotificationHandlerPriority.cs`, `NotificationPriorityAttribute.cs`, `INotificationHandlerPriorityResolver.cs`, `AttributeNotificationHandlerPriorityResolver.cs`.
2. **Modify** the planner (stable sort), `NotificationFanoutOptions.cs` (enable ordering), `Core/ServiceCollectionExtensions.cs` (`TryAddSingleton` of the default resolver), `Encina.NotificationDispatcher.cs` (resolve it from the publish scope).
3. **Tests:** `tests/Encina.UnitTests/Core/NotificationPriorityOrderTests.cs`, `tests/Encina.PropertyTests/Core/NotificationPriorityPropertyTests.cs` (stable, no handler twice), `tests/Encina.GuardTests/Core/NotificationPriorityGuardTests.cs`, `tests/Encina.ContractTests/Core/NotificationHandlerPriorityResolverContractTests.cs` (the real default resolver).
4. **Modify** manifest, PublicAPI, changelog fragment.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```
CONTEXT:
- Dilemma 2 option B (pending).

TASK:
Order handlers by the priority the resolver returns.

KEY RULES:
- Descending priority; equal priorities keep registration order; unmarked is Normal.
- An application's own resolver registration wins in any order.

REFERENCE FILES:
- src/Encina/Dispatchers/Fanout/NotificationFanoutPlanner.cs
```

</details>

### Phase 5: Selective delivery (PR-5, 11 files, ~350 lines)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina/Notifications/NotificationCapabilitiesAttribute.cs`; **modify** `NotificationFanoutOptions.cs` (required capabilities), its validator, the planner, the dispatcher and `NotificationFanoutLog.cs` (12782 handler skipped, 12783 no handler selected). Skipped handlers are counted `skipped`.
2. **Tests:** `tests/Encina.UnitTests/Core/NotificationSelectionTests.cs`, `tests/Encina.GuardTests/Core/NotificationSelectionGuardTests.cs`.
3. **Modify** manifest, PublicAPI, changelog fragment.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```
CONTEXT:
- Dilemma 5 option A (pending).

TASK:
Filter handlers by declared capability.

KEY RULES:
- Empty or blank capability names are rejected; a rule that needs missing context denies with a coded Left (SPEC-002 DEC-006).

REFERENCE FILES:
- src/Encina/Dispatchers/Fanout/NotificationFanoutPlanner.cs
```

</details>

### Phase 5b: Handler filter for tenant and environment rules (PR-5b, 11 files, ~300 lines)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina/Notifications/NotificationHandlerCandidate.cs` (handler type and request context); **modify** `NotificationFanoutOptions.cs` (`FilterHandlers(Func<NotificationHandlerCandidate, Either<EncinaError, bool>>)`), its validator, the planner, the dispatcher (runs after the capability selection) and `EncinaErrorCodes.cs` (`encina.notification.selection_failed`, `Internal`, for a filter that throws). A `Left` from the filter fails the publish with that error; skipped and empty selections reuse ids 12782 and 12783.
2. **Tests:** `tests/Encina.UnitTests/Core/NotificationHandlerFilterTests.cs` (tenant rule, missing tenant denies, environment captured by the predicate, throwing filter), `tests/Encina.GuardTests/Core/NotificationHandlerFilterGuardTests.cs`.
3. **Modify** manifest, PublicAPI, changelog fragment.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5b</strong></summary>

```
CONTEXT:
- Dilemma 11 option A (pending). If Dilemma 5 option C is chosen, this is part of Phase 5.

TASK:
Add the per-type handler filter.

KEY RULES:
- A filter that lacks a tenant or other context returns a Left and the publish fails (SPEC-002 DEC-006); never skip silently on a failed lookup.
- Codes only in logs and tags.

REFERENCE FILES:
- src/Encina/Dispatchers/Fanout/NotificationFanoutPlanner.cs
```

</details>

### Phase 6: Quorum and first success (PR-6, 14 files, ~620 lines)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina/Options/NotificationCompletionMode.cs`, `src/Encina/Dispatchers/Fanout/NotificationCompletionExecutor.cs`.
2. **Modify** options, validator (quorum at least 1, timeout positive), `src/Encina/Errors/EncinaErrorCodes.cs`, dispatcher (including the zero-handler early return, Dilemma 14), `NotificationFanoutLog.cs` (12784 condition met, 12785 quorum not reached, 12786 quorum timeout) and `NotificationFanoutDiagnostics.cs` (the `cancelled` outcome value, only under Dilemma 4 option A).
3. Codes: `encina.notification.quorum_not_reached` (`Internal`), `encina.notification.quorum_timeout` (`Timeout`), `encina.notification.quorum_unreachable` (`Internal`, fewer selected handlers than the quorum); first success with every handler failed reuses `multiple_failures`, created here with `Internal` and without handler messages.
4. **Tests:** `tests/Encina.UnitTests/Core/NotificationQuorumTests.cs` (`FakeTimeProvider`, a type with no registered handler), `tests/Encina.PropertyTests/Core/NotificationQuorumPropertyTests.cs` (succeeds iff at least N succeed), `tests/Encina.GuardTests/Core/NotificationCompletionGuardTests.cs`.
5. **Modify** manifest, PublicAPI, changelog fragment.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 6</strong></summary>

```
CONTEXT:
- Dilemmas 1, 4, 7 and 14 (pending). IRequestContext deadline (#4382, ADR-055 R6) caps the quorum timeout only if it is on main.

TASK:
Add the completion modes with the codes and categories of the plan.

KEY RULES:
- Await every started handler before disposing the scope; caller cancellation is Cancelled; no exception escapes a handler task, including a wait that is cancelled.

REFERENCE FILES:
- src/Encina/Dispatchers/Encina.NotificationDispatcher.cs
- src/Encina/Dispatchers/Strategies/ParallelWhenAllDispatchStrategy.cs
- src/Encina/Errors/EncinaErrorCodes.cs
```

</details>

### Phase 7: Dead-letter port (PR-7, 12 files, ~400 lines)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina/Notifications/INotificationDeadLetterHandler.cs` (`ValueTask<Either<EncinaError, Unit>> HandleAsync(NotificationFailure failure, CancellationToken cancellationToken = default)`) and `NotificationFailure.cs` (publish identity, tenant id, notification, handler type, error code, exception, first-failed UTC time).
2. **Modify** options (capture flag, off by default; under Dilemma 15 option A also a read-only `CapturesFailures` property on `NotificationDispatchOptions`), validator (enabling it with no registered handler fails at startup), dispatcher, `NotificationFanoutLog.cs` (12787 capture failed), `EncinaErrorCodes.cs` (`encina.notification.failure_capture_failed`, `Internal`).
3. **Tests:** `tests/Encina.UnitTests/Core/NotificationDeadLetterDispatchTests.cs` (including: caller cancellation captures nothing), `tests/Encina.GuardTests/Core/NotificationFailureGuardTests.cs`. The contract test of the port runs against the real adapter in pull request 8.
4. **Modify** manifest, PublicAPI, changelog fragment.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 7</strong></summary>

```
CONTEXT:
- Dilemma 3 option B (pending). Core must not reference Encina.Messaging.

TASK:
Add the port and call it for each failed handler of a configured type.

KEY RULES:
- A Left from the port makes the publish a Left (failure_capture_failed); never swallowed.
- Cancellations caused by a completion condition are not captured.
- Caller cancellation is never captured (ADR-062 R5): a shutdown writes no dead letters.

REFERENCE FILES:
- src/Encina/Dispatchers/Encina.NotificationDispatcher.cs
```

</details>

### Phase 8: Dead-letter adapter (PR-8, 14 files, at most 15, ~550 lines)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.Messaging/DeadLetter/DeadLetterNotificationFailureHandler.cs` (implements the port over `DeadLetterSourceCapture`; builds `SourceMessageId` as in design choice 3) and, under Dilemma 15 option A, `DeadLetterNotificationFanoutValidator.cs` (`IValidateOptions<NotificationDispatchOptions>`).
2. **Modify** `DeadLetterSourcePatterns.cs` (`NotificationFanout`), `DeadLetterOptions.cs` (`IntegrateWithNotificationFanout`, default true like its siblings; the per-type capture flag stays the opt-in), `DeadLetterSourceCapture.cs` (flag switch), `DeadLetterOrchestrator.cs` (counted patterns list), `MessagingServiceCollectionExtensions.cs` (`TryAddSingleton` in `AddDeadLetterQueueServices`).
3. **Tests:** `tests/Encina.UnitTests/Messaging/DeadLetter/DeadLetterNotificationFailureHandlerTests.cs` (idempotent key, injectivity cases, reserved tenant, a replay that fails again per Dilemma 12, the flag-off combination per Dilemma 15, DI with `ValidateOnBuild` and `ValidateScopes`), `tests/Encina.GuardTests/Messaging/DeadLetterNotificationFailureHandlerGuardTests.cs`, `tests/Encina.ContractTests/Messaging/NotificationDeadLetterHandlerContractTests.cs`.
4. **Modify** `.github/coverage-manifest/Encina.Messaging.json`, `src/Encina.Messaging/PublicAPI.Unshipped.txt`, changelog fragment.
5. **Modify** `tests/Encina.IntegrationTests/Messaging/DeadLetter/DeadLetterSourcesEndToEndScenario.cs`: capture `NotificationFanout` inside an existing scenario step, so the ten provider classes run it unchanged; if they need edits, those are a following pull request. One spare file for existing tests that enumerate the source patterns; under Dilemma 12 option B it goes to `DeadLetterManager.cs`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 8</strong></summary>

```
CONTEXT:
- Dilemma 3 option B, Dilemmas 12 and 15 (pending). The ten stores keep a unique (SourcePattern, SourceMessageId) key; no schema change.

TASK:
Implement the port over DeadLetterSourceCapture.

KEY RULES:
- Hash input is length-prefixed (tenant or the reserved default segment, publish identity, handler FullName); FirstFailedAtUtc is UTC from TimeProvider; replay publishes to all handlers and the XML doc says so.

REFERENCE FILES:
- src/Encina.Messaging/DeadLetter/DeadLetterSourceCapture.cs
- src/Encina.Messaging/DeadLetter/DeadLetterOrchestrator.cs
```

</details>

### Phase 9: Delay between handler starts (PR-9, 9 files, ~250 lines)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina/Dispatchers/Fanout/NotificationStartPacer.cs` (internal; reserves start slots and awaits through `TimeProvider`, so the strategy classes are not changed).
2. **Modify** options (`DelayBetweenHandlers`), validator, dispatcher.
3. **Tests:** `tests/Encina.UnitTests/Core/NotificationStartPacerTests.cs` (`FakeTimeProvider`), `tests/Encina.GuardTests/Core/NotificationStartPacerGuardTests.cs`.
4. **Modify** manifest, PublicAPI, changelog fragment.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 9</strong></summary>

```
CONTEXT:
- Design choice 9. MaxDegreeOfParallelism already caps concurrency.

TASK:
Add the delay between handler starts.

KEY RULES:
- TimeProvider and the caller's token; no Thread.Sleep; no own rate limiter.

REFERENCE FILES:
- src/Encina/Options/NotificationDispatchOptions.cs
- src/Encina/Dispatchers/Encina.NotificationDispatcher.cs
```

</details>

### Phase 10: Circuit-breaker awareness and per-handler limits (PR-10a about 8 files and PR-10b at most 15 files, after #4380)

<details>
<summary><strong>Tasks</strong></summary>

1. Prerequisite: `Encina.Resilience` offers a circuit-state query and the partitioned rate-limit core.
2. **PR-10a (core):** add the port "may this handler run", apply it in the dispatcher (skipped handlers are counted `skipped`, log id 12788), with `tests/Encina.UnitTests/Core/NotificationHandlerAdmissionTests.cs`, manifest, PublicAPI, fragment.
3. **PR-10b (resilience package):** the adapter and its registration, with `tests/Encina.GuardTests/Resilience/NotificationHandlerAdmissionGuardTests.cs`, `tests/Encina.ContractTests/Resilience/NotificationHandlerAdmissionContractTests.cs`, a unit test, manifest, PublicAPI, fragment. If it needs more than 15 files, the circuit query and the limiter are two pull requests.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 10</strong></summary>

```
CONTEXT:
- Gated on #4380; do not start before the query exists on main.

TASK:
Consume it.

KEY RULES:
- No new breaker or limiter; a skipped handler does not count toward a quorum.
- A failed admission lookup is a visible failure of that handler, never a silent skip.

REFERENCE FILES:
- docs/plans/resilience-foundation-implementation-plan-4380.md
```

</details>

### Phase 11: Load and benchmarks (PR-11, 3 files, ~300 lines)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `tests/Encina.LoadTests/Core/NotificationFanoutLoadTests.cs` (many handlers under delay and quorum), `tests/Encina.BenchmarkTests/Encina.Benchmarks/NotificationFanoutBenchmarks.cs` (each setting against plain `Sequential`), `tests/Encina.IntegrationTests/Core/NotificationFanout.md` (justification for the dispatcher: in process; the new dead-letter source is covered on the ten providers by the end-to-end scenario of phase 8).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 11</strong></summary>

```
CONTEXT:
- The dispatcher is on the publish hot path.

TASK:
Add the load test, the benchmark and the justification.

KEY RULES:
- BenchmarkSwitcher; verify the filter with --list flat; outputs under artifacts/.

REFERENCE FILES:
- tests/Encina.BenchmarkTests/Encina.Benchmarks/
```

</details>

### Phase 12: Documentation and ADR (PR-12, 7 files, ~320 lines)

<details>
<summary><strong>Tasks</strong></summary>

1. Through `docs-writer`: `docs/features/notification-fanout.md` (configuration and use-case examples, step order, replay and cancellation contracts, choosing a strategy), `src/Encina/README.md`, `docs/INVENTORY.md`, `ROADMAP.md`, `docs/features/dead-letter-queue.md` (the `IntegrateWith*` flag table and the sources, including the new one and Dilemmas 12 and 15), an ADR for Dilemmas 1, 2, 3, 6, 7, 11, 12 and 13 (ADR number assigned when the ADR pull request opens) and `docs/architecture/adr/index.md`.
2. Verification: XML documentation (summary, remarks, parameters, returns, example) on every new public API of the earlier phases; `dotnet build Encina.slnx --configuration Release` with 0 errors and 0 warnings; `dotnet test Encina.slnx --configuration Release` passing, with every applicable flag at its manifest target.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 12</strong></summary>

```
CONTEXT:
- Document merged behavior only.

TASK:
Write the feature page, the README and index updates and the ADR.

KEY RULES:
- encina-docs skill; no typed coverage figures.

REFERENCE FILES:
- docs/plans/notification-fanout-implementation-plan-341.md
```

</details>

### If Dilemma 3 option A is chosen

Pull requests 7 and 8 gain a handler column and a handler-filtered replay, followed by one pull request per provider package (ten: three ADO.NET, three Dapper, three EF Core and MongoDB), each at most 15 files, with integration tests on the shared `[Collection("<Family>-<Database>")]` fixtures. MySQL uses backtick identifiers, PostgreSQL case-sensitive quoted names. That split is planned when the decision is taken.

---

## Research

### Relevant Standards & Specifications

| Standard | Requirement | Key Details |
|----------|-------------|-------------|
| ADR-001, ADR-006 | Railway results | Design choice 8 |
| ADR-062 | One category per code; no `FailedPrecondition` before #3420 | Only `Internal`, `Timeout` and `Cancelled` are used |
| ADR-054 point 4, D3, D4 | Meter names, units, tenant tag | Design choice 10 |
| ADR-055 R1, R6 | One resilience family, deadline in the context | Design choices 4 and 9 |
| SPEC-002 DEC-006 | Fail closed | Design choices 5 and 11 |
| EIP Message Router, Scatter-Gather | Industry comparison | Selection and quorum |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|----------------------|
| `NotificationDispatchOptions`, `INotificationDispatchStrategy` | `src/Encina/Options/`, `src/Encina/Dispatchers/Strategies/` | Extended, not duplicated |
| `Encina.NotificationDispatcher` | `src/Encina/Dispatchers/` | Applies the plan |
| `EncinaErrors`, `ErrorCategory`, `EncinaErrorCodes` | `src/Encina/Errors/` | Codes |
| `EncinaDiagnostics.ActivitySource`, meter `Encina` | `src/Encina/Diagnostics/` | Spans and instruments |
| `DeadLetterSourceCapture`, `DeadLetterContext` | `src/Encina.Messaging/DeadLetter/` | Adapter |
| `TimeProvider` | BCL | Delay and quorum timeout |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina` (new field `NotificationFanout`) | 12780-12789 | Ids 12780-12788 used, packed; 12789 spare. Family sub-range of the 50-id slot 12750-12799: 12750-12759 #144, 12760-12779 #153 and #154, 12790-12799 #342; 12800 onwards belongs to other plans |

Per #4790 (decided), the 12200-12999 tail is filled first.

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Production, new | 18 (plus Phase 10) | Options, planner, executor, pacer, enums, attributes, resolver, candidate, diagnostics, log, port, adapter, validator |
| Production, edited | about 38 touches | Dispatcher, options, error codes, dead-letter files |
| Tests | about 35 | Unit, guard, contract, property, load, benchmark, justification |
| Manifests, PublicAPI, changelog | about 38 touches | Over the pull requests |
| Documentation | 7 | Phase 12 |
| **Total** | **about 140 touches** | PR-1 4, PR-2 13, PR-3 6, PR-4 15, PR-5 11, PR-5b 11, PR-6 14, PR-7 12, PR-8 14 (at most 15), PR-9 9, PR-10a about 8, PR-10b at most 15, PR-11 3, PR-12 7 |

### Per-file coverage targets

Manifest values of existing files are kept or raised, never lowered. Every non-zero guard value names its guard test, added in the pull request that creates or first targets the file. `Encina` and `Encina.Messaging` grant `Encina.GuardTests`, `Encina.ContractTests` and `Encina.PropertyTests` access to internals.

| File | Unit | Guard | Property | Contract | Integration | Guard test (PR) | Justification |
|------|-----:|------:|---------:|---------:|------------:|-----------------|---------------|
| `Options/NotificationDispatchOptions.cs` | 95 | 60 | 0 | 0 | 0 | `NotificationFanoutGuardTests` (2) | `For<T>` checks its argument; the rest are plain properties. |
| `Options/NotificationFanoutOptions.cs` | 95 | 60 | 0 | 0 | 0 | `NotificationFanoutGuardTests` (2) | Argument-checked configuration members. |
| `Options/NotificationFanoutOptionsValidator.cs` | 95 | 60 | 0 | 0 | 0 | `NotificationFanoutGuardTests` (2) | Null arguments and each invalid value are guard cases. |
| `Dispatchers/Fanout/NotificationFanoutPlanner.cs` | 90 | 60 | 70 | 0 | 0 | `NotificationFanoutGuardTests` (2) | Argument checks and the build path; ordering is property-tested. |
| `Dispatchers/Fanout/NotificationCompletionExecutor.cs` | 90 | 50 | 70 | 0 | 0 | `NotificationCompletionGuardTests` (6) | Argument checks; every outcome has a unit case and the quorum invariant a property. |
| `Dispatchers/Fanout/NotificationStartPacer.cs` | 95 | 60 | 0 | 0 | 0 | `NotificationStartPacerGuardTests` (9) | Constructor checks its clock and delay. |
| `Dispatchers/Encina.NotificationDispatcher.cs` | 90 | 20 | 0 | 0 | 0 | `NotificationFanoutGuardTests` (2) | Keeps the manifest unit value; guard tests reach it through `Publish`. |
| `Core/Encina.cs` | 98 | 44 | 0 | 71 | 0 | `Core/EncinaGuardTests` (2) | Keeps the manifest values. |
| `Core/ServiceCollectionExtensions.cs` | 96 | 86 | 0 | 92 | 0 | `Core/ServiceCollectionExtensionsGuardTests` (2) | Keeps the manifest values. |
| `Notifications/NotificationHandlerCandidate.cs` | 90 | 80 | 0 | 0 | 0 | `NotificationHandlerFilterGuardTests` (5b) | Checked constructor arguments. |
| `DeadLetter/DeadLetterNotificationFanoutValidator.cs` (Messaging) | 95 | 60 | 0 | 0 | 0 | `DeadLetterNotificationFailureHandlerGuardTests` (8) | Null arguments and the rejected combination are guard cases. |
| `Errors/EncinaErrorCodes.cs` | 0 | 0 | 0 | 0 | 0 | none | Constants only, no coverable lines. |
| `Diagnostics/EventIdRanges.cs` | 95 | 0 | 0 | 0 | 0 | none | Constants read by the allocation tests; no parameters. |
| `Diagnostics/NotificationFanoutDiagnostics.cs`, `NotificationFanoutLog.cs` | 80 | 0 | 0 | 0 | 0 | none | Internal recording and generated logging with no argument checks for a guard test to reach. |
| `Options/NotificationCompletionMode.cs`, `Notifications/NotificationHandlerPriority.cs`, `INotificationHandlerPriorityResolver.cs`, `INotificationDeadLetterHandler.cs` | 0 | 0 | 0 | 0 | 0 | none | Enums and interfaces with no executable code. |
| `Notifications/NotificationPriorityAttribute.cs` | 90 | 80 | 0 | 0 | 0 | `NotificationPriorityGuardTests` (4) | Constructor validates the value. |
| `Notifications/AttributeNotificationHandlerPriorityResolver.cs` | 95 | 80 | 0 | 80 | 0 | `NotificationPriorityGuardTests` (4) | Checks the handler type; contract-tested. |
| `Notifications/NotificationCapabilitiesAttribute.cs` | 90 | 80 | 0 | 0 | 0 | `NotificationSelectionGuardTests` (5) | Rejects null and blank capabilities. |
| `Notifications/NotificationFailure.cs` | 90 | 80 | 0 | 0 | 0 | `NotificationFailureGuardTests` (7) | Checked constructor arguments. |
| `DeadLetter/DeadLetterNotificationFailureHandler.cs` (Messaging) | 90 | 60 | 0 | 60 | 0 | `DeadLetterNotificationFailureHandlerGuardTests` (8) | Checked arguments; contract-tested; stores below have their own integration tests. |
| `DeadLetter/DeadLetterSourcePatterns.cs` | 0 | 0 | 0 | 0 | 0 | none | Constants (manifest unit 0 kept). |
| `DeadLetter/DeadLetterOptions.cs` | 95 | 65 | 0 | 0 | 0 | `Messaging/DeadLetter/DeadLetterGuardTests` (8) | Keeps the manifest values. |
| `DeadLetter/DeadLetterOrchestrator.cs` | 96 | 10 | 0 | 0 | 40 | `Messaging/DeadLetter/DeadLetterGuardTests` (8) | Keeps the manifest values. |
| `DeadLetter/DeadLetterSourceCapture.cs` | 97 | 25 | 0 | 0 | 70 | `Messaging/DeadLetter/DeadLetterSourceCaptureGuardTests` (8) | Keeps the manifest values. |
| `MessagingServiceCollectionExtensions.cs` | 95 | 60 | 0 | 0 | 70 | `Messaging/ServiceCollectionExtensionsGuardTests` (8) | Keeps the manifest values. |

Guard test paths are under `tests/Encina.GuardTests/`. Phase 10b's adapter takes unit 90 and guard 60 with the guard test named in that phase, the 10a port interface takes 0 (no executable code), and edited files keep their values.

---

## Combined AI Agent Prompts

<details>
<summary><strong>Combined prompt for all phases</strong></summary>

```
PROJECT CONTEXT:
Encina is a pre-1.0 .NET 10 / C# 14 library; no backward compatibility, no [Obsolete]. Issue #341 adds opt-in fanout behaviors to in-process notification dispatch. Dilemmas 1 to 7 and 11 to 15 are pending the maintainer: do not brief a phase before its Dilemmas are answered.

IMPLEMENTATION OVERVIEW:
PR-1 range; PR-2 per-type options and plan; PR-3 observability; PR-4 priority; PR-5 selection; PR-5b handler filter; PR-6 quorum and first success; PR-7 dead-letter port; PR-8 dead-letter adapter; PR-9 delay; PR-10a and PR-10b circuit and rate limits after #4380; PR-11 load and benchmarks; PR-12 docs and ADR.

KEY PATTERNS:
- Default behavior unchanged without configuration.
- Coded Left with a declared category; never EncinaError.Message in logs, tags, details or storage.
- TimeProvider; fail closed; registrations validated with ValidateOnBuild and ValidateScopes.
- PublicAPI, manifests and changelog through mechanical-fixer; documentation through docs-writer.

REFERENCE FILES:
- docs/plans/notification-fanout-implementation-plan-341.md
- src/Encina/Dispatchers/Encina.NotificationDispatcher.cs
- src/Encina/Options/NotificationDispatchOptions.cs
- src/Encina.Messaging/DeadLetter/DeadLetterSourceCapture.cs
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | No data reads; the handler descriptors are an in-memory type cache. |
| 2 | OpenTelemetry | ✅ | Phase 3: two instruments and two spans. |
| 3 | Structured Logging | ✅ | Phases 3 to 7: ids 12780-12787; Phase 10: 12788. |
| 4 | Health Checks | ❌ | In-process dispatch has no checkable dependency. |
| 5 | Validation | ❌ | Options are validated at startup (Phase 2); notification validation is #729. |
| 6 | Resilience | ⏭️ | Circuit awareness and rate limits wait for #4380 (Phase 10). |
| 7 | Distributed Locks | ❌ | Stateless dispatch. |
| 8 | Transactions | ❌ | The fanout mutates no data. |
| 9 | Idempotency | ⏭️ | Per-handler idempotency is #733; replay relies on it. |
| 10 | Multi-Tenancy | ✅ | Tenant tag and attribute per ADR-054 D4; tenant-qualified dead-letter ids (design choice 3); tenant-aware handler selection per Dilemma 11 (phase 5b under option A, out of scope under B). |
| 11 | Module Isolation | ⏭️ | Module routing is #358. |
| 12 | Audit Trail | ❌ | Delivery is infrastructure; the dead-letter record is the trace of a failure. |

---

## Prerequisites & Dependencies

| Item | Needed by | State |
|------|-----------|-------|
| #1220 handler completion gate | Order of steps, design choice 7 | Open, plan on main; see merge order |
| #733 per-handler idempotency | Replay safety | Open, plan on main; not blocking |
| #4380 `Encina.Resilience` | Phase 10 | Open |
| #4382 request deadline | Quorum timeout cap | Open; not blocking |
| #2112 aggregate error details | Existing aggregate | Open; not blocking |
| #358 inter-module events | Shares the options surface | Open, plan on main |
| #310 event mesh | Partial overlap (in-process fanout over bounded channels); a separate delivery path that does not use these settings | Open, plan on main |

---

## Next Steps

1. The maintainer answers Dilemmas 1 to 7 and 11 to 15 when work on #341 starts; the answers go in `## Maintainer Decisions`.
2. Open the split as sub-issues in the order of the phases and brief pull requests 1 and 2 first.
3. Agree the order with the lanes working on the dispatcher (#1220, #733, #729) before pull request 2.

# Implementation Plan: `Encina.Messaging` Inbox backlog and exhausted counts for `InboxHealthCheck`

> **Issue**: [#4993](https://github.com/dlrivada/Encina/issues/4993)
> **Type**: Feature
> **Complexity**: Medium (9 phases, two new store methods on 10 database providers, 58 files in 6 pull requests)
> **Estimated Scope**: ~450-600 lines of production code + ~900-1,100 lines of tests and documentation

---

## Summary

`InboxHealthCheck` (`src/Encina.Messaging/Health/InboxHealthCheck.cs`) proves connectivity only: it calls `IInboxStore.GetExpiredMessagesAsync(batchSize: 1)` and reports `expired_sample`. It cannot see a message that was received and never processed, or one that used up its retries. `IInboxStore` has no count query, while `IOutboxStore` already has `GetPendingCountAsync(maxRetries, ct)` and `GetExhaustedCountAsync(maxRetries, ct)`, used by `OutboxHealthCheck` with `OutboxHealthCheckOptions`. The plan of [#181](https://github.com/dlrivada/Encina/issues/181) (`docs/plans/encina-healthchecks-implementation-plan-181.md`, Design Choice 4, option A recommended and pending the maintainer) moved the "stuck message detection" item here.

What it implements:

- `IInboxStore.GetPendingCountAsync(int maxRetries, CancellationToken)` and `GetExhaustedCountAsync(int maxRetries, CancellationToken)`, both `Task<Either<EncinaError, int>>`. A message is pending when it is not processed (`ProcessedAtUtc IS NULL`) and `RetryCount < maxRetries`, exhausted when it is not processed and `RetryCount >= maxRetries`. The exhausted predicate is exactly the state in which `InboxOrchestrator` rejects a redelivery with `inbox.max_retries_exceeded` (`InboxOrchestrator.cs:222`), so the count and the orchestrator agree for every row the stores write (a row with `ProcessedAtUtc` set but a null `Response` is the one theoretical difference: the orchestrator tests `IsProcessed && Response != null`, the count tests `ProcessedAtUtc`).
- The two methods on every implementer: `InboxStoreADO` (SqlServer, PostgreSQL, MySQL), `InboxStoreDapper` (SqlServer, PostgreSQL, MySQL), `InboxStoreEF` (one class for the three EF Core databases) and `InboxStoreMongoDB`, plus the decorator `InstrumentedInboxStore`, the double `FakeInboxStore` and the two test doubles that implement the interface (`SabotagingInboxStore` in `tests/Encina.IntegrationTests/Messaging/InboxPipelineScenario.cs` and `StatefulInboxStore` in `tests/Encina.UnitTests/Messaging/Inbox/InboxOrchestratorRetryTests.cs`).
- A new `InboxHealthCheckOptions` (pending and exhausted warning and critical thresholds, the shape of `OutboxHealthCheckOptions`) and `InboxHealthCheck` reading `InboxOptions.MaxRetries`: Degraded at a warning threshold, Unhealthy at a critical one, the worse of the two statuses wins, and the connectivity probe stays (Design Choice 9, a Dilemma). `AddEncinaInbox` in `Encina.AspNetCore` takes the options.

Corrections to the issue found while reading `origin/main` (84323ad86): `tests/Encina.IntegrationTests/Messaging/DeadLetter/DeadLetterSourcesEndToEndScenario.cs` only consumes `IInboxStore` (`InScopeAsync<InboxOrchestrator, IInboxStore>`) and implements nothing, so it does not change; and `Encina.AspNetCore` is affected (the registration `AddEncinaInbox` builds `new InboxHealthCheck(store)`), which the issue's package list leaves unchecked.

Dilemma D15: error-code strings (Design Choice 15). The issue's item 3 says a store failure maps to the existing store error codes with no new `EncinaError` code; the plan recommends two per-operation strings (`inbox.get_pending_count_failed`, `inbox.get_exhausted_count_failed`) with no new error type or category. This departs from the literal wording of the issue; the maintainer decides.

Standards and specifications: AGENTS.md section 5 (provider coherence, all 10 database providers), section 6 (12 functions), section 9 (per-flag obligations, integration tests on real databases); ADR-001/006 (Railway Oriented Programming), ADR-048 (inbox record versus business transaction), ADR-062 (error category), ADR-018 (cross-cutting integration). The semantics mirror `IOutboxStore` (#1150, #1167).

Estimated scope: 58 distinct files (13 modified production files, 2 modified test doubles, 4 metadata files, 7 new and 28 modified test files, 4 documentation files), about 1,400-1,800 changed lines, shipped as six pull requests (A1, A2, A3, B1, B2, C; see "Pull request split"). The EF MySQL integration tests are skipped today ([#2086](https://github.com/dlrivada/Encina/issues/2086)), so "the same counts on all 10 providers" is demonstrated on 9 by the integration scenario; the EF MySQL variant runs through the same `InboxStoreEF` code on SqlServer and PostgreSQL and its skipped fact is added.

Affected packages: `Encina.Messaging` (interface, check, options), `Encina.ADO.SqlServer`, `Encina.ADO.PostgreSQL`, `Encina.ADO.MySQL`, `Encina.Dapper.SqlServer`, `Encina.Dapper.PostgreSQL`, `Encina.Dapper.MySQL`, `Encina.EntityFrameworkCore`, `Encina.MongoDB`, `Encina.OpenTelemetry`, `Encina.Testing.Fakes`, `Encina.AspNetCore`.

Provider category: Database (10): ADO.NET x3, Dapper x3, EF Core x3 (one `InboxStoreEF`), MongoDB. Not a transport, cache, lock or validation feature.

---

## Design Choices

<details>
<summary><strong>1. Query shape — two counts mirroring the outbox, or one count of unprocessed messages older than a threshold</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Two counts mirroring the outbox: pending and exhausted** | Provider coherence with `IOutboxStore` (same names, same predicate, same check shape); `RetryCount` and `InboxOptions.MaxRetries` already exist, so no schema change on any provider; the exhausted count is the exact state in which the orchestrator rejects a redelivery | A message is pending from the moment `AddAsync` commits (before the handler runs, ADR-048), so an in-flight message counts as pending for as long as its handler runs; the count has no age, so it cannot say how long a message has been waiting |
| **B) One count of unprocessed messages older than a threshold ("stuck by age", using `ReceivedAtUtc`)** | Ignores in-flight messages; "stuck" is measured in time, which is what an operator reasons about | Needs a `TimeProvider` cut-off argument and an age option; has no notion of retries, so a message that failed `MaxRetries` times and a message whose sender never redelivered look the same; diverges from `IOutboxStore`; `ReceivedAtUtc` is not indexed on any provider |

### Chosen Option: **A — two counts mirroring the outbox** (recommended, pending the maintainer)

### Rationale

- AGENTS.md section 5 asks for provider coherence and the outbox is the established precedent, so A needs no new concept and the check shape is already reviewed. This is the issue's own recommendation (its Alternatives Considered item 1, a Dilemma there, so it stays a Dilemma here).
- A wins in every deployment whose threshold is set above the handler concurrency (the default of 100 is far above it), which is the normal case; the in-flight caveat is documented in the XML docs and the health guide.
- B wins when "stuck" must mean "older than N minutes" for the host, for example a sender that never redelivers after a crash, because only an age separates an abandoned row from one that is being processed right now. The same age-based detection of claims past their lease is the subject of the follow-up named in the plan of [#3440](https://github.com/dlrivada/Encina/issues/3440) (`docs/plans/inbox-in-progress-outcome-implementation-plan-3440.md`, "Next Steps": `inbox-stuck-claims-health-check`, an issue file not yet opened as an issue), so B is not lost: it can be added later as a third member without changing A.
- **Class:** Dilemma

</details>

<details>
<summary><strong>2. Where the members live — on <code>IInboxStore</code>, in a new interface, or as default interface members</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Add the two members to `IInboxStore`** | One store abstraction per pattern, like `IOutboxStore`; the decorator, the fake and the check keep depending on one interface; the issue proposes it | Every implementer and double must change (12 types) |
| **B) A new interface (for example `IInboxBacklogStore`) that the stores also implement** | Existing implementers and doubles keep compiling | Two abstractions for one pattern, a store can implement one and not the other; a registration for the second interface in every provider |
| **C) Default interface members that return a "not supported" `Left`** | Nothing breaks | A compatibility layer (AGENTS.md section 3), and a silent gap on a provider that forgets to override |

### Chosen Option: **A — add the two members to `IInboxStore`**

### Rationale

- AGENTS.md section 3 forbids compatibility layers and aliases (C), and section 5 says abstractions are shared by all providers and differ only in implementation (B splits the abstraction). `IOutboxStore.GetPendingCountAsync` and `GetExhaustedCountAsync` are the precedent.
- Pre-1.0 there is no existing user to protect (AGENTS.md section 1), so the cost of A is only the 12 types (8 provider stores, the decorator, the fake and two doubles).
- **Class:** Settled
- **Settled by:** AGENTS.md section 3 (no compatibility layers), section 5 (provider coherence), `IOutboxStore.cs:90-115` (precedent) and the issue's Proposed Solution
- **Conditional:** holds for Design Choice 1 = A (two counts); if B (one age-based count) is chosen the members, their number and this row are revisited
- **Verified:** adversarial-reviewer 2026-12-09

</details>

<details>
<summary><strong>3. Landing order and pull request split — implementers first, the interface last</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Plain public methods on each provider family first (A1 ADO, A2 Dapper, A3 EF and MongoDB), then one pull request adds the interface members, the decorator, the fake and the two doubles (B1), then the check (B2)** | Every pull request builds alone and stays within 15 files and 1,500 lines (AGENTS.md section 11); each provider family lands with its own integration, guard and unit tests, so its per-flag targets are measured in the same pull request; adding a method that no interface names yet breaks nothing | The provider methods carry their own XML docs until B1 (they cannot use `<inheritdoc />` before the interface member exists); the shared scenario takes the two counts as delegates because the interface member does not exist yet in A1 to A3 |
| **B) Interface members, decorator, fake, doubles and all 8 providers in one pull request** | One reviewable change | 12 types plus metadata is 13 files before a single test; with tests it exceeds the limit and needs `size-exception-approved` on the issue and the pull request |
| **C) Interface first with the providers throwing or returning a "not supported" `Left`** | Small first pull request | Half of the providers (forbidden by the issue and AGENTS.md section 5) and a compatibility stub (section 3) |

### Chosen Option: **A — implementers first, interface last**

### Rationale

- The issue's Alternatives Considered item 2 (Settled) allows exactly this: "the members arrive with the implementers first; never half of the providers". Until B1 the new methods are additions without behavior change, and B1 only names them in the interface.
- The `InboxCountScenario` of A1 takes `(Func<int, CancellationToken, Task<Either<EncinaError, int>>> pending, Func<...> exhausted)` plus the `IInboxStore` used to arrange data (`AddAsync`, `MarkAsFailedAsync`, `MarkAsProcessedAsync` exist today), so it compiles before B1; the provider tests pass `store.GetPendingCountAsync` and `store.GetExhaustedCountAsync` as method groups.
- **Class:** Settled
- **Settled by:** AGENTS.md section 11 (one pull request, at most 15 files and 1,500 lines, each building alone) and section 5 (never half of the providers); the issue's Alternatives Considered item 2
- **Conditional:** holds for Design Choice 1 = A; a different query shape changes the members landing in B1 and the provider code of A1 to A3
- **Verified:** adversarial-reviewer 2026-12-09

</details>

<details>
<summary><strong>4. Meaning of pending and exhausted — the predicate</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `ProcessedAtUtc IS NULL AND RetryCount < maxRetries` (pending), `ProcessedAtUtc IS NULL AND RetryCount >= maxRetries` (exhausted)** | Same predicate as `IOutboxStore`; `>=` is the orchestrator's own rejection rule (`InboxOrchestrator.cs:222`); the same unprocessed test as `GetExpiredMessagesAsync` (`ProcessedAtUtc IS NOT NULL`); the three groups (pending, exhausted, processed) partition the table | A processed message with a `NULL` `Response` is still counted as processed (the stores always set both in `MarkAsProcessedAsync` and `CacheHandlerErrorAsync`, so no row has one without the other) |
| **B) Use `IsProcessed` (`ProcessedAtUtc` set and `Response` not null) as the processed test** | Matches the in-memory model of `InboxMessage` on MongoDB | Not expressible as one SQL predicate that the other providers share; no row can differ from A |
| **C) Count only rows whose `NextRetryAtUtc` is due** | "Due now" backlog | The inbox has no processor that retries on a schedule: a retry is a redelivery by the sender, so `NextRetryAtUtc` carries no obligation (the orchestrator never reads it) |

### Chosen Option: **A — the outbox predicate, with `ProcessedAtUtc IS NULL`**

### Rationale

- The exhausted rows are the ones for which `InboxOrchestrator` already answers `inbox.max_retries_exceeded` and (with `DeadLetterOptions.IntegrateWithInbox`, default true) captured a dead letter, so the count and the dead letter queue describe the same population.
- Exhausted rows are never purged (`GetExpiredMessagesAsync` takes processed rows only, #3010) and never requeued; the count therefore only grows until an operator removes them. That is a gap, recorded as the follow-up issue file [#5015](https://github.com/dlrivada/Encina/issues/5015), and it is why Design Choice 10 is a Dilemma.
- **Class:** Settled
- **Settled by:** `IOutboxStore.cs:90-115` (predicate), `InboxOrchestrator.cs:222` (rejection rule) and AGENTS.md section 5 (provider coherence)
- **Conditional:** holds for Design Choice 1 = A; under B the predicate is an age cut-off on `ReceivedAtUtc`
- **Verified:** adversarial-reviewer 2026-12-09

</details>

<details>
<summary><strong>5. Signature, argument rules and error codes</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Task<Either<EncinaError, int>> GetPendingCountAsync(int maxRetries, CancellationToken cancellationToken = default)` and the same for `GetExhaustedCountAsync`; negative `maxRetries` throws `ArgumentOutOfRangeException`; failure codes `inbox.get_pending_count_failed` and `inbox.get_exhausted_count_failed` through `EitherHelpers.TryAsync`** | Identical to `IOutboxStore` and to the per-operation code family of the inbox stores (`inbox.get_message_failed`, `inbox.get_expired_failed`); no new error type | An argument error is an exception, as in every store method (a programming error, not a business result) |
| **B) A `Left` for a negative `maxRetries`** | No exception | Differs from every store method; an invalid argument is a bug, not an operational failure |
| **C) Return `long`** | No overflow | MongoDB casts with `checked((int)count)` in the outbox; thresholds and the data dictionary of the check are `int` |

### Chosen Option: **A — the outbox signature and the existing code family**

### Rationale

- A store failure is a `Left` with an error code only (AGENTS.md section 3: `EncinaError.Message` never reaches logs or results); `EitherHelpers.TryAsync` already turns the provider exception into that `Left` for every other inbox method, so no new `EncinaError` type or ADR-062 category is introduced. The issue states the same ("no new `EncinaError` code (ADR-062)": the two code strings follow the existing family and add no new error shape).
- **Class:** Trivial
- **Settled by:** `IOutboxStore.cs:97-115`, `OutboxStoreADO.cs` (`GetPendingCountAsync`) and the existing inbox codes `inbox.get_message_failed` and `inbox.get_expired_failed`
- **Conditional:** holds for Design Choice 1 = A; the names, arguments and codes change under B
- **Verified:** adversarial-reviewer 2026-12-09

</details>

<details>
<summary><strong>6. Read isolation — counts are plain reads, never part of the business transaction</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Follow each store's existing read: ADO and Dapper `DbLease.Enlisted` (as `GetExpiredMessagesAsync`), EF on the injected context (as `GetExpiredMessagesAsync`), MongoDB without the session (as `GetMessageAsync` and `GetExpiredMessagesAsync`, ADR-048)** | Each provider behaves like its own existing inbox reads; MongoDB does not start its transaction snapshot from a health probe | The outbox counts on MongoDB use the session (`CountInSessionAsync`), so the two stores differ there on purpose |
| **B) An independent connection for every count** | Never enlisted | A second pooled connection per probe (ADR-048 limits) and unlike every other inbox read |
| **C) Mirror the outbox exactly (session on MongoDB)** | Textually identical code | A count inside a business transaction session would read a snapshot and could start one; the inbox constructor documents that its reads are plain for exactly this reason |

### Chosen Option: **A — the same isolation as each store's existing reads**

### Rationale

- The health check runs outside any request, so there is no business transaction; the isolation only matters if a store is reused inside one, and then consistency with the neighboring read is the safe rule.
- **Class:** Trivial
- **Settled by:** ADR-048 and the `InboxStoreMongoDB` constructor remarks (reads are plain), `InboxStoreADO.GetExpiredMessagesAsync` (`DbLease.Enlisted`)
- **Conditional:** holds for Design Choice 1 = A; revisit if B is chosen
- **Verified:** adversarial-reviewer 2026-12-09

</details>

<details>
<summary><strong>7. Health check shape — constructor, options type and the status rule</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `InboxHealthCheck(IInboxStore store, InboxOptions inboxOptions, InboxHealthCheckOptions? options = null)`; `InboxHealthCheckOptions` declared next to the check with `PendingMessageWarningThreshold`, `PendingMessageCriticalThreshold`, `ExhaustedMessageWarningThreshold`, `ExhaustedMessageCriticalThreshold`; status is the worse of the two; data keys like the outbox (`pending_count`, `exhausted_count`, `max_retries`, the four thresholds)** | The shape reviewers already know from `OutboxHealthCheck`; the old one-argument constructor is replaced, not kept beside the new one (AGENTS.md section 3) | Callers of the old constructor change (`AddEncinaInbox` and five call sites in three test files) |
| **B) Keep the old constructor and add an overload** | Fewer edits | Two entry points for one check, a compatibility layer |
| **C) Read the thresholds from `InboxOptions`** | One options class | Mixes the host's processing options with monitoring options; `OutboxOptions` does not do it |

### Chosen Option: **A — mirror `OutboxHealthCheck`**

### Rationale

- `AddEncinaInbox` resolves `InboxOptions` with `sp.GetService<InboxOptions>() ?? new InboxOptions()`, exactly as `AddEncinaOutbox` does for `OutboxOptions`; `InboxOptions` is registered as a singleton by `RegisterInbox` (`MessagingServiceCollectionExtensions.cs`).
- A failed count returns `Unhealthy` with the error code only (the `StoreFailure` helper of the outbox check), never `EncinaError.Message` (AGENTS.md section 3).
- **Class:** Trivial
- **Settled by:** `OutboxHealthCheck.cs` and `OutboxHealthCheckOptions` (#1167) and AGENTS.md section 3 (no compatibility layers)
- **Conditional:** holds for Design Choice 1 = A, Design Choice 8 (the base tags `["database","messaging"]`; the `["ready", ...]` base tags return if it is answered B) and Design Choice 9 (the probe in the data keys and the query order)
- **Verified:** adversarial-reviewer 2026-12-09

</details>

<details>
<summary><strong>8. Readiness tag — the inbox check stops being tagged <code>ready</code></strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Drop `ready` from the default tags of `InboxHealthCheck` and register with `CombineTagsWithoutReady` in `AddEncinaInbox`; a host that wants it opts in with `tags: ["ready"]`** | A backlog is seen by every instance at once, so a `ready` tag would take the whole fleet out of rotation for a problem that removing instances cannot fix; the outbox check made the same decision | Behavior change: the check no longer fails readiness when the store is unreachable (the database health check owns connectivity) |
| **B) Keep `ready` (today's tags)** | No behavior change | With thresholds, a backlog or one exhausted message turns readiness Degraded or Unhealthy |

### Chosen Option: **A — not tagged `ready` by default** (recommended, pending the maintainer)

### Rationale

- The `OutboxHealthCheck` remarks and `AddEncinaOutbox` state the same rule and the opt-in (#1167); the behavior change is acceptable pre-1.0 (AGENTS.md section 1).
- The plan of [#454](https://github.com/dlrivada/Encina/issues/454) (`docs/plans/kubernetes-health-probes-implementation-plan-454.md`, Design Choice 9) records that today the inbox carries `ready` and the outbox does not, and recommends keeping that tagging. The two plans decide the same tag in opposite ways, so this is a Dilemma to answer together with #454.
- B wins for a host with no separate database check that relies on the inbox check to take pods out of rotation when the inbox store is unreachable; with thresholds, B also takes the fleet out of rotation on a backlog every instance sees.
- **Class:** Dilemma

</details>

<details>
<summary><strong>9. The connectivity probe — keep <code>GetExpiredMessagesAsync(batchSize: 1)</code> or drop it</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Keep the probe and its `expired_sample` data key beside the two counts** | The issue asks for it; existing consumers of the `expired_sample` key keep it; the expired-query path (the purge path) stays proven | A third query per probe; the two counts already prove connectivity, so the probe adds no information about reachability |
| **B) Drop the probe** | Two queries per probe, like `OutboxHealthCheck`; simpler check | Removes the `expired_sample` key; the expired-query path is no longer exercised by the check |

### Chosen Option: **A — keep the probe** (recommended, pending the maintainer)

### Rationale

- The issue's Proposed Solution says "keeping the connectivity probe", and removing a data key is a visible change, so A is the conservative reading.
- If the probe is kept it runs first, so a store that cannot be reached fails fast on the cheapest query; no convention covers this position, so it is part of this choice (if B, the first query is the pending count).
- B wins when the probe runs very often against a large inbox (every query counts) or when the outbox's two-query shape is preferred for coherence.
- **Class:** Dilemma

</details>

<details>
<summary><strong>10. Default thresholds — the outbox defaults, or inbox-specific ones</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The outbox defaults: pending warning 100 and critical 1000; exhausted warning 1 and critical 100** | Coherent across the two patterns; one documented default; an exhausted message (a handler failed `MaxRetries` times) is a real failure and is reported at once | The inbox has no requeue and never purges exhausted rows, so one poison message keeps the check Degraded until an operator deletes the row (a gap recorded in [#5015](https://github.com/dlrivada/Encina/issues/5015)); in-flight messages count as pending |
| **B) Inbox-specific defaults (for example exhausted warning `int.MaxValue`)** | No permanent Degraded state after one dead-lettered message | Hides the failure by default; two default sets to document |

### Chosen Option: **A — the outbox defaults** (recommended, pending the maintainer)

### Rationale

- The dead letter queue already holds the exhausted request (`DeadLetterOptions.IntegrateWithInbox`, default true), so an operator has the evidence and the row can be removed; hiding the count by default would turn the new signal off for the failure it exists to show. The thresholds are options, so a host can raise them.
- B wins for a host that tolerates poison messages and wants the check clean until a row count grows, before the follow-up gives the inbox a requeue or purge.
- **Class:** Dilemma

</details>

<details>
<summary><strong>11. Threshold validation — setters reject negative values</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `field`-backed setters throw `ArgumentOutOfRangeException` for a negative value (the style of `InboxOptions.PurgeBatchSize`); no cross-property rule, so a warning of `int.MaxValue` still means "never report Degraded" as `OutboxHealthCheckOptions` documents** | A misconfiguration fails when it is assigned, at configuration time, before the first probe; the issue lists validation as integrated; keeps the documented `int.MaxValue` disable value | A warning above critical is accepted (`Classify` tests critical first, so the result is still correct) |
| **B) No validation (as `OutboxHealthCheckOptions` today)** | Smallest | A negative threshold is always exceeded |
| **C) `IValidateOptions<T>` with `ValidateOnStart`** | The framework's mechanism | The options are a plain object passed to `AddEncinaInbox`, not bound from `IOptions`, so there is nothing to validate on start |

### Chosen Option: **A — guarded setters, no cross-property rule**

### Rationale

- `InboxOptions` already uses `field` setters with `ArgumentOutOfRangeException.ThrowIf*`. The outbox options have no validation; fixing them is outside this issue and is recorded as [#5017](https://github.com/dlrivada/Encina/issues/5017).
- **Class:** Trivial
- **Settled by:** `InboxOptions.cs` (`PurgeBatchSize`, `PurgeInterval` setters) and the `OutboxHealthCheckOptions` remarks (`int.MaxValue` as the disable value)
- **Conditional:** holds for Design Choice 1 = A (the four thresholds exist because there are two counts)
- **Verified:** adversarial-reviewer 2026-12-09 (the first draft's `Validate()` rule was broken by the review and removed)

</details>

<details>
<summary><strong>12. The decorator forwards the counts without a span</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `InstrumentedInboxStore` forwards both methods with no activity** | Identical to `InstrumentedOutboxStore.cs:108-113`; a health probe is not a message flow worth a span per probe | The issue says "wrap them in `InstrumentedInboxStore`"; a forward is the minimal wrap |
| **B) Start an `encina.inbox.count` activity per call** | The probe is visible in traces | A span per health probe is noise at a probe interval of seconds; no outbox counterpart |

### Chosen Option: **A — forward without a span**

### Rationale

- The wrap the issue asks for is the forward; the outbox decorator is the precedent.
- **Class:** Trivial
- **Settled by:** `InstrumentedOutboxStore.cs:108-113`
- **Conditional:** holds for Design Choice 1 = A

</details>

<details>
<summary><strong>13. Position of the <code>options</code> parameter of <code>AddEncinaInbox</code></strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `AddEncinaInbox(builder, name, InboxHealthCheckOptions? options = null, tags = null, failureStatus = null)`** | The same order as `AddEncinaOutbox` and `AddEncinaSaga`; one rule for every pattern | A positional caller that passed `tags` as the third argument breaks (pre-1.0, no compatibility, AGENTS.md section 1) |
| **B) Append `options` after `failureStatus`** | No positional break | Differs from its siblings |

### Chosen Option: **A — the sibling order**

### Rationale

- Provider and pattern coherence; callers use named arguments or the defaults, and the break is acceptable pre-1.0.
- **Class:** Trivial
- **Settled by:** `HealthCheckBuilderExtensions.AddEncinaOutbox` and `AddEncinaSaga` signatures and AGENTS.md section 1 (pre-1.0, breaking changes encouraged)
- **Verified:** adversarial-reviewer 2026-12-09

</details>

<details>
<summary><strong>14. Order of the two counts in <code>CheckHealthCoreAsync</code></strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Pending, then exhausted; the first `Left` returns `Unhealthy` with the error code only** | The order and the failure handling of `OutboxHealthCheck` | None |
| **B) Exhausted, then pending** | None | Differs from the outbox for no gain |

### Chosen Option: **A — pending, then exhausted**

### Rationale

- The order has no observable effect except which error code a doubly failing store reports; the outbox order is the convention. Where the connectivity probe runs relative to the counts has no convention to cite, so it is part of Design Choice 9 (probe first if kept).
- **Class:** Trivial
- **Settled by:** `OutboxHealthCheck.cs` (`CheckHealthCoreAsync` order and `StoreFailure`)
- **Conditional:** holds for Design Choice 1 = A

</details>

<details>
<summary><strong>15. The two new error-code strings against the issue's "no new <code>EncinaError</code> code"</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Two per-operation strings (`inbox.get_pending_count_failed`, `inbox.get_exhausted_count_failed`) through `EitherHelpers.TryAsync`, no new error type or category** | The inbox family already has one string per operation; the outbox counts have theirs; diagnostics tell the two queries apart | Two strings the issue's wording could be read as forbidding |
| **B) Reuse an existing inbox store code for both, as the issue's item 3 reads literally ("maps to the existing store error codes; no new `EncinaError` code (ADR-062)")** | No new string; follows the issue text word for word | One code for two different operations and for the expired-message query: a log or a health result cannot tell which query failed |

### Chosen Option: **A — per-operation strings** (recommended, pending the maintainer)

### Rationale

- The plan departs from the literal wording of the issue's item 3 and asks the maintainer to confirm: A reads "no new `EncinaError` code" as "no new error type or category" (ADR-062 is unchanged), because every inbox and outbox store method already has its own code string.
- A wins when an operator reads the health result data or a trace and needs to know which query failed; B wins when the code set must stay frozen (for example a published error-code list or an alert keyed to the existing codes).
- **Class:** Dilemma

</details>

<details>
<summary><strong>16. XML documentation of the provider methods — explicit docs stay</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The eight provider methods keep their own `<summary>` docs permanently** | A1 to A3 compile without a documented interface member (a bare `<inheritdoc />` compiles before B1 but has nothing to inherit and documents nothing, and a `cref` to the missing interface member fails with CS1574); B1 stays at 14 files | The other members of those stores use `<inheritdoc />`, so the two new methods are inconsistent and the text can drift |
| **B) A mechanical pull request after B1 converts the eight files to `<inheritdoc />`** | Consistent docs | One more pull request of 8 files for no behavior change |
| **C) Convert inside B1** | One step | B1 would be 22 files, over the limit of AGENTS.md section 11 |

### Chosen Option: **A — explicit docs stay**, with B available as a later `mechanical-fixer` pull request if drift appears

### Rationale

- C is forbidden by the 15-file limit and B costs a pull request for cosmetics; the explicit docs are short and describe the same predicate as the interface.
- **Class:** Trivial
- **Settled by:** AGENTS.md section 11 (at most 15 files per pull request) and Design Choice 3 (the interface lands last)
- **Conditional:** holds for Design Choice 1 = A
- **Verified:** adversarial-reviewer 2026-12-09

</details>

---

## Implementation Phases

### Phase 1: Core Contract — the two members and their documentation

<details>
<summary><strong>Tasks</strong></summary>

1. **`src/Encina.Messaging/Inbox/IInboxStore.cs`** (modify), namespace `Encina.Messaging.Inbox`: add `Task<Either<EncinaError, int>> GetPendingCountAsync(int maxRetries, CancellationToken cancellationToken = default)` and `Task<Either<EncinaError, int>> GetExhaustedCountAsync(int maxRetries, CancellationToken cancellationToken = default)` after `GetExpiredMessagesAsync`. XML docs copy the structure of `IOutboxStore.cs:90-115`: pending is "not processed and `RetryCount < maxRetries`, whether received now or waiting for a redelivery (an in-flight message counts)", exhausted is "not processed and `RetryCount >= maxRetries`, the state in which `InboxOrchestrator` rejects a redelivery with `inbox.max_retries_exceeded`", `<param name="maxRetries">` refers to `InboxOptions.MaxRetries`, `<exception cref="ArgumentOutOfRangeException">` for a negative value.
2. `src/Encina.Messaging/PublicAPI.Unshipped.txt`: the two `Encina.Messaging.Inbox.IInboxStore.*` lines (handed to `mechanical-fixer` at implementation).
3. This file lands in pull request B1, after the providers (Design Choice 3).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina is pre-1.0, .NET 10 / C# 14, nullable enabled, no backward compatibility, Railway Oriented
Programming (Either<EncinaError, T>). Issue #4993 adds a pending and an exhausted count to IInboxStore so
InboxHealthCheck can detect stuck messages, mirroring IOutboxStore.GetPendingCountAsync/GetExhaustedCountAsync.
The eight provider implementations already contain the two methods (pull requests A1-A3 landed first).
TASK: Add GetPendingCountAsync(int maxRetries, CancellationToken) and GetExhaustedCountAsync(int maxRetries,
CancellationToken) returning Task<Either<EncinaError, int>> to src/Encina.Messaging/Inbox/IInboxStore.cs with
XML docs (summary, param, returns, ArgumentOutOfRangeException for a negative maxRetries, the in-flight remark).
KEY RULES: no [Obsolete], no default interface members; zero warnings; update PublicAPI.Unshipped.txt; every
implementer and test double must compile in the same pull request (Phases 5).
REFERENCE FILES: src/Encina.Messaging/Outbox/IOutboxStore.cs (lines 90-115), src/Encina.Messaging/Inbox/IInboxStore.cs,
src/Encina.Messaging/Inbox/InboxOrchestrator.cs (line 222)
```

</details>

### Phase 2: ADO.NET providers — `InboxStoreADO` on SqlServer, PostgreSQL, MySQL

<details>
<summary><strong>Tasks</strong></summary>

1. **`src/Encina.ADO.SqlServer/Inbox/InboxStoreADO.cs`**, **`src/Encina.ADO.PostgreSQL/Inbox/InboxStoreADO.cs`**, **`src/Encina.ADO.MySQL/Inbox/InboxStoreADO.cs`** (modify): add `public async Task<Either<EncinaError, int>> GetPendingCountAsync(int maxRetries, CancellationToken cancellationToken = default)` and `GetExhaustedCountAsync` with their own XML docs (Design Choice 3). Each: `ArgumentOutOfRangeException.ThrowIfNegative(maxRetries)`, then `EitherHelpers.TryAsync(async () => { using var lease = DbLease.Enlisted(_connection, _transactionAccessor); ... SELECT COUNT(*) FROM {_tableName} WHERE ProcessedAtUtc IS NULL AND RetryCount < @MaxRetries ... Convert.ToInt32(await ExecuteScalarAsync(...), CultureInfo.InvariantCulture) }, "inbox.get_pending_count_failed")` and `... RetryCount >= @MaxRetries ... "inbox.get_exhausted_count_failed"`. Copy the outbox implementation of each provider (`src/Encina.ADO.*/Outbox/OutboxStoreADO.cs`); the inbox files already have `AddParameter`, `ExecuteReaderAsync` and `ExecuteNonQueryAsync` helpers, so add an `ExecuteScalarAsync(IDbCommand, CancellationToken)` helper in the same style (SqlCommand/NpgsqlCommand/MySqlCommand async path, otherwise `Task.Run`). Identifier casing follows each provider's existing inbox SQL: PostgreSQL uses lower-case unquoted columns (`processedatutc`, `retrycount`), SQL Server and MySQL use `ProcessedAtUtc` and `RetryCount`.
2. Database calls are asynchronous with a `CancellationToken` (AGENTS.md section 3).
3. Tests in the same pull request (A1): the three `tests/Encina.GuardTests/ADO/{SqlServer,PostgreSQL,MySQL}/InboxStoreADOGuardsTests.cs` gain a negative `maxRetries` case for each method; the three `tests/Encina.IntegrationTests/ADO/{SqlServer,PostgreSQL,MySQL}/Inbox/InboxStoreADOTests.cs` gain one `[Fact]` per scenario of the new shared `tests/Encina.IntegrationTests/Messaging/InboxCountScenario.cs` (Phase 8).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Issue #4993. IInboxStore (src/Encina.Messaging/Inbox/IInboxStore.cs) will gain GetPendingCountAsync and
GetExhaustedCountAsync, mirroring IOutboxStore. This pull request adds the two methods to the three ADO.NET
InboxStoreADO classes as plain public methods; the interface members land later (Phase 1, pull request B1).
TASK: In src/Encina.ADO.{SqlServer,PostgreSQL,MySQL}/Inbox/InboxStoreADO.cs add GetPendingCountAsync(int maxRetries,
CancellationToken) and GetExhaustedCountAsync(...): SELECT COUNT(*) WHERE ProcessedAtUtc IS NULL AND RetryCount <
@MaxRetries (pending) or >= @MaxRetries (exhausted); negative maxRetries throws ArgumentOutOfRangeException; failures
become Left through EitherHelpers.TryAsync with codes inbox.get_pending_count_failed and inbox.get_exhausted_count_failed.
KEY RULES: asynchronous database calls with the CancellationToken; DbLease.Enlisted like GetExpiredMessagesAsync;
parameters only, no string-built values; own XML docs (no <inheritdoc/> yet); no [Obsolete]; zero warnings; each
provider uses its own SQL spelling taken from its existing inbox queries.
REFERENCE FILES: src/Encina.ADO.SqlServer/Outbox/OutboxStoreADO.cs (GetPendingCountAsync, GetExhaustedCountAsync),
src/Encina.ADO.*/Inbox/InboxStoreADO.cs, tests/Encina.IntegrationTests/Messaging/Outbox/OutboxRetryScenarios.cs
```

</details>

### Phase 3: Dapper providers — `InboxStoreDapper` on SqlServer, PostgreSQL, MySQL

<details>
<summary><strong>Tasks</strong></summary>

1. **`src/Encina.Dapper.SqlServer/Inbox/InboxStoreDapper.cs`**, **`src/Encina.Dapper.PostgreSQL/Inbox/InboxStoreDapper.cs`**, **`src/Encina.Dapper.MySQL/Inbox/InboxStoreDapper.cs`** (modify): the two methods, each `ArgumentOutOfRangeException.ThrowIfNegative(maxRetries)` then `EitherHelpers.TryAsync(async () => { var sql = ...; using var lease = DbLease.Enlisted(_connection, _transactionAccessor); return (int)await lease.Connection.ExecuteScalarAsync<long>(new CommandDefinition(sql, new { MaxRetries = maxRetries }, lease.Transaction, cancellationToken: cancellationToken)); }, "inbox.get_pending_count_failed")`. SQL as in Phase 2, with the Dapper outbox store's column spelling (`processedatutc`, `retrycount` on PostgreSQL).
2. Tests (pull request A2): the three Dapper guard files (`tests/Encina.GuardTests/Dapper/{SqlServer/InboxStoreDapperGuardTests.cs, PostgreSQL/InboxStoreDapperGuardsTests.cs, MySQL/InboxStoreDapperGuardsTests.cs}`) and the three integration files (`tests/Encina.IntegrationTests/Dapper/{SqlServer,PostgreSQL,MySQL}/Inbox/InboxStoreDapperTests.cs`), calling `InboxCountScenario` from A1.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: Issue #4993; same feature as Phase 2 for the Dapper providers. Pull request A1 (ADO and the shared
InboxCountScenario) is merged.
TASK: Add GetPendingCountAsync and GetExhaustedCountAsync to src/Encina.Dapper.{SqlServer,PostgreSQL,MySQL}/Inbox/
InboxStoreDapper.cs with the predicates of Phase 2, ExecuteScalarAsync<long> through CommandDefinition and the lease
transaction, codes inbox.get_pending_count_failed / inbox.get_exhausted_count_failed; add the negative-maxRetries guard
cases and the integration facts that call InboxCountScenario.
KEY RULES: same as Phase 2; PostgreSQL column names are lower case as in the Dapper outbox store; zero warnings.
REFERENCE FILES: src/Encina.Dapper.PostgreSQL/Outbox/OutboxStoreDapper.cs (GetPendingCountAsync),
src/Encina.Dapper.*/Inbox/InboxStoreDapper.cs, tests/Encina.IntegrationTests/Messaging/InboxCountScenario.cs
```

</details>

### Phase 4: EF Core and MongoDB — `InboxStoreEF` and `InboxStoreMongoDB`

<details>
<summary><strong>Tasks</strong></summary>

1. **`src/Encina.EntityFrameworkCore/Inbox/InboxStoreEF.cs`** (modify): `public async Task<Either<EncinaError, int>> GetPendingCountAsync(int maxRetries, CancellationToken cancellationToken = default)` with `await _dbContext.Set<InboxMessage>().CountAsync(m => m.ProcessedAtUtc == null && m.RetryCount < maxRetries, cancellationToken)` inside `EitherHelpers.TryAsync(..., "inbox.get_pending_count_failed")`; the exhausted method uses `>=`. One class serves SqlServer, PostgreSQL and MySQL (EF Core translates the predicate).
2. **`src/Encina.MongoDB/Inbox/InboxStoreMongoDB.cs`** (modify): `Builders<InboxMessage>.Filter.And(Eq(m => m.ProcessedAtUtc, null), Lt(m => m.RetryCount, maxRetries))` and `Gte` for exhausted, counted with `_collection.CountDocumentsAsync(filter, cancellationToken: cancellationToken)` (a plain read, Design Choice 6) and returned as `checked((int)count)`, in `EitherHelpers.TryAsync`.
3. Tests (pull request A3): `tests/Encina.GuardTests/EntityFrameworkCore/Stores/InboxStoreEFGuardTests.cs`; integration `tests/Encina.IntegrationTests/Infrastructure/EntityFrameworkCore/{SqlServer/Inbox/InboxStoreEFSqlServerTests.cs, PostgreSQL/Inbox/InboxStoreEFPostgreSqlTests.cs, MySQL/Inbox/InboxStoreEFMySqlTests.cs}` and `tests/Encina.IntegrationTests/Infrastructure/MongoDB/Stores/InboxStoreMongoDBIntegrationTests.cs` calling `InboxCountScenario`; the EF MySQL file is skipped today (`Assert.SkipWhen`, Pomelo for EF Core 10, [#2086](https://github.com/dlrivada/Encina/issues/2086)) so the MySQL variant of the EF provider is covered through the same LINQ predicate run on SqlServer and PostgreSQL and the skipped fact is added so it runs when #2086 lands; `tests/Encina.UnitTests/EntityFrameworkCore/Inbox/InboxStoreEFTests.cs` (the in-memory provider covers the count predicate); the MongoDB flags that carry targets for `InboxStoreMongoDB.cs` (unit 92, guard 10): `tests/Encina.GuardTests/MongoDB/StoreGuardTests.cs` (negative `maxRetries` for both methods) and `tests/Encina.UnitTests/MongoDB/Transactions/MessagingStoresSessionTests.cs` (both methods against the mocked collection, proving no session is used); a new `tests/Encina.ContractTests/MongoDB/InboxStoreMongoDBContractTests.cs` mirroring `OutboxStoreMongoDBContractTests.cs` (substituted collection; it asserts the returned count and the `checked` cast, and renders the captured `FilterDefinition` to assert the predicate).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: Issue #4993; same feature as Phases 2 and 3 for EF Core (one class for SqlServer, PostgreSQL, MySQL) and MongoDB.
TASK: Add GetPendingCountAsync/GetExhaustedCountAsync to InboxStoreEF (CountAsync with m.ProcessedAtUtc == null &&
RetryCount < or >= maxRetries) and InboxStoreMongoDB (filter And(Eq ProcessedAtUtc null, Lt/Gte RetryCount), plain
CountDocumentsAsync, checked((int)count)); negative maxRetries throws ArgumentOutOfRangeException; failures are Left
through EitherHelpers.TryAsync with codes inbox.get_pending_count_failed / inbox.get_exhausted_count_failed; add the
guard, unit, contract and integration tests listed in the plan.
KEY RULES: MongoDB counts do not use the session accessor (ADR-048, plain reads like GetExpiredMessagesAsync); EF
reads use the injected context; own XML docs; zero warnings; the skipped EF MySQL fact keeps its Assert.SkipWhen.
REFERENCE FILES: src/Encina.EntityFrameworkCore/Outbox/OutboxStoreEF.cs, src/Encina.MongoDB/Outbox/OutboxStoreMongoDB.cs,
tests/Encina.ContractTests/MongoDB/OutboxStoreMongoDBContractTests.cs, tests/Encina.UnitTests/EntityFrameworkCore/Outbox/OutboxStoreEFExhaustionTests.cs
```

</details>

### Phase 5: Interface, decorator, fake and test doubles — everything that implements `IInboxStore`

<details>
<summary><strong>Tasks</strong></summary>

1. Phase 1 lands here: the two members on `IInboxStore` (pull request B1).
2. **`src/Encina.OpenTelemetry/MessagingStores/InstrumentedInboxStore.cs`** (modify): `public Task<Either<EncinaError, int>> GetPendingCountAsync(int maxRetries, CancellationToken cancellationToken = default) => _inner.GetPendingCountAsync(maxRetries, cancellationToken);` and the same for exhausted, as `InstrumentedOutboxStore.cs:112-113` does (read-only health queries open no span; see Phase 7).
3. **`src/Encina.Testing.Fakes/Stores/FakeInboxStore.cs`** (modify): `ArgumentOutOfRangeException.ThrowIfNegative(maxRetries)`, then `_messages.Values.Count(m => m.ProcessedAtUtc is null && m.RetryCount < maxRetries)` (and `>=`), returned as a completed task, like `FakeOutboxStore.cs:194`.
4. **`tests/Encina.IntegrationTests/Messaging/InboxPipelineScenario.cs`** (`SabotagingInboxStore`, line 75) and **`tests/Encina.UnitTests/Messaging/Inbox/InboxOrchestratorRetryTests.cs`** (`StatefulInboxStore`, line 287): forward to the inner store, and count over the stateful dictionary, respectively.
5. Tests (B1): `tests/Encina.UnitTests/Testing/Fakes/FakeInboxStoreTests.cs`, `tests/Encina.UnitTests/OpenTelemetry/MessagingStores/InstrumentedInboxStoreTests.cs`, `tests/Encina.GuardTests/Infrastructure/OpenTelemetry/InstrumentedInboxStoreGuardTests.cs`, a new `tests/Encina.GuardTests/Testing/Fakes/FakeInboxStoreCountGuardTests.cs`, a new `tests/Encina.PropertyTests/Messaging/Inbox/InboxCountPropertyTests.cs` and a new `tests/Encina.ContractTests/Messaging/InboxStoreCountContractTests.cs` (Phase 8).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
CONTEXT: Issue #4993. Pull requests A1-A3 added the two count methods as plain public methods on the 8 provider stores.
This pull request names them in the interface and updates every other implementer so the solution builds.
TASK: Add the two members (with XML docs and PublicAPI.Unshipped lines) to src/Encina.Messaging/Inbox/IInboxStore.cs;
forward them in InstrumentedInboxStore; count in memory in FakeInboxStore (negative maxRetries throws); update
SabotagingInboxStore and StatefulInboxStore; add the unit, guard, property and contract tests listed in the plan.
KEY RULES: the decorator opens no span for a read-only count; the fake and the stateful double use the same
predicate as the providers (ProcessedAtUtc null and RetryCount < or >= maxRetries); no [Obsolete]; zero warnings; do not
touch the provider files except to switch their docs to <inheritdoc /> if the build requires it.
REFERENCE FILES: src/Encina.OpenTelemetry/MessagingStores/InstrumentedOutboxStore.cs, src/Encina.Testing.Fakes/Stores/FakeOutboxStore.cs,
tests/Encina.UnitTests/Testing/Fakes/FakeOutboxStoreTests.cs, tests/Encina.PropertyTests/Messaging/Outbox/OutboxExhaustionPropertyTests.cs
```

</details>

### Phase 6: Health check, options and registration

<details>
<summary><strong>Tasks</strong></summary>

1. **`src/Encina.Messaging/Health/InboxHealthCheck.cs`** (modify), namespace `Encina.Messaging.Health`: constructor `InboxHealthCheck(IInboxStore store, InboxOptions inboxOptions, InboxHealthCheckOptions? options = null)` with `ArgumentNullException.ThrowIfNull` on the first two, base `("encina-inbox", ["database", "messaging"])` (Design Choice 8). `CheckHealthCoreAsync`: the connectivity probe first (Design Choice 9; a `Left` returns `Unhealthy` with the error code only), then `GetPendingCountAsync(_inboxOptions.MaxRetries, ct)` and `GetExhaustedCountAsync(...)` (each `Left` returns `Unhealthy` through a private `StoreFailure` that reports the code only), a private `Classify(count, warning, critical)`, the worse status, the data dictionary (`expired_sample`, `pending_count`, `exhausted_count`, `max_retries` and the four thresholds) and messages in the outbox wording ("Inbox has N pending messages (warning threshold: ..)", "N messages with exhausted retries (..)"). Rewrite the class remarks: state the in-flight caveat and that the check is not tagged `ready`.
2. **`InboxHealthCheckOptions`** (new public sealed class, declared in `InboxHealthCheck.cs` like `OutboxHealthCheckOptions` in its file): `PendingMessageWarningThreshold = 100`, `PendingMessageCriticalThreshold = 1000`, `ExhaustedMessageWarningThreshold = 1`, `ExhaustedMessageCriticalThreshold = 100`, each a `field`-backed property whose setter calls `ArgumentOutOfRangeException.ThrowIfNegative` (Design Choice 11); a warning of `int.MaxValue` stays the documented way to never report Degraded. The check constructor and `Classify` need no cross-property rule (critical is tested first).
3. **`src/Encina.AspNetCore/Health/HealthCheckBuilderExtensions.cs`** (modify): `AddEncinaInbox(this IHealthChecksBuilder builder, string name = "encina-inbox", InboxHealthCheckOptions? options = null, IEnumerable<string>? tags = null, AspNetHealthStatus? failureStatus = null)`: `CombineTagsWithoutReady(tags, "inbox", TagDatabase, TagMessaging)` (`CombineTags` if Design Choice 8 is answered B), and the factory resolves `sp.GetRequiredService<IInboxStore>()` and `sp.GetService<InboxOptions>() ?? new InboxOptions()`. The remarks repeat the outbox's readiness paragraph. The old overload is replaced, not kept.
4. Metadata: `src/Encina.Messaging/PublicAPI.Unshipped.txt` (the changed constructor, `InboxHealthCheckOptions` and its members) and `src/Encina.AspNetCore/PublicAPI.Unshipped.txt` (remove the stale `AddEncinaInbox` line 52, add the new one), handed to `mechanical-fixer`.
5. Tests (pull request B2): `tests/Encina.UnitTests/Messaging/Health/HealthChecksTests.cs` (healthy, pending warning, pending critical, exhausted warning, exhausted critical, worse-of-two, pending `Left`, exhausted `Left`, probe `Left`, store throws), `tests/Encina.UnitTests/Messaging/Health/HealthCheckOptionsTests.cs` (defaults, negative setter, `int.MaxValue` accepted), `tests/Encina.GuardTests/Messaging/Health/HealthChecksGuardTests.cs` (null store, null `InboxOptions`), `tests/Encina.UnitTests/Messaging/Encryption/ErrorMessageLeakTests.cs` (line 434: the result carries the error code and never `EncinaError.Message`; the constructor call changes), `tests/Encina.UnitTests/AspNetCore/Health/HealthCheckBuilderExtensionsTests.cs` (options passed, `ready` tag per Design Choice 8; a test that builds a real provider with `ValidateOnBuild` and `ValidateScopes` and resolves the registered check through `registration.Factory`, so the store and `InboxOptions` resolution is proven, AGENTS.md section 3).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 6</strong></summary>

```text
CONTEXT: Issue #4993. IInboxStore now has GetPendingCountAsync and GetExhaustedCountAsync (pull request B1 merged).
OutboxHealthCheck (src/Encina.Messaging/Health/OutboxHealthCheck.cs) is the model.
TASK: Rewrite InboxHealthCheck to take (IInboxStore, InboxOptions, InboxHealthCheckOptions? = null), keep the
GetExpiredMessagesAsync(batchSize: 1) probe and its expired_sample key, add the two counts, classify each against its warning
and critical thresholds, report the worse status and the data keys of the plan; add InboxHealthCheckOptions (defaults 100,
1000, 1, 100; negative setters throw; int.MaxValue stays valid); update AddEncinaInbox to accept the
options, drop the ready tag (unless Design Choice 8 is answered B), resolve InboxOptions with a default; update the five test files.
KEY RULES: a store Left returns Unhealthy with the error code only, never EncinaError.Message; no [Obsolete] and no
second constructor; XML docs on every public member; PublicAPI.Unshipped lines for Encina.Messaging and Encina.AspNetCore;
coverage manifests get per-flag targets for InboxHealthCheck.cs and HealthCheckBuilderExtensions.cs.
REFERENCE FILES: src/Encina.Messaging/Health/OutboxHealthCheck.cs, src/Encina.AspNetCore/Health/HealthCheckBuilderExtensions.cs
(AddEncinaOutbox, AddEncinaInbox), src/Encina.Messaging/Inbox/InboxOptions.cs, tests/Encina.UnitTests/Messaging/Health/HealthChecksTests.cs
```

</details>

### Phase 7: Observability and Cross-Cutting Integration

<details>
<summary><strong>Tasks</strong></summary>

1. OpenTelemetry: `InstrumentedInboxStore` forwards the two methods (Phase 5). No new `ActivitySource` or `Meter`: the outbox decorator forwards its counts without a span, and the check result already carries both counts in its data. The `encina.outbox.messages_exhausted` gauge (`OutboxProcessorMetrics.SetExhaustedCount`, called by `OutboxHealthCheck`) has no inbox counterpart; the parity gauge is deferred to [#5016](https://github.com/dlrivada/Encina/issues/5016).
2. Structured logging: none added. The check returns a `HealthCheckResult` and the stores add no log lines for a count; no EventId is allocated. The slot 14600-14649 stays free (not in `src/Encina/Diagnostics/EventIdRanges.cs`, `docs/engineering/eventid-block-registry.md` or any plan on `origin/main`).
3. Health checks: Phase 6. Validation: Phase 6 (`InboxHealthCheckOptions`). Tags: Design Choice 8.
4. Evaluated and not applicable (see the matrix): caching, resilience, distributed locks, transactions, idempotency, multi-tenancy, module isolation and audit trail. The inbox stores apply no tenant or module filter (their SQL has no `TenantId` or `ModuleId` predicate; the tenant id travels only in the message metadata), so the counts are store-wide, as the outbox counts are.
5. Deferred follow-up issue files (written with this plan): [#5015](https://github.com/dlrivada/Encina/issues/5015), [#5016](https://github.com/dlrivada/Encina/issues/5016), [#5017](https://github.com/dlrivada/Encina/issues/5017).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 7</strong></summary>

```text
CONTEXT: Issue #4993; AGENTS.md section 6 requires every feature to be evaluated against the 12 cross-cutting functions.
TASK: Confirm the integrations of the matrix: the decorator forwards the counts (InstrumentedInboxStore), the options are
validated at registration, no EventId is added, and no store method adds a tenant or module filter. Do not add a Meter,
an ActivitySource or a [LoggerMessage] to this feature; open the follow-up issues from the issue files instead.
KEY RULES: never log EncinaError.Message; the check reports error codes only; the exhausted gauge, the exhausted-row
lifecycle and the outbox options validation are separate issues.
REFERENCE FILES: docs/plans/inbox-backlog-count-implementation-plan-4993.md (matrix), src/Encina.Messaging/Diagnostics/OutboxProcessorMetrics.cs,
src/Encina.OpenTelemetry/MessagingStores/InstrumentedOutboxStore.cs
```

</details>

### Phase 8: Testing — 6 test types on all 10 database providers

<details>
<summary><strong>Tasks</strong></summary>

1. **Unit** (fast, mocks, AAA): `HealthChecksTests`, `HealthCheckOptionsTests`, `ErrorMessageLeakTests`, `HealthCheckBuilderExtensionsTests`, `FakeInboxStoreTests`, `InstrumentedInboxStoreTests`, `InboxStoreEFTests` (in-memory provider), `InboxOrchestratorRetryTests` (the `StatefulInboxStore` double).
2. **Guard** (`tests/Encina.GuardTests`, AGENTS.md section 9): negative `maxRetries` throws `ArgumentOutOfRangeException` for both methods in the 3 ADO, 3 Dapper, EF and MongoDB (`StoreGuardTests.cs`) guard files, the fake guard file and the `InstrumentedInboxStoreGuardTests`; null store and null `InboxOptions` in `HealthChecksGuardTests`; `AddEncinaInbox` null builder stays covered, a null `options` is valid (a test of the default result, not an exception); a negative threshold throws, and a unit test (in `HealthCheckOptionsTests` and `HealthChecksTests`) shows a warning above critical is accepted and `Classify` still reports the critical status. The per-file guard targets are raised to what these tests reach, never 0.
3. **Contract** (`tests/Encina.ContractTests`): `InboxStoreCountContractTests` runs one set of facts (pending and exhausted counts partition the unprocessed rows, a processed row is in neither, `maxRetries = 0` makes every unprocessed row exhausted, negative throws; the EF in-memory provider needs `SaveChangesAsync` after `MarkAsProcessedAsync`, which only mutates the tracked entity there; the guard facts expect a faulted task from the async store methods and a synchronous throw from `FakeInboxStore`) against the real `FakeInboxStore` and the real `InboxStoreEF` on the in-memory provider; `InboxStoreMongoDBContractTests` mirrors the outbox contract test for the filter and the `checked` cast.
4. **Property** (`tests/Encina.PropertyTests/Messaging/Inbox/InboxCountPropertyTests.cs`, FsCheck): for any rows and any `maxRetries >= 0`, pending + exhausted + processed equals the total, pending never counts a processed row, and increasing `maxRetries` never decreases the pending count; run against `FakeInboxStore` and `InboxStoreEF` (in-memory), like `OutboxExhaustionPropertyTests`.
5. **Integration** (real databases through the shared `[Collection("<Family>-<Database>")]` fixtures; mandatory, never a `.md` justification): the new `tests/Encina.IntegrationTests/Messaging/InboxCountScenario.cs` holds the provider-neutral facts (modeled on `OutboxRetryScenarios.CountsSeparatePendingFromExhaustedAsync`): add rows, fail one `maxRetries` times with `MarkAsFailedAsync`, process one with `MarkAsProcessedAsync`, and assert the exact deltas of both counts; `maxRetries = 0`; a processed row is in neither; the counts do not see another provider's data (`ClearAllDataAsync` in `InitializeAsync`). Called from the 10 provider files: ADO x3, Dapper x3, EF SqlServer and PostgreSQL (the EF MySQL file is skipped today, [#2086](https://github.com/dlrivada/Encina/issues/2086), its fact is added and skipped with it), MongoDB. The scenario takes the two counts as delegates until B1 (Design Choice 3).
6. **Load and benchmark**: not implemented. A read-only count is not concurrent hot code and runs once per probe interval; justification files `tests/Encina.LoadTests/Messaging/Inbox/InboxCount.md` and `tests/Encina.BenchmarkTests/Messaging/Inbox/InboxCount.md` in the template of AGENTS.md section 9 (numbered reasons, adequate coverage from other test types, recommended alternative, related files, date, issue).
7. **Per-flag targets** (`.github/coverage-manifest/`, never lowered): the existing store targets stay (`InboxStoreADO` integration 95, `InboxStoreDapper` integration 95 / unit 17 / guard 13, `InboxStoreEF` unit 92 / guard 80 / contract 75 / integration 84, `InboxStoreMongoDB` integration 95 / unit 92 / guard 10, `InstrumentedInboxStore` unit 88 / guard 74, `FakeInboxStore` unit 80 / guard 40) and the new code must keep each flag above them. This is not assumed: before A1, a pick-up step measures the per-flag baseline of the eight store files and the decorator and the fake with the commands of AGENTS.md section 9, and each pull request states which flag each new test lifts (the integration flag reaches the SQL and the filters, the guard flag only the `ThrowIfNegative` lines, the unit flag only what it can reach without a database: the MongoDB paths against the mocked collection and the EF paths on the in-memory provider). Where a new method would dilute a flag, the plan adds the test that reaches it for the guard flag of ADO, Dapper, EF and MongoDB (the negative `maxRetries` cases) and the MongoDB unit flag (the unit test of A3). It does not claim to protect the Dapper unit flag (`InboxStoreDapper` unit 17): the Dapper `ExecuteScalarAsync` path cannot be reached without a database, so the pick-up measurement decides whether the unchanged target still holds, and if it would fall the plan adds a Dapper unit test to A2 (10 files, still within the limit) at that point; a target is never lowered. `InboxHealthCheck.cs` and `HealthCheckBuilderExtensions.cs` have no per-flag targets yet and get them in B2, set from the measurement of B2's own tests: `InboxHealthCheck.cs` unit 95 because every branch (healthy, two warnings, two criticals, three `Left`s) is unit-driven, and guard about 15 to 30 (final value from the measurement; the guard flag reaches only the two constructor null checks and the four option setters that throw, a small share of a file that also holds the probe, the counts and `Classify`; `SagaHealthCheck.cs` has guard 4 and the #24 audit measured this file at 2 of 20 lines); the `HealthCheckBuilderExtensions.cs` numbers (unit 90, guard 85) are provisional until measured at pick-up, each with a one-sentence justification.
8. **CRAP**: the new `Classify`, `CheckHealthCoreAsync` and the 8 count methods stay at complexity below 8 with every branch tested; measure the local crap-gate table before pushing each pull request.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 8</strong></summary>

```text
CONTEXT: Issue #4993. Tests execute real package code; coverage is per flag (unit, guard, contract, property,
integration) against .github/coverage-manifest/<Package>.json; integration tests use real databases through the shared
[Collection] fixtures (ADO-/Dapper-/EFCore- x SqlServer/PostgreSQL/MySQL, MongoDB); never IClassFixture, never a
per-class fixture, ClearAllDataAsync in InitializeAsync.
TASK: Write InboxCountScenario (provider-neutral) and call it from the 10 provider integration files; write the unit,
guard, contract and property tests of the plan; add the load and benchmark justification files; add per-flag targets
with one-sentence justifications for InboxHealthCheck.cs and HealthCheckBuilderExtensions.cs (manifest edits go to the
mechanical-fixer); measure every flag with dotnet test --collect "XPlat Code Coverage" and the coverage-report script.
KEY RULES: Shouldly through Encina.Testing.Shouldly, never FluentAssertions; AAA; one behavior per test; no Thread.Sleep;
TimeProvider through FakeTimeProvider; a nullable parameter that accepts null gets a valid-result test, not an exception test.
REFERENCE FILES: tests/Encina.IntegrationTests/Messaging/Outbox/OutboxRetryScenarios.cs, tests/Encina.PropertyTests/Messaging/Outbox/OutboxExhaustionPropertyTests.cs,
tests/Encina.ContractTests/MongoDB/OutboxStoreMongoDBContractTests.cs, tests/Encina.UnitTests/Messaging/Health/HealthChecksTests.cs
```

</details>

### Phase 9: Documentation & Finalization

<details>
<summary><strong>Tasks</strong></summary>

1. XML doc comments on every new public member (`<summary>`, `<remarks>`, `<param>`, `<returns>`, `<exception>`); the class remarks of `InboxHealthCheck` state what the counts mean, the in-flight caveat, the thresholds and, if Design Choice 8 is answered A, the missing `ready` tag.
2. `changelog.d/4993-inbox-backlog-count.added.md` (a fragment; written by `mechanical-fixer`; never `CHANGELOG.md`): the two store members, the check and its options, and the `AddEncinaInbox` signature change. The `ready` tag goes into a `changed` fragment (`changelog.d/4993-inbox-health-ready-tag.changed.md`) only if Design Choice 8 is answered A; the text follows the maintainer's answer and never states the removal before it is decided.
3. `docs/guides/health-checks.md` (the health guide of [#907](https://github.com/dlrivada/Encina/issues/907), written by `docs-writer`): the inbox section gains the counts, the thresholds table, the in-flight caveat and the opt-in `ready` tag; `docs/INVENTORY.md` line mentioning `InboxHealthCheck` ("backlog size, failed count") is checked and rewritten to the real behavior.
4. `PublicAPI.Unshipped.txt` of `Encina.Messaging` and `Encina.AspNetCore`; ROADMAP, package READMEs and an ADR are not needed (no new package, no architectural decision beyond the cited ones).
5. Build verification: `dotnet build --configuration Release` with 0 errors and 0 warnings; test verification: `dotnet test` per flag project, every flag at or above its manifest target, `dotnet run --file .github/scripts/coverage-report.cs -- --check-justifications` passing.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 9</strong></summary>

```text
CONTEXT: Issue #4993; code and tests of Phases 1-8 are merged or in the pull request.
TASK: Finish the XML docs, the PublicAPI.Unshipped lines (Encina.Messaging, Encina.AspNetCore), the two changelog fragments,
the inbox section of docs/guides/health-checks.md and the INVENTORY line; run the build, the five flag test projects and the
coverage report; report the measured per-flag coverage of every touched file against its target.
KEY RULES: never edit CHANGELOG.md; documentation never types coverage figures by hand (covref markers); English only;
documentation pages go to docs-writer, changelog fragments and PublicAPI lines to mechanical-fixer.
REFERENCE FILES: changelog.d/README.md, docs/guides/health-checks.md, docs/INVENTORY.md, docs/testing/coverage-measurement-methodology.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard | Requirement | How this feature meets it |
|----------|-------------|---------------------------|
| AGENTS.md section 5 | Every provider-dependent feature on all 10 database providers | Phases 2-4 add the two methods to the 8 implementer classes (EF Core covers three databases); Phase 8 runs the integration scenario on each |
| AGENTS.md section 3 | ROP, no swallowed errors, no `EncinaError.Message` in results, no compatibility layers | A store `Left` becomes `Unhealthy` with the error code only; the old `InboxHealthCheck` and `AddEncinaInbox` shapes are replaced |
| AGENTS.md section 6, ADR-018 | 12-function cross-cutting evaluation | The matrix below |
| ADR-048 | Inbox record versus business transaction | Counts are plain reads of each store's own isolation (Design Choice 6) |
| ADR-062 | Error category set where the error is created | No new error shape; codes follow the existing per-operation family |
| `IOutboxStore` (#1150, #1167) | Pending and exhausted counts, thresholds, no `ready` tag | The inbox mirrors them |
| [#181](https://github.com/dlrivada/Encina/issues/181) Design Choice 4 | "Stuck message detection" moved to a follow-up with the store method on 10 providers | This feature is that follow-up; neither issue depends on the other's merge order |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| IOutboxStore.GetPendingCountAsync / GetExhaustedCountAsync | src/Encina.Messaging/Outbox/IOutboxStore.cs | The contract the inbox members mirror (not processed and RetryCount below or at maxRetries; negative maxRetries throws) |
| OutboxHealthCheck and OutboxHealthCheckOptions | src/Encina.Messaging/Health/OutboxHealthCheck.cs | The thresholds, Classify, worse-of-two status and error-code-only failure result that InboxHealthCheck copies |
| OutboxStoreADO counts | src/Encina.ADO.SqlServer/Outbox/OutboxStoreADO.cs (and PostgreSQL, MySQL) | The SELECT COUNT(*) predicate and the DbLease.Enlisted pattern for the three ADO inbox stores |
| OutboxStoreDapper counts | src/Encina.Dapper.PostgreSQL/Outbox/OutboxStoreDapper.cs (and SqlServer, MySQL) | ExecuteScalarAsync<long> with CommandDefinition for the three Dapper inbox stores |
| OutboxStoreEF counts | src/Encina.EntityFrameworkCore/Outbox/OutboxStoreEF.cs | CountAsync predicate for InboxStoreEF |
| OutboxStoreMongoDB counts | src/Encina.MongoDB/Outbox/OutboxStoreMongoDB.cs | Filter builders and the checked cast to int for InboxStoreMongoDB (without the session, Design Choice 6) |
| InboxStoreADO, InboxStoreDapper, InboxStoreEF, InboxStoreMongoDB | src/Encina.ADO.*/Inbox, src/Encina.Dapper.*/Inbox, src/Encina.EntityFrameworkCore/Inbox, src/Encina.MongoDB/Inbox | The eight implementers that gain the two methods |
| InstrumentedInboxStore | src/Encina.OpenTelemetry/MessagingStores/InstrumentedInboxStore.cs | Decorator that forwards the two methods like InstrumentedOutboxStore does |
| FakeInboxStore | src/Encina.Testing.Fakes/Stores/FakeInboxStore.cs | In-memory counts like FakeOutboxStore |
| InboxOrchestrator | src/Encina.Messaging/Inbox/InboxOrchestrator.cs | `RetryCount >= MaxRetries` (line 222) defines the exhausted state; dead-letter capture of the same population |
| InboxOptions | src/Encina.Messaging/Inbox/InboxOptions.cs | `MaxRetries` is the retry limit; the `field` setter style for the options validation |
| HealthCheckBuilderExtensions.AddEncinaInbox | src/Encina.AspNetCore/Health/HealthCheckBuilderExtensions.cs | Registration that gains the options argument, reads InboxOptions and drops the ready tag |
| InboxPipelineScenario and InboxRetryScenario | tests/Encina.IntegrationTests/Messaging | Shared provider-neutral scenarios that the provider test files call; the new InboxCountScenario sits beside them |
| OutboxRetryScenarios.CountsSeparatePendingFromExhaustedAsync | tests/Encina.IntegrationTests/Messaging/Outbox/OutboxRetryScenarios.cs | The model for the new inbox count scenario |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` | none | The feature adds no `[LoggerMessage]`; the Core and messaging slot 14600-14649 is verified free on `origin/main` (absent from `EventIdRanges.cs`, `docs/engineering/eventid-block-registry.md` and `docs/plans`) and is not reserved by this plan |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Production source, modified | 13 | IInboxStore, InboxHealthCheck, 8 provider stores, InstrumentedInboxStore, FakeInboxStore, HealthCheckBuilderExtensions |
| Test doubles, modified | 2 | SabotagingInboxStore in InboxPipelineScenario.cs and StatefulInboxStore in InboxOrchestratorRetryTests.cs |
| Metadata | 4 | PublicAPI.Unshipped.txt of Encina.Messaging (touched in B1 and B2) and Encina.AspNetCore; coverage manifests Encina.Messaging.json and Encina.AspNetCore.json |
| Tests, new | 7 | InboxCountScenario, InboxCountPropertyTests, InboxStoreCountContractTests, InboxStoreMongoDBContractTests, FakeInboxStoreCountGuardTests, and the two load and benchmark justification files |
| Tests, modified | 28 | 10 provider integration files; 8 guard files (3 ADO, 3 Dapper, EF, Instrumented) plus the MongoDB `StoreGuardTests.cs` and unit `MessagingStoresSessionTests.cs`; HealthChecksTests, HealthCheckOptionsTests, HealthChecksGuardTests, ErrorMessageLeakTests, HealthCheckBuilderExtensionsTests, FakeInboxStoreTests, InstrumentedInboxStoreTests, InboxStoreEFTests |
| Documentation | 4 | 2 changelog fragments, docs/guides/health-checks.md, docs/INVENTORY.md |
| **Total** | **58 distinct** | Six pull requests of 10, 9, 11, 14, 11 and 4 files (59 file touches, the Messaging PublicAPI file is in two); each within 15 files and 1,500 lines (below) |

### Pull request split

| PR | Content | Files (approx.) |
|----|---------|-----------------|
| A1 | Phase 2: 3 `InboxStoreADO`, 3 ADO guard files, 3 ADO integration files, the new `InboxCountScenario.cs` | 10 |
| A2 | Phase 3: 3 `InboxStoreDapper`, 3 Dapper guard files, 3 Dapper integration files; starts after A1 (uses the scenario) | 9 |
| A3 | Phase 4: `InboxStoreEF`, `InboxStoreMongoDB`, EF guard, EF unit, 3 EF integration files, Mongo integration, Mongo guard (`StoreGuardTests.cs`) and unit (`MessagingStoresSessionTests.cs`) tests, new Mongo contract test; starts after A1 | 11 |
| B1 | Phases 1 and 5: `IInboxStore`, `InstrumentedInboxStore`, `FakeInboxStore`, the two doubles, `Encina.Messaging` PublicAPI, fake unit, decorator unit and guard, new fake guard, property, contract tests, the two load and benchmark justification files; requires A1, A2 and A3 merged | 14 |
| B2 | Phase 6: `InboxHealthCheck`, `HealthCheckBuilderExtensions`, the two PublicAPI files, the two manifests, 5 test files; requires B1 merged | 11 |
| C | Phase 9 documentation: `docs/guides/health-checks.md`, the two changelog fragments, `docs/INVENTORY.md` | 4 |

Order: A1, then A2 and A3 in either order, then B1, then B2, then C (the changelog fragments describe the merged behavior). [#1221](https://github.com/dlrivada/Encina/issues/1221) changes the persisted `RequestType` values of inbox rows without a schema change, so it does not conflict with the count predicate; whichever lands second rebases the provider test fixtures.

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT:
Encina is pre-1.0, .NET 10 / C# 14, nullable enabled, no backward compatibility (no [Obsolete], no aliases, no
compatibility layers). Issue #4993 gives IInboxStore a pending count and an exhausted count (not processed, RetryCount
below or at InboxOptions.MaxRetries), implements them on all 10 database providers, and uses them in InboxHealthCheck so a
backlog or exhausted messages turn it Degraded or Unhealthy, mirroring IOutboxStore and OutboxHealthCheck.

IMPLEMENTATION OVERVIEW:
1. Pull requests A1-A3 add GetPendingCountAsync/GetExhaustedCountAsync(int maxRetries, CancellationToken) as plain public
   methods to InboxStoreADO (SqlServer, PostgreSQL, MySQL), InboxStoreDapper (same three), InboxStoreEF and
   InboxStoreMongoDB, each with guard, unit/contract and real-database integration tests through InboxCountScenario.
2. Pull request B1 names them in IInboxStore and updates InstrumentedInboxStore (forward), FakeInboxStore, SabotagingInboxStore
   and StatefulInboxStore, with PublicAPI lines and property, contract, unit and guard tests.
3. Pull request B2 rewrites InboxHealthCheck(IInboxStore, InboxOptions, InboxHealthCheckOptions? = null), adds
   InboxHealthCheckOptions (100/1000/1/100, validated), updates AddEncinaInbox (options, no ready tag), docs and fragments.

KEY PATTERNS:
- ROP: store failures are Left with an error code (inbox.get_pending_count_failed, inbox.get_exhausted_count_failed); the check
  reports codes only, never EncinaError.Message; invalid arguments throw ArgumentOutOfRangeException.
- Database calls are asynchronous with a CancellationToken; ADO/Dapper use DbLease.Enlisted, MongoDB reads are plain (no session).
- Predicate: ProcessedAtUtc IS NULL AND RetryCount < maxRetries (pending) / >= maxRetries (exhausted).
- Provider coherence: same names, same predicate, same error codes on every provider; no provider code in Encina.Messaging.
- Per-flag coverage targets never go down; CRAP <= 10 on changed methods; zero warnings; one pull request per group above.
- Dilemmas (query shape, probe, default thresholds) follow the maintainer's decisions in ## Maintainer Decisions once recorded.

REFERENCE FILES:
docs/plans/inbox-backlog-count-implementation-plan-4993.md, src/Encina.Messaging/Outbox/IOutboxStore.cs,
src/Encina.Messaging/Health/OutboxHealthCheck.cs, src/Encina.Messaging/Inbox/IInboxStore.cs,
src/Encina.Messaging/Inbox/InboxOrchestrator.cs, src/Encina.AspNetCore/Health/HealthCheckBuilderExtensions.cs,
tests/Encina.IntegrationTests/Messaging/Outbox/OutboxRetryScenarios.cs, docs/architecture/adr/048-inbox-record-vs-business-transaction.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | A health count must be real time; caching it would hide the backlog it reports |
| 2 | OpenTelemetry | ✅ | `InstrumentedInboxStore` forwards both methods (no span for a read-only count, as the outbox decorator); no new instrument. The inbox counterpart of the `encina.outbox.messages_exhausted` gauge is deferred: [#5016](https://github.com/dlrivada/Encina/issues/5016) |
| 3 | Structured Logging | ❌ | The check returns a `HealthCheckResult`, the stores log nothing for a count; no `[LoggerMessage]`, no EventId |
| 4 | Health Checks | ✅ | `InboxHealthCheck` thresholds and counts (Phase 6) |
| 5 | Validation | ✅ | `InboxHealthCheckOptions` setters reject negative values when assigned (Design Choice 11); the Outbox options lack the same validation: [#5017](https://github.com/dlrivada/Encina/issues/5017) |
| 6 | Resilience | ❌ | A retry would hide a failing store from the probe; a failed count is reported Unhealthy and the framework's own health check timeout applies |
| 7 | Distributed Locks | ❌ | A read-only count has no shared state to coordinate |
| 8 | Transactions | ❌ | The counts open no transaction and write nothing; they read with each store's existing isolation (Design Choice 6) |
| 9 | Idempotency | ❌ | The count reads the inbox and does not change deduplication; the exhausted rows that never leave the table are a separate lifecycle gap: [#5015](https://github.com/dlrivada/Encina/issues/5015) |
| 10 | Multi-Tenancy | ❌ | The inbox stores apply no tenant filter (the tenant id travels only in the message metadata), so the count is store-wide, as the outbox counts are; holds on today's `main` only, revisit when #760 lands |
| 11 | Module Isolation | ❌ | The inbox is not module-scoped; no `ModuleId` participates in the stores' queries; holds on today's `main` only, revisit when #761 lands |
| 12 | Audit Trail | ❌ | A count is not an auditable change of state |

---

## Prerequisites & Dependencies

| Issue | Relation | Notes |
|-------|----------|-------|
| [#181](https://github.com/dlrivada/Encina/issues/181) | Origin | Its plan (Design Choice 4, option A, pending the maintainer) moved stuck-message detection here |
| [#622](https://github.com/dlrivada/Encina/issues/622) | Umbrella | Health checks for all components |
| [#1221](https://github.com/dlrivada/Encina/issues/1221) | Coordinate | Changes the persisted `RequestType` values of inbox rows with no schema change; no conflict with the count predicate |
| [#2401](https://github.com/dlrivada/Encina/issues/2401) | Independent, may change the row state | The claim and lease work may add a claimed state; a claimed row is unprocessed and would count as pending, and the age-based "stuck claims" count is deferred by the plan of [#3440](https://github.com/dlrivada/Encina/issues/3440) (an issue file there, not yet an issue) |
| [#760](https://github.com/dlrivada/Encina/issues/760), [#761](https://github.com/dlrivada/Encina/issues/761) | Sibling plans, same interface and stores | `docs/plans/inbox-tenant-id-implementation-plan-760.md` and `inbox-module-id-implementation-plan-761.md` change `IInboxStore` members on the same 12 implementers and key the inbox per tenant and module; after either lands, matrix rows 10 and 11 and the "store-wide" count must be revisited. Whichever lands second rebases |
| [#695](https://github.com/dlrivada/Encina/issues/695) | Sibling plan | `inbox-store-cache-implementation-plan-695.md` adds a cache decorator of `IInboxStore`; it must forward the two new members and never cache them (matrix row 1) |
| [#714](https://github.com/dlrivada/Encina/issues/714) | Sibling plan | `inbox-distributed-lock-implementation-plan-714.md` adds a lock behavior around the inbox; no conflict with the read-only counts, rebase if it touches `IInboxStore` |
| [#645](https://github.com/dlrivada/Encina/issues/645) | Sibling plan | `shard-aware-outbox-inbox-implementation-plan-645.md` has a `PerShardHealthCheck` that wraps `InboxHealthCheck`, so the B2 constructor change touches it; whichever lands second rebases |
| [#2086](https://github.com/dlrivada/Encina/issues/2086) | Limits the EF MySQL test | The EF MySQL integration tests are skipped until Pomelo supports EF Core 10 |
| [#907](https://github.com/dlrivada/Encina/issues/907) | Documentation | The health guide that gains the inbox section |

---

## Next Steps

1. Link this plan from [#4993](https://github.com/dlrivada/Encina/issues/4993). The three follow-up issues are open: [#5015](https://github.com/dlrivada/Encina/issues/5015) (exhausted inbox rows never leave), [#5016](https://github.com/dlrivada/Encina/issues/5016) (inbox exhausted gauge) and [#5017](https://github.com/dlrivada/Encina/issues/5017) (Outbox options validation).
2. At pick-up: re-check the Design Choices against today's code (in particular whether [#2401](https://github.com/dlrivada/Encina/issues/2401) landed a claimed state that changes what "pending" means), ask the maintainer the Dilemmas 1, 8, 9, 10 and 15 (query shape, the `ready` tag together with #454, the connectivity probe, the default thresholds, the error-code strings against the issue's wording) and record the answers in `## Maintainer Decisions`; then run `check-plan.ps1` without `-Draft`.
3. Measure the per-flag baseline of the touched files before A1 (`dotnet test tests\Encina.<Flag>Tests --collect "XPlat Code Coverage" --results-directory artifacts\coverage\<Flag>Tests`, then `coverage-report.cs`) and write the proposed targets of Phase 8 into the manifests in B2.
4. Land A1, then A2 and A3, then B1, then B2 (Design Choice 3); each pull request reports its measured per-flag coverage and the local CRAP table.

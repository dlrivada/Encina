# Implementation Plan: `Encina.Cli` messaging operations (outbox, inbox, dead-letter, saga and schedule commands)

> **Issue**: [#2610](https://github.com/dlrivada/Encina/issues/2610) (parent EPIC [#2614](https://github.com/dlrivada/Encina/issues/2614))
> **Type**: Feature
> **Complexity**: High (16 PRs, no new package; 4 new administration interfaces implemented on 8 provider packages serving the 10 provider variants)
> **Estimated Scope**: about 9,500 changed lines (about 3,600 production, 5,900 tests and docs)
> **Decided by**: [ADR-058](../architecture/adr/058-encina-cli-command-architecture.md) (D2, D6, D7, D8, D10, D13 to D19, D21, D27, D32)
> **Depends on**: #2983 (command host and contract; its plan is merged on `main`, cited here as "the #2983 contract"; only its Dilemmas are pending the maintainer)
> **Related**: #2972 (administration surface), #718 (open) and #719 (closed) store changes, #720 and #736 (saga compensation plans), #2229 and #2013 (dead-letter admin API and replay audit plans), #3024 plan (leaves idempotency keys to this plan and #2609), #469 plan (relies on the requeue path)
> **Code read**: `origin/main` at `87acef00d`

---

## Summary

Ten operator commands over the messaging stores, contributed by `Encina.Messaging` and served by new **administration interfaces** (ADR-058 D21) that every provider implements; the runtime stores stay minimal.

| Command | `CommandName` segments | Contract interface | Backed by |
|---|---|---|---|
| `outbox list` | `["outbox","list"]` | `IEncinaQueryCommand` | `IOutboxAdministration.ListAsync` (new) |
| `outbox retry` | `["outbox","retry"]` | `IEncinaMutatingCommand` | `IOutboxStore.RequeueExhaustedAsync` (exists) |
| `outbox purge` | `["outbox","purge"]` | `IEncinaMutatingCommand` | `IOutboxAdministration.PurgeProcessedAsync` (new) |
| `inbox list` | `["inbox","list"]` | `IEncinaQueryCommand` | `IInboxAdministration.ListAsync` (new) |
| `dlq replay` | `["dlq","replay"]` | `IEncinaMutatingCommand` | `IDeadLetterManager.ReplayAsync` and `ReplayAllAsync` (exist) |
| `saga list`, `saga inspect` | `["saga","list"]`, `["saga","inspect"]` | `IEncinaQueryCommand` | `ISagaAdministration` (new) |
| `saga compensate` | `["saga","compensate"]` | `IEncinaMutatingCommand` | `ISagaStore` get and update (exist) |
| `schedule list` | `["schedule","list"]` | `IEncinaQueryCommand` | `IScheduleAdministration.ListAsync` (new) |
| `schedule cancel` | `["schedule","cancel"]` | `IEncinaMutatingCommand` | `IScheduledMessageStore.CancelAsync` (exists) |

The issue body writes names as `("list", "<group>")`; the #2983 contract (`CommandName(IReadOnlyList<string> Segments)`, group first) is used here. None of the contract types exist in `src/` today. Output carries identifiers, types, statuses, timestamps and error codes, never a message body.

**Provider category**: Database, all 10 variants (`AGENTS.md` section 5). The provider packages on `origin/main` are 8: `Encina.ADO.SqlServer`, `Encina.ADO.PostgreSQL`, `Encina.ADO.MySQL`, `Encina.Dapper.SqlServer`, `Encina.Dapper.PostgreSQL`, `Encina.Dapper.MySQL`, `Encina.EntityFrameworkCore` (one package; the database is chosen by the application's `DbContext`, so it is exercised on SqlServer, PostgreSQL and MySQL in tests) and `Encina.MongoDB`. **Affected packages**: `Encina.Messaging`, the 8 provider packages, `Encina.Testing.Fakes`, `Encina` (EventId range, PublicAPI).

### What the code says today (verified on `origin/main`)

| Fact | Where | Consequence |
|---|---|---|
| No operator list, purge or administration interface exists for any store | `src/Encina.Messaging/` (the only "Administration" hit in `src/` is the unrelated `IPolicyAdministrationPoint`) | Four new interfaces |
| `IOutboxStore.RequeueExhaustedAsync(int maxRetries, IReadOnlyCollection<Guid>? messageIds, ct)` returns `Either<EncinaError,int>`; null ids means all exhausted rows | `Outbox/IOutboxStore.cs:139-142` | `outbox retry` reuses it; `maxRetries` comes from the outbox options |
| `IScheduledMessageStore.CancelAsync(Guid, ct)` returns `Either<EncinaError,Unit>` | `Scheduling/IScheduledMessageStore.cs:85` | `schedule cancel` reuses it |
| `IDeadLetterManager` has `ReplayAsync(Guid)`, `ReplayAllAsync(DeadLetterFilter, maxMessages)`, list, count, statistics; it scopes to the ambient tenant and denies `AllTenants` by default (`DeadLetterErrorCodes.TenantRequired`) | `DeadLetter/IDeadLetterManager.cs`, `DeadLetterManager.cs:101-169` | `dlq replay` needs no new interface; `IDeadLetterManager` is the dead-letter administration API (the #2229 plan builds its HTTP face on it) |
| `SagaOrchestrator.StartCompensationAsync(sagaId, errorCode, ct)` sets `Compensating` and runs no step; only `SagaRunner` runs compensation, in the calling process, from in-memory definition delegates | `Sagas/SagaOrchestrator.cs:267`, `Sagas/LowCeremony/SagaRunner.cs:176-213` | Dilemma D3 |
| **Nothing resumes a saga left in `Compensating`**: `GetStuckSagasAsync` and `GetExpiredSagasAsync` are called only by `SagaHealthCheck`; there is no saga processor | `Health/SagaHealthCheck.cs:46,57`; plans #720 and #736 say the same | `saga compensate` is useful only after #720 (it adds `GetCompensationRetryDueAsync` and a retry process) |
| `IOutboxMessage`, `IInboxMessage`, `ISagaState` and `IScheduledMessage` carry no `TenantId` or `ModuleId`; only `IDeadLetterMessage` has `TenantId` | `Outbox/`, `Inbox/`, `Sagas/`, `Scheduling/` | Dilemma D8 |
| `ErrorMessage` (stored text) is on `IOutboxMessage`, `IInboxMessage`, `ISagaState`, `IScheduledMessage`; `ISagaState.Data` holds the serialized saga data | same | The administration entries never expose either (choice 9) |
| Outbox state is derived (`ProcessedAtUtc`, `RetryCount`), saga status is a static class of strings (`Running`, `Completed`, `Compensating`, `Compensated`, `Failed`, `TimedOut`) | `IOutboxMessage.cs`, `SagaOrchestrator.cs:602-630` | The entries carry a computed state string |
| `IDistributedLockProvider` has implementations for InMemory, Redis and SQL Server only; the PostgreSQL and MySQL providers are not built | `src/Encina.DistributedLock.*` | Dilemma D7 |
| Table names are constructor parameters of the ADO and Dapper stores (validated by `SqlIdentifierValidator.ValidateTableName`); EF Core configurations hard-code them; MongoDB takes collection names from `EncinaMongoDbOptions.Collections` | `OutboxStoreADO.cs:30-52`, `OutboxMessageConfiguration.cs:14`, `EncinaMongoDbOptions.cs:305-325` | The administration classes take the same names the same way |
| Public fakes of the five stores exist in `Encina.Testing.Fakes`; the `Instrumented*Store` decorators in `Encina.OpenTelemetry` are `internal sealed` | `src/Encina.Testing.Fakes/Stores/`, `src/Encina.OpenTelemetry/MessagingStores/` | The new interfaces change no existing interface, so no existing implementer or double is touched; only new fakes are added |

### Rules already settled (not asked again)

| Rule | Source |
|---|---|
| In-app execution as a child process; processors and hosted services do not run in command mode | ADR-058 D2, D6 |
| Module contributes commands from its own `AddEncina*`; only registered modules contribute | ADR-058 D7, D8 |
| Mutating commands: dry-run by default, explicit confirmation; audit written ahead and awaited | ADR-058 D10, D15 to D17 |
| Fail closed on a missing tenant or principal | ADR-058 D13, `AGENTS.md` section 3 |
| Operator operations go on separate administration interfaces implemented on all 10 providers; runtime stores stay minimal | ADR-058 D21 |
| Error rendering: code only | `AGENTS.md` section 3 |
| `AllowRemote` defaults to false | maintainer decision D7 on #2972 |

### Error codes (all new, `ErrorCategory` per ADR-062)

| Code | Category | When |
|---|---|---|
| `cli.messaging.administration_unavailable` | `Internal` | The pattern's administration interface is not registered under `EncinaAdministrationKey` (a provider package without it) |
| `cli.messaging.filter_invalid` | `Validation` | A filter value is malformed (age, state, take out of range) |
| `cli.messaging.saga_not_found` | `NotFound` | No saga with that id |
| `cli.messaging.plan_stale` | `Conflict` | Rows changed between plan and execution (count differs) |
| `cli.messaging.lock_unavailable` | `Conflict` | A registered lock provider reports the lock held; the command changes nothing |
| `cli.messaging.lock_required` | `Unavailable` | Only if the maintainer chooses Dilemma D7 option (a): no lock provider (conditional; not used under the recommended option; `InvalidRequest` is reserved for missing input and there is no `FailedPrecondition` before #3420, ADR-062) |
| `cli.messaging.compensation_unavailable` | `Conflict` | After #720, `saga compensate` when the application has not registered the component that resumes compensating sagas (Dilemma D3) |

Store codes (`saga.invalid_status`, `dlq.already_replayed`, `DeadLetterErrorCodes.TenantRequired`) pass through unchanged.

---

## Design Choices

Choices 1 to 7 are the issue's Dilemmas D1 to D7 (same numbers); 8 is a Dilemma raised by this plan; 9 to 14 are Settled or Trivial. The phases are written for the recommended options. Every Dilemma is answered by the maintainer when work starts.

<details>
<summary><strong>1. (D1) Which messages `outbox retry` may requeue</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Exhausted messages only, by id or all (`RequeueExhaustedAsync`)** | Safe; an existing store write; no race with the processor | Waits out the backoff of failed-but-not-exhausted messages |
| B) Also failed messages still waiting for their next retry | Fast after an outage | Races the processor; needs a new administration member |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins by default; B wins after an outage when waiting is too slow. The plan prints the count and the first ids; `--id` (repeatable) selects ids, no id selects all exhausted.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. (D2) What `outbox purge` may delete</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Processed messages older than a given age** | No undelivered message is lost | Poison messages stay |
| B) Also exhausted messages | Clears poison messages | Data loss on a mistake |
| C) Any filter including pending | Maximum power | Can drop undelivered events |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins for housekeeping; B wins when poison messages block operations; C wins for a test database. The command takes `--older-than` (required) and no state option. `AffectedIds` carries the cutoff and the count binds the plan, so the digest does not need every id (ids of a large purge would not fit a plan); a changed count at execution returns `cli.messaging.plan_stale`.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. (D3) What `saga compensate` does</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Mark the saga `Compensating` (`StartCompensationAsync`) for the running application to act on** | No business code in the operator process | Nothing resumes `Compensating` sagas on `main`; useful only after #720 |
| B) Execute the compensation steps in the command process | Immediate result | The step delegates live in memory (`SagaRunner`), not in the stored row, so a saga-type registry would have to be built; runs business side effects from an operator terminal |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins when a component resumes compensating sagas. The plan shows none exists today (`SagaHealthCheck` only reports), so `saga compensate` is delivered last (PR 3e) and only after #720 lands; it does not exist before then, and afterwards it returns `cli.messaging.compensation_unavailable` for an application that has not registered that component. B wins if the maintainer wants an operator-side compensation and accepts the registry.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. (D4) How `dlq replay` replays</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Call `IDeadLetterManager` in the command process** | Existing, tested code; immediate outcome; claims the row before dispatch (`TryClaimForReplayAsync`) | Handlers run in the operator's process without background processors |
| B) Requeue for the running application | Handlers run where they normally do | A new store operation on all providers |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins when handlers are safe to run from the command process (the application's real container, ADR-058 D2); B wins when a handler needs a processor that does not run in command mode. The replay-context audit is the #2013 plan's.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. (D5) Selection of `dlq replay`</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| A) One message id (`ReplayAsync`) | Precise | One call per message |
| B) A filter with a maximum (`ReplayAllAsync`) | Wins after a mass failure | Broader blast radius |
| **C) Both: `--id`, or filter options with `--max` (default and cap `DeadLetterStoreLimits.MaxPageSize`)** | Covers both cases | More arguments to validate |

### Chosen Option: **C (recommended, pending the maintainer)**

### Rationale

- C wins when both cases happen. `AllTenants` is never offered: the manager denies it by default (`DeadLetterErrorCodes.TenantRequired`) and the command runs in the tenant context the host opens.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. (D6) Idempotency keys for bulk retry and purge</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| A) Build the key store with these commands | Safe retries from the first release | A store on 10 providers; the #2972 D31 shape is not final |
| **B) Leave it to the administration surface and rely on the confirmation digest in the console** | Less state now; the digest binds the confirmation to the plan; both operations are naturally idempotent (a second requeue or purge finds nothing) | A script that repeats a confirmed call without `--confirm` has no key |

### Chosen Option: **B (recommended, pending the maintainer)**

### Rationale

- B wins while the console is the only caller; A wins when the surface (#2972, #3024) needs keys across restarts. This leaves the #3024 plan's open point to the #2972 shape.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. (D7) Mutating commands when no `IDistributedLockProvider` is registered</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| A) Refuse (fail closed) | Wins when processors run on several nodes | Lock providers exist for Redis, SQL Server and InMemory only; a PostgreSQL or MySQL application could never run the command |
| **B) Rely on row-level guards in the administration implementations (#2972 D32)** | No extra dependency; the requeue and cancel statements are conditional updates | Two operators can run the same plan; the second finds nothing |
| C) Proceed with a logged warning | Development | No guard at all |

### Chosen Option: **B (recommended, pending the maintainer)**

### Rationale

- B wins on the database providers that have no lock provider; A wins when a lock provider is always registered. A registered provider is used when present (lock `messaging:{pattern}:{command}`).

**Class:** Dilemma

</details>

<details>
<summary><strong>8. (D8) Tenancy of the commands whose rows carry no tenant</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Platform` for outbox, inbox, saga and schedule commands (platform permission and `--reason`); `Tenant` for `dlq replay`** | Honest: those tables are not tenant-scoped, so any operation is platform-wide; the dead-letter table has `TenantId` | A per-tenant operator cannot use them |
| B) `Tenant` everywhere | Uniform | A false limit: the SQL touches every tenant's rows |
| C) `None` | Simplest | An all-tenant write without the platform permission |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins until #737, #738 and #739 (tenant ids on outbox, saga and scheduled messages; open) land, when the choice is reopened for those patterns. With multi-tenancy not registered the descriptor factory uses `None`.

**Class:** Dilemma

</details>

<details>
<summary><strong>9. Output never carries stored error text or saga data</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Entries hold id, type, state, timestamps, retry count and an error code only; `ErrorMessage` and `Data` are never mapped** | Complies with the message rule; no personal data | Less diagnostic detail |
| B) Include the stored `ErrorMessage` | Diagnosis | The text may derive from `EncinaError.Message` or an exception and reaches a terminal and CI logs |

### Chosen Option: **A**

### Rationale

- Only A complies with the rule that `EncinaError.Message` never reaches plaintext output and with the issue's "never a message body".

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (`EncinaError.Message` never reaches logs or plaintext storage); issue #2610 ("output carries identifiers, types, statuses, timestamps and error codes")

</details>

<details>
<summary><strong>10. Administration interfaces are separate and implemented on every provider</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Four new interfaces in `Encina.Messaging`, implemented in each provider package and registered keyed under `EncinaAdministrationKey` inside `AddForEncinaCommands`** | Runtime stores stay minimal; business code cannot inject purge or list by accident | Eight provider packages each gain four classes |
| B) New members on the existing store interfaces | Fewer types | Breaks every implementer (fakes, decorators, doubles) and exposes purge to business code |

### Chosen Option: **A**

### Rationale

- Only A is ADR-058 D21. Naming follows `AGENTS.md` section 4: `OutboxAdministrationADO`, `InboxAdministrationDapper`, `SagaAdministrationEF`, `ScheduleAdministrationMongoDB` (the package says the database).

**Class:** Settled
**Settled by:** ADR-058 D21; `AGENTS.md` sections 4 and 5

</details>

<details>
<summary><strong>11. Where the commands live and register</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) In `Encina.Messaging`, registered by its own `AddEncina*` method; each command only when its pattern is enabled** | Only registered modules contribute | `Encina.Messaging` references `Encina.Cli.Abstractions` |
| B) In each provider package | Close to the SQL | Provider-specific code duplicated per package; contradicts provider coherence (commands are written once) |

### Chosen Option: **A**

### Rationale

- Commands are written once over the abstractions and work on every provider (`AGENTS.md` section 5, provider coherence); only A satisfies that.

**Class:** Settled
**Settled by:** ADR-058 D7, D8, D20; `AGENTS.md` section 3 (provider coherence)

</details>

<details>
<summary><strong>12. Existing store members are reused where they exist</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `outbox retry` uses `RequeueExhaustedAsync`, `schedule cancel` uses `CancelAsync`, `dlq replay` uses `IDeadLetterManager`; new administration members only for list, purge and saga detail** | No duplicated SQL; the #469 plan relies on the same requeue path | The commands inherit those members' semantics |
| B) Re-implement them in the administration interfaces | One interface per pattern | Duplicate SQL on 8 packages |

### Chosen Option: **A**

### Rationale

- Follows the existing code; the administration implementations only add what the stores lack.

**Class:** Trivial
**Settled by:** `src/Encina.Messaging/Outbox/IOutboxStore.cs:139`; `Scheduling/IScheduledMessageStore.cs:85`; `DeadLetter/IDeadLetterManager.cs`

</details>

<details>
<summary><strong>13. EventId placement</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) New range `CliMessagingOperations` 70250-70299 in the Testing and tooling area** | Next free packed slot after #2983 (70100-70149), #2608 (70150-70199) and #2609 (70200-70249) | A new range to register |
| B) The existing messaging ranges | No new range | They are being migrated (#4007) |

### Chosen Option: **A**

### Rationale

- Ids are packed from 70250 (70250 command started, 70251 refused by code, 70252 list returned, 70253 requeued, 70254 purged, 70255 cancelled, 70256 replayed, 70257 saga marked, 70258 plan stale). Re-check `docs/plans` and the open `docs/plan-*` heads before phase 1.

**Class:** Trivial
**Settled by:** `AGENTS.md` section 7

</details>

<details>
<summary><strong>14. Permission names</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One closed permission per command, shaped like `CommandPermissions.PlatformOperator`: `encina.messaging.<group>.<verb>` (`encina.messaging.outbox.list`, `.outbox.retry`, `.outbox.purge`, `.inbox.list`, `.dlq.replay`, `.saga.list`, `.saga.inspect`, `.saga.compensate`, `.schedule.list`, `.schedule.cancel`)** | The contract requires a closed per-command value and rejects a blank one | None |
| B) One permission per group | Fewer values | The contract is per command |

### Chosen Option: **A**

### Rationale

- A worker does not invent the strings.

**Class:** Trivial
**Settled by:** the #2983 plan, "The shared command contract" (closed per-command permission; `CommandPermissions.PlatformOperator`)

</details>

---

## Implementation Phases

Sixteen pull requests, in order: 1, 2, 3a, 3b, 3c, 3d, 4a to 4h (providers, any order after 2), 3e (after #720), 5. Each builds and passes alone; #2983 phases 1 and 2 are merged first, and running needs its phases 7a and 7c. A PR that adds an interface lands before its implementers; the registration of an administration interface is inside `AddForEncinaCommands`, so a provider without it yields `cli.messaging.administration_unavailable`, never a broken build.

### Phase 1: EventId range (PR 1)

> **Size**: 3 files, about 60 lines. The merge order of the first PR of the five CLI plans is in Prerequisites.

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina/Diagnostics/EventIdRanges.cs` (`CliMessagingOperations = (70250, 70299)`), `src/Encina/PublicAPI.Unshipped.txt`, `docs/engineering/eventid-block-registry.md` (through `docs-writer`). The `AssemblyRanges` entry of `EncinaEventIdAllocationTests.cs` (`Encina.Messaging` also maps the new range) is added in PR 3a with the first `[LoggerMessage]`, because `AssemblyRanges_HasNoStaleEntries` fails for a mapped range without EventIds. `EventIdRanges.cs` keeps its manifest row in `Encina.json` (unit 95, unchanged).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina, issue #2610, plan docs/plans/cli-messaging-operations-implementation-plan-2610.md, choice 13.
TASK: Register EventIdRanges.CliMessagingOperations 70250-70299 (AGENTS.md section 7 workflow).
KEY RULES: re-check claims in docs/plans and open docs/plan-* heads first; PublicAPI and registry through mechanical-fixer and docs-writer; run the allocation and registry-agreement tests.
REFERENCE FILES: src/Encina/Diagnostics/EventIdRanges.cs; docs/engineering/eventid-block-registry.md.
```

</details>

### Phase 2: Administration interfaces and fakes (PR 2)

> **Size**: 15 files (2 sources, 4 fakes, 2 PublicAPI, 2 manifests, 4 test classes, changelog), about 900 lines.

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.Messaging/Administration/MessagingAdministrationModels.cs` (public records: `AdminListQuery(int Take, DateTime? OlderThanUtc, string? State)`, `OutboxAdminEntry(Guid Id, string NotificationType, string State, DateTime CreatedAtUtc, DateTime? ProcessedAtUtc, int RetryCount, DateTime? NextRetryAtUtc)`, `InboxAdminEntry`, `SagaAdminEntry(Guid SagaId, string SagaType, string Status, int CurrentStep, DateTime StartedAtUtc, DateTime LastUpdatedAtUtc, DateTime? CompletedAtUtc, DateTime? TimeoutAtUtc)`, `ScheduleAdminEntry`; none has a text or data member, choice 9), `Administration/IMessagingAdministration.cs` (`IOutboxAdministration` with `ListAsync`, `CountProcessedOlderThanAsync`, `PurgeProcessedAsync(DateTime olderThanUtc, int expectedCount, ct)`; `IInboxAdministration.ListAsync`; `ISagaAdministration` with `ListAsync` and `GetAsync(Guid)`; `IScheduleAdministration.ListAsync`; every method returns `Task<Either<EncinaError, T>>` with a `CancellationToken`).
2. `src/Encina.Testing.Fakes/Administration/FakeOutboxAdministration.cs`, `FakeInboxAdministration.cs`, `FakeSagaAdministration.cs`, `FakeScheduleAdministration.cs` (backed by the existing fake stores).
3. `PublicAPI.Unshipped.txt` of `Encina.Messaging` and `Encina.Testing.Fakes`; manifests `Encina.Messaging.json` and `Encina.Testing.Fakes.json`.
4. Tests (four classes; the test projects already reference `Encina.Testing.Fakes` and `Encina.Messaging`, so no csproj is edited): `tests/Encina.UnitTests/Testing/Fakes/Administration/FakeAdministrationTests.cs`, `tests/Encina.GuardTests/Messaging/Administration/AdministrationGuardTests.cs` (the checked query constructor of the models and every fake's null arguments), `tests/Encina.ContractTests/Messaging/Administration/FakeAdministrationContractTests.cs` (the contract run against the fakes), and `tests/Encina.IntegrationTests/Messaging/Administration/MessagingAdministrationScenarioBase.cs` (an abstract scenario class in the integration project that the provider PRs derive from; it holds the shared behavior cases). Changelog fragment `changelog.d/2610-messaging-administration-interfaces.added.md`.

| File | unit | guard | contract | Justification |
|------|------|-------|----------|---------------|
| `Administration/IMessagingAdministration.cs` | 0 | 0 | 0 | Interfaces with no executable code. |
| `Administration/MessagingAdministrationModels.cs` | 85 | 40 | 0 | Records; guard tests (`AdministrationGuardTests`) reach the checked query constructor (take range, age); no non-BCL interface. |
| `Fake*Administration.cs` (four) | 90 | 25 | 60 | Backed by in-memory fakes; unit by `FakeAdministrationTests`, guard by `AdministrationGuardTests` (null arguments), contract by `FakeAdministrationContractTests`. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Encina, issue #2610, plan phase 2, choices 9, 10, 12; ADR-058 D21.
TASK: Add the four administration interfaces and their models to Encina.Messaging, four fakes to Encina.Testing.Fakes, the fakes' unit, guard and contract tests, and the abstract scenario base in Encina.IntegrationTests that the provider PRs derive from.
KEY RULES: no member exposes ErrorMessage or saga Data; Either and CancellationToken everywhere; XML docs; do not touch the existing store interfaces; PublicAPI and manifests through mechanical-fixer; CRAP <= 10; at most 15 files.
REFERENCE FILES: src/Encina.Messaging/Outbox/IOutboxStore.cs; src/Encina.Testing.Fakes/Stores/FakeOutboxStore.cs; tests/Encina.ContractTests/.
```

</details>

### Phase 3a: Command infrastructure and `outbox list` (PR 3a)

> **Size**: 13 files (`Encina.Messaging.csproj`, 4 sources, registration edit, PublicAPI, manifest, `EncinaEventIdAllocationTests.cs` edit, 3 test classes, changelog), about 800 lines.

<details>
<summary><strong>Tasks</strong></summary>

1. `Encina.Messaging.csproj`: reference to `Encina.Cli.Abstractions`, and `InternalsVisibleTo` for `Encina.UnitTests`, `Encina.GuardTests` and `Encina.ContractTests` (the commands are `internal sealed`). The test projects already reference `Encina.Messaging` (and `Encina.Testing.Fakes`), so the new package reaches them transitively and no test csproj is edited; if the build disagrees, the three references are added and `outbox list` moves to PR 3b.
2. `Cli/MessagingCliDescriptors.cs` (internal: one `CommandDescriptor` per command with `Module = "Encina.Messaging"`, a `Summary`, `Parameters`, `Category = CommandCategories.MessagingOperations`, tenancy factory of choice 8, and a closed `Permission` per command from choice 14, `encina.messaging.<group>.<verb>`, for example `encina.messaging.outbox.list`; registration throws on a blank permission), `Cli/MessagingCliErrors.cs`, `Diagnostics/MessagingCliLogMessages.cs` (70250 to 70258), `Cli/OutboxListCommand.cs` (rows from the administration entries; `administration_unavailable` when the keyed service is missing).
3. `MessagingServiceCollectionExtensions.cs`: register the commands for each enabled pattern; `PublicAPI.Unshipped.txt` (options members only), manifest `Encina.Messaging.json` (existing edited files keep their manifest targets; nothing is lowered), `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs` (`AssemblyRanges`: `Encina.Messaging` also maps `CliMessagingOperations`).
4. Tests: `tests/Encina.UnitTests/Messaging/Cli/OutboxListCommandTests.cs` (fake administration; filters; unavailable), `tests/Encina.GuardTests/Messaging/Cli/MessagingCliGuardTests.cs` (named in every guard column below), `tests/Encina.ContractTests/Messaging/Cli/MessagingCommandContractTests.cs` (registration with `EnableEncinaCommands` under `ValidateOnBuild` and `ValidateScopes`; a pattern disabled registers no command). Changelog fragment.

| File | unit | guard | contract | Justification |
|------|------|-------|----------|---------------|
| `Cli/MessagingCliDescriptors.cs` | 90 | 20 | 40 | Pure factories evaluated with and without multi-tenancy registered; guard by `MessagingCliGuardTests`. |
| `Cli/MessagingCliErrors.cs` | 90 | 30 | 0 | Internal factories, no interface; guard by `MessagingCliGuardTests` (blank values). |
| `Cli/OutboxListCommand.cs` | 90 | 25 | 40 | Filter and unavailable branches; guard by `MessagingCliGuardTests` (null invocation and token). |
| `Diagnostics/MessagingCliLogMessages.cs` | 70 | 20 | 0 | Source-generated; EventIds asserted; guard by `MessagingCliGuardTests` (null logger). |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3a</strong></summary>

```text
CONTEXT: Encina, issue #2610, plan phase 3a, choices 8, 9, 11; phase 2 merged; #2983 phases 1 and 2 merged.
TASK: Add the shared command infrastructure and the read command outbox list to Encina.Messaging.
KEY RULES: commands resolve the administration interface keyed under EncinaAdministrationKey; error codes only; fail closed; never print ErrorMessage; CRAP <= 10; at most 15 files.
REFERENCE FILES: src/Encina.Messaging/MessagingServiceCollectionExtensions.cs; the #2983 plan section "The shared command contract".
```

</details>

### Phase 3b: `inbox list`, `saga list`, `saga inspect`, `schedule list` (PR 3b)

> **Size**: 14 files (4 commands, descriptor and registration edits, manifest, 3 unit test classes, the extended guard and contract classes, changelog), about 900 lines.

<details>
<summary><strong>Tasks</strong></summary>

1. `Cli/InboxListCommand.cs`, `Cli/SagaListCommand.cs`, `Cli/SagaInspectCommand.cs` (`saga_not_found`; entry without `Data`), `Cli/ScheduleListCommand.cs`, descriptor and registration edits (each with its `Permission`, `Summary` and `Parameters`), manifest, tests `InboxListCommandTests.cs`, `SagaCommandsTests.cs`, `ScheduleListCommandTests.cs`, `MessagingCliGuardTests.cs` and `MessagingCommandContractTests.cs` extended. Changelog fragment.

| File | unit | guard | contract | Justification |
|------|------|-------|----------|---------------|
| `Cli/InboxListCommand.cs` | 90 | 25 | 40 | Filter and unavailable; guard by `MessagingCliGuardTests`. |
| `Cli/SagaListCommand.cs` | 90 | 25 | 40 | Status filter and unavailable; guard by `MessagingCliGuardTests`. |
| `Cli/SagaInspectCommand.cs` | 90 | 25 | 40 | Found, not found, no `Data`; guard by `MessagingCliGuardTests`. |
| `Cli/ScheduleListCommand.cs` | 90 | 25 | 40 | Filter and unavailable; guard by `MessagingCliGuardTests`. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3b</strong></summary>

```text
CONTEXT: Encina, issue #2610, plan phase 3b; PR 3a merged.
TASK: Add saga list, saga inspect and schedule list.
KEY RULES: never map ISagaState.Data or ErrorMessage; same patterns as phase 3a.
REFERENCE FILES: the phase 3a files; src/Encina.Messaging/Sagas/ISagaState.cs.
```

</details>

### Phase 3c: `outbox retry`, `outbox purge`, `schedule cancel` (PR 3c)

> **Size**: 15 files (4 sources, 3 edits of descriptors, errors and registration, manifest, 3 unit test classes, guard and contract extended, property class, changelog), about 1,200 lines.

<details>
<summary><strong>Tasks</strong></summary>

1. `Cli/OutboxRetryCommand.cs` (`PlanAsync` counts exhausted rows; `ExecuteAsync(invocation, plan, ct)` calls `OutboxOrchestrator.RequeueExhaustedAsync(ids, ct)` (`OutboxOrchestrator.cs:212-231`, which applies the configured `MaxRetries` before calling the store member) and compares the count; `plan_stale` when different), `Cli/OutboxPurgeCommand.cs` (choice 2), `Cli/ScheduleCancelCommand.cs` (`CancelAsync`; a recurring message is listed as such in the plan), `Cli/MessagingCliLock.cs` (internal: takes `messaging:{pattern}:{command}` when `IDistributedLockProvider` is registered, choice 7; a lock that is registered but held returns `Left` `cli.messaging.lock_unavailable` and the command changes nothing, it never proceeds), descriptor and error edits, registration, manifest, tests `OutboxRetryCommandTests.cs`, `OutboxPurgeCommandTests.cs`, `ScheduleCancelCommandTests.cs`, guard and contract extended, `tests/Encina.PropertyTests/Messaging/Cli/MessagingAdministrationProperties.cs` (against the fakes: purge never removes an unprocessed or exhausted message; requeue touches only exhausted rows; running twice changes nothing). Changelog fragment.

| File | unit | guard | contract | property | Justification |
|------|------|-------|----------|----------|---------------|
| `Cli/OutboxRetryCommand.cs` | 90 | 25 | 40 | 40 | Plan, execute, stale plan, id selection; the property covers "only exhausted". |
| `Cli/OutboxPurgeCommand.cs` | 90 | 25 | 40 | 40 | Cutoff, stale plan; the property covers "never unprocessed". |
| `Cli/ScheduleCancelCommand.cs` | 90 | 25 | 40 | 0 | One store call; unit cases name the branches (`ScheduleCancelCommandTests`). |
| `Cli/MessagingCliLock.cs` | 90 | 25 | 0 | 0 | Unit cases: lock free, no provider, lock held (`Left` `cli.messaging.lock_unavailable`); guard by `MessagingCliGuardTests`; no interface. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3c</strong></summary>

```text
CONTEXT: Encina, issue #2610, plan phase 3c, choices 1, 2, 6, 7, 12; PR 3b merged; #2983 phase 7c is needed to run.
TASK: Add the three mutating commands with plans that bind the confirmation, plus the property tests.
KEY RULES: dry-run by default is the host's; PlanAsync writes nothing; counts bind the plan, ids are never listed in bulk; Conflict when the count changed; no secrets or message bodies in logs; at most 15 files and 1500 lines.
REFERENCE FILES: src/Encina.Messaging/Outbox/IOutboxStore.cs; Scheduling/IScheduledMessageStore.cs; the #2983 plan, choices 5 and 6.
```

</details>

### Phase 3d: `dlq replay` (PR 3d)

> **Size**: 9 files, about 650 lines.

<details>
<summary><strong>Tasks</strong></summary>

1. `Cli/DlqReplayCommand.cs` (`Tenancy = Tenant`; `PlanAsync` counts through `GetCountAsync(filter)`; `ExecuteAsync` calls `ReplayAsync` or `ReplayAllAsync`; a `BatchReplayResult` with failures returns status `Partial`), descriptor and registration edits, manifest, tests `DlqReplayCommandTests.cs`, guard and contract extended. Changelog fragment.

| File | unit | guard | contract | Justification |
|------|------|-------|----------|---------------|
| `Cli/DlqReplayCommand.cs` | 90 | 25 | 40 | One id, filter, partial, tenant denied, already replayed. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3d</strong></summary>

```text
CONTEXT: Encina, issue #2610, plan phase 3d, choices 4 and 5; PR 3c merged.
TASK: Add dlq replay over IDeadLetterManager.
KEY RULES: never offer AllTenants; cap --max at DeadLetterStoreLimits.MaxPageSize; output ids and result codes only.
REFERENCE FILES: src/Encina.Messaging/DeadLetter/IDeadLetterManager.cs; DeadLetterManager.cs; DeadLetterFilter.cs.
```

</details>

### Phase 4: Provider implementations (PRs 4a to 4h)

> **Size**: each PR 12 files (4 classes, the package csproj, registration, PublicAPI, manifest, 1 integration class, 1 guard class, changelog), about 800 lines. Order is free after phases 2 and 3a; they are also gated by #2983 phases 1 and 2 (the registration API and `EncinaAdministrationKey`). Eight PRs: 4a ADO SqlServer, 4b ADO PostgreSQL, 4c ADO MySQL, 4d Dapper SqlServer, 4e Dapper PostgreSQL, 4f Dapper MySQL, 4g EF Core, 4h MongoDB.

<details>
<summary><strong>Tasks</strong></summary>

Per provider package:

1. `Administration/OutboxAdministration{Provider}.cs`, `InboxAdministration{Provider}.cs`, `SagaAdministration{Provider}.cs`, `ScheduleAdministration{Provider}.cs` (suffix `ADO`, `Dapper`, `EF` or `MongoDB`): constructors take the same table or collection names as the stores and validate them (`SqlIdentifierValidator.ValidateTableName`); asynchronous calls with a `CancellationToken` only; SQL per database (SQL Server `TOP (@n)`, PostgreSQL and MySQL `LIMIT @n`; MySQL backtick identifiers); the entry columns of choice 9 only.
2. The package csproj: a `ProjectReference` to `Encina.Cli.Abstractions` (the registration API `AddForEncinaCommands` and `EncinaAdministrationKey` are its types). `ServiceCollectionExtensions.cs`: the four classes registered keyed under `EncinaAdministrationKey` inside `AddForEncinaCommands` (`AddEncinaADO`, `AddEncinaDapper`, `AddEncinaEntityFrameworkCore<TDbContext>`, `AddEncinaMongoDB`). If the #2609 plan's provider PRs have landed first, the reference already exists and is not added again.
3. `PublicAPI.Unshipped.txt`, the package manifest, and a changelog fragment.
4. Tests: one integration class per provider, `tests/Encina.IntegrationTests/{Family}/{Provider}/MessagingAdministration{Provider}IntegrationTests.cs`, deriving from `MessagingAdministrationScenarioBase` of phase 2 and covering the four classes through the shared `[Collection]` fixture (`ADO-SqlServer`, `ADO-PostgreSQL`, `ADO-MySQL`, `Dapper-*`, `EFCore-SqlServer`, `EFCore-PostgreSQL`, `EFCore-MySQL`, the MongoDB collection), `ClearAllDataAsync` in `InitializeAsync`, and a DI case under `ValidateOnBuild` (an unkeyed resolve of each interface fails); one guard class, `tests/Encina.GuardTests/{Package}/MessagingAdministrationGuardTests.cs` (null and invalid table names, null connection factory). The EF PR runs the integration class on three collections. The contract flag of the provider classes is 0: the shared scenario base runs in `Encina.IntegrationTests`, which the contract classifier does not count, and `FakeAdministrationContractTests` (phase 2) covers the interfaces' contract.

| File | unit | guard | contract | integration | Justification |
|------|------|-------|----------|-------------|---------------|
| `OutboxAdministration{Provider}.cs` | 0 | 40 | 0 | 80 | SQL needs a real database: `MessagingAdministration{Provider}IntegrationTests` drives it; unit is 0 for that reason; guard by `MessagingAdministrationGuardTests` (constructor and table-name checks); contract 0 as stated above. |
| `InboxAdministration{Provider}.cs` | 0 | 40 | 0 | 80 | Same. |
| `SagaAdministration{Provider}.cs` | 0 | 40 | 0 | 80 | Same. |
| `ScheduleAdministration{Provider}.cs` | 0 | 40 | 0 | 80 | Same. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: Encina, issue #2610, plan phase 4, choices 8 to 10; phase 2 merged. One provider package per PR.
TASK: Implement the four administration interfaces for one provider package, register them keyed under EncinaAdministrationKey inside AddForEncinaCommands, and add integration, guard and DI tests.
KEY RULES: provider coherence (same behavior on every provider, tested by the shared contract base); asynchronous database calls with a CancellationToken, never the synchronous overloads; table names validated; no ErrorMessage or saga Data in entries; shared [Collection] fixtures, never IClassFixture; at most 15 files and 1500 lines.
REFERENCE FILES: src/Encina.ADO.SqlServer/Outbox/OutboxStoreADO.cs (or the package's own store); tests/Encina.IntegrationTests/ADO/Collections.cs; tests/Encina.IntegrationTests/Messaging/Outbox/OutboxRetryScenarios.cs.
```

</details>

### Phase 3e: `saga compensate` (PR 3e, after #720)

> **Size**: 8 files, about 500 lines.

<details>
<summary><strong>Tasks</strong></summary>

1. `Cli/SagaCompensateCommand.cs` (`PlanAsync` reads the saga; status must be `Running` or `Compensating` (the code `saga.invalid_status` passes through); `ExecuteAsync` calls `ISagaStore` get and update to set `Compensating` with an error code, through the orchestrator's `StartCompensationAsync` when the application registered it; a descriptor-time check returns `cli.messaging.compensation_unavailable` when #720's retry component is not registered), descriptor and registration edits, manifest, tests and extended guard and contract tests. Changelog fragment.

| File | unit | guard | contract | Justification |
|------|------|-------|----------|---------------|
| `Cli/SagaCompensateCommand.cs` | 90 | 25 | 40 | Invalid status, unavailable, success. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3e</strong></summary>

```text
CONTEXT: Encina, issue #2610, plan phase 3e, choice 3; #720 merged (a component resumes Compensating sagas).
TASK: Add saga compensate.
KEY RULES: the command never runs business compensation code; the error code of StartCompensationAsync is a code, never free text; at most 15 files.
REFERENCE FILES: src/Encina.Messaging/Sagas/SagaOrchestrator.cs; the #720 plan.
```

</details>

### Phase 5: Documentation (PR 5)

> **Size**: about 6 files, about 450 lines.

<details>
<summary><strong>Tasks</strong></summary>

1. Through `docs-writer`: `docs/features/cli-messaging-operations.md` (commands, what each mutating command may touch, tenancy, lock rule), `src/Encina.Messaging/README.md`, the provider READMEs that list their registrations, `docs/INVENTORY.md`.
2. Load and benchmark justification `.md` files (one-shot operator commands) in the test projects. Verify the build with zero warnings and every flag at its target.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
CONTEXT: Encina, issue #2610, plan phase 5; the other PRs merged.
TASK: Document the messaging operation commands for operators.
KEY RULES: one Diataxis quadrant per page; identifiers verified in src/; no hand-typed coverage figures.
REFERENCE FILES: this plan; ADR-058; .claude/skills/encina-docs/SKILL.md.
```

</details>

---

## Research

### Standards and specifications

| Standard | Relevance |
|----------|-----------|
| Enterprise Integration Patterns: dead letter channel, guaranteed delivery | Replay and requeue semantics |
| ADR-058 D21 | Separate administration interfaces |
| ADR-054, ADR-062 | Telemetry tags; error categories |

### Existing infrastructure to leverage

| Component | Location | Use |
|-----------|----------|-----|
| `IOutboxStore.RequeueExhaustedAsync`, `IScheduledMessageStore.CancelAsync` | `src/Encina.Messaging/` | Reused members |
| `IDeadLetterManager`, `DeadLetterFilter` | `src/Encina.Messaging/DeadLetter/` | Replay |
| `SagaOrchestrator.StartCompensationAsync`, `SagaStatus` | `src/Encina.Messaging/Sagas/` | Compensation marking |
| `SqlIdentifierValidator` | `src/Encina.Messaging/SqlIdentifierValidator.cs` | Table names |
| Fakes | `src/Encina.Testing.Fakes/Stores/` | Phase 2 fakes build on them |
| Collection fixtures | `tests/Encina.IntegrationTests/{ADO,Dapper}/Collections.cs`, `Infrastructure/EntityFrameworkCore/Collections.cs`, `Infrastructure/MongoDB/` | Provider tests |
| Command contract and host | #2983 plan (merged; its Dilemmas pending) | Registration, gates, audit |

### Event ID allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` (`CliMessagingOperations`, new) | 70250-70299 | Registered in phase 1; ids packed from 70250 |
| Provider packages | none | The administration classes do not log; failures are returned |

### Estimated file count

| Category | Files |
|----------|-------|
| Production source, new (interfaces, models, commands, 32 provider classes, 4 fakes) | 52 |
| Production source, edited (registrations, csproj) | 14 |
| PublicAPI, manifests | 26 |
| Tests | 38 |
| Documentation and changelog | 22 |

---

## Combined AI Agent Prompts

<details>
<summary><strong>All phases</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10, C# 14, nullable, pre-1.0, Either-based errors. Issue #2610 adds ten messaging operation commands on the #2983 command contract and four administration interfaces implemented on every provider.
IMPLEMENTATION OVERVIEW: 1 EventId range 70250-70299; 2 interfaces, models, fakes, abstract contract tests; 3a to 3d the commands (reads, mutations, dlq replay); 4a to 4h provider implementations; 3e saga compensate after #720; 5 documentation.
KEY PATTERNS: apply the maintainer's answers first; commands are written once over the abstractions; administration interfaces are keyed under EncinaAdministrationKey and absent from business code; entries never carry ErrorMessage or saga Data; plans bind confirmation by count; fail closed on tenant; asynchronous database calls with a CancellationToken; each PR at most 15 files and 1500 lines with its own tests; PublicAPI, manifests and changelog through mechanical-fixer, documentation through docs-writer.
REFERENCE FILES: docs/plans/cli-messaging-operations-implementation-plan-2610.md; docs/architecture/adr/058-encina-cli-command-architecture.md; src/Encina.Messaging/.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | Operator reads must be fresh; the pending-cache plans (#700, #695, #696) are about the runtime stores. |
| 2 | OpenTelemetry | ✅ | The #2983 host owns span `encina.cli.command` and counter `encina.cli.command.executions`; the tenant tag only when multi-tenancy is enabled (ADR-054 D4). |
| 3 | Structured Logging | ✅ | `MessagingCliLogMessages`, EventIds from 70250; ids and codes only. |
| 4 | Health Checks | ❌ N/A | No dependency owned; the existing outbox, inbox, saga and scheduling checks stay. |
| 5 | Validation | ✅ | Filters, ages, take and table names validated (`cli.messaging.filter_invalid`). |
| 6 | Resilience | ❌ N/A | Single store calls under the host's cancellation token; a retry is the operator's choice. |
| 7 | Distributed Locks | ✅ | Used when a provider is registered; otherwise row-level guards (Dilemma D7). |
| 8 | Transactions | ❌ N/A | Each command is one conditional statement or one store call; no multi-operation atomicity is claimed. |
| 9 | Idempotency | ✅ | Requeue, purge and cancel are idempotent by construction; no key store here (Dilemma D6). |
| 10 | Multi-Tenancy | ✅ | Dilemma D8; `dlq replay` is tenant-scoped; the reserved tenant `default` is refused by the host. |
| 11 | Module Isolation | ✅ | A command exists only when its pattern is registered and enabled. |
| 12 | Audit Trail | ✅ | Host-written write-ahead operation audit for the mutating commands; the replay-context audit belongs to #2013. |

---

## Prerequisites & Dependencies

| Item | State | Effect |
|------|-------|--------|
| #2605 and ADR-058 | Closed, accepted | Architecture |
| Merge order of the first PR of the five CLI plans (all edit `EventIdRanges.cs`, the `Encina` PublicAPI file and `eventid-block-registry.md`) | #2608, #2609, #2610, #2611, #2612 | The order of their slots (70150, 70200, 70250, 70300, 70350), so the registry stays packed; each later PR rebases on the earlier one's lines |
| #2983 | Open; plan merged, its Dilemmas pending | Phases 1 and 2 gate phases 3a to 3e **and** phase 4 (provider registration uses its API); phases 7a and 7c gate running |
| #2609 plan | Batch sibling | Both plans edit `Encina.Messaging.csproj` (reference to `Encina.Cli.Abstractions`), `MessagingServiceCollectionExtensions.cs`, `EventIdRanges.cs`, `EncinaEventIdAllocationTests.cs` and each provider's `ServiceCollectionExtensions.cs`/csproj; whichever lands second does not re-add the reference |
| #719 | Closed | Store changes settled for that issue |
| #718 | Open | Changes the ADO outbox store; phase 4a to 4c re-read it at brief time |
| #720, #736 | Open (plans) | Saga compensation recovery and `ISagaState` changes; gate for PR 3e |
| #737, #738, #739 | Open | Tenant ids on outbox, saga and scheduled messages; reopen choice 8 |
| #2972, #3024 | Open | The surface shares the catalogue; idempotency keys |
| #3420 | Open | `FailedPrecondition` not used until it lands |

**Risks**: eight provider PRs drift apart (the shared contract base is the guard); the provider count (8 packages for 10 variants); `ISagaState` changes of #720 and #736 touching the saga administration.

## Next Steps

1. The maintainer answers the Dilemmas (choices 1 to 8) when work starts.
2. Re-check the EventId claim before phase 1.
3. After #720 lands, brief PR 3e.
4. After #737 to #739 land, reopen choice 8 for those patterns.

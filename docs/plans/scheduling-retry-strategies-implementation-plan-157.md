# Implementation Plan: Custom retry strategies for scheduled messages

> **Issue**: [#157](https://github.com/dlrivada/Encina/issues/157)
> **Type**: Feature (milestone v0.18.0)
> **Complexity**: Medium (strategy types and routing are small; honoring a dead letter and per-type limits needs a column and store members on all 10 database providers)
> **Estimated Scope**: about 700 lines of production code and 2,600 lines of tests, documentation and manifests; about 26 pull requests, each at most 15 files and 1,500 changed lines
> **Family**: scheduling-2 (#151 grouping, #155 conditions, #156 chaining, #157 retry strategies, #158 compensation)

---

## Summary

A scheduled message can use a retry strategy chosen by its request type: exponential, linear, constant, Fibonacci, no retry, or a user's own.

Checked against `origin/main` (`d8d526bdd`, 2026-12-04):

- A replaceable policy already exists: `IScheduledMessageRetryPolicy.Compute(int retryCount, int maxRetries, DateTime nowUtc)` returns `RetryDecision(DateTime? NextRetryAtUtc, bool IsDeadLettered)`. `ExponentialBackoffRetryPolicy` is registered with `TryAddSingleton`. The issue's "only exponential backoff" is therefore about built-ins and per-type selection, not about extensibility.
- `Compute` receives no request type, so no policy can vary by type today.
- `SchedulingOptions` has `MaxRetries` (3, total attempts) and `BaseRetryDelay` (5 s). There is no `AddEncinaScheduling` for the scheduler; scheduling is enabled with `UseScheduling` and configured through `MessagingConfiguration.SchedulingOptions`.
- `SchedulerOrchestrator.MarkAsFailedAsync` passes `_options.MaxRetries` to `Compute` and writes only `NextRetryAtUtc` through `IScheduledMessageStore.MarkAsFailedAsync`. **`IsDeadLettered` is never persisted.** All 10 stores select due messages with `RetryCount < maxRetries` and treat a null `NextRetryAtUtc` as "due". So a policy that dead-letters early (the existing public extension point) is run again until `SchedulingOptions.MaxRetries`, and a policy with a larger limit is never selected beyond it. By reading, not executed; filed as #4876.
- `ExponentialBackoffRetryPolicy` computes `BaseRetryDelay * 2^retryCount` with `DateTime.AddMilliseconds`, which throws for large counts, inside the failure path of the batch.

**What is delivered**: `IRetryStrategy` with five built-ins, per-type selection, a persisted dead letter, saturating delay arithmetic, observability and documentation.

**Not delivered**: jitter in the built-ins (ADR-055 D5 (i): delayed retries get none; a custom strategy may add it), Polly or `Encina.Resilience` in scheduling, immediate retries (ADR-055 R4), per-tenant strategies, and the #2138 health check changes.

**Provider category**: Database (10): ADO.NET x3, Dapper x3, EF Core x3 (SqlServer, PostgreSQL, MySQL), MongoDB. The strategies themselves are provider-independent.

**Affected packages**: `Encina.Messaging`, the six ADO.NET and Dapper packages, `Encina.EntityFrameworkCore`, `Encina.MongoDB`, `Encina.OpenTelemetry` (decorator), `Encina.Testing`, `Encina.Testing.Fakes`, `Encina.Testing.Bogus`, `Encina.Testing.FsCheck`.

---

## Design Choices

<details>
<summary><strong>1. Shape of the extension point (Dilemma 1)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) New `IRetryStrategy` (`int MaxRetries`, `TimeSpan CalculateDelay(int retryCount)`) used by a default `StrategyScheduledRetryPolicy : IScheduledMessageRetryPolicy`; `Compute` takes a `ScheduledRetryContext`** | Strategies are pure and easy to test; the whole policy stays replaceable for users who need more | Two extension points |
| **B) Replace `IScheduledMessageRetryPolicy` with `IRetryStrategy` (the issue's sketch), the orchestrator selecting it by type** | One concept | A strategy cannot see the error code or return a dead letter for a specific error |
| **C) No strategy type: several `IScheduledMessageRetryPolicy` implementations selected per type** | No new interface | Every implementer repeats the exhaustion and clock arithmetic |

### Chosen Option: **A — strategy under the policy** (recommended, pending the maintainer)

### Rationale

- A wins when most users only want a delay curve and a few need error-aware decisions. B wins if error-aware decisions are not wanted. C wins if strategies must decide on anything but delay.
- Under every option the type being retried must reach the decision: `ScheduledRetryContext(Guid MessageId, Type? RequestType, int RetryCount, int DefaultMaxRetries, DateTime NowUtc, string ErrorCode)`; `RequestType` is null for an unknown stored type. `EncinaError.Message` is not part of it.

</details>

<details>
<summary><strong>2. A dead-letter decision is persisted</strong></summary>

**Class:** Settled
**Settled by:** AGENTS.md section 3 (a failed operation ends in retry, dead letter or exception per its semantics; a decision the orchestrator takes must not be lost).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The orchestrator records a dead letter through a store member of its own, and the due query never returns it again** | The decision of any policy is honored | One new member on all providers |
| **B) Keep writing `NextRetryAtUtc = null`** | No change | An early dead letter is executed again |

### Chosen Option: **A — persist it**

### Rationale

- B contradicts the decision returned by the policy. How the dead letter is represented depends on choice 3.

</details>

<details>
<summary><strong>3. Limit precedence and its representation (Dilemma 2)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A strategy's `MaxRetries` wins, in both directions. A `DeadLetteredAtUtc` column; due queries filter on it and no longer take `maxRetries`** | The issue's example (10 for payments, 3 globally) works; dead letters are explicit and queryable | A column and a signature change on 10 providers |
| **B) `SchedulingOptions.MaxRetries` is a ceiling; a strategy can only lower it. The dead-letter member sets `RetryCount` to the ceiling; no column** | Much smaller | The issue's payment example needs raising the global limit; raising it later revives old dead letters |
| **C) A per-row `MaxRetries` column stamped at scheduling** | The limit travels with the row | A configuration change does not reach scheduled rows; still needs the dead-letter write |

### Chosen Option: **A — strategy limit, explicit dead letter** (recommended, pending the maintainer)

### Rationale

- A wins when types need more attempts than the default. B wins when the default is also a deliberate ceiling. C wins when a row must keep the rules it was scheduled with.
- Under B, phases 2 and 3 shrink to one member per store, phase 6 is not needed and `GetDueMessagesAsync` keeps its signature. `MaxRetries` keeps its current meaning of total attempts in every option.

</details>

<details>
<summary><strong>4. How a strategy is selected (Dilemma 3)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) By CLR type: `options.UseRetryStrategy<ProcessPaymentCommand>(strategy)`** | Rename-safe, checked by the compiler | Cannot come from configuration files |
| **B) By string short name (the issue's dictionary)** | Bindable from `appsettings.json` | Collisions between namespaces; a rename silently falls back to the default |
| **C) Attribute `[ScheduledRetry]` on the request type** | Declared next to the request | No per-environment values, not usable on types the user does not own |

### Chosen Option: **A — by CLR type** (recommended, pending the maintainer)

### Rationale

- A wins for code-first configuration. B wins when operators tune retries per environment. C wins when retry behavior is part of the request's contract.
- Unknown stored types use the default strategy.

</details>

<details>
<summary><strong>5. The existing `MaxRetries` and `BaseRetryDelay` (Dilemma 4)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Keep both; they build the default exponential strategy when `DefaultRetryStrategy` is null** | Short default configuration | Two ways to express the default |
| **B) Remove `BaseRetryDelay`; `DefaultRetryStrategy` (never null) is the only way** | One place | `MaxRetries` still needed by the health check and the processor log |

### Chosen Option: **A — build the default from them** (recommended, pending the maintainer)

### Rationale

- A wins when most applications only tune the two numbers. B wins when one explicit object is preferred (AGENTS.md section 1 allows the break).

</details>

<details>
<summary><strong>6. A strategy that throws or returns an unusable delay (Dilemma 5)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Log it, use the default strategy for that message** | The message keeps retrying | The configured behavior is silently different until the log is read |
| **B) Dead-letter the message** | Visible at once | One bad strategy dead-letters every failing message |

### Chosen Option: **A — fall back to the default** (recommended, pending the maintainer)

### Rationale

- A wins when strategy bugs should not lose work. B wins when running with another curve is worse than stopping. A negative delay counts as unusable in both.

</details>

<details>
<summary><strong>7. Delay arithmetic never throws</strong></summary>

**Class:** Settled
**Settled by:** AGENTS.md section 3 (background loops never let an exception escape; a `TimeProvider` supplies the time).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Delays saturate at a fixed ceiling every database stores unchanged, computed in one shared helper** | No overflow for any count | A huge delay means "never in practice" |
| **B) Leave it to `DateTime` arithmetic** | No code | `ArgumentOutOfRangeException` aborts the batch |

### Chosen Option: **A — saturate**

### Rationale

- B breaks the batch for every other message.

</details>

<details>
<summary><strong>8. No resilience package in the scheduler</strong></summary>

**Class:** Settled
**Settled by:** ADR-055 R4 and ADR-050 (Messaging requires `Encina.Resilience` only for immediate retries; scheduled retries are delayed retries persisted in the store).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Built-in strategies live in `Encina.Messaging`, no Polly reference** | Matches the closed dependency list | Fibonacci and linear are written here |
| **B) Use Polly delay types** | Reuses code | New dependency outside the closed list; Polly delays are for in-process pipelines |

### Chosen Option: **A — own, in Messaging**

### Rationale

- B is excluded by the closed list.

</details>

<details>
<summary><strong>9. Provider scope</strong></summary>

**Class:** Settled
**Settled by:** AGENTS.md section 5 (every provider-dependent feature on all 10 database providers).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Every store change on the 10 providers** | Coherent | Eight store pull requests |
| **B) EF Core first** | Faster | Breaks the provider rule |

### Chosen Option: **A — all 10**

### Rationale

- The `IScheduledMessageFactory.Create` signature does not change; `DeadLetteredAtUtc` starts null.

</details>

---

## Implementation Phases

**Delivery order** (every pull request builds on its own). Concrete members come before interface members; a replaced member is added, callers switch, then the old one is removed.

| PR | Content | Files | Lines (est.) |
| --- | --- | ---: | ---: |
| P1 | Strategy interface, built-ins, delay helper | 12 | 800 |
| P2-P7 | ADO and Dapper, one provider each: column, concrete members | 12 ADO, 10 Dapper | 350 |
| P8, P9 | EF Core, MongoDB | 9, 7 | 350 |
| P10 | `DeadLetteredAtUtc` and `IsDeadLettered()` on `IScheduledMessage`, non-provider implementers | 13 | 200 |
| P11 | Store interface members (additive), decorator, fake store | 11 | 350 |
| P12 | Orchestrator persists the dead letter (**closes #4876**) | 9 | 400 |
| P13 | Health check and testing helper use the new query | 9 | 300 |
| P14 | `Compute(ScheduledRetryContext)` replaces the old signature | 9 | 300 |
| P15 | Strategy policy, options, registration, logs, doc references to the new default | 15 | 900 |
| P16 | Tests switch to the new policy; `ExponentialBackoffRetryPolicy` removed | 14 | 500 |
| P17, P18 | Remove the old store members, then the old message members, from interfaces and non-providers | 9, 12 | 250 |
| P19, P20 | Remove the old concrete members, ADO: stores, then entities | 12, 7 | 250 |
| P21, P22 | The same for Dapper: stores, then entities | 15, 6 | 250 |
| P23, P24 | The same for EF Core: store, then entity | 13, 6 | 250 |
| P25 | The same for MongoDB | 7 | 150 |
| P26 | Documentation and finalization | 8 | 300 |

**Implementers and callers per interface change** (searched in `src/` and `tests/`; test substitutes compile unchanged):

| PR | Change | Must compile or be edited in that PR |
| --- | --- | --- |
| P10 | `IScheduledMessage` gains two members | Eight provider entities (already done in P2 to P9); `Testing.Fakes` and `Testing.Bogus` `FakeScheduledMessage`, `ArbitraryScheduledMessage`, two `BenchmarkScheduledMessage` |
| P11 | `IScheduledMessageStore` gains two members | Eight provider stores (done), `InstrumentedScheduledMessageStore`, `FakeScheduledMessageStore`; no other implementer exists |
| P14 | `Compute` signature | `ExponentialBackoffRetryPolicy`, `SchedulerOrchestrator`, the three policy test files; no test implements the interface |
| P16 | Class removed | `RegisterScheduling` (switched in P15), doc references in `IScheduledMessageRetryPolicy.cs` and `SchedulerOrchestrator.cs` (P15), eight test files that construct it |
| P17 | Old store member removed | Decorator, fake store, `InstrumentedScheduledMessageStoreTests`, `InstrumentedStoreMethodGuardTests`; orchestrator, health check and helper switched in P12 and P13 |
| P18 | `IsDeadLettered(int)` removed | The five non-provider implementers; the caller `src/Encina.Testing.FsCheck/EncinaProperties.cs` (`ScheduledDeadLetterIsConsistent`, which loses its `maxRetries` parameter) with `EncinaPropertiesTests.cs`; `ScheduledMessageFakerTests.cs`. The outbox members of the same name are not touched |
| P19 to P25 | Concrete members removed | Provider tests that call them (guard, integration, unit, `ScheduledMessageStoreEFTestsBase`, `StoreImplementationContractTests`, the EF benchmarks) and the `ScheduledMessage.IsDeadLettered` entries in the EF Core and MongoDB `GlobalSuppressions.cs` |

**#4876 order.** The early dead letter is issue #4876. It is closed by P2 to P12, after Dilemma 2 is answered, and lands before P14 and before any #158 work. A stand-alone fix before that answer is possible without a schema change: it is option B of choice 3 (a `MarkAsDeadLetteredAsync(id, errorMessage, maxRetries)` member on the 10 stores that raises `RetryCount` to the limit, and the orchestrator calling it); choosing A later replaces it. #4858 (a store `Left` reported as success) merges before P12.

### Phase 1: Strategies (P1)

<details>
<summary>Tasks</summary>

In `src/Encina.Messaging/Scheduling/Retry/`, namespace `Encina.Messaging.Scheduling`:

1. `IRetryStrategy.cs`: `int MaxRetries { get; }` (total attempts, at least 1); `TimeSpan CalculateDelay(int retryCount)` (`retryCount` = failures so far, 0 for the first).
2. `ExponentialRetryStrategy(TimeSpan baseDelay, int maxRetries)` (`base * 2^n`, today's formula; the issue's table shows `2 * base` for retry 1, today's behaviour wins), `LinearRetryStrategy` (`base * (n+1)`), `ConstantRetryStrategy` (`base`), `FibonacciRetryStrategy` (`base * fib(n+1)`: 1, 1, 2, 3, 5), `NoRetryStrategy` (`MaxRetries` 1). Constructors throw `ArgumentOutOfRangeException` for a non-positive delay or `maxRetries` below 1.
3. `RetryDelays.cs` (internal): saturating multiply and add on `TimeSpan` and `DateTime`, with the ceiling `9999-01-01T00:00:00Z` (below `DateTime.MaxValue`, so no provider rounds or converts it to infinity).
4. Unit tests (the issue's table), guard, contract (every built-in honors the interface contract) and FsCheck tests (non-negative, non-decreasing, never throws for any `retryCount`); manifest; PublicAPI.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina issue #157, plan docs/plans/scheduling-retry-strategies-implementation-plan-157.md. Confirm Dilemmas 1 to 5 first.
TASK: Add IRetryStrategy, the five built-ins and the saturating delay helper with their tests.
KEY RULES: no overflow for any retryCount; constructor argument checks with guard tests in Encina.GuardTests; no Polly reference; XML docs; PublicAPI and manifest through mechanical-fixer.
REFERENCE FILES: src/Encina.Messaging/Scheduling/ExponentialBackoffRetryPolicy.cs, RetryDecision.cs, tests/Encina.ContractTests/Messaging/Scheduling/ExponentialBackoffRetryPolicyContractTests.cs
```

</details>

### Phase 2: ADO.NET and Dapper stores (P2 to P7)

<details>
<summary>Tasks</summary>

1. `Scheduling/ScheduledMessage.cs`: `public DateTime? DeadLetteredAtUtc { get; set; }` and `public bool IsDeadLettered() => DeadLetteredAtUtc is not null;`.
2. `Scripts/004_CreateScheduledMessagesTable.sql` and `000_CreateAllTables.sql`: `DeadLetteredAtUtc` nullable timestamp (type and casing as the script).
3. Store: `public Task<Either<EncinaError, Unit>> MarkAsDeadLetteredAsync(Guid messageId, string errorMessage, CancellationToken cancellationToken = default)` (sets `ErrorMessage`, `RetryCount + 1`, `NextRetryAtUtc = NULL`, `DeadLetteredAtUtc = now`, `LastExecutedAtUtc = now`) and `public Task<...> GetDueMessagesAsync(int batchSize, CancellationToken cancellationToken = default)` (`DeadLetteredAtUtc IS NULL`, no retry count filter, `ProcessedAtUtc IS NULL`). The existing overload also gains `DeadLetteredAtUtc IS NULL`. `RescheduleRecurringMessageAsync` clears the column.
4. Column lists. SQL Server and MySQL select `*`. **PostgreSQL lists columns**: add `deadletteredatutc` to the existing and the new `SELECT` in `Encina.ADO.PostgreSQL` (and read it in `MapToScheduledMessage`) and in `Encina.Dapper.PostgreSQL` (whose list also has `correlationid, metadata`). The ADO SQL Server and MySQL mappers read the column too.
5. `AddAsync` does not change: it takes `IScheduledMessage`, which has no such member before P10, and a new row is never dead-lettered (the column defaults to null).
6. The `(ProcessedAtUtc IS NULL OR IsRecurring = 1)` branch is #1967; if #133's R0a/R0b or the #1967 fix has not merged, do not copy it into the new overload.
7. ADO pull requests update `tests/Encina.TestInfrastructure/Schemas/` and `AdoSchemaBuilder.cs`; Dapper pull requests update `DapperSchemaBuilder.cs`. Integration tests with `[Collection("{ADO|Dapper}-{Db}")]`: the column holds the instant after `MarkAsDeadLetteredAsync` (raw query); a dead-lettered row is returned by neither overload; both overloads map a live row; a row with `RetryCount` above the default limit and no dead letter is returned by the new one; a saturated `NextRetryAtUtc` round-trips. Guard tests; PublicAPI; manifest.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Encina issue #157, plan Phase 2. One provider per pull request, ADO before Dapper of the same database.
TASK: Add DeadLetteredAtUtc, MarkAsDeadLetteredAsync and the GetDueMessagesAsync overload without maxRetries.
KEY RULES: both SQL scripts; PostgreSQL SELECT lists include the column; AddAsync unchanged; async database calls with the CancellationToken; TimeProvider; never log EncinaError.Message; shared collection fixtures; guard tests in Encina.GuardTests.
REFERENCE FILES: src/Encina.ADO.SqlServer/Scheduling/ScheduledMessageStoreADO.cs, src/Encina.Dapper.SqlServer/Scheduling/ScheduledMessageStoreDapper.cs
```

</details>

### Phase 3: EF Core and MongoDB (P8, P9)

<details>
<summary>Tasks</summary>

1. P8: entity property and `public bool IsDeadLettered() => DeadLetteredAtUtc is not null;` (P10 needs it), `ScheduledMessageConfiguration` mapping, the two members in `ScheduledMessageStoreEF` (the dead letter is committed by the batch `SaveChangesAsync`, whose `Left` the batch already returns), `RescheduleRecurringMessageAsync` clears the column; integration tests on SqlServer, PostgreSQL and MySQL, including a saturated `NextRetryAtUtc`.
2. P9: document property and `IsDeadLettered()` on the MongoDB entity (P10 needs it), the two members in `ScheduledMessageStoreMongoDB`, through the session extensions already used; `RescheduleRecurringMessageAsync` clears the field; same integration tests. `AddAsync` (which rebuilds a non-MongoDB message field by field) needs no change: new rows are never dead-lettered.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Encina issue #157, plan Phase 3.
TASK: Implement the dead-letter column and members in the EF Core and MongoDB stores.
KEY RULES: EF commits only through SaveChangesAsync; MongoDB writes join the session; shared fixtures; no synchronous driver calls.
REFERENCE FILES: src/Encina.EntityFrameworkCore/Scheduling/ScheduledMessageStoreEF.cs, src/Encina.MongoDB/Scheduling/ScheduledMessageStoreMongoDB.cs
```

</details>

### Phase 4: Interfaces and callers (P10 to P13)

<details>
<summary>Tasks</summary>

1. P10: `DeadLetteredAtUtc` and `IsDeadLettered()` on `IScheduledMessage`, implemented by the non-provider types: `Testing.Fakes/Models/FakeScheduledMessage.cs` (including `Clone`), `Testing.Bogus/ScheduledMessageFaker.cs`, `Testing.FsCheck/ArbitraryMessages.cs` and the two `BenchmarkEntityFactory.cs`; their PublicAPI, manifests and tests.
2. P11: the two members on `IScheduledMessageStore`, implemented in `InstrumentedScheduledMessageStore` (span `encina.scheduling.dead_letter`) and `FakeScheduledMessageStore`. Contract tests call the fake and the wrapper.
3. P12 (closes #4876): `SchedulerOrchestrator.MarkAsFailedAsync` calls `MarkAsDeadLetteredAsync` when `decision.IsDeadLettered` (after the existing dead letter capture) and `MarkAsFailedAsync` otherwise; `ProcessDueMessagesAsync` and `GetPendingCountAsync` use the new overload; tests that stub the old calls (`SchedulerOrchestratorTests`, its guard tests, `ErrorMessageLeakTests`, `DeadLetterSourcesCaptureTests`) move with it. A `Left` from either write is never reported as success: it follows the reporting that the #4858 fix defines, with a test for the dead-letter write returning `Left`. Regression test: an early dead letter is not dispatched again.
4. P13: `SchedulingHealthCheck` and `SchedulingTestHelper` use the new overload.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: Encina issue #157, plan Phase 4. The 8 store pull requests are merged.
TASK: Add the interface members and make the orchestrator, health check and testing helper use them.
KEY RULES: a Left is never swallowed or reported as success (#4858 merged first); capture then dead letter, as today; the #4876 regression test fails without the fix; at most 15 files per pull request.
REFERENCE FILES: src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs, IScheduledMessageStore.cs, src/Encina.Messaging/Health/SchedulingHealthCheck.cs, src/Encina.OpenTelemetry/MessagingStores/InstrumentedScheduledMessageStore.cs
```

</details>

### Phase 5: Routing, options and registration (P14 to P16)

<details>
<summary>Tasks</summary>

1. P14: `ScheduledRetryContext` (public sealed record, choice 1) and `IScheduledMessageRetryPolicy.Compute(ScheduledRetryContext context)` replace the old signature in one pull request: the interface, `ExponentialBackoffRetryPolicy` (the only implementer in the repository), the orchestrator call and the three policy test files (unit, guard, contract), which call `Compute` directly.
2. P15: `SchedulingOptions`: `IRetryStrategy? DefaultRetryStrategy`; `SchedulingOptions UseRetryStrategy<TRequest>(IRetryStrategy strategy)`; internal read-only map. `StrategyScheduledRetryPolicy` (public sealed, takes `SchedulingOptions`, `ILogger`) resolves the strategy by `context.RequestType`, falls back to the default (built from `MaxRetries` and `BaseRetryDelay` when null), dead-letters when `RetryCount + 1 >= MaxRetries`, saturates the instant, and applies choice 6 on an exception. `OperationCanceledException` propagates. The XML documentation of `IScheduledMessageRetryPolicy` and of the orchestrator constructor, which name `ExponentialBackoffRetryPolicy`, now names the new default (so P16 can delete the class without broken references).
3. `RegisterScheduling` registers it with `TryAddSingleton`; `UseRetryStrategy` and registration throw `ArgumentOutOfRangeException` for a strategy whose `MaxRetries` is below 1 (a custom strategy can bypass the built-in constructors). DI test with `ValidateOnBuild` and `ValidateScopes`.
4. `Diagnostics/SchedulingRetryLog.cs`: 11195 message dead-lettered by its strategy (Warning; message id, attempts, error code), 11196 strategy failed (Error; message id, exception through `ForLogging()`). Counter `encina.scheduling.retry.decisions` tagged `outcome` (`retry`, `dead_letter`) and `strategy` (type name; no request type, no tenant).
5. P16: replace the `ExponentialBackoffRetryPolicy` constructions in the eight remaining test files with `StrategyScheduledRetryPolicy`, then delete the class and its three test files.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: Encina issue #157, plan Phase 5. Strategies and store changes are merged.
TASK: Route retries through per-type strategies and register the policy.
KEY RULES: EventIds 11195-11196; no EncinaError.Message or payload in logs; TimeProvider only; the user's own IScheduledMessageRetryPolicy still wins (TryAdd); CRAP <= 10.
REFERENCE FILES: src/Encina.Messaging/MessagingServiceCollectionExtensions.cs, src/Encina.Messaging/Scheduling/SchedulingOptions.cs, tests/Encina.UnitTests/Messaging/Scheduling/SchedulerOrchestratorTests.cs
```

</details>

### Phase 6: Removal of the old members (P17 to P25)

<details>
<summary>Tasks</summary>

1. P17: delete `GetDueMessagesAsync(batchSize, maxRetries, ct)` from `IScheduledMessageStore`, the decorator, the fake store and their tests. P18: delete `IsDeadLettered(int)` from `IScheduledMessage` and the five non-provider implementers, and rewrite `EncinaProperties.ScheduledDeadLetterIsConsistent` to use `IsDeadLettered()` and `DeadLetteredAtUtc`.
2. P19 to P25: delete the concrete overloads, then `IsDeadLettered(int)` of the provider entities, with the tests, benchmarks and suppressions of the implementers table.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT: Encina issue #157, plan Phase 6. All callers use the new members.
TASK: Remove the old members completely.
KEY RULES: no compatibility shims; RS0017 lines removed from PublicAPI; each pull request builds; at most 15 files.
REFERENCE FILES: src/*/Scheduling/ScheduledMessageStore*.cs
```

</details>

### Phase 7: Documentation and finalization (P26)

<details>
<summary>Tasks</summary>

1. `docs/features/scheduling-retry-strategies.md` (strategy table, selection, limits, jitter note), `src/Encina.Messaging/README.md`, `docs/INVENTORY.md`, ADR for the dead-letter representation (number assigned when opened).
2. `changelog.d/157-scheduling-retry-strategies.added.md` (and `4876-scheduling-early-dead-letter.fixed.md` in P12).
3. `tests/Encina.BenchmarkTests` and load test justification `.md` files.

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT: Encina issue #157, plan Phase 7.
TASK: Document strategies, write the ADR and fragments.
KEY RULES: documentation through docs-writer; no ADR number invented.
REFERENCE FILES: src/Encina.Messaging/README.md, docs/architecture/adr/index.md
```

</details>

### Per-file coverage targets

| File | unit | guard | contract | property | integration | Justification |
| --- | ---: | ---: | ---: | ---: | ---: | --- |
| `Retry/*Strategy.cs` (five) | 100 | 60 | 60 | 70 | - | Contract and FsCheck tests call every built-in; guards on constructors |
| `Retry/IRetryStrategy.cs` | 0 | - | - | - | - | Interface, no executable lines |
| `Retry/RetryDelays.cs` | 100 | 0 | - | 80 | - | Internal; overflow property |
| `StrategyScheduledRetryPolicy.cs` | 95 | 20 | 50 | - | - | Guard tests reach only the argument checks; routing is unit tested |
| Provider `ScheduledMessage.cs` (8) | 90 | 0 | - | - | - | Properties and parameterless predicates; nothing for guard tests |
| `ScheduledMessageConfiguration.cs` | 90 | 0 | - | - | - | Mapping run by the model build; no argument check |
| `FakeScheduledMessage.cs` | 90 | 0 | - | - | - | Properties, `Clone` and predicates; no parameters to guard |
| `ScheduledMessageFaker.cs` | 95 | 28 | - | - | - | Keeps the manifest targets |
| `ArbitraryMessages.cs` | 70 | 0 | - | - | - | Only the scheduled message type changes; no parameters in the new members |
| `EncinaProperties.cs` | 70 | 0 | - | - | - | One property rewritten, called by its unit tests; it checks no argument, so nothing for guard tests |
| `Testing/Messaging/SchedulingTestHelper.cs` | 85 | 11 | - | - | - | Keeps the manifest targets |
| `ExponentialBackoffRetryPolicy.cs` (until P16) | 100 | 60 | 60 | - | - | Existing three test files updated in P14 |
| `ScheduledRetryContext.cs` | 100 | 50 | - | - | - | Record with validated members |
| `Diagnostics/SchedulingRetryLog.cs` | 90 | 0 | - | - | - | Internal source-generated methods |
| `SchedulerOrchestrator.cs` | 90 | 30 | - | - | - | Keeps the manifest targets |
| `SchedulingOptions.cs` | 100 | 40 | - | - | - | Defaults, map, argument checks |
| `MessagingServiceCollectionExtensions.cs` | 95 | 60 | - | - | 70 | Keeps the manifest targets |
| ADO and Dapper `ScheduledMessageStore*.cs` | - | 10 ADO, 9 Dapper | - | - | 90 | Keeps the manifest targets |
| `ScheduledMessageStoreEF.cs` | - | 5 | - | - | 90 | New member guard tests |
| `ScheduledMessageStoreMongoDB.cs` | 92 | 10 | - | - | 95 | Keeps the manifest targets |
| `InstrumentedScheduledMessageStore.cs` | 76 | 71 | - | - | - | Keeps the manifest targets |
| `FakeScheduledMessageStore.cs` | 80 | 40 | 60 | - | - | Contract tests drive the members |
| `Health/SchedulingHealthCheck.cs` | 85 | 30 | - | - | - | Existing tests updated to the new call |

---

## Research

### Relevant Standards & Specifications

| Reference | Relevance |
|-----------|-----------|
| `AGENTS.md` sections 1, 3, 5 | Breaking changes allowed; errors never swallowed; providers |
| ADR-055 R4, D5 | One owner of immediate retries; no jitter on delayed retries |
| ADR-062 | Error categories |
| Polly retry, Hangfire `AutomaticRetry` (comparable products) | Named backoff types and per-job attempts |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `IScheduledMessageRetryPolicy`, `RetryDecision` | `src/Encina.Messaging/Scheduling/` | Decision contract |
| `SchedulerOrchestrator.MarkAsFailedAsync` | `src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs` | Single failure path |
| `DeadLetterSourceCapture` | `src/Encina.Messaging/DeadLetter/` | Capture before the dead letter is recorded |
| `SchedulerCycleScenarios` | `tests/Encina.IntegrationTests/Infrastructure/EntityFrameworkCore/Scheduling/` | End-to-end retry cycle |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` (`MessagingScheduling`, 11100-11199) | **11195-11196** | Used on main: 11100-11106, 11120-11125. Held by plans: 11107-11108 (#159), 11109-11118 (#151, #155, #156), 11126-11189 (#1222 family), 11190-11192 (#739), 11193-11194 (#749). 11197-11199 are for #158. Add the registry row in P12 and re-check open plans first |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Messaging production | 18 | 8 new, 1 removed |
| Provider production | 36 | Entities, stores, scripts |
| Observability and testing packages | 8 | Decorator, fakes, helper |
| Tests and test infrastructure | 55 | Integration on 10 providers |
| Documentation, manifests, PublicAPI, changelog | 35 | |

---

## Combined AI Agent Prompts

<details>
<summary><strong>All phases</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10, pre-1.0, no backward compatibility. Rules in AGENTS.md. Issue #157, plan docs/plans/scheduling-retry-strategies-implementation-plan-157.md. Confirm Dilemmas 1 to 5 before starting.
IMPLEMENTATION OVERVIEW: (P1) strategies; (P2-P9) DeadLetteredAtUtc and members on 10 providers; (P10-P13) interfaces and orchestrator (P12 closes #4876; #4858 merged first); (P14-P16) signature change, routing and removal of the old policy; (P17-P25) removal of old members; (P26) docs.
KEY PATTERNS: dead letter is persisted; saturating delays; per-type selection; EventIds 11195-11196; both SQL scripts; shared [Collection] fixtures; at most 15 files per pull request.
REFERENCE FILES: src/Encina.Messaging/Scheduling/, src/Encina.ADO.SqlServer/Scheduling/, src/Encina.EntityFrameworkCore/Scheduling/, src/Encina.MongoDB/Scheduling/
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | Strategies are in memory configuration; nothing is read from a store |
| 2 | OpenTelemetry | ✅ Include | Decision counter and dead-letter store span |
| 3 | Structured Logging | ✅ Include | EventIds 11195-11196 |
| 4 | Health Checks | ⏭️ Defer | #2138 reports dead-lettered messages; this plan only changes the call |
| 5 | Validation | ✅ Include | Strategy and options arguments checked at construction and registration |
| 6 | Resilience | ✅ Include | This is the delayed retry; no Polly (ADR-055) |
| 7 | Distributed Locks | ⏭️ Defer | #716 and #1251 |
| 8 | Transactions | ❌ N/A | Single-row writes, as today |
| 9 | Idempotency | ⏭️ Defer | More attempts need idempotent handlers; #735 |
| 10 | Multi-Tenancy | ⏭️ Defer | Per-tenant strategies are not asked for; #739 carries the tenant |
| 11 | Module Isolation | ⏭️ Defer | #747 |
| 12 | Audit Trail | ❌ N/A | Retry timing has no compliance effect; the dead letter is already recorded |

---

## Prerequisites & Dependencies

- #4876 (early dead letter) is closed by P2 to P12; the stand-alone alternative and the order are stated under "Delivery order". #4858 merges before P12.
- #1967 and #133 (R0a, R0b) change the same due queries: merge them first or compose. #1251 (row claiming) replaces the query; the dead-letter filter moves into the claim.
- #146 (reschedule) must also clear `DeadLetteredAtUtc` if it can revive a dead letter. #2138 (health check) benefits: the new query excludes dead letters. #159 (statistics) can count the column. #154 (rate limit) routes rejections through the same failure path.
- Family: #155 condition failures and #156 chained steps use the strategy of their own request type; #151 groups keep per-member outcomes. #158 builds on the persisted dead letter of this plan.

---

## Next Steps

1. The maintainer answers Dilemmas 1 to 5 when work starts.
2. Adversarial review of choices 2, 7, 8 and 9, then the `Verified` lines.
3. Link #4876 from #157.

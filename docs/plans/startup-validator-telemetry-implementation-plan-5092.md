# Implementation Plan: Startup Validator Telemetry and Health Entry

> **Issue**: [#5092](https://github.com/dlrivada/Encina/issues/5092)
> **Type**: Feature (observability and health of the startup requirements validator)
> **Related**: #2382 (the validator and its plan `docs/plans/startup-requirements-validator-implementation-plan-2382.md`, Design Choice 9), #2396 (processor liveness health), #2678 (instrument renames, ADR-054), #1787 (subscription by wildcard), ADR-050, ADR-054, ADR-018, SPEC-002 DEC-006
> **Complexity**: Low to medium (one counter, one span, one health entry, but three packages: each pull request touches one)
> **Estimated Scope**: ~450 lines of production code + ~2,000 lines of tests and documentation, in 5 pull requests of at most 15 files and 1,500 lines each

---

## Summary

### What exists today (read on 2026-12-11, main `149a32876`)

- The validator of #2382 is **not in `src`**: a search for `IEncinaModuleRequirements`, `EncinaStartupValidator` and `requirement_violations` over `src/**/*.cs` finds nothing. Its plan is on main; its pull requests S1 and S2 are a **prerequisite** of every phase below, and this plan is written against the types that plan names (`EncinaStartupValidator`, `StartupRequirementEvaluator`, `StartupViolation`, `StartupSeverity`, `EncinaStartupOptions`, `AddEncinaModuleRequirements<T>`).
- The 2382 plan names its log events 177-183 "of `EventIdRanges.Core` (100-199)". `EventIdRanges.Core` is now `(10000, 10099)` (`src/Encina/Diagnostics/EventIdRanges.cs:38`, moved by #4007 CM-1); ids 10000-10080 are used in `src` (`UngatedStreamGuard.cs` took 10077-10080), `docs/engineering/eventid-block-registry.md` still reserves "Core 10077-10083 | #2382", and the plan of #333 claims 10086-10089. This plan refers to the #2382 events by meaning (the warning event, the opt-out event), never by number; issue #5128 records the correction (checked again on `origin/main` on 2026-12-14).
- The `Meter` and `ActivitySource` of `StartupTelemetry` will be static, as in `ShardingActivitySource`, so every listener in the process sees every emission of every host (this drives the test design of Phase 2).
- Core has no `Meter` of its own for startup and no health abstraction. It has the sources `Encina` (`src/Encina/Diagnostics/EncinaDiagnostics.cs:10`) and `Encina.Sharding` (`src/Encina/Sharding/Diagnostics/ShardingActivitySource.cs`, an `internal static` class), and `DatabasePoolMetrics` on the meter `Encina` (`src/Encina/Diagnostics/DatabasePoolMetrics.cs:40`).
- `WithEncina()` (`src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs:166-214`) subscribes every tracing source **by name** (`AddSource("Encina.Sharding")` and the rest, lines 181-208; a few through constants such as `MigrationActivitySource.SourceName`) and only one meter, `AddMeter("Encina")` (line 213). A new source or a new meter named `Encina.Startup` is therefore invisible to an application that uses `WithEncina()` until it is added there (the wildcard subscription is #1787, not delivered).
- `IEncinaHealthCheck` (`src/Encina.Messaging/Health/IEncinaHealthCheck.cs`) lives in `Encina.Messaging` together with its own `HealthCheckResult` and `HealthStatus` (`src/Encina.Messaging/Health/HealthCheckResult.cs`) and the base class `EncinaHealthCheck` (adds the tag `encina`). about 50 classes in `src` derive from it or implement it (48 declarations by regex), and 129 files in `src` (115 of them `.cs`) mention `IEncinaHealthCheck` or the namespace `Encina.Messaging.Health` (`git grep -l`). Messaging registers its entries with `TryAddEnumerable(ServiceDescriptor.Scoped<IEncinaHealthCheck, DeadLetterHealthCheck>())` (`src/Encina.Messaging/MessagingServiceCollectionExtensions.cs:528`). `Encina.AspNetCore` references `Encina.Messaging` (`Encina.AspNetCore.csproj`), adapts every `IEncinaHealthCheck` into one ASP.NET Core registration named `encina` (`HealthCheckBuilderExtensions.AddEncinaHealthChecks`, which resolves `sp.GetServices<IEncinaHealthCheck>()`), and core already exposes `InternalsVisibleTo` to `Encina.AspNetCore` but not to `Encina.Messaging` or `Encina.OpenTelemetry` (`src/Encina/Encina.csproj`).
- Precedent for a core abstraction read by a Messaging health check: `IDatabaseHealthMonitor` (`src/Encina/Database/IDatabaseHealthMonitor.cs`), consumed by `DatabasePoolHealthCheck` (`src/Encina.Messaging/Health/DatabasePoolHealthCheck.cs:46`).

### What this plan delivers

The telemetry and the health entry that Design Choice 9 of the 2382 plan defers: the counter `encina.startup.requirement_violations` tagged by `module`, the span `encina.startup.validate`, and a health entry that reports `Degraded` while a warning or an explicit opt-out is active. An `Error` violation aborts the host, so only warnings and logged opt-outs are live outcomes; the signals make them visible without scraping logs. The validator publishes one immutable status snapshot (`IStartupValidationStatus`) that the health entry reads; the counter and the span are emitted from the same data.

- Affected packages: `Encina` (core: telemetry, status, validator wiring), `Encina.OpenTelemetry` (subscription), `Encina.AspNetCore` (the recommended home of the health entry, Design Choice 1; `Encina.Messaging` under the issue's first option), documentation under `docs/`. The issue also lists `Encina.Messaging`; Design Choice 1 is the maintainer's to answer.
- Provider category: none. No database, cache, transport, lock or validation provider code is touched (`AGENTS.md` section 5), so there is no provider matrix.
- Contract of the status (Design Choice 6, Trivial and dependent on Design Choice 1): the status is internal and the health entry in `Encina.AspNetCore` reads it through the existing `InternalsVisibleTo`; if the maintainer answers Design Choice 1 with A or B, the type becomes public with one `PublicAPI` line and nothing else changes, so it is not asked separately.
- Failure of the telemetry itself (Design Choice 8, Settled): a listener callback can throw out of `Counter.Add` or `StartActivity`; the plan catches every exception, logs it with `ForLogging()` and keeps the host starting, which needs one log event (slot 14700-14749, claimed unconditionally, Research).
- Questions for the maintainer: only the two Dilemmas, Design Choice 1 (where the entry lives) and Design Choice 4 (the `outcome` tag). Design Choice 2 and 8 are Settled; 3, 5, 6 and 7 are Trivial.
- Documentation: `docs/features/observability.md`, the page the issue's "Observability guide entry" assumes, does not exist (it belongs to #906, open at the 2026-12-11 review), so the instrument is documented in `src/Encina.OpenTelemetry/README.md` (exists) and the entry in `docs/guides/health-checks.md` (exists); the page of #906 gets the entry when it lands (Phase 5).
- Delivery: the issue spans three packages, so before any worker brief it is decomposed into the sub-issues T1, T2, O1, H1 and D1 of the phases below (`AGENTS.md` section 11: one package per pull request, at most 15 files and 1,500 lines).
- Not in this plan: the validator and its requirement rows (#2382, #2412), the renames of the existing 27 plain `"Encina"` meters (#2678), the wildcard subscription (#1787), processor liveness health (#2396).

---

## Design Choices

<details>
<summary><strong>1. Where the health entry lives (the issue's Dilemma D1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) An `IEncinaHealthCheck` registered by `Encina.Messaging`, reading the status object that core publishes (the issue's first option)** | No abstraction move; the smallest change; follows `DeadLetterHealthCheck` and its registration at `MessagingServiceCollectionExtensions.cs:528` | The entry exists only when an `AddEncina*Messaging` method ran, so a host that never registers messaging sees nothing even if it references the package |
| **B) Move `IEncinaHealthCheck`, `EncinaHealthCheck`, `HealthCheckResult` and `HealthStatus` to core so the validator registers its own entry (the issue's second option)** | Every host sees the entry whatever it references; one health abstraction for all of Encina | A namespace move touching about 50 implementing classes and 129 files in `src` (plus tests and docs), far over the 15-file limit, so it is its own sweep issue (`size-exception-approved` or a declared identical sweep); breaks every consumer namespace before 1.0 |
| **C) The same `IEncinaHealthCheck` class, registered by `Encina.AspNetCore` from `AddEncinaHealthChecks`, which already collects every `IEncinaHealthCheck` into the ASP.NET Core `encina` registration** | Every host that exposes ASP.NET Core health checks sees the entry, with or without messaging; no abstraction move; core already has `InternalsVisibleTo` for the package; one extra `TryAddEnumerable` | The entry is absent from a host that has no ASP.NET Core health endpoint (it has no endpoint to show it in either); the issue named `Encina.Messaging` as the package |

### Chosen Option: **C — Registered by `Encina.AspNetCore`** (recommended, pending the maintainer)

### Rationale

- A wins when the maintainer wants the entry next to the other messaging entries and accepts that it needs a messaging registration; B wins when every host, including one with no ASP.NET Core and no messaging package, must report it, and the maintainer accepts a sweep over about 50 classes before 1.0; C wins when the goal is "every host that can show a health report shows the entry" at the size of A.
- A health entry is only visible through a health endpoint, and the adapter that publishes `IEncinaHealthCheck` results lives in `Encina.AspNetCore`; C attaches the entry to the place that publishes it. If the maintainer chooses A, the same class moves to `src/Encina.Messaging/Health/` and its `TryAddEnumerable` to the registration method that Messaging calls; Phase 4 names both places.
- If the maintainer chooses B, the move is a separate sweep issue (an issue file would be opened then) and this plan's Phase 4 becomes a one-line registration in `AddEncinaModuleRequirements`.
- Dependent decision (Design Choice 6): with C the status stays internal (core already has `InternalsVisibleTo` for `Encina.AspNetCore`); with A the status must be public because core has none for `Encina.Messaging` (adding one csproj line would also work); with B it moves with the health abstraction. The answer to this question settles it.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. When the counter is recorded and the span is created</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) In `StartingAsync`, right after the evaluation, inside the validator's own work** | The span covers the real evaluation; the simplest code | Fails the issue's criterion when the OpenTelemetry hosting integration (`OpenTelemetry.Extensions.Hosting`, referenced by `Encina.OpenTelemetry.csproj`) builds its providers in a hosted service's `StartAsync`, which runs after every `StartingAsync`: no listener exists yet, `StartActivity` returns `null` and the counter increments are not recorded (the Phase 2 host test proves it, not an assumption) |
| **B) Evaluate and publish the status in `StartingAsync`, then record the counter and create the span in `StartedAsync` (every `StartAsync` has run), with the span's start and end times set from the recorded times** | Listeners exist when the signal is emitted; the span keeps the real duration; nothing else changes | The signal is emitted slightly later; a host that dies in another service's `StartAsync` never emits it (an `Error` violation never emits either: the host aborted) |
| **C) An `ObservableCounter<long>` per module that reads the status, plus the span from B** | The metric is correct whenever the SDK subscribes | Not the `Counter<long>` the issue names; an observable instrument reports a running total, not an event count |

### Chosen Option: **B — Publish at `StartingAsync`, emit at `StartedAsync`**

### Rationale

- B is the only option that meets both the issue's acceptance criterion ("the counter and the span appear when a warning or an opt-out is active") and its named instrument (`Counter<long>`): A loses the signal when no listener exists yet, and C changes the instrument kind. Whether A would also work is an empirical question that the Phase 2 host test (a provider built in a later `StartAsync`) answers, not a preference of the maintainer.
- The status snapshot is published in `StartingAsync`, before any `StartAsync`, so the health entry is accurate even if the signals are emitted later.
- Times come from the injected `TimeProvider` (`AGENTS.md` section 3): the validator records `startedAtUtc` and `completedAtUtc`, and the span is started with `ActivitySource.StartActivity(name, kind, parentContext, tags, links, startTime)` and closed with `SetEndTime`.

**Class:** Settled
**Settled by:** the acceptance criterion of #5092 ("The counter and the span appear when a warning or an opt-out is active") with the instrument the issue names (`Counter<long>`, issue "Proposed Solution"); the host test of Phase 2 is the evidence

</details>

<details>
<summary><strong>3. Names, owner and subscription of the meter and the source</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) An `internal static` class `StartupTelemetry` in core holds the `ActivitySource` and the `Meter`, both named `Encina.Startup`; `WithEncina()` subscribes both by literal name, as it does for `Encina.Sharding`** | One owner; the names are constants in one place; toggleable by name; same shape as `ShardingActivitySource` | Two new literals in `WithEncina()` until #1787 lands |
| **B) Reuse the core source and meter named `Encina`** | No subscription change (both already subscribed) | The startup signals cannot be switched on or off apart from dispatch, and the issue and #2382 name `Encina.Startup` |

### Chosen Option: **A — `Encina.Startup` for both, subscribed explicitly**

### Rationale

- The issue fixes the names; the pattern (a feature-named source inside the core package, an explicit `AddSource` literal in `WithEncina()`) is `Encina.Sharding`.
- The meter subscription is the part that is easy to forget: `WithEncina()` has one `AddMeter` call today, so Phase 3 adds `AddMeter("Encina.Startup")` and `AddSource("Encina.Startup")` and a test proves a real provider receives the instrument.
- #2678 renames the existing plain `"Encina"` meters; this meter is born with its final name and is not part of that rename.
- Honest note: ADR-054 D3 says "one per package", and a third name inside the package `Encina` (beside `Encina` and `Encina.Sharding`) exceeds it; the precedent `Encina.Sharding` predates the ADR. #2678 should account for the name `Encina.Startup` when it lists core's meters.

**Class:** Trivial
**Settled by:** the issue text (Alternatives Considered item 2: both named `Encina.Startup`), the #2382 plan Design Choice 9 (line 223: `Meter` `Encina.Startup`), and the precedent `src/Encina/Sharding/Diagnostics/ShardingActivitySource.cs` (a feature-named source in core, subscribed as a literal at `src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs:182`); ADR-054 D3 gives the `Encina.*` naming but not this exception to "one per package"

</details>

<details>
<summary><strong>4. Which tags and attributes the signals carry</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The issue's shape: counter tag `module`; span attributes `module` and `violations`** | Exactly the issue; smallest tag set | A warning and an opt-out are the same series, so a dashboard cannot alert on a production opt-out apart from a warning |
| **B) A plus a bounded counter tag `outcome` (`warning` or `opted_out`) and the span counts `warnings` and `opt_outs`** | The two cases a security reviewer treats differently are separable; still bounded (module is a code constant, `outcome` has two values) | One more tag than the issue lists |

### Chosen Option: **B — `module` plus `outcome`** (recommended, pending the maintainer)

### Rationale

- B wins when someone must alert on "an opt-out is active in production" separately from "a warning is active" (SPEC-002 DEC-006 makes the opt-out the one explicit exception); A wins when the health entry is the only alerting channel and the maintainer wants the issue's tag set unchanged. The tag keys live in one constants class (ADR-054 D3), so dropping `outcome` later is a one-line change.
- On the span, `module` is a string array of the distinct modules that reported something (a run covers every module; the attribute is omitted when empty) and `violations` is the number of warnings plus the number of opt-outs of the run (an opt-out is a requirement violation that the application waived explicitly, so the counter name stays accurate; the issue fixes the name); the counter adds `1` per warning or opt-out with its module. An `Error` violation never reaches the signals because the host aborts. Tests assert this definition.
- `module` is the row name of ADR-050 chosen by code (register row R3), so the tag is bounded; `outcome` has two values. No tenant context exists at startup (register row R2).

**Class:** Dilemma

</details>

<details>
<summary><strong>5. How the opt-outs reach the telemetry and the status</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A new `StartupSeverity` value (`OptedOut`) so an opt-out travels as a `StartupViolation` in the same list** | One list everywhere | The public enum and the exception's `Violations` list would carry an item that is never a violation; the validator must filter it before throwing |
| **B) The internal evaluator returns an internal record `StartupEvaluation(IReadOnlyList<StartupViolation> Violations, IReadOnlyList<StartupOptOut> OptOuts)`; `StartupOptOut(Module, Id, Adr)` is internal too** | No public change; the opt-out stays out of the exception; the validator, telemetry and status read one result | Changes the return type of an `internal static` method that #2382 S1 introduces |

### Chosen Option: **B — An internal `StartupEvaluation` result**

### Rationale

- The #2382 plan does not define how the opt-out is carried: it says the evaluator "returns every violation" (line 292) and logs the opt-out "one per implementation" (line 323) with no mechanism, so T1 defines it. To count and report the opt-out as data the evaluator must return it. B keeps the public contract of #2382 unchanged and keeps an item that is never a violation out of the exception's `Violations` list (the plan names that property at line 322); A would add a public enum value that must be filtered before the throw and has no scenario in which it is better.
- If #2382 S1 has not merged when T1 starts, the shape is folded into S1 (a coordination note for the orchestrator, no code conflict); if it has, T1 edits the evaluator, its unit tests and the property test of S1 (`tests/Encina.PropertyTests/Startup/StartupEvaluatorProperties.cs`, #2382 plan line 277), which read the old return type. Other callers in #2382's S2 and M1-M3 tests are not on main; T1 re-checks them with `git grep` when #2382 lands.

**Class:** Trivial
**Settled by:** #2382 plan lines 292, 322 and 323 (the evaluator returns violations; the exception lists violations; the opt-out has no carrier) and `AGENTS.md` section 1 (clean architecture, no public surface without a purpose)

</details>

<details>
<summary><strong>6. The contract the health entry reads</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A public read-only interface `IStartupValidationStatus` plus an internal singleton `StartupValidationStatus`** | Any package or application can read the outcome; same shape as `IDatabaseHealthMonitor` | One public interface to document and track in `PublicAPI.Unshipped.txt`, with no consumer today beyond the health entry |
| **B) An `internal` interface and class, read through the existing `InternalsVisibleTo` of `Encina.AspNetCore`** | No public surface; no `PublicAPI` line; serves the only consumer (the recommended health entry) | An application cannot inspect the status; with Design Choice 1 answered A the type must become public (or core needs an `InternalsVisibleTo` line for `Encina.Messaging`) |

### Chosen Option: **B — Internal status for the recommended health entry**

### Rationale

- "Every line serves a current purpose" (`AGENTS.md` section 3): the only consumer is the health entry, and under the recommended answer to Design Choice 1 it lives in a package that core already trusts. A public type needs a consumer that does not exist yet.
- The decision follows from Design Choice 1 and is not asked separately: an answer of A or B there turns `internal` into `public` (one `PublicAPI.Unshipped.txt` line, no other change).
- Members: `bool HasCompleted`, `DateTimeOffset? CompletedAtUtc`, `int WarningCount`, `int OptOutCount` and `IReadOnlyCollection<string> Modules` (distinct, sorted, code constants). `StartupOptOut` is internal (Design Choice 5). The snapshot is immutable: it is created once and swapped with one `Volatile.Write`. Precedent for the shape: `src/Encina/Database/IDatabaseHealthMonitor.cs` read by `src/Encina.Messaging/Health/DatabasePoolHealthCheck.cs:46`.

**Class:** Trivial
**Settled by:** `AGENTS.md` section 3 ("Every line serves a current purpose") and `src/Encina/Encina.csproj` (`InternalsVisibleTo` for `Encina.AspNetCore`, none for `Encina.Messaging`)

</details>

<details>
<summary><strong>7. How the health entry maps the status</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Healthy` with no active warning or opt-out; `Degraded` while any is active; never `Unhealthy`** | Matches the issue ("Degraded while any warning or opt-out is active"); an `Error` already aborted the host, so `Unhealthy` would never be seen; follows the dead-letter check | None beyond the default of register row R7 |
| **B) `Unhealthy` for an opt-out in production** | Louder | Takes an instance out of rotation for a deliberate, logged exception; SPEC-002 DEC-006 allows the opt-out |

### Chosen Option: **A — Healthy, Degraded, never Unhealthy**

### Rationale

- The entry is named `startup-requirements` (`DefaultName` const), and its `Data` holds only the counts, the module names (code constants) and `completedAtUtc`. It never carries a violation description, a fix text or a resolved value (`AGENTS.md` section 3: nothing but codes reaches a health-check result).
- Visibility: `AddEncinaHealthChecks` registers one composite ASP.NET Core check `encina` (tags `encina`, `ready`) and puts every `IEncinaHealthCheck` result in its `data` (`CompositeEncinaHealthCheck.cs:55-60`), taking the worst status (lines 63-66). The entry's own name and tags are therefore not visible to ASP.NET Core, and an active warning makes the whole `encina` check `Degraded` until restart; `Degraded` maps to HTTP 200 by default, so no instance leaves rotation.

**Class:** Trivial
**Settled by:** `src/Encina.Messaging/Health/DeadLetterHealthCheck.cs:105` (`Degraded` for a non-fatal condition), `AGENTS.md` section 3 (`EncinaError.Message` never reaches health-check results) and the issue text ("reports `Degraded` while any warning or opt-out is active")
**Verified:** adversarial-reviewer 2026-12-11 (confirmed again by the PR review of 2026-12-14)

</details>

<details>
<summary><strong>8. What happens when emitting the telemetry fails</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Emit inside a `try`; catch every exception (cancellation included: `Record` is synchronous and has no token, so no host cancellation can reach it), log it once with one `[LoggerMessage]` (the exception through `ForLogging()`: type and stack trace, never the message) and let the host keep starting** | A faulty listener (a callback of `MeterListener` or `ActivityListener` can throw out of `Counter.Add` or `StartActivity`, including an `OperationCanceledException`; the runtime is not known to catch it, to be shown by the Phase 2 test) cannot abort startup; the failure is visible; the validator's own outcome (status, abort on error) is unchanged | One new log event and an EventId range to register (Research) |
| **B) No `catch`** | No log event; smallest code | A throwing listener escapes `StartedAsync` and stops the host: an unhandled exception in a hosted service's start path decides whether the application runs, and it is not logged by type; the planned faulty-listener test would fail |

### Chosen Option: **A — Catch everything, log by `ForLogging()`, keep starting**

### Rationale

- Only A complies: observability must not decide whether the application starts, and the failure is neither swallowed (it is logged) nor reported as success. B is ruled out by the same principle that `AGENTS.md` section 3 applies to background code ("never let an exception escape"; errors are never swallowed, they are handled visibly).
- Cancellation: `StartedAsync` calls `cancellationToken.ThrowIfCancellationRequested()` **before** `Record`, outside the `try`, so a real host cancellation still propagates; inside `Record` nothing is excluded.
- The event is one id of a registered range (Research: slot 14700-14749, id 14700, claimed unconditionally), `Level = Warning`, parameter: the `Exception`, rendered through `ForLogging()` only. Argument checks run before the `try` (a null evaluation or logger is a programming error and is not caught).

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 ("Background loops and timers never let an exception escape"; "Errors are NEVER swallowed in background infrastructure"; "An exception passed to a logger goes through `ForLogging()`") and ADR-054 settled point 2 (exception type, never the message); the faulty-listener test of Phase 2 is the evidence

</details>

### Register of defaults and semantics

| Id | Choice | Class | Basis |
|----|--------|-------|-------|
| R1 | The counter is named `encina.startup.requirement_violations`, with no `_total` suffix; its unit `{violation}` is metadata, not part of the name | Settled | ADR-054 settled point 4 (`docs/architecture/adr/054-observability-conventions-and-trace-propagation.md:22`); Verified: adversarial-reviewer 2026-12-11 |
| R2 | No tenant tag or attribute is emitted: the validator runs before any tenant exists and multi-tenancy is not consulted | Settled | ADR-054 D4 (tenant tag only when multi-tenancy is on) and the 2382 plan register row C5; Verified: adversarial-reviewer 2026-12-11 |
| R3 | The `module` value is a string constant chosen in code by the requirements class (the ADR-050 row name), never request or user input | Trivial | the 2382 plan register row C7 (the `Module` string is the name of the ADR-050 row); Verified: adversarial-reviewer 2026-12-11 |
| R4 | The only new `[LoggerMessage]` is the listener-failure event of Design Choice 8; nothing else is logged, because the warning and the opt-out are already logged by #2382 | Trivial | the issue's matrix row 3 ("already delivered by #2382") and Design Choice 8 |
| R5 | The status and `TimeProvider` are registered (`TryAddSingleton`) by every method that registers the validator, through one private helper (the #2382 plan, line 324, is ambiguous about whether `AddEncinaStartupValidation` or `AddEncinaModuleRequirements<T>` adds it), so a host that registers the validator always has a status; a DI test with `ValidateOnBuild` and `ValidateScopes` covers each method alone | Settled | `AGENTS.md` section 3 "Registration completeness"; Verified: adversarial-reviewer 2026-12-11 |
| R6 | The span `encina.startup.validate` is emitted on **every** validation run that reaches `StartedAsync`, with `violations` = 0 when clean; the counter changes only when there is a warning or an opt-out to count. This follows the issue's span table ("one span per validation run") and lets an operator see that validation ran | Trivial | the issue's "Observability Details" span table |
| R7 | With no status registered, or one not yet published, the entry reports `Healthy` ("not configured"); a "not completed" state is practically unreachable because the validator publishes in `StartingAsync`, before any endpoint can serve | Trivial | informational check, not a gate (`AGENTS.md` section 3 fail-closed applies to gates); `src/Encina.Messaging/Health/TierTransitionHealthCheck.cs:71` (`Healthy` when nothing is registered) |

---

## Implementation Phases

### Phase 1: Status, Evaluation Result and Validator Wiring (pull request T1, `Encina`)

> **Goal**: The validator publishes one immutable status snapshot, and the evaluator returns the opt-outs as data. Prerequisite: #2382 S1 and S2 merged (or this phase folded into them, Design Choice 5).

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** in `src/Encina/Startup/`: `IStartupValidationStatus.cs` (`internal interface`, Design Choice 6; `bool HasCompleted`, `DateTimeOffset? CompletedAtUtc`, `int WarningCount`, `int OptOutCount`, `IReadOnlyCollection<string> Modules`); `StartupValidationStatus.cs` (`internal sealed class : IStartupValidationStatus`; `Publish(StartupEvaluation evaluation, DateTimeOffset completedAtUtc)` swaps an immutable snapshot with `Volatile.Write`; reads use `Volatile.Read`; before `Publish`, `HasCompleted` is `false` and the counts are `0`); `StartupEvaluation.cs` (`internal sealed record StartupEvaluation(IReadOnlyList<StartupViolation> Violations, IReadOnlyList<StartupOptOut> OptOuts)` and `internal sealed record StartupOptOut(string Module, string Id, string Adr)`).
2. **Modify** `StartupRequirementEvaluator.Evaluate` to return `StartupEvaluation` (the 2382 plan does not define the evaluator's return type or how the opt-out reaches the log: the evaluator "returns every violation" at line 292 and the opt-out event is "one per implementation" at line 323, so this contract is defined here; the opt-out allowed by `AllowTestOnlyImplementations` becomes a `StartupOptOut` instead of a log-only fact) and `EncinaStartupValidator` to: take `TimeProvider` and the internal `StartupValidationStatus` (the constructor of #2382 S2 gains two parameters; its guard test gains the two null cases), record `startedAtUtc` at the start of `StartingAsync`, publish the status after the evaluation and before throwing, keep logging the opt-out and the warning as #2382 does, and keep one field with the evaluation and the two times for T2. CRAP (`AGENTS.md` section 9): each changed method stays at complexity 5 or less and is covered by the tests below; the worker runs the local crap-gate table before the pull request.
3. **Modify** `EncinaStartupServiceCollectionExtensions`: a private helper adds `services.TryAddSingleton<StartupValidationStatus>()`, `services.TryAddSingleton<IStartupValidationStatus>(sp => sp.GetRequiredService<StartupValidationStatus>())` and `TryAddSingleton(TimeProvider.System)`, and **every** method that registers the validator (`AddEncinaModuleRequirements<T>` and, if the validator is registered there too, `AddEncinaStartupValidation`) calls it (idempotent, the application's own registration wins; register row R5).
4. **Modify** `.github/coverage-manifest/Encina.json` (targets in Research) through `mechanical-fixer`. No `PublicAPI` line: the status is internal (Design Choice 6).
5. Tests: new `tests/Encina.UnitTests/Startup/StartupValidationStatusTests.cs` (before and after `Publish`, immutable snapshot, modules distinct and sorted), `tests/Encina.GuardTests/Startup/StartupValidationStatusGuardTests.cs` (null evaluation); edited `StartupRequirementEvaluatorTests.cs` (the opt-out is returned, not only logged), `tests/Encina.PropertyTests/Startup/StartupEvaluatorProperties.cs` (created by #2382 S1; it reads the old return type), `EncinaStartupValidatorTests.cs` (a real `HostBuilder` resolves the status and sees the counts after `StartAsync`; the status is published even when an error aborts; one DI test per registration method alone, each built with `ValidateOnBuild` and `ValidateScopes`), `EncinaStartupRegistrationGuardTests.cs` (null `TimeProvider`, null status). No contract test: the status is internal and not a public contract.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT:
Encina (.NET 10, C# 14, pre-1.0). Issue #5092, plan docs/plans/startup-validator-telemetry-implementation-plan-5092.md,
phase 1. #2382 S1 and S2 are merged: src/Encina/Startup/ has IEncinaModuleRequirements, StartupRequirementEvaluator,
EncinaStartupValidator (IHostedLifecycleService) and AddEncinaModuleRequirements<T>().

TASK:
1. Create IStartupValidationStatus (internal), StartupValidationStatus (internal sealed), StartupEvaluation and StartupOptOut
   (internal records) under src/Encina/Startup/ with XML docs.
2. Make the evaluator return StartupEvaluation (violations plus the opt-outs it allowed) and make the validator publish the
   status after evaluating and before throwing; inject TimeProvider and the status; keep the existing logs.
3. Register the status and TimeProvider with TryAddSingleton from a helper that every method registering the validator calls.
4. The coverage manifest through mechanical-fixer. Unit and guard tests that run the real classes; edit the property test.

KEY RULES:
- Time only from TimeProvider. Nothing but module names, ids and counts leaves the status. No EncinaError message anywhere.
- The snapshot is immutable; publish with Volatile.Write. No exception from a read.
- Edit source with the Edit/Write tools only. One package per pull request, at most 15 files.

REFERENCE FILES:
- src/Encina/Startup/EncinaStartupValidator.cs, StartupRequirementEvaluator.cs (from #2382)
- src/Encina/Database/IDatabaseHealthMonitor.cs
- docs/plans/startup-requirements-validator-implementation-plan-2382.md
```

</details>

---

### Phase 2: Telemetry — the Counter and the Span (pull request T2, `Encina`)

> **Goal**: When a warning or an opt-out is active, the counter reaches a listener, and every validation run emits its span (Design Choices 2, 3, 4 and 8, register row R6).

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina/Startup/StartupTelemetry.cs` (`internal static class`): `SourceName` and `MeterName` constants `"Encina.Startup"`, `ViolationsCounterName` `"encina.startup.requirement_violations"`, `SpanName` `"encina.startup.validate"`, the tag keys `module`, `outcome`, `violations`, `warnings`, `opt_outs` in one place, `ActivitySource Source = new(SourceName, "1.0")`, `Meter Meter = new(MeterName, "1.0")`, `Counter<long> Violations = Meter.CreateCounter<long>(ViolationsCounterName, unit: "{violation}", description: "...")`, and `static void Record(StartupEvaluation evaluation, DateTimeOffset startedAtUtc, DateTimeOffset completedAtUtc)` that: adds `1` to the counter per warning (`module`, `outcome=warning`) and per opt-out (`module`, `outcome=opted_out`); when `Source.HasListeners()`, starts the span on every run (register row R6) with `StartActivity(SpanName, ActivityKind.Internal, default(ActivityContext), tags, null, startedAtUtc)`, sets `violations` (total, 0 when clean), `warnings`, `opt_outs` and the distinct `module` array (omitted when empty), calls `SetEndTime(completedAtUtc.UtcDateTime)` and disposes it. The method takes the `ILogger`; `ArgumentNullException.ThrowIfNull` for the evaluation and the logger runs **before** the `try` (a programming error is not caught), then the whole emission sits in one `try` whose `catch (Exception ex)` has no filter and logs event 14700 with the exception passed through `ForLogging()` (type and stack trace, never the message) and returns (Design Choice 8; `RedactedException.ForLogging`, `src/Encina/Diagnostics/RedactedException.cs`). `StartedAsync` calls `cancellationToken.ThrowIfCancellationRequested()` before `Record`, so a real host cancellation still propagates. `violations` = warnings + opt-outs (Design Choice 4). No tenant tag, no exception text. Note: `Activity.Stop` replaces the end time with the clock when the duration is zero, so a span whose start equals its end gets a real duration; the tests advance the fake clock by a non-zero amount between the two recorded times.
2. **Create** `src/Encina/Startup/StartupTelemetryLog.cs` (`[LoggerMessage]`, `internal static partial class`; one event, 14700, `Warning`, parameter: the `Exception`, which the call site passes through `ForLogging()`; XML text "Event IDs: 14700-14749 (see EventIdRanges.StartupTelemetry)"); **modify** `src/Encina/Diagnostics/EventIdRanges.cs` (field `StartupTelemetry = (14700, 14749)`), `src/Encina/PublicAPI.Unshipped.txt` (the new field) and `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs` (add `nameof(EventIdRanges.StartupTelemetry)` to the `["Encina"]` entry of `AssemblyRanges`, line 41); the row in the block registry `docs/engineering/eventid-block-registry.md` goes through `docs-writer`. Run the architecture tests and `EventIdRegistryAgreementTests`.
3. **Modify** `EncinaStartupValidator.StartedAsync` to call `StartupTelemetry.Record` with the evaluation, the times kept by T1 and its `ILogger` (an aborted host never reaches `StartedAsync`).
4. **Modify** `.github/coverage-manifest/Encina.json` (targets in Research) and add `changelog.d/5092-startup-telemetry.added.md` through `mechanical-fixer`.
5. Tests, with a deterministic design for static instruments (every listener in the process sees every emission): each test uses a **unique module name** (a fresh `Guid` in the name) and its listeners **filter on that module** (tag `module` of the measurement; the `module` array of the span), so a concurrent test cannot satisfy or break an assertion; the one test that installs a throwing listener runs in a `[Collection("StartupTelemetry")]` serialized collection and its listener throws only for its own module. New `tests/Encina.UnitTests/Startup/StartupTelemetryTests.cs` (a `MeterListener` and an `ActivityListener`, no package needed: one warning gives one measurement with `module` and `outcome=warning`; an opt-out gives `outcome=opted_out`; a clean run gives no measurement and one span with `violations` 0; the span carries `module` and the recorded start and end times; the counter name has no `_total`; no tenant key is present; a throwing listener for the test's module does not stop `StartedAsync` and logs 14700 with the exception type and no message, and so does a listener that throws `OperationCanceledException`; this is the evidence for Design Choice 8, and if the runtime turns out to catch listener exceptions the tests are kept as the guard of the `catch`; a cancelled `StartedAsync` token still throws); `tests/Encina.GuardTests/Startup/StartupTelemetryGuardTests.cs` (null evaluation, null logger); edited `EncinaStartupValidatorTests.cs` (a real `HostBuilder` with listeners registered before `StartAsync`: the signals are seen after `StartedAsync`; with a hosted service whose `StartAsync` builds a provider late, the signal is still seen, which is the evidence for Design Choice 2). The justification files of the non-database test types go to D1 (Phase 5), so T2 keeps a margin below 15 files.
6. CRAP (`AGENTS.md` section 9): `Record` is split into `RecordCounter` and `RecordSpan` plus the guarded caller, each with complexity at most 5, and the worker runs the local crap-gate table before the pull request.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT:
Issue #5092 plan docs/plans/startup-validator-telemetry-implementation-plan-5092.md, phase 2. Phase 1 merged: the validator
publishes IStartupValidationStatus and keeps the StartupEvaluation and the two times for StartedAsync.

TASK:
1. Create StartupTelemetry (internal static) in src/Encina/Startup/: ActivitySource and Meter both named "Encina.Startup",
   Counter<long> "encina.startup.requirement_violations" (unit "{violation}", tags module and outcome), span
   "encina.startup.validate" with violations, warnings, opt_outs and a module array.
2. Call it from EncinaStartupValidator.StartedAsync, not from StartingAsync (the providers of the OpenTelemetry hosting
   integration are believed to exist only after StartAsync; the host test proves it). Call cancellationToken.
   ThrowIfCancellationRequested() before Record. In Record: ThrowIfNull for the arguments BEFORE the try; then one try with
   an unfiltered catch (Exception ex) that logs event 14700 (StartupTelemetryLog, range StartupTelemetry 14700-14749
   registered in EventIdRanges.cs and in the AssemblyRanges map) with ex.ForLogging(), never the message.
3. Tests with a MeterListener and an ActivityListener and a real HostBuilder; unique module name per test and listeners that
   filter on it; the throwing-listener tests (a generic exception and an OperationCanceledException) in a serialized
   [Collection]; advance the fake clock between the recorded times; a test where a provider is built in a later
   StartAsync. Manifest and changelog through mechanical-fixer; the registry row through docs-writer.

KEY RULES:
- No _total suffix, no tenant tag, no exception text or error message in a tag. Tag keys in one constants block.
- Guard StartActivity and the span work behind HasListeners(). Time from the recorded TimeProvider values.
- Never log an exception message; the span is emitted on every run, the counter only per warning or opt-out; the emission is wrapped in one try with a logged catch (event 14700).

REFERENCE FILES:
- src/Encina/Sharding/Diagnostics/ShardingActivitySource.cs, src/Encina/Diagnostics/DatabasePoolMetrics.cs
- docs/architecture/adr/054-observability-conventions-and-trace-propagation.md
```

</details>

---

### Phase 3: Subscription in `WithEncina()` (pull request O1, `Encina.OpenTelemetry`)

> **Goal**: An application that calls `WithEncina()` receives the new source and meter.

<details>
<summary><strong>Tasks</strong></summary>

1. **Modify** `src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs`: in `WithEncina`, add `tracing.AddSource("Encina.Startup")` next to the other core sources (after line 182) and `metrics.AddMeter("Encina.Startup")` next to `AddMeter("Encina")` (line 213). `WithEncina` has no remarks list of sources, so there is nothing else to update.
2. Tests: new `tests/Encina.UnitTests/OpenTelemetry/WithEncinaStartupTelemetryTests.cs` (builds a provider through `WithEncina()` with a small capturing processor and a capturing metric reader defined in the test, since no in-memory exporter package is referenced; emits through the real `StartupTelemetry` with a unique module name and filters on it (static instruments are shared by every test in the process), and asserts both arrive; asserts that without the two calls nothing arrives, which fails with the change reverted); edited `ServiceCollectionExtensionsTests.cs` if it lists the sources. No manifest change: the file keeps its existing targets (the ratchet never lowers them). The changelog fragment of T2 covers it.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT:
Issue #5092 plan docs/plans/startup-validator-telemetry-implementation-plan-5092.md, phase 3. Phase 2 merged:
StartupTelemetry exists in core with the source and the meter "Encina.Startup".

TASK:
1. In Encina.OpenTelemetry WithEncina() add AddSource("Encina.Startup") and AddMeter("Encina.Startup").
2. A unit test builds the provider through WithEncina(), emits through StartupTelemetry (visible to Encina.UnitTests) and
   asserts the activity and the measurement arrive.

KEY RULES:
- Literal names, as for Encina.Sharding; do not add a wildcard (that is #1787).
- Source edits with Edit/Write only; no new package reference.

REFERENCE FILES:
- src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs (lines 166-214)
- src/Encina/Startup/StartupTelemetry.cs
```

</details>

---

### Phase 4: The Health Entry (pull request H1, `Encina.AspNetCore`; `Encina.Messaging` if Design Choice 1 option A)

> **Goal**: `AddEncinaHealthChecks()` reports `Degraded` while a warning or an opt-out is active (Design Choices 1, 6 and 7).

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.AspNetCore/Health/StartupValidationHealthCheck.cs` (`public sealed class StartupValidationHealthCheck : EncinaHealthCheck`; `public const string DefaultName = "startup-requirements"`; `private static readonly string[] DefaultTags = ["startup"]`; constructor `(IServiceProvider services) : base(DefaultName, DefaultTags)` (the base class takes `(name, tags)` and adds the tag `encina`); it overrides `CheckHealthCoreAsync` (the protected abstract method; `CheckHealthAsync` is final in `EncinaHealthCheck.cs:75`) and reads `IStartupValidationStatus` with `GetService` at check time: `Healthy("not configured")` when no status is registered or it has not completed (register row R7), `Degraded` with the counts when `WarningCount + OptOutCount > 0`, else `Healthy`; `Data` has `warnings`, `optOuts`, `modules` (comma-joined, code constants) and `completedAtUtc`). The class needs no scope: the status is a singleton, so it is registered `Singleton`, not `Scoped` like the entries that read stores. Its name and tags are not visible to ASP.NET Core (Design Choice 7); the entry appears in the `data` of the `encina` check.
2. **Modify** `HealthCheckBuilderExtensions.AddEncinaHealthChecks` to add `builder.Services.TryAddEnumerable(ServiceDescriptor.Singleton<IEncinaHealthCheck, StartupValidationHealthCheck>())` before the registration of the composite check (idempotent, any order).
3. **Modify** `src/Encina.AspNetCore/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.AspNetCore.json` and add `changelog.d/5092-startup-health-entry.added.md` through `mechanical-fixer`. If Design Choice 1 is answered A, the class and its registration move to `src/Encina.Messaging/Health/` and `MessagingServiceCollectionExtensions.cs`, with the Messaging PublicAPI and manifest; if B, this phase is replaced by the sweep issue plus one registration line.
4. Tests: new `tests/Encina.UnitTests/AspNetCore/Health/StartupValidationHealthCheckTests.cs` (no status or an unpublished status gives Healthy, a published status with a warning or an opt-out gives Degraded with the counts, none gives Healthy, the result carries no violation text, a real `ServiceCollection` built with `ValidateOnBuild` and `ValidateScopes` resolves the entry through `AddEncinaHealthChecks`, calling it twice registers one entry); `tests/Encina.GuardTests/AspNetCore/Health/StartupValidationHealthCheckGuardTests.cs` (null `IServiceProvider` only: the null-builder test of `AddEncinaHealthChecks` already exists at `tests/Encina.GuardTests/AspNetCore/AspNetCoreGuardTests.cs:22`); `tests/Encina.ContractTests/AspNetCore/Health/StartupValidationHealthCheckContractTests.cs` (the entry keeps the `IEncinaHealthCheck` contract: non-empty name, tags contain `encina` and `startup`, never throws; it publishes a warning to the real internal status, which `Encina.ContractTests` can reach through the core `InternalsVisibleTo`, so the `Degraded` branch is counted). `tests/Encina.ContractTests/Encina.ContractTests.csproj` has no reference to `Encina.AspNetCore` and no `Microsoft.AspNetCore.App` framework reference (GuardTests has both), so H1 also edits that `.csproj` to add them. CRAP: `CheckHealthCoreAsync` has complexity at most 4, covered by the unit tests; the worker runs the local crap-gate table.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT:
Issue #5092 plan docs/plans/startup-validator-telemetry-implementation-plan-5092.md, phase 4. Phase 1 merged:
IStartupValidationStatus is internal in core (visible to Encina.AspNetCore and the test projects) and is registered with the
validator.

TASK:
1. Create StartupValidationHealthCheck : EncinaHealthCheck in src/Encina.AspNetCore/Health/ with DefaultName
   "startup-requirements", Tags ["startup"], reading IStartupValidationStatus; Degraded while a warning or an opt-out is
   active, never Unhealthy.
2. Register it with TryAddEnumerable (Singleton) from AddEncinaHealthChecks; idempotent.
3. Unit, guard and contract tests that run the real class, plus a DI test with ValidateOnBuild and ValidateScopes.
   PublicAPI, manifest and changelog through mechanical-fixer.

KEY RULES:
- The result carries counts, module names and a timestamp only: never a violation description, fix text or error message.
- Resolve the status with GetService (absent means "not configured", Healthy). No synchronous database call: none is made.

REFERENCE FILES:
- src/Encina.Messaging/Health/DeadLetterHealthCheck.cs, EncinaHealthCheck.cs
- src/Encina.AspNetCore/Health/HealthCheckBuilderExtensions.cs
- src/Encina.Messaging/MessagingServiceCollectionExtensions.cs (line 528)
```

</details>

---

### Phase 5: Documentation and Finalization (pull request D1)

> **Goal**: The observability and health pages list the instrument, the span and the entry.

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.OpenTelemetry/README.md` through `docs-writer` (the "What Gets Instrumented?" sections "Tracing" and "Metrics"): the instrument `encina.startup.requirement_violations` (unit, tags `module` and `outcome`, bounded), the span `encina.startup.validate` and its attributes, the source and meter `Encina.Startup`, that `WithEncina()` subscribes both, and that nothing is emitted when the host aborts on an error. The issue's "Observability guide entry" assumes `docs/features/observability.md`, which does not exist on main: it is the page of #906 (open when this plan was reviewed, 2026-12-11). When #906 lands, D1 adds the same entry there; until then the README is the page that exists, and this dependency is stated in the pull request.
2. `docs/guides/health-checks.md` through `docs-writer`: the entry `startup-requirements`, its statuses and that `Degraded` does not remove an instance from rotation.
3. The justification files of the non-database test types, created here so T2 keeps a margin: `tests/Encina.IntegrationTests/Startup/StartupTelemetry.md`, `tests/Encina.LoadTests/Startup/StartupTelemetry.md`, `tests/Encina.BenchmarkTests/Startup/StartupTelemetry.md` (startup-only, no database, no concurrency; the template of `AGENTS.md` section 9, written through `docs-writer`).
4. XML docs of every new public member are written in the phases above (`StartupValidationHealthCheck` and the `EventIdRanges.StartupTelemetry` field; the internal types get XML docs too). `ROADMAP.md` and `docs/INVENTORY.md` are not edited (no milestone or package change). The changelog fragments are in T2 and H1. The tests and the build: `dotnet build --configuration Release` with 0 warnings; `dotnet test` per flag; per-file targets met (Research).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
CONTEXT:
Issue #5092 plan docs/plans/startup-validator-telemetry-implementation-plan-5092.md, phase 5, documentation only. Phases 1-4
merged. Use the encina-docs skill.

TASK:
1. Add the instrument, the span and the Encina.Startup source and meter to src/Encina.OpenTelemetry/README.md (docs/features/observability.md does not exist yet: it belongs to #906).
2. Add the startup-requirements entry to docs/guides/health-checks.md.
3. Verify every identifier exists in src/ and every link resolves.

KEY RULES:
- Never type coverage figures by hand; no emojis; one Diataxis quadrant per page.

REFERENCE FILES:
- src/Encina.OpenTelemetry/README.md, docs/guides/health-checks.md
- src/Encina/Startup/StartupTelemetry.cs, src/Encina.AspNetCore/Health/StartupValidationHealthCheck.cs
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Provision | Use in this feature |
|--------|-----------|---------------------|
| ADR-054 | Settled point 4 (no `_total`; the unit lives in metadata), D3 (names `Encina.*`, one source and meter per area, explicit subscription), D4 (tenant tag only when multi-tenancy is on) | Instrument and source names, the absence of a tenant tag |
| ADR-050 | Closed list of module requirements; in-memory outside Development is an error; the only escape is an explicit, logged opt-out | What an active warning and an active opt-out are |
| SPEC-002 DEC-006 | Gates fail closed; the only opt-out is explicit and logged | Why the opt-out is `Degraded` and not `Unhealthy`, and still visible |
| ADR-018 | The 12 cross-cutting functions | The matrix below |
| ADR-021 | EventIds registered before use | One new range for the listener-failure event (Design Choice 8, Research "Event ID Allocation") |
| OpenTelemetry semantic conventions | Instrument names are lowercase, dot-separated; units in UCUM braces for counts | `{violation}` as the unit |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `EncinaStartupValidator`, `StartupRequirementEvaluator`, `AddEncinaModuleRequirements<T>` | `src/Encina/Startup/` (planned by #2382, not on main) | Where the status is published and the signals are emitted |
| `ShardingActivitySource` | `src/Encina/Sharding/Diagnostics/ShardingActivitySource.cs` | Shape of a feature-named source in core |
| `DatabasePoolMetrics` | `src/Encina/Diagnostics/DatabasePoolMetrics.cs:40` | Shape of a core `Meter` |
| `WithEncina()` | `src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs:166-214` | Where the source and meter are subscribed |
| `IEncinaHealthCheck`, `EncinaHealthCheck`, `HealthCheckResult` | `src/Encina.Messaging/Health/` | The health abstraction (Design Choice 1) |
| `DeadLetterHealthCheck` and its registration | `src/Encina.Messaging/Health/DeadLetterHealthCheck.cs`, `MessagingServiceCollectionExtensions.cs:528` | `Degraded` mapping and `TryAddEnumerable` registration |
| `AddEncinaHealthChecks`, `CompositeEncinaHealthCheck` | `src/Encina.AspNetCore/Health/` | The adapter that publishes every `IEncinaHealthCheck`; the registration point of the recommended option |
| `IDatabaseHealthMonitor` | `src/Encina/Database/IDatabaseHealthMonitor.cs` | A public core contract read by a Messaging health check |
| `src/Encina.OpenTelemetry/README.md`, `docs/guides/health-checks.md` | package and `docs/` | The pages that list the instrument and the entry (`docs/features/observability.md` is #906, absent) |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina` (core), new field `EventIdRanges.StartupTelemetry` | 14700-14749 (Core and messaging area, the 14xxx block); id 14700 used, 14701-14749 free for later telemetry events | 14700: a listener or an emission failure while recording the startup telemetry (Warning, the exception through `ForLogging()`; Design Choice 8, Settled, so the slot is claimed unconditionally). Verified on 2026-12-14 (and again by the PR review on `2702d6b3d`): no id of 14700-14749 appears on `origin/main` in `src`, `docs/engineering/eventid-block-registry.md`, `docs/plans` or `tests`, nor on any `origin/docs/*` branch in `docs/plans`, `docs/engineering` or `src` (the only hit is this plan's own branch); 14650-14699 is claimed by the plan of #5078. Registered in `EventIdRanges.cs` first, then in the `AssemblyRanges` map and the block registry (Phase 2) |
| `Encina` (core), #2382 events | none by this plan | Logging of the validator is delivered by #2382 inside `EventIdRanges.Core` (10000-10099; ids 10000-10080 used in `src`, 10077-10083 reserved for #2382 in the registry, 10086-10089 claimed by #333); the correction is issue #5128 |
| `Encina.OpenTelemetry`, `Encina.AspNetCore` | none new | Instrument subscription and a health entry log nothing |

### Estimated File Count

Every count includes tests, the coverage manifest, PublicAPI, the changelog fragment and the justification files; each pull request builds and passes alone.

| PR | Content | New src | Changed src | New tests | Edited tests | Manifest | Other | Files | Lines (est.) |
|----|---------|---------|-------------|-----------|--------------|----------|-------|-------|--------------|
| T1 | Status, evaluation result, validator wiring | 3 | 3 (evaluator, validator, extensions) | 2 (unit, guard) | 4 (evaluator tests, validator tests, registration guard tests, S1 property test) | 1 | 0 | 13 | ~800 |
| T2 | Counter, span, listener-failure log | 2 (telemetry, log) | 3 (validator, `EventIdRanges.cs`, PublicAPI) | 2 (unit, guard) | 2 (validator tests, `EncinaEventIdAllocationTests`) | 1 | 2 (changelog, registry row) | 12 | ~750 |
| O1 | Subscription in `WithEncina()` | 0 | 1 | 1 | 0 | 0 | 0 | 2 | ~150 |
| H1 | Health entry | 1 | 1 + 1 (PublicAPI) | 3 (unit, guard, contract) | 1 (`Encina.ContractTests.csproj`) | 1 | 1 (changelog) | 9 | ~600 |
| D1 | Documentation and finalization | 0 | 0 | 0 | 0 | 0 | 5 (OpenTelemetry README, health-checks guide, 3 `.md` justifications) | 5 | ~250 |
| **Total** | | **6** | **9** | **8** | **7** | **3** | **8** | **41** | **~2,550** |

The five rows sum to the total (13 + 12 + 2 + 9 + 5 = 41 files; 6 + 9 + 8 + 7 + 3 + 8 = 41). Every pull request is at most 15 files and 1,500 lines. T1 (13 files) and T2 (12) keep a margin of two and three files: the property-test edit of #2382 S1 is in the T1 count, the justification files were moved to D1, and the status is internal (no `PublicAPI` line, no contract test). If T1 or T2 grows, the evaluator change of Design Choice 5 or the log event of Design Choice 8 (`StartupTelemetryLog.cs`, the range, the map, the registry row) moves to its own pull request.

Per-file coverage targets (per flag, one sentence each), written to the package manifest by the pull request that adds the file; files changed by #2382 keep their targets and the pull requests add tests, never lower a target:

| File | Unit | Guard | Contract | Property | Justification |
|------|------|-------|----------|----------|---------------|
| `Encina/Startup/IStartupValidationStatus.cs` | 0 | 0 | 0 | 0 | An interface has no executable code; its contract is exercised through the implementation |
| `Encina/Startup/StartupValidationStatus.cs` | 95 | 25 | 0 | 0 | Every branch (unpublished, published, repeated publish) is reachable with plain evaluations; the guard test reaches the one argument check only, so the guard target is a small share of the file; the type is internal, so it has no public contract to test |
| `Encina/Startup/StartupEvaluation.cs` | 80 | 0 | 0 | 0 | Two records with no validation code: the evaluator tests construct and read them; there is no guard to test |
| `Encina/Startup/StartupTelemetry.cs` | 95 | 20 | 0 | 0 | A `MeterListener` and an `ActivityListener` reach every line, including the catch through a throwing listener; guard reaches the two null checks of `Record` through `InternalsVisibleTo` only, a small share of the file; no contract or property applies to a static emitter |
| `Encina/Startup/StartupTelemetryLog.cs` | 80 | 0 | 0 | 0 | The generated log method is executed by the throwing-listener test; it has no validated parameter, so there is no guard test |
| `Encina/Startup/StartupRequirementEvaluator.cs`, `EncinaStartupValidator.cs`, `EncinaStartupServiceCollectionExtensions.cs` (changed by T1 and T2) | existing | existing | existing | existing | These files are created by #2382 with their own targets in `Encina.json`; this plan only adds tests and never lowers a target (the ratchet); the validator gains `TimeProvider` and `StartupValidationStatus` as constructor parameters (it already takes an `ILogger`), so its guard test gains the matching null cases |
| `AspNetCore/Health/StartupValidationHealthCheck.cs` | 95 | 25 | 80 | 0 | Three status branches are reachable with a fake status; guard reaches the constructor check only; the contract test runs the real entry against the real status with a published warning, so the `Degraded` branch counts |
| `AspNetCore/Health/HealthCheckBuilderExtensions.cs` (changed) and `OpenTelemetry/ServiceCollectionExtensions.cs` (changed) | existing | existing | existing | existing | Existing targets stay (the ratchet never lowers them); the new lines are covered by the registration and subscription tests |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
You are implementing issue #5092 - telemetry and a health entry for the startup requirements validator of #2382 - in
pull requests of at most 15 files, one package each.

PROJECT CONTEXT:
- Encina is a .NET 10 / C# 14 library; pre-1.0, no backward compatibility, best solution always; PowerShell and C# scripts
  only; edit source only with the Edit/Write tools; time only from TimeProvider.
- The validator (docs/plans/startup-requirements-validator-implementation-plan-2382.md) must be on main first. ADR-054:
  one meter and one source named Encina.*, no _total suffix, no tenant tag here; ADR-050 and SPEC-002 DEC-006: the opt-out
  is explicit and logged, so it is Degraded, not Unhealthy.

IMPLEMENTATION OVERVIEW:
1. T1 (Encina): IStartupValidationStatus, StartupValidationStatus, StartupEvaluation; the evaluator returns the opt-outs; the
   validator injects TimeProvider and publishes the status at StartingAsync.
2. T2 (Encina): StartupTelemetry (source and meter "Encina.Startup", counter encina.startup.requirement_violations,
   span encina.startup.validate), emitted from StartedAsync because providers exist only after every StartAsync.
3. O1 (Encina.OpenTelemetry): WithEncina() subscribes AddSource and AddMeter "Encina.Startup".
4. H1 (Encina.AspNetCore, or Encina.Messaging if the maintainer chooses): StartupValidationHealthCheck, Degraded while a
   warning or an opt-out is active, registered by AddEncinaHealthChecks with TryAddEnumerable.
5. D1: src/Encina.OpenTelemetry/README.md and docs/guides/health-checks.md through docs-writer.

KEY PATTERNS:
- Nothing but module names, ids and counts reaches a tag, a span attribute or a health result; never an EncinaError message.
- Never log an exception message; the span is emitted on every run, the counter only per warning or opt-out; the emission is wrapped in one try with a logged catch (event 14700). Idempotent registration; the application's own registration wins.
- Guard tests for every new public constructor and method; a DI test with ValidateOnBuild and ValidateScopes.
- PublicAPI, manifests and changelog fragments through mechanical-fixer; documentation through docs-writer.

REFERENCE FILES:
- docs/plans/startup-requirements-validator-implementation-plan-2382.md
- src/Encina/Sharding/Diagnostics/ShardingActivitySource.cs, src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs
- src/Encina.Messaging/Health/DeadLetterHealthCheck.cs, src/Encina.AspNetCore/Health/HealthCheckBuilderExtensions.cs
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | Nothing is read repeatedly; the status is one in-memory snapshot written once at startup |
| 2 | OpenTelemetry | ✅ Phases 2-3 | The counter, the span, the source and meter `Encina.Startup` and their subscription in `WithEncina()` |
| 3 | Structured Logging | ✅ Phase 2 | One `[LoggerMessage]`, id 14700 of the new range `EventIdRanges.StartupTelemetry` 14700-14749, for a telemetry emission failure (Design Choice 8); the warning and the opt-out are already logged by #2382 |
| 4 | Health Checks | ✅ Phase 4 | `StartupValidationHealthCheck`, `Degraded` while a warning or an opt-out is active (Design Choices 1 and 7) |
| 5 | Validation | ❌ N/A | No input is received; the plan reads the result of validation |
| 6 | Resilience | ❌ N/A | No external call |
| 7 | Distributed Locks | ❌ N/A | No shared mutable state across instances; each instance reports its own startup |
| 8 | Transactions | ❌ N/A | No persistence |
| 9 | Idempotency | ❌ N/A | A once-per-host emission; registration is idempotent (`TryAdd*`) |
| 10 | Multi-Tenancy | ❌ N/A | No tenant exists at startup, so no tenant tag (ADR-054 D4, register row R2) |
| 11 | Module Isolation | ❌ N/A | The `module` tag is the ADR-050 requirement row, not a `ModuleId` or `IModuleContext` |
| 12 | Audit Trail | ❌ N/A | The opt-out is recorded by the log of #2382 and now by the counter and the health entry; no audit store exists before hosted services start, and the opt-out is a deployment setting, not a runtime state change |

---

## Prerequisites & Dependencies

### Required Prerequisites

| Prerequisite | Status | Notes |
|-------------|--------|-------|
| The validator of #2382, pull requests S1 and S2 | Not on main (verified 2026-12-11: no `IEncinaModuleRequirements` or `EncinaStartupValidator` in `src`) | Every phase of this plan edits or extends its types; T1 may be folded into S1 and S2 (Design Choice 5) |
| #2382 plan EventIds moved off the retired range 177-183 into free ids of `EventIdRanges.Core` | Open (#5128; 10077-10080 are now used in `src`) | This plan does not use the numbers; the validator author must |
| ADR-054 accepted | On main | Conventions of the instruments |

### Recommended (Not Blocking)

| Dependency | Issue | Notes |
|-----------|-------|-------|
| Subscription of every `Encina.*` source and meter by wildcard | #1787 | Phase 3 becomes unnecessary once it lands; until then the explicit literals are required |
| Renames of the 27 plain `"Encina"` meters | #2678 | Independent: this meter is born with its final name |
| Processor liveness health | #2396 | Pairs with the health entry; a second `IEncinaHealthCheck` beside it |

---

## Next Steps

1. Link this plan from #5092 and ask the maintainer to answer the two Dilemmas, Design Choice 1 (where the entry lives) and Design Choice 4 (the `outcome` tag), when work starts. The answer to Design Choice 1 also settles Design Choice 6 (whether the status stays internal), which is not asked separately. Settled (2, 8) and Trivial (3, 5, 6, 7) entries are not asked.
2. Wait for #2382 S1 and S2, or fold T1 into them. Decompose #5092 into the sub-issues T1, T2, O1, H1 and D1 before any worker brief (one package per pull request, `AGENTS.md` section 11). T1 then T2; O1 and H1 can run in parallel after T1 and T2; D1 last.
3. The stale EventIds of the #2382 plan are tracked by #5128.

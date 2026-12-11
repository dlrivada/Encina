# Implementation Plan: Startup Validator Telemetry and Health Entry

> **Issue**: [#5092](https://github.com/dlrivada/Encina/issues/5092)
> **Type**: Feature (observability and health of the startup requirements validator)
> **Related**: #2382 (the validator and its plan `docs/plans/startup-requirements-validator-implementation-plan-2382.md`, Design Choice 9), #2396 (processor liveness health), #2678 (instrument renames, ADR-054), #1787 (subscription by wildcard), ADR-050, ADR-054, ADR-018, SPEC-002 DEC-006
> **Complexity**: Low to medium (one counter, one span, one health entry, but three packages: each pull request touches one)
> **Estimated Scope**: ~450 lines of production code + ~1,800 lines of tests and documentation, in 5 pull requests of at most 15 files and 1,500 lines each

---

## Summary

### What exists today (read on 2026-12-11, main `149a32876`)

- The validator of #2382 is **not in `src`**: a search for `IEncinaModuleRequirements`, `EncinaStartupValidator` and `requirement_violations` over `src/**/*.cs` finds nothing. Its plan is on main; its pull requests S1 and S2 are a **prerequisite** of every phase below, and this plan is written against the types that plan names (`EncinaStartupValidator`, `StartupRequirementEvaluator`, `StartupViolation`, `StartupSeverity`, `EncinaStartupOptions`, `AddEncinaModuleRequirements<T>`).
- The 2382 plan names its log events 177-183 "of `EventIdRanges.Core` (100-199)". `EventIdRanges.Core` is now `(10000, 10099)` (`src/Encina/Diagnostics/EventIdRanges.cs:38`, moved by #4007 CM-1) and ids 10000-10076 are used, so the first free id is 10077. This plan refers to those events by meaning (the warning event, the opt-out event), never by number; the follow-up issue file `plan-2382-stale-core-eventids` records the correction.
- Core has no `Meter` of its own for startup and no health abstraction. It has the sources `Encina` (`src/Encina/Diagnostics/EncinaDiagnostics.cs:10`) and `Encina.Sharding` (`src/Encina/Sharding/Diagnostics/ShardingActivitySource.cs`, an `internal static` class), and `DatabasePoolMetrics` on the meter `Encina` (`src/Encina/Diagnostics/DatabasePoolMetrics.cs:40`).
- `WithEncina()` (`src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs:166-214`) subscribes every tracing source **by literal name** (`AddSource("Encina.Sharding")` and the rest, lines 181-197) and only one meter, `AddMeter("Encina")` (line 213). A new source or a new meter named `Encina.Startup` is therefore invisible to an application that uses `WithEncina()` until it is added there (the wildcard subscription is #1787, not delivered).
- `IEncinaHealthCheck` (`src/Encina.Messaging/Health/IEncinaHealthCheck.cs`) lives in `Encina.Messaging` together with its own `HealthCheckResult` and `HealthStatus` (`src/Encina.Messaging/Health/HealthCheckResult.cs`) and the base class `EncinaHealthCheck` (adds the tag `encina`). 49 classes in `src` derive from it or implement it, and 129 files in `src` mention `IEncinaHealthCheck` or the namespace `Encina.Messaging.Health` (`git grep -l`). Messaging registers its entries with `TryAddEnumerable(ServiceDescriptor.Scoped<IEncinaHealthCheck, DeadLetterHealthCheck>())` (`src/Encina.Messaging/MessagingServiceCollectionExtensions.cs:528`). `Encina.AspNetCore` references `Encina.Messaging` (`Encina.AspNetCore.csproj`), adapts every `IEncinaHealthCheck` into one ASP.NET Core registration named `encina` (`HealthCheckBuilderExtensions.AddEncinaHealthChecks`, which resolves `sp.GetServices<IEncinaHealthCheck>()`), and core already exposes `InternalsVisibleTo` to `Encina.AspNetCore` but not to `Encina.Messaging` or `Encina.OpenTelemetry` (`src/Encina/Encina.csproj`).
- Precedent for a core abstraction read by a Messaging health check: `IDatabaseHealthMonitor` (`src/Encina/Database/IDatabaseHealthMonitor.cs`), consumed by `DatabasePoolHealthCheck` (`src/Encina.Messaging/Health/DatabasePoolHealthCheck.cs:46`).

### What this plan delivers

The telemetry and the health entry that Design Choice 9 of the 2382 plan defers: the counter `encina.startup.requirement_violations` tagged by `module`, the span `encina.startup.validate`, and a health entry that reports `Degraded` while a warning or an explicit opt-out is active. An `Error` violation aborts the host, so only warnings and logged opt-outs are live outcomes; the signals make them visible without scraping logs. The validator publishes one immutable status snapshot (`IStartupValidationStatus`) that the health entry reads; the counter and the span are emitted from the same data.

- Affected packages: `Encina` (core: telemetry, status, validator wiring), `Encina.OpenTelemetry` (subscription), `Encina.AspNetCore` (the recommended home of the health entry, Design Choice 1; `Encina.Messaging` under the issue's first option), documentation under `docs/`. The issue also lists `Encina.Messaging`; Design Choice 1 is the maintainer's to answer.
- Provider category: none. No database, cache, transport, lock or validation provider code is touched (`AGENTS.md` section 5), so there is no provider matrix.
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
| **B) Move `IEncinaHealthCheck`, `EncinaHealthCheck`, `HealthCheckResult` and `HealthStatus` to core so the validator registers its own entry (the issue's second option)** | Every host sees the entry whatever it references; one health abstraction for all of Encina | A namespace move touching 49 implementing classes and 129 files in `src` (plus tests and docs), far over the 15-file limit, so it is its own sweep issue (`size-exception-approved` or a declared identical sweep); breaks every consumer namespace before 1.0 |
| **C) The same `IEncinaHealthCheck` class, registered by `Encina.AspNetCore` from `AddEncinaHealthChecks`, which already collects every `IEncinaHealthCheck` into the ASP.NET Core `encina` registration** | Every host that exposes ASP.NET Core health checks sees the entry, with or without messaging; no abstraction move; core already has `InternalsVisibleTo` for the package; one extra `TryAddEnumerable` | The entry is absent from a host that has no ASP.NET Core health endpoint (it has no endpoint to show it in either); the issue named `Encina.Messaging` as the package |

### Chosen Option: **C — Registered by `Encina.AspNetCore`** (recommended, pending the maintainer)

### Rationale

- A wins when the maintainer wants the entry next to the other messaging entries and accepts that it needs a messaging registration; B wins when every host, including one with no ASP.NET Core and no messaging package, must report it, and the maintainer accepts a sweep over 49 classes before 1.0; C wins when the goal is "every host that can show a health report shows the entry" at the size of A.
- A health entry is only visible through a health endpoint, and the adapter that publishes `IEncinaHealthCheck` results lives in `Encina.AspNetCore`; C attaches the entry to the place that publishes it. If the maintainer chooses A, the same class moves to `src/Encina.Messaging/Health/` and its `TryAddEnumerable` to the registration method that Messaging calls; Phase 4 names both places.
- If the maintainer chooses B, the move is a separate sweep issue (an issue file would be opened then) and this plan's Phase 4 becomes a one-line registration in `AddEncinaModuleRequirements`.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. When the counter is recorded and the span is created</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) In `StartingAsync`, right after the evaluation, inside the validator's own work** | The span covers the real evaluation; the simplest code | The OpenTelemetry hosting integration builds its providers in a hosted service started **after** every `StartingAsync` (to be proven by the Phase 2 test with a real host, not assumed), so no listener exists yet: `StartActivity` returns `null` and the counter increments are not recorded by the SDK |
| **B) Evaluate and publish the status in `StartingAsync`, then record the counter and create the span in `StartedAsync` (every `StartAsync` has run), with the span's start and end times set from the recorded times** | Listeners exist when the signal is emitted; the span keeps the real duration; nothing else changes | The signal is emitted slightly later; a host that dies in another service's `StartAsync` never emits it (an `Error` violation never emits either: the host aborted) |
| **C) An `ObservableCounter<long>` per module that reads the status, plus the span from B** | The metric is correct whenever the SDK subscribes | Not the `Counter<long>` the issue names; an observable instrument reports a running total, not an event count |

### Chosen Option: **B — Publish at `StartingAsync`, emit at `StartedAsync`** (recommended, pending the maintainer)

### Rationale

- B wins because the guarantee the issue asks for ("the counter and the span appear when a warning or an opt-out is active") only holds when a listener exists; A is correct only when the host builds its providers before `StartingAsync`, which the Phase 2 host test decides with evidence. A wins if that test shows the providers exist at that point; C wins if the maintainer prefers a gauge-style total over an event counter.
- The status snapshot is published in `StartingAsync`, before any `StartAsync`, so the health entry is accurate even if the signals are emitted later.
- Times come from the injected `TimeProvider` (`AGENTS.md` section 3): the validator records `startedAtUtc` and `completedAtUtc`, and the span is started with `ActivitySource.StartActivity(name, kind, parentContext, tags, links, startTime)` and closed with `SetEndTime`.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Names, owner and subscription of the meter and the source</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) An `internal static` class `StartupTelemetry` in core holds the `ActivitySource` and the `Meter`, both named `Encina.Startup`; `WithEncina()` subscribes both by literal name, as it does for `Encina.Sharding`** | One owner; the names are constants in one place; toggleable by name; same shape as `ShardingActivitySource` | Two new literals in `WithEncina()` until #1787 lands |
| **B) Reuse the core source and meter named `Encina`** | No subscription change (both already subscribed) | The startup signals cannot be switched on or off apart from dispatch; ADR-054 D3 rejected a single root `Encina` for that reason |

### Chosen Option: **A — `Encina.Startup` for both, subscribed explicitly**

### Rationale

- The issue fixes the names; the pattern (a feature-named source inside the core package, an explicit `AddSource` literal in `WithEncina()`) is `Encina.Sharding`.
- The meter subscription is the part that is easy to forget: `WithEncina()` has one `AddMeter` call today, so Phase 3 adds `AddMeter("Encina.Startup")` and `AddSource("Encina.Startup")` and a test proves a real provider receives the instrument.
- #2678 renames the existing plain `"Encina"` meters; this meter is born with its final name and is not part of that rename.

**Class:** Trivial
**Settled by:** `src/Encina/Sharding/Diagnostics/ShardingActivitySource.cs` (a feature-named source in core), `src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs:181-197` (explicit literals) and ADR-054 D3 (names are PascalCase `Encina.*`; one root `Encina` rejected as option 3c)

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
- On the span, `module` is a string array of the distinct modules that reported something (a run covers every module; the attribute is omitted when empty) and `violations` is the total; the counter adds `1` per violation or opt-out with its module.
- `module` is the row name of ADR-050 chosen by code (register row R3), so the tag is bounded; `outcome` has two values.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. How the opt-outs reach the telemetry and the status</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A new `StartupSeverity` value (`OptedOut`) so an opt-out travels as a `StartupViolation` in the same list** | One list everywhere | The public enum and the exception's `Violations` list would carry an item that is never a violation; the validator must filter it before throwing |
| **B) The internal evaluator returns an internal record `StartupEvaluation(IReadOnlyList<StartupViolation> Violations, IReadOnlyList<StartupOptOut> OptOuts)`; `StartupOptOut(Module, Id, Adr)` is internal too** | No public change; the opt-out stays out of the exception; the validator, telemetry and status read one result | Changes the return type of an `internal static` method that #2382 S1 introduces |

### Chosen Option: **B — An internal `StartupEvaluation` result** (recommended, pending the maintainer)

### Rationale

- Today (per the 2382 plan) the evaluator returns violations only and the opt-out is logged by the validator; to count and report it as data the evaluator must return it. B keeps the public contract of #2382 unchanged; A wins if the maintainer prefers one list and accepts a fourth public enum value that the exception never contains.
- If #2382 S1 has not merged when T1 starts, the shape is folded into S1 (a coordination note for the orchestrator, no code conflict); if it has, T1 edits the evaluator and its tests.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. The contract the health entry reads</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A public read-only interface `IStartupValidationStatus` plus an internal singleton `StartupValidationStatus`, registered by `AddEncinaModuleRequirements<T>` with `TryAddSingleton`** | Any package or application can read the outcome; same shape as `IDatabaseHealthMonitor`; testable with a fake | One public interface to document and track in `PublicAPI.Unshipped.txt` |
| **B) An internal status class and `InternalsVisibleTo` for the consumer** | No public surface | Core has no `InternalsVisibleTo` for `Encina.Messaging` (it has one for `Encina.AspNetCore`), so it fails Design Choice 1 option A and B, and an application cannot inspect it |

### Chosen Option: **A — Public `IStartupValidationStatus`**

### Rationale

- Members: `bool HasCompleted`, `DateTimeOffset? CompletedAtUtc`, `int WarningCount`, `int OptOutCount` and `IReadOnlyCollection<string> Modules` (distinct, sorted, code constants). `StartupOptOut` is internal (Design Choice 5), so the interface exposes counts and module names, never the records. The snapshot is immutable: it is created once and swapped with one `Volatile.Write`.

**Class:** Trivial
**Settled by:** `src/Encina/Database/IDatabaseHealthMonitor.cs` read by `src/Encina.Messaging/Health/DatabasePoolHealthCheck.cs:46` (a public core interface behind a health check) and `src/Encina/Encina.csproj` (no `InternalsVisibleTo` for Messaging or OpenTelemetry)

</details>

<details>
<summary><strong>7. How the health entry maps the status</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Healthy` with no active warning or opt-out; `Degraded` while any is active; never `Unhealthy`; `Healthy` with "not configured" when no status is registered; `Degraded` when a status exists but the validation has not completed** | Matches the issue ("Degraded while any warning or opt-out is active"); an `Error` already aborted the host, so `Unhealthy` would never be seen; follows the dead-letter check | Two non-obvious defaults |
| **B) `Unhealthy` for an opt-out in production** | Louder | Takes an instance out of rotation for a deliberate, logged exception; SPEC-002 DEC-006 allows the opt-out |

### Chosen Option: **A — Healthy, Degraded, never Unhealthy**

### Rationale

- The entry is named `startup-requirements` (`DefaultName` const), carries the tags `encina` (added by `EncinaHealthCheck`) and `startup`, and its `Data` holds only the counts, the module names (code constants) and `completedAtUtc`. It never carries a violation description, a fix text or a resolved value (`AGENTS.md` section 3: nothing but codes reaches a health-check result).
- `Degraded` maps to HTTP 200 in the ASP.NET Core health endpoint by default, so it does not remove an instance from rotation.

**Class:** Trivial
**Settled by:** `src/Encina.Messaging/Health/DeadLetterHealthCheck.cs:105` (`Degraded` for a non-fatal condition), `AGENTS.md` section 3 (`EncinaError.Message` never reaches health-check results) and the issue text ("reports `Degraded` while any warning or opt-out is active")

</details>

### Register of defaults and semantics

| Id | Choice | Class | Basis |
|----|--------|-------|-------|
| R1 | The counter is named `encina.startup.requirement_violations`, with no `_total` suffix; its unit `{violation}` is metadata, not part of the name | Settled | ADR-054 settled point 4 (`docs/architecture/adr/054-observability-conventions-and-trace-propagation.md:22`) |
| R2 | No tenant tag or attribute is emitted: the validator runs before any tenant exists and multi-tenancy is not consulted | Settled | ADR-054 D4 (tenant tag only when multi-tenancy is on) and the 2382 plan register row C5 |
| R3 | The `module` value is the ADR-050 row name chosen by the requirements class in code, never request or user input, so the tag is bounded by the closed list | Trivial | the 2382 plan register row C7 (the `Module` string is the name of the ADR-050 row) |
| R4 | No new `[LoggerMessage]` is added: logging is delivered by #2382; no EventId slot is claimed (the slot 14700-14749 was verified free and is left unclaimed) | Trivial | the issue's matrix row 3 ("already delivered by #2382"); `docs/engineering/eventid-block-registry.md` |
| R5 | The emission code calls only `Counter<long>.Add` and `Activity` setters with constant strings and counts, so it throws nothing and has no `catch`; a test with a faulty listener asserts that a listener failure does not stop `StartedAsync` | Trivial | `AGENTS.md` section 3 (background code never lets an exception escape; nothing is swallowed because nothing can fail) |
| R6 | The status is created by the registration of the validator (`AddEncinaModuleRequirements<T>`), so a host that registers requirements always has a status, and a host with none has no health entry content ("not configured") | Settled | `AGENTS.md` section 3 "Registration completeness" |

---

## Implementation Phases

### Phase 1: Status, Evaluation Result and Validator Wiring (pull request T1, `Encina`)

> **Goal**: The validator publishes one immutable status snapshot, and the evaluator returns the opt-outs as data. Prerequisite: #2382 S1 and S2 merged (or this phase folded into them, Design Choice 5).

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** in `src/Encina/Startup/`: `IStartupValidationStatus.cs` (`public interface`; `bool HasCompleted`, `DateTimeOffset? CompletedAtUtc`, `int WarningCount`, `int OptOutCount`, `IReadOnlyCollection<string> Modules`); `StartupValidationStatus.cs` (`internal sealed class : IStartupValidationStatus`; `Publish(StartupEvaluation evaluation, DateTimeOffset completedAtUtc)` swaps an immutable snapshot with `Volatile.Write`; reads use `Volatile.Read`; before `Publish`, `HasCompleted` is `false` and the counts are `0`); `StartupEvaluation.cs` (`internal sealed record StartupEvaluation(IReadOnlyList<StartupViolation> Violations, IReadOnlyList<StartupOptOut> OptOuts)` and `internal sealed record StartupOptOut(string Module, string Id, string Adr)`).
2. **Modify** `StartupRequirementEvaluator.Evaluate` to return `StartupEvaluation` (the opt-out allowed by `AllowTestOnlyImplementations` becomes a `StartupOptOut` instead of a log-only fact) and `EncinaStartupValidator` to: take `TimeProvider` (the constructor of #2382 S2 gains one parameter; guard test updated), record `startedAtUtc` at the start of `StartingAsync`, publish the status after the evaluation and before throwing, keep logging the opt-out and the warning as #2382 does, and keep one field with the evaluation and the two times for T2.
3. **Modify** `EncinaStartupServiceCollectionExtensions.AddEncinaModuleRequirements<T>` to add `services.TryAddSingleton<StartupValidationStatus>()` and `services.TryAddSingleton<IStartupValidationStatus>(sp => sp.GetRequiredService<StartupValidationStatus>())` and `TryAddSingleton(TimeProvider.System)` (idempotent, the application's own registration wins).
4. **Modify** `src/Encina/PublicAPI.Unshipped.txt` and `.github/coverage-manifest/Encina.json` (targets in Research) through `mechanical-fixer`.
5. Tests: new `tests/Encina.UnitTests/Startup/StartupValidationStatusTests.cs` (before and after `Publish`, immutable snapshot, modules distinct and sorted), `tests/Encina.GuardTests/Startup/StartupValidationStatusGuardTests.cs` (null evaluation, null module name), `tests/Encina.ContractTests/Startup/StartupValidationStatusContractTests.cs` (the real class keeps the interface contract: zero counts before publish, counts match the published evaluation); edited `StartupRequirementEvaluatorTests.cs` (the opt-out is returned, not only logged), `EncinaStartupValidatorTests.cs` (a real `HostBuilder` resolves `IStartupValidationStatus` and sees the counts after `StartAsync`; the status is published even when an error aborts), `EncinaStartupRegistrationGuardTests.cs` (null `TimeProvider`). The registration is proven by the host test with `ValidateOnBuild` and `ValidateScopes` that #2382 S2 already has, extended with the status.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT:
Encina (.NET 10, C# 14, pre-1.0). Issue #5092, plan docs/plans/startup-validator-telemetry-implementation-plan-5092.md,
phase 1. #2382 S1 and S2 are merged: src/Encina/Startup/ has IEncinaModuleRequirements, StartupRequirementEvaluator,
EncinaStartupValidator (IHostedLifecycleService) and AddEncinaModuleRequirements<T>().

TASK:
1. Create IStartupValidationStatus (public), StartupValidationStatus (internal sealed), StartupEvaluation and StartupOptOut
   (internal records) under src/Encina/Startup/ with XML docs.
2. Make the evaluator return StartupEvaluation (violations plus the opt-outs it allowed) and make the validator publish the
   status after evaluating and before throwing; inject TimeProvider; keep the existing logs.
3. Register the status with TryAddSingleton in AddEncinaModuleRequirements<T>().
4. PublicAPI, the coverage manifest through mechanical-fixer. Unit, guard and contract tests that run the real classes.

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

> **Goal**: When a warning or an opt-out is active, the counter and the span reach a listener (Design Choices 2, 3 and 4).

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina/Startup/StartupTelemetry.cs` (`internal static class`): `SourceName` and `MeterName` constants `"Encina.Startup"`, `ViolationsCounterName` `"encina.startup.requirement_violations"`, `SpanName` `"encina.startup.validate"`, the tag keys `module`, `outcome`, `violations`, `warnings`, `opt_outs` in one place, `ActivitySource Source = new(SourceName, "1.0")`, `Meter Meter = new(MeterName, "1.0")`, `Counter<long> Violations = Meter.CreateCounter<long>(ViolationsCounterName, unit: "{violation}", description: "...")`, and `static void Record(StartupEvaluation evaluation, DateTimeOffset startedAtUtc, DateTimeOffset completedAtUtc)` that: adds `1` to the counter per warning (`module`, `outcome=warning`) and per opt-out (`module`, `outcome=opted_out`); when `Source.HasListeners()` and the run has a warning or an opt-out, starts the span with `StartActivity(SpanName, ActivityKind.Internal, default(ActivityContext), tags, null, startedAtUtc)`, sets `violations` (total), `warnings`, `opt_outs` and the distinct `module` array, calls `SetEndTime(completedAtUtc.UtcDateTime)` and disposes it. No tenant tag, no exception text.
2. **Modify** `EncinaStartupValidator.StartedAsync` to call `StartupTelemetry.Record` with the evaluation and times kept by T1 (nothing is recorded when the run had no warning or opt-out, and an aborted host never reaches `StartedAsync`).
3. **Modify** `.github/coverage-manifest/Encina.json` (targets in Research) and add `changelog.d/5092-startup-telemetry.added.md` through `mechanical-fixer`. No `PublicAPI` line: the class is `internal`.
4. Tests: new `tests/Encina.UnitTests/Startup/StartupTelemetryTests.cs` (a `MeterListener` and an `ActivityListener`, no package needed: one warning gives one measurement with `module` and `outcome=warning`; an opt-out gives `outcome=opted_out`; no violation gives no measurement and no span; the span carries `violations`, `module` and the recorded start and end times; the counter name has no `_total`; no tenant key is present; a listener that throws does not stop `StartedAsync`, register row R5); `tests/Encina.GuardTests/Startup/StartupTelemetryGuardTests.cs` (null evaluation); edited `EncinaStartupValidatorTests.cs` (a real `HostBuilder` with an `ActivityListener` and a `MeterListener` registered before `StartAsync`: the signals are seen after `StartedAsync`; with a hosted service whose `StartAsync` builds a provider late, as the OpenTelemetry hosting integration does, the signal is still seen, which is the evidence for Design Choice 2). Justification files for the non-database test types: `tests/Encina.IntegrationTests/Startup/StartupTelemetry.md`, `tests/Encina.LoadTests/Startup/StartupTelemetry.md`, `tests/Encina.BenchmarkTests/Startup/StartupTelemetry.md` (startup-only, no database, no concurrency).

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
2. Call it from EncinaStartupValidator.StartedAsync, never from StartingAsync (providers exist only after StartAsync).
3. Tests with a MeterListener and an ActivityListener and a real HostBuilder; a test where a provider is built in a later
   StartAsync; three .md justification files. Manifest and changelog through mechanical-fixer.

KEY RULES:
- No _total suffix, no tenant tag, no exception text or error message in a tag. Tag keys in one constants block.
- Guard StartActivity and the span work behind HasListeners(). Time from the recorded TimeProvider values.
- The emission code throws nothing and has no catch.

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

1. **Modify** `src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs`: in `WithEncina`, add `tracing.AddSource("Encina.Startup")` next to the other core sources (after line 182) and `metrics.AddMeter("Encina.Startup")` next to `AddMeter("Encina")` (line 213). Update the XML remarks that list the subscribed sources.
2. Tests: new `tests/Encina.UnitTests/OpenTelemetry/WithEncinaStartupTelemetryTests.cs` (builds a provider through `WithEncina()` with a small capturing processor and a capturing metric reader defined in the test, since no in-memory exporter package is referenced; emits through the real `StartupTelemetry` and asserts both arrive; asserts that without the two calls nothing arrives, which fails with the change reverted); edited `ServiceCollectionExtensionsTests.cs` if it lists the sources. No manifest change: the file keeps its existing targets (the ratchet never lowers them). The changelog fragment of T2 covers it.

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

1. **Create** `src/Encina.AspNetCore/Health/StartupValidationHealthCheck.cs` (`public sealed class StartupValidationHealthCheck : EncinaHealthCheck`; `public const string DefaultName = "startup-requirements"`; `private static readonly string[] DefaultTags = ["startup"]`; constructor `(IServiceProvider services)`, which reads `IStartupValidationStatus` with `GetService` at check time; `CheckHealthAsync` returns `Healthy("not configured")` when no status is registered, `Degraded("not completed")` while `HasCompleted` is false, `Degraded` with the counts when `WarningCount + OptOutCount > 0`, else `Healthy`; `Data` has `warnings`, `optOuts`, `modules` (comma-joined, code constants) and `completedAtUtc`). The class needs no scope: the status is a singleton, so it is registered `Singleton`, not `Scoped` like the entries that read stores.
2. **Modify** `HealthCheckBuilderExtensions.AddEncinaHealthChecks` to add `builder.Services.TryAddEnumerable(ServiceDescriptor.Singleton<IEncinaHealthCheck, StartupValidationHealthCheck>())` before the registration of the composite check (idempotent, any order).
3. **Modify** `src/Encina.AspNetCore/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.AspNetCore.json` and add `changelog.d/5092-startup-health-entry.added.md` through `mechanical-fixer`. If Design Choice 1 is answered A, the class and its registration move to `src/Encina.Messaging/Health/` and `MessagingServiceCollectionExtensions.cs`, with the Messaging PublicAPI and manifest; if B, this phase is replaced by the sweep issue plus one registration line.
4. Tests: new `tests/Encina.UnitTests/AspNetCore/Health/StartupValidationHealthCheckTests.cs` (no status gives Healthy, an unpublished status gives Degraded, a published status with a warning or an opt-out gives Degraded with the counts, none gives Healthy, the result carries no violation text, a real `ServiceCollection` built with `ValidateOnBuild` and `ValidateScopes` resolves the entry through `AddEncinaHealthChecks`, calling it twice registers one entry); `tests/Encina.GuardTests/AspNetCore/Health/StartupValidationHealthCheckGuardTests.cs` (null `IServiceProvider`, null builder for `AddEncinaHealthChecks`); `tests/Encina.ContractTests/AspNetCore/Health/StartupValidationHealthCheckContractTests.cs` (the entry keeps the `IEncinaHealthCheck` contract: non-empty name, tags contain `encina` and `startup`, never throws).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT:
Issue #5092 plan docs/plans/startup-validator-telemetry-implementation-plan-5092.md, phase 4. Phase 1 merged:
IStartupValidationStatus is public in core and is registered by AddEncinaModuleRequirements<T>().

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

1. `docs/features/observability.md` through `docs-writer`: the instrument `encina.startup.requirement_violations` (unit, tags `module` and `outcome`, bounded), the span `encina.startup.validate` and its attributes, the source and meter `Encina.Startup`, that `WithEncina()` subscribes both, and that nothing is emitted when the host aborts on an error.
2. `docs/guides/health-checks.md` through `docs-writer`: the entry `startup-requirements`, its statuses and that `Degraded` does not remove an instance from rotation.
3. XML docs of every new public member are written in the phases above (`IStartupValidationStatus`, `StartupValidationHealthCheck`). `ROADMAP.md` and `docs/INVENTORY.md` are not edited (no milestone or package change). The changelog fragments are in T2 and H1. The tests and the build: `dotnet build --configuration Release` with 0 warnings; `dotnet test` per flag; per-file targets met (Research).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
CONTEXT:
Issue #5092 plan docs/plans/startup-validator-telemetry-implementation-plan-5092.md, phase 5, documentation only. Phases 1-4
merged. Use the encina-docs skill.

TASK:
1. Add the instrument, the span and the Encina.Startup source and meter to docs/features/observability.md.
2. Add the startup-requirements entry to docs/guides/health-checks.md.
3. Verify every identifier exists in src/ and every link resolves.

KEY RULES:
- Never type coverage figures by hand; no emojis; one Diataxis quadrant per page.

REFERENCE FILES:
- docs/features/observability.md, docs/guides/health-checks.md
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
| ADR-021 | EventIds registered before use | No new EventId (register row R4) |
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
| `docs/features/observability.md`, `docs/guides/health-checks.md` | `docs/` | The pages that list the instrument and the entry |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina` (core) | none new | Logging is delivered by #2382 inside `EventIdRanges.Core` (10000-10099, first free id 10077). The slot 14700-14749 of Core and messaging was checked free on `origin/main` (`src/Encina/Diagnostics/EventIdRanges.cs`, `docs/engineering/eventid-block-registry.md`, `docs/plans`) and on every `origin/docs/*` branch, and is left unclaimed because this plan adds no `[LoggerMessage]` |
| `Encina.OpenTelemetry`, `Encina.AspNetCore` | none new | Instrument subscription and a health entry log nothing |

### Estimated File Count

Every count includes tests, the coverage manifest, PublicAPI, the changelog fragment and the justification files; each pull request builds and passes alone.

| PR | Content | New src | Changed src | New tests | Edited tests | Manifest | Other | Files | Lines (est.) |
|----|---------|---------|-------------|-----------|--------------|----------|-------|-------|--------------|
| T1 | Status, evaluation result, validator wiring | 3 | 3 (evaluator, validator, extensions) + 1 (PublicAPI) | 3 (unit, guard, contract) | 3 | 1 | 0 | 14 | ~850 |
| T2 | Counter and span | 1 | 1 (validator) | 2 (unit, guard) | 1 | 1 | 4 (changelog, 3 `.md` justifications) | 10 | ~600 |
| O1 | Subscription in `WithEncina()` | 0 | 1 | 1 | 0 | 0 | 0 | 2 | ~150 |
| H1 | Health entry | 1 | 1 + 1 (PublicAPI) | 3 (unit, guard, contract) | 0 | 1 | 1 (changelog) | 8 | ~550 |
| D1 | Documentation | 0 | 0 | 0 | 0 | 0 | 2 (observability page, health-checks guide) | 2 | ~100 |
| **Total** | | **5** | **8** | **9** | **4** | **3** | **7** | **36** | **~2,250** |

The five rows sum to the total (14 + 10 + 2 + 8 + 2 = 36 files). Every pull request is at most 15 files and 1,500 lines (the largest, T1, has 14 files and about 850 lines and no slack: if it grows, the evaluator change of Design Choice 5 moves to its own pull request).

Per-file coverage targets (per flag, one sentence each), written to the package manifest by the pull request that adds the file; files changed by #2382 keep their targets and the pull requests add tests, never lower a target:

| File | Unit | Guard | Contract | Property | Justification |
|------|------|-------|----------|----------|---------------|
| `Encina/Startup/IStartupValidationStatus.cs` | 0 | 0 | 0 | 0 | An interface has no executable code; its contract is exercised through the implementation |
| `Encina/Startup/StartupValidationStatus.cs` | 95 | 80 | 80 | 0 | Every branch (unpublished, published, repeated publish) is reachable with plain evaluations; the guard test reaches the argument checks; the contract test runs the real class; no invariant needs a property test |
| `Encina/Startup/StartupEvaluation.cs` | 80 | 0 | 0 | 0 | Two records with no validation code: the evaluator tests construct and read them; there is no guard to test |
| `Encina/Startup/StartupTelemetry.cs` | 95 | 70 | 0 | 0 | A `MeterListener` and an `ActivityListener` reach every line; guard reaches the null checks of `Record` through `InternalsVisibleTo`; no contract or property applies to a static emitter |
| `AspNetCore/Health/StartupValidationHealthCheck.cs` | 95 | 85 | 80 | 0 | Four status branches are reachable with a fake status; guard reaches the constructor and the extension; the contract test runs the real entry |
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
5. D1: docs/features/observability.md and docs/guides/health-checks.md through docs-writer.

KEY PATTERNS:
- Nothing but module names, ids and counts reaches a tag, a span attribute or a health result; never an EncinaError message.
- The emission code throws nothing and has no catch. Idempotent registration; the application's own registration wins.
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
| 3 | Structured Logging | ❌ N/A | The warning and the opt-out are already logged by #2382; this plan adds no `[LoggerMessage]` (register row R4) |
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
| #2382 plan EventIds renumbered to 10077-10083 | Open (follow-up issue file `plan-2382-stale-core-eventids`) | This plan does not use the numbers; the validator author must |
| ADR-054 accepted | On main | Conventions of the instruments |

### Recommended (Not Blocking)

| Dependency | Issue | Notes |
|-----------|-------|-------|
| Subscription of every `Encina.*` source and meter by wildcard | #1787 | Phase 3 becomes unnecessary once it lands; until then the explicit literals are required |
| Renames of the 27 plain `"Encina"` meters | #2678 | Independent: this meter is born with its final name |
| Processor liveness health | #2396 | Pairs with the health entry; a second `IEncinaHealthCheck` beside it |

---

## Next Steps

1. Link this plan from #5092 and ask the maintainer to answer Design Choices 1, 2, 4 and 5 when work starts. Settled and Trivial entries are not asked.
2. Wait for #2382 S1 and S2, or fold T1 into them. Decompose #5092 into the sub-issues T1, T2, O1, H1 and D1 before any worker brief (one package per pull request, `AGENTS.md` section 11). T1 then T2; O1 and H1 can run in parallel after T1 and T2; D1 last.
3. Open the follow-up issue file `plan-2382-stale-core-eventids` (the 2382 plan uses the retired Core range).

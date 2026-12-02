# Implementation Plan: Break-the-glass breach detection — an unjustified review raises a BreachNotification security event (Art. 33-34)

> **Issue**: [#1964](https://github.com/dlrivada/Encina/issues/1964) (follow-up of [#1244](https://github.com/dlrivada/Encina/issues/1244), milestone v0.17.0 — Compliance Lifecycle, `p1-recommended`)
> **Type**: Feature
> **Complexity**: Medium (4 phases, 2 pull requests, 0 new packages under the recommended choices, ~17 files)
> **Estimated Scope**: ~350 lines of production code + ~650 lines of tests + ~250 lines of documentation
> **Prerequisites**: [#1244](https://github.com/dlrivada/Encina/issues/1244) PR with `BreakTheGlassReviewedNotification` and its publication in `ReviewAsync` — merged, on `main` (verified below); no other prerequisite

---

## Summary

When a second person rules a break-the-glass elevation `Unjustified`, the access to health data that the elevation allowed is an unauthorised disclosure and may be a personal-data breach (GDPR Art. 33 and 34; the 72-hour clock of Art. 33(1) starts when the controller becomes aware). #1244 publishes `BreakTheGlassReviewedNotification` and stops there. This plan adds the opt-in link: `BreakTheGlassUnjustifiedReviewHandler` (an `INotificationHandler<BreakTheGlassReviewedNotification>`), a new detection rule, and `AddBreakTheGlassBreachDetection()`. The handler turns an `Unjustified` ruling into one `SecurityEvent` (elevation id and tenant, never the subject id, the user ids or the justification), submits it to `IBreachDetector.DetectAsync`, and fails visibly when the detector or the recording fails. Scope is Spain and the EU only (SPEC-002: the GDPR and the Spanish supervisory authority); nothing here applies outside it.

### What is in the code today (verified on `origin/main` `e2b45c65e`, 2026-12-02)

| Item | Location | State |
|---|---|---|
| The notification | `src/Encina.Security.BreakTheGlass/Notifications/BreakTheGlassReviewedNotification.cs` (`ElevationId`, `TenantId`, `Scope`, `Outcome`, `ReviewedAtUtc`; no subject, no user, no justification) | Done, `sealed record ... : INotification` |
| The publication | `Services/DefaultBreakTheGlassService.cs:181` (`ReviewAsync` returns `PublishReviewedAsync`) and `:467-473` (published only when `BreakTheGlassOptions.PublishNotifications` is on, default `true`) | Done; a `Left` is returned to the reviewer |
| Re-publication on retry | `DefaultBreakTheGlassService.cs:402-405` (`IsInterruptedUnjustifiedRuling`): a retried `Unjustified` ruling whose revoke or publish failed returns success and publishes again | The issue says "a review is recorded once"; the record is, the publication is not (choice 4) |
| Outcome enum | `Model/BreakTheGlassReviewOutcome.cs` (`Justified = 0`, `Unjustified = 1`) | Done |
| Security event | `src/Encina.Compliance.BreachNotification/Model/SecurityEvent.cs` (`Id`, `EventType`, `Source`, `Description`, `OccurredAtUtc`, `UserId?`, `IpAddress?`, `AffectedEntityType?`, `AffectedEntityId?`, `Metadata?`) | Done; there is no tenant property, so the tenant travels in `Metadata` |
| Event types | `Model/SecurityEventType.cs` (`UnauthorizedAccess = 0` ... `InsiderThreat = 7`, `Custom = 8`) | Nine members, no emergency-access member |
| Detector | `Abstractions/IBreachDetector.cs`, `Detection/DefaultBreachDetector.cs` | `DetectAsync` returns `Right` always: a rule that returns `Left` or throws is logged and skipped inside the detector, so a detector `Left` can only come from a replaced `IBreachDetector` |
| Rules | `Abstractions/IBreachDetectionRule.cs`, `Detection/Rules/UnauthorizedAccessRule.cs` (matches every `UnauthorizedAccess` event, `High`) and three more | The built-in rules read `DateTimeOffset.UtcNow` directly; the new rule takes `TimeProvider` (`AGENTS.md` section 3) |
| Recording | `Abstractions/IBreachNotificationService.cs` `RecordBreachAsync(nature, severity, detectedByRule, estimatedAffectedSubjects, description, detectedByUserId?, tenantId?, moduleId?, ct)` (Marten event-sourced; each call creates a new `Guid`) | `BreachDetectionPipelineBehavior.cs` (`RecordBreachesAsync`) records every detected breach; `DetectAsync` alone records nothing and starts no 72-hour record |
| Registration | `ServiceCollectionExtensions.cs` `AddEncinaBreachNotification` (`TryAdd*`, rules by `TryAddEnumerable`) | Done; no break-the-glass reference anywhere in the package |
| Project references | `Encina.Compliance.BreachNotification.csproj` references `Encina`, `Encina.Caching`, `Encina.DomainModeling`, `Encina.Marten`; `Encina.Security.BreakTheGlass.csproj` references `Encina`, `Encina.Security.Audit`, `Encina.Tenancy`; nothing references BreachNotification | No cycle either way |
| Observability | `Diagnostics/BreachNotificationDiagnostics.cs` (`ActivitySource`/`Meter` named `Encina.Compliance.BreachNotification`; counter `breach.detected.total` incremented by `RecordBreachAsync`, `DefaultBreachNotificationService.cs:106`; `StartServiceOperation`) | The issue names `encina.breach.events_detected` and `encina.breach.detect`; they do not exist (choice 8) |
| EventIds | `ComplianceBreachNotification` 8700-8799 (`EventIdRanges.cs:318`); used 8700-8791 with gaps in code; 8792-8794 reserved by the merged #813 plan; 8795-8799 free (5 ids) | Exactly enough for this feature (choice 9) |
| Tenant signal | `src/Encina/Abstractions/MultiTenancyMarker.cs` (`IServiceProviderIsService.IsService(typeof(MultiTenancyMarker))`); there is no `ITenantContext` | The issue's `ITenantContext` row is read as this signal |

### Deviations from the issue text (each is a choice below or follows a binding rule)

- **The detector `Left` is rarely produced** (the default detector never returns one); the handler still passes any `Left` through unchanged (choice 7), and the recording step (choice 3) is where a store failure surfaces.
- **Detection alone does not start the 72-hour record**: choice 3 decides whether the handler also records the breach, as the pipeline behavior does.
- **A review can be published twice** (retry path above), so "exactly one security event" holds per publication, not across retries (choice 4).
- **Metric and span names** in the issue do not exist in the code (choice 8).
- **The issue's "project reference" is not free**: it puts `Encina.Security.BreakTheGlass`, `Encina.Security.Audit` and `Encina.Tenancy` in the restore graph of every BreachNotification user (choice 1).

### Scope per pull request (one worker issue = one PR, `AGENTS.md` section 11)

| PR | Phases | Content | Files | Lines (est.) |
|---|---|---|---|---|
| 1 | 1, 2, 3 | Handler, rule, enum member, registration, log messages, csproj reference, `PublicAPI.Unshipped.txt`, coverage manifest, changelog fragment, three unit test files, one guard test file (13 by name: `BreakTheGlassUnjustifiedReviewHandler.cs`, `UnjustifiedEmergencyAccessRule.cs`, `BreakTheGlassBreachDetectionExtensions.cs`, `SecurityEventType.cs`, `BreachNotificationLogMessages.cs`, `Encina.Compliance.BreachNotification.csproj`, `PublicAPI.Unshipped.txt`, `Encina.Compliance.BreachNotification.json`, `1964-break-the-glass-breach-detection.added.md`, handler, rule and registration unit tests, one guard test file) | 13 | ~1,100 |
| 2 | 4 | Package README and feature page (`docs-writer`), three justification files (integration, load, benchmark) | 5 | ~300 |

**Affected packages**: `Encina.Compliance.BreachNotification` (all code), `Encina.Security.BreakTheGlass` (read only: the notification type). Under the alternative of choice 1 a new package is added and the plan grows by one PR (the skeleton).

**Provider category**: none. The feature adds no provider-specific code, so the 10-database-provider rule of `AGENTS.md` section 5 does not apply; the breach record goes through the existing Marten service, which is event sourcing and outside the database matrix. No caching, transport, lock or validation matrix applies.

---

## Design Choices

<details>
<summary><strong>1. The project-reference direction: what the handler's home costs the BreachNotification restore graph</strong></summary>

The placement itself is not reopened: the issue comment "Settled by elimination (2026-10-17), no maintainer decision needed" fixes an opt-in `BreakTheGlassUnjustifiedReviewHandler` registered by `AddBreakTheGlassBreachDetection()` in `Encina.Compliance.BreachNotification`, and rejects the reverse direction (BreachNotification referenced from the break-the-glass package). What the comment does not weigh is the cost of the direction it chose: a compile reference from BreachNotification to BreakTheGlass. ADR-050's closed list has no BreakTheGlass row, so the reference is not a listed module requirement; it is an assembly dependency only.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — As the comment settled: handler, rule and extension in `Encina.Compliance.BreachNotification`, with a `ProjectReference` to `Encina.Security.BreakTheGlass`; inert until `AddBreakTheGlassBreachDetection()` is called** | Exactly the settled answer; no new package; the break-the-glass package stays free of any compliance dependency | Every BreachNotification user restores `Encina.Security.BreakTheGlass`, `Encina.Security.Audit` and `Encina.Tenancy` (assemblies only; nothing is registered, nothing runs) |
| **B — Keep the settled answer's behaviour but place the three types in a new package `Encina.Compliance.BreachNotification.BreakTheGlass` that references both packages** | Users of either package pay nothing for the other | A new package (csproj, slnx entry, two `PublicAPI` files, manifest, README) and one more PR; the registration method is no longer in `Encina.Compliance.BreachNotification` as the comment names it |
| **C — A conditional `ProjectReference` or reflection on the notification type** | No hard dependency | The notification type is needed at compile time by `INotificationHandler<T>`; reflection-based registration is untestable and brittle |

### Chosen Option: **A — The settled placement with a project reference** (recommended, pending the maintainer)

### Rationale

A is recommended because the issue comment settled it and the extra assemblies are the only cost: no service is registered unless the extension is called, so the behaviour stays opt-in (`AGENTS.md` section 1). B wins if the maintainer weighs the restore graph of every BreachNotification user above one more package. C is rejected: it cannot satisfy the compile-time interface.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. The security event type</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — A new member `UnjustifiedEmergencyAccess = 9` appended after `Custom`** | Names the fact; only the new rule matches, so one event yields one finding; rule, metric tags and reports can tell it from an attack | A public enum change (PublicAPI line, README table); persisted values of the existing members are unchanged |
| **B — Reuse `UnauthorizedAccess`** | No enum change | `UnauthorizedAccessRule` matches every such event, so one review yields two findings (the existing rule and the new one) and two breach records; the new rule cannot tell its event apart without a metadata check |
| **C — `Custom` with a `Metadata` discriminator** | No enum change; `Custom` is documented for application-specific events | Stringly typed; every consumer must know the key; reports show `Custom` |

### Chosen Option: **A — A new enum member** (recommended, pending the maintainer)

### Rationale

A wins because exactly one finding per unjustified review is an acceptance criterion and only a dedicated type keeps the built-in rules from also matching; the project is pre-1.0 and additive enum members are free (`AGENTS.md` section 1). B wins where the maintainer wants no public API change and accepts a second finding; C wins where the type must stay application-defined.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. What the handler does with the detected breaches</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — Detect only: call `DetectAsync`, log the finding, return `Right` (the handler then increments `BreachesDetectedTotal` itself per finding, because only `RecordBreachAsync` does it today)** | Literal reading of the issue; no dependency on the Marten service | The finding is lost: `DetectAsync` records nothing, no breach case and no 72-hour record exist, so the evidence chain the issue wants stops at a log line |
| **B — Detect and record each `PotentialBreach` through `IBreachNotificationService.RecordBreachAsync`, as `BreachDetectionPipelineBehavior` does; tenant passed as `tenantId`; a `Left` from recording fails the handler after every finding has been attempted** | The Art. 33(5) documentation and the 72-hour deadline monitor see the breach; same behaviour as the pipeline behavior; the first `Left` is returned unchanged | Needs the Marten aggregate registration (the same one `AddEncinaBreachNotification` already needs); each publication writes an event stream |
| **C — Detect, record, and also publish a `BreachDetectedNotification`** | Downstream handlers react at once | `BreachDetectedNotification` is declared (`Notifications/BreachDetectedNotification.cs`) and listed in `PublicAPI`, but no code in `src/` constructs or publishes it today (`BreachDeadlineMonitorService.cs:180,196` publishes `DeadlineWarningNotification`), so this handler would be the first publisher and would define when it is raised |

### Chosen Option: **B — Detect and record** (recommended, pending the maintainer)

### Rationale

B wins because the issue's own motivation is that an unjustified access "may be a personal-data breach under Art. 33" and the evidence chain must not stop at the review; only recording gives the controller a case, a deadline and an audit trail. A wins where the maintainer wants the library to stay a detector feed and leave the case to the application (it then increments `breach.detected.total` itself); under A, nothing is audited by this feature (cross-cutting row 12).

Under B, a `Left` from recording is returned unchanged after every finding has been attempted; under A there is no recording step, so only a detector `Left` can fail the handler.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. A re-delivered review must not raise two events</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — At-least-once, documented: the handler is stateless; one publication gives one event and, per finding, one record; a retried ruling can give a second record, which over-reports** | No state, no lookup, no new failure mode; matches the sweeper's documented over-reporting in the #1244 plan (choice 6: "a duplicate expiry entry after a crash is possible and over-reports"); a second record is closable and never hides a breach | The register can hold two rows for one elevation after a failed publish and a retry |
| **B — Look up before recording: search the breach read models for a case that carries the elevation id (the id goes in the case `description`) and skip when found** | One row per elevation | `GetBreachesByTenantAsync` is a full scan per tenant and a null tenant has no query; a read-then-write race remains; the description becomes a lookup key |
| **C — A host-local cache of elevation ids with a time-to-live** | Cheap | Lost on restart and not shared across hosts: it hides the duplicate only some of the time |

### Chosen Option: **A — At-least-once, documented** (recommended, pending the maintainer)

### Rationale

A wins because duplicates here are over-reports of a real access, the cheaper failure for a breach register, and the only deterministic alternative (B) adds a scan and a race. B wins if the maintainer wants a one-row-per-elevation register (for example an authority-facing count). The test plan pins the chosen behaviour either way (a retried publication, one and two records).

**Class:** Dilemma

</details>

<details>
<summary><strong>5. The detection rule: severity and configurability</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — One built-in rule `UnjustifiedEmergencyAccessRule`, fixed severity `High`, matches only the new event type, description names the scope; registered by `AddBreakTheGlassBreachDetection()` only (not by `AddEncinaBreachNotification`)** | Same shape as `UnauthorizedAccessRule`; opt-in; nothing to configure or validate | The severity cannot be tuned per scope |
| **B — The same rule with severity read from a new options class (per scope)** | An application can rate a low-risk scope `Medium` | A new options class, validator and DI wiring for a value the regulation does not parameterise; more files than the 15-file limit leaves room for |
| **C — A rule that always returns `Critical`** | Most conservative | Over-escalates every review; `AutoNotifyOnHighSeverity` and subject notification (Art. 34 high-risk threshold) fire for all |

### Chosen Option: **A — One built-in rule, fixed `High`** (recommended, pending the maintainer)

### Rationale

A wins because an unauthorised disclosure of health data to a person who was not entitled to it is `High` under the module's own severity convention (`UnauthorizedAccessRule`), and the assessment of Art. 34 risk stays with `AssessBreachAsync`, which can still change the severity. B wins where the maintainer expects scopes of very different sensitivity; C where policy treats any health-data disclosure as the top level.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Registration completeness: the extension registers what the handler resolves</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — `AddBreakTheGlassBreachDetection()` calls `AddEncinaBreachNotification()` (idempotent: `TryAdd*` and `TryAddEnumerable`) and then adds the handler and the rule with `TryAddEnumerable`; the Marten aggregate repository stays the application's call, as for `AddEncinaBreachNotification`** | Order-independent; a missing `IBreachDetector` or `TimeProvider` cannot happen; satisfies the registration-completeness rule | The extension also adds the pipeline behavior and built-in rules if the application had not called `AddEncinaBreachNotification` (it would, in every supported setup) |
| **B — The extension adds only the handler and the rule and relies on the application's `AddEncinaBreachNotification` call** | Smallest surface | A missing call fails at the first review with a resolution error, not at startup; violates the rule |

### Chosen Option: **A — Call `AddEncinaBreachNotification()` first**

### Rationale

`AddEncinaBreachNotification` uses only `TryAdd*`, so calling it again changes nothing, and the extension then meets the rule that a registration method registers every dependency it resolves. The handler is registered `Transient` as `INotificationHandler<BreakTheGlassReviewedNotification>` with `TryAddEnumerable` (distinct implementation type per service type; the service type is the closed generic, never the open one), because it takes the scoped `IBreachNotificationService` and the container must not resolve a scoped service from a singleton. The break-the-glass package needs no registration here: the notification is published only when `AddEncinaBreakTheGlass` is on. A DI test builds the provider with `ValidateOnBuild` and `ValidateScopes`, in both call orders.

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (registration completeness: a registration method registers every dependency it resolves, proven by a DI test with `ValidateOnBuild` and `ValidateScopes`; a database store must win in any order); `src/Encina.Compliance.BreachNotification/ServiceCollectionExtensions.cs` (`AddEncinaBreachNotification` is `TryAdd*` only)

</details>

<details>
<summary><strong>7. Errors, logging and the content the event must never carry</strong></summary>

This row holds under every option of choices 2 to 5 and 11: it fixes only what no option may change.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — Any `Left` from the detector (and, where the handler records, from the service) is returned unchanged with its own code and ADR-062 category; cancellation propagates; an exception is not caught; logs carry only the error code through `GetCode()` or `ex.ForLogging()`; the event and the logs carry no subject id, user id, justification or note (the notification has none)** | Meets the acceptance criteria; `ReviewAsync` reports the failure; no message text in logs | The handler cannot add a break-the-glass-specific code (none is needed) |
| **B — Swallow a detector `Left` and log it** | The review never fails because of breach detection | Violates the rule that background `Left` values are never swallowed |
| **C — Wrap every failure in a new `breach.break_the_glass_failed` code** | A specific code | Hides the cause category (a store failure is `Internal`, ADR-062) behind a new code the caller must learn |

### Chosen Option: **A — Errors unchanged, no personal data**

### Rationale

Only A complies with the rule that a `Left` in background infrastructure fails the operation visibly and with the rule that `EncinaError.Message` never reaches logs. A missing tenant is not an error: `TenantId` is nullable, so the tenant key is simply absent (R3 does not apply), and no tenant-qualified key is built, so the reserved `default` segment does not apply.

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (errors are never swallowed in background infrastructure; `EncinaError.Message` never reaches logs; Railway Oriented Programming); `docs/architecture/adr/062-error-category-contract.md`; issue #1964 acceptance criteria ("carries the tenant and the elevation id, never the subject id or the justification", "a detector `Left` fails the handler and is reported by `ReviewAsync`")

</details>

<details>
<summary><strong>8. Observability: the existing activity, counters and tenant attribute; the issue's names do not exist</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — Reuse the existing activity source and counters; start one activity per handled review (`BreachNotificationDiagnostics.StartServiceOperation`); set `encina.tenant_id` on it only when `MultiTenancyMarker` is registered (resolved once through `IServiceProviderIsService`)** | No new instrument; follows ADR-054 D4; no subject data | Departs from the issue's Observability table, whose names do not exist |
| **B — Add a counter and a span with the issue's names (`encina.breach.events_detected`, `encina.breach.detect`)** | Matches the issue text | Two new instruments duplicating existing ones; names outside the module's `breach.*` convention |

### Chosen Option: **A — Reuse what exists**

### Rationale

A search of `src/` finds neither `encina.breach.events_detected` nor `encina.breach.detect`; the module has `breach.detected.total` (tags `breach.severity`, `breach.detection_rule`), `StartServiceOperation` and the source `Encina.Compliance.BreachNotification`, and the issue's names were written without the code. Which code increments the counter (the service or, in the detect-only option of choice 3, the handler) belongs to choice 3 and does not change this row.

**Class:** Settled
**Settled by:** `docs/architecture/adr/054-observability-conventions-and-trace-propagation.md` D4 (tenant attribute only when multi-tenancy is on, the rule of SPEC-002 AC-044); `src/Encina.Compliance.BreachNotification/Diagnostics/BreachNotificationDiagnostics.cs` (existing instruments and the `breach.*` convention; the two issue names are absent from `src/`)

</details>

<details>
<summary><strong>9. EventIds: ids 8795-8799 inside the registered range (8792-8794 belong to #813)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — Pack ids 8795-8799 (five messages) into the tail of the registered range `ComplianceBreachNotification` 8700-8799, as a block "break-the-glass integration" in `BreachNotificationLogMessages.cs`** | No range or claims change; no `AssemblyRanges` row to add (the assembly is mapped); sequential and packed; the range moves to 51300-51399 with #4007 SC-5 and takes these ids with it | Uses the last five ids: the range has no free id left afterwards, so the next feature of the package needs a block in the 10000+ zone |
| **B — A new claim in the 10000+ zone** | Leaves the tail free | A claim for five messages while the range has room; the registry rule applies to new blocks |

### Chosen Option: **A — The last five ids of the registered range**

### Rationale

In code the highest id in use is 8791 (used: 8700-8707, 8710-8714, 8720-8721, 8723-8724, 8726, 8730-8736, 8740-8747, 8750-8751, 8760-8763, 8770-8773, 8780-8781, 8783-8791). The merged plan of #813 (`docs/plans/breach-authority-threshold-implementation-plan-813.md`, lines 334 and 346-354, also cited by `breach-notifier-channels-implementation-plan-1242.md`) reserves 8792-8794 in the same range, so this plan takes 8795-8799; a search of `docs/plans/*.md` for ids 8780-8799 finds no other claim. Messages (all `[LoggerMessage]`, error code or exception type only): 8795 review ignored (justified, Debug), 8796 findings evaluated or recorded (Information, count), 8797 detector returned `Left` (Warning, error code), 8798 recording returned `Left` (Warning, error code; only where the handler records, choice 3), 8799 detection skipped because `EnforcementMode` is `Disabled` (Warning, the explicit logged opt-out; only under option A of choice 11). Five ids are enough under every option of choices 3 and 11. If #813 lands first the numbers are as written; if this plan lands first, #813 keeps 8792-8794 and nothing collides. If the briefing finds either assumption changed, the fallback is a claim in the 10000+ zone per `docs/engineering/eventid-block-registry.md`.

**Class:** Settled
**Settled by:** `AGENTS.md` section 7 (EventIds inside the package's registered range, packed sequentially; the 10000+ zone is for new blocks); `src/Encina/Diagnostics/EventIdRanges.cs:317-318`; `docs/plans/breach-authority-threshold-implementation-plan-813.md` (8792-8794); `docs/engineering/eventid-block-registry.md` (range registered, move to 51300-51399)

</details>

<details>
<summary><strong>10. Fail-safe wiring for a replaced detector</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — The handler depends on `IBreachDetector` and `IBreachNotificationService`, not on `DefaultBreachDetector`, so an application's own implementation wins** | Provider and service coherence; testable with substitutes | None |
| **B — The handler instantiates the default detector** | Fewer constructor parameters | Ignores the application's detector; untestable |

### Chosen Option: **A — Depend on the interfaces**

### Rationale

Every other consumer in the package (`BreachDetectionPipelineBehavior`) takes the interfaces, and a custom `IBreachDetector` is the only source of a detector `Left`.

**Class:** Trivial
**Settled by:** `src/Encina.Compliance.BreachNotification/BreachDetectionPipelineBehavior.cs` (constructor takes `IBreachDetector` and, where it records, `IBreachNotificationService`); `AGENTS.md` section 3 (provider coherence: abstractions, not implementations)

</details>

<details>
<summary><strong>11. The handler under `EnforcementMode = Disabled`</strong></summary>

`BreachNotificationOptions.EnforcementMode` is documented for the request pipeline (`Disabled` skips all breach detection there). Nothing documents what it means for a notification handler, and skipping drops the evidence of a possible Art. 33 breach.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — Honour `Disabled`: return `Right` without an event, with a Warning log (the explicit, logged opt-out) and no counter** | One switch turns breach detection off everywhere, as the pipeline behavior does; the opt-out is explicit (configuration) and logged | An application that disabled the request pipeline for load reasons also loses the break-the-glass evidence; the skipped review leaves no breach case |
| **B — Ignore the mode: the handler always detects** | The evidence of an unjustified emergency access is never dropped; matches "compliance gates fail closed" | A second switch is then needed to turn the integration off (do not call `AddBreakTheGlassBreachDetection()`), which is an opt-in anyway |

### Chosen Option: **B — Always detect** (recommended, pending the maintainer)

### Rationale

B is recommended because calling `AddBreakTheGlassBreachDetection()` is already the explicit opt-in, so a second implicit off-switch can only lose evidence of a possible breach (`AGENTS.md` section 3, fail closed; SPEC-002 DEC-006). A wins where the maintainer wants `Disabled` to mean "no breach detection" everywhere. `Warn` and `Block` behave alike in either option: the handler has no request to block. Under A the skip is logged by id 8799 and the handler also takes `IOptions<BreachNotificationOptions>`; under B neither is needed.

**Class:** Dilemma

</details>

<details>
<summary><strong>12. The fields of the event other than its type</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — `Source = "Encina.Security.BreakTheGlass"`; fixed `Description` naming only the scope; `AffectedEntityType = "BreakTheGlassElevation"`; `AffectedEntityId` = the elevation id; `Metadata` = `scope`, `elevationId` and `tenantId` only when non-null; `UserId` and `IpAddress` null; `OccurredAtUtc = ReviewedAtUtc`; `estimatedAffectedSubjects = 0` when recorded (unknown at detection, as the pipeline behavior passes)** | Exactly the issue's proposed event; no personal data; same convention as the pipeline behavior | The affected-subject count stays for `AssessBreachAsync` |
| **B — Put the reviewer or opener id in `UserId`** | Richer event | The notification carries neither id; forbidden by the acceptance criteria |

### Chosen Option: **A — The issue's event**

### Rationale

The fields are the issue's own text and hold under every option of choice 2 (only `EventType` varies there) and of choice 3. The scope is a configured, named scope (`DeclareScope`), not personal data.

**Class:** Trivial
**Settled by:** issue #1964 Proposed Solution ("affected entity `BreakTheGlassElevation` + elevation id, tenant, no subject id") and acceptance criteria; `src/Encina.Compliance.BreachNotification/BreachDetectionPipelineBehavior.cs` (`RecordBreachesAsync` passes `estimatedAffectedSubjects: 0`); `src/Encina.Security.BreakTheGlass/Notifications/BreakTheGlassReviewedNotification.cs` (no user or subject id)

</details>

---

## Implementation Phases

Two pull requests (table in the Summary). Phases 1 to 3 are PR-1, Phase 4 is PR-2.

### Phase 1: Event type, rule and log messages (PR-1)

<details>
<summary>Tasks</summary>

1. `Model/SecurityEventType.cs` (modified): append `UnjustifiedEmergencyAccess = 9` with XML docs (health-data access without entitlement ruled unjustified by a second person; Art. 33(1)); no existing value changes (choice 2).
2. `Detection/Rules/UnjustifiedEmergencyAccessRule.cs` (new, `public sealed class UnjustifiedEmergencyAccessRule : IBreachDetectionRule`): `Name => "UnjustifiedEmergencyAccess"`; `EvaluateAsync` returns `None` for other types and `Some(PotentialBreach)` with `Severity = BreachSeverity.High`, a `Description` that names `securityEvent.Metadata["scope"]` when present, `DetectedAtUtc = _timeProvider.GetUtcNow()`, and `RecommendedActions` (review the access log of the elevation, ask the treating professional for the clinical reason, assess Art. 34 risk with `AssessBreachAsync`). Constructor `(TimeProvider timeProvider)`, guarded (the rule never logs, so it takes no logger); the file sits in `Detection/Rules/` with the namespace `Encina.Compliance.BreachNotification.Detection.Rules`, beside the other rules, so the folder and namespace agree (IDE0130).
3. `Diagnostics/BreachNotificationLogMessages.cs` (modified): up to five `[LoggerMessage]` methods 8795-8799 (choice 9); the remarks table gets the row `8795-8799 Break-the-glass integration` (8792-8794 stay with #813); the block "Service operations (8780-8799)" comment is amended to 8780-8794.
4. `PublicAPI.Unshipped.txt` lines for the enum member and the rule (written by `mechanical-fixer`, which also owns the changelog fragment and the manifest).

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina issue #1964, plan docs/plans/break-the-glass-breach-detection-implementation-plan-1964.md, Phase 1 (choices 2, 5, 9). Package src/Encina.Compliance.BreachNotification, worktree given by the orchestrator.
TASK: Append SecurityEventType.UnjustifiedEmergencyAccess = 9; add UnjustifiedEmergencyAccessRule (High severity, matches only that type, TimeProvider for DetectedAtUtc); add log messages 8795-8799 inside the registered range ComplianceBreachNotification (8700-8799).
KEY RULES: time from TimeProvider, never DateTime.UtcNow; no EncinaError.Message or exception message in logs (error code or ex.ForLogging()); XML docs on every public member; no [Obsolete]; PublicAPI.Unshipped.txt lines for each new public symbol; zero warnings; ids sequential inside 8795-8799 (8792-8794 belong to #813), no new EventIdRanges field.
REFERENCE FILES: src/Encina.Compliance.BreachNotification/Detection/Rules/UnauthorizedAccessRule.cs, Model/SecurityEventType.cs, Diagnostics/BreachNotificationLogMessages.cs, src/Encina/Diagnostics/EventIdRanges.cs
```

</details>

### Phase 2: The handler and its registration (PR-1)

<details>
<summary>Tasks</summary>

1. `Encina.Compliance.BreachNotification.csproj` (modified): `ProjectReference` to `..\Encina.Security.BreakTheGlass\Encina.Security.BreakTheGlass.csproj` (choice 1).
2. `BreakTheGlass/BreakTheGlassUnjustifiedReviewHandler.cs` (new, namespace `Encina.Compliance.BreachNotification.BreakTheGlass`, `public sealed class ... : INotificationHandler<BreakTheGlassReviewedNotification>`): `Task<Either<EncinaError, Unit>> Handle(BreakTheGlassReviewedNotification notification, CancellationToken cancellationToken)`; constructor `(IBreachDetector detector, IBreachNotificationService breachService, IServiceProviderIsService serviceProviderIsService, ILogger<BreakTheGlassUnjustifiedReviewHandler> logger)` at the recommended options of choices 3 and 11 (option A of choice 11 adds `IOptions<BreachNotificationOptions>`), every parameter guarded. Flow: null-guard; `Outcome != Unjustified` returns `Right(unit)` (log 8795); build the event (choice 12), start the activity (choice 8), call `DetectAsync`; a `Left` is logged by code (8797) and returned unchanged; each finding goes to `RecordBreachAsync(nature: breach.Description, severity: breach.Severity, detectedByRule: breach.DetectionRuleName, estimatedAffectedSubjects: 0, description: <fixed text naming the scope>, tenantId: notification.TenantId)`; every finding is attempted, the first `Left` is logged (8798) and returned, otherwise log 8796 and return `Right(unit)`.
3. `BreakTheGlassBreachDetectionExtensions.cs` (new, at the package root so the folder matches the namespace, `public static class`, namespace `Encina.Compliance.BreachNotification`): `IServiceCollection AddBreakTheGlassBreachDetection(this IServiceCollection services)`; `ArgumentNullException.ThrowIfNull`; calls `AddEncinaBreachNotification()`, then `TryAddEnumerable(ServiceDescriptor.Transient<INotificationHandler<BreakTheGlassReviewedNotification>, BreakTheGlassUnjustifiedReviewHandler>())` and `TryAddEnumerable(ServiceDescriptor.Singleton<IBreachDetectionRule, UnjustifiedEmergencyAccessRule>())`; returns `services` (choice 6). Public constructors only where a public type needs one (the Microsoft DI trap on internal classes does not arise: both new types are public).
4. `PublicAPI.Unshipped.txt` lines (by `mechanical-fixer`).

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Encina issue #1964, plan docs/plans/break-the-glass-breach-detection-implementation-plan-1964.md, Phase 2 (choices 1, 3, 4, 6, 7, 8, 10, 11, 12). Phase 1 is in the same PR.
TASK: Add the project reference, BreakTheGlassUnjustifiedReviewHandler and AddBreakTheGlassBreachDetection.
KEY RULES: a Left from IBreachDetector or IBreachNotificationService is returned unchanged and never swallowed (AGENTS.md section 3); the SecurityEvent carries the elevation id and tenant only (no subject id, user ids, justification or note); tenantId metadata key absent when the tenant is null; no EncinaError.Message in logs; cancellation propagates; the handler is Transient (it takes a scoped service); TryAddEnumerable with the closed generic service type; AddBreakTheGlassBreachDetection is idempotent and order-independent with AddEncinaBreachNotification; encina.tenant_id attribute only when MultiTenancyMarker is registered.
REFERENCE FILES: src/Encina.Compliance.BreachNotification/BreachDetectionPipelineBehavior.cs (RecordBreachesAsync), ServiceCollectionExtensions.cs, src/Encina.Security.BreakTheGlass/Notifications/BreakTheGlassReviewedNotification.cs, src/Encina/Abstractions/INotificationHandler.cs, src/Encina/Abstractions/MultiTenancyMarker.cs, src/Encina.Compliance.BreachNotification/Diagnostics/BreachNotificationDiagnostics.cs
```

</details>

### Phase 3: Testing (PR-1)

<details>
<summary>Tasks</summary>

Real package code is executed in every test (no reflection-only tests). Under choices 2 to 5 and 11 at their recommended options:

1. `tests/Encina.UnitTests/Compliance/BreachNotification/BreakTheGlassUnjustifiedReviewHandlerTests.cs` (new): `Justified` calls neither the detector nor the service; `Unjustified` submits exactly one `SecurityEvent` with `EventType = UnjustifiedEmergencyAccess`, `AffectedEntityType = "BreakTheGlassElevation"`, the elevation id, the tenant in `Metadata`, `UserId` and `IpAddress` null, and no justification or note anywhere in the event; null tenant leaves the `tenantId` key out; `EnforcementMode = Disabled` does not stop the handler (choice 11, recommended option B; under option A the test asserts the skip and the logged opt-out); a detector `Left` is returned with the same code and category; a recording `Left` is returned after every finding was attempted; two findings are both recorded; an exception from the detector is not caught; a cancelled token propagates; a retried publication of the same notification records twice (pins choice 4); the activity carries `encina.tenant_id` only when `MultiTenancyMarker` is registered.
2. `tests/Encina.UnitTests/Compliance/BreachNotification/UnjustifiedEmergencyAccessRuleTests.cs` (new): matches only the new type, `High`, scope named in the description, `DetectedAtUtc` from a fake `TimeProvider`, `None` for every other `SecurityEventType` (a theory over the enum values).
3. `tests/Encina.UnitTests/Compliance/BreachNotification/BreakTheGlassBreachDetectionRegistrationTests.cs` (new): builds the provider with `ValidateOnBuild` and `ValidateScopes` (the Marten repository replaced by a substitute) in both orders with `AddEncinaBreachNotification`; one handler and one rule after two calls; a pre-registered `IBreachDetector` wins; an end-to-end publication through the real dispatcher (`IEncina.Publish` of a `BreakTheGlassReviewedNotification`) with the real `DefaultBreachDetector` and the new rule produces exactly one recorded finding for `Unjustified`, none for `Justified`, and a failing service makes `Publish` return `Left`.
4. `tests/Encina.GuardTests/Compliance/BreachNotification/BreakTheGlassBreachDetectionGuardTests.cs` (new): null for every constructor parameter of the handler (four) and of the rule (one); `Handle(null, ...)`; `EvaluateAsync(null, ...)`; `AddBreakTheGlassBreachDetection(null)`; no null-accepting parameters exist, so no valid-result test is needed.
5. The existing enum-dependent tests (`DetectionRulesTests`) are re-run; any test that enumerates `SecurityEventType` is updated in this PR.
6. `.github/coverage-manifest/Encina.Compliance.BreachNotification.json`: per-file targets below (by `mechanical-fixer`).

Manifest today (`.github/coverage-manifest/Encina.Compliance.BreachNotification.json`): package targets unit 70, guard 20, contract 15, property 15 (no integration target); `Model/SecurityEventType.cs` has `defaultTests: ["unit"]` and no per-file `targets`; `Diagnostics/BreachNotificationLogMessages.cs` has `defaultTests: []` (rule `*LogMessages.cs`, "Source-generated [LoggerMessage] delegates"); `ServiceCollectionExtensions.cs` and `Detection/Rules/UnauthorizedAccessRule.cs` have `defaultTests: ["unit","guard"]`. None of the touched files has a per-file `targets` entry yet, so PR-1 adds the entries below and measures them; no target is lowered. Measured coverage of the new files is reported in PR-1.

Per-file per-flag targets (reachable by the tests of this PR; guard counts only `Encina.GuardTests`):

| File | Unit | Guard | Contract | Property | Integration | Justification |
|---|---:|---:|---:|---:|---:|---|
| `BreakTheGlass/BreakTheGlassUnjustifiedReviewHandler.cs` | 95 | 30 | 0 | 0 | 0 | Unit tests drive every branch; guard tests reach the constructor and `Handle` null checks; contract and property add no behaviour of their own (no new public interface, no complex invariant); the handler is in-process (integration justified in Phase 4) |
| `Detection/Rules/UnjustifiedEmergencyAccessRule.cs` | 100 | 35 | 0 | 0 | 0 | Two branches, both asserted; guard tests reach the constructor and `EvaluateAsync` checks |
| `BreakTheGlassBreachDetectionExtensions.cs` | 100 | 35 | 0 | 0 | 0 | The DI tests execute the method in both orders; the guard test reaches its null check |
| `Model/SecurityEventType.cs` | 0 | 0 | 0 | 0 | 0 | An enum has no executable lines; the new member is exercised through the rule and handler tests |
| `Diagnostics/BreachNotificationLogMessages.cs` | 0 | 0 | 0 | 0 | 0 | Source-generated delegates with no coverable lines of their own (the manifest has `defaultTests: []` for it); the new methods run in the handler tests but are not a measurable target, and a guard test cannot reach generated methods |

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Encina issue #1964, plan docs/plans/break-the-glass-breach-detection-implementation-plan-1964.md, Phase 3. Phases 1 and 2 are in the same PR.
TASK: Write the unit, DI and guard tests listed in the plan and run them; measure per-flag coverage of the new files and report it against the targets.
KEY RULES: tests execute real code (real DefaultBreachDetector, real rule, real dispatcher for the end-to-end test; substitutes only for IBreachNotificationService and the Marten repository); AAA; Shouldly through Encina.Testing.Shouldly; FakeTimeProvider; no Thread.Sleep; DI test with ValidateOnBuild and ValidateScopes in both registration orders; guard tests only in tests/Encina.GuardTests; run dotnet test per project, then the CRAP check of AGENTS.md section 9.
REFERENCE FILES: tests/Encina.UnitTests/Compliance/BreachNotification/ServiceCollectionExtensionsTests.cs, DetectionRulesTests.cs, BreachDetectionPipelineBehaviorTests.cs, tests/Encina.GuardTests/Compliance/BreachNotification/DetectionRuleGuardTests.cs
```

</details>

### Phase 4: Documentation and finalization (PR-2)

<details>
<summary>Tasks</summary>

1. `src/Encina.Compliance.BreachNotification/README.md` and `docs/features/breach-notification.md` (modified by `docs-writer`): a "Break-the-glass integration" section with the snippet of the issue, what the event contains and does not, the at-least-once note of choice 4, the Spain/EU scope sentence and the Art. 33/34 mapping; no hand-typed coverage figures.
2. `tests/Encina.IntegrationTests/Compliance/BreachNotification/BreakTheGlassBreachDetection.md`, `tests/Encina.LoadTests/Compliance/BreachNotification/BreakTheGlassBreachDetection.md`, `tests/Encina.BenchmarkTests/Compliance/BreachNotification/BreakTheGlassBreachDetection.md` (new, by `docs-writer`): the justification format of `AGENTS.md` section 9 (integration: the handler is in-process and its only external dependency, the Marten service, is covered by the existing BreachNotification integration suite; load: one invocation per review, a human action; benchmark: not a hot path).
3. The changelog fragment `changelog.d/1964-break-the-glass-breach-detection.added.md` is part of PR-1 (written by `mechanical-fixer`).
4. No ADR (no new architectural decision beyond the cited ones), no ROADMAP change, no `docs/INVENTORY.md` change (no new package under the recommended choice 1).
5. Verification: `dotnet build --configuration Release` with 0 warnings and `dotnet test` of the unit and guard projects; every flag reaches the targets of Phase 3.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: Encina issue #1964, plan docs/plans/break-the-glass-breach-detection-implementation-plan-1964.md, Phase 4 (PR-2, after PR-1 is merged).
TASK: Document the integration and add the three justification files.
KEY RULES: follow .claude/skills/encina-docs/SKILL.md; English only; Spain and EU scope stated; never type coverage figures by hand; justification files use the AGENTS.md section 9 format (Status, Justification, Adequate Coverage from Other Test Types, Recommended Alternative, Related Files, Date, Issue); every identifier named exists in src/.
REFERENCE FILES: src/Encina.Compliance.BreachNotification/README.md, docs/features/breach-notification.md, docs/plans/break-the-glass-implementation-plan-1244.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard | Relevance |
|----------|-----------|
| GDPR Art. 4(12), Art. 9 | Disclosure of health data to an unentitled person is a personal-data breach of special-category data |
| GDPR Art. 33(1), 33(5) | 72-hour notification from awareness; documentation of every breach, including those not notified |
| GDPR Art. 34 | Communication to the data subject when the risk is high (assessed after recording, `AssessBreachAsync`) |
| SPEC-002 (EU regulatory readiness), DEC-006 | Compliance gates fail closed; scope is Spain and the EU only |
| ADR-050, ADR-053, ADR-054, ADR-062 | Module requirements (none added), ROP, observability and tenant attribute, error categories (detector and store `Left` pass through; store failure is `Internal`) |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `BreakTheGlassReviewedNotification` | `Encina.Security.BreakTheGlass/Notifications/` | The trigger |
| `INotificationHandler<T>`, dispatcher fail-fast | `src/Encina/Abstractions/INotificationHandler.cs`, `Dispatchers/Encina.NotificationDispatcher.cs` | A handler `Left` makes `Publish` return `Left`, so `ReviewAsync` reports it |
| `IBreachDetector`, `IBreachDetectionRule` | `Encina.Compliance.BreachNotification/Abstractions/` | Evaluation |
| `IBreachNotificationService.RecordBreachAsync` | same | The breach case and 72-hour record (choice 3) |
| `BreachNotificationDiagnostics`, `BreachNotificationLogMessages` | `Diagnostics/` | Activity, counters, ids 8795-8799 |
| `MultiTenancyMarker` | `src/Encina/Abstractions/` | Tenant attribute gate |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Compliance.BreachNotification` | 8795-8799 (inside `ComplianceBreachNotification` 8700-8799; 8792-8794 belong to #813) | No registry claim and no `AssemblyRanges` row needed; the range moves to 51300-51399 with #4007 SC-5 |

### Estimated File Count

| Category | Files |
|----------|------:|
| Production (handler, rule, extension, enum, log messages, csproj) | 6 |
| `PublicAPI.Unshipped.txt`, coverage manifest, changelog fragment | 3 |
| Tests (3 unit, 1 guard) | 4 |
| Documentation and justifications (PR-2) | 5 |
| **Total** | **18** (13 in PR-1, 5 in PR-2) |

---

## Combined AI Agent Prompts

<details>
<summary>Combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina (pre-1.0, .NET 10, C# 14). Issue #1964: when a break-the-glass review (#1244) is Unjustified, raise a BreachNotification SecurityEvent. Package: src/Encina.Compliance.BreachNotification (new folder BreakTheGlass/), reading BreakTheGlassReviewedNotification from src/Encina.Security.BreakTheGlass.

IMPLEMENTATION OVERVIEW: (1) append SecurityEventType.UnjustifiedEmergencyAccess = 9, add UnjustifiedEmergencyAccessRule (High) and log messages 8795-8799 (8792-8794 belong to #813); (2) add the project reference, BreakTheGlassUnjustifiedReviewHandler (INotificationHandler<BreakTheGlassReviewedNotification>) and AddBreakTheGlassBreachDetection(); (3) unit, DI and guard tests and the coverage manifest targets; (4) docs and justification files in a second PR.

KEY PATTERNS: opt-in (nothing registered until AddBreakTheGlassBreachDetection); ROP, a Left from the detector or the service is returned unchanged and fails Publish and so ReviewAsync; the event carries elevation id and tenant only (no subject id, user ids, justification); tenantId metadata absent when null; TimeProvider, never DateTime.UtcNow; no EncinaError.Message in logs, error code or ex.ForLogging(); handler Transient with a closed-generic TryAddEnumerable; AddBreakTheGlassBreachDetection calls AddEncinaBreachNotification first (idempotent); DI tests with ValidateOnBuild and ValidateScopes in both orders; recommended options of the Dilemmas apply until the maintainer answers (choices 1 to 5).

REFERENCE FILES: docs/plans/break-the-glass-breach-detection-implementation-plan-1964.md, docs/plans/break-the-glass-implementation-plan-1244.md, src/Encina.Compliance.BreachNotification/BreachDetectionPipelineBehavior.cs, src/Encina.Compliance.BreachNotification/Detection/Rules/UnauthorizedAccessRule.cs, src/Encina.Compliance.BreachNotification/ServiceCollectionExtensions.cs, src/Encina.Security.BreakTheGlass/Services/DefaultBreakTheGlassService.cs
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | No read path; a cached finding would hide a breach |
| 2 | OpenTelemetry | ✅ | Choice 8: existing activity source and `breach.detected.total`; `encina.tenant_id` only when multi-tenancy is on; the issue's two metric and span names do not exist |
| 3 | Structured Logging | ✅ | Choice 9: ids 8795-8799 in the registered range (8792-8794 are #813's) |
| 4 | Health Checks | ❌ | No new checkable dependency (the Marten service is already covered by `BreachNotificationHealthCheck`) |
| 5 | Validation | ❌ | The input is a library notification, not user input; guards cover null |
| 6 | Resilience | ❌ | In-process; the Marten calls of `RecordBreachAsync` are decorated by the opt-in Marten resilience (#764), not here |
| 7 | Distributed Locks | ❌ | One handler invocation per publication; no shared mutable state |
| 8 | Transactions | ❌ | Each `RecordBreachAsync` is its own aggregate save; no cross-aggregate atomicity needed |
| 9 | Idempotency | ✅ | Choice 4: the retry path republishes; the recommended at-least-once behaviour is documented and pinned by a test (the issue's "recorded once" holds for the review, not the publication) |
| 10 | Multi-Tenancy | ✅ | The elevation's tenant goes to `Metadata` and `RecordBreachAsync(tenantId)`; absent when null; no tenant-qualified key, so the reserved `default` segment does not apply |
| 11 | Module Isolation | ❌ | No module scoping required by SPEC-002 for this link |
| 12 | Audit Trail | ✅ | Under the recommended choice 3 the event-sourced breach stream is the audit trail; no `OperationAuditEntry` is written (the break-the-glass review itself is audited by #1244, and the operation audit that ADR-050 lists for BreachNotification is written by the breach service's own operations, not by this handler); under detect-only (choice 3 option A) this row becomes ❌ |

---

## Prerequisites & Dependencies

| Prerequisite | State | Effect |
|--------------|-------|--------|
| #1244 break-the-glass (notification and publication) | Merged; `BreakTheGlassReviewedNotification` and `ReviewAsync` publication on `main` | PR-1 builds alone |
| Marten aggregate registration (`AddBreachNotificationAggregates`) | Application's call, as for `AddEncinaBreachNotification` | Needed for recording (choice 3) |
| #4007 SC-3 / SC-5 EventId moves | Open | The ids move with their ranges; no action here |
| Changelog fragment, PublicAPI lines, manifest | Written by `mechanical-fixer` | Part of PR-1 |

### Risks

| Risk | Mitigation |
|------|-----------|
| An application scans the BreachNotification assembly with the handler scanner, registering the handler without the extension | The scanner (`MediatorAssemblyScanner`) registers every handler in a scanned assembly; the README states that the assembly must not be scanned for handlers, and the DI test pins the opt-in registration |
| Detection and recording run inside `ReviewAsync` | A failing handler makes the reviewer's call return `Left` after the review and the revoke are stored; the retry path is designed for that (`IsInterruptedUnjustifiedRuling`); choice 4 covers the duplicate |
| The enum member changes a persisted shape | Appended as value 9; existing values keep their numbers; persisted breach events do not store `SecurityEventType` (verified when briefed) |

---

## Next Steps

1. Commit this plan, open its pull request and link it from #1964.
2. When #1964 is picked up, re-check the choices against today's code, then ask the maintainer the Dilemmas (choices 1, 2, 3, 4, 5 and 11); the recommended options are the default.
3. Brief PR-1 (Phases 1 to 3 and the changelog fragment, 13 files), then PR-2 (documentation and justification files). If the maintainer picks option B of choice 1, add a skeleton PR for the new package first.

# Implementation Plan: The Module Id on Request Telemetry (One Helper, Tag Only When `ModuleId` Is Set)

> **Issue**: [#5012](https://github.com/dlrivada/Encina/issues/5012)
> **Type**: Feature (observability, modular monolith)
> **Related**: #2442 (`IRequestContext.ModuleId`, prerequisite), #2676 (`TenantTelemetry`, the shape and the folder of the helper), #174 (request metrics, `IEncinaMetrics`), #184 (behavior and handler spans), #187 (dashboards: a module variable follows), #906 (observability guide), #2678 (instrument renames), #2677 (meter renames), #358 (module event bus), #747 and #761 (module column of message rows), #1164 (persisted context), ADR-054 (D3 one constants class, D4 tenant rule), ADR-062
> **Complexity**: Low-Medium (a small public helper and its calls at five sites; the care is in ordering behind four open plans and in keeping the metric tags of the start and the end of a request identical)
> **Estimated Scope**: ~120 lines of production code + ~700 lines of tests, in three code pull requests (M1 to M3) and one documentation pull request (D1) of at most 15 files and 900 lines each

---

## Summary

### What exists today (read on 2026-12-09, main `382f9cac1`)

- **The module id does not exist on the request context yet.** `IRequestContext` (`src/Encina/Abstractions/IRequestContext.cs`) has no `ModuleId`; the only module value on a context is the untyped metadata key `Encina.ModuleName` read by `RequestContextModuleExtensions.GetModuleName` (`src/Encina/Modules/RequestContextModuleExtensions.cs:37`), which nothing in the framework sets. `ModuleId` and `WithModuleId` are the work of the plan of #2442 (`docs/plans/request-context-module-id-implementation-plan-2442.md`, phase 1 adds the member, phase 2 makes the dispatcher stamp it for `Send` and `Stream`). Issue #2442 is open and no phase is merged.
- **The tenant helper does not exist yet either.** `src/Encina/Diagnostics/` holds `ActivityStatusDescriptions`, `ActivityTagNames` (`internal`), `DatabasePoolMetrics`, `EncinaDiagnostics`, `EventIdRanges`, `IEncinaMetrics`, `RedactedException` and `RequestIdentityLog`; there is no `TenantTelemetry`. Its plan (`docs/plans/tenant-telemetry-tag-implementation-plan-2676.md`, phase 1) creates `Encina.Diagnostics.TenantTelemetry` as a `public static class` with an `Activity?` extension and a `ref TagList` extension. The issue asks for the module helper "beside" it; this plan does not wait for the tenant helper (the two classes are independent), it only copies its shape and folder.
- **The module keys already exist, as literals.** Span key `module.name`: `ModuleActivitySource.StartDispatch` (`src/Encina/Modules/Diagnostics/ModuleActivitySource.cs:43`) and `StartLifecycle` (`:63`). Metric tag `module`: `ModuleMetrics.RecordDispatch` (`src/Encina/Modules/Diagnostics/ModuleMetrics.cs:57`). The public constant `ActivityTagNames.Modules.Name = "module.name"` of `Encina.OpenTelemetry` (`src/Encina.OpenTelemetry/ActivityTagNames.cs:441`, listed in its `PublicAPI.Unshipped.txt`) is a third copy of the span key. `ModuleActivitySource.StartDispatch` and `ModuleMetrics.RecordDispatch` have no caller in `src` (a grep finds only the declarations, one unit test and the PublicAPI line), so the module dispatch activity of the issue's text is not what carries `module.name` on a request today: the request spans are `Encina.Send`, `Encina.Stream` and `Encina.Publish` of `EncinaDiagnostics`.
- **The request instruments** are `EncinaMetrics` (`src/Encina/Diagnostics/IEncinaMetrics.cs:44-82`): the counters `Encina.request.success` and `Encina.request.failure` and the histogram `Encina.request.duration`, tagged `request.kind`, `request.name` and, for a failure, `failure.reason` (an error code). `TrackSuccess(requestKind, requestName, duration)` and `TrackFailure(requestKind, requestName, duration, reason)` take no context. The only caller is `RequestDispatcher.ExecuteAsync` (`src/Encina/Dispatchers/Encina.RequestDispatcher.cs:83, 95, 128, 132, 159`), which receives the `IRequestContext` as a parameter (line 40) and makes it the ambient context (line 46), and the two opt-in metrics behaviors that #174 removes (Design Choice 1 of that plan, recommended, pending the maintainer). The plan of #174 adds `encina.request.active` as an `UpDownCounter<long>` through `TrackStarted` and `TrackFinished` (its phase M2). `IEncinaMetrics` has four test implementers on main: the two that survive #174, `EncinaMetricsSpy` (`tests/Encina.UnitTests/Core/EncinaTests.cs:1936`) and `NoopMetrics` (`tests/Encina.UnitTests/Core/PipelineErrorCategoryTests.cs:70`), and the two `SpyMetrics` of the metrics-behavior tests that #174 deletes.
- **The request spans**: `EncinaDiagnostics.SendStarted(requestType, responseType, requestKind)` (`src/Encina/Diagnostics/EncinaDiagnostics.cs:12`) starts `Encina.Send` (called at `RequestDispatcher` line 58, after the ambient context is entered), `StartStreamActivity(requestType, itemType)` (`:67`, called at `StreamDispatcher.cs:29`) starts `Encina.Stream`, and `NotificationDispatcher` starts `Encina.Publish` (`src/Encina/Dispatchers/Encina.NotificationDispatcher.cs:55`). The #2442 plan, Design Choice 7, adds the tag `module.name` to the `Encina.Send` span through an optional module-name parameter of `SendStarted`. The behavior and handler spans do not exist: `PipelineBuilder<,>` (`src/Encina/Pipeline/PipelineBuilder.cs`) holds the context (`_context`, line 43) and runs behaviors in `ExecuteBehaviorAsync` (line 172, called at line 86) and the handler in `ExecuteHandlerAsync` (line 147, called at line 75); the plan of #184 (phase T1) starts `Encina.Behavior <Name>` and `Encina.Handler <Name>` there through an internal `PipelineDiagnostics` on a separate source `Encina.Pipeline`, only when `EncinaTracingOptions` switches them on.
- **Both sibling plans name this issue** as their module follow-up: #174 (row 11, "`artifacts/issues/module-id-on-request-telemetry.md`") and #184 and #187 (row 11). They deliver no module attribute, so this plan is the only owner of the key, the on/off rule and the value for request telemetry.
- Tests that already touch the keys: `tests/Encina.UnitTests/OpenTelemetry/ActivityTagNamesTests.cs:235` asserts `Tags.Modules.Name` is `module.name`; `tests/Encina.UnitTests/OpenTelemetry/ActivitySourceLifecycleTests.cs:208` drives `ModuleActivitySource.StartDispatch`.
- The coverage manifest `.github/coverage-manifest/Encina.json` has no per-file `targets` for `EncinaDiagnostics.cs`, `IEncinaMetrics.cs` or `Encina.RequestDispatcher.cs` (default rule `*.cs`, tests unit and guard, or the interface rule for `IEncinaMetrics.cs` that lists none); `PipelineBuilder.cs` has `unit 100`, `guard 68`, `contract 70` and `ModuleActivitySource.cs` has `unit 80`. `Encina.OpenTelemetry.json` lists `ActivityTagNames.cs` with the default unit rule and no targets.

### What this plan delivers

- `Encina.Diagnostics.ModuleTelemetry`, a `public static class` in core beside the tenant helper: the constants `ActivityAttributeName` (`module.name`) and `MetricTagName` (`module`), `ValueFor(IRequestContext? context)` (the module, or `null`), `SetModuleTag(this Activity? activity, IRequestContext? context)` and `AddModuleTag(this ref TagList tags, IRequestContext? context)`. No tag is added when the context is `null`, when `ModuleId` is `null`, empty or whitespace, or when the activity is `null` or does not record data. The helper never invents a value, reads no clock, logs nothing and never throws (Design Choices 1 and 2).
- One copy of each key: `ModuleActivitySource`, `ModuleMetrics` and the public `ActivityTagNames.Modules.Name` read the helper's constants instead of keeping a literal (Design Choice 2).
- The request instruments carry the tag `module` when it is set, on the success counter, the failure counter, the duration histogram and, when #174 has added it, `encina.request.active`, with the same value at the start and the end of a request (Design Choice 3, Dilemma).
- The spans carry `module.name` when it is set: `Encina.Send`, the behavior spans and the handler spans of #184 and, if the maintainer chooses so, `Encina.Stream` (Design Choice 5, Dilemma).
- Dilemma D2: the helper's public names, folder and constants (Design Choice 2); Dilemma D3: how `EncinaMetrics` receives the module; Dilemma D4: a module value that no registry stamped, which also decides whether the cardinality of the tag is bounded and blocks M2 and M3a; Dilemma D5: which spans carry the module. Each is recommended and pending the maintainer.
- Shared pieces and owner: this plan owns `ModuleTelemetry`; #2442 owns the value (`IRequestContext.ModuleId` and its stamping); #174 and #184 own the instruments and spans that call the helper; #187 reads the tag as a module variable; #906 owns the guide paragraph; #2676 owns `TenantTelemetry` and is independent.
- Not delivered, with the reason: the module tag on the messaging and retry instruments (`MessagingStoreMetrics`, `OutboxProcessorMetrics`, `SchedulingProcessorMetrics`, `RetryMetrics`): a stored message carries no module until #747, #761 and #1164 land, so a processor has none in hand (follow-up issue file `module-tag-messaging-instruments`); the module on log lines (the issue puts logs out of scope); the module on `Encina.Publish` (Design Choice 5).
- Affected packages: `Encina` (core) and `Encina.OpenTelemetry` (one constant reads the helper's). Provider category: observability (OpenTelemetry); no provider-specific code, so the 10-database matrix, the caching, transport, lock and validation matrices do not apply.

---

## Design Choices

<details>
<summary><strong>1. When the tag is emitted (the rule; the value and its bound are separate)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The tag is added only when `ModuleId` is non-null and not whitespace** | Host work (`ModuleId` null) gets no empty dimension | A host that never registers modules never sees the tag (the intended opt-in) |
| **B) Always add the tag, with a fixed value such as `none` or `host` for host work** | A dashboard can filter "host" explicitly | An invented value in every series of every host that has no modules: pay-for-what-you-use is broken and the series count doubles for nothing |
| **C) A lower-cased or hashed value** | Normalized | The registered name is already the identity the registry compares (case-insensitively); a hash is unreadable and a module name is a developer-chosen identifier, not personal data |

### Chosen Option: **A - Only when set**

### Rationale

- The issue says the module is added "only when `IRequestContext.ModuleId` is non-null and non-blank", and the #2442 plan (Design Choice 7) already tags the dispatch activity "when `ModuleId` is set".
- The value is emitted verbatim (Trivial, issue Alternatives Considered 3: the registered module name, never lower-cased, trimmed or capped on the telemetry side). **The cardinality bound is not asserted by this choice.** "One value per registered module" holds only under Design Choice 4 option B: with option A of Design Choice 4, an explicit context on a host with `NullModuleHandlerRegistry` keeps the caller's `ModuleId` (#2442 plan phase 2 task 1, line 234: "no registered modules means no copy: the same instance is used"), so the value is caller-controlled text and the series count is unbounded (and `" Orders"` and `"Orders"` would be two series). M2 and M3a are therefore blocked until Design Choice 4 is decided.

**Class:** Settled
**Settled by:** Issue #5012 (Alternatives Considered 1 and 3); `AGENTS.md` section 1 (every feature opt-in, pay-for-what-you-use)

</details>

<details>
<summary><strong>2. Shape, folder, names and key constants of the helper (Dilemma)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A `public static class ModuleTelemetry` in `src/Encina/Diagnostics/`, beside `TenantTelemetry`, with the two key constants and the two extensions; `ModuleActivitySource`, `ModuleMetrics` and the public `ActivityTagNames.Modules.Name` take the keys from it** | One rule and one copy of each key; the same shape as the tenant helper (issue text); public, so a later store or cache instrumentation in another package (#721 to #725) can call it; `ActivityTagNames` in core is `internal`, so a constant there would not be reachable from other packages | One new public type; three existing literals are edited |
| **B) An `internal` helper plus an internal constant in core `ActivityTagNames`** | No public surface | Other packages (the satellites of #721 to #725 and `Encina.OpenTelemetry`) could not use it and would write their own rule again, which the issue forbids ("no package keeps its own rule") |
| **C) Put the extensions in `Encina.OpenTelemetry`** | Closer to the OpenTelemetry vocabulary | Core cannot call a package that depends on it; the dispatcher and the pipeline builder live in core |

### Chosen Option: **A - A public static helper beside `TenantTelemetry`** (recommended, pending the maintainer)

### Rationale

- The issue names only the two extensions (`SetModuleTag`, `AddModuleTag`) and "one helper beside `TenantTelemetry`". The type name `ModuleTelemetry`, the members `ValueFor`, `ActivityAttributeName` and `MetricTagName` and the public visibility are new public names, and the shape they copy (#2676 phase 1) is itself a pending Dilemma there (pure functions, key name, verbatim value). A wins when other packages (#721 to #725) will call the helper and when one rule must have one owner. B wins if the maintainer wants no public surface until a second package needs it. C fails because core cannot call `Encina.OpenTelemetry`. If #2676 chooses another shape, the names here follow it.
- How ADR-054 D3 (every attribute key lives in one constants class) is met: the helper's two constants are the only literals; `ModuleActivitySource`, `ModuleMetrics` and the public `ActivityTagNames.Modules.Name` of `Encina.OpenTelemetry` become references to them, so the OpenTelemetry constant is an alias of the helper's and keeps its value (`module.name`, no `PublicAPI.Unshipped.txt` change); its siblings (`RequestType`, `Operation`) are untouched.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. How `EncinaMetrics` receives the module (Dilemma)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Each `Track*` method of `IEncinaMetrics` gains a trailing `string? moduleId` parameter; the dispatcher passes `context.ModuleId`; the metrics class calls a string overload of the helper** | The interface does not depend on the context type; a custom implementer receives a plain string and never sees identity or tenant (data minimisation, ADR-054, GDPR Art. 5(1)(c)) | The helper needs a second (string) overload that only the metrics use; a future dimension (the tenant is not planned for these instruments today) would add one more parameter |
| **B) Each `Track*` method gains an `IRequestContext? context` parameter; `EncinaMetrics` calls `tags.AddModuleTag(context)`, exactly the form in the issue** | Matches the issue's sketch; the helper keeps only the context form; a future dimension needs no signature change; the dispatcher already holds the (stamped) context | A custom `IEncinaMetrics` implementer receives the whole context, including identity and tenant, to record one string (a data-minimisation con) |
| **C) Keep the `Track*` signatures and read `IRequestContextAccessor` inside `EncinaMetrics`** | No interface change | `EncinaMetrics` is a singleton reading an `AsyncLocal` at record time: hidden coupling, and a custom or test caller outside the dispatcher's ambient scope gets no module |

### Chosen Option: **B - The context is passed to every `Track*` method** (recommended, pending the maintainer)

### Rationale

- B wins when the issue's sketch is to be followed literally and further dimensions may come (the #2676 plan does not touch these instruments, so none is planned). A wins for a maintainer who wants `IEncinaMetrics` to stay free of the context type and to receive only the one string it records. C wins only if the interface must stay frozen; the dispatcher's ambient scope covers every `Track*` call today (`using var ambient`, line 46), so the cost is coupling, not a wrong value.
- Whichever option is chosen, the dispatcher passes the stamped context. `context` is a parameter of `ExecuteAsync` (line 40) and #2442 phase 2 task 1 only says the context "is replaced" after the wrapper lookup, without saying whether it reassigns the parameter or adds a local; M2 must read #2442's merged code and make every `Track*` call (and the ambient `Enter` at line 46) use the post-stamp object, never the object received before stamping, and `TrackStarted` and `TrackFinished` (#174, phase M2) receive that same object, so the start (+1) and the end (-1) of `encina.request.active` carry the same `module` value and the gauge cannot drift.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. A module value that no registry stamped (Dilemma)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Trust `IRequestContext.ModuleId` as it arrives; emit whatever it holds** | No change outside this plan | The #2442 plan stamps the module only when `IModuleHandlerRegistry` is not `NullModuleHandlerRegistry` (its Phase 2 skips the lookup and "no registered modules means no copy: the same instance is used"), so an explicit context that carries a module the caller chose would reach the tag unchanged on a host with no modules: caller-controlled text becomes a metric tag value (unbounded cardinality) and a span attribute |
| **B) #2442's dispatcher also clears an incoming `ModuleId` when the registry is the null instance (one assignment on the same path; this plan then relies on "set only by the dispatcher")** | The promise of #2442 ("never taken from an explicit context") holds on every host, so the tag value is always a registered module name or absent | A change in another plan's phase 2 (one line and one test there); a host without modules pays one `ModuleId != null` check per dispatch |
| **C) The helper checks the value against `IModuleRegistry`** | Independent of #2442 | Core telemetry would need a service lookup per record; the helper is a pure function today (a registry in a static helper is global state) |
| **D) The dispatcher passes the `moduleId` local it computes from the handler registry (null for the null registry) to the telemetry instead of `context.ModuleId`** | No change in #2442; the value is always registry-derived | Telemetry and the context can disagree; the helper's `IRequestContext` form (the issue's sketch) is not used on the dispatch path; behavior and handler spans (which only hold the context) still read the context |

### Chosen Option: **B - The dispatcher owns the clearing, in #2442 phase 2** (recommended, pending the maintainer)

### Rationale

- B wins because both the cardinality of the metric tag and the trustworthiness of the span attribute rest on one fact: only the dispatcher writes `ModuleId` on a live request (#2442 Design Choice 1, option A, and its promise that the value is "never taken from an explicit context"). A wins when every explicit context in the application is built by Encina's own entry points (nothing assigns a module to a context by hand) and the maintainer accepts the gap in the null-registry path. C wins only if telemetry must stay correct even when #2442 is decided differently, at the cost of a lookup per record. D wins if the maintainer will not touch #2442, accepting that the request-level tags and the span tags can come from two sources. This plan makes no change in #2442; if B is chosen, the orchestrator comments on #2442 and its plan is amended by its owner before its phase 2 is implemented.
- Under #2442 Design Choice 1 option A the module of a `Send` is a function of the request type (one handler per request type), so the tag adds no series to an instrument that is already tagged `request.name`; under options B or C of that choice the module could vary per request type and the series count would have to be re-checked.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Which spans carry the module (Dilemma)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Exactly the issue's list: `Encina.Send`, the behavior spans and the handler spans** | Smallest change; matches the issue's span table ("`Encina.Send` and behavior spans") | A trace of a streaming request (`Encina.Stream`) has no module while the same module's `Send` spans do, although the dispatcher stamps both the same way (#2442 phase 2) |
| **B) A, plus `Encina.Stream`; not `Encina.Publish`** | Every span that the dispatcher stamps carries the module; one more call site, but placed after the stamp: at `StreamDispatcher.cs:29` the parameter is the pre-stamp context, so the tag is set after #2442 stamps it (the handler wrapper lookup at line 31), not next to `StartStreamActivity` | `Encina.Stream` is outside the issue's stated list; `StreamPipelineBuilder` is a different class from the one #184 changes, so its inner spans stay out |
| **C) B, plus `Encina.Publish`** | Complete | A notification published from a handler of module M runs handlers of several modules under the publisher's `ModuleId` (#2442 Design Choice 1: "`Publish` keeps the module of the dispatching context"), so the tag would label other modules' handlers with M until the module event bus (#358); a wrong attribute is worse than none |

### Chosen Option: **B - `Send`, `Stream`, behavior and handler spans; `Publish` waits for #358** (recommended, pending the maintainer)

### Rationale

- B wins because a user who filters traces by module expects streams and requests to behave alike, and the cost is one call. A wins if the maintainer wants the issue's list implemented to the letter and the stream spans decided later. C wins once #358 gives every notification handler its own module; until then it mislabels.
- The behavior and handler spans use the same context object the builder holds (`PipelineBuilder._context`, line 43), so they carry the value the `Encina.Send` span carries.

**Class:** Dilemma

</details>

### Register of defaults and semantics

| Id | Choice | Class | Settled by | Verified |
|----|--------|-------|------------|----------|
| C1 | Telemetry never gates: a missing, null, blank or non-recording input yields no tag, never an exception and never a denial; the fail-closed module gates are untouched | Settled | ADR-054 settled point 7 (telemetry costs nothing and never affects the operation); #2676 plan register row C4 (telemetry is not a gate) | adversarial-reviewer 2026-12-10 |
| C2 | No new `EncinaError` code, so no ADR-062 `ErrorCategory`; the helper returns `null` or a string | Settled | ADR-062 (a category is chosen where an `EncinaError` is created; none is created) | adversarial-reviewer 2026-12-10 |
| C3 | No logging, no EventId, no entry in `EventIdRanges.cs`; no slot of the Observability and platform area is taken (its next free slot is read from the block registry, not from here) | Settled | `AGENTS.md` section 7 (EventIds only for `[LoggerMessage]`; none is added) | adversarial-reviewer 2026-12-10 |
| C4 | The tag value is the module name, never `EncinaError.Message`, a request value or an id | Settled | `AGENTS.md` section 3 (messages never reach telemetry); ADR-054 settled point 2 | adversarial-reviewer 2026-12-10 |
| C5 | No baggage: the helper sets a tag and an attribute only | Settled | ADR-054 D4 (no baggage) | adversarial-reviewer 2026-12-10 |
| C6 | `SetModuleTag` returns the activity so it chains, returns without reading the context when the activity is `null` or `IsAllDataRequested` is false (zero cost when nobody listens), and `AddModuleTag` adds at most one entry to the `TagList` (which keeps its first eight entries inline, so no allocation is added) | Trivial | ADR-054 settled point 7 (zero cost without a listener); `AGENTS.md` section 1 (pay-for-what-you-use) | adversarial-reviewer 2026-12-10 |
| C7 | The module tag is added where the instrument is recorded, to the same `TagList` for the counter and the histogram, so a request's counter and duration series always agree | Trivial | `src/Encina/Diagnostics/IEncinaMetrics.cs:56-63, 69-81` (one `TagList` per call, reused for both instruments) | adversarial-reviewer 2026-12-10 |
| C8 | Instrument and attribute keys: span `module.name`, metric `module`; no instrument is created or renamed (a tag, not an instrument); no OpenTelemetry semantic-convention key exists for a module, so ADR-054 D3's "follow the semantic conventions" has nothing to follow here, and #2677 and #2678 (open, instrument and meter renames) do not rename attribute keys | Settled | `src/Encina/Modules/Diagnostics/ModuleActivitySource.cs:43`; `src/Encina/Modules/Diagnostics/ModuleMetrics.cs:57`; #2678 renames instruments only | adversarial-reviewer 2026-12-10 |
| C9 | The dispatch activity of the #2442 plan (`SendStarted` takes the module) is switched to the helper by M3, so the key and the rule have one owner; the key does not change | Trivial | #2442 plan Design Choice 7; Issue #5012 (Proposed Solution: "the dispatch activity call it") | adversarial-reviewer 2026-12-10 |

---

## Implementation Phases

### Phase 1: The Helper and the One-Copy Keys (pull request M1)

> **Goal**: `ModuleTelemetry` exists and every literal of the two keys reads it. Needs #2442 phase 1 merged (`IRequestContext.ModuleId`).

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina/Diagnostics/ModuleTelemetry.cs` (`public static class ModuleTelemetry`, namespace `Encina.Diagnostics`, XML docs with an `<example>`): `public const string ActivityAttributeName = "module.name"`; `public const string MetricTagName = "module"`; `public static string? ValueFor(IRequestContext? context)` (returns `context?.ModuleId` when `!string.IsNullOrWhiteSpace`, else `null`); `public static Activity? SetModuleTag(this Activity? activity, IRequestContext? context)` (returns the same activity; no read of the context when `activity` is `null` or `!activity.IsAllDataRequested`); `public static void AddModuleTag(this ref TagList tags, IRequestContext? context)`. Each public method is two branches, so no `crap-exempt` is needed.
2. **Modify** `src/Encina/Modules/Diagnostics/ModuleActivitySource.cs` (lines 43 and 63 use `ModuleTelemetry.ActivityAttributeName`), `src/Encina/Modules/Diagnostics/ModuleMetrics.cs` (line 57 uses `ModuleTelemetry.MetricTagName`) and `src/Encina.OpenTelemetry/ActivityTagNames.cs` (line 441: `public const string Name = Encina.Diagnostics.ModuleTelemetry.ActivityAttributeName;` with the XML summary kept; the constant keeps its value, so `PublicAPI.Unshipped.txt` of `Encina.OpenTelemetry` does not change).
3. **Edit** `src/Encina/PublicAPI.Unshipped.txt` (the type and its five members: two constants, `ValueFor` and the two extensions), `.github/coverage-manifest/Encina.json` (a per-file entry for `Diagnostics/ModuleTelemetry.cs`, targets in the Research table) and the changelog fragment `changelog.d/5012-module-telemetry-helper.added.md`, all through `mechanical-fixer`.
4. Tests: new `tests/Encina.UnitTests/Diagnostics/ModuleTelemetryTests.cs` (context with a module: exactly one `module.name` tag on a recording activity and one `module` entry in a `TagList`; `null` context, `null` module, empty and whitespace module: no tag and no exception; an unsampled activity gets no tag and the context property is not read, asserted with a substitute whose `ModuleId` getter counts calls; a module named `default` or `host` is emitted verbatim; the helper never touches `Activity.Baggage`); new `tests/Encina.GuardTests/Diagnostics/ModuleTelemetryGuardTests.cs` (a `null` `Activity` returns `null` and a `null` `IRequestContext` yields no tag, both valid-result tests, none of them an exception test); edit `tests/Encina.UnitTests/OpenTelemetry/ActivityTagNamesTests.cs` (line 235 still asserts `module.name`, now also equal to the helper constant) and `tests/Encina.UnitTests/OpenTelemetry/ActivitySourceLifecycleTests.cs` (the dispatch and lifecycle activities keep `module.name`).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT:
Encina (.NET 10, C# 14, pre-1.0). Issue #5012, plan docs/plans/module-id-request-telemetry-implementation-plan-5012.md, phase 1.
#2442 phase 1 is merged: IRequestContext.ModuleId exists. Design Choices 3 to 5 are recommended, pending the maintainer: follow the
## Maintainer Decisions section if the plan has one. The rule: the module is a span attribute (module.name) and a metric tag (module)
only when IRequestContext.ModuleId is non-null and non-blank.

TASK:
1. Create src/Encina/Diagnostics/ModuleTelemetry.cs (public static, namespace Encina.Diagnostics): ActivityAttributeName, MetricTagName,
   ValueFor(IRequestContext?), SetModuleTag(this Activity?, IRequestContext?), AddModuleTag(this ref TagList, IRequestContext?).
2. Make ModuleActivitySource (two sites), ModuleMetrics (one site) and Encina.OpenTelemetry ActivityTagNames.Modules.Name read the constants.
3. Unit tests, guard tests (valid-result tests for the nullable arguments), edits of the two existing OpenTelemetry tests;
   PublicAPI, manifest entry and changelog fragment through mechanical-fixer.

KEY RULES:
- No tag when the context, the module or the activity is missing, empty or whitespace; never an invented value, never baggage, never a throw.
- SetModuleTag must not read the context when the activity is null or not recording.
- Edit source only with Edit/Write. XML docs on every public member. Zero warnings. No [Obsolete], no alias.

REFERENCE FILES:
- src/Encina/Diagnostics/EncinaDiagnostics.cs, src/Encina/Modules/Diagnostics/ModuleActivitySource.cs, ModuleMetrics.cs
- docs/plans/tenant-telemetry-tag-implementation-plan-2676.md (phase 1, the sibling helper)
```

</details>

---

### Phase 2: The Request Instruments (pull request M2)

> **Goal**: the request counters and the duration histogram (and the active gauge once #174 has added it) carry `module`. Needs M1 and #2442 phase 2 (the dispatcher stamps the module); the `encina.request.active` part needs #174 phase M2. **Blocked until Design Choice 4 is decided** (the cardinality bound of the tag depends on it).

<details>
<summary><strong>Tasks</strong></summary>

1. **Modify** `src/Encina/Diagnostics/IEncinaMetrics.cs` (Design Choice 3, option B): `TrackSuccess(string requestKind, string requestName, TimeSpan duration, IRequestContext? context)` and `TrackFailure(string requestKind, string requestName, TimeSpan duration, string reason, IRequestContext? context)`; in `EncinaMetrics` both build their `TagList` as today and call `tags.AddModuleTag(context)` before the two instrument calls (one `TagList` serves the counter and the histogram, row C7). When #174 phase M2 has landed, `TrackStarted` and `TrackFinished` take the same trailing parameter and call it the same way. A `null` context is valid and adds no tag (the opt-in default).
2. **Modify** `src/Encina/Dispatchers/Encina.RequestDispatcher.cs`: the five `TrackFailure` and `TrackSuccess` calls (lines 83, 95, 128, 132 and 159 on main) pass the post-stamp context (read the merged #2442 code: whether it reassigns the `context` parameter or adds a local decides what to pass; never the pre-stamp object), and, with #174, `TrackStarted` and `TrackFinished` pass the same object. If #174 Design Choice 1 option A is chosen and the two metrics behaviors survive, `CommandMetricsPipelineBehavior` and `QueryMetricsPipelineBehavior` (`src/Encina/Pipeline/Behaviors/`) pass the `context` their `Handle` method receives.
3. **Edit** `src/Encina/PublicAPI.Unshipped.txt` (the changed members of `IEncinaMetrics` and `EncinaMetrics`), `.github/coverage-manifest/Encina.json` (entries in the Research table) and add `changelog.d/5012-module-tag-request-metrics.added.md`, through `mechanical-fixer`.
4. Tests: edit the two doubles `EncinaMetricsSpy` (`tests/Encina.UnitTests/Core/EncinaTests.cs:1936`) and `NoopMetrics` (`tests/Encina.UnitTests/Core/PipelineErrorCategoryTests.cs:70`) for the new signature; new `tests/Encina.UnitTests/Core/EncinaRequestModuleMetricsTests.cs`: a real `Encina` built through `AddEncina` with a module registry, a real `EncinaMetrics` and a `MeterListener` (no spy): a handler of module `Orders` records `Encina.request.success` and `Encina.request.duration` with `module=Orders`; a failing handler records `Encina.request.failure` with `module=Orders` and `failure.reason` equal to the error code; a host handler (no module) and a host with no modules registered record no `module` tag; an explicit context carrying another module is overwritten on a host with modules (the null-registry case follows Design Choice 4); a request with no handler records the failure without a `module` tag; a handler of `Orders` that sends a request owned by `Billing` records the inner request with `module=Billing` and the outer with `module=Orders`, and `encina.request.active` is balanced per module; with #174, `encina.request.active` goes +1 and -1 with the same `module` value on the success, failure, cancellation and exception paths; the tag set of every record contains no more than `request.kind`, `request.name`, `failure.reason` and `module`. The meter `Encina` is static and shared, so every assertion filters the listener's records by a request type name unique to the test (`request.name`), never by counts over the whole meter. New `tests/Encina.GuardTests/Diagnostics/EncinaMetricsModuleGuardTests.cs` (a `null` context is a valid argument of each `Track*` method and yields a record without `module`).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT:
Issue #5012 plan docs/plans/module-id-request-telemetry-implementation-plan-5012.md, phase 2. Phase 1 merged (ModuleTelemetry.AddModuleTag exists);
#2442 phase 2 merged (the dispatcher stamps IRequestContext.ModuleId for Send). Design Choice 3 is recommended (option B), pending the maintainer.

TASK:
1. Add the trailing IRequestContext? context parameter to IEncinaMetrics.TrackSuccess and TrackFailure (and TrackStarted and TrackFinished when #174
   phase M2 is merged); in EncinaMetrics call tags.AddModuleTag(context) on the TagList before recording.
2. In RequestDispatcher.ExecuteAsync pass the stamped context object to every Track* call, the same object at start and finish.
3. Update EncinaMetricsSpy and NoopMetrics; add EncinaRequestModuleMetricsTests with a real Encina, a real EncinaMetrics and a MeterListener;
   add the guard valid-result tests; PublicAPI, manifest and changelog through mechanical-fixer.

KEY RULES:
- Tag only when ModuleId is set; no tag for host work; the tag values never include a message, an id or a request value.
- Start and finish of encina.request.active carry the same module (same context object); decrement stays in a finally.
- Optional context is nullable and accepts null (valid-result guard test). No [Obsolete], no overload kept for the old signature.

REFERENCE FILES:
- src/Encina/Diagnostics/IEncinaMetrics.cs, src/Encina/Dispatchers/Encina.RequestDispatcher.cs
- tests/Encina.UnitTests/Core/EncinaTests.cs (EncinaMetricsSpy), tests/Encina.UnitTests/Core/PipelineErrorCategoryTests.cs (NoopMetrics)
- docs/plans/request-metrics-implementation-plan-174.md (phases 1 and 2)
```

</details>

---

### Phase 3: The Spans (pull request M3, split M3a and M3b if #184 is not merged)

> **Goal**: the dispatch, behavior and handler spans carry `module.name`. M3a (the `Encina.Send` span and, per Design Choice 5, `Encina.Stream`) needs M1 and #2442 phase 2 and is blocked until Design Choice 4 is decided. M3b (behavior and handler spans) is blocked until #184 phase T1 is merged (`PipelineDiagnostics`, `EncinaTracingOptions`) and, because `ExecuteHandlerAsync` is static and has no context, until this plan is amended with the call shape #184 T1 actually gives the start call.

<details>
<summary><strong>Tasks</strong></summary>

1. **M3a, modify** `src/Encina/Diagnostics/EncinaDiagnostics.cs` and `src/Encina/Dispatchers/Encina.RequestDispatcher.cs`: the `Encina.Send` span is tagged through `activity.SetModuleTag(context)` right after `SendStarted` (RequestDispatcher line 58 on main). If #2442 phase 2 has already given `SendStarted` an optional module-name parameter, replace it by the call of the helper (the key does not change, row C9); if not, #2442's implementation uses the helper directly. Per Design Choice 5, `src/Encina/Core/StreamDispatcher.cs` (line 29, `StartStreamActivity`, started before the handler is resolved) does the same, but the tag is set after the stamp and not next to the start call, and only with the context as stamped by #2442 phase 2 for streams (read where it stamps `Stream`, never the pre-stamp parameter). `Encina.Publish` (`Encina.NotificationDispatcher.cs:55`) is not tagged.
2. **M3b, modify** `src/Encina/Diagnostics/PipelineDiagnostics.cs` (created by #184 T1) and `src/Encina/Pipeline/PipelineBuilder.cs`: after `StartBehavior` and `StartHandler` return an activity, call `activity.SetModuleTag(_context)` for the behavior span (in the lambda built at line 86, which can read `_context`; `ExecuteBehaviorAsync` already receives the context as a parameter) and for the handler span (the lambda at line 75; `ExecuteHandlerAsync` is static and receives no context, so the span is started by the caller or the context is passed in; follow the shape #184 T1 gives the start call). The call sits inside the same option and `HasListeners()` guard that #184 adds, so there is no cost when the layers are off.
3. **Edit** `.github/coverage-manifest/Encina.json` (entries in the Research table) and add `changelog.d/5012-module-tag-request-spans.added.md` (M3a) and `changelog.d/5012-module-tag-pipeline-spans.added.md` (M3b), through `mechanical-fixer`.
4. Tests: new `tests/Encina.UnitTests/Core/EncinaRequestModuleSpanTests.cs` (a real `Encina` with a module registry and an `ActivityListener`: `Encina.Send` carries `module.name=Orders` for a handler of module `Orders` and none for a host handler; `Encina.Stream` the same when Design Choice 5 option B or C is chosen; `Encina.Publish` carries none; a nested dispatch to module `Billing` from `Orders` gives the inner span `Billing` and the outer span `Orders`; the tag is absent with no module registry; `module.name` appears at most once per activity) and, with M3b, `tests/Encina.UnitTests/Pipeline/PipelineSpanModuleTests.cs` (each behavior span and the handler span carry `module.name` with `EncinaTracingOptions` on, none with the options off, no span and no context read with no listener).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT:
Issue #5012 plan docs/plans/module-id-request-telemetry-implementation-plan-5012.md, phase 3. Phase 1 merged; #2442 phase 2 merged
(the dispatcher stamps ModuleId). M3b needs #184 phase T1 merged (PipelineDiagnostics, EncinaTracingOptions). Design Choice 5 is
recommended (option B), pending the maintainer.

TASK:
1. M3a: tag Encina.Send (and Encina.Stream when Design Choice 5 says so) through activity.SetModuleTag(context) in the dispatchers;
   replace any module-name parameter that #2442 added to SendStarted by the helper call. Leave Encina.Publish alone.
2. M3b: tag the behavior and handler spans of #184 inside PipelineBuilder with the context it holds, inside the existing option and listener guard.
3. Unit tests with a real Encina and a real ActivityListener; changelog and manifest through mechanical-fixer.

KEY RULES:
- Tag only when ModuleId is set; zero cost with no listener (the guard of #184 and SetModuleTag's own checks).
- The same helper everywhere: no new literal "module.name" in src (grep before finishing).
- Do not touch tenant attributes (#2676), error recording (#185) or the messaging instruments (follow-up issue).

REFERENCE FILES:
- src/Encina/Diagnostics/EncinaDiagnostics.cs, src/Encina/Core/StreamDispatcher.cs, src/Encina/Pipeline/PipelineBuilder.cs
- docs/plans/request-tracing-implementation-plan-184.md (phase 1), docs/plans/request-context-module-id-implementation-plan-2442.md (phase 2)
```

</details>

---

### Phase 4: Documentation and Finalization (pull request D1)

<details>
<summary><strong>Tasks</strong></summary>

1. XML docs on every new public member (`ModuleTelemetry`, the changed `IEncinaMetrics` members), with the opt-in rule in `<remarks>` (written in M1 to M3 by the code worker).
2. A paragraph in `docs/features/observability.md` through `docs-writer`: the tag `module` on the request instruments and `module.name` on the request, stream, behavior and handler spans, only when the module is known, one value per module, what it does to the number of series (none for `Send` while #2442 Design Choice 1 option A holds), and how a view can drop it. That page is created by #906 (v0.21.0): if it does not exist when D1 starts, the paragraph waits and the XML docs plus the changelog fragments are the documentation until then.
3. Nothing in `ROADMAP.md`, `docs/INVENTORY.md` or the package READMEs changes (no package, file group or behavior beyond a tag is added); no ADR is needed (ADR-054 D3 and D4 decided the rule; this is its module instance).
4. **Build verification**: `dotnet build Encina.slnx --configuration Release` finishes with zero warnings and zero errors.
5. **Test verification**: `dotnet test Encina.slnx --configuration Release` passes (the suites of the touched packages at least: UnitTests, GuardTests), and each flag of each touched file reaches its per-file target from the manifest, measured with the commands of `AGENTS.md` section 9 (`dotnet test tests\Encina.<Flag>Tests --collect "XPlat Code Coverage"`, then `coverage-report.cs` and `--check-justifications`); each code pull request reports the measured values against the targets.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT:
Issue #5012 plan docs/plans/module-id-request-telemetry-implementation-plan-5012.md, phase 4, documentation and verification only.
Phases 1 to 3 merged.

TASK:
1. Through docs-writer, add the module-tag paragraph to docs/features/observability.md if #906 created it (encina-docs skill); verify every
   identifier against src/. If the page does not exist, write nothing and say so.
2. Run the build and test verification of the plan and report the measured per-flag coverage of the touched files against the manifest targets.

KEY RULES:
- No hand-typed coverage figures in documentation (SPEC-001); no emojis; English only.
- Do not edit CHANGELOG.md; fragments only (mechanical-fixer).

REFERENCE FILES:
- docs/features/observability.md (when present), docs/plans/observability-docs-implementation-plan-906.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Provision | Use in this feature |
|--------|-----------|---------------------|
| ADR-054 D3 | Names and semantic conventions; every attribute key lives in one constants class | One owner for `module.name` and `module` |
| ADR-054 D4 | No baggage; the tenant is a tag only when the feature is on; cardinality documented in the guide | The module rule copies the shape; no baggage; the guide paragraph |
| ADR-054 settled points 2 and 7 | No messages in telemetry; zero cost without a listener | Value is a module name; guard on listener and recording state |
| ADR-018 and `AGENTS.md` section 6 | The 12 cross-cutting functions | The matrix below |
| ADR-062 | Error category contract | None created (register row C2) |
| OpenTelemetry metrics guidance | Keep the tag combinations of an instrument bounded; a tag value that comes from a closed set is safe | The module is a function of the request type under #2442 Design Choice 1 option A |
| .NET `TagList` | The first eight tags are stored inline, with no heap allocation | `AddModuleTag` adds at most one entry to lists of two to five tags |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `IRequestContext` (`ModuleId` after #2442) | `src/Encina/Abstractions/IRequestContext.cs` | The only source of the module value |
| `EncinaMetrics` and `IEncinaMetrics` | `src/Encina/Diagnostics/IEncinaMetrics.cs:13-82` | The request instruments that gain the tag |
| `RequestDispatcher.ExecuteAsync` | `src/Encina/Dispatchers/Encina.RequestDispatcher.cs:40-160` | The single recorder and the starter of `Encina.Send` |
| `EncinaDiagnostics` | `src/Encina/Diagnostics/EncinaDiagnostics.cs:12, 67` | `SendStarted` and `StartStreamActivity` |
| `StreamDispatcher` | `src/Encina/Core/StreamDispatcher.cs:29` | The `Encina.Stream` span (Design Choice 5) |
| `PipelineBuilder<,>` | `src/Encina/Pipeline/PipelineBuilder.cs:43, 75, 86, 147, 172` | Holds the context; the behavior and handler span points of #184 |
| `ModuleActivitySource`, `ModuleMetrics` | `src/Encina/Modules/Diagnostics/` | The existing literals that become constants |
| `ActivityTagNames.Modules` | `src/Encina.OpenTelemetry/ActivityTagNames.cs:436-447` | The public copy of the span key |
| `TenantTelemetry` (plan #2676) | `src/Encina/Diagnostics/` (future) | The sibling whose shape and folder the helper copies |
| `ModuleHandlerRegistry`, `IModuleExecutionContext` | `src/Encina/Modules/`, `src/Encina/Modules/Isolation/` | Where #2442 gets the value the helper reads |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| none | none | No logging is added (register row C3); nothing is registered in `EventIdRanges.cs` or the block registry, and the Observability slot 61000-61049 stays free |

### Estimated File Count

| PR | Content | New src | Changed src | New tests | Edited tests | Manifest | Other | Files | Lines (est.) |
|----|---------|---------|-------------|-----------|--------------|----------|-------|-------|--------------|
| M1 | Phase 1 | 1 | 3 (`ModuleActivitySource`, `ModuleMetrics`, `ActivityTagNames`) | 2 | 2 | 2 | 2 (PublicAPI, changelog) | 12 | ~400 |
| M2 | Phase 2 | 0 | 2 (`IEncinaMetrics`, `RequestDispatcher`) | 2 | 2 | 1 | 2 (PublicAPI, changelog) | 9 | ~380 |
| M3a | Phase 3 | 0 | 3 (`EncinaDiagnostics`, `RequestDispatcher`, `StreamDispatcher`) | 1 | 0 | 1 | 1 (changelog) | 6 | ~200 |
| M3b | Phase 3 | 0 | 2 (`PipelineDiagnostics`, `PipelineBuilder`) | 1 | 0 | 0 | 1 (changelog) | 4 | ~150 |
| D1 | Phase 4 | 0 | 0 | 0 | 0 | 0 | 1 (guide paragraph) | 1 | ~40 |
| **Total** | | **1** | **10** | **6** | **4** | **4** | **7** | **32** | **~1,170** |

Columns sum: 1 + 10 + 6 + 4 + 4 + 7 = 32 = 12 + 9 + 6 + 4 + 1. Every pull request is at most 15 files and at most 1500 lines. The test doubles that implement `IEncinaMetrics` are two (`EncinaMetricsSpy`, `NoopMetrics`) once #174 M1 has removed the other two; the pull request of this plan is one file. Coverage targets for the new and touched files. **Baseline and rule**: the manifest has no per-file targets for the files marked "new entry" today (default rules only). Before it writes an entry, the worker measures the baseline and the post-change value of each file per flag with the AGENTS.md section 9 commands (`dotnet test tests\Encina.<Flag>Tests --collect "XPlat Code Coverage" --results-directory artifacts\coverage\<Flag>Tests`, then `dotnet run --file .github/scripts/coverage-report.cs -- --input artifacts/coverage --output artifacts/coverage-report` and `-- --check-justifications`), and writes the post-change value rounded down to a multiple of 5 when it is below the value in this table; a target is never set above what the tests reach, because it can never be lowered afterwards (`target-ratchet`). The values below are the ceiling proposed from the test design, not measurements. Each justification is one sentence per flag in the manifest; the cells below summarise them (flags not listed are 0: contract and property have no interface or complex logic to cover, integration has no external system, the real dispatcher is driven in-process by unit tests):

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `src/Encina/Diagnostics/ModuleTelemetry.cs` (new entry) | 100 | 60 | 0 | 0 | 0 | Unit: every branch (null context, null module, blank module, set module, null activity, unsampled activity) is a unit case. Guard: the guard tests only pass `null` for the context and the activity (valid-result tests), so they reach the null branches and not the tag-set path; 60 is the realistic floor and the worker raises it only if measured higher; contract is 0 because the helper has no interface or abstract class; property is 0 because there is no complex logic; integration is 0 because the real dispatcher is driven in-process by the M2 and M3 unit tests (no external system) |
| `src/Encina/Diagnostics/IEncinaMetrics.cs` (new entry) | 95 | 40 | 0 | 0 | 0 | The two instrument methods and the tag branch run with a real `MeterListener`; guard covers the null-context valid results; contract is 0 because the existing contract tests of the interface (`MetricsPipelineBehaviorContractTests`) are removed or updated by #174 M1 and M2 edits their calls to the new arity, so no new contract case is needed; property and integration are 0 (no complex logic, no external system); the manifest `defaultTests` of this interface file (empty today) gains `unit` and `guard` in the same entry |
| `src/Encina/Dispatchers/Encina.RequestDispatcher.cs` (new entry) | 90 | 0 | 0 | 0 | 0 | The success, failure, missing-handler, type-mismatch and cancellation paths each run in `EncinaRequestModuleMetricsTests`; guard is 0 because the method's arguments are validated by `Encina` before it is called |
| `src/Encina/Diagnostics/EncinaDiagnostics.cs` (new entry) | 90 | 0 | 0 | 0 | 0 | The two start methods run in the span tests; the file is `internal static` with no externally validated parameter |
| `src/Encina/Modules/Diagnostics/ModuleActivitySource.cs` | 80 | 0 | 0 | 0 | 0 | Current value (80), never lowered; only constants change |
| `src/Encina/Modules/Diagnostics/ModuleMetrics.cs` (new entry) | 90 | 0 | 0 | 0 | 0 | One tag key changes to a constant; the `RecordDispatch` unit test asserts the key; guard is 0 because the string parameters are not validated |
| `src/Encina.OpenTelemetry/ActivityTagNames.cs` (new entry in `Encina.OpenTelemetry.json`, a second manifest, so M1 is 12 files) | 90 | 0 | 0 | 0 | 0 | Constants only; `ActivityTagNamesTests` asserts the value; no parameters |
| `src/Encina/Core/StreamDispatcher.cs` | 100 | 60 | 76 | 0 | 0 | Current values (never lowered); the tag call runs in the stream span test |
| `src/Encina/Diagnostics/PipelineDiagnostics.cs` | n/a | n/a | n/a | n/a | n/a | File of #184; its targets are set there, this plan only adds one call at the `PipelineBuilder` call sites |
| `src/Encina/Pipeline/PipelineBuilder.cs` | 100 | 68 | 70 | 0 | 0 | Current values (never lowered); the module call sits in two lambdas that `PipelineSpanModuleTests` run |

Each code pull request records the measured per-file values against these targets in its description; a target is never lowered (`target-ratchet`). CRAP: every method this plan adds or changes has one or two branches (complexity at most 3), so the 10-limit holds with the unit tests above.

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
You are implementing issue #5012 - the module id as a span attribute and a metric tag on request telemetry - in three code pull
requests (M1 helper, M2 request instruments, M3 spans; M3b waits for #184) and one documentation pull request (D1).

PROJECT CONTEXT:
- Encina .NET 10 / C# 14, pre-1.0, no compatibility layers. Edit source only with Edit/Write; PublicAPI, manifest and changelog through
  mechanical-fixer; the guide paragraph through docs-writer.
- The rule: the module is the span attribute module.name and the metric tag module only when IRequestContext.ModuleId is non-null and
  non-blank; one helper (Encina.Diagnostics.ModuleTelemetry) owns the keys and the rule. ModuleId is added by #2442 and stamped by the dispatcher.
- Prerequisites: #2442 phases 1 and 2 (the value); #174 phase M2 (encina.request.active) and #184 phase T1 (behavior and handler spans) only for the
  parts that name them. Read the plan's Maintainer Decisions section, if any, before Design Choices 3, 4 and 5.

IMPLEMENTATION OVERVIEW:
1. M1: ModuleTelemetry (constants ActivityAttributeName "module.name" and MetricTagName "module", ValueFor, SetModuleTag, AddModuleTag);
   ModuleActivitySource, ModuleMetrics and ActivityTagNames.Modules.Name read the constants.
2. M2: IEncinaMetrics.Track* take the stamped IRequestContext (Design Choice 3, option B); EncinaMetrics calls AddModuleTag; the dispatcher passes the same
   context object at start and finish.
3. M3: Encina.Send (and Encina.Stream per Design Choice 5) tagged in the dispatchers; behavior and handler spans of #184 tagged inside PipelineBuilder;
   Encina.Publish untouched.
4. D1: the guide paragraph, when docs/features/observability.md exists.

KEY PATTERNS:
- No tag for null, empty or whitespace; never an invented value, never baggage, never a message; telemetry never gates or throws.
- Nullable arguments that accept null get valid-result tests in Encina.GuardTests; real Encina plus MeterListener or ActivityListener, no spies for the metric proof.
- Optional behavior of a public interface change: update every implementer in the same pull request (EncinaMetricsSpy, NoopMetrics); no overload kept for the old signature.
- grep "module.name" and "\"module\"" in src before finishing: no literal left outside ModuleTelemetry.

REFERENCE FILES:
- src/Encina/Diagnostics/IEncinaMetrics.cs, EncinaDiagnostics.cs, src/Encina/Dispatchers/Encina.RequestDispatcher.cs, src/Encina/Pipeline/PipelineBuilder.cs
- src/Encina/Modules/Diagnostics/ModuleActivitySource.cs, ModuleMetrics.cs, src/Encina.OpenTelemetry/ActivityTagNames.cs
- docs/plans/request-context-module-id-implementation-plan-2442.md, request-metrics-implementation-plan-174.md, request-tracing-implementation-plan-184.md,
  tenant-telemetry-tag-implementation-plan-2676.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | A real-time attribute and tag; nothing is read from a cacheable source |
| 2 | OpenTelemetry | ✅ Phases 1-3 | This is the feature: one helper, request instruments and spans |
| 3 | Structured Logging | ❌ N/A | The issue puts logs out of scope; no `[LoggerMessage]` and no EventId (row C3) |
| 4 | Health Checks | ❌ N/A | No checkable dependency is added |
| 5 | Validation | ❌ N/A | Receives no input beyond a nullable context; a blank module is "no tag", not an error |
| 6 | Resilience | ❌ N/A | No external call |
| 7 | Distributed Locks | ❌ N/A | No shared state |
| 8 | Transactions | ❌ N/A | Non-transactional telemetry |
| 9 | Idempotency | ❌ N/A | Recording a tag twice is harmless and the helper sets at most one per activity or list |
| 10 | Multi-Tenancy | ❌ N/A | The tenant rule is the separate helper of #2676, which does not touch the request instruments |
| 11 | Module Isolation | ✅ Phases 1-3 | The module id is the subject; it reads `IRequestContext.ModuleId`, which only the dispatcher writes (Design Choice 4) |
| 12 | Audit Trail | ❌ N/A | Telemetry is not an audit record; module attribution of audit records is #1636 |

For the deferral that is not one of the 12 functions (the messaging and retry instruments), the issue file `artifacts/issues/module-tag-messaging-instruments.md` is written by the worker of this plan for the orchestrator to open together with its own plan.

---

## Prerequisites & Dependencies

### Required Prerequisites

| Prerequisite | Status | Notes |
|-------------|--------|-------|
| #2442 `IRequestContext.ModuleId` | Open; plan exists, nothing merged | M1 needs its phase 1; M2 and M3 need its phase 2 (the dispatcher stamps the value). Without phase 2 the tag would never appear on a live request |
| #174 phase M1 (single recorder) | Open; plan exists, nothing merged | M2 needs it: `CommandMetricsPipelineBehavior` and `QueryMetricsPipelineBehavior` exist on main, call `TrackSuccess` and `TrackFailure`, and have five test files (the contract test, two guard tests and two unit tests) and two extra `IEncinaMetrics` doubles (`SpyMetrics`); #174 M1 removes them. If the maintainer picks #174 option A instead, M2 would be 16 files (9 + the two behaviors + the five test files, less overlap) and is split in two pull requests: interface, dispatcher and behaviors with their tests, then the new tests |
| ADR-054 | Accepted | D3 (one constants class) and D4 (the rule this copies) |

### Recommended (Not Blocking)

| Dependency | Issue | Notes |
|-----------|-------|-------|
| `encina.request.active` | #174 phase M2 | M2 tags it when present; M2 does not wait for it |
| Behavior and handler spans | #184 phase T1 | M3b waits for it; M3a does not |
| `TenantTelemetry` | #2676 | Independent; its plan does not touch the request instruments |
| Observability guide | #906 | D1 waits for `docs/features/observability.md` |
| Module event bus | #358 | Would let `Encina.Publish` carry a per-handler module (Design Choice 5) |
| Module on message rows | #747, #761, #1164 | Prerequisites of the follow-up for the messaging and retry instruments |
| Dashboards | #187 | A module variable reads the tag `module` once M2 is merged |

---

## Next Steps

1. Link this plan from #5012 and ask the maintainer to answer Dilemmas D2 (helper names), D3, D4 and D5 when work starts (D4 first: it blocks M2 and M3a); Design Choice 4 also needs a comment on #2442 if option B is chosen (its phase 2 must clear an incoming module when the registry is the null instance).
2. Implement M1 once #2442 phase 1 is merged, M2 and M3a once its phase 2 is merged, M3b once #184 phase T1 is merged, D1 once #906 has created the guide page.
3. Open the follow-up for the messaging and retry instruments (`artifacts/issues/module-tag-messaging-instruments.md`) together with its plan, after the maintainer reads this one.
4. Maintainer action on the issue text: the issue says "dispatch activity" and `ModuleActivitySource`; on main `ModuleActivitySource.StartDispatch` has no caller and the request spans are `Encina.Send`, `Encina.Stream` and `Encina.Publish`, as the Summary states (this plan never comments on an issue).

# Implementation Plan: Serilog destructuring policy that masks `[PII]` properties of logged objects

> **Issue**: [#4995](https://github.com/dlrivada/Encina/issues/4995)
> **Type**: Feature (observability, privacy, new satellite package)
> **Related**: #182 (`Encina.Serilog.OpenTelemetry`, plan `docs/plans/serilog-opentelemetry-implementation-plan-182.md`, Design Choice 6: the plan that opens this issue as its follow-up), `Encina.Security.PII` (`IPIIMasker`, `[PII]`, `[SensitiveData]`, `[MaskInLogs]`, `PIILoggerExtensions`), SPEC-002 (the reference application handles health data), ADR-021 and the block registry (EventIds), ADR-062, #906 (observability guide)
> **Complexity**: Low to medium (about 150 lines of production code; one non-obvious trap in how the masker is called, five decisions about placement, wiring and cost)
> **Estimated Scope**: ~330 lines of production code + ~700 lines of tests and benchmarks + 1 README, in three pull requests of 14, 8 and 8 files
> **Milestone**: v0.14.0 Hardening

---

## Summary

### What exists today (read on 2026-12-09, `origin/main` `84323ad86`; the PR review re-read every cited line on `03c71ee64` and they still hold)

- `src/Encina.Security.PII` masks values for Microsoft logging calls only. `IPIIMasker` (`Abstractions/IPIIMasker.cs:37`) has `Mask(string, PIIType)`, `Mask(string, string pattern)`, `MaskObject<T>` and `MaskForLog<T>` (`:151`), and its implementation `PIIMasker` (`PIIMasker.cs:46`, public, constructor `(IOptions<PIIOptions>, ILogger<PIIMasker>, IServiceProvider)`) copies the object through JSON, masks the properties decorated with `[PII]`, `[SensitiveData]` or `[MaskInLogs]` and returns the copy; `PIILoggerExtensions.LogMasked` (`PIILoggerExtensions.cs:66`) wraps it for `ILogger`. No Serilog adapter exists, and `Serilog` is not referenced anywhere in `src/` or `Directory.Packages.props` (the #182 plan adds the first pin).
- `MaskForLog` is fail closed: when masking cannot complete (a strategy throws, the object cannot be serialized, a get-only property cannot take the masked value, a decorated property is not a `string`) it throws, never returning an unmasked copy (`IPIIMasker.cs:140`, `PIIMasker.cs:243-253`, `EnsureMasked` at `:373`). It returns the object itself, unmasked, only when the host sets `PIIOptions.MaskInLogs = false` (`PIIMasker.cs:238`; the opt-out is explicit and `PIIOptionsValidator` logs a warning for it).
- The attributes (`Attributes/PIIAttribute.cs:37`, `SensitiveDataAttribute.cs:33`, `MaskInLogsAttribute.cs:27`) are public, target properties and classes and are `Inherited = true`. The scan that resolves them (`Internal/PIIPropertyScanner.cs:25`) is `internal`, and the package grants `InternalsVisibleTo` only to the test assemblies (`Encina.Security.PII.csproj:29-45`), so a Serilog package cannot reuse it.
- An application that logs `{@Request}` today puts every public property of the object into the log, annotated or not, because Serilog's default destructuring reads them by reflection. Serilog lets a host register an `IDestructuringPolicy` on `LoggerConfiguration.Destructure`; a policy runs before the default destructurer and decides the structure each sink sees.
- The sibling plan #182 settles that its request logging behavior logs metadata only and never a payload (Design Choice 6, option A, recommended and pending the maintainer) and names this feature as the objects the application logs on its own. That plan also owns the `Serilog` pin (`4.4.0`) and the rule that a package namespace `Encina.Serilog.*` shadows the root `Serilog` namespace (use `using` directives, never fully qualified `Serilog.X`).
- No EventId is needed under the recommended design (Design Choice 5); the free slot found for the case the maintainer wants EventIds is recorded in Research.

### What this plan delivers

- An opt-in `PiiDestructuringPolicy : IDestructuringPolicy` that, for a type with at least one decorated property (property-level `[PII]`, `[SensitiveData]` or `[MaskInLogs]`, or a class-level one for its `string` properties), asks `IPIIMasker.MaskForLog` for a masked copy and builds the Serilog structure from that copy: every property declared as `string` is read from the masked copy (so the decorated values and the `SensitiveFieldPatterns` redactions of siblings such as `Password` that the masker applies in the same pass both apply), and every complex property is read from the original through Serilog's own destructuring (nested objects pass through this policy again). A type with no decorated property returns `false` (Serilog's default destructuring, no masker call). The type scan is cached per type (Phase 1).
- The fail-closed rule: whatever goes wrong for a decorated type (the masker throws, the type is a struct the masker cannot take, a getter throws), each decorated property becomes the fixed placeholder `[MASKING FAILED]` (the literal `PIILoggerExtensions.cs:94` already uses), the raw value is never read into the event, the policy never throws and never returns `false` after a failure (a `false` would hand the object to the default destructurer and leak it).
- `Destructure.WithEncinaPii(IPIIMasker)` for `LoggerConfiguration`, and `AddEncinaSerilogPii()` registering the policy as an `IDestructuringPolicy` so hosts that build the logger from services find it (Phases 1 and 2; the exact wiring is Design Choice 2).
- Property tests for the leak invariant and a benchmark of the per-type cache and the masker call (Phases 2 and 3), a README (Phase 3).
- Affected packages: `Encina.Serilog.PII` (new, recommended placement, Design Choice 1); `Encina.Security.PII` is read only; `Encina` core is not touched (no EventId range under the recommendation). Provider category: observability (logging); no database, cache, transport, lock or validation provider.
- Not delivered, with the reason: masking of values logged with `{Obj}` or `{$Obj}` (those render with `ToString()`; no policy sees an annotation there, documented in the README); `SensitiveFieldPatterns` masking of types with no decorated property (Design Choice 4); an `IPIIMasker` change.

---

## Design Choices

<details>
<summary><strong>1. Where the policy lives</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Inside `Encina.Serilog.OpenTelemetry`** (the #182 package) | One Serilog package; no extra package to install | Every host of that package then references `Encina.Security.PII` (and through it `Encina.Security.Audit`), although the package's own behavior logs metadata only and needs no masker; the feature cannot ship before the #182 package exists |
| **B) A new package `Encina.Serilog.PII`** (project references `Encina`, `Encina.Security.PII`; package reference `Serilog`) | The PII dependency reaches only hosts that use the policy; ships independently of #182; follows `Encina.Security.PII`'s own satellite shape | One more package to maintain, name and document |

### Chosen Option: **B — a separate package `Encina.Serilog.PII`** (recommended, pending the maintainer)

### Rationale

- Pay-for-what-you-use (`AGENTS.md` section 1): a host that only wants enrichment and OTLP export pays nothing for masking; a host that logs `{@Request}` of a health-data application opts into the policy and its dependency alone. The issue recommends B for the same reason.
- A wins when the maintainer prefers a single `Encina.Serilog.*` package for discoverability and accepts the PII dependency on every host; the policy and extension files then move with a namespace change and no redesign.
- Class: Dilemma

</details>

<details>
<summary><strong>2. How the policy gets its masker, and how it is wired</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Explicit and DI entry points, the DI one registers the PII services:** `Destructure.WithEncinaPii(IPIIMasker masker)` for code-first configuration (for example inside `UseSerilog((context, services, configuration) => ...)`), and `AddEncinaSerilogPii(Action<PIIOptions>? configurePii = null)` which calls `AddEncinaPII(configurePii)` and registers the policy as an `IDestructuringPolicy` singleton so `ReadFrom.Services` finds it | One masker, configured once through the host's `PIIOptions` (strategies, hash key, `MaskInLogs`); satisfies the registration completeness rule (`AGENTS.md` section 3: an `AddEncina*` method registers every dependency it resolves) | `AddEncinaPII` also registers `PIIMaskingPipelineBehavior<,>` (`ServiceCollectionExtensions.cs:150`), which the host did not ask for; the issue's parameterless `WithEncinaPii()` call does not exist |
| **B) Same entry points, but `AddEncinaSerilogPii` only requires `AddEncinaPII` and fails fast** (an `InvalidOperationException` naming the missing registration at first resolution) | No unrequested behavior is registered | Breaks the registration completeness rule literally; the host must remember a second call and its order |
| **D) A masker-only registration** (a new method in `Encina.Security.PII` that registers `IPIIMasker` and the built-in strategies without the response behavior and the audit `IPiiMasker`) | No side effect on responses or audit | A change to a package the issue declared read only |
| **C) The issue's parameterless `Destructure.WithEncinaPii()` that builds its own `PIIMasker`** (default `PIIOptions`, `NullLogger<PIIMasker>`, an empty provider) | Zero ceremony in a console app | A second masker configured apart from the host's `PIIOptions`: a different hash key, strategies and `MaskInLogs` than the rest of the application, so the same field is masked two ways; the failure warning of the masker (`PIIMasker.cs:251`) goes nowhere |

### Chosen Option: **A — explicit masker overload plus a DI helper that registers the PII services** (recommended, pending the maintainer)

### Rationale

- A masker is configuration (`PIIOptions`); a second, private one (C) is the kind of silent divergence a compliance control must not have. A follows the completeness rule with the one extra registration the host can read in the README; whether `PIIMaskingPipelineBehavior<,>` masks responses or audit is governed by `PIIOptions.MaskInResponses` and `MaskInAuditTrails`, but `PIIOptions.MaskInResponses` defaults to `true` (`PIIOptions.cs:68`), so a host that calls the helper with defaults also gets handler responses of `[PII]` types masked by `PIIMaskingPipelineBehavior<,>`, and `AddEncinaPII` adds `IPIiMasker` with `AddSingleton` (`ServiceCollectionExtensions.cs:143-146`), which wins over the audit opt-out `NullPiiMasker`. Option A therefore has side effects on responses and audit that the README must state; they are the reason option D below exists.
- B wins when the maintainer treats the extra behavior registration as unacceptable surprise or does not want a log-masking helper to change responses or audit; hosts that need that today choose B. D (a helper that registers only `IPIIMasker` and the built-in strategies, with no behavior and no audit coupling) wins for the same maintainer once a masker-only registration exists, but it needs a new registration method in `Encina.Security.PII` and so breaks its read-only status. C wins in a sample application with no DI where one line matters more than a consistent configuration, and the maintainer accepts a private default masker.
- `TryAddEnumerable` rejects a descriptor whose factory returns the service type (`Singleton<IDestructuringPolicy>(sp => ...)`), so the DI helper registers `ServiceDescriptor.Singleton<IDestructuringPolicy, PiiDestructuringPolicy>()`, with the policy's single public constructor taking `IPIIMasker` (the worker must not use a lambda registration there).
- Class: Dilemma

</details>

<details>
<summary><strong>3. How the masked structure is produced</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One `MaskForLog` call per destructured decorated object; read every `string` property from the masked copy and every other property from the original** | The exact output of `LogMasked` and `MaskForLog` (modes, patterns, replacements, hash keys, fail closed), with no masking rule duplicated; nested non-decorated objects still go through Serilog (and through this policy again when they are decorated) | A JSON round trip per decorated object per event: measured by the benchmark of Phase 3; the masker must be called with the runtime type, not `object` (a `T = object` call deserializes to a `JsonElement`, so the policy caches a generic delegate per type) |
| **B) Per-property `IPIIMasker.Mask(value, PIIType)` with the policy's own attribute scan** | No JSON copy; cheaper per event | `Mask(string, PIIType)` ignores the attribute's `Mode`, `Pattern` and `Replacement` and the class-level and precedence rules of `PIIPropertyScanner`, so the policy would mask differently from every other Encina log path |
| **C) Add a per-property API to `IPIIMasker` / a public scanner in `Encina.Security.PII`** | Exact rules and no JSON copy | A public API change to a shipped-shape package (pre-1.0, allowed) that this issue declared read only; wider blast radius and review for a cost not yet measured |

### Chosen Option: **A — one `MaskForLog` call, values read from the masked copy** (recommended, pending the maintainer)

### Rationale

- Output identical to the existing log path for the top-level properties (the masker's `SensitiveFieldPatterns` pass included; a complex property is destructured by Serilog, so sibling-name redaction inside nested objects is not applied, stated in the README) is the property a privacy control needs; the issue names `Mask` and `MaskObject`, but `MaskObject` ignores `[MaskInLogs]`, so `MaskForLog` is the call that matches the log context; the cost (one copy per decorated object, nothing for undecorated types) is measured in Phase 3 before anyone optimizes.
- C wins if the Phase 3 benchmark shows the copy is too slow for the maintainer's logging volume; B wins only if the maintainer accepts masking that differs from `LogMasked`.
- Class: Dilemma

</details>

<details>
<summary><strong>4. Which objects the policy touches</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Only types with a decorated member (the issue: "scans the destructured type for the PII attributes")** | Zero masker work and zero behavior change for every other logged object; no failure mode for plain types | `PIIOptions.SensitiveFieldPatterns` (name-based masking such as `password`, applied by `MaskForLog` to types with no decorated member, `PIIMasker.cs:316`) does not apply to a plain object logged with `{@Obj}` |
| **B) Every destructured object goes through `MaskForLog`** | Name-based patterns also apply in Serilog | A JSON round trip for every logged object, including types that are not serializable (each then fails closed to a placeholder, hiding the whole object); a large hot-path cost for a case the issue did not ask for |

### Chosen Option: **A — decorated types only** (recommended, pending the maintainer)

### Rationale

- The issue's acceptance criterion is about annotated properties, and masking by field name is a different, heuristic control that the host already reaches through `LogMasked`. The README states the limit.
- B wins for a host that relies on `SensitiveFieldPatterns` as its main control and wants Serilog `{@Obj}` to honor it; it would be a separate flag on the policy.
- Class: Dilemma

</details>

<details>
<summary><strong>5. How a masking failure is reported</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Serilog.Debugging.SelfLog` only: one line with the object type name and the exception type name, no message; the masker already logs its own warning (`PIIMasker.cs:251`)** | No `[LoggerMessage]`, no EventId, no new log call from inside a destructuring call; `SelfLog` is Serilog's channel for sink and policy diagnostics and never reaches a sink | A failure is invisible unless `SelfLog` is enabled or the masker's own logger is |
| **B) A `[LoggerMessage]` through an `ILogger` with EventIds in a new range** (slot `60850-60899`, Research) | A structured, queryable failure event; the standard route of `AGENTS.md` section 7 | The logger is usually the Serilog logger being configured: a log call inside a destructuring call re-enters the pipeline for a different event (the masker's own warning at `PIIMasker.cs:251` does the same under option A when the host logger is Serilog, so this con is not exclusive to B); needs a registered range, a block registry row and a `Log.cs` for two or three events |

### Chosen Option: **A — `SelfLog` only** (recommended, pending the maintainer)

### Rationale

- The failure is already surfaced where it can be acted on (the masker's warning with `ForLogging()`), and the policy's own line adds only the type names. Neither line carries a message or a value (`EncinaError.Message` and exception messages never reach logs, `AGENTS.md` section 3).
- B wins when the maintainer wants failures of this policy counted in the log store; Phase 1 then adds `Diagnostics/PiiDestructuringLogMessages.cs` with `60850-60851` and the range registration, which is why the slot is recorded.
- Class: Dilemma

</details>

<details>
<summary><strong>6. When the masker is resolved (the `UseSerilog` bootstrap cycle)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Lazy: the DI-registered policy takes the `IServiceProvider` and resolves `IPIIMasker` on first use** (the `WithEncinaPii(IPIIMasker)` entry point keeps an eager internal constructor) | Works when the logger is built inside `UseSerilog((context, services, configuration) => configuration.ReadFrom.Services(services))`: building the logger resolves `IDestructuringPolicy`, and an eager `IPIIMasker` would need `ILogger<PIIMasker>`, that is an `ILoggerFactory` backed by the logger still being built (a circular resolution, or a masker wired to a not yet ready logger) | A constructor taking `IServiceProvider` is a service locator; the first masking call, not the logger build, discovers a missing registration: a missing masker shows up only on the first log call, as the placeholder in the event |
| **B) Eager `IPIIMasker` constructor, helper documented only for hosts whose logger is bootstrapped before the container** (a static `Log.Logger` bootstrap, `AddSerilog(services)`) | The simplest class; a missing masker fails at provider build | Unusable on the most common host path (`UseSerilog` with `ReadFrom.Services`) if the cycle is real |

### Chosen Option: **A — lazy resolution on first use** (recommended, pending the maintainer)

### Rationale

- The review of this plan flagged the cycle as the known `UseSerilog` hazard; neither a `ValidateOnBuild` test nor reading the code proves it, so Phase 2 starts with a spike on a real host (`UseSerilog` plus `ReadFrom.Services`, a decorated object logged) and records the answer in the PR; if the spike shows no cycle, this choice reverts to the eager constructor of option B with no other change.
- When the lazy resolution fails (no `IPIIMasker` registered, a masker that throws on construction) the policy fails closed per register row C10: the decorated properties get the placeholder; the policy is absent from the pipeline only when the host never registers it, never permissive after a failure.
- B wins when the spike shows no cycle, or the maintainer prefers a constructor without a service locator and accepts that `UseSerilog` hosts use the explicit overload inside the callback.
- Class: Dilemma

</details>

### Register of defaults and semantics

| Id | Choice | Class | Settled by | Verified |
|----|--------|-------|------------|----------|
| C1 | Opt-in: nothing is masked unless the host calls `WithEncinaPii` or `AddEncinaSerilogPii`; no default registration, no module that registers the policy implicitly | Settled | `AGENTS.md` section 1 (pay-for-what-you-use, every feature opt-in); issue "Alternatives Considered" item 3 | adversarial-reviewer 2026-12-09 |
| C2 | Fail closed: on any failure for a decorated type each decorated property becomes the fixed placeholder `[MASKING FAILED]`, the raw value is never read into the event, the policy never throws (Serilog itself catches a throwing policy and emits a scalar naming the exception type, so this is not a leak guard but keeps the non-decorated properties and uses the fixed placeholder) and never returns `false` after a failure (that would hand the object to the default destructurer); `OutOfMemoryException` is not caught, as in `PIILoggerExtensions.cs:90` | Settled | `AGENTS.md` section 3 (compliance and security gates fail closed); issue "Alternatives Considered" item 2; `src/Encina.Security.PII/PIILoggerExtensions.cs:90-96` | adversarial-reviewer 2026-12-09 |
| C3 | No new `EncinaError` code and no `Either`: `IDestructuringPolicy.TryDestructure` returns `bool` by Serilog's contract, so Railway Oriented Programming has no seam here | Settled | ADR-062 (an `ErrorCategory` is chosen where an `EncinaError` is created, none is created); issue "Alternatives Considered" item 4; the Serilog `IDestructuringPolicy` signature | adversarial-reviewer 2026-12-09 |
| C4 | The per-type metadata (decorated property names, the cached generic masker delegate, the readable public instance properties) lives in a `ConcurrentDictionary<Type, ...>` filled with `GetOrAdd`, like `PIIPropertyScanner` | Trivial | `src/Encina.Security.PII/Internal/PIIPropertyScanner.cs:27,39` | adversarial-reviewer 2026-12-09 |
| C5 | Which properties count as decorated: a property-level `[PII]`, `[SensitiveData]` or `[MaskInLogs]` (any type), plus every `string` property when the class carries one of the three (class-level attributes never apply to non-string members, as in `PIIPropertyScanner.cs:123-126`); the policy needs only the union, the masker keeps the precedence rules. The policy mirrors the scanner's filter exactly: `type.GetProperties(BindingFlags.Public \| BindingFlags.Instance)` restricted to `CanRead`, and `GetCustomAttribute<T>(inherit: true)` for the property-level and the class-level lookups. A drift test (Phase 1) runs `MaskForLog` on generated DTOs and asserts the set of properties whose value changed is a subset of the policy's union for every DTO, and the union minus that set contains only properties with an empty or unchanged-by-strategy value | Trivial | `src/Encina.Security.PII/Internal/PIIPropertyScanner.cs:47,51-53,45-67,123-151` | adversarial-reviewer 2026-12-09 |
| C6 | The structure keeps the type tag Serilog's default destructurer uses (`type.Name`) and one property per public readable instance non-indexer property; a getter that throws becomes a scalar naming the exception type only, never its message | Trivial | Serilog 4.x `PropertyValueConverter` (`Serilog.Capturing`): the `typeTag` of the structure is the type name and a getter that throws becomes a scalar naming only the exception type; `AGENTS.md` section 3 (messages never reach logs). The worker re-reads the converter source of the pinned version at the start of Phase 1 | adversarial-reviewer 2026-12-09 |
| C7 | A value that is `null`, a `string`, a primitive, or a collection or dictionary type with no decorated member returns `false` (Serilog destructures the collection and calls this policy again for each element); a collection-derived type that itself carries a decorated member reaches the policy when Serilog asks policies before its collection handling (to be confirmed in the pinned source; if it does not, such a type is destructured as a collection and the README states it) and goes through `MaskForLog`, which throws on a non-object JSON root (`PIIMasker.cs:467-493`), so it fails closed per row C10 | Trivial | Serilog 4.x `PropertyValueConverter` (an `IDestructuringPolicy` is asked per value; the worker re-reads the converter source of the pinned version for the order of the policies against the scalar, dictionary and enumerable handling); `src/Encina.Security.PII/PIIMasker.cs:467-493` | pending re-review (amended after the PR review) |
| C8 | `PIIOptions.MaskInLogs = false` is honored for reference types: the masker returns the object itself (the documented contract) and the policy emits the raw values, as `LogMasked` does. Two limits are intended: (1) a decorated struct always gets the placeholder, even with the opt-out, because `MaskForLog<T>` requires `T : class` and no masker call is possible (a stricter fail-closed rule, tested); (2) the warning for the opt-out lives in `PIIOptionsValidator`, which only the DI path (`AddEncinaPII` with `ValidateOnStart`) runs: a masker built by hand and passed to `WithEncinaPii(IPIIMasker)` with `MaskInLogs = false` emits raw values with no warning, and the policy cannot see the option, so the XML doc of `WithEncinaPii` and the README state it plainly | Settled | `AGENTS.md` section 3 (the only opt-out is explicit; logged on the DI path); `src/Encina.Security.PII/Abstractions/IPIIMasker.cs:131-132,140` (returns the object itself when `MaskInLogs` is false); `src/Encina.Security.PII/PIIMasker.cs:238`; `src/Encina.Security.PII/PIIOptionsValidator.cs` (warning for the opt-out) | adversarial-reviewer 2026-12-09 |
| C9 | Public names: `Encina.Serilog.PII.PiiDestructuringPolicy`, `LoggerDestructuringConfigurationExtensions.WithEncinaPii`, `ServiceCollectionExtensions.AddEncinaSerilogPii`; the casing `Pii` follows the issue and `PiiDestructuringPolicy` rather than `Encina.Security.PII`'s `PIIMasker` (acronym casing is an existing inconsistency of `IPiiMasker` versus `IPIIMasker`) | Dilemma (recommended, pending the maintainer) | Public surface; the issue's names are kept. Alternative: `PIIDestructuringPolicy` to match `PIIMasker`. Recommended: the issue's names | not applicable (Dilemma) |
| C10 | What the structure shows when masking fails for a decorated type: (i) the placeholder only for the decorated properties, every other property raw (leaks sibling secrets such as `Password`, which the success path redacts); (ii) the placeholder for every `string` property of the type, other properties through Serilog; (iii) one scalar placeholder for the whole object. Recommended (ii): no string value of a type known to carry PII or secrets is emitted on the failure path, while numbers, identifiers of other types and nested objects keep the event useful; (iii) wins when the maintainer wants no partial event at all, (i) when diagnostics matter more than siblings. The failure-path test uses a `Password` sibling | Dilemma (recommended, pending the maintainer) | Behavior on the failure path; `AGENTS.md` section 3 (fail closed). | not applicable (Dilemma) |

---

## Implementation Phases

### Phase 1: The Package and the Policy (pull request S1)

> **Goal**: `Destructure.WithEncinaPii(masker)` masks decorated properties of a logged object, fails closed, and is proven with a real Serilog logger (Design Choices 1 to 4, register rows C2, C4 to C8 and C10).

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.Serilog.PII/Encina.Serilog.PII.csproj` following `src/Encina.Security.PII/Encina.Security.PII.csproj` (a new `ProjectGuid` like `:4` there; no `TargetFramework` element, the default of `Directory.Build.props` applies; nullable, `GenerateDocumentationFile`, `PackageReference` to `Serilog` and the private `Microsoft.CodeAnalysis.PublicApiAnalyzers`, `Microsoft.Extensions.DependencyInjection.Abstractions`; `ProjectReference` to `Encina.Security.PII`; `InternalsVisibleTo` for `Encina.UnitTests`, `Encina.GuardTests`, `Encina.PropertyTests` and `Encina.ContractTests`; the two `PublicAPI` files as `AdditionalFiles`; the README packed in Phase 3).
2. **Create** `PiiDestructuringPolicy.cs`: `public sealed class PiiDestructuringPolicy : IDestructuringPolicy`; constructor `(IPIIMasker masker)` with `ArgumentNullException.ThrowIfNull`; `public bool TryDestructure(object value, ILogEventPropertyValueFactory propertyValueFactory, [NotNullWhen(true)] out LogEventPropertyValue? result)`: guard the factory (`ArgumentNullException.ThrowIfNull`); a null value returns `false`; look up the type metadata; no decorated member returns `false`; otherwise call the cached masker delegate inside one `try`, build the `StructureValue` (register row C6) taking every property whose declared type is `string` from the masked copy through `propertyValueFactory.CreatePropertyValue(maskedValue)` (so `MaximumStringLength` applies and the masker's `SensitiveFieldPatterns` redactions of siblings such as `Password` apply) and every other property (numbers, dates, enums, `Uri`, nested objects: the JSON round trip of the copy can change their fidelity) from `propertyValueFactory.CreatePropertyValue(original, destructureObjects: true)`; when the copy is a distinct instance and a decorated non-empty string equals the original, treat it as a failure and emit the placeholder (the masker skips a property whose JSON key differs from the camelCase CLR name, for example with `[JsonPropertyName]`, without throwing: the masker defect is tracked by #1834; the same defense also over-masks a decorated value a strategy legitimately returns unchanged, such as `FullMaskingStrategy` when `visibleStart + visibleEnd >= Length` or `NameMaskingStrategy` on a blank value, which is fail closed and accepted, pinned by a unit test and stated in the README); on any exception other than `OutOfMemoryException` write one `SelfLog` line (object type name and exception type name, nothing else) and build the failure structure of register row C10 (recommended: the placeholder for every `string` property of the type, the factory values for the others inside a second `try` whose own failure yields a single scalar placeholder for the whole object). Resolve the masker as Design Choice 6 says (lazy `IServiceProvider` constructor for the DI registration, recommended). Keep `TryDestructure` under the CRAP limit (complexity 10 or less per method, `AGENTS.md` section 9): split it into small private helpers (`TryMask`, `BuildStructure`, `BuildFailureStructure`, `IsUnchanged`), each with its own tests. The method never throws (apart from the guard) and never returns `false` after the metadata lookup found a decorated member.
3. **Create** `PiiTypeMetadata.cs` (`internal sealed`): per type, the decorated property names (register row C5), the readable properties, and a delegate `Func<IPIIMasker, object, object>` created once with `MakeGenericMethod(type)` over a private generic helper `MaskTyped<T>(IPIIMasker, object) where T : class => masker.MaskForLog((T)obj)`; for a value type no delegate exists and the policy treats it as a masking failure (every decorated property gets the placeholder); a static `ConcurrentDictionary<Type, PiiTypeMetadata>` with `GetOrAdd`, and an `internal static void ClearCache()` for tests, as `PIIPropertyScanner.cs:237` has.
4. **Create** `LoggerDestructuringConfigurationExtensions.cs`: `public static LoggerConfiguration WithEncinaPii(this LoggerDestructuringConfiguration destructure, IPIIMasker masker)`: guard both, `destructure.With(new PiiDestructuringPolicy(masker))`. XML doc: a masker built by hand with `PIIOptions.MaskInLogs = false` emits raw values and no warning is logged (the warning lives in `PIIOptionsValidator` on the DI path; register row C8); the policy applies to `{@Obj}` only; policies run in registration order and an earlier `ByTransforming` for the same type wins.
5. **Edit** `Directory.Packages.props` (add `Serilog` at the version the #182 plan pins, `4.4.0`, unless already present on `main`), `Encina.slnx`, `tests/Encina.UnitTests/Encina.UnitTests.csproj` and `tests/Encina.GuardTests/Encina.GuardTests.csproj` through `mechanical-fixer`; **create** the two `PublicAPI` files and `.github/coverage-manifest/Encina.Serilog.PII.json` through `mechanical-fixer` (lines from the Research table). Run the restore audit and record any advisory in the PR.
6. **Create** `tests/Encina.UnitTests/Serilog/Pii/PiiDestructuringPolicyTests.cs`: a real Serilog `Logger` with an in-memory sink and a real `PIIMasker` (built with `Options.Create(new PIIOptions())`, a null logger and a service provider holding the built-in strategies, or the `AddEncinaPII` provider); cases: a `[PII(PIIType.Email)]` property is masked and the raw email is absent from the rendered event; a `[SensitiveData]` property; a `[MaskInLogs]` property; a class-level `[PII]` masks every string property; a plain property keeps its value; a nested object that is itself decorated is masked through the policy again; a type with no decorated member returns `false` and the masker is never called (a counting `IPIIMasker` wrapper); `MaskInLogs = false` emits raw values (register row C8); concurrent `Parallel.For` calls on one policy. Failure cases with a throwing `IPIIMasker` (NSubstitute): the event carries `[MASKING FAILED]` for the properties row C10 names (with the recommended option every string property, so a `Password` sibling never appears raw on the failure path), the raw value is absent, nothing is thrown, `TryDestructure` returned `true`, and a `SelfLog` capture contains the type names and no message; a decorated `struct` and a decorated non-string property fail closed; a getter that throws yields the exception type only; a sibling `Password` string of a decorated type is redacted by the masker's default `SensitiveFieldPatterns` and never appears raw; a decorated property with `[JsonPropertyName]` yields the placeholder, not the raw value; a decorated struct with `MaskInLogs = false` still gets the placeholder. The tests that enable `SelfLog` or call `PiiTypeMetadata.ClearCache` (static global state) run in one non-parallel xUnit collection. A decorated value a strategy returns unchanged yields the placeholder (pins the equality defense). `PiiTypeMetadataTests.cs` covers the scan (property-level, class-level, inherited attribute, indexer skipped, cache hit) and the drift test of register row C5 (generated DTOs through the real `MaskForLog`).
7. **Create** `tests/Encina.GuardTests/Serilog/Pii/PiiDestructuringGuardTests.cs`: null `masker` on the constructor and on `WithEncinaPii`, null `destructure`, null `propertyValueFactory`; a null `value` returns `false` (valid, not an exception).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT:
Encina (.NET 10, C# 14, pre-1.0, no compatibility layers). Issue #4995, plan docs/plans/serilog-pii-destructuring-implementation-plan-4995.md,
phase 1. A new package Encina.Serilog.PII holds a Serilog IDestructuringPolicy that masks the properties decorated with the
Encina.Security.PII attributes when an application logs an object with {@Obj}. Encina.Security.PII is read only: do not edit it.
IPIIMasker.MaskForLog<T> (src/Encina.Security.PII/Abstractions/IPIIMasker.cs) returns a masked copy of T or throws (fail closed).

TASK:
1. Create the project, PiiDestructuringPolicy, PiiTypeMetadata and the WithEncinaPii extension as the plan lists.
2. Add the Serilog pin (if absent), the project to Encina.slnx and the references from Encina.UnitTests and Encina.GuardTests.
3. Add the unit and guard tests with a real Serilog Logger and an in-memory sink.

KEY RULES:
- Call MaskForLog with the RUNTIME type through a delegate cached per type (MakeGenericMethod over a private generic helper);
  MaskForLog<object> deserializes to a JsonElement and masks nothing.
- Read every property declared as string from the masked copy (decorated values and SensitiveFieldPatterns redactions of siblings such
  as Password), never from the original; read every other property from the original through propertyValueFactory.CreatePropertyValue(value, true)
  (the JSON round trip of the copy can change non-string values).
- Failure structure per register row C10; the masker is resolved as Design Choice 6 says; keep every method at complexity 10 or less
  (CRAP gate): split TryDestructure into small helpers.
- Defense against a masker that silently skips a property (it resolves JSON keys as camelCase of the CLR name and ignores
  [JsonPropertyName], so such a property comes back unmasked without an exception): when the copy is a distinct instance and a
  decorated string is non-empty and equal to the original, emit the placeholder. A masker that returns the same instance (MaskInLogs=false) is the opt-out.
- Fail closed: any exception except OutOfMemoryException gives the placeholder "[MASKING FAILED]" for each decorated property; never
  throw, never return false once a decorated member was found; never log a value or an exception message (SelfLog gets type names only).
- A type with no decorated member returns false without calling the masker.
- The package namespace Encina.Serilog.PII and the test namespace Encina.UnitTests.Serilog shadow the root Serilog namespace: use
  using directives, never fully qualified Serilog.X references.
- Edit source only with Edit/Write; no [Obsolete]; tests use Shouldly through Encina.Testing.Shouldly and execute real code; guard tests
  for every public constructor and method with parameters; PublicAPI files, the manifest and the pins go through mechanical-fixer.

REFERENCE FILES:
- src/Encina.Security.PII/PIILoggerExtensions.cs (placeholder and failure pattern)
- src/Encina.Security.PII/Internal/PIIPropertyScanner.cs (scan rules, cache shape)
- src/Encina.Security.PII/Encina.Security.PII.csproj (project shape)
- docs/plans/serilog-opentelemetry-implementation-plan-182.md (Serilog pin, namespace rule)
```

</details>

---

### Phase 2: DI Registration and the Leak Invariant (pull request S2)

> **Goal**: `AddEncinaSerilogPii` registers the policy so hosts that build the logger from services find it, and a property test proves the raw value of a decorated property never appears in a rendered event (Design Choice 2).

<details>
<summary><strong>Tasks</strong></summary>

0. **Spike first (Design Choice 6):** on a real generic host, call `UseSerilog((context, services, configuration) => configuration.ReadFrom.Services(services))` with `AddEncinaSerilogPii()` and log a decorated object with `{@Obj}`; record in the PR whether resolving `IDestructuringPolicy` while the logger is built cycles through `IPIIMasker`, `ILogger<PIIMasker>` and `ILoggerFactory`. If it does, the DI registration uses lazy resolution: because the built-in provider cannot pick between two public constructors of one type, the registered type is an `internal sealed` subclass or sibling of `PiiDestructuringPolicy` whose single constructor takes `IServiceProvider` and resolves `IPIIMasker` on first use (the exact shape is stated in the PR); a missing registration or a masker that throws then fails closed per register row C10. If it does not, register the policy with the eager `IPIIMasker` constructor and say so in the PR.
1. **Create** `ServiceCollectionExtensions.cs`: `public static IServiceCollection AddEncinaSerilogPii(this IServiceCollection services, Action<PIIOptions>? configurePii = null)`: guard `services`; `services.AddEncinaPII(configurePii)` (Design Choice 2, option A); `services.TryAddEnumerable(ServiceDescriptor.Singleton<IDestructuringPolicy, PiiDestructuringPolicy>())` (a type-based descriptor: `TryAddEnumerable` rejects a factory); a null `configurePii` is valid. At the start of the phase confirm what `AddEncinaPII` registers and that `PIIMaskingPipelineBehavior<,>` changes nothing unless `MaskInResponses` or `MaskInAuditTrails` are on, and state the answer in the PR.
2. **Edit** `PublicAPI.Unshipped.txt` and the manifest through `mechanical-fixer`; add `changelog.d/4995-serilog-pii-destructuring.added.md` through `mechanical-fixer`.
3. **Create** `tests/Encina.UnitTests/Serilog/Pii/PiiRegistrationTests.cs`: a provider built with `ValidateOnBuild` and `ValidateScopes` resolves `IEnumerable<IDestructuringPolicy>` containing one `PiiDestructuringPolicy`, a second `AddEncinaSerilogPii` call adds none, `IPIIMasker` resolves; the test calls `AddLogging()` first (`AddEncinaPII` does not register logging, so `ILogger<PIIMasker>` would fail the `ValidateOnBuild` provider); a logger configured with `ReadFrom.Services` (the package `Serilog.Extensions.Hosting`, a new pin of this phase, versioned with the Serilog pin) in the host of the spike, otherwise `Destructure.With(sp.GetServices<IDestructuringPolicy>().ToArray())`, masks a decorated property end to end; the application's own `IPIIMasker` registered before the call wins (`TryAdd`).
4. **Edit** the guard test file (null `services`; a null `configurePii` is valid).
5. **Create** `tests/Encina.PropertyTests/Serilog/Pii/PiiDestructuringPropertyTests.cs` (FsCheck through `Encina.Testing.FsCheck`): for generated decorated objects (random strings of random lengths and characters in `[PII]` and `[SensitiveData]` properties of a generated DTO type), the rendered event never contains a decorated raw value of length at least the masker's reveal threshold of its strategy (the invariant is narrowed to such values because a strategy may legitimately reveal a short prefix or suffix; the unit tests assert the exact masked output), and the event of a throwing masker never contains it at all, including DTO variants with `[JsonPropertyName]` and `[JsonIgnore]` on a decorated property; an undecorated string is unchanged. **Edit** `tests/Encina.PropertyTests/Encina.PropertyTests.csproj` to reference the package, through `mechanical-fixer`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT:
Issue #4995 plan docs/plans/serilog-pii-destructuring-implementation-plan-4995.md, phase 2. Phase 1 merged: the package, PiiDestructuringPolicy and
WithEncinaPii exist. AddEncinaPII (src/Encina.Security.PII/ServiceCollectionExtensions.cs:99) registers IPIIMasker with TryAdd.

TASK:
1. Add AddEncinaSerilogPii as the plan lists: AddEncinaPII(configurePii) then TryAddEnumerable of the policy as IDestructuringPolicy.
2. Add the registration unit tests (provider built with ValidateOnBuild and ValidateScopes), the guard tests and the FsCheck leak
   invariant property test; the PublicAPI, manifest, test-project reference and changelog fragment go through mechanical-fixer.

KEY RULES:
- TryAddEnumerable needs a type-based descriptor (ServiceDescriptor.Singleton<IDestructuringPolicy, PiiDestructuringPolicy>()); a factory
  descriptor throws. The policy's single public constructor takes IPIIMasker.
- The property test asserts on the rendered event (every property value, ToString of the structure), not on internal state; generated raw
  values must be long enough that the masker's strategy cannot legitimately reveal them whole (see MaskingOptions and the strategies).
- Tests execute real package code: a real PIIMasker, a real Serilog Logger, an in-memory sink; no reflection-only tests.

REFERENCE FILES:
- src/Encina.Security.PII/ServiceCollectionExtensions.cs
- src/Encina.Serilog.PII (phase 1)
- tests/Encina.UnitTests/Security/PII/PIILoggerExtensionsTests.cs (how a real masker is built in tests)
```

</details>

---

### Phase 3: Benchmark, Justifications and README (pull request S3)

> **Goal**: The per-type cache and the masker call are measured (the issue marks destructuring a hot path), the skipped test types are justified, and the package is documented.

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `tests/Encina.BenchmarkTests/Encina.Serilog.PII.Benchmarks/` (`Encina.Serilog.PII.Benchmarks.csproj`, `Program.cs` with `BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args, config)`, `PiiDestructuringBenchmarks.cs`) following `tests/Encina.BenchmarkTests/Encina.Security.PII.Benchmarks/`: an undecorated type (the `false` path, cache hit), a decorated type with one and with five decorated properties, a nested decorated object, and a baseline of Serilog's default destructuring of the same object; results to `artifacts/performance/`. **Edit** `Encina.slnx` through `mechanical-fixer`. Verify the filter with `--list flat --filter "*PiiDestructuring*"` before a full run, and record the measured numbers in the PR (Design Choice 3, option C trigger).
2. **Create** the justification files `tests/Encina.IntegrationTests/Serilog/Pii/PiiDestructuringPolicy.md` and `tests/Encina.LoadTests/Serilog/Pii/PiiDestructuringPolicy.md` in the format of `AGENTS.md` section 9: no external system exists (the policy runs inside Serilog in process), and concurrency is covered by the unit test with `Parallel.For` and by the stateless, `ConcurrentDictionary`-backed design.
3. **Create** `src/Encina.Serilog.PII/README.md` through `docs-writer`: install, the two entry points, a before and after of `{@Request}`, the `{@}`-only limit, the placeholder, the `MaskInLogs = false` opt-out, the `SensitiveFieldPatterns` limit (Design Choice 4), the policy-order note and the namespace caution; link the observability guide #906 and the `Encina.Serilog.OpenTelemetry` package. **Edit** the csproj to pack the README through `mechanical-fixer`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT:
Issue #4995 plan docs/plans/serilog-pii-destructuring-implementation-plan-4995.md, phase 3. Phases 1 and 2 merged: the policy, WithEncinaPii and
AddEncinaSerilogPii exist and are tested.

TASK:
1. Add the benchmark project (undecorated, one decorated property, five, nested, Serilog default baseline) and run it with --job short;
   record the numbers.
2. Add the two justification .md files for integration and load tests in the AGENTS.md section 9 format.
3. README through docs-writer; project packing and slnx through mechanical-fixer.

KEY RULES:
- BenchmarkSwitcher.FromAssembly(...).Run(args, config), never BenchmarkRunner.Run<T>(); materialize, never return IQueryable;
  results under artifacts/performance/.
- The README never types coverage or benchmark figures by hand; the benchmark numbers go in the PR.
- No emojis in docs; English only.

REFERENCE FILES:
- tests/Encina.BenchmarkTests/Encina.Security.PII.Benchmarks (project, Program.cs, PIIMaskerBenchmarks.cs)
- src/Encina.Security.PII/README.md
- .claude/skills/encina-docs/SKILL.md (house style for the README)
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Provision | Use in this feature |
|--------|-----------|---------------------|
| Serilog 4.x | `IDestructuringPolicy.TryDestructure(object, ILogEventPropertyValueFactory, out LogEventPropertyValue?)`; `LoggerDestructuringConfiguration.With`; `StructureValue`, `ScalarValue`; `Serilog.Debugging.SelfLog` | Phase 1 (verified against the 4.x documentation file at the start of the phase) |
| `Encina.Security.PII` | `IPIIMasker.MaskForLog` (fail closed), `[PII]`, `[SensitiveData]`, `[MaskInLogs]`, `PIIOptions.MaskInLogs` | Design Choices 2 to 4, register rows C2, C5, C8 |
| `AGENTS.md` sections 1 and 3 | Opt-in, pay-for-what-you-use, fail closed, messages never reach logs, registration completeness | Register rows C1, C2; Design Choices 1 and 2 |
| ADR-062 | An `ErrorCategory` is chosen where an `EncinaError` is created | Register row C3 |
| ADR-021 and the block registry | EventIds registered first; `10000+` zone | Design Choice 5 (option B only) |
| GDPR Art. 5(1)(c), Art. 9 and Art. 25 | Data minimisation, special categories, data protection by design (the reference application logs health data) | Why masking belongs to the 1.0 Serilog story (not legal advice) |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `IPIIMasker.MaskForLog<T>`, `IPIIMasker.Mask` | `src/Encina.Security.PII/Abstractions/IPIIMasker.cs:37,151` | The masking engine the policy calls; fails closed by throwing, honors `PIIOptions.MaskInLogs` |
| `PIIMasker` | `src/Encina.Security.PII/PIIMasker.cs:46,234` | Public implementation; `MaskForLog` copies the object through JSON and masks the annotated properties of the log context |
| `PIIAttribute`, `SensitiveDataAttribute`, `MaskInLogsAttribute` | `src/Encina.Security.PII/Attributes/` | The three public attributes the policy scans (property and class level, `Inherited = true`) |
| `PIIPropertyScanner` | `src/Encina.Security.PII/Internal/PIIPropertyScanner.cs:25` | Internal per-type cache with `ConcurrentDictionary`; the policy cannot reach it (no `InternalsVisibleTo`), so it keeps its own cache of the same shape |
| `PIILoggerExtensions.LogMasked` | `src/Encina.Security.PII/PIILoggerExtensions.cs:66-97` | Fail-closed pattern to reuse: the `[MASKING FAILED]` placeholder and `ex.ForLogging()` |
| `AddEncinaPII` | `src/Encina.Security.PII/ServiceCollectionExtensions.cs:99` | Registers `IPIIMasker` as singleton (`TryAdd`), options with `ValidateOnStart`; the DI helper of this feature builds on it |
| `ForLogging()` | `src/Encina/Diagnostics/RedactedException.cs:150` | Exception type and stack trace without the message (used by the masker; the policy writes type names only) |
| Satellite project shape | `src/Encina.Security.PII/Encina.Security.PII.csproj` | Template for the csproj (`InternalsVisibleTo` list, `PublicAPI` `AdditionalFiles`, README pack) |
| Serilog plan for the sibling package | `docs/plans/serilog-opentelemetry-implementation-plan-182.md` | Design Choice 6 (metadata only, this feature is its follow-up), the Serilog pin and the namespace-shadowing rule |
| PII benchmarks | `tests/Encina.BenchmarkTests/Encina.Security.PII.Benchmarks/` | Template for the Phase 3 benchmark project |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Serilog.PII` | none under the recommended Design Choice 5 (option A, `SelfLog`) | If the maintainer picks option B, the next free 50-id slot of the current Observability and platform block (60000-60999) is `60850-60899` on `origin/main` `84323ad86`: the block registry lists reserved rows to 60349 and the plans on `main` claim slots up to `60800-60849` (#446), so `60850` is the first unclaimed slot; Phase 1 then registers the range in `EventIdRanges.cs`, the registry and the `AssemblyRanges` map of `EncinaEventIdAllocationTests`, and uses ids `60850-60851` (masking failed, type and exception type; getter failed). Re-check against the registry, `docs/plans` and the open `docs/plan-*` branches right before the code pull request |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| New source | 5 | S1: csproj, policy, metadata, extension; S2: `ServiceCollectionExtensions.cs` |
| New tests and benchmark | 8 | S1: policy, metadata and guard tests; S2: registration and property tests; S3: benchmark csproj, `Program.cs`, benchmark class |
| Edited config and tests | 8 | S1: `Directory.Packages.props`, `Encina.slnx`, `UnitTests.csproj`, `GuardTests.csproj`; S2: guard test file, `PropertyTests.csproj`; S3: `Encina.slnx`, package csproj (README pack); all through `mechanical-fixer` except the guard test file |
| Manifest, `PublicAPI`, changelog | 6 | S1: manifest and two `PublicAPI` files; S2: manifest edit, `PublicAPI.Unshipped.txt` edit, changelog fragment; all through `mechanical-fixer` |
| Justification and README | 3 | S3: two justification `.md` files and the README (`docs-writer`) |

| PR | Content | Files | Lines (est.) |
|----|---------|-------|--------------|
| S1 | Package, policy, metadata, extension, unit and guard tests, pin, solution and test references | 14 | ~850 |
| S2 | DI helper, registration and property tests, changelog | 8 | ~450 |
| S3 | Benchmark project, two justification files, README | 8 | ~350 |

Every pull request builds and passes alone; the pull request of this plan itself is one file. Per-file coverage targets (per flag, one sentence each), written to `.github/coverage-manifest/Encina.Serilog.PII.json` together with its package-level `targets` (unit, guard, property, in the shape of `Encina.Security.PII.json`); the changed methods reach full line coverage (CRAP gate):

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `PiiDestructuringPolicy.cs` | 95 | 25 | 0 | 60 | 0 | A real logger drives every branch (decorated, undecorated, failure, nested, struct, getter failure); guard covers the constructor, factory and null-value lines only (the bulk is the fail-closed structure builder, behavior covered by unit tests, so 25 rather than a higher figure); the property test runs the success and failure paths on generated objects; the package adds a public class and two public extension methods but no interface or abstract class, so there is nothing for a contract test to pin (the issue marks contract tests not required) |
| `PiiTypeMetadata.cs` | 95 | 0 | 0 | 60 | 0 | Property-level, class-level, inherited, indexer and cache-hit cases are unit tests; the internal type has no parameter to guard |
| `LoggerDestructuringConfigurationExtensions.cs` | 90 | 85 | 0 | 0 | 0 | A real `LoggerConfiguration` runs it; guard covers both null arguments; nothing worth a property |
| `ServiceCollectionExtensions.cs` | 90 | 85 | 0 | 0 | 0 | The registration test builds the provider with `ValidateOnBuild` and `ValidateScopes`; guard covers the null `services` and the nullable `configurePii` |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
You are implementing issue #4995 - a Serilog destructuring policy that masks PII-decorated properties of logged objects - in three small
pull requests (S1 to S3). Read the maintainer's answers to Design Choices 1 to 6 and register rows C9 and C10 first; the plan is
docs/plans/serilog-pii-destructuring-implementation-plan-4995.md.

PROJECT CONTEXT:
- Encina is a .NET 10 / C# 14 library; pre-1.0, no backward compatibility, best solution always; edit source only with the Edit/Write
  tools; PublicAPI, manifests, pins, solution and test-project references and changelog fragments through mechanical-fixer; the README
  through docs-writer.
- Encina.Security.PII is read only. The new package Encina.Serilog.PII references it and Serilog; its namespace shadows the root
  Serilog namespace, so use using directives, never fully qualified Serilog.X.
- Fail closed (AGENTS.md section 3): any failure for a decorated object gives the placeholder "[MASKING FAILED]" for each decorated
  property; the policy never throws and never returns false after finding a decorated member; no value and no exception message is ever
  logged; opt-in only.

IMPLEMENTATION OVERVIEW:
1. S1: Encina.Serilog.PII project, PiiDestructuringPolicy, PiiTypeMetadata (per-type cache and a cached generic MaskForLog delegate),
   Destructure.WithEncinaPii(IPIIMasker), Serilog pin, unit and guard tests.
2. S2: AddEncinaSerilogPii (AddEncinaPII plus TryAddEnumerable of the policy as IDestructuringPolicy), registration tests, FsCheck leak
   invariant, changelog fragment.
3. S3: benchmark project, integration and load justification files, README.

KEY PATTERNS:
- Call MaskForLog with the runtime type through a delegate cached per type; read decorated values from the masked copy, every other
  property from the original through the property value factory.
- A real Serilog Logger with an in-memory sink and a real PIIMasker in tests; never reflection only; guard tests for every public
  constructor and method with parameters (a nullable configure or a null value that is valid gets a valid-result test).
- TryAddEnumerable needs a type-based descriptor; BenchmarkSwitcher, never BenchmarkRunner.Run<T>().

REFERENCE FILES:
- src/Encina.Security.PII/Abstractions/IPIIMasker.cs, PIIMasker.cs, PIILoggerExtensions.cs, Internal/PIIPropertyScanner.cs,
  ServiceCollectionExtensions.cs, Encina.Security.PII.csproj
- tests/Encina.BenchmarkTests/Encina.Security.PII.Benchmarks
- docs/plans/serilog-opentelemetry-implementation-plan-182.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | The per-type metadata cache is internal to the policy, not a read of data worth an `ICacheProvider`. |
| 2 | OpenTelemetry | ❌ N/A | A logging feature: no span and no metric; the masker has its own optional tracing (`PIIOptions.EnableTracing`), not changed here. |
| 3 | Structured Logging | ✅ Phase 1 | The policy is the structured-logging masking control; failures write a `SelfLog` line with type names only (Design Choice 5, option A) and the masker logs its own warning, so no `[LoggerMessage]` and no EventId is allocated; the free slot `60850-60899` is recorded for option B. |
| 4 | Health Checks | ❌ N/A | Nothing checkable; `PIIHealthCheck` already covers the masker. |
| 5 | Validation | ❌ N/A | No external input; the arguments are guarded with `ArgumentNullException`, and the PII options keep their own validator. |
| 6 | Resilience | ❌ N/A | In process, no external call. |
| 7 | Distributed Locks | ❌ N/A | No shared state beyond a thread-safe in-process cache. |
| 8 | Transactions | ❌ N/A | Logging is non-transactional. |
| 9 | Idempotency | ❌ N/A | Masking is deterministic and repeatable for a given configuration. |
| 10 | Multi-Tenancy | ❌ N/A | No tenant data is stored or composed; the policy sees only the object being logged. |
| 11 | Module Isolation | ❌ N/A | Cross-module by design: it applies to any logged object. |
| 12 | Audit Trail | ❌ N/A | Masking in logs is not an audit event; audit masking is `IPiiMasker.MaskForAudit` of `Encina.Security.PII`. |

---

## Prerequisites & Dependencies

### Required Prerequisites

| Prerequisite | Status | Notes |
|-------------|--------|-------|
| `Encina.Security.PII` with `IPIIMasker.MaskForLog` | On `main` | Fail closed, `MaskInLogs` opt-out |
| `Serilog` central pin restores without an audit failure | Checked at the start of Phase 1 | Same version as #182 (`4.4.0` in its plan); the first pull request to land adds it |

### Recommended (Not Blocking)

| Dependency | Issue | Notes |
|-----------|-------|-------|
| `Encina.Serilog.OpenTelemetry` | #182 | The sibling package; Design Choice 1 (option A) would place this policy there |
| Observability guide | #906 | Documents the masking route next to the logging route |

---

## Next Steps

1. Link this plan from #4995 and ask the maintainer to answer Design Choices 1 to 6 and register rows C9 and C10 when work starts; Design Choices 1 (package), 3 (mechanism and cost) and 6 (masker resolution, settled by the Phase 2 spike) are the ones that change structure.
2. The masker defect (`MaskForLog` returns a decorated property unmasked, without throwing, when its JSON key differs from the camelCase CLR name, for example with `[JsonPropertyName]`) is tracked by #1834; the policy's equality defense (Phase 1) covers the Serilog path meanwhile, and no new issue is needed.
3. Implement S1 to S3 in order after the answers; the benchmark of S3 decides whether Design Choice 3 option C is opened as its own issue.

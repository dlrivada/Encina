# Implementation Plan: Reachability Health Checks for the Jaeger, Zipkin and Serilog OTLP Exporter Endpoints

> **Issue**: [#5010](https://github.com/dlrivada/Encina/issues/5010)
> **Type**: Feature (observability, health checks)
> **Complexity**: Low-medium (one shared check extracted from the probe of #1049, three registrations, five pull requests of 9 to 12 files)
> **Estimated Scope**: ~330 lines of production code + ~1700 lines of tests, documentation and manifests, in five pull requests (H1a, H1b, H2, H3 and H4)
> **Specification**: ADR-054 (settled points 1 and 2); ADR-062; `AGENTS.md` sections 3, 6 and 9
> **Depends on**: [#1049](https://github.com/dlrivada/Encina/issues/1049) (the probe; plan on `main`, no code), [#613](https://github.com/dlrivada/Encina/issues/613) (Jaeger), [#614](https://github.com/dlrivada/Encina/issues/614) (Zipkin), [#182](https://github.com/dlrivada/Encina/issues/182) (Serilog sink); every plan is on `main` and no code of any of them is
> **Related**: [#1043](https://github.com/dlrivada/Encina/issues/1043), [#622](https://github.com/dlrivada/Encina/issues/622), [#906](https://github.com/dlrivada/Encina/issues/906), [#180](https://github.com/dlrivada/Encina/issues/180)

---

## Summary

A failed export is silent: the OpenTelemetry SDK drops the batch and reports only through its self-diagnostics, so a dead collector or a firewall change shows up as "no traces in Jaeger". The plan of #1049 adds a reachability check for the one endpoint of `EncinaOpenTelemetryOptions`. The plans of #613, #614 and #182 add three more endpoints (the Jaeger OTLP exporter, the Zipkin exporter and the Serilog OTLP sink) that no check covers. This plan makes the probe of #1049 reusable and registers one check per configured exporter endpoint: `encina-jaeger-exporter`, `encina-zipkin-exporter` and `encina-serilog-otlp`.

1. **One shared check, no copy.** `ExporterEndpointHealthCheck : IEncinaHealthCheck` takes a name, an already resolved `Uri` and `ExporterEndpointHealthCheckOptions` (`Timeout` 2 s, `DegradedThreshold` 500 ms, `FailureStatus`), opens a bounded TCP connection with a timeout from `TimeProvider`, and maps the outcome. The connect, timeout and outcome mapping move out of `OtlpExporterHealthCheck` (#1049) into one internal probe that both classes call: a behavior-preserving extraction proven by the tests of #1049 (Phase 1).
2. **Three opt-in registrations.** `JaegerOptions`, `ZipkinOptions` and, for the Serilog sink, a registration method of its own, each gain `AddHealthCheck` (default `false`) and `ConfigureHealthCheck`. The endpoint is resolved through the same code path that configures the exporter, so the check probes the endpoint the exporter really uses, including a `ConfigureExporter` override and the SDK environment variables (Phases 2 to 4). The flag is read at registration time by running the host's `configure` delegate once on a fresh options object (register row C14).
3. **No telemetry of its own.** A result carries a fixed reason and the latency, never the endpoint (a URI can carry credentials). The shared check logs nothing (it lives in an assembly whose EventId range it cannot use, Phase 6); the per-check gauge is the publisher of #622.
4. **What differs from the issue text.** The issue says the checks derive from `EncinaHealthCheck`; that base turns a caller's cancellation into `Unhealthy` (`src/Encina.Messaging/Health/EncinaHealthCheck.cs:81-83`), which the plan of #1049 avoids by implementing the interface directly (Design Choice 5). The three checks share one implementation type, and `TryAddEnumerable` deduplicates by implementation type, so a naive registration would silently drop two of them (register row C8).

**Standards**: OTLP receiver ports (4317 gRPC, 4318 HTTP); Zipkin v2 span endpoint; `AGENTS.md` section 3 (credentials never printed, `EncinaError.Message` never reaches logs, registration completeness).

**Estimated scope**: 5 pull requests, about 53 files in total (the per-pull-request table is in Research, with every test file, manifest and changelog fragment counted); every pull request builds and passes alone and stays at 12 files or fewer and under 1500 lines.

**Affected packages**: `Encina.Messaging` or `Encina.OpenTelemetry` (Design Choice 3), `Encina.OpenTelemetry` (Jaeger, folder `Jaeger/`, under the recommended Design Choice 1 of #613), `Encina.OpenTelemetry.Zipkin` (new package of #614), `Encina.Serilog.OpenTelemetry` (new package of #182).

**Provider category**: Observability (OpenTelemetry exporters); none of the database, cache, transport or lock matrices applies (no provider-specific code).

**Open Dilemmas** (each is a Design Choice below, recommended and pending the maintainer):

- Dilemma D1: failure status default (`Degraded` recommended).
- Dilemma D2: probe kind (TCP connect recommended).
- Dilemma D3: where the shared check and probe live (`Encina.Messaging.Health` recommended).
- Dilemma D4: how the Serilog sink endpoint reaches dependency injection (the same delegate recommended).
- Dilemma D5: the check contract and the base class (direct `IEncinaHealthCheck` recommended).
- Dilemma D6: the options type of the shared check (a new type recommended).
- Dilemma D7: when the `AddHealthCheck` flag is read (at registration time, running the host delegate once more, recommended; register row C14).

**Not delivered, with the reason**: an HTTP probe of the backend health path (Design Choice 2, option B); a check for the Prometheus scrape endpoint of #180 (Prometheus pulls from the application, so there is no exporter endpoint to probe); per-signal `OTEL_EXPORTER_OTLP_*_ENDPOINT` variables (the plan of #1049 does not read them either).

**What the code does today** (`origin/main` at `04ff8106a`):

- `IEncinaHealthCheck` (`src/Encina.Messaging/Health/IEncinaHealthCheck.cs`) has `Name`, `Tags` (`IReadOnlyCollection<string>`) and `CheckHealthAsync(CancellationToken)`; `HealthStatus` orders `Unhealthy = 0`, `Degraded = 1`, `Healthy = 2` (`HealthCheckResult.cs`).
- `AddEncinaHealthChecks` (`src/Encina.AspNetCore/Health/HealthCheckBuilderExtensions.cs:81-89`) adds one registration named `encina`, tagged `encina` and `ready` (`:32`), that wraps `GetServices<IEncinaHealthCheck>()` in `CompositeEncinaHealthCheck`; the composite takes the worst status (`CompositeEncinaHealthCheck.cs:63`) and maps `Degraded` and `Unhealthy` separately (`:87-92`). Inner `Tags` are not read by the composite, so what keeps an instance in rotation is the status the check returns, not its tags (Design Choice 1). The composite awaits its inner checks one after the other, so with the OTLP check and the three of this plan enabled and a dead network one readiness request costs up to four times `Timeout` (8 s at the default); the READMEs say so and a host can lower `Timeout` (Phase 8).
- `AddEncinaOutbox` (`HealthCheckBuilderExtensions.cs:108-131`) is the precedent for a check that must not affect readiness (`CombineTagsWithoutReady`, `DefaultTagsWithoutReady` at `:38`).
- `Encina.OpenTelemetry` has no `IEncinaHealthCheck` implementation today (its two checks are `IHealthCheck`) and no Jaeger, Zipkin or Serilog code; `Encina.Messaging` references only `Encina` and three Microsoft abstraction packages (`src/Encina.Messaging/Encina.Messaging.csproj`).
- `tests/Encina.UnitTests/Messaging/Health/HealthCheckExceptionMessageLeakStaticScanTests.cs` scans checks for exception messages that reach results; the new check must pass it.

---

## Design Choices

<details>
<summary><strong>1. Failure status default (the issue's Dilemma D1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Degraded` by default; `FailureStatus` on the options makes it `Unhealthy` per deployment** | Lost telemetry never takes an instance out of rotation: the composite is tagged `ready` and the worst status wins (`CompositeEncinaHealthCheck.cs:63`), so one `Unhealthy` inner check turns the whole `encina` registration `Unhealthy` | Differs on purpose from the OTLP check of #1049, whose refusal, DNS failure and timeout are fixed `Unhealthy` (its register row C4 and Phase 3 task 4), unless the maintainer extends `FailureStatus` to it; an operator who wants an alarm must alert on `Degraded` or set the option |
| **B) `Unhealthy` by default** | One rule for all four exporter checks; a missing backend is loud | A dead Jaeger or Zipkin, which is observability and not the product, can drain every pod behind a readiness probe |

### Chosen Option: **A — `Degraded` default** (recommended, pending the maintainer)

### Rationale

- A wins for a typical deployment where the trace backend is not part of the service level; B wins where missing traces is an incident (a regulated environment that must prove its audit trail is exported) and the platform restarts or removes an instance on `Unhealthy`. The property exists either way, so the answer changes only the default. The plan of #1049 does not ask this question (its OTLP check is `Unhealthy`, fixed), so this choice also decides whether the OTLP check gets the same `FailureStatus` property: without it the four exporter checks have two defaults (three `Degraded`, one `Unhealthy`); with it the answer applies to all four and #1049 gains one option when its code is written.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Probe kind (the issue's Dilemma D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) TCP connect with a timeout** (the probe of #1049) | Works for gRPC and HTTP endpoints, needs no payload and no per-backend knowledge, sends no telemetry; one probe for all four checks | Proves that something listens, not that the backend accepts spans |
| **B) An HTTP request to the backend health or query path** (Jaeger UI port, Zipkin `/health`) | Proves more: the application layer answers | The exporter endpoint is not the UI port, so the options need a second address per backend; per-backend knowledge in the helpers; the Serilog sink would need its own rule |

### Chosen Option: **A — TCP connect** (recommended, pending the maintainer)

### Rationale

- A wins when the question is "can the exporter reach its target"; B wins when the network is open but the backend is down behind a proxy that still accepts connections. The optional HTTP `HEAD` of #1049 (`ProbeHttpEndpoint`) stays an OTLP-only switch and is not copied to the other checks.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Where the shared check and probe live</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Encina.OpenTelemetry`, folder `Health/`, public `ExporterEndpointHealthCheck`** | Observability code stays in the observability package; the probe of #1049 is already planned there | `Encina.Serilog.OpenTelemetry` (planned to reference only `Encina`) would reference `Encina.OpenTelemetry`, which pulls eight project references including `Encina.EntityFrameworkCore` and `Encina.Caching` (`Encina.OpenTelemetry.csproj`) |
| **B) `Encina.Messaging`, folder `Health/`, public `ExporterEndpointHealthCheck`** | The Serilog package needs `Encina.Messaging` anyway for `IEncinaHealthCheck` (it is not in `Encina`), so no extra project reference; `Health/` already holds generic infrastructure checks (database, pool, reference table); `OtlpExporterHealthCheck` calls it | Adds a probe and `Microsoft.Extensions.Options` (for the validator) to the messaging contract package; moves the probe of #1049 out of its planned folder |
| **C) Internal types plus `InternalsVisibleTo` for the Zipkin and Serilog assemblies** | No public API | Production assemblies coupled through friend access; a rename breaks another package silently |

### Chosen Option: **B — `Encina.Messaging.Health`** (recommended, pending the maintainer)

### Rationale

- B wins on dependencies: the cheapest package reference graph for the two satellite packages, with one probe and no copy. A wins when the maintainer wants no observability code in the messaging contract package and accepts the heavier reference of the Serilog package; C wins only if the maintainer wants no new public API at all. The rest of this plan uses the neutral names `ExporterEndpointHealthCheck`, `ExporterEndpointHealthCheckOptions` and `ExporterEndpointProbe`; under A they move to `src/Encina.OpenTelemetry/Health/` and Phase 4 gains a project reference.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. How the Serilog sink endpoint reaches dependency injection</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A registration `AddEncinaSerilogSinkHealthCheck(services, configureSink, configureHealthCheck)` that takes the same `Action<EncinaOtlpSinkOptions>` the host passes to `WriteTo.EncinaOpenTelemetry(...)`** | No change to the signatures of #182; the endpoint is resolved by running the delegate over fresh options, as for Jaeger and Zipkin; one registration | The host must pass the same delegate twice (documented, a shared `static readonly` field makes it one line); a mismatch probes the wrong endpoint |
| **B) The host builds one `EncinaOtlpSinkOptions` instance and passes it to both the sink and `AddEncinaSerilog`** | One object, no drift | Changes the sink signature of #182 from a delegate to an instance; two ways to configure the sink |
| **C) No check for the sink in this issue** | Smallest scope | The issue's third endpoint stays uncovered; the acceptance criterion "one check per configured Serilog OTLP endpoint" is unmet |

### Chosen Option: **A — the same delegate** (recommended, pending the maintainer)

### Rationale

- The sink is configured on `LoggerConfiguration`, outside DI (Design Choice 7 of #182, Settled: `Logger` is immutable once built), so no endpoint exists in the container unless the host hands it over. A keeps the sink API as planned; B wins for a host that binds the sink options from `IConfiguration` once and wants a single source of truth; C wins if the maintainer decides the sink is rarely used and its endpoint is the collector the traces already probe. When #182 Design Choice 4 picks option B (no sink), there is no sink endpoint and Phase 4 is void.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. The check contract and the base class</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `IEncinaHealthCheck`, implemented directly (the issue's registration through `AddEncinaHealthChecks` still works)** | A caller's cancellation propagates and only the probe's own timeout is a failure (register row C4 of #1049); no extra code | Does not use the base class the issue names; differs from the 14 checks that derive from it |
| **B) Derive from `EncinaHealthCheck`** (the issue text) | Name and tag handling and the exception-type-only result for free (`EncinaHealthCheck.cs:85-93`) | The base returns `Unhealthy` for a cancelled call (`:81-83`), so a shutdown or a client abort reads as an exporter failure, and ignores `FailureStatus` |
| **C) Microsoft `IHealthCheck` registered by the host** | Plain `AddHealthChecks()` works | The flags cannot register the checks; the issue says `IEncinaHealthCheck` |

### Chosen Option: **A — direct `IEncinaHealthCheck`** (recommended, pending the maintainer)

### Rationale

- A wins when a host reads cancelled health requests as noise and wants the status to mean the exporter; B wins for uniformity with the other checks of the package family. This is the question of Design Choice 1 of the plan of #1049 and one answer serves both: if the maintainer picks C there, the three registrations become `HealthCheckRegistration` entries and the shared core does not change.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. The options type of the shared check</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A new public `ExporterEndpointHealthCheckOptions` (`Timeout`, `DegradedThreshold`, `FailureStatus`) next to the shared check, with the defaults and rules of `OtlpHealthCheckOptions`** | The shared check in `Encina.Messaging` (Design Choice 3, option B) can use it, because `Encina.Messaging` cannot reference `Encina.OpenTelemetry`; `FailureStatus` has a place without touching the OTLP options | A second public options type with two identical properties in two packages, and a deviation from the issue text, which says the timeout and thresholds come from `OtlpHealthCheckOptions` |
| **B) Reuse `OtlpHealthCheckOptions` of #1049 as the issue says, adding `FailureStatus` to it** | One options type for all four checks; the issue text is followed | The type is planned in `Encina.OpenTelemetry`; under Design Choice 3 option B it would have to move to `Encina.Messaging` (changing the planned home of #1049's type) or the shared check would move to `Encina.OpenTelemetry` (Design Choice 3 option A); `ProbeHttpEndpoint` of that type means nothing for Jaeger, Zipkin and the sink |

### Chosen Option: **A — a new options type** (recommended, pending the maintainer)

### Rationale

- A wins when the shared check lives in `Encina.Messaging`; B wins when the maintainer picks Design Choice 3 option A and wants a single options type, in which case `ProbeHttpEndpoint` is documented as OTLP-only. The two choices are answered together.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. When the <code>AddHealthCheck</code> flag is read</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Run the host's `configure` delegate once more on a fresh options object at registration time to read the flag, and register the check only when it is true** | The flag means what it says: off registers nothing (opt-in, `AGENTS.md` section 1); the same approach is planned for `AddEncinaSerilog` in #182 | A host delegate runs twice, so it must be free of side effects (stated in its XML documentation and tested by an exact-count test); one plan, not yet merged, is the only precedent |
| **B) Always register the check and let it return `Healthy` ("not configured") when the validated options say the flag is off** | The delegate runs once; no registration-time read | A check that is always registered for every helper user, which is not opt-in; `GetServices<IEncinaHealthCheck>()` always carries three entries; a `Healthy` shortcut next to a failure status is the kind of branch the fail-visibly rule distrusts |

### Chosen Option: **A — read the flag at registration time** (recommended, pending the maintainer)

### Rationale

- A wins when pay-for-what-you-use is the rule and host delegates are plain property setters; B wins when hosts bind their options from code with side effects that must not run twice, or when the maintainer prefers one options path. The same question is open in #182 for `AddEncinaSerilog`, and one answer should serve both.

**Class:** Dilemma

</details>

### Register of defaults and semantics

| Id | Choice | Class | Settled by | Verified |
|----|--------|-------|------------|----------|
| C1 | Names are the lowercase kebab-case constants `encina-jaeger-exporter`, `encina-zipkin-exporter` and `encina-serilog-otlp`; `Tags` is the static array `["encina", "observability"]` (no `ready`, because the composite ignores inner tags: the status carries the readiness effect, Design Choice 1) | Trivial | `src/Encina.Messaging/Health/IEncinaHealthCheck.cs` (the `Name` documentation asks for kebab-case); issue #5010, Alternatives Considered 4 | **Verified:** adversarial-reviewer 2026-12-10 |
| C2 | No new `EncinaError` code and no ADR-062 `ErrorCategory`: the check returns a `HealthCheckResult` | Settled | ADR-062 (a category is chosen where an error is created); issue #5010, Alternatives Considered 3 | **Verified:** adversarial-reviewer 2026-12-10 |
| C3 | The endpoint is never put in the result data or the description (the check sets no tag and logs nothing): a URI can carry user information or a token in its query; a result carries the fixed reason (`refused`, `dns`, `timeout`, `endpoint`, `error`) and the latency in milliseconds | Trivial | Plan #1049 register row C3 (the endpoint is never reported); `AGENTS.md` section 3 (credentials never printed) | **Verified:** adversarial-reviewer 2026-12-10 |
| C4 | An exception inside the probe, other than the caller's cancellation, becomes the failure status with reason `error`; neither the exception message nor its type name is put in the result data or the description | Settled | `AGENTS.md` section 3 (`EncinaError.Message` and exception messages never reach health-check results); `tests/Encina.UnitTests/Messaging/Health/HealthCheckExceptionMessageLeakStaticScanTests.cs` | **Verified:** adversarial-reviewer 2026-12-10 |
| C5 | Opt-in: `AddHealthCheck` is `false` by default on `JaegerOptions`, `ZipkinOptions` and the Serilog registration; nothing is probed unless a host asks | Trivial | `AGENTS.md` section 1 (pay-for-what-you-use, every feature opt-in); plan #1049 Summary item 3 (`AddOtlpHealthCheck` default `false`) | **Verified:** adversarial-reviewer 2026-12-10 |
| C6 | The endpoint is resolved once, through the same code that configures the exporter (a fresh `OtlpExporterOptions`, `ZipkinExporterOptions` or `BatchedOpenTelemetrySinkOptions` passed through the protocol defaults and then `ConfigureExporter` or `ConfigureSink`), so the check probes what the exporter uses; the factory of a singleton runs once, which caches it; whether the check is registered at all is decided by C14 (Design Choice 7) | Trivial | Plan #1049 register row C7 (resolve once and cache); plans #613 Phase 1 task 3 and #614 Phase 1 task 2 (the configuration lambda is the single place that sets the endpoint) | **Verified:** adversarial-reviewer 2026-12-10 |
| C7 | An endpoint that cannot be probed (not absolute, an empty `DnsSafeHost`, a scheme other than `http` or `https`; for an unknown scheme `Uri.Port` is -1 only when the URI has no explicit port, so the probe also rejects a non-http scheme that carries one, and a test covers that case) returns the failure status with reason `endpoint`, never `Healthy`; for `http` and `https` the `Uri` supplies the default port (80 and 443), so a missing port is not an error; the probe is given `Uri.DnsSafeHost` (not `Host`, which brackets an IPv6 literal) and `Uri.Port`; the startup validators of the three helpers already reject relative URIs and user info, so this path is the environment-variable edge | Trivial | Plan #1049 Phase 3 task 4 (an unresolvable endpoint is a failure, never `Healthy`); issue #5010 acceptance criterion 1 | **Verified:** adversarial-reviewer 2026-12-10 |
| C8 | The three checks do not share a concrete registered type: each helper declares an `internal sealed` subclass (`JaegerEndpointHealthCheck`, `ZipkinEndpointHealthCheck`, `SerilogSinkEndpointHealthCheck`) and registers it through the shared `AddEncinaExporterEndpointHealthCheck<TCheck>`, which does `TryAddEnumerable(ServiceDescriptor.Singleton<IEncinaHealthCheck, TCheck>(factory))` (the typed descriptor); `TryAddEnumerable` deduplicates by service type and implementation type, so three registrations of one implementation type would keep only the first, and a second call of a helper must add nothing | Trivial | `AGENTS.md` section 3 (registration completeness); plan #1049 register row C8 (the typed descriptor and `TryAddEnumerable`) | **Verified:** adversarial-reviewer 2026-12-10 |
| C9 | The defaults and validation rules are those of `OtlpHealthCheckOptions` of #1049 (`Timeout` 2 s, `DegradedThreshold` 500 ms, both positive, `DegradedThreshold` less than `Timeout`) plus `FailureStatus` of `Unhealthy` or `Degraded`; an internal `IValidateOptions` validator with `ValidateOnStart` is the startup gate and the check's constructor repeats the range checks; which options type carries them is Design Choice 6 | Trivial | Plan #1049 register row C11 (the same rules and gate); issue #5010, Proposed Solution (the timeout and thresholds come from the options of #1049, not from `ProviderHealthCheckOptions`) | **Verified:** adversarial-reviewer 2026-12-10 |
| C10 | The registration lives in each helper, not in `Encina.AspNetCore`: `AddEncinaHealthChecks` already surfaces every registered `IEncinaHealthCheck` through the composite, so `Encina.AspNetCore` does not change | Settled | `src/Encina.AspNetCore/Health/HealthCheckBuilderExtensions.cs:81-89` | **Verified:** adversarial-reviewer 2026-12-10 |
| C11 | No tenant tag and no tenant-qualified id: the checks are infrastructure-wide and carry no tenant data | Settled | ADR-054 D4 (a tenant tag exists only where tenant data exists); plan #1049 register row C9 | **Verified:** adversarial-reviewer 2026-12-10 |
| C13 | Under Design Choice 3 option B, `ExporterEndpointProbe` stays `internal static` in `Encina.Messaging` and `Encina.OpenTelemetry` is added to the `InternalsVisibleTo` list of `Encina.Messaging.csproj` (which today names only the test projects and the store provider assemblies), so `OtlpExporterHealthCheck` can call it; the Zipkin and Serilog packages use the public check and need no access; under option A the probe is internal to `Encina.OpenTelemetry` and nothing is added | Trivial | `src/Encina.Messaging/Encina.Messaging.csproj` (the existing `InternalsVisibleTo` entries are the precedent for friend assemblies) | **Verified:** adversarial-reviewer 2026-12-10 |
| C14 | `AddHealthCheck` is a registration-time decision, but `AddEncinaJaeger` and `AddEncinaZipkin` read their validated options lazily from the service provider, so when the flag is read is open: see Design Choice 7 (the recommended option runs the host's `configure` delegate once more on a fresh options object at registration time, so it runs twice and must be free of side effects; a test asserts the exact count and that flag off registers nothing) | Dilemma (recommended, pending the maintainer) | Design Choice 7; the only precedent is plan #182 Phase 3 task 4 (line 304 of that plan: `AddEncinaSerilog` invokes `configure` once on fresh options to read `EnableRequestLogging`), an unmerged sibling plan | |
| C12 | New public names: `ExporterEndpointHealthCheck`, `ExporterEndpointHealthCheckOptions`, `AddEncinaExporterEndpointHealthCheck`, the `AddHealthCheck` and `ConfigureHealthCheck` properties of `JaegerOptions` and `ZipkinOptions`, and `AddEncinaSerilogSinkHealthCheck` | Dilemma (recommended, pending the maintainer) | Public surface; the names follow `AddOtlpHealthCheck` and `ConfigureOtlpHealthCheck` of #1049; the alternative is one `WithEncinaExporterHealthChecks` on `OpenTelemetryBuilder` | |

---

## Implementation Phases

Five pull requests, in order: **H1a** (Phase 1, the check and the probe, after the code of #1049), **H1b** (Phase 1, options validation and the registration extension, after H1a), **H2** (Phase 2, after H1b and the code of #613), **H3** (Phase 3, after H1b and the code of #614) and **H4** (Phase 4, after H1b and the code of #182 S4). Phases 5 to 8 are carried by each pull request: its cross-cutting checks, tests and documentation (Phase 6 changes no code). Each pull request stays at 12 files or fewer and under 1500 lines; the file counts include every test file, manifest and changelog fragment (Research).

### Phase 1: The Shared Check, Options and Probe (pull requests H1a and H1b)

> **Goal**: One reusable check and one probe; `OtlpExporterHealthCheck` calls the same probe, with its behavior unchanged. H1a: tasks 1 to 6 and 9. H1b: tasks 7, 8 and 10.

<details>
<summary><strong>Tasks</strong></summary>

1. **Gate**: confirm `OtlpExporterHealthCheck`, `OtlpHealthCheckOptions` and the probe delegate of #1049 exist on `main`; if not, stop and report
2. **`src/Encina.Messaging/Health/ExporterEndpointProbe.cs`** (new, `internal static`; Design Choice 3, option B) — the connect, timeout and outcome mapping moved out of `OtlpExporterHealthCheck`: `Task<ProbeOutcome> ProbeAsync(string host, int port, TimeSpan timeout, TimeProvider timeProvider, CancellationToken cancellationToken)`, called with `Uri.DnsSafeHost` and `Uri.Port` (C7); a linked token from `timeProvider.CreateCancellationTokenSource(timeout)`; latency from `GetTimestamp` and `GetElapsedTime`; `SocketError` mapped to `refused`, `dns` or `error`; the caller's cancellation rethrown, the probe's own timeout mapped to `timeout`; the project already grants `InternalsVisibleTo` to the three test assemblies, and **`Encina.Messaging.csproj`** gains an `InternalsVisibleTo` entry for `Encina.OpenTelemetry` so that `OtlpExporterHealthCheck` can call the probe (C13)
3. **`ExporterEndpointHealthCheckOptions.cs`** (new, public sealed; Design Choice 6, option A) — `TimeSpan Timeout = 2 s`, `TimeSpan DegradedThreshold = 500 ms`, `HealthStatus FailureStatus = HealthStatus.Degraded` (Design Choice 1); XML docs
4. **`ExporterEndpointHealthCheckOptionsValidator.cs`** (new in H1b, `internal sealed`, `IValidateOptions<ExporterEndpointHealthCheckOptions>`) — the rules of C9; messages name the property, never a value; `FailureStatus` must be `Unhealthy` or `Degraded` (a `Healthy` failure status would hide the failure)
5. **`ExporterEndpointHealthCheck.cs`** (new, public non-sealed, `IEncinaHealthCheck`) — constructor `(string name, Uri endpoint, ExporterEndpointHealthCheckOptions options, TimeProvider? timeProvider = null)` (no logger: the check logs nothing, Phase 6) with `ArgumentException.ThrowIfNullOrWhiteSpace(name)`, `ArgumentNullException.ThrowIfNull` for `endpoint` and `options`, the range checks of C9 (`ArgumentOutOfRangeException`); `Name`, `Tags` (the static array of C1, instance property); `CheckHealthAsync(CancellationToken)` split into `ResolveTarget`, `ProbeAsync` and `Classify` so each method stays at CRAP 10 or below; reachable within the threshold is `Healthy`, slower is `Degraded`, refused, DNS, timeout and an unusable endpoint are `FailureStatus` (C7); the result data holds `reason` and `latencyMs` only (C3)
6. **`src/Encina.OpenTelemetry/Health/OtlpExporterHealthCheck.cs`** (modify, the file of #1049) — delegate to `ExporterEndpointProbe`; the tests of #1049 must pass unchanged
7. **`ExporterEndpointHealthCheckServiceCollectionExtensions.cs`** (new in H1b, public static; the three helpers live in other assemblies, so the registration cannot be internal) — `AddEncinaExporterEndpointHealthCheck<TCheck>(this IServiceCollection services, string name, Action<ExporterEndpointHealthCheckOptions>? configure, Func<IServiceProvider, ExporterEndpointHealthCheckOptions, TCheck> factory) where TCheck : ExporterEndpointHealthCheck`: `ArgumentNullException.ThrowIfNull` for `services` and `factory`, `ArgumentException.ThrowIfNullOrWhiteSpace(name)`; named options (`AddOptions<ExporterEndpointHealthCheckOptions>(name).Configure(...)`, one instance per check so Jaeger and Zipkin keep their own thresholds) with the internal validator and `ValidateOnStart`; the typed `TryAddEnumerable(ServiceDescriptor.Singleton<IEncinaHealthCheck, TCheck>(sp => factory(sp, options)))` of C8, the options read from `IOptionsMonitor<ExporterEndpointHealthCheckOptions>.Get(name)`
8. **`Encina.Messaging.csproj`** (modify in H1b) — `Microsoft.Extensions.Options` `PackageReference` for the validator and the registration (the version is pinned in `Directory.Packages.props`)
9. **PublicAPI** (`src/Encina.Messaging/PublicAPI.Unshipped.txt`), **manifest** (`.github/coverage-manifest/Encina.Messaging.json`), and the load and benchmark justification files, in each pull request for the members it adds, through `mechanical-fixer` (the justification files in H1a)
10. **Tests**: see Phase 7; neither pull request carries a changelog fragment, because nothing is user-visible until H2 registers a check

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT:
Encina (.NET 10, C# 14, pre-1.0, no compatibility layers). Issue #5010, plan docs/plans/exporter-endpoint-health-implementation-plan-5010.md, phase 1.
The health-check contract is IEncinaHealthCheck (src/Encina.Messaging/Health/IEncinaHealthCheck.cs). The plan of #1049 designs OtlpExporterHealthCheck
with a TCP probe; this phase extracts that probe so the Jaeger, Zipkin and Serilog checks reuse it. Prerequisite: the code of #1049 is on main.

TASK:
1. Move the connect, timeout and outcome mapping of OtlpExporterHealthCheck into internal static ExporterEndpointProbe; the OTLP check calls it and its tests pass unchanged.
2. Add ExporterEndpointHealthCheckOptions (Timeout 2 s, DegradedThreshold 500 ms, FailureStatus Degraded) and ExporterEndpointHealthCheck (constructor name, Uri, options,
   TimeProvider?; no logger) in H1a; in H1b add the internal validator and the public AddEncinaExporterEndpointHealthCheck<TCheck> registration (named options,
   ValidateOnStart, typed TryAddEnumerable descriptor). Add Encina.OpenTelemetry to the InternalsVisibleTo list of Encina.Messaging.csproj (H1a).
3. Reachable and fast is Healthy, slower than DegradedThreshold is Degraded, refused, DNS, timeout and an unusable endpoint return FailureStatus.

KEY RULES:
- Implement IEncinaHealthCheck directly, never EncinaHealthCheck (it turns a caller's cancellation into Unhealthy); a caller's cancellation propagates, only the probe's own timeout is a failure.
- Never put the endpoint in the result data, description, tag or log; never use an exception message; record only the fixed reason and the latency.
- Time from TimeProvider only. Methods small enough for CRAP 10 or below. XML docs on every public member; PublicAPI lines and the manifest through mechanical-fixer; zero warnings; no [Obsolete].

REFERENCE FILES:
- src/Encina.Messaging/Health/IEncinaHealthCheck.cs and EncinaHealthCheck.cs
- docs/plans/otlp-health-check-implementation-plan-1049.md
- src/Encina.OpenTelemetry/Resharding/ReshardingHealthCheck.cs
- tests/Encina.UnitTests/Messaging/Health/HealthCheckExceptionMessageLeakStaticScanTests.cs
```

</details>

### Phase 2: Jaeger Registration (pull request H2)

> **Goal**: `AddEncinaJaeger` registers `encina-jaeger-exporter` when `AddHealthCheck` is on.

<details>
<summary><strong>Tasks</strong></summary>

1. **Gate**: `AddEncinaJaeger`, `JaegerOptions` and `JaegerDefaults` of #613 are on `main`
2. **`JaegerOptions.cs`** (modify) — `bool AddHealthCheck { get; set; } = false` and `Action<ExporterEndpointHealthCheckOptions>? ConfigureHealthCheck { get; set; }` with XML docs; **`JaegerEndpointHealthCheck.cs`** (new, `internal sealed class JaegerEndpointHealthCheck : ExporterEndpointHealthCheck`, name `encina-jaeger-exporter`, C8)
3. **`JaegerServiceCollectionExtensions.cs`** (modify) — read the flag at registration time by invoking `configure` once on a fresh `JaegerOptions` (C14; the XML documentation of `configure` says it must be free of side effects); extract the lambda that sets `Endpoint`, `Protocol` and runs `ConfigureExporter` into one `internal static void ApplyExporterOptions(JaegerOptions, OtlpExporterOptions)` used by the exporter registration and by the check (C6); when `AddHealthCheck`, call `AddEncinaExporterEndpointHealthCheck<JaegerEndpointHealthCheck>` (name `encina-jaeger-exporter`, `internal sealed class JaegerEndpointHealthCheck : ExporterEndpointHealthCheck`), whose factory builds the check from the validated `JaegerOptions` and a fresh `OtlpExporterOptions` passed through `ApplyExporterOptions`
4. **PublicAPI**, **manifest** (`Encina.OpenTelemetry.json`; and `Encina.Messaging.json`, where the integration target of `Health/ExporterEndpointHealthCheck.cs` is raised to 50 now that a real-container test exists, never lowered) through `mechanical-fixer`; **changelog** `changelog.d/5010-jaeger-exporter-health-check.added.md` through `mechanical-fixer`
5. **Tests**: see Phase 7

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT:
Issue #5010 plan docs/plans/exporter-endpoint-health-implementation-plan-5010.md, phase 2. H1a and H1b added ExporterEndpointHealthCheck, its options and the registration extension.
AddEncinaJaeger (#613) registers a traces-only OTLP exporter under the name EncinaJaeger, with a default endpoint per protocol and a ConfigureExporter escape hatch.

TASK:
1. Add AddHealthCheck (default false) and ConfigureHealthCheck to JaegerOptions.
2. Move the exporter's endpoint and protocol configuration into one internal method and call it from both the exporter registration and the health check factory, so the check probes the endpoint the exporter uses, including a ConfigureExporter override.
3. When AddHealthCheck is on, register JaegerEndpointHealthCheck (internal sealed, derives ExporterEndpointHealthCheck) with TryAddEnumerable and the typed descriptor; a second call adds nothing.

KEY RULES:
- Default off. The endpoint is never reported. The DI test builds the provider with ValidateOnBuild and ValidateScopes.
- Do not touch sampling, WithEncina() or the exporter behavior; PublicAPI, manifest and changelog through mechanical-fixer.

REFERENCE FILES:
- docs/plans/jaeger-exporter-implementation-plan-613.md
- src/Encina.OpenTelemetry/Jaeger/JaegerServiceCollectionExtensions.cs (once #613 has landed)
- docs/plans/otlp-health-check-implementation-plan-1049.md (register rows C7 and C8)
```

</details>

### Phase 3: Zipkin Registration (pull request H3)

> **Goal**: `AddEncinaZipkin` registers `encina-zipkin-exporter` when `AddHealthCheck` is on.

<details>
<summary><strong>Tasks</strong></summary>

1. **Gate**: `AddEncinaZipkin` and `ZipkinOptions` of #614 are on `main`
2. **`ZipkinOptions.cs`** (modify) — `AddHealthCheck` and `ConfigureHealthCheck` as in Phase 2; **`ZipkinEndpointHealthCheck.cs`** (new, internal, C8)
3. **`ServiceCollectionExtensions.cs`** of `Encina.OpenTelemetry.Zipkin` (modify) — read the flag by invoking `configure` once on a fresh `ZipkinOptions` (C14); one internal `ApplyExporterOptions(ZipkinOptions, ZipkinExporterOptions)` shared by the exporter and the check; the check resolves `ZipkinExporterOptions.Endpoint` from a fresh options object, which keeps the SDK default and the environment variable `OTEL_EXPORTER_ZIPKIN_ENDPOINT` when `ZipkinOptions.Endpoint` is null (a unit test sets the variable and asserts the probed endpoint, because the environment read in the options constructor is assumed here and not verified); register `ZipkinEndpointHealthCheck` (name `encina-zipkin-exporter`) through `AddEncinaExporterEndpointHealthCheck<ZipkinEndpointHealthCheck>` as in C8
4. **PublicAPI**, **manifest** (`.github/coverage-manifest/Encina.OpenTelemetry.Zipkin.json`) and **changelog** `changelog.d/5010-zipkin-exporter-health-check.added.md` through `mechanical-fixer`
5. **Tests**: see Phase 7

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT:
Issue #5010 plan docs/plans/exporter-endpoint-health-implementation-plan-5010.md, phase 3. H1a and H1b added the shared check; H2 did the same for Jaeger.
AddEncinaZipkin (#614) registers a traces-only Zipkin exporter under the name EncinaZipkin; a null Endpoint keeps the SDK default and OTEL_EXPORTER_ZIPKIN_ENDPOINT.

TASK:
1. Add AddHealthCheck (default false) and ConfigureHealthCheck to ZipkinOptions.
2. Share one internal method between the exporter registration and the health check so the probed endpoint is the exporter's effective endpoint (null Endpoint: the SDK default or the environment variable).
3. Register ZipkinEndpointHealthCheck (internal sealed) with TryAddEnumerable and the typed descriptor; with Jaeger also enabled the two checks coexist, and a second call adds nothing.

KEY RULES:
- Default off. The endpoint is never reported. Verify the environment-variable behavior with a test that sets the variable (restore it afterwards); do not assume it.
- PublicAPI, manifest and changelog through mechanical-fixer.

REFERENCE FILES:
- docs/plans/zipkin-exporter-implementation-plan-614.md
- src/Encina.OpenTelemetry.Zipkin/ServiceCollectionExtensions.cs (once #614 has landed)
- the Phase 2 change of H2
```

</details>

### Phase 4: Serilog Sink Registration (pull request H4)

> **Goal**: `AddEncinaSerilogSinkHealthCheck` registers `encina-serilog-otlp` for the endpoint of the sink (Design Choice 4, option A).

<details>
<summary><strong>Tasks</strong></summary>

1. **Gate**: `EncinaOtlpSinkOptions`, `WriteTo.EncinaOpenTelemetry` and the sink mapping of #182 S4 are on `main`; if #182 Design Choice 4 picked option B (no sink), stop: this phase is void
2. **`src/Encina.Serilog.OpenTelemetry/ServiceCollectionExtensions.cs`** (modify) and **`LoggerSinkConfigurationExtensions.cs`** (modify, the file of #182 S4: the sink-options-to-`BatchedOpenTelemetrySinkOptions` mapping becomes the internal method both the sink and the check call) — `public static IServiceCollection AddEncinaSerilogSinkHealthCheck(this IServiceCollection services, Action<EncinaOtlpSinkOptions>? configureSink = null, Action<ExporterEndpointHealthCheckOptions>? configureHealthCheck = null)`: `ArgumentNullException.ThrowIfNull(services)`; the nullable delegates are valid (null means the sink defaults); the endpoint is resolved by running `configureSink` over fresh `EncinaOtlpSinkOptions`, then the same mapping that `WriteTo.EncinaOpenTelemetry` uses into `BatchedOpenTelemetrySinkOptions` (one internal method shared by the sink helper and the check, C6), reading its `Endpoint` (the default of the sink package is read from a fresh options object, not hard-coded)
3. **`SerilogSinkEndpointHealthCheck.cs`** (new, `internal sealed`, derives `ExporterEndpointHealthCheck`, name `encina-serilog-otlp`) registered through `AddEncinaExporterEndpointHealthCheck<SerilogSinkEndpointHealthCheck>` (C8)
4. **`Encina.Serilog.OpenTelemetry.csproj`** (modify) — `ProjectReference` to `Encina.Messaging` (for `IEncinaHealthCheck` and the shared check; under Design Choice 3 option A it references `Encina.OpenTelemetry` instead)
5. **PublicAPI**, **manifest** and **changelog** `changelog.d/5010-serilog-sink-health-check.added.md` through `mechanical-fixer`
6. **Tests**: see Phase 7

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT:
Issue #5010 plan docs/plans/exporter-endpoint-health-implementation-plan-5010.md, phase 4. The Serilog OTLP sink (#182 S4) is configured on LoggerConfiguration, outside DI,
so its endpoint is not in the container; Design Choice 4 option A has the host pass the same Action<EncinaOtlpSinkOptions> to a registration method.

TASK:
1. Add AddEncinaSerilogSinkHealthCheck(services, configureSink = null, configureHealthCheck = null) to the Serilog package; null delegates are valid.
2. Share the sink-options-to-endpoint mapping between WriteTo.EncinaOpenTelemetry and the check so both use the same endpoint.
3. Register SerilogSinkEndpointHealthCheck (internal sealed) with TryAddEnumerable and the typed descriptor.

KEY RULES:
- Opt-in by the call itself. The endpoint is never reported. Guard test: null services throws ArgumentNullException; null delegates return the valid result.
- No credentials in the options; an endpoint with user info is rejected by the sink validator, not here.

REFERENCE FILES:
- docs/plans/serilog-opentelemetry-implementation-plan-182.md (Phase 4, register row C8)
- src/Encina.Serilog.OpenTelemetry/LoggerSinkConfigurationExtensions.cs (once #182 has landed)
- the Phase 2 change of H2
```

</details>

### Phase 5: Cross-Cutting Integration

> **Goal**: The functions of the matrix marked included are verified in every pull request.

<details>
<summary><strong>Tasks</strong></summary>

1. **Health Checks (4)**: Phases 1 to 4; the checks appear through `AddEncinaHealthChecks` with no change to `Encina.AspNetCore` (C10); one test (`tests/Encina.UnitTests/AspNetCore/Health/ExporterEndpointCompositeTests.cs`, in H1b) builds a provider with a stub `IEncinaHealthCheck` set and runs `CompositeEncinaHealthCheck` through the ASP.NET registration to assert that a `Degraded` exporter check leaves the composite `Degraded`, not `Unhealthy`
2. **Validation (5)**: the options validator of C9 with `ValidateOnStart`, and a host-start test with an invalid threshold asserting an `OptionsValidationException`
3. **Resilience (6)**: the bounded probe timeout; no retry or circuit breaker (the probe is the dependency check)
4. **Fail visibly**: an unreachable or unresolvable endpoint returns `FailureStatus`, never `Healthy` (C7)

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
CONTEXT:
Issue #5010 plan docs/plans/exporter-endpoint-health-implementation-plan-5010.md, phase 5: cross-cutting verification across H1a to H4.

TASK:
1. Add the composite test: a Degraded exporter check yields a Degraded aggregate, an Unhealthy one an Unhealthy aggregate (HealthCheckBuilderExtensions.AddEncinaHealthChecks).
2. Add the invalid-threshold host-start test and the unresolvable-endpoint test (FailureStatus with reason endpoint).

KEY RULES:
- Real code, real TcpListener on port 0 for reachable and refused cases; a fake delegate only for slow and timeout paths; no Thread.Sleep.
- A caller's cancellation throws OperationCanceledException and is not a failure result.

REFERENCE FILES:
- src/Encina.AspNetCore/Health/CompositeEncinaHealthCheck.cs
- tests/Encina.UnitTests/Messaging/Health/HealthChecksTests.cs
```

</details>

### Phase 6: Observability

> **Goal**: No new telemetry and no logging in the shared check; no code changes in this phase.

<details>
<summary><strong>Tasks</strong></summary>

1. No `ActivitySource`, `Meter` or EventId of its own: the check emits nothing beyond its result, and the per-check gauge is the publisher of #622
2. The shared check takes no `ILogger` and logs nothing. The transition messages 7016 and 7017 of #1049 (if its Design Choice 5 keeps option A) sit in `Encina.OpenTelemetry`, inside the range `OpenTelemetry = (7000, 7099)` that `EncinaEventIdAllocationTests.AssemblyRanges` maps to that assembly, and `Encina.Messaging` does not reference it; an id of that range emitted from `Encina.Messaging` would also break `AGENTS.md` section 7 (never an EventId outside the package's range). `OtlpExporterHealthCheck` keeps logging its own transitions in its own assembly, unchanged. If the maintainer later wants transition logs for the other three checks, the next free slot of the Observability and platform block, read from `docs/engineering/eventid-block-registry.md` at that time (60350 today), is registered for the assembly that logs, as its own change
3. The architecture tests `EncinaEventIdAllocationTests` and `EventIdRegistryAgreementTests` are run in H1a and H1b to prove nothing changed

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 6</strong></summary>

```text
CONTEXT:
Issue #5010 plan docs/plans/exporter-endpoint-health-implementation-plan-5010.md, phase 6. The shared check lives in Encina.Messaging; the transition messages of #1049 (EventIds 7016-7017)
belong to the Encina.OpenTelemetry range and cannot be emitted from another assembly.

TASK:
1. Make sure ExporterEndpointHealthCheck has no ILogger parameter and logs nothing; leave OtlpExporterHealthCheck's own logging as #1049 wrote it.
2. Run tests/Encina.UnitTests EncinaEventIdAllocationTests and EventIdRegistryAgreementTests.

KEY RULES:
- No new EventId and no new range; never use an EventId outside the emitting package's registered range.
- Never put the endpoint, EncinaError.Message or an exception message in a result.

REFERENCE FILES:
- docs/plans/otlp-health-check-implementation-plan-1049.md (Phase 4)
- docs/engineering/eventid-block-registry.md
```

</details>

### Phase 7: Testing

> **Goal**: Unit and guard flags at their targets in each pull request; integration against the real backends.

<details>
<summary><strong>Tasks</strong></summary>

1. **Unit, H1a** (`tests/Encina.UnitTests/Messaging/Health/ExporterEndpointHealthCheckTests.cs`, `ExporterEndpointProbeTests.cs`): reachable and fast is `Healthy`; reachable and slower than the threshold (a delegate that advances a `FakeTimeProvider`) is `Degraded`; a closed loopback port and a timeout return `FailureStatus` (both `Degraded` and `Unhealthy`); an unusable endpoint returns reason `endpoint`; a cancelled caller token throws and is not a failure result; the result data never contains the endpoint or an exception message; an IPv6 literal endpoint and an `https` endpoint without a port reach the probe with `DnsSafeHost` and the default port (C7)
1b. **Unit, H1b** (`tests/Encina.UnitTests/Messaging/Health/ExporterEndpointHealthCheckOptionsValidatorTests.cs`, `ExporterEndpointRegistrationTests.cs`, `tests/Encina.UnitTests/AspNetCore/Health/ExporterEndpointCompositeTests.cs`): one test per validator rule and the valid case; the registration extension with `ValidateOnBuild` and `ValidateScopes`, two checks of different types coexisting, a second call adding nothing, an invalid threshold failing host start with an `OptionsValidationException`; the composite test of Phase 5
2. **Unit, registrations** (`tests/Encina.UnitTests/OpenTelemetry/Jaeger/JaegerHealthCheckRegistrationTests.cs`, `.../Zipkin/ZipkinHealthCheckRegistrationTests.cs`, `.../Serilog/SerilogSinkHealthCheckRegistrationTests.cs`): the provider is built with `ValidateOnBuild` and `ValidateScopes`; flag off registers nothing; flag on resolves one check with the expected name; the host's `configure` delegate runs exactly twice with the flag on and with it off (C14); a second helper call adds nothing; Jaeger, Zipkin and Serilog together give three distinct checks (C8); the probed endpoint equals the exporter's effective endpoint for a default, an explicit `Endpoint`, a `ConfigureExporter` override and (Zipkin) the environment variable
3. **Guard** (H1a: `tests/Encina.GuardTests/Messaging/Health/ExporterEndpointHealthCheckGuardTests.cs`; H1b: `tests/Encina.GuardTests/Messaging/Health/ExporterEndpointRegistrationGuardTests.cs` for the validator and `AddEncinaExporterEndpointHealthCheck`; plus the Jaeger, Zipkin and Serilog guard files): null `endpoint`, null `options`, blank `name` throw; `Timeout` zero or negative and `DegradedThreshold` not less than `Timeout` throw `ArgumentOutOfRangeException`; the nullable `timeProvider`, `configureSink`, `configureHealthCheck` and `configure` accept `null` (a test of the valid result); null `services` throws
4. **Contract, property**: not applicable (the contract is the existing interface; no complex invariant)
5. **Integration, H2 to H4** (`tests/Encina.IntegrationTests/Observability/OpenTelemetry/`): extend the Jaeger (H2) and Zipkin (H3) tests of #613 and #614 with their shared `[Collection]` fixtures: the check is `Healthy` against the mapped OTLP or span port of the real container and returns `FailureStatus` for a freshly released loopback port; the Serilog test of #182 S4 (H4; in-process receiver, no Docker) adds the same two assertions; no per-class container. H1a and H1b have no integration test, so their files carry integration target 0 and the target of the shared check is raised in H2
6. **Load, benchmark**: justified in `tests/Encina.LoadTests/Observability/ExporterEndpointHealthCheck.md` and `tests/Encina.BenchmarkTests/Observability/ExporterEndpointHealthCheck.md` (a probe is not a concurrent hot path), written in H1a
7. **Targets** (manifest, written by `mechanical-fixer`, measured by each pull request against the files it touches; the table is in Research)

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 7</strong></summary>

```text
CONTEXT:
Issue #5010 plan docs/plans/exporter-endpoint-health-implementation-plan-5010.md, phase 7: the tests of H1a to H4. Coverage is per flag against the manifests;
a target never goes down; tests execute the real check; Shouldly through Encina.Testing.Shouldly; FakeTimeProvider for time.

TASK:
Write the tests of the Phase 7 tasks for the pull request you are on and measure the touched files with
dotnet test tests\Encina.UnitTests --collect "XPlat Code Coverage" --results-directory artifacts\coverage\UnitTests (and GuardTests, IntegrationTests), then report the per-file table.

KEY RULES:
- Listen on port 0 for reachable cases; never a fixed port; no Thread.Sleep; a test never swallows an exception of the code under test.
- Integration tests use the shared collection fixtures of #613 and #614, never a per-class container; justification .md only for load and benchmark.
- Environment-variable tests restore the variable in a finally block.

REFERENCE FILES:
- tests/Encina.UnitTests/Messaging/Health/HealthChecksTests.cs
- tests/Encina.GuardTests/Messaging/Health/HealthChecksGuardTests.cs
- docs/plans/otlp-health-check-implementation-plan-1049.md (Phase 5)
```

</details>

### Phase 8: Documentation and Finalization

> **Goal**: Operators know how to enable and read the checks.

<details>
<summary><strong>Tasks</strong></summary>

1. XML documentation on every new public type and member, with an `<example>` on `ExporterEndpointHealthCheck`
2. Through `docs-writer`: a "Health checks" section in `src/Encina.OpenTelemetry/README.md`, `src/Encina.OpenTelemetry.Zipkin/README.md` and `src/Encina.Serilog.OpenTelemetry/README.md` (the flag, the status meaning, `FailureStatus`, that a TCP connect proves a listener and not an accepting backend, that the endpoint is never reported, and that the composite awaits its checks one after the other, so with the four exporter checks enabled and a dead network one readiness request can take up to four times `Timeout`; lower `Timeout` when that matters), and the observability guide of #906 when it exists
3. Changelog fragments (one per pull request, written by `mechanical-fixer`), `PublicAPI.Unshipped.txt` lines and manifests through `mechanical-fixer`
4. `dotnet build --configuration Release` with 0 warnings; `dotnet test`; every flag at its target; CRAP of changed methods at 10 or below

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 8</strong></summary>

```text
CONTEXT:
Issue #5010 plan docs/plans/exporter-endpoint-health-implementation-plan-5010.md, phase 8: documentation and verification of the pull request you are on.

TASK:
Complete the Phase 8 tasks and report the per-flag figures of the touched files against their targets.

KEY RULES:
- Documentation goes through docs-writer and the encina-docs skill; the changelog fragment, PublicAPI lines and manifests through mechanical-fixer.
- English only; state plainly that the default failure status is Degraded (or the answer recorded in Maintainer Decisions) and that Healthy never means "exporter not probed".
- Zero warnings; no [Obsolete].

REFERENCE FILES:
- .claude/skills/encina-docs/SKILL.md
- changelog.d/README.md
- src/Encina.OpenTelemetry/README.md
```

</details>

---

## Research

### Relevant Standards and Specifications

| Source | Provision | Relevance |
|--------|-----------|-----------|
| OTLP specification | Receivers listen on 4317 (gRPC) and 4318 (HTTP, `/v1/traces`); a TCP connect reaches either | Why one probe serves Jaeger and the Serilog sink |
| Zipkin v2 API | Span endpoint `http://localhost:9411/api/v2/spans`; the exporter reads `OTEL_EXPORTER_ZIPKIN_ENDPOINT` | Endpoint resolution of the Zipkin check (Phase 3) |
| ADR-054 | Settled point 2 (an error carries a code or type, never a message); D4 (tenant tag) | Register rows C3 and C11 |
| ADR-062 | An `ErrorCategory` is chosen where an `EncinaError` is created | None is created (C2) |
| `AGENTS.md` section 3 | Credentials never printed; registration completeness; exception messages never reach results | Register rows C3, C4 and C8 |
| `AGENTS.md` section 6, row 4 | Health checks through `IEncinaHealthCheck` | Design Choice 5 |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|---|---|---|
| IEncinaHealthCheck and HealthCheckResult | `src/Encina.Messaging/Health/IEncinaHealthCheck.cs`, `HealthCheckResult.cs` | The contract implemented by the exporter checks; `HealthStatus` has `Unhealthy` 0, `Degraded` 1, `Healthy` 2 |
| EncinaHealthCheck base class | `src/Encina.Messaging/Health/EncinaHealthCheck.cs` | Turns a cancelled call into `Unhealthy` (lines 81-83), so the exporter checks implement the interface directly as the plan of #1049 does |
| CompositeEncinaHealthCheck and AddEncinaHealthChecks | `src/Encina.AspNetCore/Health/CompositeEncinaHealthCheck.cs`, `HealthCheckBuilderExtensions.cs` | Aggregates every registered `IEncinaHealthCheck` under one registration tagged `encina` and `ready`; worst status wins |
| AddEncinaOutbox registration | `src/Encina.AspNetCore/Health/HealthCheckBuilderExtensions.cs` | Precedent for a check that must not affect readiness (`CombineTagsWithoutReady`) |
| ProviderHealthCheckOptions | `src/Encina.Messaging/Health/ProviderHealthCheckOptions.cs` | Database provider options, not used here; the timeouts come from the options of the plan of #1049 |
| OtlpExporterHealthCheck, OtlpHealthCheckOptions, OtlpHealthCheckOptionsValidator | `docs/plans/otlp-health-check-implementation-plan-1049.md` (code not on `main` yet) | The probe this feature reuses by extraction |
| AddEncinaOpenTelemetry, EncinaOpenTelemetryOptions | `src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs`, `EncinaOpenTelemetryOptions.cs` | Registration style (`TryAddSingleton` of options, `TryAddEnumerable`) |
| AddEncinaJaeger, JaegerOptions | `docs/plans/jaeger-exporter-implementation-plan-613.md` (code not on `main` yet) | Registers the Jaeger traces exporter; gains the health check flag |
| AddEncinaZipkin, ZipkinOptions | `docs/plans/zipkin-exporter-implementation-plan-614.md` (code not on `main` yet) | Registers the Zipkin traces exporter; gains the health check flag |
| WriteTo.EncinaOpenTelemetry, EncinaOtlpSinkOptions | `docs/plans/serilog-opentelemetry-implementation-plan-182.md` (code not on `main` yet) | Serilog OTLP sink configured on `LoggerConfiguration`, outside DI |
| SchemaDriftHealthCheck, ReshardingHealthCheck | `src/Encina.OpenTelemetry/Migrations/SchemaDriftHealthCheck.cs`, `Resharding/ReshardingHealthCheck.cs` | Style reference for options, `TimeProvider` and exception-type-only results |
| HealthCheckMetricsPublisher | `docs/plans/health-checks-implementation-plan-622.md` (code not on `main` yet) | Emits the per-check gauge `encina.health.check_status`, so the exporter checks need no metric of their own |
| docker-compose.observability.yml | `.github/observability/docker-compose.observability.yml` | Local Jaeger all-in-one, OTLP ports mapped to 4320 and 4321 on the host |
| JaegerFixture and ZipkinFixture | `docs/plans/jaeger-exporter-implementation-plan-613.md`, `zipkin-exporter-implementation-plan-614.md` | Testcontainers fixtures of the sibling plans, reused by the integration tests |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| none | none | No new EventId and no new range: the shared check lives in `Encina.Messaging` and logs nothing (Phase 6). The ids 7016-7017 of #1049, if kept, stay in `Encina.OpenTelemetry` and are not used by this feature. No slot is claimed: if transition logs for the three checks are wanted later, they take the next free slot of the Observability and platform block per the registry at that time (60350 today) |

### Estimated File Count

| Pull request | Content | Files | Lines (est.) |
|---|---|---:|---:|
| H1a (Phase 1) | `ExporterEndpointProbe.cs`, `ExporterEndpointHealthCheckOptions.cs`, `ExporterEndpointHealthCheck.cs`, edit of `OtlpExporterHealthCheck.cs`, `Encina.Messaging.csproj` (`InternalsVisibleTo`), `PublicAPI.Unshipped.txt`, `Encina.Messaging.json`, `ExporterEndpointHealthCheckTests.cs`, `ExporterEndpointProbeTests.cs`, `ExporterEndpointHealthCheckGuardTests.cs`, the load and the benchmark justification files; no changelog fragment | 12 | ~750 |
| H1b (Phase 1) | `ExporterEndpointHealthCheckOptionsValidator.cs`, `ExporterEndpointHealthCheckServiceCollectionExtensions.cs`, `Encina.Messaging.csproj` (`Microsoft.Extensions.Options`), `PublicAPI.Unshipped.txt`, `Encina.Messaging.json`, `ExporterEndpointHealthCheckOptionsValidatorTests.cs`, `ExporterEndpointRegistrationTests.cs`, `ExporterEndpointCompositeTests.cs`, `ExporterEndpointRegistrationGuardTests.cs`; no changelog fragment | 9 | ~550 |
| H2 (Phase 2) | `JaegerOptions.cs`, `JaegerEndpointHealthCheck.cs`, `JaegerServiceCollectionExtensions.cs`, `PublicAPI.Unshipped.txt`, `Encina.OpenTelemetry.json`, `Encina.Messaging.json` (integration target), `JaegerHealthCheckRegistrationTests.cs`, `JaegerGuardTests.cs` (edit), `JaegerExporterIntegrationTests.cs` (edit), README section, changelog fragment | 11 | ~550 |
| H3 (Phase 3) | `ZipkinOptions.cs`, `ZipkinEndpointHealthCheck.cs`, `ServiceCollectionExtensions.cs`, `PublicAPI.Unshipped.txt`, `Encina.OpenTelemetry.Zipkin.json`, `ZipkinHealthCheckRegistrationTests.cs`, `ZipkinGuardTests.cs` (edit), Zipkin integration test (edit), README section, changelog fragment | 10 | ~500 |
| H4 (Phase 4) | `ServiceCollectionExtensions.cs`, `LoggerSinkConfigurationExtensions.cs`, `SerilogSinkEndpointHealthCheck.cs`, `Encina.Serilog.OpenTelemetry.csproj`, `PublicAPI.Unshipped.txt`, `Encina.Serilog.OpenTelemetry.json`, `SerilogSinkHealthCheckRegistrationTests.cs`, `EncinaSerilogGuardTests.cs` (edit), `SerilogOtlpSinkIntegrationTests.cs` (edit), README section, changelog fragment | 11 | ~600 |
| **Total** | | **53** | **~2950** |

Per-file coverage targets (per flag, one sentence each), written to the package manifests by `mechanical-fixer` and measured by the pull request named in the first column; no existing target is lowered. The integration column of a file is non-zero only from the pull request that adds an integration test that executes it:

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|-----:|------:|---------:|---------:|------------:|---------------|
| H1a `Encina.Messaging/Health/ExporterEndpointHealthCheck.cs` | 90 | 15 | 0 | 0 | 0 | Loopback sockets and the probe delegate drive every branch; guard reaches the constructor checks; no integration test exists in H1a, and H2 raises the integration target to 50 (the healthy and refused paths against the real Jaeger container) |
| H1a `Encina.Messaging/Health/ExporterEndpointProbe.cs` | 95 | 0 | 0 | 0 | 0 | Loopback sockets and a fake clock drive connect, timeout and each `SocketError`; the class has no argument checks of its own, the public constructor validates |
| H1a `Encina.Messaging/Health/ExporterEndpointHealthCheckOptions.cs` | 100 | 0 | 0 | 0 | 0 | Auto-properties with no parameters and no invariants of their own |
| H1b `Encina.Messaging/Health/ExporterEndpointHealthCheckOptionsValidator.cs` | 100 | 40 | 0 | 0 | 0 | One test per rule plus the valid case; guard covers the null options argument |
| H1b `Encina.Messaging/Health/ExporterEndpointHealthCheckServiceCollectionExtensions.cs` | 90 | 85 | 0 | 0 | 0 | The registration tests build the provider with `ValidateOnBuild` and `ValidateScopes`; guard covers null `services`, null `factory`, a blank `name` and the nullable `configure`; no integration test of this file exists before H2, where the Jaeger one executes it but its target stays 0 because the unit flag already drives every line |
| H2 `Encina.OpenTelemetry/Jaeger/JaegerOptions.cs` | 90 | 0 | 0 | 0 | 0 | Two new auto-properties with defaults read by the registration tests; no parameters to guard |
| H2 `Encina.OpenTelemetry/Jaeger/JaegerEndpointHealthCheck.cs` | 90 | 0 | 0 | 0 | 50 | A constructor-only subclass driven through the registration tests; the real-container assertion of H2 builds it; no argument checks of its own |
| H2 `Encina.OpenTelemetry/Jaeger/JaegerServiceCollectionExtensions.cs` | 90 | 85 | 0 | 0 | 70 | Existing targets of #613 kept; the new branch is covered by the registration test and the real-container health assertion |
| H3 `Encina.OpenTelemetry.Zipkin/ZipkinOptions.cs` | 90 | 0 | 0 | 0 | 0 | As for `JaegerOptions.cs`, in the manifest of the Zipkin package |
| H3 `Encina.OpenTelemetry.Zipkin/ZipkinEndpointHealthCheck.cs` | 90 | 0 | 0 | 0 | 50 | As for the Jaeger subclass, with the real Zipkin container |
| H3 `Encina.OpenTelemetry.Zipkin/ServiceCollectionExtensions.cs` | 90 | 85 | 0 | 0 | 70 | As for Jaeger; the environment-variable path has its own unit test |
| H4 `Encina.Serilog.OpenTelemetry/SerilogSinkEndpointHealthCheck.cs` | 90 | 0 | 0 | 0 | 50 | A constructor-only subclass; the in-process receiver test of Phase 7 task 5 builds and runs it |
| H4 `Encina.Serilog.OpenTelemetry/ServiceCollectionExtensions.cs` | 90 | 85 | 0 | 0 | 50 | The registration test builds the provider; the in-process sink integration test of Phase 7 task 5 registers and runs the check, so the integration flag is measured here |
| H4 `Encina.Serilog.OpenTelemetry/LoggerSinkConfigurationExtensions.cs` | 85 | 85 | 0 | 0 | 80 | The targets of #182 S4 are carried unchanged; the shared mapping method is driven by both the sink tests and the check tests |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
You are implementing issue #5010: reachability health checks for the Jaeger, Zipkin and Serilog OTLP exporter endpoints, in five pull requests (H1a, H1b, H2, H3 and H4).

PROJECT CONTEXT:
- .NET 10 / C# 14, nullable enabled, pre-1.0: best solution first, no compatibility layers, no [Obsolete]. Edit source only with the Edit/Write tools; PublicAPI lines,
  manifests and changelog fragments through mechanical-fixer; READMEs through docs-writer.
- Starts after the code of #1049 (the OTLP probe), #613 (Jaeger), #614 (Zipkin) and #182 (Serilog sink) is on main. IEncinaHealthCheck lives in Encina.Messaging.Health.

IMPLEMENTATION OVERVIEW:
1. H1a: extract the probe of OtlpExporterHealthCheck into ExporterEndpointProbe (internal, visible to Encina.OpenTelemetry); add ExporterEndpointHealthCheck (name, Uri, options, TimeProvider?;
   no logger) and ExporterEndpointHealthCheckOptions (Timeout 2 s, DegradedThreshold 500 ms, FailureStatus Degraded). H1b: the options validator and AddEncinaExporterEndpointHealthCheck<TCheck>.
2. H2 and H3: AddHealthCheck (default false) and ConfigureHealthCheck on JaegerOptions and ZipkinOptions, the flag read by invoking configure once on fresh options at registration time;
   resolve the endpoint through the code that configures the exporter; register an internal sealed subclass with TryAddEnumerable and the typed descriptor.
3. H4: AddEncinaSerilogSinkHealthCheck(services, configureSink, configureHealthCheck) for the sink configured outside DI.
4. Tests: loopback sockets, FakeTimeProvider, DI with ValidateOnBuild and ValidateScopes, guard tests, real-container integration through the shared fixtures.

KEY PATTERNS:
- IEncinaHealthCheck directly, never EncinaHealthCheck; cancellation propagates; only the probe timeout is a failure; the failure status is configurable (Degraded default pending the maintainer).
- Never report the endpoint (data, description, tag, log); never log an exception message; fixed reasons only.
- One implementation type per registered check so TryAddEnumerable keeps all three; a second helper call adds nothing.
- Methods small enough for CRAP 10 or below; targets never go down.

REFERENCE FILES:
- docs/plans/exporter-endpoint-health-implementation-plan-5010.md
- docs/plans/otlp-health-check-implementation-plan-1049.md
- src/Encina.Messaging/Health/IEncinaHealthCheck.cs
- src/Encina.AspNetCore/Health/HealthCheckBuilderExtensions.cs
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | A health result must be current; nothing is cached across probes. |
| 2 | OpenTelemetry | ❌ N/A | No span or metric of its own; the health publisher of #622 emits the per-check gauge. |
| 3 | Structured Logging | ❌ N/A | The shared check lives in `Encina.Messaging` and cannot use the EventId range of `Encina.OpenTelemetry`, so it logs nothing and adds no EventId (Phase 6); the result and the #622 gauge are the signal. |
| 4 | Health Checks | ✅ Phases 1-4 | This is the feature; the checks reach `AddEncinaHealthChecks` with no change to `Encina.AspNetCore`. |
| 5 | Validation | ✅ Phase 1 | The options validator of the thresholds and the failure status runs at startup; the endpoints are validated by the validators of #613, #614 and #182. |
| 6 | Resilience | ✅ Phase 1 | A bounded probe timeout from `TimeProvider`; no retry or circuit breaker, because the probe is the dependency check. |
| 7 | Distributed Locks | ❌ N/A | Each instance probes its own connection; no shared state. |
| 8 | Transactions | ❌ N/A | A connect is not transactional. |
| 9 | Idempotency | ❌ N/A | A probe is idempotent by nature. |
| 10 | Multi-Tenancy | ❌ N/A | The probe carries no tenant data (C11). |
| 11 | Module Isolation | ❌ N/A | Observability is cross-module by design. |
| 12 | Audit Trail | ❌ N/A | An infrastructure probe, not an auditable operation. |

No row is deferred, so no follow-up issue is needed.

---

## Prerequisites & Dependencies

| Item | State | Effect on this plan |
|------|-------|---------------------|
| [#1049](https://github.com/dlrivada/Encina/issues/1049) — OTLP collector reachability check | Open; plan on `main`, no code | H1a gate: the probe is extracted from its code; its Dilemma 1 and this plan's Design Choice 5 are answered together; this plan's Design Choice 1 also decides whether its OTLP check gets `FailureStatus` |
| [#613](https://github.com/dlrivada/Encina/issues/613) — Jaeger helper | Open; plan on `main`, no code | H2 gate (after H1b); its Design Choice 1 decides only the folder or package of the helper |
| [#614](https://github.com/dlrivada/Encina/issues/614) — Zipkin package | Open; plan on `main`, no code | H3 gate |
| [#182](https://github.com/dlrivada/Encina/issues/182) — Serilog sink | Open; plan on `main`, no code | H4 gate; void if its Design Choice 4 picks option B (no sink) |
| [#622](https://github.com/dlrivada/Encina/issues/622) — health publisher | Open; plan on `main` | Owns the per-check gauge; independent |
| [#906](https://github.com/dlrivada/Encina/issues/906) — observability guide | Open | Receives the "Health checks" paragraph when it exists |

---

## Next Steps

1. Link this plan from #5010; the worker brief for H1a follows once the code of #1049 is on `main`, and H2 to H4 follow their prerequisites.
2. When work on the issue starts, ask the maintainer to answer Design Choices 1 to 7 and register row C12 (failure status default, probe kind, where the shared check lives, the Serilog route, the contract, the options type, when the `AddHealthCheck` flag is read, which is register row C14 and is asked together with the same question of #182; the answers to 1, 3, 5 and 6 go together with the questions of #1049 and Design Choice 3 decides the home of the types of H1a and H1b), record them in a `## Maintainer Decisions` section placed last, and have the adversarial-reviewer verify the Settled and Trivial choices of the register.
3. One commit per phase; the last pull request references `Fixes #5010`.

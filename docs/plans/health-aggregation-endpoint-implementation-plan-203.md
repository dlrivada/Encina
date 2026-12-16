# Implementation Plan: Health Aggregation Endpoint (aggregate and detailed report)

> **Issue**: [#203](https://github.com/dlrivada/Encina/issues/203)
> **Type**: Feature
> **Complexity**: Low (3 phases, about 23 file changes, split into 3 pull requests of 10, 10 and 3 files)
> **Estimated Scope**: about 250 lines of production code, about 450 lines of tests
> **Milestone**: Encina 1.0 (cloud-native, observability)

---

## Summary

Add an aggregate endpoint (`/health`, every registered check, one report) and an opt-in detailed endpoint (`/health/detailed`, per-check data, authorized) to `Encina.AspNetCore`, next to the liveness, readiness and startup probes that #454 delivers, with an optional short result cache.

What exists today, verified on `origin/main`: `HealthCheckBuilderExtensions` (`src/Encina.AspNetCore/Health/HealthCheckBuilderExtensions.cs`) registers `AddEncinaHealthChecks` (one framework registration named `encina` wrapping every `IEncinaHealthCheck` through `CompositeEncinaHealthCheck`), `AddEncinaOutbox`, `AddEncinaInbox`, `AddEncinaSaga`, `AddEncinaScheduling` and `AddEncinaModuleHealthChecks` (tag `modules`). A search of `src/` finds no `MapEncinaHealthChecks`, no `EncinaProbeOptions` and no aggregate endpoint: the probe contract is the plan of #454, not code yet.

The plan delivers, on top of the #454 types:

1. `AggregatePath`, `DetailedPath` and `DetailedAuthorizationPolicy` on the probe options, a response shape with `totalDuration` and per-entry duration (no `data`), and a detailed shape that reuses the `IncludeDetails` shape of #454 (`data` dictionary) plus the durations, with no description or exception text.
2. Two endpoints mapped by `MapEncinaHealthChecks`, with mapping-time validation and a fail-closed authorization rule for the detailed one through its own policy property (Design Choice 5); whether the aggregate is mapped by default is Design Choice 10.
3. An optional result cache with `TimeProvider` (default off), delivered in its own pull request and built only if the maintainer answers Dilemma 2 with the cache.

**Affected packages:**

- `Encina.AspNetCore` - options, endpoint mapping, response writer, logging, README.
- `Encina.Messaging` - dependency only (`IEncinaHealthCheck`, `HealthCheckResult`); no change. `Encina` (core) - no change.
- `Encina.OpenTelemetry` - no change (the health gauge is #622).
- No new package unless the maintainer answers Dilemma 1 with a new `Encina.HealthChecks` package; the same question is open in #454, #181 and #622 and is answered together.

**Provider category**: none. The endpoints read registered checks through `HealthCheckService` and contain no provider code (`AGENTS.md` section 5).

**Differences from the issue text, found while reading the code:**

- `EncinaHealthResponseOptions` registered through `services.Configure` is replaced by properties on the probe options of #454 unless Design Choice 3 says otherwise (recommended, pending the maintainer).
- `IncludeProviderHealthChecks` cannot be implemented as a tag filter: the provider and transport checks carry per-package tags (`ProviderHealthCheckOptions.Tags` defaults to `encina`, `database`, `ready`; `RabbitMQHealthCheck` uses `encina`, `messaging`, `rabbitmq`, `ready`), there is no common `provider` tag. Design Choice 4 replaces the two booleans with an excluded-tags set (recommended, pending the maintainer).
- The issue's `CacheDuration = 5s` example and its own "caching not applicable" row contradict each other; Design Choice 2 records the default as zero.

**Sibling plans (health-checks family)**: #454 owns `EncinaHealthTags`, the options type, `MapEncinaHealthChecks` and the JSON writer; #364 owns per-module registrations; #181 and #622 own the package question and the health gauge; #754 owns `ProviderHealthCheckOptions` consumers. This plan owns only the aggregate path, the detailed path, the excluded-tags set and the cache.

---

## Design Choices

<details>
<summary><strong>1. Home of the aggregate endpoint</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Extend `Encina.AspNetCore`** | No new package; `HealthCheckBuilderExtensions` and `IModuleWithHealthChecks` already live there; ASP.NET types already referenced | Web hosts only |
| **B) A new `Encina.HealthChecks` package** | One discoverable entry point | It must reference every package that owns a check (against pay-for-what-you-use) or hold only base types that already sit in `Encina.Messaging` |

### Chosen Option: **A - extend `Encina.AspNetCore`** (recommended, pending the maintainer)

### Rationale

- A wins when the application is a web host that already references `Encina.AspNetCore`; B wins when a platform team wants one package as the only dependency or non-web hosts expose probes through another transport. The same question is open in #454 (Design Choice 1), #181 (Design Choice 1) and #622 (Design Choice 1) and the answers must be given together.
- Class: Dilemma

</details>

<details>
<summary><strong>2. Health result cache</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) No cache; every request runs the checks** | A failure is visible on the next request; no stale state | Several callers (kubelet, load balancer, monitoring) multiply the load on the dependencies |
| **B) A short result cache, default zero, host opts in** | Bounded load when many callers poll; single-flight evaluation | A failure can be hidden for the cache duration, which delays readiness-based failover |

### Chosen Option: **A - no cache** (recommended, pending the maintainer)

### Rationale

- A wins when failover speed matters and few callers poll; B wins when checks call slow or rate-limited dependencies (broker management APIs) and many callers poll.
- The cache is its own pull request (Phase 2); under A it is not built and Phase 2 is dropped. If B is chosen, only terminal reports are cached, a cancelled or faulted evaluation is never cached, the evaluation uses the application stopping token and not the request token, and expiry reads `TimeProvider`.
- Class: Dilemma

</details>

<details>
<summary><strong>3. Where the aggregate options live</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) New properties on the probe options of #454 (`AggregatePath`, `DetailedPath`, `ExcludedTags`, `CacheDuration`), configured in the one `MapEncinaHealthChecks` call and validated there** | One call, one options object; no second registration to forget | Not the `IOptions` pattern; not bindable from configuration |
| **B) A separate `EncinaHealthResponseOptions` through `services.Configure` with `IValidateOptions` and `ValidateOnStart`** | The standard options pattern; bindable from `appsettings` | Two calls to wire one feature; a host that forgets the registration gets a runtime failure |

### Chosen Option: **A - properties on the probe options** (recommended, pending the maintainer)

### Rationale

- A wins when one mapping call is preferred; B wins when options must come from configuration files, or when the maintainer answers #454 Design Choice 8 with a service-side registration (then both live together).
- Class: Dilemma

</details>

<details>
<summary><strong>4. How the aggregate narrows what it includes</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) An `ExcludedTags` set (default empty): a check carrying any excluded tag is left out** | Works with the tags that exist (`modules`, `database`, `messaging`); no new tag on every provider check | Hosts name tags instead of toggling two booleans |
| **B) The issue's `IncludeModuleHealthChecks` and `IncludeProviderHealthChecks` booleans** | Matches the issue text | There is no common `provider` tag; it needs a new tag added to every provider and transport check |

### Chosen Option: **A - excluded tags** (recommended, pending the maintainer)

### Rationale

- A wins on the code as it is; B wins if the maintainer wants the two named switches and accepts a tag sweep over the provider checks.
- Class: Dilemma

</details>

<details>
<summary><strong>5. Authorization of the detailed endpoint</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Mapping `DetailedPath` without a `DetailedAuthorizationPolicy` (a property of this plan, separate from the #454 `AuthorizationPolicy`) throws `InvalidOperationException` at mapping time (fail closed)** | Details (counts, data dictionaries) can never be exposed anonymously by accident | A host on an internal-only network must still name a policy |
| **B) Allow it without a policy and log a warning at mapping time** | The host that set the path opted in; works for internal monitoring without credentials | One missing line exposes internal state |

### Chosen Option: **A - fail closed** (recommended, pending the maintainer)

### Rationale

- A follows the fail-closed rule for gates (`AGENTS.md` section 3); B wins on a private cluster network where Prometheus or the kubelet carry no credentials. The `AuthorizationPolicy` option of #454 (its Design Choice 12, a separate pending decision) gates only the #454 probes; this plan uses its own `DetailedAuthorizationPolicy`, so the kubelet probes of #454 stay credential-free whatever #454 decides, and the two gates are never coupled.
- Class: Dilemma

</details>

<details>
<summary><strong>6. The detailed endpoint is disabled by default</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `DetailedPath` is null by default; the host sets it to enable the endpoint** | Nothing is exposed unless the host asks | One more line for hosts that want it |
| **B) `/health/detailed` mapped by default** | Convenient | Exposes internal state without an opt-in |

### Chosen Option: **A - disabled by default**

### Rationale

- Option B contradicts the opt-in rule, so only A complies; the issue also says the detailed report is never exposed unless the host opts in.
- Class: Settled
- Settled by: AGENTS.md section 1 (every feature is opt-in, pay-for-what-you-use) and AGENTS.md section 3 (no error message in health results).

</details>

<details>
<summary><strong>7. How the two endpoints are built</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `MapGet` handlers calling `HealthCheckService.CheckHealthAsync` with the excluded-tags predicate and the Encina writer, status codes 200 for Healthy and Degraded and 503 for Unhealthy as the framework does** | Full control of the status code and of the writer on each path | Re-implements the status-code mapping (three lines) |
| **B) `MapHealthChecks` with a `HealthCheckOptions.Predicate` and `ResponseWriter`** | The framework mapping | Status codes and writer are configured through `HealthCheckOptions` per mapping, and the detailed and aggregate endpoints would need two separate option objects |

### Chosen Option: **A - `MapGet` over `HealthCheckService`**

### Rationale

- Both satisfy the ASP.NET Core health-check model; A costs three lines and uses the documented `HealthCheckService.CheckHealthAsync(predicate)` API directly, with no dependency on any pending decision.
- Class: Trivial
- Settled by: ASP.NET Core health checks documentation (https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/health-checks) and AGENTS.md section 6 row 4.

</details>

<details>
<summary><strong>8. No error message or exception text in response bodies</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Response bodies never carry `EncinaError.Message` or exception text** | Complies with the message rule | The aggregate does not show why a check failed |
| **B) Include `EncinaError.Message` or exception text** | Easier debugging | Free text can carry host names, connection details or personal data |

### Chosen Option: **A**

### Rationale

- Only A complies with the rule; B contradicts it.
- Class: Settled
- Settled by: AGENTS.md section 3 (`EncinaError.Message` never reaches health-check results; exceptions go through `ForLogging()`).

</details>

<details>
<summary><strong>9. No check description text and no metric in this plan</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Bodies carry status, check name, duration and, in the detailed report only, the data dictionary; no description text; this plan adds no instrument** | Smallest surface; nothing to name under ADR-054 | The aggregate does not show why a check failed |
| **B) Include the `HealthCheckResult.Description` of each check** | Easier debugging | Descriptions are free text built by each check and may carry host names |

### Chosen Option: **A**

### Rationale

- Both options satisfy AGENTS.md section 3 only when checks never put error text in descriptions, which this plan cannot guarantee for third-party checks; A removes the risk at the cost of detail, and the plan adds no instrument, so there is no metric name or owner to decide here.
- Class: Trivial
- Settled by: this plan adds no code that creates a metric; the descriptions stay out of the bodies and a host reads them through its own logging.

</details>

<details>
<summary><strong>10. Default exposure of the aggregate endpoint</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `AggregatePath` is null by default; the host sets it (for example `/health`) to enable the aggregate** | Follows the opt-in rule of Design Choice 6; nothing is exposed by a host that already calls `MapEncinaHealthChecks` | One more line for hosts that want the aggregate |
| **B) `AggregatePath` defaults to `/health`, anonymous, status and check names only** | Works for load balancers and monitors without configuration | Every host that already calls `MapEncinaHealthChecks` starts exposing the names and status of all its checks unauthenticated |
| **C) `AggregatePath` defaults to `/health` behind its own aggregate policy property** | Names are never anonymous | Probes and load balancers need credentials; the aggregate stops being usable without configuration |

### Chosen Option: **A - disabled by default** (recommended, pending the maintainer)

### Rationale

- A wins on the opt-in principle and on exposure; B wins when the aggregate is expected to be the default load-balancer target with no configuration; C wins when the names must never be anonymous but the endpoint must exist by default.
- Class: Dilemma

</details>

---

## Implementation Phases

### Phase 1: Aggregate and detailed endpoints (pull request 1)

<details>
<summary><strong>Tasks</strong></summary>

PR 1 holds exactly these 10 files; it requires the #454 pull requests 1 and 2 merged first (`EncinaProbeOptions`, `MapEncinaHealthChecks`, the writer):

| # | File | Change |
|---|------|--------|
| 1 | `src/Encina.AspNetCore/Health/EncinaProbeOptions.cs` | modify (`AggregatePath` default per Design Choice 10, `DetailedPath` default null, `DetailedAuthorizationPolicy`, `ExcludedTags`; `CacheDuration` is added in PR 2) |
| 2 | `src/Encina.AspNetCore/Health/EncinaHealthEndpointRouteBuilderExtensions.cs` | modify (map the two endpoints, validation, fail-closed rule) |
| 3 | `src/Encina.AspNetCore/Health/EncinaProbeResponseWriter.cs` | modify (aggregate and detailed shapes) |
| 4 | `src/Encina.AspNetCore/Health/HealthCheckLog.cs` | modify (247 mapped, 248 evaluation failed) |
| 5 | `src/Encina.AspNetCore/PublicAPI.Unshipped.txt` | modify (`mechanical-fixer`) |
| 6 | `tests/Encina.UnitTests/AspNetCore/Health/AggregateEndpointTests.cs` | new |
| 7 | `tests/Encina.GuardTests/AspNetCore/Health/MapEncinaHealthChecksGuardTests.cs` | modify (file created by #454; add the aggregate cases) |
| 8 | `tests/Encina.IntegrationTests/AspNetCore/Health/AggregateEndpointsIntegrationTests.cs` | new (`TestServer`, in-process checks, no database) |
| 9 | `.github/coverage-manifest/Encina.AspNetCore.json` | modify (`mechanical-fixer`) |
| 10 | `changelog.d/203-health-aggregation-endpoint.added.md` | new (`mechanical-fixer`) |

Tasks:

1. Extend `EncinaProbeOptions` with `AggregatePath` (null disables; its default is Design Choice 10, pending the maintainer), `DetailedPath` (null disables, Design Choice 6), `DetailedAuthorizationPolicy` (its own property, null by default; the `AuthorizationPolicy` option of #454 gates only the #454 probes, as its Design Choice 12 decides, and this plan neither reads nor depends on it) and `ExcludedTags`; mapping validates leading slash and that every configured path is distinct from the #454 paths (`InvalidOperationException` at mapping time).
2. Map the aggregate with a predicate that excludes checks carrying an excluded tag (Design Choice 4); map the detailed endpoint only when `DetailedPath` is set and throw when `DetailedAuthorizationPolicy` is null (Design Choice 5, fail closed); apply `RequireAuthorization(DetailedAuthorizationPolicy)` to the detailed endpoint only. The aggregate endpoint carries no policy of this plan (Design Choice 10).
3. The writer emits `{ "status", "totalDuration", "entries": { name: { "status", "duration" } } }` for the aggregate; the detailed report reuses the `IncludeDetails` shape of #454 (`{status, entries:{name:{status,data}}}`, #454 Design Choice 5) and only adds `totalDuration` and per-entry `duration`; no description, no exception; the failed evaluation returns 503 and logs 248 with the exception type through `ForLogging()`.
4. Logging: `HealthCheckLog` (created by #454) gains 247 (`AggregateEndpointsMapped`, paths, Information) and 248 (`HealthReportEvaluationFailed`, Error), inside `AspNetCore` 200-249 and after the ids claimed by #454 (226-229), #355 (230-231), #141 (232), #3994 (233-240), #159 (241-242) and #4596 (243-246); re-grep the open plan branches and `src` when work starts.
5. Tests and manifest targets with one-sentence justifications: unit (excluded tags, shapes, no message text, 503 on Unhealthy); guard (in `MapEncinaHealthChecksGuardTests.cs`: `MapEncinaHealthChecks` null arguments, and the writer cases `WriteAsync_NullContext_Throws` and `WriteAsync_NullReport_Throws`); integration (`/health` 200 and 503, detailed 404 when disabled, mapping throws without `DetailedAuthorizationPolicy`, authorized request reads `data`). Targets: `EncinaProbeResponseWriter.cs` unit 90 and guard 15 (the two writer guard cases above), `EncinaHealthEndpointRouteBuilderExtensions.cs` unit 85, guard 15 (the null-argument cases in the same guard file) and integration 60, `EncinaProbeOptions.cs` unit 90 and guard 0 (properties only, no parameters for guard tests to reach), `HealthCheckLog.cs` unit 70 and guard 0 (source-generated partial methods, no parameters guard tests can reach; same values as #454). Floor: `.github/coverage-manifest/Encina.AspNetCore.json` has no row for these files on main because #454 is not merged, so the floor is the #454 value, raised here if #454 merges higher, and never lowered by this PR.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```
CONTEXT:
Encina is a .NET 10 / C# 14 library. #454 added EncinaProbeOptions, MapEncinaHealthChecks and the Encina response
writer in src/Encina.AspNetCore/Health. Issue #203 adds an aggregate endpoint and an opt-in detailed endpoint.

TASK:
Extend the probe options, map /health and the optional detailed endpoint, extend the writer and add EventIds 247-248.

KEY RULES:
- No error text or description in any body; the detailed data dictionary only on the authorized detailed endpoint.
- Mapping throws InvalidOperationException for invalid or duplicate paths and for DetailedPath without DetailedAuthorizationPolicy.
- Evaluation uses HealthCheckService; exceptions logged by type through ForLogging(); no metric here.
- Zero warnings; PublicAPI lines through mechanical-fixer; Shouldly tests, no Thread.Sleep.

REFERENCE FILES:
- src/Encina.AspNetCore/Health/HealthCheckBuilderExtensions.cs
- src/Encina.AspNetCore/Health/CompositeEncinaHealthCheck.cs
- docs/plans for #454 (probe options and writer)
- .github/coverage-manifest/Encina.AspNetCore.json
```

</details>

### Phase 2: Optional result cache (pull request 2, only if Dilemma 2 chooses the cache)

<details>
<summary><strong>Tasks</strong></summary>

PR 2 holds exactly these 10 files:

| # | File | Change |
|---|------|--------|
| 1 | `src/Encina.AspNetCore/Health/HealthReportCache.cs` | new (internal, single-flight, `TimeProvider`) |
| 2 | `src/Encina.AspNetCore/Health/EncinaProbeOptions.cs` | modify (`CacheDuration`, default zero) |
| 3 | `src/Encina.AspNetCore/Health/EncinaHealthEndpointRouteBuilderExtensions.cs` | modify (use the cache) |
| 4 | `src/Encina.AspNetCore/Health/HealthCheckLog.cs` | modify (249 served from cache, Debug) |
| 5 | `src/Encina.AspNetCore/PublicAPI.Unshipped.txt` | modify (`mechanical-fixer`) |
| 6 | `tests/Encina.UnitTests/AspNetCore/Health/HealthReportCacheTests.cs` | new (`FakeTimeProvider`, concurrent callers share one evaluation) |
| 7 | `tests/Encina.GuardTests/AspNetCore/Health/MapEncinaHealthChecksGuardTests.cs` | modify (negative duration) |
| 8 | `tests/Encina.IntegrationTests/AspNetCore/Health/AggregateEndpointsIntegrationTests.cs` | modify (second request served from cache) |
| 9 | `.github/coverage-manifest/Encina.AspNetCore.json` | modify (`mechanical-fixer`; `HealthReportCache.cs` unit 90, guard 0 because the type is internal without guard-reachable parameters; `HealthCheckLog.cs` unit 70 and guard 0 as in PR 1; `EncinaProbeOptions.cs` and the mapping file keep their PR 1 targets) |
| 10 | `changelog.d/203-health-report-cache.added.md` | new (`mechanical-fixer`) |

Tasks: only a terminal report is cached; a cancelled or faulted evaluation is not; a negative `CacheDuration` throws at mapping time; the cache is per endpoint key (aggregate, detailed) so the detailed data never serves the aggregate; the evaluation uses the application stopping token.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```
CONTEXT:
Phase 1 is merged. The maintainer chose the short result cache (Dilemma 2). TimeProvider comes from the service provider.

TASK:
Add HealthReportCache, CacheDuration validation and EventId 249.

KEY RULES:
- Single-flight evaluation; never cache a cancelled or faulted evaluation; expiry through TimeProvider only.
- Detailed and aggregate reports never share a cache entry.

REFERENCE FILES:
- src/Encina.AspNetCore/Health/EncinaHealthEndpointRouteBuilderExtensions.cs
- tests/Encina.UnitTests/AspNetCore/Health
```

</details>

### Phase 3: Documentation (pull request 3)

<details>
<summary><strong>Tasks</strong></summary>

PR 3 holds exactly these 3 files: `docs/guides/health-checks.md` (aggregate, detailed, cache trade-off, authorization), `src/Encina.AspNetCore/README.md` (example), `docs/engineering/eventid-block-registry.md` (row `| AspNetCore 200-249 | 247-248 | #203 |`, extended to `247-249` only if the cache of Design Choice 2 is built; the registry row lands in this last PR after the code PRs that claim the ids). All three through `docs-writer`; no coverage figures typed by hand; an ADR only if Dilemma 1 chooses a new package (its number assigned when the ADR pull request opens).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```
CONTEXT:
Code and tests are merged. Documentation remains.

TASK:
Update the health-checks guide, the AspNetCore README and the EventId registry row.

KEY RULES:
- English, no emojis, no hand-typed coverage figures; changelog fragments already exist in PR 1 and PR 2.

REFERENCE FILES:
- docs/guides/health-checks.md
- src/Encina.AspNetCore/README.md
- docs/engineering/eventid-block-registry.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard | Relevance |
|----------|-----------|
| ASP.NET Core health checks (`HealthCheckService`, tag predicates) | Aggregate evaluation and status codes |
| Kubernetes probes | The aggregate is not a probe; probes stay with #454 |
| AGENTS.md sections 1, 3, 6 | Opt-in, fail closed, no error text, `IEncinaHealthCheck` reuse |
| ADR-054 | Metric naming conventions; this plan emits no metric |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in This Feature |
|-----------|----------|----------------------|
| `HealthCheckBuilderExtensions` | `src/Encina.AspNetCore/Health/HealthCheckBuilderExtensions.cs` | Registrations the aggregate reads |
| `CompositeEncinaHealthCheck`, `EncinaHealthCheckAdapter` | `src/Encina.AspNetCore/Health/` | Existing aggregation and adapter |
| `IModuleWithHealthChecks`, tag `modules` | `src/Encina.AspNetCore/Modules/IModuleWithHealthChecks.cs` | Module checks appear in the aggregate |
| `ProviderHealthCheckOptions` | `src/Encina.Messaging/Health/ProviderHealthCheckOptions.cs` | Per-package tags that make `ExcludedTags` necessary |
| `EncinaProbeOptions`, `MapEncinaHealthChecks`, writer | plan #454 (not in `src/` yet) | Extended here |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.AspNetCore` | 247-248 (249 only if the cache is built) inside the existing 200-249 | Claimed so far: 208-211 #3443, 212-217 #710, 218-225 #2229, 226-229 #454, 230-231 #355, 232 #141, 233-240 #3994, 241-242 #159, 243-246 #4596 (re-grep the open plan branches at work start); 247-248 PR 1, 249 PR 2 only if Design Choice 2 chooses the cache; no new range |

### Estimated File Count

| Category | New Files | Modified Files | Notes |
|----------|-----------|----------------|-------|
| Production code | 1 | 7 | `HealthReportCache.cs` new; options (2 PRs), mapping (2 PRs), writer, log (2 PRs) modified |
| Tests | 3 | 3 | unit (2), integration (1) new; guard (2 PRs) and integration (1) modified |
| Documentation | 0 | 3 | guide, README, registry |
| Configuration | 2 | 4 | two changelog fragments; two PublicAPI and two manifest edits |
| **Total** | **6** | **17** | 23 file changes in 3 pull requests: 10 (3 new, 7 modified), 10 (3 new, 7 modified) and 3 (3 modified); each at most 15 files |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Complete Implementation Prompt - All Phases</strong></summary>

```
PROJECT CONTEXT:
Encina is a .NET 10 / C# 14 library, pre-1.0. Issue #203 adds an aggregate health endpoint and an opt-in authorized
detailed endpoint to Encina.AspNetCore on top of the probe contract of #454.

IMPLEMENTATION OVERVIEW:
1. Options: AggregatePath (default per Design Choice 10), DetailedPath (null by default), DetailedAuthorizationPolicy, ExcludedTags, optional CacheDuration.
2. MapEncinaHealthChecks maps the two endpoints with MapGet over HealthCheckService; detailed requires its own DetailedAuthorizationPolicy.
3. Writer shapes without descriptions or exceptions; EventIds 247-248 (249 only with the cache) in the AspNetCore range.
4. Optional report cache with TimeProvider only if the maintainer chooses it; documentation through docs-writer.

KEY PATTERNS:
- Fail closed; opt-in; no error text; no metric (owned by #622).
- PublicAPI, manifest and changelog through mechanical-fixer.

REFERENCE FILES:
- src/Encina.AspNetCore/Health/HealthCheckBuilderExtensions.cs
- src/Encina.Messaging/Health/ProviderHealthCheckOptions.cs
- .github/coverage-manifest/Encina.AspNetCore.json
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ⏭️ Defer | The optional response cache of Design Choice 2 is an endpoint cache, not an `ICacheProvider` use; built only if the maintainer chooses it |
| 2 | OpenTelemetry | ⏭️ Defer | The health gauge is owned by #622; this plan emits no metric or span |
| 3 | Structured Logging | ✅ Include | EventIds 247-248 (249 only if the cache is built) in the existing AspNetCore range, codes and exception types only |
| 4 | Health Checks | ✅ Include | This is the feature |
| 5 | Validation | ✅ Include | Paths, authorization rule and cache duration validated at mapping time |
| 6 | Resilience | ❌ N/A | No external call of its own; per-check timeouts belong to the checks |
| 7 | Distributed Locks | ❌ N/A | Each instance reports itself |
| 8 | Transactions | ❌ N/A | Read-only |
| 9 | Idempotency | ❌ N/A | Health requests are repeatable |
| 10 | Multi-Tenancy | ⏭️ Defer | Per-tenant health is the follow-up shared with #454 and #622; no tenant data in the report; `ITenantContext` does not exist |
| 11 | Module Isolation | ⏭️ Defer | Module checks appear through the `modules` tag; per-module registrations are #364 |
| 12 | Audit Trail | ❌ N/A | Infrastructure monitoring |

**Deferred items:**

- Health gauge: #622. Per-module registrations: #364. Per-tenant health: the follow-up shared with #454 (draft artifacts/decisions/plan-batch/followups/per-tenant-health-checks.md).

---

## Prerequisites & Dependencies

| Prerequisite | Status | Notes |
|--------------|--------|-------|
| #454 pull requests 1 and 2 (options type, mapping, writer) | Plan on main, code pending | Phase 1 cannot compile before them; names follow what #454 ships |
| EventId range 200-249 | ✅ Available | 247-249 free after the claims listed above |
| Maintainer answers to Dilemmas (Design Choices 1, 2, 3, 4, 5 and 10) | Pending | Asked when work starts |

---

## Next Steps

1. The orchestrator asks the maintainer Design Choices 1, 2, 3, 4, 5 and 10 (the Dilemmas) when work starts (Dilemma 1 together with #454, #181 and #622; Dilemma 3 together with #454 Design Choice 8), records the answers under `## Maintainer Decisions`, then briefs two or three workers.
2. After merge, comment on #203 with the result and the differences from the issue text.

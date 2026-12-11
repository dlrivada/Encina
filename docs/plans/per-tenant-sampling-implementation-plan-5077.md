# Implementation Plan: Per-Tenant Trace Sampling Rates in `EncinaSampler` (Only When Multi-Tenancy Is On)

> **Issue**: [#5077](https://github.com/dlrivada/Encina/issues/5077)
> **Type**: Feature (observability, multi-tenancy; `Encina` core and `Encina.OpenTelemetry`)
> **Related**: #183 (trace sampling: `EncinaSampler`, `SamplingConfiguration`; plan `docs/plans/trace-sampling-implementation-plan-183.md`, prerequisite), #2676 (tenant telemetry helper `TenantTelemetry`; plan `docs/plans/tenant-telemetry-tag-implementation-plan-2676.md`, prerequisite), ADR-054 (D2 child or link rule, D4 tenant tag only when multi-tenancy is on and no baggage), #906 (observability guide, owns the tenant cardinality text), #184 (request spans), ADR-062
> **Complexity**: Small to medium (the rule lookup is a dictionary read; the work is carrying the tenant to the sampler at span creation without a new allocation on the common path, and being honest about which spans a tenant rule can reach)
> **Estimated Scope**: ~330 lines of production code + ~700 lines of tests + one documentation addition, in three code pull requests and one documentation pull request of at most 15 files and 900 lines each

---

## Summary

### What exists today (read on 2026-12-11, main `149a32876`)

- **The two prerequisites are plans only.** A search of `src` finds no `EncinaSampler`, `SamplingConfiguration`, `SamplingRule`, `RequestSpanKeys` or `TenantTelemetry`. #183 and #2676 are open; only their plans are merged (`docs/plans/trace-sampling-implementation-plan-183.md`, `docs/plans/tenant-telemetry-tag-implementation-plan-2676.md`). This plan is written against those two plans: it names their types and keeps every choice of theirs that is still a Dilemma as a dependency, not as a fact (the table in "Prerequisites and Dependencies").
- **The dispatcher spans carry no creation-time attribute.** `EncinaDiagnostics.StartActivity` (`src/Encina/Diagnostics/EncinaDiagnostics.cs:21-37`) calls `ActivitySource.StartActivity(name, ActivityKind.Internal)` and sets every tag afterwards; `Encina.Publish` is started the same way (`src/Encina/Dispatchers/Encina.NotificationDispatcher.cs:55`) and so is the stream span (`src/Encina/Core/StreamDispatcher.cs:29`). A sampler sees only creation-time attributes, so the tenant cannot be read today. #183 phase 1 adds the request-name attribute at creation; this plan adds the tenant next to it.
- **The tenant is known before the span starts.** Every dispatch resolves its context first (`AmbientRequestContext.Resolve`, `src/Encina/Core/Encina.cs:93` and `:108`) and enters it as the ambient context (`AmbientRequestContext.Enter`, `src/Encina/Dispatchers/Encina.RequestDispatcher.cs:46`) before `EncinaDiagnostics.SendStarted` (`:58`). `IRequestContext.TenantId` (`src/Encina/Abstractions/IRequestContext.cs:125`) is available as the `context` argument of the three dispatcher entry points. A nested dispatch inherits the outer tenant (`AmbientRequestContext.Resolve` remarks, `ForNestedDispatch`).
- **`ITenantContext` does not exist** (the #2676 plan found the same: the issue text names a type that is not in `src`). "Multi-tenancy is on" is the `MultiTenancyMarker` in the container (`src/Encina/Abstractions/MultiTenancyMarker.cs`, registered by `AddEncinaTenancy`, `src/Encina.Tenancy/ServiceCollectionExtensions.cs:109`), checked elsewhere through `IServiceProviderIsService` (`src/Encina.Security.ABAC/DecisionAudit/ABACDecisionAuditReader.cs:191`) or an optional constructor parameter (`src/Encina.Caching/Behaviors/QueryCachingPipelineBehavior.cs:74`).
- **The core class has no marker today.** `Encina` is built from an `IServiceScopeFactory` plus optional services (`src/Encina/Core/Encina.cs:36-51`) and is registered scoped (`src/Encina/Core/ServiceCollectionExtensions.cs:59`, `TryAddScoped<IEncina, Encina>()`), so any per-instance cache is a per-scope cache. How the flag reaches it is register row C6 (a Dilemma).
- **`EncinaOpenTelemetryOptions` has no `Sampling` member today** (`src/Encina.OpenTelemetry/EncinaOpenTelemetryOptions.cs`: `ServiceName`, `ServiceVersion`, `EnableMessagingEnrichers`); #183 phase 2 adds it.
- **The ASP.NET Core server span is the root of an HTTP trace.** `ParentBasedSampler` (#183 Design Choice 6, Settled) consults the Encina sampler only for a span with no parent. In an ASP.NET Core application the root is `Microsoft.AspNetCore.Hosting.HttpRequestIn`, started before any tenant middleware runs, so a tenant rule cannot reach it. Tenant rules apply only to traces that Encina roots: a `Send`, `Publish` or `Stream` with no parent span whose context carries a tenant (for example a worker or console host that sets the tenant on the context, or a `Publish` that starts a trace). Not every background root has a tenant: the outbox and delayed-retry processors have no tenant source (#2676 plan, summary, `tenantId: null`), and an outbox `Send` consumer span is a child (ADR-054 D2). In a multi-tenant ASP.NET Core application, the main case, the feature is inert until the follow-up exists, so the value of this issue depends on it. The limit is documented (phase 4) and tracked (follow-up issue #5099).

### What the issue proposes and what this plan changes

The issue proposes an immutable list of tenant rules on `SamplingConfiguration`, matched by exact tenant id against the creation-time tag `TenantTelemetry.AttributeName`, with the core dispatcher passing the tag at `StartActivity` only when multi-tenancy is on and the tenant is non-blank. Three facts sharpen it: the tag key and the on/off rule are #2676's (`encina.tenant_id`, no tag when blank or off), not new here; the dispatcher has no flag today (above); and `SamplingParameters.Tags` is an `IEnumerable` whose enumeration allocates unless the sampler checks for an array first (Design Choice 5, register row C8). The rate combination (Design Choice 1) is the issue's own Dilemma and stays one.

### What this plan delivers

- Core (`Encina`): the three dispatcher spans (`Encina.Send`, `Encina.Publish`, `Encina.Stream`) start with the tenant attribute `TenantTelemetry.AttributeName` next to the #183 request-name attribute, only when multi-tenancy is on and the tenant is non-blank; the flag reaches `Encina` as in register row C6 (recommended: an optional trailing `MultiTenancyMarker?` constructor parameter, one PublicAPI line).
- `Encina.OpenTelemetry`: `TenantSamplingRule(string TenantId, double Rate)`, `SamplingConfiguration.TenantRules` (an init member, default empty), validation (rate finite and within 0 to 1, tenant id non-blank and at most 128 characters, no duplicate tenant, at most 256 tenant rules), the lookup in the matcher, and the combination rule of Design Choice 1 in `EncinaSampler`.
- Documentation: the #183 guide (`docs/features/trace-sampling.md`) gains the tenant section and the ASP.NET Core limit; a benchmark justification file.
- Shared pieces and owner: #183 owns `SamplingConfiguration`, `EncinaSampler`, the matcher, the validator and the creation-tag call; #2676 owns the key, `ValueFor` and the on/off rule; this plan owns `TenantSamplingRule`, `TenantRules` and the tenant lookup.
- Affected packages: `Encina` (core) and `Encina.OpenTelemetry`. Provider category: Observability (OpenTelemetry); no database, cache, transport or lock provider is touched, so the provider matrix does not apply (the issue says the same).
- Not delivered, with the reason: a tenant rule on the ASP.NET Core server span (follow-up issue #5099); a tenant attribute on the decisions counter (register row C2); wildcard tenant patterns (Design Choice 4); loading rules from a store or a per-tenant configuration service (the list is bounded configuration, Design Choice 4).

---

## Design Choices

<details>
<summary><strong>1. How a tenant rate and a request rate combine (Dilemma D1 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The tenant rate overrides: a tenant with a rule is sampled at its rate, whatever the request-name rule or the default says** | A deployment that sells a sampling tier per tenant can trace a premium tenant at 1.0 even for a health check it calls; one rule per tenant, easy to explain | A tenant rule can raise the rate above a request rule that was written to cap a noisy request; a "noisy tenant at 0.01" is raised back to 1.0 for a request rule at 1.0 |
| **B) The lower of the two applies: `min(tenant rate, request-side rate)`, where the request-side rate is the matching request-name rule, else the default rate** | A cost cap per tenant that no request rule can raise; matches the issue's motivation ("a high-volume tenant is sampled less"); the result never exceeds either configured rate | Tenant rules can only lower a rate: a tenant rate above the request-side rate is ineffective (tenant 0.5 with default 0.1 samples at 0.1), so a premium tier needs the request rule or the default raised for everyone; the guide says so and 7013 reports how many tenant rules sit above the default rate, so an operator sees an ineffective rule |
| **C) The request-name rule wins when one matches; the tenant rate replaces only the default** | A request rule stays the most specific input, as in #183 Design Choice 5 | A tenant rule never changes the rate of a named request, so the high-volume tenant keeps its volume on the requests that dominate it |

### Chosen Option: **B — The lower of the two** (recommended, pending the maintainer)

### Rationale

- B wins for the purpose stated in the issue (cost isolation of a high-volume tenant) and for a host that wants one predictable guarantee: the effective rate never exceeds the tenant cap. A wins for a deployment that sells a sampling tier per tenant (the premium tenant is traced at 1.0 on every request). C wins for a host whose request rules are operational pins (always trace `PlaceOrder`) that no tenant setting may change.
- The decision is a pure function of the configuration snapshot and the trace id, so any of the three is the same cost: one dictionary read and one comparison. A tenant with no rule, or no tenant at all, gets the request-side rate unchanged (register row C1).
- If the maintainer picks A or C, only the combine step of `EncinaSampler.ShouldSample` and its tests change; the configuration types do not.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. How the tenant reaches the sampler</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A creation-time attribute `TenantTelemetry.AttributeName` passed to `StartActivity` by the three dispatcher spans (the issue's text)** | The only per-span input a sampler is given; the same key and rule as #2676, so one tag stays on the finished span for the backend; no dependency from the sampler on the container | A tenant span's creation-tag array has one more element than #183's (16 bytes) |
| **B) The sampler reads the ambient request context** | No tag array and no change to the span start | The sampler would need the accessor (internal state of core, `AsyncLocal`) and would depend on dispatch order; it cannot serve any other source of a sampling decision; the tenant is still absent on the span unless set separately |
| **C) Put the tenant in `TraceState` or a link** | Visible to a downstream sampler | A tenant id would travel to every downstream service in `tracestate`, which is the propagation ADR-054 D4 rejects ("no baggage") |

### Chosen Option: **A — Creation-time attribute**

### Rationale

- A wins because it is the sampling API's own input and it keeps tenant propagation inside the process (ADR-054 D4). B wins for a host with one very hot tenant path where even one small array per span matters; C wins for a system that wants every service of a trace to apply the same tenant policy, a propagation ADR-054 D4 declined.
- Cost: #183 phase 1 allocates a one-element tag array per span, inside the `HasListeners()` branch (its register row C6); it does not cache arrays. When no tenant applies (multi-tenancy off, or a blank tenant) this plan adds nothing to that. When a tenant applies, the array has two elements instead of one: one extra `KeyValuePair<string, object?>` (two references, 16 bytes on 64-bit) and no extra object. Phase 1 pins it with an allocation test that compares marker-off against marker-on in the same run, calling the tag-building helper directly (synchronous, one thread, so `GC.GetAllocatedBytesForCurrentThread` is exact): the difference is at most one element. A per-type static array cache would remove even the #183 allocation, but it is #183's decision, not made here.
- B and C are not alternatives that comply: B gives the sampler no per-span input of its own and ties it to core's internal ambient state; C sends the tenant downstream in `tracestate`, which ADR-054 D4 rejects.

**Class:** Settled
**Settled by:** Issue #5077 Proposed Solution (the tenant is "the creation-time tag"); ADR-054 D4 (no baggage, no propagation of the tenant); OpenTelemetry Trace SDK (a sampler's inputs are the creation attributes)

</details>

<details>
<summary><strong>3. What happens with no tenant (and with multi-tenancy off)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) No tenant tag is passed; tenant rules do not match; the request-name rule and the default rate apply as in #183** | Telemetry is not a gate: a missing tenant never changes what runs, only the rate; the same rule as #2676 (blank means no tenant) | A request with a lost tenant is sampled at the default rate |
| **B) A configurable "no tenant" rate (a new `NoTenantRate` member) used when multi-tenancy is on and the tenant is blank** | Lets a host sample system or anonymous traffic, often the highest-volume source, differently; with the lower-of-two rule of Design Choice 1 it also keeps a lost tenant under a cap | A new configuration member; the issue says a request with no tenant uses the default and request rules |
| **C) Drop the span when multi-tenancy is on and the tenant is missing** | Fail closed in the compliance sense | Sampling is not a compliance or security gate (`AGENTS.md` section 3 limits fail-closed to those gates); dropping every span of a system request would blind operators |

### Chosen Option: **A — Default behavior, no tenant rule**

### Rationale

- The issue states the rule (with multi-tenancy off, or no tenant, the default and request rules apply); a sampling rate denies nothing, so fail-closed does not apply (`AGENTS.md` section 3 covers compliance and security gates). B is a feature the issue does not ask for (a `NoTenantRate` member could be added later without breaking `TenantRules`); C is not a valid reading of fail-closed.
- Whether the tag is emitted for a blank tenant is settled elsewhere (ADR-054 D4; #2676 register rows C1 and C4). With multi-tenancy off no tenant tag exists, so the rule list is inert (register row C5).

**Class:** Settled
**Settled by:** Issue #5077 Proposed Solution (no tenant tag with multi-tenancy off, default and request rules apply); ADR-054 D4; #2676 plan register rows C1 and C4 (a blank tenant is no tenant; telemetry is not a gate)

</details>

<details>
<summary><strong>4. Tenant rule matching and its bounds</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Exact, ordinal, case-sensitive match on the tenant id in a compiled dictionary; at most 256 tenant rules, tenant id at most 128 characters, no duplicates** | One hash lookup, no allocation; the same bounds and comparison as #183; tenant ids are opaque identifiers | No pattern rules (`acme-*`); a host with thousands of tenants cannot list them all |
| **B) The same wildcard matcher as request names** | Group tenants by prefix | A tenant id is not a name with structure; two matching patterns need a precedence rule across both dimensions; cost grows with the pattern count |
| **C) A per-tenant rate service called by the sampler (store or cache lookup)** | Unbounded tenants, rates changed without a deploy | An I/O or lock call inside a sampler on the hot path; a sampler must never block |

### Chosen Option: **A — Exact match, bounded list** (recommended, pending the maintainer)

### Rationale

- A wins because tenant ids are opaque and the issue says "matched by exact tenant id". The bounds (256 tenant rules, 128 characters) are a configuration-size guard, not a match-cost bound (a dictionary read is constant): they keep the snapshot and its startup log small and reject a mistaken bulk load. They mirror #183's caps, which are themselves pending there. A SaaS with 300 high-volume tenants out of 1,000 would hit 256: the cap value is part of what the maintainer decides, and `EncinaSampler.Update` (#183 Design Choice 7) lets a host swap the snapshot from its own source. B wins for hierarchical tenant naming; C wins for a host with unbounded tenants and live rates that accepts a lookup inside the sampler.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Reading the creation tags without an allocation</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The sampler checks `parameters.Tags` for `KeyValuePair<string, object?>[]` first and loops by index; any other `IEnumerable` falls back to its enumerator** | The dispatcher always passes an array, so the sampler's common path allocates nothing; the fallback keeps a foreign caller correct | Two loops to test |
| **B) Always `foreach` over `IEnumerable`** | One loop | An interface enumeration allocates an enumerator on every span, which a sampler on the span-start path should avoid |

### Chosen Option: **A — Array fast path with an enumerator fallback**

### Rationale

- The sampler runs once per root span, so the cost is small, but the sampler must add no allocation per span. Phase 3 asserts zero bytes allocated in `ShouldSample` for an array-backed tag list, with a tenant, a request rule and neither, and tests the enumerator fallback and a `null` tag list separately. Whether the SDK hands the creation array through unchanged is proven by the same test, not assumed.

**Class:** Trivial
**Settled by:** ADR-054 settled point 7 ("instrumentation costs nothing without a listener": it covers the listener-less path only) and the .NET fact that enumerating an interface-typed array allocates an enumerator; the zero-allocation test of phase 3 is the evidence for the sampler itself

</details>

### Register of defaults and semantics

| Id | Choice | Class | Basis |
|----|--------|-------|-------|
| C1 | A tenant with no rule: the request-side rate (matching request-name rule, else the default rate) is used unchanged. No tenant and multi-tenancy off follow Design Choice 3 | Trivial | Issue #5077 Proposed Solution (default and request rules apply when no tenant rule matches); Design Choice 3 |
| C2 | The `encina.sampling.decisions` counter gains no tenant attribute (the issue's own item 4, marked Settled there). A later issue may tag the counter only for tenants that have a rule (bounded by the cap) if a deployment must prove per-tenant rates from metrics; ADR-054 D4 would allow it and #906 documents the cardinality | Settled | Issue #5077 Alternatives Considered item 4; #183 plan register row C5 |
| C3 | No per-span log line; the configuration events keep their ids: 7013 (configured) gains three parameters: the tenant rule count, the count of tenant rules above the default rate (ineffective under the recommended Design Choice 1) and `bool? multiTenancyEnabled` (`null` when the sampler is built directly), numbers and a flag only; 7015 (update rejected) gains the reason codes of the new checks. No new EventId and no new range: the slot 61050-61099 considered for this feature is not used, and 7013-7015 stay inside `EventIdRanges.OpenTelemetry` 7000-7099 (moves in #4007) | Settled | #183 plan register row C4; `AGENTS.md` section 7 (EventIds inside the registered range, packed). **Verified:** adversarial-reviewer 2026-12-11 |
| C4 | Tenant rule validation at `WithEncina()` and `Update`: rate finite and within 0 to 1 (NaN and infinity rejected), tenant id non-blank and at most 128 characters, no duplicate tenant id, at most 256 tenant rules (the cap value is Design Choice 4), `TenantRules` not null (the validator owns the null and blank checks; the records and the `init` member do not throw, so there is no guard test on the records: `TenantSamplingRule.cs` guard target 0, and `SamplingConfiguration.cs` keeps its #183 guard target because `TenantRules` adds no check; guard tests cover the validator entry points and a valid empty list). No `EncinaError` is created, so no ADR-062 `ErrorCategory` | Trivial | #183 plan register row C2 (the checks only; the cap values and the failure mode are row C11) |
| C5 | `TenantRules` configured while multi-tenancy is off: accepted, never matches, and 7013 reports `multiTenancyEnabled` so an operator sees an inert rule. `WithEncina` reads the marker inside the `SetSampler(provider => ...)` callback (`provider.GetService<MultiTenancyMarker>() is not null`), never on `builder.Services` at configuration time, so the result is the same in any registration order; it passes the flag to an `internal` `EncinaSampler` constructor overload `(SamplingConfiguration, ILogger<EncinaSampler>?, bool? multiTenancyEnabled)`. The #183 public constructor `EncinaSampler(SamplingConfiguration configuration, ILogger<EncinaSampler>? logger = null)` is unchanged and passes `null`, so there is no `PublicAPI.Unshipped.txt` line | Settled | Issue #5077 Proposed Solution ("with multi-tenancy off, no tenant tag exists, so tenant rules never match and the default and request rules apply"); ADR-054 D4 |
| C11 | The cap values (256 tenant rules, 128 characters) and the failure mode of an invalid configuration (startup `InvalidOperationException`, `Update` returns `false` and keeps the old snapshot) | Dilemma (recommended: #183's values, pending the maintainer) | Dependencies on #183 register row C2 (still a Dilemma) and Design Choice 4 here; the plan follows what the maintainer decides for both |
| C6 | How core learns that multi-tenancy is on. A) an optional trailing constructor parameter `MultiTenancyMarker? multiTenancy = null` on `Encina`, stored in an `internal readonly bool` (read by `StreamDispatcher` too, which is a separate class); costs nothing per dispatch, adds one `src/Encina/PublicAPI.Unshipped.txt` line, and `Encina` is scoped so DI fills it. B) a scope read per dispatch (`IServiceProviderIsService`); no API change, a cost on every dispatch (the stream span starts before its scope). C) a cached lazy read from a scope; per scope, so no real saving | Dilemma (recommended: A, pending the maintainer) | Precedent for A: `QueryCachingPipelineBehavior.cs:74` and #2676 Design Choice 1 option A and row C5 (the marker is read by the constructor, never resolved from a scope); B wins for a team that refuses any public constructor change |
| C7 | The tenant attribute is passed on every dispatcher span of the three kinds (`Encina.Send`, `Encina.Publish`, `Encina.Stream`), nested or not. The alternative, only spans that can be a root (no `Activity.Current`), saves one small allocation on nested dispatches but leaves nested dispatcher spans without the attribute ADR-054 D4 asks for | Dilemma (recommended, pending the maintainer) | ADR-054 D4 puts the tenant on spans "in every package"; B wins for a deployment where nested dispatches dominate and the allocation shows in a profile |
| C8 | The sampler reads the tenant only from the key `TenantTelemetry.AttributeName`, never a literal; a value that is not a non-blank `string` is ignored | Trivial | The sampler reads the key through the public constant `TenantTelemetry.AttributeName` that #2676 phase 1 creates, whatever its value; the value itself (`encina.tenant_id`) is #2676 Design Choice 2, still a Dilemma there and a dependency here (see Prerequisites); #2676 register row C1 for the blank-value rule |
| C9 | Public names: `Encina.OpenTelemetry.Sampling.TenantSamplingRule` (record `(string TenantId, double Rate)`) and the member `SamplingConfiguration.TenantRules` (`IReadOnlyList<TenantSamplingRule>`, `init`, default empty). They follow the namespace of #183's C8, which is a Dilemma there | Dilemma (recommended, pending the maintainer) | Alternatives are `TenantRate` or a dictionary `IReadOnlyDictionary<string, double>`; a list keeps duplicate detection explicit and the shape of `SamplingRule` |
| C10 | Time and persistence: no `TimeProvider` (the decision is a function of the trace id and the snapshot), no store, no `Task` | Settled | `AGENTS.md` section 3 (time through `TimeProvider` only where time is read). **Verified:** adversarial-reviewer 2026-12-11 |

---

## Implementation Phases

### Phase 1: The Tenant Attribute at Span Creation in Core (pull request TS1)

> **Goal**: The three dispatcher spans start with the tenant attribute when multi-tenancy is on and the tenant is non-blank, and cost nothing otherwise.
> **Blocked by**: #183 phase 1 (the creation-tag overload of `StartActivity` and its per-span tag array) and #2676 phase 1 (`TenantTelemetry`).

<details>
<summary><strong>Tasks</strong></summary>

1. **Modify** `src/Encina/Core/Encina.cs`: per register row C6 (recommended option A) add the optional trailing constructor parameter `MultiTenancyMarker? multiTenancy = null` and an `internal readonly bool _multiTenant` (internal, because `StreamDispatcher` is a separate class); it is read at span start and never changes the flow of a dispatch. Existing `new Encina(` sites keep compiling (count them before the change and list the number in the pull request).
2. **Modify** `src/Encina/Diagnostics/EncinaDiagnostics.cs`: `SendStarted` and `StartStreamActivity` gain the context and the flag (`SendStarted(Type requestType, Type responseType, string requestKind, IRequestContext context, bool multiTenant)`); the private `StartActivity` builds the #183 creation tags unchanged when `TenantTelemetry.ValueFor(context, multiTenant)` is `null`, else a two-element array with the request-name attribute and `TenantTelemetry.AttributeName`; the `Activity.Current` parent must be kept (the #183 phase 1 test pins it). **Modify** `src/Encina/Dispatchers/Encina.RequestDispatcher.cs` (line 58, passes `context` and the flag), `src/Encina/Dispatchers/Encina.NotificationDispatcher.cs` (line 55) and `src/Encina/Core/StreamDispatcher.cs` (line 29).
3. **Edit** `.github/coverage-manifest/Encina.json` (per-file targets for `EncinaDiagnostics.cs` and `Encina.RequestDispatcher.cs`, which have none today, and the unchanged targets of `Encina.cs`, `StreamDispatcher.cs`, `Encina.NotificationDispatcher.cs`) and add `changelog.d/5077-tenant-span-creation-tag.added.md`, both through `mechanical-fixer`. Also `src/Encina/PublicAPI.Unshipped.txt` (the changed public `Encina` constructor line) through `mechanical-fixer`.
4. Tests (new): `tests/Encina.UnitTests/Diagnostics/TenantSpanCreationTagTests.cs`: an `ActivityListener` whose `Sample` callback records `options.Tags` sees `encina.tenant_id` with the tenant for `Send`, `Publish` and `Stream` when the marker is registered; no tenant tag with the marker absent, with a `null`, empty or whitespace tenant, and with the literal tenant `default` present verbatim when the marker is registered; a nested `Send` inherits the outer tenant; the request-name attribute of #183 is still present; the span is still a child of `Activity.Current`; allocation: the tag-building helper called directly, marker off versus marker on, in the same run (1,000 calls measured with `GC.GetAllocatedBytesForCurrentThread`): the tenant path allocates at most one `KeyValuePair` more; with no listener no tag array is built (`StartActivity` returns `null`). New guard test in the edited `tests/Encina.GuardTests/Core/EncinaGuardTests.cs`: the changed public `Encina` constructor with `multiTenancy: null` is valid and yields no tenant tag (a valid-result test, not an exception test). Baseline command for the manifest targets: `dotnet test tests\Encina.UnitTests --collect "XPlat Code Coverage" --results-directory artifacts\coverage\UnitTests`, then `coverage-report.cs` (`AGENTS.md` section 9); the measured per-file figure is written to the manifest, never below 80.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT:
Encina (.NET 10, C# 14, pre-1.0). Issue #5077, plan docs/plans/per-tenant-sampling-implementation-plan-5077.md, phase 1.
Prerequisites merged: #183 phase 1 (request-name creation attribute, per-span tag array) and #2676 phase 1 (Encina.Diagnostics.TenantTelemetry).
A sampler sees only creation-time attributes. The dispatcher knows the tenant (IRequestContext.TenantId) before it starts the span.
"Multi-tenancy is on" is the MultiTenancyMarker in the container; the Encina class has only an IServiceScopeFactory.

TASK:
1. Encina.cs: optional trailing MultiTenancyMarker? multiTenancy = null constructor parameter stored in an internal readonly bool (register row C6 option A,
   unless the maintainer chose another); PublicAPI line through mechanical-fixer.
2. EncinaDiagnostics.SendStarted, StartStreamActivity and the Publish and stream call sites pass the context and the flag; add the tenant
   attribute (TenantTelemetry.AttributeName, value from TenantTelemetry.ValueFor(context, flag)) to the creation tags only when it is non-null,
   inside the existing HasListeners() guard; otherwise keep the #183 one-element array unchanged.
3. TenantSpanCreationTagTests with a real ActivityListener and a real service provider with and without MultiTenancyMarker; coverage manifest and changelog through mechanical-fixer.

KEY RULES:
- No tag when multi-tenancy is off or the tenant is null, empty or whitespace; never an invented fallback; never baggage.
- No allocation without a listener; no extra allocation when there is no tenant. A started span stays a child of Activity.Current.
- The flag never changes what a dispatch does. Edit source only with Edit/Write.

REFERENCE FILES:
- src/Encina/Diagnostics/EncinaDiagnostics.cs, src/Encina/Dispatchers/Encina.RequestDispatcher.cs, src/Encina/Dispatchers/Encina.NotificationDispatcher.cs
- src/Encina/Core/Encina.cs, src/Encina/Core/StreamDispatcher.cs, src/Encina/Abstractions/MultiTenancyMarker.cs
- docs/plans/trace-sampling-implementation-plan-183.md (phase 1), docs/plans/tenant-telemetry-tag-implementation-plan-2676.md (phase 1)
```

</details>

---

### Phase 2: Tenant Rules, Validation and Lookup (pull request TS2)

> **Goal**: A validated, immutable description of the tenant rates and the lookup that applies it.
> **Blocked by**: #183 phase 2 (`SamplingConfiguration`, `SamplingRuleMatcher`, `SamplingConfigurationValidator`).

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.OpenTelemetry/Sampling/TenantSamplingRule.cs`: `public sealed record TenantSamplingRule(string TenantId, double Rate)` with XML docs (`<example>` of the configuration line of the issue).
2. **Modify** `src/Encina.OpenTelemetry/Sampling/SamplingConfiguration.cs`: add `public IReadOnlyList<TenantSamplingRule> TenantRules { get; init; } = [];`. **Modify** `SamplingConfigurationValidator.cs` (register row C4: each check one reason code) and `SamplingRuleMatcher.cs` (the compiled snapshot gains a `Dictionary<string, double>` of tenant rates, ordinal; `bool TryResolveTenant(string tenantId, out double rate)`).
3. **Edit** `src/Encina.OpenTelemetry/PublicAPI/PublicAPI.Unshipped.txt` (the record, its members and `TenantRules`), `.github/coverage-manifest/Encina.OpenTelemetry.json` and add `changelog.d/5077-tenant-sampling-rules.added.md`, through `mechanical-fixer`.
4. Tests (edit the #183 files, one new case group each): `tests/Encina.UnitTests/OpenTelemetry/Sampling/SamplingRuleMatcherTests.cs` (known tenant found, unknown tenant not found, ordinal case-sensitivity), `SamplingConfigurationValidatorTests.cs` (NaN, infinity, negative, above one, blank and oversize tenant id, duplicate tenant, 257 tenant rules, a `null` list), `tests/Encina.GuardTests/OpenTelemetry/Sampling/SamplingConfigurationGuardTests.cs` (the validator entry point rejects a null rules list and a blank tenant id through its reason codes; an empty `TenantRules` list is valid; the records themselves throw nothing, register row C4), `tests/Encina.PropertyTests/OpenTelemetry/Sampling/SamplingRuleMatcherProperties.cs` (the tenant lookup returns exactly the configured rate for a configured id and never one for an id outside the list, whatever the order of the list).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT:
Issue #5077 plan docs/plans/per-tenant-sampling-implementation-plan-5077.md, phase 2. #183 phase 2 is merged.

TASK:
1. Create TenantSamplingRule (immutable record) and add SamplingConfiguration.TenantRules (init, default empty).
2. Extend SamplingConfigurationValidator (rate, tenant id, duplicate, count) and SamplingRuleMatcher (tenant dictionary, ordinal, no allocation per lookup).
3. Extend the unit, guard and property tests; PublicAPI, manifest and changelog through mechanical-fixer.

KEY RULES:
- Exact ordinal match only; at most 256 tenant rules and 128 characters; reject NaN and infinity; no EncinaError is created.
- A nullable parameter that accepts null gets a valid-result guard test, not an exception test.

REFERENCE FILES:
- src/Encina.OpenTelemetry/Sampling/ (created by #183), docs/plans/trace-sampling-implementation-plan-183.md (register rows C2, C7)
```

</details>

---

### Phase 3: The Sampler Reads the Tenant (pull request TS3)

> **Goal**: `EncinaSampler` applies the combination rule to a root span that carries a tenant, deterministically and without a new allocation.
> **Blocked by**: #183 phase 3 (`EncinaSampler`, `SamplingLog`), phase 1 and phase 2 of this plan.

<details>
<summary><strong>Tasks</strong></summary>

1. **Modify** `src/Encina.OpenTelemetry/Sampling/EncinaSampler.cs` (`ShouldSample`): read the tenant from `parameters.Tags` with the array fast path (Design Choice 5) and the key `TenantTelemetry.AttributeName`; resolve the request-side rate as #183 does; apply the combination of Design Choice 1 (recommended: `Math.Min(tenantRate, requestSideRate)` when the tenant has a rule); the decision stays `TraceIdRatio(traceId, rate)` and the existing counter is unchanged (register row C2). Add the `internal` constructor overload `EncinaSampler(SamplingConfiguration, ILogger<EncinaSampler>?, bool? multiTenancyEnabled)` (the public constructor is unchanged and passes `null`, register row C5). **Modify** `src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs` (the `SetSampler(provider => ...)` callback of #183): read `provider.GetService<MultiTenancyMarker>() is not null` inside the callback and pass it to the internal overload, so the result does not depend on registration order. **Modify** `SamplingLog.cs`: 7013 gains the three parameters of register row C3; 7015 reason codes for the tenant checks (no new id). Tests add a `WithEncina` case with the marker registered before and after `WithEncina` (same flag in 7013).
2. **Edit** `.github/coverage-manifest/Encina.OpenTelemetry.json` and add `changelog.d/5077-tenant-sampler.added.md`, through `mechanical-fixer`. `EncinaSampler`'s public surface does not change, so no `PublicAPI.Unshipped.txt` line is added in this pull request.
3. Tests: edit `tests/Encina.UnitTests/OpenTelemetry/Sampling/EncinaSamplerTests.cs` (a tenant rule applies; a tenant without a rule gets the request-side rate; no tenant tag gets the request-side rate; tenant rate above and below the request rule, both orders, under the combination of Design Choice 1; a non-string or blank tag value is ignored; the same trace id gives the same decision across two sampler instances; `Update` with new tenant rules changes the next decision; zero bytes allocated in `ShouldSample` for an array tag list), `tests/Encina.PropertyTests/OpenTelemetry/Sampling/EncinaSamplerProperties.cs` (over 10,000 random trace ids the sampled share of a tenant at rate r is within 3 percentage points of the configured combined rate; rate 0 never and rate 1 always samples), `tests/Encina.UnitTests/OpenTelemetry/Sampling/WithEncinaSamplingTests.cs` (the real SDK builder: `TenantRules` with multi-tenancy off keeps the request and default rates and 7013 reports the count). New `tests/Encina.UnitTests/OpenTelemetry/Sampling/TenantSamplingEndToEndTests.cs`: a service provider built with `ValidateOnBuild` and `ValidateScopes`, `AddEncina`, `AddEncinaTenancy` and `WithEncina` with a tenant at rate 0 and another at rate 1; a real `Send` outside any HTTP span for each tenant yields no exported span for the first and one for the second; with the marker removed both are sampled at the default rate; a `Send` under a parent span follows its parent (the rule never applies to a child, #183 Design Choice 6).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT:
Issue #5077 plan docs/plans/per-tenant-sampling-implementation-plan-5077.md, phase 3. #183 phases 1-3 and phases 1-2 of this plan are merged.

TASK:
1. EncinaSampler.ShouldSample reads encina.tenant_id (TenantTelemetry.AttributeName) from parameters.Tags (array fast path, enumerator fallback),
   looks up the tenant rate and combines it with the request-side rate as Design Choice 1 says (recommended: the lower of the two).
2. SamplingLog 7013 gains the tenant rule count; 7015 gets the new reason codes. No new EventId.
3. Unit, property and end-to-end tests with a real SDK builder and a real Encina with AddEncinaTenancy; manifest and changelog through mechanical-fixer.

KEY RULES:
- Decision is a function of the trace id and the snapshot: no Random, no clock, no per-span log line, no tenant on the counter.
- Zero bytes allocated in ShouldSample for an array tag list. Never replace a sampler the host set when Sampling is null.
- The sampler stays wrapped in ParentBasedSampler: a rule never reaches a span with a parent.

REFERENCE FILES:
- src/Encina.OpenTelemetry/Sampling/EncinaSampler.cs, SamplingLog.cs (created by #183), src/Encina/Diagnostics/EventIdRanges.cs (OpenTelemetry 7000-7099)
- docs/plans/trace-sampling-implementation-plan-183.md (phase 3)
```

</details>

---

### Phase 4: Documentation (pull request TD1)

> **Goal**: The sampling guide explains tenant rates, the combination rule that was chosen and the ASP.NET Core limit, honestly.

<details>
<summary><strong>Tasks</strong></summary>

1. `docs/features/trace-sampling.md` (created by #183 phase 4) through `docs-writer`: a "Per-tenant rates" section (configuration line of the issue, how the tenant reaches the sampler, the chosen combination rule with one worked example, what happens with no tenant and with multi-tenancy off, the root-span limit and the ASP.NET Core server span, the cardinality note linking #906, `EncinaSampler.Update` for live changes).
2. **Create** `tests/Encina.BenchmarkTests/OpenTelemetry/Sampling/TenantSamplingRate.md` (justification file: `# Benchmark Tests - OpenTelemetry TenantSamplingRate`; the sampler runs once per root span and costs one dictionary read and one comparison; zero allocation is asserted by a unit test, and the dispatcher-side tag cost is bounded by the allocation test of phase 1; a span-start benchmark belongs to #183's sampler work).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT:
Issue #5077 plan docs/plans/per-tenant-sampling-implementation-plan-5077.md, phase 4, documentation only. Phases 1-3 merged.

TASK:
1. Add the "Per-tenant rates" section to docs/features/trace-sampling.md (how-to quadrant). Verify every identifier exists in src/.
2. Write the benchmark justification file named in the plan.

KEY RULES:
- Use the encina-docs skill; no emojis; no hand-typed coverage figures; say plainly that a tenant rule cannot reach an ASP.NET Core server span.

REFERENCE FILES:
- docs/features/trace-sampling.md, docs/architecture/adr/054-observability-conventions-and-trace-propagation.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Provision | Use in this feature |
|--------|-----------|---------------------|
| OpenTelemetry Trace SDK, sampling | A sampler receives parent context, trace id, name, kind, creation attributes and links; `ParentBased` consults the root sampler only for a span with no parent | Tenant tag at creation (Design Choice 2); a rule never reaches a child |
| W3C Trace Context | The `sampled` flag of `traceparent`; `tracestate` travels to every service | Why the tenant is not put in `tracestate` (Design Choice 2, option C) |
| ADR-054 D4 | The tenant is an attribute and a metric tag only when multi-tenancy is on; no baggage; cardinality documented | Settled choices 3, C1, C2 |
| ADR-054 D2 and settled point 7 | A `Send` consumer span is a child; zero cost without a listener | Root-only application; allocation rules |
| ADR-062 | Error category contract | No error is created (register row C4) |
| `AGENTS.md` sections 3, 6, 7, 9 | Gates fail closed only for compliance and security; the 12 functions; EventIds; per-flag tests | Design Choice 3, the matrix, register row C3, the test phases |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `EncinaDiagnostics` | `src/Encina/Diagnostics/EncinaDiagnostics.cs` | Starts `Encina.Send` and `Encina.Stream`; gains the creation-time tenant tag |
| `Encina.NotificationDispatcher` | `src/Encina/Dispatchers/Encina.NotificationDispatcher.cs:55` | Starts `Encina.Publish`; gains the creation-time tenant tag |
| `StreamDispatcher` | `src/Encina/Core/StreamDispatcher.cs:29` | Starts the stream span before a scope exists |
| `Encina` (core class) | `src/Encina/Core/Encina.cs:36-51` | Holds the scope factory; caches the multi-tenancy flag |
| `MultiTenancyMarker` | `src/Encina/Abstractions/MultiTenancyMarker.cs` | The signal that multi-tenancy is on |
| `IRequestContext.TenantId` | `src/Encina/Abstractions/IRequestContext.cs:125` | The tenant of the dispatch, read at span creation |
| `AmbientRequestContext.Enter` | `src/Encina/Core/AmbientRequestContext.cs:295` | Makes the context ambient before the span starts |
| `EncinaOpenTelemetryOptions` | `src/Encina.OpenTelemetry/EncinaOpenTelemetryOptions.cs` | Will hold `Sampling` (#183 phase 2) |
| `WithEncina` | `src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs:166` | Applies the sampler (#183 phase 3) |
| `EventIdRanges.OpenTelemetry` | `src/Encina/Diagnostics/EventIdRanges.cs:353` | Range 7000-7099; ids 7013-7015 reused, no new range |
| `TenantTelemetry` (#2676, not on main) | `src/Encina/Diagnostics/TenantTelemetry.cs` after #2676 phase 1 | Key `AttributeName` and `ValueFor` |
| `EncinaSampler`, `SamplingConfiguration` (#183, not on main) | `src/Encina.OpenTelemetry/Sampling/` after #183 phases 2 and 3 | Extended, not replaced |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.OpenTelemetry` | none new; 7013 and 7015 (of #183's 7013-7015, inside `EventIdRanges.OpenTelemetry` 7000-7099) gain a parameter and reason codes | The Observability slot 61050-61099 is not used: the plan adds no log message. If #183 lands different ids, this plan follows them; no id of the 10000+ zone is claimed here |

### Estimated File Count

Every count includes tests, the coverage manifest, PublicAPI and the changelog fragment; each pull request builds and passes alone, in the order TS1, TS2, TS3, TD1 (TS1 and TS2 are independent and may merge in either order).

| PR | Content | New src | Changed src | New tests | Edited tests | Manifest | Other | Files | Lines (est.) |
|----|---------|---------|-------------|-----------|--------------|----------|-------|-------|--------------|
| TS1 | Tenant attribute at span creation | 0 | 5 (`Encina.cs`, `EncinaDiagnostics.cs`, `Encina.RequestDispatcher.cs`, `Encina.NotificationDispatcher.cs`, `StreamDispatcher.cs`) | 1 | 1 (`EncinaGuardTests.cs`) | 1 | 2 (PublicAPI, changelog) | 10 | ~360 |
| TS2 | Tenant rules, validation, lookup | 1 | 3 (`SamplingConfiguration.cs`, `SamplingConfigurationValidator.cs`, `SamplingRuleMatcher.cs`) | 0 | 4 | 1 | 2 (PublicAPI, changelog) | 11 | ~420 |
| TS3 | The sampler reads the tenant | 0 | 3 (`EncinaSampler.cs`, `SamplingLog.cs`, `ServiceCollectionExtensions.cs`) | 1 | 3 | 1 | 1 (changelog) | 9 | ~560 |
| TD1 | Documentation | 0 | 0 | 0 | 0 | 0 | 2 (guide section, benchmark justification) | 2 | ~120 |
| **Total** | | **1** | **11** | **2** | **8** | **3** | **7** | **32** | **~1,440** |

The columns sum to the total (1 + 11 + 2 + 8 + 3 + 7 = 32; 10 + 11 + 9 + 2 = 32). CRAP: `EncinaSampler.ShouldSample` and the validator can exceed complexity 10, so each TS PR runs the local CRAP table (`AGENTS.md` section 9) and keeps those methods near full line coverage or splits them. The pull request of this plan itself is one file. Per-file coverage targets (per flag, one sentence each; none is lowered, `target-ratchet`), to be written to the package manifests; the #183 files take the targets #183 gives them, raised here where a row says so:

| File | Unit | Guard | Contract | Property | Justification |
|------|------|-------|----------|----------|---------------|
| `Encina/Diagnostics/EncinaDiagnostics.cs` (new manifest entry) | measured, at least 80 | 0 | 0 | 0 | The tenant and no-tenant branches run in `TenantSpanCreationTagTests` with a real listener; internal static, no public parameter to guard; the figure is measured with the command of phase 1 and written with its value, never an unmeasured guess |
| `Encina/Dispatchers/Encina.RequestDispatcher.cs` (new manifest entry) | measured, at least 80 | 0 | 0 | 0 | The changed call site runs in every `Send` unit test; internal nested class; the PR reports the measured figure against this target |
| `Encina/Core/Encina.cs` | 98 | 44 | 71 | 0 | Current targets kept (never lowered); the flag read is covered by the with-marker and without-marker unit cases |
| `Encina/Core/StreamDispatcher.cs`, `Encina/Dispatchers/Encina.NotificationDispatcher.cs` | 100 / 90 | 60 / 0 | 76 / 0 | 0 | Current targets kept; the changed lines run in the stream and publish tenant cases |
| `Encina.OpenTelemetry/Sampling/TenantSamplingRule.cs` | 90 | 0 | 0 | 0 | A positional record with no checks (the validator owns them), so unit tests cover it and guard tests have no argument check to reach; no interface to keep |
| `Encina.OpenTelemetry/Sampling/SamplingConfiguration.cs` | 90 | 80 | 0 | 0 | #183 targets kept; `TenantRules` adds no check, so the guard cases are the valid empty list and the validator entry points |
| `Encina.OpenTelemetry/Sampling/SamplingRuleMatcher.cs` | 95 | 0 | 0 | 90 | #183 targets kept; the tenant lookup is pure and the property test covers order independence; internal |
| `Encina.OpenTelemetry/Sampling/SamplingConfigurationValidator.cs` | 95 | 0 | 0 | 0 | Each new reason code is one reachable branch; internal static, no public parameter |
| `Encina.OpenTelemetry/Sampling/EncinaSampler.cs` | 95 | 70 | 0 | 85 | #183 targets kept; every combination branch runs with a real sampler and the property test drives random trace ids |
| `Encina.OpenTelemetry/Sampling/SamplingLog.cs` | 0 | 0 | 0 | 0 | Generated `[LoggerMessage]` code with no parameters of its own; executed through `EncinaSampler.cs` and `WithEncinaSamplingTests` |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
You are implementing issue #5077 - per-tenant trace sampling rates - in three code pull requests (TS1 core, TS2 configuration, TS3 sampler)
and one documentation pull request (TD1). Prerequisites: #183 (EncinaSampler, SamplingConfiguration) and #2676 (TenantTelemetry) are merged.

PROJECT CONTEXT:
- Encina is a .NET 10 / C# 14 library; pre-1.0, no backward compatibility, best solution always; edit source only with the Edit/Write tools;
  PublicAPI, manifests and changelog fragments through mechanical-fixer; docs through docs-writer.
- ADR-054 D4: the tenant is a span attribute and a metric tag only when multi-tenancy is on (the MultiTenancyMarker is in the container); no baggage;
  the decisions counter gets no tenant tag. ADR-054 D2: the sampler is parent-based, so a rule reaches only a root span.
- Sampling is not a gate: a missing tenant never denies anything; it gets the request-side rate (request-name rule, else the default).

IMPLEMENTATION OVERVIEW:
1. TS1: the three dispatcher spans start with encina.tenant_id (TenantTelemetry.AttributeName) next to the #183 request-name attribute when the
   flag (read once from a scope) is on and the tenant is non-blank; no extra allocation otherwise.
2. TS2: TenantSamplingRule, SamplingConfiguration.TenantRules, validation and the matcher lookup (exact, ordinal, 256 rules, 128 characters).
3. TS3: EncinaSampler reads the tag (array fast path) and combines the tenant rate with the request-side rate (the maintainer's answer to Design Choice 1;
   recommended: the lower of the two); 7013 reports the tenant rule count; no new EventId.
4. TD1: the "Per-tenant rates" section of docs/features/trace-sampling.md and the benchmark justification file.

KEY PATTERNS:
- Decision = function of the trace id and the snapshot (no Random). Tests use a real SDK builder, a real listener and a real service provider built with
  ValidateOnBuild and ValidateScopes, never reflection. Zero bytes allocated in ShouldSample for an array tag list.
- Guard tests for every new public constructor and method with parameters; a nullable parameter that accepts null gets a valid-result test.

REFERENCE FILES:
- src/Encina/Diagnostics/EncinaDiagnostics.cs, src/Encina/Core/Encina.cs, src/Encina.OpenTelemetry/Sampling/
- docs/architecture/adr/054-observability-conventions-and-trace-propagation.md
- docs/plans/trace-sampling-implementation-plan-183.md, docs/plans/tenant-telemetry-tag-implementation-plan-2676.md,
  docs/plans/per-tenant-sampling-implementation-plan-5077.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | A decision is a function of the trace id and the rule snapshot; nothing to cache |
| 2 | OpenTelemetry | ✅ Phases 1-3 | This is the sampling work: the creation-time tenant attribute and the tenant rate in the sampler; the counter gets no tenant attribute (register row C2) |
| 3 | Structured Logging | ✅ Phase 3 | Configuration events only: 7013 reports the tenant rule count, 7015 the reason codes; no per-span line, no new EventId (register row C3) |
| 4 | Health Checks | ❌ N/A | A sampling configuration has no dependency to check |
| 5 | Validation | ✅ Phase 2 | Tenant rules validated at startup and at `Update` (register row C4) |
| 6 | Resilience | ❌ N/A | No external call; a per-tenant rate service was rejected (Design Choice 4, option C) |
| 7 | Distributed Locks | ❌ N/A | No shared state; the snapshot swap is a local `Volatile.Write` (#183) |
| 8 | Transactions | ❌ N/A | Sampling is non-transactional |
| 9 | Idempotency | ❌ N/A | The decision is a pure function of the trace id and the snapshot |
| 10 | Multi-Tenancy | ✅ Phases 1-3 | The subject: the tenant read from `IRequestContext.TenantId`, gated by `MultiTenancyMarker`; the ASP.NET Core server-span limit is tracked in follow-up issue #5099 |
| 11 | Module Isolation | ❌ N/A | Sampling operates on the tenant and the request name, not on a module |
| 12 | Audit Trail | ❌ N/A | Infrastructure configuration, not a security-relevant state change |

---

## Prerequisites & Dependencies

### Required Prerequisites

| Prerequisite | Status | Notes |
|-------------|--------|-------|
| #183 trace sampling (`EncinaSampler`, `SamplingConfiguration`, `SamplingRuleMatcher`, the creation-time request-name attribute) | Open; plan merged (PR #4091), code not on `main` | Phases 1 to 3 of this plan build on its phases 1 to 3. Its pending Dilemmas stay dependencies: the failure mode of invalid configuration (its register row C2), the public names and namespace (C8) and whether `Update` exists (Design Choice 7); this plan adapts to the maintainer's answers |
| #2676 tenant telemetry helper (`TenantTelemetry.AttributeName`, `ValueFor`) | Open; plan merged (PR #4183), code not on `main` | Phase 1 needs its T1. Its pending Dilemmas stay dependencies: the key `encina.tenant_id` (Design Choice 2), the emitted value verbatim or hashed (Design Choice 3) and how the flag is learned (Design Choice 1); if the value is hashed, the tenant rules of this plan would have to be keyed by the same value, which turns Design Choice 4 into a Dilemma |
| ADR-054 accepted | On `main` | D2 and D4 |

### Recommended (Not Blocking)

| Dependency | Issue | Notes |
|-----------|-------|-------|
| Observability guide | #906 | Owns the tenant cardinality paragraph that the sampling guide links |
| Request spans and behavior spans | #184 | Same creation-time attribute family |
| Meter rename and wildcard subscription | #2677 | Replaces the explicit `AddMeter("Encina.OpenTelemetry")` line of #183 |
| Tenant rule on the ASP.NET Core server span | #5099 | Needs the tenant before the server span starts, which standard middleware order does not allow |

---

## Next Steps

1. Link this plan from #5077 and ask the maintainer to answer Design Choice 1 and 4 and register rows C6, C7, C9 and C11 when work starts (Design Choices 2 and 3 and rows C2 and C5 are Settled by the issue and ADR-054 D4 and are only listed for veto), and whether to build this before the ASP.NET Core server-span follow-up exists (without it the feature is inert in an HTTP-rooted multi-tenant application); the choices of #183 and #2676 named in "Prerequisites and Dependencies" are asked in their own plans.
2. Implement TS1 and TS2 once their prerequisites are on `main`, then TS3, then TD1. Do not start before #183 phases 1 to 3 and #2676 phase 1 are merged.
3. The follow-up for the ASP.NET Core server span is #5099 (it carries its own plan per `AGENTS.md` section 11). The maintainer's answer to "build TS1 to TS3 before #5099 exists" gates them; #5077 keeps the `needs-decision` label until it is answered.

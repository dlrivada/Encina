# Implementation Plan: Tenant-Aware Trace Sampling for the ASP.NET Core Server Span

> **Issue**: [#5099](https://github.com/dlrivada/Encina/issues/5099)
> **Type**: Feature (observability, multi-tenancy; `Encina.Tenancy`, `Encina.Tenancy.AspNetCore` and `Encina.OpenTelemetry`)
> **Related**: #5077 (per-tenant sampling rates: `TenantSamplingRule`, `SamplingConfiguration.TenantRules`; plan `docs/plans/per-tenant-sampling-implementation-plan-5077.md`, PR #5082 still in review, prerequisite), #183 (trace sampling: `EncinaSampler`; plan `docs/plans/trace-sampling-implementation-plan-183.md`, prerequisite), #2676 (tenant telemetry helper `TenantTelemetry`; plan `docs/plans/tenant-telemetry-tag-implementation-plan-2676.md`, prerequisite for phase 3 only), ADR-054 (D2 child or link rule, D4 tenant tag only when multi-tenancy is on and no baggage), #906 (observability guide)
> **Complexity**: Medium (the code is small; the work is getting a tenant to a sampler that runs before authentication, routing and any middleware, and being honest about how far a client-supplied value can be trusted there)
> **Estimated Scope**: ~330 lines of production code + ~800 lines of tests + one documentation addition, in three code pull requests and one documentation pull request of at most 15 files and 900 lines each

---

## Summary

### What exists today (read on 2026-12-11, main `3a6b170cb`)

- **The three prerequisites are plans only.** A search of `src` finds no `EncinaSampler`, `SamplingConfiguration`, `TenantSamplingRule` or `TenantTelemetry`. #183, #2676 and #5077 are open; the first two have merged plans, the #5077 plan is on branch `origin/docs/plan-5077-tenant-sampling` (PR #5082). This plan is written against those plans, cites them by section and treats every Dilemma still open there as a dependency, not as a fact ("Prerequisites and Dependencies").
- **The server span starts before everything Encina controls.** In an ASP.NET Core application the root of an HTTP trace is `Microsoft.AspNetCore.Hosting.HttpRequestIn` (kind Server). `TenantResolutionMiddleware.InvokeAsync` (`src/Encina.Tenancy.AspNetCore/Middleware/TenantResolutionMiddleware.cs:128-163`) runs inside the pipeline, after that span exists, and its own documentation says to place it after authentication. `ParentBasedSampler` consults the Encina sampler only for a span with no parent (#183 Design Choice 6), so a tenant rule of #5077 can reach this span only through something the sampler can read when the span is created.
- **Measured: what a sampler receives for the server span.** On 2026-12-11 a file-based app (`dotnet run probe.cs`, .NET 10.0.16, ASP.NET Core 10.0.16, Kestrel on loopback) registered an `ActivityListener` on source `Microsoft.AspNetCore` and logged the `Sample` callback for a `GET /t/acme/orders?x=1` request with `Host: acme.example.com` and `X-Tenant-ID: acme`:

  ```text
  SAMPLE name=Microsoft.AspNetCore.Hosting.HttpRequestIn kind=Server tagsNull=True samplingTagsCount=0 current=null
     accessor.HttpContext null? False; host=acme.example.com; path=/t/acme/orders; hdr=acme; peer=127.0.0.1
  ```

  Two facts follow. First, ASP.NET Core passes **no creation-time attributes** for this span, so the issue's wording "tenant attribute at creation" and its alternative 1, "a pre-routing resolver feeding the server span's creation tags", cannot be built: nothing of ours can add tags to a span that hosting starts. Second, `IHttpContextAccessor.HttpContext` **is already set** when the sampler runs (hosting creates the `HttpContext` before it starts the span), with the host, the path, the headers and the remote peer, provided `AddHttpContextAccessor()` was registered. The probe is not durable evidence, so phase 2 turns both facts into a repository test that fails visibly if a later ASP.NET Core version changes them.
- **At that moment there is no principal and no route.** `ClaimTenantResolver` reads `context.User` and `RouteTenantResolver` reads `context.Request.RouteValues` (`src/Encina.Tenancy.AspNetCore/Resolution/Resolvers/`); authentication and routing have not run, so neither source exists when the span is sampled. A tenant carried by a verified claim, the commonest setup, cannot be read there.
- **The two sources that do exist are client-supplied.** `HeaderTenantResolver` (`HeaderTenantResolver.cs:84-137`, off by default, honored only from a trusted peer: `HeaderResolverOptions.TrustedProxies` or `TrustAnyPeer`) and `SubdomainTenantResolver` (`SubdomainTenantResolver.cs:64-118`, off by default, needs `BaseDomain`) are both documented as values the client controls (`IsAuthoritative` is `false` for both). A sampling decision made from them is a decision made from an unverified value; the plan bounds what that can cost (Design Choice 4).
- **The resolver chain is the wrong tool inside a sampler.** `TenantResolverChain` (`src/Encina.Tenancy.AspNetCore/Resolution/TenantResolverChain.cs`) is asynchronous, can run custom resolvers that do I/O, applies the authoritative-claim and mismatch rules and is followed by an `ITenantStore` existence check in the middleware (`TenantResolutionMiddleware.cs:177-185`). `Sampler.ShouldSample` is synchronous and runs on the span-start path of every request; it must not wait on I/O.
- **Encina.AspNetCore needs no change.** `AddEncinaAspNetCore` already calls `services.AddHttpContextAccessor()` (`src/Encina.AspNetCore/ServiceCollectionExtensions.cs:97`); the package has no reference to the tenancy packages, and `Encina.Tenancy.AspNetCore` has none to `Encina.OpenTelemetry` (`Encina.OpenTelemetry` references `Encina.Tenancy` and the OpenTelemetry SDK, not ASP.NET Core). Of the packages the issue ticks, only `Encina.OpenTelemetry` is touched; the tenant sources are in `Encina.Tenancy.AspNetCore`, so that package and `Encina.Tenancy` (the shared abstraction) take the work (Design Choice 5).
- **"Multi-tenancy is on"** is the `MultiTenancyMarker` registered by `AddEncinaTenancy` (`src/Encina.Tenancy/ServiceCollectionExtensions.cs:109`); `AddEncinaTenancyAspNetCore` documents that `AddEncinaTenancy` is called first (`ServiceCollectionExtensions.cs:68-95`).

### What the issue proposes and what this plan changes

The issue asks to "investigate and choose" a way to make the tenant available when the server span is sampled, keeps three alternatives (pre-routing resolver, documented host-side sampler wrapper, no tag and no rule on the HTTP span) and the Dilemmas D1 and D2, and requires ADR-054 D4 (tenant attribute only when multi-tenancy is on, no baggage, no tenant on metrics). The investigation above changes the shape of alternative 1: the resolver cannot feed creation tags, but it can be read by the sampler through the request that hosting already created. The three alternatives stay as written in Design Choice 1; the way the sampler reaches the request is Design Choice 2.

### What this plan delivers

- `Encina.Tenancy`: `ISamplingTenantHint`, a one-method synchronous abstraction (`string? GetTenantHint()`), the only new public type.
- `Encina.Tenancy.AspNetCore`: an internal `HttpSamplingTenantHint` that reads the subdomain and the trusted-peer header through the existing `TenancyAspNetCoreOptions` (no new trust setting), registered by `AddEncinaTenancyAspNetCore` together with `AddHttpContextAccessor()`; the header and subdomain parsing moves into one internal helper that the two resolvers and the hint share; after the real resolution the middleware tags the server span with the verified tenant (register row C1, blocked by #2676).
- `Encina.OpenTelemetry`: `EncinaSampler` takes the optional hint, asks it only for a root server span named `Microsoft.AspNetCore.Hosting.HttpRequestIn` that has no tenant tag and only when tenant rules exist, and hands the value to the tenant lookup of #5077.
- Documentation: a "HTTP server spans" section in `docs/features/trace-sampling.md`, the limits stated plainly (verified-claim tenants are not read, a hint is client-supplied, an inbound `traceparent` wins), a benchmark justification file.
- Affected packages: `Encina.Tenancy`, `Encina.Tenancy.AspNetCore`, `Encina.OpenTelemetry`. Provider category: Observability (OpenTelemetry); no database, cache, transport or lock provider is touched, so the provider matrix does not apply (the issue says the same).
- Not delivered, with the reason: a creation-time tenant attribute on the server span (impossible, above); a tenant read from a claim or a route value before the span (no such data exists then; Design Choice 2 option C is the only way to use the verified tenant); validation of the hint against `ITenantStore` (I/O in a sampler, Design Choice 4); a tenant attribute on the decisions counter (#5077 register row C2).

---

## Design Choices

<details>
<summary><strong>1. Whether and how a tenant rule reaches the ASP.NET Core server span (Dilemmas D1 and D2 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Encina ships a pre-routing hint: `AddEncinaTenancyAspNetCore` registers a hint source the Encina sampler reads for the server span (the issue's alternative 1, D1)** | Works from the existing tenancy configuration alone for a host that identifies its tenant by host name or by a gateway header; the trust settings already exist; hosts without tenant rules pay nothing | A second, cheaper resolution before middleware that can disagree with the real one; a new public interface; a client-chosen value drives a sampling rate (Design Choice 4) |
| **B) Document a host-side sampler wrapper only (alternative 2, D2)** | No Encina code on the HTTP path; the host owns its trust decision and any source, including a custom one | Every host rebuilds the rule lookup and the trust checks, and a mistake is silent (a rule that never matches); #5077 stays inert for HTTP-rooted traces until each host does it |
| **C) No tag on the HTTP span and no tenant rule there (alternative 3)** | The current limit; zero new surface | The main case of a multi-tenant web application never gets a tenant rate, so #5077 is inert for it |

### Chosen Option: **A — Encina ships the hint** (recommended, pending the maintainer)

### Rationale

- A wins for the issue's own scenario (hosts that identify the tenant by host name or header) and keeps B's strength through one seam: a host with another source implements `ISamplingTenantHint` itself and registers it (register row C5), so B is still possible on top of A. B alone wins for a host that wants no Encina code on the HTTP path, or whose tenant source cannot be read synchronously (an API key lookup). C wins for a deployment with one sampling policy for all tenants.
- The cost of A is about 260 lines of production code and a per-request read of one accessor, one header and the host only on a root server span of a host that configured tenant rules (Design Choice 7). Alternative 3 stays what it is today (ADR-054 D2, #183 Design Choice 6) for every host that does not opt in.
- If the maintainer picks B or C, phases 1 and 3 shrink to nothing and phase 2 to the documentation of the wrapper recipe; the Design Choices below that concern the hint then close with it.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. How the sampler gets at the request before the span exists</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The sampler reads `IHttpContextAccessor.HttpContext` while the server span is being sampled (measured to be populated, "What exists today")** | Needs nothing from ASP.NET Core beyond the accessor; synchronous; works for every Kestrel and TestServer request; the decision is a head decision, so child spans and outgoing `traceparent` follow it | Requires `AddHttpContextAccessor()` (the tenancy registration adds it); relies on hosting creating the `HttpContext` before the span, a behavior pinned by a test, not by documentation; sees only client-supplied sources (no principal, no route) |
| **B) Carry the tenant in `tracestate` through a custom `DistributedContextPropagator`** | A downstream sampler could apply the same policy | The tenant id would travel to every downstream service in `tracestate`, the propagation ADR-054 D4 rejects ("no baggage"); the same rejection as #5077 Design Choice 2 option C |
| **C) Late decision: after the middleware resolved and validated the tenant, un-record the server span (clear `Activity.ActivityTraceFlags.Recorded` and set `IsAllDataRequested` to `false`) when the tenant rate says drop** | Uses the verified tenant, claim included, so a client cannot choose its rate; no accessor; the only way to read a claim-based tenant | Can lower a rate, never raise it (a span the root sampler dropped cannot be recovered); the span is recorded until the middleware runs, and spans started before it keep the flag they copied; depends on the SDK honoring a flag change after start, which this plan has not proven and phase 2 tests before relying on it |

### Chosen Option: **A — Read the accessor in the sampler** (recommended, pending the maintainer)

### Rationale

- A wins because it is the only option that makes a real head-sampling decision per tenant with the tenant rule of #5077 unchanged, and it is the cheapest. B is excluded by ADR-054 D4 for a reason that is independent of cost. C wins for a host whose tenant lives in a verified claim and that accepts "lower only": it is the only option that serves that host, so it is a Dilemma and not a settled fact, and it can be added later next to A without changing the tenant rule types.
- The ASP.NET Core behavior A relies on was measured, not read from documentation, and is checked by a test in the same pull request that first depends on it (phase 2, `ServerSpanSamplingInputTests`). If a future ASP.NET Core version passes creation tags, or creates the span before the `HttpContext`, that test fails and this design is revisited; the hint then returns `null` and the rules are inert, never wrong.
- If the maintainer picks C, an ADR-054 addendum is needed, because un-recording a started span changes what a trace looks like to the services it called.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Which tenant sources the hint reads</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The subdomain and the trusted-peer header only, under the same `Enabled`, `BaseDomain`, `HeaderName`, `TrustedProxies` and `TrustAnyPeer` settings as the resolvers** | The only sources that exist before authentication and routing; no new trust setting to misconfigure; the header keeps the trusted-peer rule | A verified-claim or route-based tenant gets no hint |
| **B) Run the whole `TenantResolverChain` (claim, route, custom resolvers included)** | One resolution logic | The chain is asynchronous and may do I/O, the claim and the route do not exist yet, and the mismatch rule needs the claim; it would return `null` for the claim and route anyway |
| **C) A separate hint configuration (own header name, own host pattern)** | Free to differ from the resolvers | A second set of trust settings; a hint that silently differs from the real resolution |

### Chosen Option: **A — Subdomain and trusted-peer header, same settings**

### Rationale

- The claim needs `HttpContext.User` and the route needs `Request.RouteValues`, which do not exist when the span is sampled (`ClaimTenantResolver.cs`, `RouteTenantResolver.cs`; the probe shows only host, path, headers and peer). Custom resolvers are asynchronous by contract (`ITenantResolver.ResolveAsync` returns a `ValueTask`) and can reach a store. That leaves the header and the host, and the existing options already say when each may be honored (`HeaderResolverOptions` remarks: trusted proxies, `TrustAnyPeer` as an explicit opt-out). Reusing them means a host that turned the header on without a trust decision still fails startup (`TenancyAspNetCoreOptionsValidator`), exactly as today.
- The peer check is made on the socket peer, which at sampling time is the address before `UseForwardedHeaders()` runs; this is the address the `TrustedProxies` remarks recommend matching, so the hint is stricter than the middleware when forwarded headers are enabled, never looser.

**Class:** Settled
**Settled by:** `ClaimTenantResolver.cs` (`context.User`) and `RouteTenantResolver.cs` (`Request.RouteValues`) read data that authentication and routing produce after the server span is sampled (measured 2026-12-11, "What exists today"); `HeaderResolverOptions` remarks in `TenancyAspNetCoreOptions.cs` (a client-chosen header needs an explicit trust decision); `ITenantResolver.ResolveAsync` returns a `ValueTask` (the contract allows I/O)

</details>

<details>
<summary><strong>4. How far a client-supplied hint is trusted</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The hint is only a lookup key in the configured tenant rules; it is never written to the span, an unknown or untrusted value gets the request-side rate, and nothing is validated against a store** | No I/O in the sampler; a client can at most choose among the rates the host configured; the span's tenant attribute is set only from the verified tenant (register row C1) | A client that knows a configured tenant name can pick that tenant's rate for its own requests (see the dependency on #5077 Design Choice 1 below) |
| **B) Validate the hint against `ITenantStore` before using it** | A forged tenant is ignored | An I/O or lock call inside a sampler on the span-start path of every request; #5077 Design Choice 4 rejects the same thing for a rate service |
| **C) Use the hint only when the request is authenticated** | No client-chosen value | Authentication has not run; the option cannot be built (Design Choice 3) |

### Chosen Option: **A — Lookup key only, no validation, no span tag**

### Rationale

- B and C cannot be built on the span-start path, so A is the only option left, and its worst case is bounded: a hint selects a rate from the host's own rule list. With #5077's recommended combination (the lower of the tenant rate and the request-side rate, its Design Choice 1) a client can only lower the sampling of its own requests. If the maintainer chooses the override combination there (option A of that choice), a client that knows the name of a tenant sampled at 1.0 could raise its own sampling and cost the host tracing volume; the header is honored only from trusted peers, but a host name is not protected by that rule. That is a named dependency of this plan: it must be asked together with #5077 Design Choice 1, and the documentation says to pair `AllowedHosts` (or the gateway) with subdomain-based rules.
- The hint is not stamped on the span: a sampling hint that differs from the real tenant must not make the finished span claim the wrong tenant (register row C2).

**Class:** Settled
**Settled by:** `HeaderResolverOptions.TrustedProxies` remarks (a client in the list could choose its own tenant) and `ITenantResolver.IsAuthoritative` documentation (a client-supplied value never overrides a verified one) in `src/Encina.Tenancy.AspNetCore/`; ADR-054 D4 (the tenant attribute reflects the tenant, no propagation of an unverified value)

</details>

<details>
<summary><strong>5. Where the types live</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `ISamplingTenantHint` in `Encina.Tenancy`; the internal implementation in `Encina.Tenancy.AspNetCore`; the sampler (`Encina.OpenTelemetry`) resolves the interface** | Both packages already reference `Encina.Tenancy` (`Encina.OpenTelemetry.csproj`, `Encina.Tenancy.AspNetCore.csproj`); the implementation sits next to the options and resolvers it reuses; no new project reference; ASP.NET Core stays out of the OpenTelemetry package | The abstraction is in a package named for tenancy, not for sampling |
| **B) The interface in core `Encina` (`Encina.Diagnostics`, next to `TenantTelemetry`)** | Visible to a non-tenancy host that wants a sampling hint from another source (a region header) | Core grows a type for a feature that is opt-in and tenancy-specific here |
| **C) The implementation in `Encina.OpenTelemetry` or `Encina.AspNetCore`** | One package nearer the issue's ticked boxes | `Encina.OpenTelemetry` would take the ASP.NET Core shared framework (pay-for-what-you-use); `Encina.AspNetCore` has no tenancy reference and would duplicate the trust logic or gain a new project reference |

### Chosen Option: **A — Interface in `Encina.Tenancy`, implementation in `Encina.Tenancy.AspNetCore`** (recommended, pending the maintainer)

### Rationale

- A matches the dependency graph that exists today and adds no reference. B wins for a host that wants the hint for something other than a tenant; C is excluded for `Encina.OpenTelemetry` by `AGENTS.md` section 1 (every feature opt-in, no ASP.NET Core for a host without a web server) and unattractive for `Encina.AspNetCore`.
- This is public surface: one interface in `Encina.Tenancy` and one `PublicAPI.Unshipped.txt` block; the implementation is internal.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. The shape of the hint and its registration</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `string? GetTenantHint()`, synchronous, no parameters, registered as a singleton with `TryAddSingleton` by `AddEncinaTenancyAspNetCore`** | Matches the synchronous `Sampler.ShouldSample` contract; a host replaces it by registering its own `ISamplingTenantHint`; one registration also covers the `AddHttpContextAccessor()` it needs | The implementation reads ambient state (the accessor) instead of taking the context as a parameter |
| **B) `ValueTask<string?> GetTenantHintAsync(CancellationToken)`** | Same shape as `ITenantResolver` | A sampler cannot await; the token has nothing to cancel |
| **C) `string? GetTenantHint(in SamplingParameters)`** | The hint can see the span name and kind | The abstraction in `Encina.Tenancy` would take the OpenTelemetry SDK type, a reference it does not have |

### Chosen Option: **A — Synchronous parameterless hint**

### Rationale

- `Sampler.ShouldSample` is synchronous and runs on the span-start path, so a hint that awaits cannot be used; the `AGENTS.md` section 3 rule that database calls are asynchronous does not apply because this path makes no database call (Design Choice 4 option B is rejected for that reason). The ambient read mirrors how hosting itself exposes the request at that point.

**Class:** Trivial
**Settled by:** the OpenTelemetry SDK `Sampler.ShouldSample(in SamplingParameters)` contract (synchronous, per span start) used by #183 Design Choice 6 and `AGENTS.md` section 3 (asynchrony applies to database calls); `HttpRegionContextProvider` (`src/Encina.AspNetCore/HttpRegionContextProvider.cs:67-80`) is the existing precedent for a synchronous provider that reads `IHttpContextAccessor`

</details>

<details>
<summary><strong>7. When the sampler asks the hint, and what it costs</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Only for a span of kind Server named `Microsoft.AspNetCore.Hosting.HttpRequestIn`, with no tenant tag among the creation tags, and only when the sampler has at least one tenant rule** | A host with no tenant rules, and every non-HTTP span, never touches the accessor; an Encina span that already carries the tenant tag keeps using it | A literal span name to keep in step with ASP.NET Core |
| **B) For every root span** | No span-name literal | An accessor read on every root span, including worker spans where a stale `HttpContext` could in theory leak into an unrelated trace |
| **C) Cache the hint per connection** | Fewer reads | A connection serves many tenants through a gateway; stale hints |

### Chosen Option: **A — Server root spans of `HttpRequestIn`, only with tenant rules**

### Rationale

- A keeps the cost at zero for every host that does not opt in (ADR-054 settled point 7) and confines the ambient read to the one span whose request is known to be current. The cost for an opted-in host is one accessor read, up to one header read and one host parse, and at most one string allocation for the tenant substring (the hint slices a `ReadOnlySpan<char>` instead of `Split`); phase 2 pins the bound with an allocation test and the benchmark justification states it.

**Class:** Trivial
**Settled by:** ADR-054 settled point 7 (instrumentation costs nothing it does not need) and #5077 Design Choice 5 (the sampler adds no avoidable allocation on the span-start path)

</details>

### Register of defaults and semantics

| Id | Choice | Class | Basis |
|----|--------|-------|-------|
| C1 | After the middleware resolved and validated the tenant, it tags `Activity.Current` (the server span) with the verified tenant through `TenantTelemetry.SetTenantTag` (key `encina.tenant_id`), only when multi-tenancy is on and the tenant is non-blank. The sampling hint is never stamped. This is the "tenant attribute" row of the issue's span table, set after the span starts because it cannot be set at creation | Trivial | ADR-054 D4 (tenant as span attribute when multi-tenancy is on); #2676 plan Design Choice 2 (one key) and its `SetTenantTag` helper. Blocked by #2676 phase 1, so it is its own pull request (phase 3) |
| C2 | The hint and the verified tenant can differ (a forged header from a trusted peer is impossible by construction, a host name can be forged). The head decision stays as made; the finished span carries the verified tenant (C1). No correction, no log line | Settled | The OpenTelemetry head-sampling model (the decision is final at span start); `AGENTS.md` section 7 and #183 register row C4 (no per-span log line on the hot path) |
| C3 | With multi-tenancy off, or with `AddEncinaTenancyAspNetCore` not called, no `ISamplingTenantHint` is registered, the sampler receives `null` and tenant rules are inert. The hint is registered only by the tenancy ASP.NET Core package, which documents that `AddEncinaTenancy` is called first | Trivial | ADR-054 D4; #5077 register row C5 (a rule with multi-tenancy off is accepted and inert, a Dilemma there) |
| C4 | A hint is non-blank and at most 128 characters, otherwise `null`; no exception for any input (null-safe reads only, no parsing that can throw) | Trivial | The tenant id bound of #5077 Design Choice 4 (128 characters, pending there; this row follows whatever it settles) |
| C5 | Public names: the interface `Encina.Tenancy.ISamplingTenantHint` (member `GetTenantHint`); the implementation `Encina.Tenancy.AspNetCore.HttpSamplingTenantHint` is `internal sealed`. A host with another source registers its own `ISamplingTenantHint` after the tenancy registration (the last registration wins) | Dilemma (recommended, pending the maintainer) | Public surface; alternatives are `ITenantSamplingHint`, a delegate-based `AddSamplingTenantHint(Func<HttpContext, string?>)` extension, or a public implementation class |
| C6 | `AddEncinaTenancyAspNetCore` calls `services.AddHttpContextAccessor()` and `TryAddSingleton<ISamplingTenantHint, HttpSamplingTenantHint>()`; a DI test builds the provider with `ValidateOnBuild` and `ValidateScopes` and resolves the hint. The hint is a singleton that reads the ambient accessor per call | Settled | `AGENTS.md` section 3, registration completeness (an `AddEncina*` method registers every dependency it resolves, proven by a DI test); precedent `src/Encina.AspNetCore/ServiceCollectionExtensions.cs:97` |
| C7 | `EncinaSampler` takes the hint as an optional trailing constructor parameter (`ISamplingTenantHint? tenantHint = null`); `WithEncina` resolves it with `provider.GetService<ISamplingTenantHint>()` inside the `SetSampler(provider => ...)` factory of #183 phase 3. Event 7013 (configured) gains one boolean, whether a hint source is present, so an operator can see why a rule is inert. No new EventId and no new range: the slot 61050-61099 considered for this feature is not used, and 7013-7015 stay inside `EventIdRanges.OpenTelemetry` 7000-7099 | Settled | #183 plan register row C4 and #5077 register row C3 (same events, no new id); `AGENTS.md` section 7 (EventIds inside the registered range). The ids and parameter shape follow #183, which is still open |
| C8 | No new metric and no new attribute on the `encina.sampling.decisions` counter; no time and no store, so no `TimeProvider` | Settled | #183 register row C5 and #5077 register row C2 (the counter gets no tenant attribute, the alternative is a Dilemma there); `AGENTS.md` section 3 (time through `TimeProvider` only where time is read) |
| C9 | An inbound `traceparent` (a remote parent) makes the server span a child, so no tenant rule applies to it: `ParentBasedSampler` follows the remote flag. Documented, not changed | Settled | #183 Design Choice 6 (parent-based wrapper) and ADR-054 D2 |

---

## Implementation Phases

### Phase 1: The Hint Abstraction and the HTTP Hint Source (pull request H1)

> **Goal**: `AddEncinaTenancyAspNetCore` registers a synchronous `ISamplingTenantHint` that reads the subdomain and the trusted-peer header of the current request without I/O, and the resolvers and the hint share one parsing helper.
> **Blocked by**: nothing (this pull request depends on none of #183, #2676 and #5077 and can merge first).

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.Tenancy/Sampling/ISamplingTenantHint.cs`: `public interface ISamplingTenantHint { string? GetTenantHint(); }`, namespace `Encina.Tenancy`, XML docs with the contract (synchronous, no I/O, never throws, a client-supplied value, never a verified tenant, `null` when there is no hint) and an `<example>` of a host-side implementation (a gateway-specific header).
2. **Create** `src/Encina.Tenancy.AspNetCore/Resolution/TenantSourceReader.cs`: `internal static class TenantSourceReader` with `static string? ReadHeader(HttpContext context, HeaderResolverOptions options)` (enabled, header present, trusted peer through the existing `IsTrustedPeer` logic moved here, non-blank) and `static string? ReadSubdomain(HttpContext context, SubdomainResolverOptions options)` (the logic of `SubdomainTenantResolver.cs:64-118` rewritten over `ReadOnlySpan<char>` so it allocates only the returned tenant string). **Modify** `HeaderTenantResolver.cs` (`ResolveAsync`, `IsTrustedPeer` removed, one call) and `SubdomainTenantResolver.cs` (one call) to use it; their observable behavior does not change, which the existing tests pin (`tests/Encina.UnitTests/Tenancy/AspNetCore/Resolvers/`). The header resolver still logs `HeaderIgnoredUntrustedPeer` at Debug; the helper takes an optional logger delegate so the hint stays silent (no per-request log, register row C2).
3. **Create** `src/Encina.Tenancy.AspNetCore/Sampling/HttpSamplingTenantHint.cs`: `internal sealed class HttpSamplingTenantHint : ISamplingTenantHint`, constructor `(IHttpContextAccessor accessor, IOptions<TenancyAspNetCoreOptions> options)` with null checks; `GetTenantHint()` returns `null` without an `HttpContext`, else the first non-blank value among the header (priority from `HeaderResolver.Priority`) and the subdomain (`SubdomainResolver.Priority`) in priority order, bounded to 128 characters (register row C4). Every branch is its own small method (CRAP, `AGENTS.md` section 9).
4. **Modify** `src/Encina.Tenancy.AspNetCore/ServiceCollectionExtensions.cs` (`AddEncinaTenancyAspNetCore`, `:68-95`): `services.AddHttpContextAccessor()` and `services.TryAddSingleton<ISamplingTenantHint, HttpSamplingTenantHint>()`.
5. **Edit** `src/Encina.Tenancy/PublicAPI.Unshipped.txt` (the interface and its member), `.github/coverage-manifest/Encina.Tenancy.json` and `.github/coverage-manifest/Encina.Tenancy.AspNetCore.json` (the per-file targets below), and add `changelog.d/5099-http-sampling-tenant-hint.added.md`, all through `mechanical-fixer`.
6. Tests (new): `tests/Encina.UnitTests/Tenancy/AspNetCore/HttpSamplingTenantHintTests.cs` (header from a trusted proxy, header from an untrusted peer ignored, `TrustAnyPeer`, header resolver disabled, subdomain with base domain, excluded subdomain, nested subdomain returns the first label, host outside the base domain, priority order between header and subdomain, blank and over-128 values, no `HttpContext`, claim and route data never read; allocation: the no-header, no-base-domain path allocates zero bytes and the subdomain path only the tenant string, measured with `GC.GetAllocatedBytesForCurrentThread`), `tests/Encina.GuardTests/Tenancy/AspNetCore/HttpSamplingTenantHintGuardTests.cs` (null accessor, null options), `tests/Encina.ContractTests/Tenancy/SamplingTenantHintContractTests.cs` (the real hint and a host-style implementation both return `null` when there is no request and never throw for an empty request), and an edit of `tests/Encina.UnitTests/Tenancy/AspNetCore/ServiceCollectionExtensionsTests.cs` (a provider built with `ValidateOnBuild` and `ValidateScopes` resolves `ISamplingTenantHint`; a host registration made after wins; the accessor is registered).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT:
Encina (.NET 10, C# 14, pre-1.0). Issue #5099, plan docs/plans/aspnetcore-tenant-sampling-implementation-plan-5099.md, phase 1.
ASP.NET Core starts the server span Microsoft.AspNetCore.Hosting.HttpRequestIn before authentication, routing and any middleware, and passes no
creation attributes; IHttpContextAccessor.HttpContext is already set at that moment (host, path, headers, remote peer). A sampler therefore needs a
synchronous tenant hint read from that request. The hint is client supplied and is used only as a lookup key.

TASK:
1. Create Encina.Tenancy.ISamplingTenantHint (string? GetTenantHint()) with XML docs and an example.
2. Create internal TenantSourceReader (ReadHeader, ReadSubdomain over ReadOnlySpan<char>) from the logic of HeaderTenantResolver and SubdomainTenantResolver and make
   both resolvers call it; their behavior must not change (run the existing resolver tests).
3. Create internal sealed HttpSamplingTenantHint(IHttpContextAccessor, IOptions<TenancyAspNetCoreOptions>): null without an HttpContext, else the first
   non-blank header or subdomain value in resolver priority order, at most 128 characters; claim and route are never read.
4. AddEncinaTenancyAspNetCore: AddHttpContextAccessor() and TryAddSingleton<ISamplingTenantHint, HttpSamplingTenantHint>().
5. Unit, guard, contract and DI tests; PublicAPI, coverage manifests and the changelog fragment through mechanical-fixer.

KEY RULES:
- Synchronous, no I/O, never throws, no log line per request, no span tag, no store lookup. Reuse the existing trust settings; add none.
- The hint is never a verified tenant. Tests use a real DefaultHttpContext and a real IHttpContextAccessor, never reflection.
- A nullable parameter that accepts null gets a valid-result test, not an exception test. Edit source only with Edit/Write; no Obsolete, no compatibility layer.

REFERENCE FILES:
- src/Encina.Tenancy.AspNetCore/Resolution/Resolvers/HeaderTenantResolver.cs, SubdomainTenantResolver.cs, ClaimTenantResolver.cs, RouteTenantResolver.cs
- src/Encina.Tenancy.AspNetCore/Configuration/TenancyAspNetCoreOptions.cs, ServiceCollectionExtensions.cs
- src/Encina.AspNetCore/HttpRegionContextProvider.cs (synchronous provider over IHttpContextAccessor), src/Encina.AspNetCore/ServiceCollectionExtensions.cs:97
```

</details>

---

### Phase 2: The Sampler Asks the Hint (pull request H2)

> **Goal**: `EncinaSampler` applies a tenant rule to a root `HttpRequestIn` span, only for hosts that configured tenant rules, and a test pins the ASP.NET Core behavior the design relies on.
> **Blocked by**: #183 phase 3 (`EncinaSampler`, `SamplingLog`, the `SetSampler` factory in `WithEncina`), #5077 phases 2 and 3 (`TenantRules`, the tenant lookup and the combination rule) and phase 1 of this plan.

<details>
<summary><strong>Tasks</strong></summary>

1. **Modify** `src/Encina.OpenTelemetry/Sampling/EncinaSampler.cs`: optional trailing constructor parameter `ISamplingTenantHint? tenantHint = null` (register row C7); in `ShouldSample`, the tenant comes from the creation tag `TenantTelemetry.AttributeName` as #5077 does and, when absent, from `tenantHint.GetTenantHint()` only when `parameters.Kind == ActivityKind.Server`, `parameters.Name` equals the constant `Microsoft.AspNetCore.Hosting.HttpRequestIn` and the compiled snapshot has at least one tenant rule (Design Choice 7); the value then goes to the same lookup and combination rule as a tag-borne tenant; a `null` or unknown hint gives the request-side rate. **Modify** `src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs` (`WithEncina`, the `SetSampler(provider => ...)` factory of #183): pass `provider.GetService<ISamplingTenantHint>()`. **Modify** `SamplingLog.cs`: event 7013 gains the boolean for a present hint source (no new id).
2. **Edit** `src/Encina.OpenTelemetry/PublicAPI/PublicAPI.Unshipped.txt` (the #183 constructor line gains the parameter), `.github/coverage-manifest/Encina.OpenTelemetry.json` and add `changelog.d/5099-server-span-tenant-sampling.added.md`, through `mechanical-fixer`.
3. Tests: edit `tests/Encina.UnitTests/OpenTelemetry/Sampling/EncinaSamplerTests.cs` (a counting fake hint: asked for a root server `HttpRequestIn` span with a tenant rule and no tag; never asked for a non-server span, for another span name, when a tenant tag exists, or when there are no tenant rules; a hint of a configured tenant gets that tenant's rate under the combination rule; an unknown or `null` hint gets the request-side rate; the same trace id and hint give the same decision across two sampler instances; zero extra bytes in `ShouldSample` beyond the hint call) and `WithEncinaSamplingTests.cs` (the real SDK builder resolves a registered hint; none registered means `null` and 7013 reports no hint source). New `tests/Encina.UnitTests/Tenancy/AspNetCore/ServerSpanSamplingInputTests.cs`: a real TestServer host with `AddHttpContextAccessor()` and an `ActivityListener` on source `Microsoft.AspNetCore` asserts, inside the `Sample` callback, that the span is `Microsoft.AspNetCore.Hosting.HttpRequestIn`, kind Server, with no creation tags and an accessor `HttpContext` that already holds the host, the header and the peer; if TestServer does not reproduce the probe, the same test runs on Kestrel with a loopback port. New `tests/Encina.IntegrationTests/Tenancy/AspNetCore/ServerSpanTenantSamplingIntegrationTests.cs` (`[Trait("Category", "Integration")]`, real host, no Docker, the real OpenTelemetry SDK with an in-memory exporter, `AddSource("Microsoft.AspNetCore")`, `AddEncinaTenancy`, `AddEncinaTenancyAspNetCore` with the subdomain resolver, and `WithEncina` with a tenant at rate 0 and another at rate 1): a request to the first tenant's host exports no server span and one to the second exports one; a header from an untrusted peer does not change the rate; an inbound `traceparent` with the sampled flag follows its parent whatever the tenant; multi-tenancy removed gives the default rate. Add a project reference in the integration test project only if `Encina.Tenancy.AspNetCore` or `Encina.OpenTelemetry` is missing there (check first).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT:
Issue #5099 plan docs/plans/aspnetcore-tenant-sampling-implementation-plan-5099.md, phase 2. Phase 1 (ISamplingTenantHint, HttpSamplingTenantHint),
#183 phase 3 (EncinaSampler, WithEncina SetSampler factory) and #5077 phases 2-3 (TenantRules, tenant lookup, combination rule) are merged.
The server span is sampled before the tenant is known; the hint is read from the request that hosting already created.

TASK:
1. EncinaSampler: optional ISamplingTenantHint? ctor parameter. When there is no tenant tag, the span is kind Server named
   Microsoft.AspNetCore.Hosting.HttpRequestIn and the snapshot has tenant rules, ask the hint and feed its value to the #5077 tenant lookup.
2. WithEncina: pass provider.GetService<ISamplingTenantHint>() into the sampler; event 7013 reports whether a hint source is present. No new EventId.
3. ServerSpanSamplingInputTests pins the ASP.NET Core behavior (no creation tags, accessor populated); the integration test runs a real host with the real SDK.
4. PublicAPI, manifest and changelog through mechanical-fixer.

KEY RULES:
- A decision is a function of the trace id, the snapshot and the hint: no Random, no clock, no per-span log line, no tenant on the counter, no tenant tag from the hint.
- The sampler stays wrapped in ParentBasedSampler: a rule never reaches a span with a parent. The hint is never asked when there are no tenant rules.
- Never replace a sampler the host set when Sampling is null. Tests use real services, never reflection.

REFERENCE FILES:
- src/Encina.OpenTelemetry/Sampling/EncinaSampler.cs, SamplingLog.cs (created by #183, extended by #5077), src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs:166
- docs/plans/trace-sampling-implementation-plan-183.md (phase 3), docs/plans/per-tenant-sampling-implementation-plan-5077.md (phase 3)
- tests/Encina.UnitTests/Tenancy/AspNetCore/TenantHeaderWithEncinaContextPipelineTests.cs (TestServer usage)
```

</details>

---

### Phase 3: The Server Span Carries the Verified Tenant (pull request H3)

> **Goal**: After the real resolution, the server span of a multi-tenant host carries the verified tenant attribute, so an operator can compare it with the rate that was applied.
> **Blocked by**: #2676 phase 1 (`TenantTelemetry.SetTenantTag`).

<details>
<summary><strong>Tasks</strong></summary>

1. **Modify** `src/Encina.Tenancy.AspNetCore/Middleware/TenantResolutionMiddleware.cs` (`InvokeAsync` after `ValidateTenantAsync`, and `WriteTenant` at `:190-199`): call `Activity.Current.SetTenantTag(...)` with the validated tenant, only when it is non-blank (register row C1). The middleware is part of the tenancy package, so multi-tenancy is on by construction; no marker read is needed. The call never changes the flow, including for a connection request, and `Activity.Current` is the server span because nothing between hosting and this middleware starts another.
2. **Edit** `.github/coverage-manifest/Encina.Tenancy.AspNetCore.json` and add `changelog.d/5099-server-span-tenant-tag.added.md`, through `mechanical-fixer`.
3. Tests: edit `tests/Encina.UnitTests/Tenancy/AspNetCore/TenantResolutionMiddlewareTests.cs` (the current activity gets `encina.tenant_id` with the validated tenant; no tag for an unknown, blank or missing tenant; the tag is not added when the request is rejected with 400 or 403; no `Activity.Current` means no failure).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT:
Issue #5099 plan docs/plans/aspnetcore-tenant-sampling-implementation-plan-5099.md, phase 3. #2676 phase 1 (Encina.Diagnostics.TenantTelemetry) is merged.

TASK:
1. In TenantResolutionMiddleware, after the tenant is resolved and validated, tag Activity.Current with TenantTelemetry.SetTenantTag for a non-blank validated tenant.
2. Extend TenantResolutionMiddlewareTests; manifest and changelog through mechanical-fixer.

KEY RULES:
- The tag value is the verified tenant, never the sampling hint. No tag for an unknown tenant or a rejected request. No baggage. Never change the pipeline flow.

REFERENCE FILES:
- src/Encina.Tenancy.AspNetCore/Middleware/TenantResolutionMiddleware.cs, src/Encina/Diagnostics/TenantTelemetry.cs (after #2676)
- docs/plans/tenant-telemetry-tag-implementation-plan-2676.md (phase 1)
```

</details>

---

### Phase 4: Documentation (pull request D1)

> **Goal**: The sampling guide explains how a tenant rate reaches an HTTP request, what the hint can and cannot read, and the trust limits, honestly.
> **Blocked by**: phases 1 and 2 merged, and the guide created by #183 phase 4.

<details>
<summary><strong>Tasks</strong></summary>

1. `docs/features/trace-sampling.md` (created by #183 phase 4, extended by #5077 phase 4) through `docs-writer`: an "HTTP server spans" section (why the server span is sampled before the tenant is known; the sources the hint reads and the settings that enable them; a worked configuration with `SubdomainResolver.BaseDomain` and one tenant rule; the trust limits: a host name and a header are client supplied, pair subdomain rules with `AllowedHosts` or a gateway, header only from trusted proxies; the claim-based tenant is not read; an inbound `traceparent` wins; how to register a custom `ISamplingTenantHint`; the interaction with the combination rule chosen in #5077). `docs/features/multi-tenancy.md` gains a link to it.
2. **Create** `tests/Encina.BenchmarkTests/OpenTelemetry/Sampling/ServerSpanTenantHint.md` (justification file: `# Benchmark Tests - OpenTelemetry ServerSpanTenantHint`; one accessor read, one header read and one host parse per root server span of an opted-in host, at most one string allocated, asserted by the unit test of phase 1; the dispatcher-side cost is #183's).
3. Load tests: no new file; the hint holds no state and takes no lock, so the concurrency justification is one sentence in the same file.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT:
Issue #5099 plan docs/plans/aspnetcore-tenant-sampling-implementation-plan-5099.md, phase 4, documentation only. Phases 1-2 are merged.

TASK:
1. Add the "HTTP server spans" section to docs/features/trace-sampling.md (how-to quadrant) and a link in docs/features/multi-tenancy.md. Verify every identifier exists in src/.
2. Write the benchmark justification file named in the plan.

KEY RULES:
- Use the encina-docs skill; no emojis; no hand-typed coverage figures; say plainly that a verified-claim tenant is not read, that the hint is client supplied
  and that an inbound traceparent wins.

REFERENCE FILES:
- docs/features/trace-sampling.md, docs/features/multi-tenancy.md, docs/architecture/adr/054-observability-conventions-and-trace-propagation.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Provision | Use in this feature |
|--------|-----------|---------------------|
| OpenTelemetry Trace SDK, sampling | A sampler receives the parent context, trace id, name, kind, creation attributes and links and is called synchronously when the span starts; the decision is a head decision | Design Choices 2 and 6; register row C2 |
| .NET `ActivityListener.Sample` / `ActivityCreationOptions` | The listener sees the name, kind, parent, tags and the ambient execution context at creation | The measured probe: no tags for the hosting span, accessor populated |
| W3C Trace Context | `traceparent` carries the sampled flag, `tracestate` travels to every service | A remote parent wins (register row C9); why the tenant is not put in `tracestate` (Design Choice 2, option B) |
| ADR-054 D2, D4 and settled point 7 | A `Send` consumer span is a child; the tenant is an attribute and metric tag only when multi-tenancy is on, no baggage; instrumentation costs nothing without need | Design Choices 2, 4, 7; register rows C1, C3 |
| `AGENTS.md` sections 3, 6, 7, 9 | Registration completeness; the 12 functions; EventIds in a registered range; per-flag tests and CRAP | Register rows C6 to C8, the matrix, the test phases |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `TenantResolutionMiddleware` | `src/Encina.Tenancy.AspNetCore/Middleware/TenantResolutionMiddleware.cs:128-163` | Resolves the tenant after authentication and routing; writes it to the request context; gains the verified tenant tag on the server span (phase 3) |
| `ITenantResolver`, `TenantResolverChain` | `src/Encina.Tenancy.AspNetCore/Resolution/ITenantResolver.cs`, `src/Encina.Tenancy.AspNetCore/Resolution/TenantResolverChain.cs` | Async chain with an authoritative claim and a mismatch rule; not reused by the hint (a sampler is synchronous) |
| `HeaderTenantResolver` | `src/Encina.Tenancy.AspNetCore/Resolution/Resolvers/HeaderTenantResolver.cs:84-137` | Header read with the trusted-peer check; its logic moves into the shared helper |
| `SubdomainTenantResolver` | `src/Encina.Tenancy.AspNetCore/Resolution/Resolvers/SubdomainTenantResolver.cs:64-118` | Subdomain parse; its logic moves into the shared helper |
| `ClaimTenantResolver`, `RouteTenantResolver` | `src/Encina.Tenancy.AspNetCore/Resolution/Resolvers/` | Read `HttpContext.User` and `Request.RouteValues`, which do not exist when the server span is sampled; excluded from the hint |
| `TenancyAspNetCoreOptions`, `HeaderResolverOptions`, `SubdomainResolverOptions` | `src/Encina.Tenancy.AspNetCore/Configuration/TenancyAspNetCoreOptions.cs` | Enabled flags, header name, trusted proxies, base domain; the hint reuses them with no new trust setting |
| `AddEncinaTenancyAspNetCore` | `src/Encina.Tenancy.AspNetCore/ServiceCollectionExtensions.cs:68-95` | Registers resolvers and options; gains the hint registration and `AddHttpContextAccessor()` |
| `AddEncinaAspNetCore` | `src/Encina.AspNetCore/ServiceCollectionExtensions.cs:97` | Already calls `AddHttpContextAccessor()`; no change in `Encina.AspNetCore` |
| `HttpRegionContextProvider` | `src/Encina.AspNetCore/HttpRegionContextProvider.cs:67-80` | Precedent for a synchronous provider over `IHttpContextAccessor` |
| `MultiTenancyMarker` | `src/Encina/Abstractions/MultiTenancyMarker.cs` | The signal that multi-tenancy is on; registered by `AddEncinaTenancy` at `src/Encina.Tenancy/ServiceCollectionExtensions.cs:109` |
| `WithEncina` | `src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs:166` | Where #183 phase 3 calls `SetSampler(provider => ...)`; the provider resolves the hint |
| `EventIdRanges.OpenTelemetry`, `EventIdRanges.TenancyAspNetCore` | `src/Encina/Diagnostics/EventIdRanges.cs` | 7000-7099 and 11750-11799; no new id is claimed |
| `EncinaSampler`, `SamplingConfiguration` (#183, not on main) | `src/Encina.OpenTelemetry/Sampling/` after #183 phases 2 and 3 | Extended with the hint call; not replaced |
| `TenantSamplingRule`, `SamplingConfiguration.TenantRules` (#5077, not on main) | `src/Encina.OpenTelemetry/Sampling/` after #5077 phase 2 | The rules the hint is matched against |
| `TenantTelemetry` (#2676, not on main) | `src/Encina/Diagnostics/TenantTelemetry.cs` after #2676 phase 1 | The key `AttributeName` and `SetTenantTag` used in phase 3 |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.OpenTelemetry` | none new; event 7013 (inside `EventIdRanges.OpenTelemetry` 7000-7099, created by #183) gains one boolean parameter | The Observability slot 61050-61099 is not used: this plan adds no log message. If #183 lands different ids, this plan follows them |
| `Encina.Tenancy.AspNetCore` | none; the hint and the helper log nothing | `EventIdRanges.TenancyAspNetCore` 11750-11799 is untouched |

### Estimated File Count

Every count includes tests, the coverage manifests, PublicAPI and the changelog fragment; each pull request builds and passes alone, in the order H1, H2, H3, D1 (H1 is independent and may merge first; H3 is independent of H2).

| PR | Content | New src | Changed src | New tests | Edited tests | Manifest | Other | Files | Lines (est.) |
|----|---------|---------|-------------|-----------|--------------|----------|-------|-------|--------------|
| H1 | Hint abstraction and HTTP hint source | 3 (`ISamplingTenantHint.cs`, `TenantSourceReader.cs`, `HttpSamplingTenantHint.cs`) | 3 (`HeaderTenantResolver.cs`, `SubdomainTenantResolver.cs`, `ServiceCollectionExtensions.cs`) | 3 | 1 | 2 | 2 (PublicAPI, changelog) | 14 | ~700 |
| H2 | The sampler asks the hint | 0 | 3 (`EncinaSampler.cs`, `ServiceCollectionExtensions.cs`, `SamplingLog.cs`) | 2 | 2 | 1 | 2 (PublicAPI, changelog) | 10 | ~560 |
| H3 | Verified tenant tag on the server span | 0 | 1 (`TenantResolutionMiddleware.cs`) | 0 | 1 | 1 | 1 (changelog) | 4 | ~110 |
| D1 | Documentation | 0 | 0 | 0 | 0 | 0 | 3 (guide section, multi-tenancy link, benchmark justification) | 3 | ~140 |
| **Total** | | **3** | **7** | **5** | **4** | **4** | **8** | **31** | **~1,510** |

The columns sum to the total (3 + 7 + 5 + 4 + 4 + 8 = 31; 14 + 10 + 4 + 3 = 31). CRAP: `HttpSamplingTenantHint.GetTenantHint`, `TenantSourceReader.ReadSubdomain` and `EncinaSampler.ShouldSample` can exceed complexity 10, so each PR runs the local CRAP table (`AGENTS.md` section 9) and splits those methods or keeps them near full line coverage. The pull request of this plan itself is one file. Per-file coverage targets (per flag, one sentence each; none is lowered, `target-ratchet`), to be written to the package manifests; files that already have a target keep it:

| File | Unit | Guard | Contract | Property | Justification |
|------|------|-------|----------|----------|---------------|
| `Encina.Tenancy/Sampling/ISamplingTenantHint.cs` | 0 | 0 | 0 | 0 | An interface with no executable code; its contract is exercised through the implementation files |
| `Encina.Tenancy.AspNetCore/Sampling/HttpSamplingTenantHint.cs` | 95 | 80 | 80 | 0 | Every source, trust, bound and null branch runs in `HttpSamplingTenantHintTests`; guard tests cover the two constructor checks; the contract test runs the real hint |
| `Encina.Tenancy.AspNetCore/Resolution/TenantSourceReader.cs` | 95 | 0 | 0 | 0 | Internal static; each branch is driven through the hint and the two resolvers; no public parameter to guard |
| `Encina.Tenancy.AspNetCore/Resolution/Resolvers/HeaderTenantResolver.cs` | 100 | 20 | 0 | 0 | Current targets kept (never lowered); the changed lines are one call, run by every existing resolver test |
| `Encina.Tenancy.AspNetCore/Resolution/Resolvers/SubdomainTenantResolver.cs` | 95 | 18 | 0 | 0 | Current targets kept; the changed lines run in the existing subdomain tests |
| `Encina.Tenancy.AspNetCore/ServiceCollectionExtensions.cs` | 95 | 60 | 0 | 0 | Current targets kept; the new registrations run in the DI test that builds with `ValidateOnBuild` and `ValidateScopes` |
| `Encina.Tenancy.AspNetCore/Middleware/TenantResolutionMiddleware.cs` | 95 | 20 | 0 | 0 | Current targets kept; the tag branches (tagged, unknown tenant, rejected request, no activity) run in the middleware tests |
| `Encina.OpenTelemetry/Sampling/EncinaSampler.cs` | 95 | 70 | 0 | 85 | #183 and #5077 targets kept; the hint branches (asked, not asked, null, unknown) run with a counting fake and a real sampler |
| `Encina.OpenTelemetry/Sampling/SamplingLog.cs` | 0 | 0 | 0 | 0 | Generated `[LoggerMessage]` code with no parameters of its own; executed through `EncinaSampler.cs` and `WithEncinaSamplingTests` |
| `Encina.OpenTelemetry/ServiceCollectionExtensions.cs` | 90 | 35 | 0 | 0 | Current targets kept; the hint resolution in the sampler factory runs in `WithEncinaSamplingTests` |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
You are implementing issue #5099 - tenant-aware trace sampling for the ASP.NET Core server span - in three code pull requests (H1 hint source, H2 sampler,
H3 verified tag) and one documentation pull request (D1). Prerequisites: H1 needs none; H2 needs #183 phase 3 and #5077 phases 2-3; H3 needs #2676 phase 1.

PROJECT CONTEXT:
- Encina is a .NET 10 / C# 14 library; pre-1.0, no backward compatibility, best solution always; edit source only with the Edit/Write tools;
  PublicAPI, manifests and changelog fragments through mechanical-fixer; docs through docs-writer.
- ASP.NET Core starts Microsoft.AspNetCore.Hosting.HttpRequestIn before authentication, routing and middleware and passes no creation attributes, but
  IHttpContextAccessor.HttpContext is already populated when the sampler runs (measured, pinned by ServerSpanSamplingInputTests).
- ADR-054 D4: the tenant is a span attribute only when multi-tenancy is on, no baggage, no tenant on metrics. ADR-054 D2 and #183 Design Choice 6: the sampler is
  parent-based, so a rule reaches only a root span. Sampling is not a gate: a missing or unknown hint gets the request-side rate.

IMPLEMENTATION OVERVIEW:
1. H1: Encina.Tenancy.ISamplingTenantHint; internal TenantSourceReader shared by HeaderTenantResolver, SubdomainTenantResolver and the new internal
   HttpSamplingTenantHint (subdomain and trusted-peer header, same options, 128 characters, never throws); AddEncinaTenancyAspNetCore registers the accessor and the hint.
2. H2: EncinaSampler asks the hint only for a root Server span named Microsoft.AspNetCore.Hosting.HttpRequestIn without a tenant tag and only with tenant rules; the value
   goes to the #5077 lookup; WithEncina passes the registered hint; event 7013 reports a hint source; no new EventId; real-host integration test, no Docker.
3. H3: TenantResolutionMiddleware tags the server span with the verified tenant (never the hint).
4. D1: the "HTTP server spans" section of docs/features/trace-sampling.md and the benchmark justification file.

KEY PATTERNS:
- The hint is client supplied and only a lookup key; no store call, no I/O, no log per request. Decision = function of the trace id, the snapshot and the hint.
- Tests use a real host, a real SDK and real service providers built with ValidateOnBuild and ValidateScopes, never reflection.
- Guard tests for every new public constructor and method with parameters; a nullable parameter that accepts null gets a valid-result test.

REFERENCE FILES:
- src/Encina.Tenancy.AspNetCore/ (middleware, resolvers, options, ServiceCollectionExtensions), src/Encina.OpenTelemetry/Sampling/ (after #183 and #5077)
- docs/architecture/adr/054-observability-conventions-and-trace-propagation.md
- docs/plans/trace-sampling-implementation-plan-183.md, docs/plans/tenant-telemetry-tag-implementation-plan-2676.md,
  docs/plans/per-tenant-sampling-implementation-plan-5077.md, docs/plans/aspnetcore-tenant-sampling-implementation-plan-5099.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | The hint is a read of the current request; a decision is a function of the trace id, the snapshot and the hint; nothing to cache (a per-connection cache was rejected, Design Choice 7) |
| 2 | OpenTelemetry | ✅ Phases 2-3 | The subject: sampling of the server span, and the verified tenant attribute on it after resolution (register row C1); the counter gets no tenant attribute (register row C8) |
| 3 | Structured Logging | ✅ Phase 2 | Configuration event only: 7013 reports whether a hint source is present; no per-request line, no new EventId (register row C7) |
| 4 | Health Checks | ❌ N/A | The hint has no dependency to check |
| 5 | Validation | ✅ Phase 1 | The hint is bounded (non-blank, at most 128 characters, register row C4) and the existing options validator still rejects a header resolver without a trust decision; the rules are validated by #5077 |
| 6 | Resilience | ❌ N/A | No external call; validating against `ITenantStore` was rejected (Design Choice 4, option B) |
| 7 | Distributed Locks | ❌ N/A | No shared state; the hint holds none |
| 8 | Transactions | ❌ N/A | Sampling is non-transactional |
| 9 | Idempotency | ❌ N/A | The decision is a pure function of the trace id, the snapshot and the hint |
| 10 | Multi-Tenancy | ✅ Phases 1-3 | The subject: the tenant read before the server span from the tenancy options, gated by `AddEncinaTenancyAspNetCore`, and the verified tenant on the finished span |
| 11 | Module Isolation | ❌ N/A | Sampling operates on the tenant and the request, not on a module |
| 12 | Audit Trail | ❌ N/A | Infrastructure configuration, not a security-relevant state change; the trust limits of a client-supplied hint are documented instead (Design Choice 4) |

---

## Prerequisites & Dependencies

### Required Prerequisites

| Prerequisite | Status | Notes |
|-------------|--------|-------|
| #183 trace sampling (`EncinaSampler`, `SamplingConfiguration`, the `SetSampler` factory in `WithEncina`) | Open; plan merged, code not on `main` | Phase 2 builds on its phase 3. Its pending Dilemmas stay dependencies: public names and namespace (its register row C8), the failure mode of invalid configuration (C2) and whether `Update` exists (Design Choice 7); this plan adapts to the maintainer's answers |
| #5077 per-tenant sampling rates (`TenantSamplingRule`, `TenantRules`, the lookup and the combination rule) | Open; plan in review (PR #5082), code not on `main` | Phase 2 builds on its phases 2 and 3. Its Design Choice 1 (the combination rule) decides how far a client-chosen hint can move a rate (Design Choice 4 here): under "the lower of the two" it can only lower, under "the tenant rate overrides" it can also raise; ask both together. Its Design Choice 4 (exact match, bounds) and register row C9 (names) are also dependencies |
| #2676 tenant telemetry helper (`TenantTelemetry.SetTenantTag`) | Open; plan merged, code not on `main` | Phase 3 only; its key and value Dilemmas (the key `encina.tenant_id`, verbatim or hashed value) apply: if the value is hashed, C1 writes the hashed value |
| ADR-054 accepted | On `main` | D2, D4 and settled point 7 |

### Recommended (Not Blocking)

| Dependency | Issue | Notes |
|-----------|-------|-------|
| Observability guide | #906 | Owns the tenant cardinality paragraph that the sampling guide links |
| Meter rename and wildcard subscription | #2677 | Replaces the explicit `AddMeter("Encina.OpenTelemetry")` line of #183 |
| `AllowedHosts` or gateway host filtering guidance | the sampling guide (D1) | Subdomain rules are only as trustworthy as the host names the application accepts |

---

## Next Steps

1. Link this plan from #5099 and ask the maintainer to answer Design Choices 1, 2 and 5 and register row C5 when work starts, together with #5077 Design Choice 1 (the two answers interact, Design Choice 4); the choices of #183, #5077 and #2676 named in "Prerequisites and Dependencies" are asked in their own plans.
2. Implement H1 first: it depends on none of the three prerequisites and gives a host the hint source and the shared helper before the sampler exists. Implement H2 once #183 phase 3 and #5077 phases 2 and 3 are on `main`, H3 once #2676 phase 1 is, then D1.
3. If the maintainer picks Design Choice 2 option C (late un-record), open an ADR-054 addendum and replace phases 1 and 2 with a middleware-side phase; this plan keeps C as an alternative, not a design.

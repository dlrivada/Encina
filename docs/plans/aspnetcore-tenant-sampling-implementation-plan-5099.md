# Implementation Plan: Tenant-Aware Trace Sampling for the ASP.NET Core Server Span

> **Issue**: [#5099](https://github.com/dlrivada/Encina/issues/5099)
> **Type**: Feature (observability, multi-tenancy; `Encina.Tenancy`, `Encina.Tenancy.AspNetCore` and `Encina.OpenTelemetry`)
> **Related**: #5077 (per-tenant sampling rates: `TenantSamplingRule`, `SamplingConfiguration.TenantRules`; plan `docs/plans/per-tenant-sampling-implementation-plan-5077.md`, merged to main by PR #5082, code not yet written, prerequisite), #183 (trace sampling: `EncinaSampler`; plan `docs/plans/trace-sampling-implementation-plan-183.md`, prerequisite), #2676 (tenant telemetry helper `TenantTelemetry`; plan `docs/plans/tenant-telemetry-tag-implementation-plan-2676.md`, prerequisite for phase 3 only), ADR-054 (D2 child or link rule, D4 tenant tag only when multi-tenancy is on and no baggage), #906 (observability guide)
> **Complexity**: Medium (the code is small; the work is getting a tenant to a sampler that runs before authentication, routing and any middleware, and being honest about how far a client-supplied value can be trusted there)
> **Estimated Scope**: ~330 lines of production code + ~800 lines of tests + one documentation addition, in four code pull requests (H1a, H1b, H2, H3) and one documentation pull request (D1) of at most 15 files and 900 lines each

---

## Summary

### What exists today (read on 2026-12-11 and re-read on 2026-12-14 against main `d4756d757`)

- **The three prerequisites are plans only.** A search of `src` finds no `EncinaSampler`, `SamplingConfiguration`, `TenantSamplingRule` or `TenantTelemetry`. #183, #2676 and #5077 are open; all three plans are merged to main (the #5077 plan by PR #5082). This plan is written against those plans, cites them by section and treats every Dilemma still open there as a dependency, not as a fact ("Prerequisites and Dependencies").
- **The server span starts before everything Encina controls.** In an ASP.NET Core application the root of an HTTP trace is `Microsoft.AspNetCore.Hosting.HttpRequestIn` (kind Server). `TenantResolutionMiddleware.InvokeAsync` (`src/Encina.Tenancy.AspNetCore/Middleware/TenantResolutionMiddleware.cs:128-163`) runs inside the pipeline, after that span exists, and its own documentation says to place it after authentication. `ParentBasedSampler` consults the Encina sampler only for a span with no parent (#183 Design Choice 6), so a tenant rule of #5077 can reach this span only through something the sampler can read when the span is created.
- **Measured: what a sampler receives for the server span.** On 2026-12-11 a file-based app (`dotnet run probe.cs`, .NET 10.0.16, ASP.NET Core 10.0.16, Kestrel on loopback) registered an `ActivityListener` on source `Microsoft.AspNetCore` and logged the `Sample` callback for a `GET /t/acme/orders?x=1` request with `Host: acme.example.com` and `X-Tenant-ID: acme`:

  ```text
  SAMPLE name=Microsoft.AspNetCore.Hosting.HttpRequestIn kind=Server tagsNull=True samplingTagsCount=0 current=null
     accessor.HttpContext null? False; host=acme.example.com; path=/t/acme/orders; hdr=acme; peer=127.0.0.1
  ```

  Run again on 2026-12-14 with the request header `traceparent: 00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01`, the same callback received the remote parent, so hosting applies the incoming parent before the sampler runs:

  ```text
     parent.TraceId=0af7651916cd43dd8448eb211c80319c parent.IsRemote=True flags=Recorded
  ```

  Three facts follow. First, ASP.NET Core passes **no creation-time attributes** for this span, so the issue's wording "tenant attribute at creation" and its alternative 1, "a pre-routing resolver feeding the server span's creation tags", cannot be built: nothing of ours can add tags to a span that hosting starts. Second, `IHttpContextAccessor.HttpContext` **is already set** when the sampler runs (hosting creates the `HttpContext` before it starts the span), with the host, the path, the headers and the remote peer, provided `AddHttpContextAccessor()` was registered. Third, an inbound `traceparent` reaches the sampler as `Parent`, so `ParentBasedSampler` (which consults its root sampler only for a span without a parent) keeps the remote decision and no tenant rule applies to such a request. The probe is not durable evidence, so phase 2 turns the three facts into a repository test that fails visibly if a later ASP.NET Core version changes them.
- **At that moment there is no principal and no route.** `ClaimTenantResolver` reads `context.User` and `RouteTenantResolver` reads `context.Request.RouteValues` (`src/Encina.Tenancy.AspNetCore/Resolution/Resolvers/`); authentication and routing have not run, so neither source exists when the span is sampled. A tenant carried by a verified claim, the commonest setup, cannot be read there.
- **The two sources that do exist are client-supplied.** `HeaderTenantResolver` (`HeaderTenantResolver.cs:84-137`, off by default, honored only from a trusted peer: `HeaderResolverOptions.TrustedProxies` or `TrustAnyPeer`) and `SubdomainTenantResolver` (`SubdomainTenantResolver.cs:64-118`, off by default, needs `BaseDomain`) are both documented as values the client controls (`IsAuthoritative` is `false` for both). A sampling decision made from them is a decision made from an unverified value. Two things follow and neither is free: a client can name a tenant whose rate is higher (more volume for the host) or lower, even 0 (its own requests are not traced), than the rate it would otherwise get. Both depend on the combination rule of #5077 Design Choice 1 (still a Dilemma there) and on which sources may drive a rate at all; that is Design Choice 8, a Dilemma, while Design Choice 4 keeps only what the rules settle.
- **The tenant on the finished server span is not verified by default either.** `TenancyOptions.ValidateTenantOnRequest` defaults to `false` (`src/Encina.Tenancy/Configuration/TenancyOptions.cs:118`) and the middleware then skips the store check (`TenantResolutionMiddleware.cs:179`), so by default the resolved tenant of a request is a header value from a trusted peer, a host label or a claim, not a known tenant. The middleware already writes that same value into the request context (`WriteTenant`, `TenantResolutionMiddleware.cs:198`) and #2676's `ValueFor` tags it on every dispatcher span with only a blank check, so phase 3 tags the server span with "the resolved tenant" through the same helper and says what that carries (register row C1, Trivial).
- **The resolver chain is the wrong tool inside a sampler.** `TenantResolverChain` (`src/Encina.Tenancy.AspNetCore/Resolution/TenantResolverChain.cs`) is asynchronous, can run custom resolvers that do I/O, applies the authoritative-claim and mismatch rules and is followed by an `ITenantStore` existence check in the middleware (`TenantResolutionMiddleware.cs:177-185`). `Sampler.ShouldSample` is synchronous and runs on the span-start path of every request; it must not wait on I/O.
- **Encina.AspNetCore needs no change.** `AddEncinaAspNetCore` already calls `services.AddHttpContextAccessor()` (`src/Encina.AspNetCore/ServiceCollectionExtensions.cs:97`); the package has no reference to the tenancy packages, and `Encina.Tenancy.AspNetCore` has none to `Encina.OpenTelemetry` (`Encina.OpenTelemetry` references `Encina.Tenancy` and the OpenTelemetry SDK, not ASP.NET Core). Of the packages the issue ticks, only `Encina.OpenTelemetry` is touched; the tenant sources are in `Encina.Tenancy.AspNetCore`, so that package and `Encina.Tenancy` (the shared abstraction) take the work (Design Choice 5).
- **"Multi-tenancy is on"** is the `MultiTenancyMarker` registered by `AddEncinaTenancy` (`src/Encina.Tenancy/ServiceCollectionExtensions.cs:109`); `AddEncinaTenancyAspNetCore` documents that `AddEncinaTenancy` is called first (`ServiceCollectionExtensions.cs:68-95`).

### What the issue proposes and what this plan changes

The issue asks to "investigate and choose" a way to make the tenant available when the server span is sampled, keeps three alternatives (pre-routing resolver, documented host-side sampler wrapper, no tag and no rule on the HTTP span) and the Dilemmas D1 and D2, and requires ADR-054 D4 (tenant attribute only when multi-tenancy is on, no baggage, no tenant on metrics). The investigation above changes the shape of alternative 1: the resolver cannot feed creation tags, but it can be read by the sampler through the request that hosting already created. The three alternatives stay as written in Design Choice 1; the way the sampler reaches the request is Design Choice 2.

### What this plan delivers

- `Encina.Tenancy`: `ISamplingTenantHint`, a one-method synchronous abstraction (`string? GetTenantHint()`), the only new public type.
- `Encina.Tenancy.AspNetCore`: an internal `HttpSamplingTenantHint` that reads the subdomain and the trusted-peer header through the existing `TenancyAspNetCoreOptions` (no new trust setting), registered by `AddEncinaTenancyAspNetCore` together with `AddHttpContextAccessor()`; the header and subdomain parsing moves into one internal helper that the two resolvers and the hint share; after the real resolution the middleware tags the server span with the resolved tenant, bounded (register row C1, blocked by #2676). The shared helper requires a dot boundary before the base domain; the existing resolver's missing boundary is #5143 (register row C10).
- `Encina.OpenTelemetry`: an `internal` `EncinaSampler` constructor overload takes the optional hint (register row C7; the public constructor does not change), and the sampler asks it only for a root server span named `Microsoft.AspNetCore.Hosting.HttpRequestIn` that has no tenant tag and only when tenant rules exist, and hands the value to the tenant lookup of #5077.
- Documentation: a "HTTP server spans" section in `docs/features/trace-sampling.md`, the limits stated plainly (claim-based tenants are not read, a hint is client-supplied, an inbound `traceparent` wins), a benchmark justification file.
- Affected packages: `Encina.Tenancy`, `Encina.Tenancy.AspNetCore`, `Encina.OpenTelemetry`. Provider category: Observability (OpenTelemetry); no database, cache, transport or lock provider is touched, so the provider matrix does not apply (the issue says the same).
- Not delivered, with the reason: a creation-time tenant attribute on the server span (impossible, above); a tenant read from a claim or a route value before the span (no such data exists then; a late decision after the middleware is the only way to use that tenant and is recorded as a later alternative, Design Choice 2); validation of the hint against `ITenantStore` (I/O in a sampler, Design Choice 4); a tenant attribute on the decisions counter (#5077 register row C2).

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
| **A) The sampler reads `IHttpContextAccessor.HttpContext` while the server span is being sampled (measured to be populated, "What exists today")** | Needs nothing from ASP.NET Core beyond the accessor; synchronous; works for every Kestrel request (TestServer to be confirmed by the phase 2 test); the decision is a head decision, so child spans and outgoing `traceparent` follow it | Requires `AddHttpContextAccessor()` (the tenancy registration adds it); relies on hosting creating the `HttpContext` before the span, a behavior pinned by a test, not by documentation; sees only client-supplied sources (no principal, no route) |
| **B) Carry the tenant in `tracestate` through a custom `DistributedContextPropagator`** | A downstream sampler could apply the same policy | The tenant id would travel to every downstream service in `tracestate`, the propagation ADR-054 D4 rejects ("no baggage"); the same rejection as #5077 Design Choice 2 option C |


### Chosen Option: **A — Read the accessor in the sampler**

### Rationale

- A is the only option that makes a real head-sampling decision per tenant with the tenant rule of #5077 unchanged and complies with ADR-054 D4; B is excluded by that ADR for a reason independent of cost.
- A late decision (after the middleware, un-record the started server span by clearing `Activity.ActivityTraceFlags.Recorded` and setting `IsAllDataRequested` to `false`) is not an option of this plan: it has not been proven (whether the SDK honors a flag change after start, and what the services called before the middleware see), it can only lower a rate, and it needs an ADR-054 addendum. It is the only way to use a claim-based tenant, so it is recorded as a possible later alternative, to be opened as its own spike if the maintainer wants claim-based tenants covered; it does not change the tenant rule types.
- The ASP.NET Core behavior A relies on was measured, not read from documentation, and is checked by a test in the same pull request that first depends on it (phase 2, `ServerSpanSamplingInputTests`). If a future ASP.NET Core version passes creation tags, or creates the span before the `HttpContext`, that test fails and this design is revisited; the hint then returns `null` and the rules are inert, never wrong.

**Class:** Settled
**Settled by:** ADR-054 D4 (no baggage, no tenant propagation, which excludes `tracestate`) and the measurement of 2026-12-11 and 2026-12-14 ("What exists today": no creation tags, accessor populated), pinned by `ServerSpanSamplingInputTests`
**Verified:** adversarial-reviewer 2026-12-14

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

**Class:** Trivial
**Settled by:** the convention of reusing the existing trust settings instead of adding a second set (the `Enabled`, `BaseDomain`, `TrustedProxies` and `TrustAnyPeer` options that `HeaderTenantResolver` and `SubdomainTenantResolver` already read), plus the facts that fix the source list: no principal and no route exist when the span is sampled (`ClaimTenantResolver.cs` reads `context.User`, `RouteTenantResolver.cs` reads `Request.RouteValues`, measured 2026-12-11); `HeaderResolverOptions` remarks in `src/Encina.Tenancy.AspNetCore/Configuration/TenancyAspNetCoreOptions.cs` (a client-chosen header needs an explicit trust decision); `ITenantResolver.ResolveAsync` returns a `ValueTask` (the contract allows I/O, so B cannot run in a sampler)

</details>

<details>
<summary><strong>4. What the sampler does with the hint: lookup key only, no validation, no span tag</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The hint is only a lookup key in the configured tenant rules; it is never written to the span, an unknown or untrusted value gets the request-side rate, and nothing is validated against a store** | No I/O in the sampler; a client can at most choose among the rates the host configured; the span's tenant attribute comes only from the resolved tenant (register row C1) | Does not by itself answer which client-chosen tenant may drive a rate (Design Choice 8) |
| **B) Validate the hint against `ITenantStore` before using it** | A forged tenant is ignored | An I/O or lock call inside a sampler on the span-start path of every request |
| **C) Use the hint only when the request is authenticated** | No client-chosen value | Authentication has not run; the option cannot be built (Design Choice 3) |

### Chosen Option: **A — Lookup key only, no validation, no span tag**

### Rationale

- B cannot run in a synchronous sampler (`ITenantStore.ExistsAsync` is asynchronous, `TenantResolutionMiddleware.cs:177-185`) and C cannot be built before authentication, so A is the only option that complies. This choice settles only that; the open security question, whether a client-supplied value may select any configured tenant's rate (including a rate of 0) and how that interacts with #5077 Design Choice 1, is Design Choice 8, a Dilemma.
- The hint is not stamped on the span: a sampling hint that differs from the real tenant must not make the finished span claim the wrong tenant (register row C2).

**Class:** Settled
**Settled by:** the OpenTelemetry SDK `Sampler.ShouldSample(in SamplingParameters)` contract (synchronous, per span start) together with `ITenantStore.ExistsAsync` being asynchronous (`src/Encina.Tenancy/`), and `ITenantResolver.IsAuthoritative` documentation in `src/Encina.Tenancy.AspNetCore/Resolution/ITenantResolver.cs` (a client-supplied value is not a verified tenant); ADR-054 D4 (the tenant attribute reflects the tenant, no propagation of an unverified value)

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
**Settled by:** the OpenTelemetry SDK `Sampler.ShouldSample(in SamplingParameters)` contract (synchronous, per span start) used by #183 Design Choice 6 and `AGENTS.md` section 3 (asynchrony applies to database calls); `HttpRegionContextProvider` (`src/Encina.AspNetCore/HttpRegionContextProvider.cs:152`, `_httpContextAccessor.HttpContext`) is the existing precedent for a synchronous provider that reads `IHttpContextAccessor`
**Verified:** adversarial-reviewer 2026-12-14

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
**Settled by:** ADR-054 settled point 7 (`HasListeners()` guards: instrumentation costs nothing it does not need) and #5077 Design Choice 5 (the sampler adds no avoidable allocation on the span-start path); the span name literal is the name hosting uses for the server span (measured 2026-12-11) and is pinned by `ServerSpanSamplingInputTests`

</details>

<details>
<summary><strong>8. Whether a client-supplied value may select any configured tenant's rate</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Accept it and document it: any tenant named in the rules can be selected by a client through the host name or a trusted-peer header; the guide says to pair subdomain rules with `AllowedHosts` or a gateway and to keep the header to trusted proxies** | Least code and configuration; one switch (the tenant rules) turns the feature on; with the lower-of-two combination (#5077 Design Choice 1 option B) a client can only lower the sampling of its own requests | A client can name a tenant sampled at rate 0 and its own traffic is not traced (evasion); under the override combination (option A there) it can name a tenant at 1.0 and raise its own sampling and cost the host tracing volume |
| **B) The hint is an explicit opt-in, separate from the resolvers: the hint source is registered only when the host sets a new option, so enabling a resolver for routing does not by itself make it a sampling selector** | The host decides knowingly that a client-chosen value may drive a rate; no change for hosts that only use resolvers | A new option and a second place to configure; hosts forget it and the rules stay inert (7013 reports the missing hint source) |
| **C) Only the trusted-peer header drives a rate, never the host name** | The header is honored only from peers the host listed or opted out of listing; no rate is chosen from a name any client can send | Hosts that identify the tenant by subdomain, the issue's scenario, get nothing; the gateway must set a header |

### Chosen Option: **A — Accept and document** (recommended, pending the maintainer)

### Rationale

- A wins when the host's rate list is a cost-control tool, not a security boundary (the common case): the exposure is a client choosing among rates the operator wrote, and it is bounded by `AllowedHosts` or the gateway. B wins for a host that enables the header or subdomain resolver for routing and does not want it to drive sampling by accident. C wins for a host where evading tracing is a concern (a regulated tenant must always be traced): there the subdomain is not trustworthy.
- The answer interacts with #5077 Design Choice 1 (the combination rule): ask them together. With the override combination a rate of 1.0 can be selected by a client; with the lower-of-two combination a rate of 0 can be.
- If the maintainer picks B or C, phase 1 gains the option or drops the subdomain source, and the guide text changes; the sampler and the rule types do not.

**Class:** Dilemma

</details>

### Register of defaults and semantics

| Id | Choice | Class | Basis |
|----|--------|-------|-------|
| C1 | After the middleware resolved the tenant, it tags `Activity.Current` (the server span) with the resolved tenant through `TenantTelemetry.SetTenantTag` (key `encina.tenant_id`), with the same value rule as every other Encina span (#2676 row C1: no tag for a blank tenant; any length or hashing is #2676's Design Choice 3 and applies here unchanged, this plan adds no bound of its own). By default (`TenancyOptions.ValidateTenantOnRequest` is `false`, `src/Encina.Tenancy/Configuration/TenancyOptions.cs:118`) the value is what the resolver chain returned, which can be a client-supplied header from a trusted peer, a host label or a claim, not a known tenant; with `ValidateTenantOnRequest` on it is a tenant the store knows. This adds no exposure beyond what exists: `WriteTenant` puts the same unvalidated value in the request context and the dispatcher spans of #2676 tag it, and tagging only validated tenants on the server span would make it disagree with the `Encina.Send` spans of the same request. The cardinality and validation questions belong to #2676 and are documented in the guide (#906). The sampling hint is never stamped. This is the "tenant attribute" row of the issue's span table, set after the span starts because it cannot be set at creation | Trivial | ADR-054 D4 (tenant as span attribute when multi-tenancy is on); #2676 plan Design Choice 2 (one key), register row C1 (value rule) and its `SetTenantTag` helper; `TenantResolutionMiddleware.cs:198` (`WriteTenant`, the same value in the context). Blocked by #2676 phase 1, so it is its own pull request (phase 3) |
| C2 | The hint and the resolved tenant can differ (a host name can be forged, and a claim-based tenant differs from any hint). The head decision stays as made; the finished span carries the resolved tenant (C1). No correction, no log line | Settled | The OpenTelemetry head-sampling model (the decision is final at span start); `AGENTS.md` section 7 and #183 register row C4 (no per-span log line on the hot path). **Verified:** adversarial-reviewer 2026-12-14 |
| C3 | With multi-tenancy off, or with `AddEncinaTenancyAspNetCore` not called, no `ISamplingTenantHint` is registered, the sampler receives `null` and tenant rules are inert. The hint is registered only by the tenancy ASP.NET Core package, which documents that `AddEncinaTenancy` is called first | Settled | ADR-054 D4; #5077 register row C5 (a rule with multi-tenancy off is accepted and inert, Settled there). **Verified:** adversarial-reviewer 2026-12-14 |
| C4 | A hint is non-blank and at most 128 characters, otherwise `null`; no exception for any input (null-safe reads only, no parsing that can throw) | Dependent on #5077 Design Choice 4 (a Dilemma there, not asked here) | The tenant id bound is #5077 Design Choice 4 (128 characters, exact ordinal match). Under its recommended answer (A) this row is as written; if the maintainer changes the bound, `HttpSamplingTenantHint` uses the new one; if it chooses wildcard matching (B) or a per-tenant rate service (C), the hint stays a lookup key and only the lookup call in `EncinaSampler` changes. Not repeated in Next Steps |
| C5 | Public names: the interface `Encina.Tenancy.ISamplingTenantHint` (member `GetTenantHint`); the implementation `Encina.Tenancy.AspNetCore.HttpSamplingTenantHint` is `internal sealed`. A host with another source registers its own `ISamplingTenantHint` after the tenancy registration (the last registration wins) | Dilemma (recommended, pending the maintainer) | Public surface; alternatives are `ITenantSamplingHint`, a delegate-based `AddSamplingTenantHint(Func<HttpContext, string?>)` extension, or a public implementation class |
| C6 | `AddEncinaTenancyAspNetCore` calls `services.AddHttpContextAccessor()` and `TryAddSingleton<ISamplingTenantHint, HttpSamplingTenantHint>()`; a DI test builds the provider with `ValidateOnBuild` and `ValidateScopes` and resolves the hint. The hint is a singleton that reads the ambient accessor per call | Settled | `AGENTS.md` section 3, registration completeness (an `AddEncina*` method registers every dependency it resolves, proven by a DI test); precedent `src/Encina.AspNetCore/ServiceCollectionExtensions.cs:97`. **Verified:** adversarial-reviewer 2026-12-14 |
| C7 | The public `EncinaSampler(SamplingConfiguration, ILogger<EncinaSampler>?)` constructor does not change. The `internal` overload of #5077 row C5, `(SamplingConfiguration, ILogger<EncinaSampler>?, bool? multiTenancyEnabled)`, gains a trailing `ISamplingTenantHint? tenantHint`; `WithEncina` resolves it with `provider.GetService<ISamplingTenantHint>()` inside the `SetSampler(provider => ...)` callback, as #5077 does for the marker. No `PublicAPI.Unshipped.txt` line. Event 7013 (configured), which #5077 row C3 extends with three parameters, gains one more boolean, whether a hint source is present, so an operator can see why a rule is inert. No new EventId and no new range: the slot 61050-61099 considered for this feature is not used, and 7013-7015 stay inside `EventIdRanges.OpenTelemetry` 7000-7099 | Settled | #5077 register rows C5 and C3 (the internal overload and the 7013 parameters, both Settled there); `AGENTS.md` section 7 (EventIds inside the registered range). The ids follow #183, which is still open |
| C8 | No new metric and no new attribute on the `encina.sampling.decisions` counter; no time and no store, so no `TimeProvider` | Settled | #5077 register row C2 (the counter gets no tenant attribute, Settled there) and #183 register row C5; `AGENTS.md` section 3 (time through `TimeProvider` only where time is read). **Verified:** adversarial-reviewer 2026-12-14 |
| C9 | An inbound `traceparent` (a remote parent) makes the server span a child, so no tenant rule applies to it: hosting passes the remote parent to the sampler (measured 2026-12-14, "What exists today") and `ParentBasedSampler` follows the remote flag. Documented, not changed; `ServerSpanSamplingInputTests` pins the parent being passed | Settled | #183 Design Choice 6 (parent-based wrapper), ADR-054 D2 and the measurement of 2026-12-14 |
| C10 | The shared `TenantSourceReader` requires a dot boundary before the base domain (`acme.example.com` yes, `attackerexample.com` no). The existing `SubdomainTenantResolver` matches with `host.EndsWith(baseDomain)` and no boundary (`SubdomainTenantResolver.cs:89,95`), so `attackerexample.com` resolves to tenant `attacker`; that bug is #5143. The shared helper of phase 1 (H1a) has the boundary and the resolver adopts it, so H1a is also the fix of #5143: its pull request body says `Fixes #5143`, names the regression test (new cases in `tests/Encina.UnitTests/Tenancy/AspNetCore/Resolvers/SubdomainTenantResolverTests.cs`: with `BaseDomain = example.com`, the hosts `acmeexample.com` and `acme.attackerexample.com` resolve to no tenant, the two cases of #5143) and shows the command (`dotnet test tests\Encina.UnitTests --filter "FullyQualifiedName~SubdomainTenantResolverTests"`) with its failing output on the parent commit, as `AGENTS.md` section 9 requires for a `[BUG]`; its changelog fragment is `5143-subdomain-dot-boundary.fixed.md`. If #5143 is fixed first by another pull request, H1a only reuses that fix in the shared helper and drops `Fixes #5143` | Trivial | AGENTS.md section 11 (an identified problem is recorded as an issue: #5143); the hint is new code and does not copy a known defect |
| C11 | If #2676 hashes or otherwise transforms the tag value (its Design Choice 3, a Dilemma there), the hint passes through the same `TenantTelemetry.ValueFor` transformation before the lookup, because #5077 keys its tenant rules by the tag value; if that is not possible this plan is revisited | Dependent on #2676 Design Choice 3 (a Dilemma there, not asked here) | #2676 Design Choice 3 and #5077 Prerequisites table; the rule list and the hint must use one value space. Under the recommended answer (verbatim id) nothing changes here; if the maintainer chooses a keyed hash, the hint is transformed by the same `ValueFor` before the lookup and the server-span tag (C1) carries the hashed value, with no other change to this plan. Not repeated in Next Steps |

---

## Implementation Phases

### Phase 1: The Hint Abstraction and the HTTP Hint Source (pull requests H1a and H1b)

> **Goal**: `AddEncinaTenancyAspNetCore` registers a synchronous `ISamplingTenantHint` that reads the subdomain and the trusted-peer header of the current request without I/O, and the resolvers and the hint share one parsing helper. Two pull requests keep each one small: H1a is the shared helper and the resolvers (task 2, with its own tests and manifest entry), H1b is the hint, its registration and the rest (tasks 1 and 3 to 6).
> **Blocked by**: nothing (neither pull request depends on #183, #2676 or #5077; H1b follows H1a).

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.Tenancy/Sampling/ISamplingTenantHint.cs`: `public interface ISamplingTenantHint { string? GetTenantHint(); }`, namespace `Encina.Tenancy`, XML docs with the contract (synchronous, no I/O, never throws, a client-supplied value, never a validated tenant, `null` when there is no hint) and an `<example>` of a host-side implementation (a gateway-specific header).
2. **Create** `src/Encina.Tenancy.AspNetCore/Resolution/TenantSourceReader.cs`: `internal static class TenantSourceReader` with `static string? ReadHeader(HttpContext context, HeaderResolverOptions options)` (enabled, header present, trusted peer through the existing `IsTrustedPeer` logic moved here, non-blank) and `static string? ReadSubdomain(HttpContext context, SubdomainResolverOptions options)` (the logic of `SubdomainTenantResolver.cs:64-118` rewritten over `ReadOnlySpan<char>` so it allocates only the returned tenant string, and with the dot boundary of register row C10: the host must end with `.` plus the base domain, which is also the fix of #5143; if #5143 is fixed first the helper takes that fix). **Modify** `HeaderTenantResolver.cs` (`ResolveAsync`, `IsTrustedPeer` removed, one call) and `SubdomainTenantResolver.cs` (one call) to use it; the header behavior does not change, which the existing tests pin (`tests/Encina.UnitTests/Tenancy/AspNetCore/Resolvers/`), and the subdomain behavior changes only for a host that is not a subdomain of the base domain (new cases in `SubdomainTenantResolverTests`, the regression test of #5143: `acmeexample.com` and `acme.attackerexample.com` yield no tenant). The header resolver still logs `HeaderIgnoredUntrustedPeer` at Debug; the helper takes an optional logger delegate so the hint stays silent (no per-request log, register row C2). New test `tests/Encina.UnitTests/Tenancy/AspNetCore/Resolvers/TenantSourceReaderTests.cs`; the `Encina.Tenancy.AspNetCore.json` manifest entry and a `changelog.d/5143-subdomain-dot-boundary.fixed.md` fragment through `mechanical-fixer`. This task is H1a.
3. **Create** `src/Encina.Tenancy.AspNetCore/Sampling/HttpSamplingTenantHint.cs`: `internal sealed class HttpSamplingTenantHint : ISamplingTenantHint`, constructor `(IHttpContextAccessor accessor, IOptions<TenancyAspNetCoreOptions> options)` with null checks; `GetTenantHint()` returns `null` without an `HttpContext`, else the first non-blank value among the header (priority from `HeaderResolver.Priority`) and the subdomain (`SubdomainResolver.Priority`) in priority order, bounded to 128 characters (register row C4), then passed through `TenantTelemetry.ValueFor` only if #2676 transforms the value (register row C11). Every branch is its own small method (CRAP, `AGENTS.md` section 9).
4. **Modify** `src/Encina.Tenancy.AspNetCore/ServiceCollectionExtensions.cs` (`AddEncinaTenancyAspNetCore`, `:68-95`): `services.AddHttpContextAccessor()` and `services.TryAddSingleton<ISamplingTenantHint, HttpSamplingTenantHint>()`.
5. **Edit** `src/Encina.Tenancy/PublicAPI.Unshipped.txt` (the interface and its member), `.github/coverage-manifest/Encina.Tenancy.json` and `.github/coverage-manifest/Encina.Tenancy.AspNetCore.json` (the per-file targets below), and add `changelog.d/5099-http-sampling-tenant-hint.added.md`, all through `mechanical-fixer` (H1b).
6. Tests (new): `tests/Encina.UnitTests/Tenancy/AspNetCore/HttpSamplingTenantHintTests.cs` (header from a trusted proxy, header from an untrusted peer ignored, `TrustAnyPeer`, header resolver disabled, subdomain with base domain, excluded subdomain, nested subdomain returns the first label, host outside the base domain, priority order between header and subdomain, blank and over-128 values, no `HttpContext`, claim and route data never read; allocation: a bounded check, not an exact one, `GC.GetAllocatedBytesForCurrentThread` after a warm-up of 1,000 calls, over 10,000 calls, asserting a per-call ceiling of 128 bytes on the subdomain path (the tenant string plus slack for tiered JIT and coverage instrumentation) and a smaller ceiling on the no-source path; it is a regression tripwire, and the claim "no allocation other than the tenant string" rests on the code review of the span-based parse, not on the test; no other test in the repository uses `GC.GetAllocatedBytesForCurrentThread`, so the test makes no timing assumption and no exact-byte assertion), `tests/Encina.GuardTests/Tenancy/AspNetCore/HttpSamplingTenantHintGuardTests.cs` (null accessor, null options), `tests/Encina.ContractTests/Tenancy/SamplingTenantHintContractTests.cs` (the real hint, built once with the header and subdomain resolvers disabled and once enabled with a trusted peer and a base domain, and a host-style implementation: all return `null` when there is no request and never throw for an empty request, and the enabled real hint returns the configured tenant for a matching request), and an edit of `tests/Encina.UnitTests/Tenancy/AspNetCore/ServiceCollectionExtensionsTests.cs` (a provider built with `ValidateOnBuild` and `ValidateScopes` resolves `ISamplingTenantHint`; a host registration made after wins; the accessor is registered).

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
   both resolvers call it; the header behavior must not change (run the existing resolver tests); the subdomain match requires a dot before the
   base domain (#5143), with a new test. This is one pull request (H1a); the hint, registration and tests that follow are a second one (H1b).
3. Create internal sealed HttpSamplingTenantHint(IHttpContextAccessor, IOptions<TenancyAspNetCoreOptions>): null without an HttpContext, else the first
   non-blank header or subdomain value in resolver priority order, at most 128 characters; claim and route are never read.
4. AddEncinaTenancyAspNetCore: AddHttpContextAccessor() and TryAddSingleton<ISamplingTenantHint, HttpSamplingTenantHint>().
5. Unit, guard, contract and DI tests; PublicAPI, coverage manifests and the changelog fragment through mechanical-fixer.

KEY RULES:
- Synchronous, no I/O, never throws, no log line per request, no span tag, no store lookup. Reuse the existing trust settings; add none.
- The hint is never a validated tenant. Tests use a real DefaultHttpContext and a real IHttpContextAccessor, never reflection.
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

1. **Modify** `src/Encina.OpenTelemetry/Sampling/EncinaSampler.cs`: the `internal` overload of #5077 row C5 gains a trailing `ISamplingTenantHint? tenantHint` (register row C7; the public constructor does not change); in `ShouldSample`, the tenant comes from the creation tag `TenantTelemetry.AttributeName` as #5077 does and, when absent, from `tenantHint.GetTenantHint()` only when `parameters.Kind == ActivityKind.Server`, `parameters.Name` equals the constant `Microsoft.AspNetCore.Hosting.HttpRequestIn` and the compiled snapshot has at least one tenant rule (Design Choice 7); the value then goes to the same lookup and combination rule as a tag-borne tenant; a `null` or unknown hint gives the request-side rate. **Modify** `src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs` (`WithEncina`, the `SetSampler(provider => ...)` factory of #183): pass `provider.GetService<ISamplingTenantHint>()`. **Modify** `SamplingLog.cs`: event 7013 gains the boolean for a present hint source (no new id).
2. **Edit** `tests/Encina.IntegrationTests/Encina.IntegrationTests.csproj` (it references `Encina.OpenTelemetry` but neither `Encina.Tenancy` nor `Encina.Tenancy.AspNetCore`: add those two `ProjectReference` lines; no new package, the spans are collected by a small `ActivityListener`-based collector written in the test, because `Directory.Packages.props` has no in-memory span exporter and adding one is a new dependency this plan does not need), `.github/coverage-manifest/Encina.OpenTelemetry.json` and add `changelog.d/5099-server-span-tenant-sampling.added.md`, through `mechanical-fixer`.
3. Tests: edit `tests/Encina.UnitTests/OpenTelemetry/Sampling/EncinaSamplerTests.cs` (a counting fake hint: asked for a root server `HttpRequestIn` span with a tenant rule and no tag; never asked for a non-server span, for another span name, when a tenant tag exists, or when there are no tenant rules; a hint of a configured tenant gets that tenant's rate under the combination rule; an unknown or `null` hint gets the request-side rate; the same trace id and hint give the same decision across two sampler instances; zero extra bytes in `ShouldSample` beyond the hint call) and `WithEncinaSamplingTests.cs` (the real SDK builder resolves a registered hint; none registered means `null` and 7013 reports no hint source). New `tests/Encina.UnitTests/Tenancy/AspNetCore/ServerSpanSamplingInputTests.cs`: a real TestServer host with `AddHttpContextAccessor()` and an `ActivityListener` on source `Microsoft.AspNetCore` whose `Sample` callback only records what it sees (the span name, kind, creation tags, the `Parent` context and a snapshot of the accessor's host, header and peer), and the test asserts after the request completes (an assertion thrown inside the callback would fail the hosting path, not the test): the span is `Microsoft.AspNetCore.Hosting.HttpRequestIn`, kind Server, with no creation tags, an accessor `HttpContext` that already holds the host, the header and the peer, and, for a request that carries a `traceparent`, a remote `Parent` with that trace id (register row C9). If TestServer does not reproduce the measured behavior, the same test runs on Kestrel with a loopback port. New `tests/Encina.IntegrationTests/Tenancy/AspNetCore/ServerSpanTenantSamplingIntegrationTests.cs` (`[Trait("Category", "Integration")]`, real host, no Docker, the real OpenTelemetry SDK, the collector above, `AddSource("Microsoft.AspNetCore")`, `AddEncinaTenancy`, `AddEncinaTenancyAspNetCore` with the subdomain resolver, and `WithEncina` with a tenant at rate 0 and another at rate 1): a request to the first tenant's host exports no server span and one to the second exports one; a header from an untrusted peer does not change the rate; an inbound `traceparent` with the sampled flag follows its parent whatever the tenant; multi-tenancy removed gives the default rate. Isolation (`Microsoft.AspNetCore` is a process-wide static `ActivitySource`, so a listener also receives the server spans of every other TestServer test running in parallel): each test uses its own unique `Host` value (a GUID label under the base domain) and the collector keeps only spans whose recorded host matches it, never counting all spans; both new classes belong to one `[Collection("ServerSpanSampling")]`, declared in a small `ServerSpanSamplingCollection.cs` per test project with `DisableParallelization = true`, so they never run beside each other, and the listener is disposed in the test's `Dispose`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT:
Issue #5099 plan docs/plans/aspnetcore-tenant-sampling-implementation-plan-5099.md, phase 2. Phase 1 (ISamplingTenantHint, HttpSamplingTenantHint),
#183 phase 3 (EncinaSampler, WithEncina SetSampler factory) and #5077 phases 2-3 (TenantRules, tenant lookup, combination rule) are merged.
The server span is sampled before the tenant is known; the hint is read from the request that hosting already created.

TASK:
1. EncinaSampler: the internal overload of #5077 (the public constructor does not change) gains an ISamplingTenantHint? parameter. When there is no tenant tag, the span is kind Server named
   Microsoft.AspNetCore.Hosting.HttpRequestIn and the snapshot has tenant rules, ask the hint and feed its value to the #5077 tenant lookup.
2. WithEncina: pass provider.GetService<ISamplingTenantHint>() into the sampler; event 7013 reports whether a hint source is present. No new EventId.
3. ServerSpanSamplingInputTests pins the ASP.NET Core behavior (no creation tags, accessor populated, remote parent passed); the integration test runs a real host
   with the real SDK, a unique Host per test and a non-parallel collection (Microsoft.AspNetCore is a static ActivitySource); record in the callback, assert after the request.
4. Integration test project references, manifest and changelog through mechanical-fixer (no PublicAPI line).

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

### Phase 3: The Server Span Carries the Resolved Tenant (pull request H3)

> **Goal**: After the real resolution, the server span of a multi-tenant host carries the resolved tenant attribute (the value every other Encina span carries; a known tenant only when `ValidateTenantOnRequest` is on, register row C1), so an operator can compare it with the rate that was applied.
> **Blocked by**: #2676 phase 1 (`TenantTelemetry.SetTenantTag`).

<details>
<summary><strong>Tasks</strong></summary>

1. **Modify** `src/Encina.Tenancy.AspNetCore/Middleware/TenantResolutionMiddleware.cs` (`InvokeAsync` after `ValidateTenantAsync`, and `WriteTenant` at `:190-199`): call `Activity.Current.SetTenantTag(...)` with the resolved tenant through `TenantTelemetry` and its value rule, so a blank tenant gets no tag and no bound of this plan applies (register row C1, Trivial). The middleware is part of the tenancy package, so multi-tenancy is on by construction; no marker read is needed. The call never changes the flow, including for a connection request, and `Activity.Current` is the server span because nothing between hosting and this middleware starts another.
2. **Edit** `.github/coverage-manifest/Encina.Tenancy.AspNetCore.json` and add `changelog.d/5099-server-span-tenant-tag.added.md`, through `mechanical-fixer`.
3. Tests: edit `tests/Encina.UnitTests/Tenancy/AspNetCore/TenantResolutionMiddlewareTests.cs` (the current activity gets `encina.tenant_id` with the resolved tenant; with `ValidateTenantOnRequest` off and a header tenant the tag carries that header value (the documented default), with it on an unknown tenant gets no tag; no tag for a blank or missing tenant; the tag is not added when the request is rejected with 400 or 403; no `Activity.Current` means no failure).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT:
Issue #5099 plan docs/plans/aspnetcore-tenant-sampling-implementation-plan-5099.md, phase 3. #2676 phase 1 (Encina.Diagnostics.TenantTelemetry) is merged.

TASK:
1. In TenantResolutionMiddleware, after the tenant is resolved (and validated when ValidateTenantOnRequest is on), tag Activity.Current with
   TenantTelemetry.SetTenantTag with the helper's own value rule (register row C1; no bound of this plan).
2. Extend TenantResolutionMiddlewareTests; manifest and changelog through mechanical-fixer.

KEY RULES:
- The tag value is the resolved tenant (unvalidated by default), never the sampling hint. No tag for an unknown tenant when validation is on, or for a rejected request. No baggage. Never change the pipeline flow.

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

1. `docs/features/trace-sampling.md` (created by #183 phase 4, extended by #5077 phase 4) through `docs-writer`: an "HTTP server spans" section (why the server span is sampled before the tenant is known; the sources the hint reads and the settings that enable them; a worked configuration with `SubdomainResolver.BaseDomain` and one tenant rule; the trust limits: a host name and a header are client supplied and can select any configured tenant's rate, pair subdomain rules with `AllowedHosts` or a gateway, header only from trusted proxies; the claim-based tenant is not read; an inbound `traceparent` wins; the tag on the server span is the resolved tenant, unvalidated unless `ValidateTenantOnRequest` is on; how to register a custom `ISamplingTenantHint`; the interaction with the combination rule chosen in #5077). `docs/features/multi-tenancy.md` gains a link to it.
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
- Use the encina-docs skill; no emojis; no hand-typed coverage figures; say plainly that a claim-based tenant is not read, that the hint is client supplied
  (a client can choose which configured tenant's rate applies, including 0), that the server-span tag is unvalidated by default and that an inbound traceparent wins.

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
| .NET `ActivityListener.Sample` / `ActivityCreationOptions` | The listener sees the name, kind, parent, tags and the ambient execution context at creation | The measured probe: no tags for the hosting span, accessor populated, remote parent passed |
| W3C Trace Context | `traceparent` carries the sampled flag, `tracestate` travels to every service | A remote parent wins (register row C9); why the tenant is not put in `tracestate` (Design Choice 2, option B) |
| ADR-054 D2, D4 and settled point 7 | A `Send` consumer span is a child; the tenant is an attribute and metric tag only when multi-tenancy is on, no baggage; instrumentation costs nothing without need | Design Choices 2, 4, 7, 8; register rows C1, C3 |
| `AGENTS.md` sections 3, 6, 7, 9 | Registration completeness; the 12 functions; EventIds in a registered range; per-flag tests and CRAP | Register rows C6 to C8, the matrix, the test phases |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `TenantResolutionMiddleware` | `src/Encina.Tenancy.AspNetCore/Middleware/TenantResolutionMiddleware.cs:128-163` | Resolves the tenant after authentication and routing; writes it to the request context; gains the resolved tenant tag on the server span (phase 3) |
| `ITenantResolver`, `TenantResolverChain` | `src/Encina.Tenancy.AspNetCore/Resolution/ITenantResolver.cs`, `src/Encina.Tenancy.AspNetCore/Resolution/TenantResolverChain.cs` | Async chain with an authoritative claim and a mismatch rule; not reused by the hint (a sampler is synchronous) |
| `HeaderTenantResolver` | `src/Encina.Tenancy.AspNetCore/Resolution/Resolvers/HeaderTenantResolver.cs:84-137` | Header read with the trusted-peer check; its logic moves into the shared helper |
| `SubdomainTenantResolver` | `src/Encina.Tenancy.AspNetCore/Resolution/Resolvers/SubdomainTenantResolver.cs:64-118` | Subdomain parse; its logic moves into the shared helper |
| `ClaimTenantResolver`, `RouteTenantResolver` | `src/Encina.Tenancy.AspNetCore/Resolution/Resolvers/` | Read `HttpContext.User` and `Request.RouteValues`, which do not exist when the server span is sampled; excluded from the hint |
| `TenancyAspNetCoreOptions`, `HeaderResolverOptions`, `SubdomainResolverOptions` | `src/Encina.Tenancy.AspNetCore/Configuration/TenancyAspNetCoreOptions.cs` | Enabled flags, header name, trusted proxies, base domain; the hint reuses them with no new trust setting |
| `AddEncinaTenancyAspNetCore` | `src/Encina.Tenancy.AspNetCore/ServiceCollectionExtensions.cs:68-95` | Registers resolvers and options; gains the hint registration and `AddHttpContextAccessor()` |
| `AddEncinaAspNetCore` | `src/Encina.AspNetCore/ServiceCollectionExtensions.cs:97` | Already calls `AddHttpContextAccessor()`; no change in `Encina.AspNetCore` |
| `HttpRegionContextProvider` | `src/Encina.AspNetCore/HttpRegionContextProvider.cs:152` | Precedent for a synchronous provider over `IHttpContextAccessor` |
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

Every count includes tests, the coverage manifests, PublicAPI and the changelog fragment; each pull request builds and passes alone, in the order H1a, H1b, H2, H3, D1 (H1a and H1b are independent of the prerequisites and may merge first; H3 is independent of H2). The csproj references and package pins were checked on main: `Encina.IntegrationTests.csproj` references `Encina.OpenTelemetry` only, and `Directory.Packages.props` has no in-memory span exporter, so H2 adds two project references and a hand-written collector, no package.

| PR | Content | New src | Changed src | New tests | Edited tests | Manifest | Other | Files | Lines (est.) |
|----|---------|---------|-------------|-----------|--------------|----------|-------|-------|--------------|
| H1a | Shared source reader, dot boundary (#5143) | 1 (`TenantSourceReader.cs`) | 2 (`HeaderTenantResolver.cs`, `SubdomainTenantResolver.cs`) | 1 (`TenantSourceReaderTests.cs`) | 1 (`SubdomainTenantResolverTests.cs`) | 1 | 1 (changelog) | 7 | ~320 |
| H1b | Hint abstraction, HTTP hint source, registration | 2 (`ISamplingTenantHint.cs`, `HttpSamplingTenantHint.cs`) | 1 (`ServiceCollectionExtensions.cs`) | 3 (unit, guard, contract) | 1 (`ServiceCollectionExtensionsTests.cs`) | 2 | 2 (PublicAPI, changelog) | 11 | ~620 |
| H2 | The sampler asks the hint | 0 | 3 (`EncinaSampler.cs`, `ServiceCollectionExtensions.cs`, `SamplingLog.cs`) | 4 (`ServerSpanSamplingInputTests.cs`, `ServerSpanTenantSamplingIntegrationTests.cs`, two `ServerSpanSamplingCollection.cs`) | 2 (`EncinaSamplerTests.cs`, `WithEncinaSamplingTests.cs`) | 1 | 2 (integration csproj, changelog) | 12 | ~650 |
| H3 | Resolved tenant tag on the server span | 0 | 1 (`TenantResolutionMiddleware.cs`) | 0 | 1 | 1 | 1 (changelog) | 4 | ~110 |
| D1 | Documentation | 0 | 0 | 0 | 0 | 0 | 3 (guide section, multi-tenancy link, benchmark justification) | 3 | ~140 |
| **Total** | | **3** | **7** | **8** | **5** | **5** | **9** | **37** | **~1,840** |

The columns sum to the total (3 + 7 + 8 + 5 + 5 + 9 = 37; 7 + 11 + 12 + 4 + 3 = 37); the largest pull request has 12 files, below the 15-file limit with a margin of three, and no pull request is estimated above about 650 lines of the 900-line limit. CRAP: `HttpSamplingTenantHint.GetTenantHint`, `TenantSourceReader.ReadSubdomain` and `EncinaSampler.ShouldSample` can exceed complexity 10, so each PR runs the local CRAP table (`AGENTS.md` section 9) and splits those methods or keeps them near full line coverage. The pull request of this plan itself is one file. Per-file coverage targets (per flag, one sentence each; none is lowered, `target-ratchet`), to be written to the package manifests; files that already have a target keep it:

| File | Unit | Guard | Contract | Property | Justification |
|------|------|-------|----------|----------|---------------|
| `Encina.Tenancy/Sampling/ISamplingTenantHint.cs` | 0 | 0 | 0 | 0 | An interface with no executable code; its contract is exercised through the implementation files |
| `Encina.Tenancy.AspNetCore/Sampling/HttpSamplingTenantHint.cs` | 95 | 30 | 70 | 0 | Every source, trust, bound and null branch runs in `HttpSamplingTenantHintTests`; guard tests reach only the two constructor checks (30 is what they can reach); the contract test runs the real hint with the sources disabled and enabled, so the enabled-path lines are reachable, and a 70 leaves room for the lines only the unit tests drive (the over-128 bound) |
| `Encina.Tenancy.AspNetCore/Resolution/TenantSourceReader.cs` | 95 | 0 | 0 | 0 | Internal static; each branch is driven through `TenantSourceReaderTests` (including the dot boundary), the hint and the two resolvers; no public parameter to guard |
| `Encina.Tenancy.AspNetCore/Resolution/Resolvers/HeaderTenantResolver.cs` | 100 | 20 | 0 | 0 | Current targets kept (never lowered); the changed lines are one call, run by every existing resolver test |
| `Encina.Tenancy.AspNetCore/Resolution/Resolvers/SubdomainTenantResolver.cs` | 95 | 18 | 0 | 0 | Current targets kept; the changed lines run in the existing subdomain tests |
| `Encina.Tenancy.AspNetCore/ServiceCollectionExtensions.cs` | 95 | 60 | 0 | 0 | Current targets kept; the new registrations run in the DI test that builds with `ValidateOnBuild` and `ValidateScopes` |
| `Encina.Tenancy.AspNetCore/Middleware/TenantResolutionMiddleware.cs` | 95 | 20 | 0 | 0 | Current targets kept; the tag branches (tagged, unknown tenant, rejected request, no activity) run in the middleware tests |
| `Encina.OpenTelemetry/Sampling/EncinaSampler.cs` | 95 | 70 | 0 | 85 | #183 and #5077 targets kept (the property target 85 is the one #5077 phase 3 gives it with its sampled-share property test; this plan adds no property test, so it relies on that test existing: check when the #5077 pull request merges); the hint branches (asked, not asked, null, unknown) run with a counting fake and a real sampler |
| `Encina.OpenTelemetry/Sampling/SamplingLog.cs` | 0 | 0 | 0 | 0 | Generated `[LoggerMessage]` code with no parameters of its own; executed through `EncinaSampler.cs` and `WithEncinaSamplingTests` |
| `Encina.OpenTelemetry/ServiceCollectionExtensions.cs` | 90 | 35 | 0 | 0 | Current targets kept; the hint resolution in the sampler factory runs in `WithEncinaSamplingTests` |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
You are implementing issue #5099 - tenant-aware trace sampling for the ASP.NET Core server span - in four code pull requests (H1a shared reader, H1b hint source, H2 sampler,
H3 resolved tag) and one documentation pull request (D1). Prerequisites: H1a and H1b need none; H2 needs #183 phase 3 and #5077 phases 2-3; H3 needs #2676 phase 1.

PROJECT CONTEXT:
- Encina is a .NET 10 / C# 14 library; pre-1.0, no backward compatibility, best solution always; edit source only with the Edit/Write tools;
  PublicAPI, manifests and changelog fragments through mechanical-fixer; docs through docs-writer.
- ASP.NET Core starts Microsoft.AspNetCore.Hosting.HttpRequestIn before authentication, routing and middleware and passes no creation attributes, but
  IHttpContextAccessor.HttpContext is already populated when the sampler runs (measured, pinned by ServerSpanSamplingInputTests).
- ADR-054 D4: the tenant is a span attribute only when multi-tenancy is on, no baggage, no tenant on metrics. ADR-054 D2 and #183 Design Choice 6: the sampler is
  parent-based, so a rule reaches only a root span. Sampling is not a gate: a missing or unknown hint gets the request-side rate.

IMPLEMENTATION OVERVIEW:
1. H1a: internal TenantSourceReader shared by HeaderTenantResolver and SubdomainTenantResolver (dot boundary before the base domain, #5143).
   H1b: Encina.Tenancy.ISamplingTenantHint and the new internal HttpSamplingTenantHint (subdomain and trusted-peer header, same options, 128 characters, never throws);
   AddEncinaTenancyAspNetCore registers the accessor and the hint.
2. H2: EncinaSampler (internal overload, public constructor unchanged) asks the hint only for a root Server span named Microsoft.AspNetCore.Hosting.HttpRequestIn without a tenant tag
   and only with tenant rules; the value goes to the #5077 lookup; WithEncina passes the registered hint; event 7013 reports a hint source; no new EventId; real-host integration
   test, no Docker, unique Host per test, non-parallel collection.
3. H3: TenantResolutionMiddleware tags the server span with the resolved tenant (unvalidated by default; never the hint).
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
| 2 | OpenTelemetry | ✅ Phases 2-3 | The subject: sampling of the server span, and the resolved tenant attribute on it after resolution (register row C1); the counter gets no tenant attribute (register row C8) |
| 3 | Structured Logging | ✅ Phase 2 | Configuration event only: 7013 reports whether a hint source is present; no per-request line, no new EventId (register row C7) |
| 4 | Health Checks | ❌ N/A | The hint has no dependency to check |
| 5 | Validation | ✅ Phase 1 | The hint is bounded (non-blank, at most 128 characters, register row C4) and the existing options validator still rejects a header resolver without a trust decision; the rules are validated by #5077 |
| 6 | Resilience | ❌ N/A | No external call; validating against `ITenantStore` was rejected (Design Choice 4, option B) |
| 7 | Distributed Locks | ❌ N/A | No shared state; the hint holds none |
| 8 | Transactions | ❌ N/A | Sampling is non-transactional |
| 9 | Idempotency | ❌ N/A | The decision is a pure function of the trace id, the snapshot and the hint |
| 10 | Multi-Tenancy | ✅ Phases 1-3 | The subject: the tenant read before the server span from the tenancy options, gated by `AddEncinaTenancyAspNetCore`, and the resolved tenant on the finished span |
| 11 | Module Isolation | ❌ N/A | Sampling operates on the tenant and the request, not on a module |
| 12 | Audit Trail | ❌ N/A | Infrastructure configuration, not a security-relevant state change; the trust limits of a client-supplied hint are documented instead (Design Choice 8) |

---

## Prerequisites & Dependencies

### Required Prerequisites

| Prerequisite | Status | Notes |
|-------------|--------|-------|
| #183 trace sampling (`EncinaSampler`, `SamplingConfiguration`, the `SetSampler` factory in `WithEncina`) | Open; plan merged, code not on `main` | Phase 2 builds on its phase 3. Its pending Dilemmas stay dependencies: public names and namespace (its register row C8), the failure mode of invalid configuration (C2) and whether `Update` exists (Design Choice 7); this plan adapts to the maintainer's answers |
| #5077 per-tenant sampling rates (`TenantSamplingRule`, `TenantRules`, the lookup and the combination rule) | Open; plan merged (PR #5082), code not on `main` | Phase 2 builds on its phases 2 and 3 and on its register rows C3 and C5 (the internal sampler overload and the 7013 parameters, both Settled there). Its Design Choice 1 (the combination rule) decides what a client-chosen hint can do (Design Choice 8 here): under "the lower of the two" it can only lower, so a client can name a rate-0 tenant and evade tracing; under "the tenant rate overrides" it can also raise its own sampling; ask both together. Its Design Choice 4 (exact match, bounds, the 128 characters of register row C4 here) and register row C9 (names) are also dependencies |
| #2676 tenant telemetry helper (`TenantTelemetry.SetTenantTag`, `ValueFor`) | Open; plan merged, code not on `main` | Phase 3 only for the tag; its key and value Dilemmas (the key `encina.tenant_id`, verbatim or hashed value) apply: if the value is hashed, C1 writes the hashed value and the hint goes through the same `ValueFor` transformation before the rule lookup (register row C11), because #5077 keys its rules by the tag value; if that cannot be done this plan is revisited |
| ADR-054 accepted | On `main` | D2, D4 and settled point 7 |

### Recommended (Not Blocking)

| Dependency | Issue | Notes |
|-----------|-------|-------|
| Observability guide | #906 | Owns the tenant cardinality paragraph that the sampling guide links |
| Meter rename and wildcard subscription | #2677 | Replaces the explicit `AddMeter("Encina.OpenTelemetry")` line of #183 |
| `AllowedHosts` or gateway host filtering guidance | the sampling guide (D1) | Subdomain rules are only as trustworthy as the host names the application accepts |

---

## Next Steps

1. Link this plan from #5099 and ask the maintainer to answer Design Choices 1, 5 and 8 and register row C5 when work starts (rows C4 and C11 follow #5077 Design Choice 4 and #2676 Design Choice 3 and are not asked here), together with #5077 Design Choice 1 (the two answers interact, Design Choice 8: a client-supplied value may select any configured tenant's rate, including 0); the choices of #183, #5077 and #2676 named in "Prerequisites and Dependencies" are asked in their own plans.
2. Implement H1a and H1b first: they depend on none of the three prerequisites and give a host the shared reader (with the #5143 fix) and the hint source before the sampler exists. Implement H2 once #183 phase 3 and #5077 phases 2 and 3 are on `main`, H3 once #2676 phase 1 is, then D1.
3. Claim-based tenants are not covered by this plan. If the maintainer wants them, open a separate spike for a late decision after the middleware (un-record the started server span, Design Choice 2); it needs proof that the SDK honors the flag change and an ADR-054 addendum, and it does not change the tenant rule types.

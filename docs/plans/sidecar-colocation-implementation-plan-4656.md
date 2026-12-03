# Implementation Plan: Aspire co-location of the Encina sidecar (`WithEncinaSidecar`), sidecar response caching and forwarded-request audit

> **Issue**: [#4656](https://github.com/dlrivada/Encina/issues/4656)
> **Type**: Feature
> **Complexity**: High (11 phases, 10 pull requests numbered 1 to 10 of 14, 9, 13, 9, 14, 13, 10, 7, 5 and 7 files; merge order 1, 2, 8, 3, 4, 10, 5, 6, 9, 7)
> **Estimated Scope**: ~900 lines of production code + ~2,300 lines of tests
> **Family**: Aspire (aspire-2): #391 (the sidecar, whose code this plan extends), #421 (the processor model and the Compose and Kubernetes customizers that `WithEncinaSidecar` reuses), #416 (the `Aspire.Hosting` pin), #387, #382, #424, #425. The image publication is the separate `[INFRA]` #4655 and is not part of this plan. Follow-ups found inside this feature belong inside this plan (AGENTS.md section 11, #4255): caching and audit are Parts B and C below, not new issues. **This plan owns the `Sidecar/` folder of `Encina.Aspire.Deployment` and `Encina.Aspire.Deployment.Kubernetes`, the `Caching/` and `Audit/` folders of `Encina.Sidecar`, and the ids 80357-80361 inside the `Sidecar` range that #391 registers.**

---

## Summary

The issue asks for three things: `WithEncinaSidecar` (the Encina sidecar in the same pod or network namespace as the application in the published manifests), caching of the sidecar's responses through `ICacheProvider`, and an audit entry for every forwarded request. State of `origin/main` (`e6d03e23d`, read after a fetch on 2026-12-01), verified by reading and by `git grep`:

| Item of the issue | Today | Owner of what remains |
|-------------------|-------|-----------------------|
| The sidecar itself | **No code exists.** `git grep -i sidecar origin/main -- src` finds only the words "sidecar" in the option comments of `src/Encina.NATS/EncinaNATSOptions.cs:25`, `src/Encina.Security.Secrets.HashiCorpVault/HashiCorpVaultOptions.cs:81` and `src/Encina/Validation/EndpointPolicy.cs:30`; `src/` has no `Encina.Sidecar`. The design is the plan of #391 (open) | #391; Parts B and C of this plan depend on its pull requests 1 to 4, and this plan's pull requests 4 and 6 also on its pull request 5 |
| `WithEncinaSidecar` and the publisher customizations | **No code exists** for the publishers either: `src/` has only `Encina.Aspire.Testing`; `Directory.Packages.props` pins `Aspire.Hosting.Testing` and `Aspire.Hosting.PostgreSQL` 13.6.5 and no `Aspire.Hosting.Docker`, `Aspire.Hosting.Kubernetes` or `Aspire.Hosting` entry of its own (#416 adds the `Aspire.Hosting` pin, #421 the Docker and Kubernetes pins). The processor model and the customizers are the plan of #421 (open) | **This plan** (Part A) on top of #421's pull requests 1 and 3 |
| Cached sidecar responses through `ICacheProvider` | `ICacheProvider` exists (`src/Encina.Caching/Abstractions/ICacheProvider.cs:43`) with seven providers (Memory, Hybrid, Redis, Valkey, Dragonfly, Garnet, KeyDB; Memcached is planned); the query path caches typed requests (`src/Encina.Caching/Behaviors/QueryCachingPipelineBehavior.cs`), nothing caches HTTP responses | **This plan** (Part B) |
| Audit entry of forwarded requests | `IOperationAuditStore.RecordAsync(OperationAuditEntry, CancellationToken)` exists (`src/Encina.Security.Audit/Abstractions/IOperationAuditStore.cs:50`); `OperationAuditEntry` has eight required members (`Id`, `CorrelationId`, `Action`, `EntityType`, `Outcome`, `TimestampUtc`, `StartedAtUtc`, `CompletedAtUtc`, `src/Encina.Security.Audit/OperationAuditEntry.cs:59-165`) | **This plan** (Part C) |
| Tenant context for the sidecar | `ITenantContext` does not exist (`git grep "interface ITenantContext" origin/main -- src` finds nothing); `ITenantProvider` is in `Encina.Tenancy` and `MultiTenancyMarker` is the in-process tenancy signal. The sidecar is a separate process with no `IRequestContext`: its tenancy signal is the optional `TenantHeader` of #391 (Design Choice 8 there), validated by its tenant middleware | Design Choice 6 here |
| The sidecar image | Not published; the `[INFRA]` issue #4655 owns that | #4655 |

Differences from the issue text: the issue says the publishers "write the pod or service co-location"; Aspire's publishers create one deployment or service per resource, so co-location here customizes the output of the publisher for the application resource (Design Choice 1) rather than adding a second resource to the model.

**Delivered**: Part A, in `Encina.Aspire.Deployment` (#421's stable package): `EncinaSidecarOptions`, `EncinaSidecarAnnotation`, `WithEncinaSidecar<T>(this IResourceBuilder<T>, Action<EncinaSidecarOptions>)` and the Docker Compose customization (the sidecar service shares the application's network namespace); in `Encina.Aspire.Deployment.Kubernetes` the pod customization (the sidecar container is added to the application's pod). Part B, in `Encina.Sidecar`: `SidecarCacheOptions`, `AddEncinaSidecarCaching`, a response cache middleware over `ICacheProvider` with tenant-qualified keys. Part C, in `Encina.Sidecar`: `SidecarAuditOptions`, `AddEncinaSidecarAudit`, an audit middleware that records one `OperationAuditEntry` per forwarded request, without values.

**Not in scope**: publishing the image (#4655); running the sidecar through co-location in Aspire run mode (Design Choice 2); Azure Container Apps (#2698); secrets and connection strings passed into the sidecar by the model (Design Choice 3); coalescing concurrent cache misses of one key (every miss forwards; the cost is bounded by the body cap of Design Choice 5); `Memcached` (planned provider, reached with no change when it exists because only `ICacheProvider` is used).

**Affected packages**: `Encina.Aspire.Deployment` and `Encina.Aspire.Deployment.Kubernetes` (new in #421), `Encina.Sidecar` and `Encina.Sidecar.Host` (new in #391).

**Provider category**: Caching (8) for Part B, consistently through `ICacheProvider` with no provider-specific code (AGENTS.md section 5); the audit store is a database abstraction consumed through `IOperationAuditStore` with no provider-specific code; Part A is the Cloud category's local, emulator-free targets (Compose and Kubernetes), as in #421.

**Scope check (SPEC-000 section 6, DEC-009)**: all three parts run locally (containers, a local cluster, a local cache); no cloud service is needed, so the issue is in 1.0 scope.

---

## Design Choices

<details>
<summary><strong>1. Co-location mechanism (Dilemma D1, from the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A publisher customization: `WithEncinaSidecar` records an annotation on the application resource; the Compose customizer (`PublishAsDockerComposeService`) adds the sidecar service with `network_mode: service:<app>` and the Kubernetes customizer (`PublishAsKubernetesService`) adds the sidecar container to the application's pod spec, reusing #421's processor model** | Manifests stay generated and consistent with #421; one call in the AppHost | Bound to the publishers' API (Kubernetes is a preview, #421 D1); the members this needs (Compose network mode, the pod's container list, a way to add a service to the compose file) are confirmed against the Aspire XML before coding: they are not in the local NuGet cache, and #421 confirmed only `Deploy`, `Restart`, `StopGracePeriod`, `Healthcheck`, `Volumes`, `Environment` and `Labels` for Compose |
| **B) Documented manual manifests (a Kubernetes pod example and a Compose example in the guide), no code** | No dependence on publisher internals | Not generated; drifts from the application's own manifest; the acceptance item "a published manifest places the sidecar in the application's pod" is not met by code |

### Chosen Option: **A — a publisher customization** (recommended, pending the maintainer)

### Rationale

Prerequisite before this Dilemma goes to the maintainer: read the `Aspire.Hosting.Docker` and `Aspire.Hosting.Kubernetes` 13.6.5 package XML. #421 verified the Kubernetes `KubernetesResource.Workload` and the Compose `Deploy`, `Restart`, `StopGracePeriod`, `Healthcheck`, `Volumes`, `Environment` and `Labels` members; it did not verify a Compose network mode on a service or adding a second service to the compose file from a per-resource `PublishAsDockerComposeService` callback, and the recommendation and the file count of pull request 1 depend on both. The first task of pull requests 1 and 2 repeats the check as a fallback only.

A wins when the manifests must stay generated and consistent with #421. B wins when the publishers cannot express a shared pod or network namespace without changes upstream: this is the issue's own scenario, and it is what the first task of pull requests 1 and 2 checks. When a needed member is missing, that pull request stops and reports, and the maintainer takes B for that publisher (the guide pages of Phase 10 are written either way).

**Class:** Dilemma

</details>

<details>
<summary><strong>2. The sidecar in the model: an annotation, not a container resource (Dilemma D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Annotation only: `EncinaSidecarAnnotation` on the application resource; nothing is added to the application model, nothing runs in run mode, and the publishers add the sidecar to their output** | No second resource to exclude from the publisher output; the acceptance item is about published manifests; run mode has no pod or network namespace to share | The dashboard does not show the sidecar in development |
| **B) A container resource (`AddContainer`) in the model, excluded from the publisher output and merged into the application's pod; run mode starts it as a container next to the application** | Visible in the dashboard and runnable in development | A second resource that the publishers must be told to skip; in run mode there is no shared pod, so the sidecar reaches the application through a host alias and behaves differently from the published form |

### Chosen Option: **A — annotation only, published output only** (recommended, pending the maintainer)

### Rationale

A wins because co-location is a deployment concern and the published form is what the issue measures; B wins when the maintainer wants to run the sidecar in the AppHost during development, accepting that run mode and publish mode differ. The annotation and the options are the same under both, so B is added later without changing the public API.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. What the co-location model carries (Dilemma D3)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The image reference (`Image` and `Tag` both required; the tag `latest` and an empty tag are rejected at AppHost build time, no default image because the registry is #4655's decision) and typed non-secret settings only: `ListenPort`, `TargetPort` (default: the target port of the application's `http` endpoint when the resource has one, otherwise an AppHost build error), `TenantHeader`, `HealthPath`; the generated environment uses the `Encina__Sidecar__*` names of #391's host. No free-form environment and no secret** | Nothing hidden; the manifest never holds a secret; the image is never a mutable tag | A cache connection string for the sidecar's Redis provider is supplied by the operator through the platform (a Kubernetes Secret, a Compose env file), documented in the guide |
| **B) Also a pass-through `WithEnvironment` for any name and value, and a default image name and tag from the package version** | A single call configures everything; matches how #391 documents the host | A free-form value can carry a password into the manifest as a literal; a default image name guesses a registry before #4655 decides it |

### Chosen Option: **A — typed, non-secret settings and an explicit image** (recommended, pending the maintainer)

### Rationale

A wins because AGENTS.md section 3 keeps secrets out of anything Encina prints or serializes, and a generated manifest is both; B wins when the maintainer prefers one call and accepts a free-form value (then a validator would reject names that look like secrets, which is a heuristic). The defaults of the stock sidecar (`ListenPort` 8081, `TargetHost` `127.0.0.1`) are #391's pending register (its D9): this plan writes `ListenPort` explicitly into the environment, so a change of that default does not move the generated manifest.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Where caching and audit live and in what order they run (Dilemma D4)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Folders `Caching/` and `Audit/` inside `Encina.Sidecar`, one fixed order in `MapEncinaSidecar`: audit (outermost, so it records the outcome of every request including limit and tenant denials and cache hits), limits, tenant gate, cache, resilience, forward; each part is off unless its `AddEncinaSidecar*` call is made** | Deterministic order, no registration-order trap, fewer packages and pull requests | `Encina.Sidecar` references `Encina.Caching` (which itself references `Microsoft.EntityFrameworkCore` and `Encina.DistributedLock`, read in `src/Encina.Caching/Encina.Caching.csproj`) and `Encina.Security.Audit`, so the library carries those dependencies although each feature is opt-in at run time |
| **B) Two satellite packages (`Encina.Sidecar.Caching`, `Encina.Sidecar.Audit`) that decorate `ISidecarProxy`, with an ordering hook added to `Encina.Sidecar`** | `Encina.Sidecar` stays light | A decorator order set by registration order is a trap (audit registered first would miss cache hits), so a public ordering mechanism is new API; two more packages, manifests and README files |

### Chosen Option: **A — folders in `Encina.Sidecar` with a fixed order** (recommended, pending the maintainer)

### Rationale

A wins because the order is part of the correctness (audit outside the cache, tenant gate before the cache) and the stock image carries the caching dependencies (Design Choice 10); B wins when the weight of the EF Core and lock dependencies in a custom sidecar host matters more than the extra API surface. Under B the same middleware classes move to the satellites and the ordering hook is the one extra file of its own pull request.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Which responses are cacheable (Dilemma D5)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Strict: only `GET` with status 200, only when the origin sends explicit freshness (`s-maxage` or `max-age`, capped by `MaxTtl`, default 5 minutes), never when the request carries `Authorization`, `Proxy-Authorization` or `Cookie`, never when the request carries `Cache-Control: no-cache` or `no-store` (no read and no write, RFC 9111 section 5.2.1) or `Pragma: no-cache`, never when the response has `Set-Cookie`, `no-store`, `private`, `no-cache`, `must-revalidate`, `proxy-revalidate` or a `Vary` other than `Accept-Encoding` (a response that requires validation is never stored, so a stale entry is never served without revalidation, which the sidecar does not do), body capped at `MaxBodyBytes` (default 1 MiB, larger responses are forwarded and not stored)** | A cached response can never be a personalised one; the origin stays in control of freshness | An origin that sends no `Cache-Control` is never cached |
| **B) A plus a configured `DefaultTtl` (default 30 seconds) applied when the origin says nothing** | Caches origins that do not send headers | Caches responses the origin did not mark cacheable (a stale price, a revoked item) |
| **C) A, and credentialed requests cached per credential (the key includes a digest of the `Authorization` value)** | Caches per-user reads | A digest of a credential in a key is pseudonymous personal data in a shared store (the reasoning of `CacheKeyRedactor`, `src/Encina.Caching/KeyGeneration/CacheKeyRedactor.cs`) and a credential change leaves orphan entries |

### Chosen Option: **A — strict eligibility** (recommended, pending the maintainer)

### Rationale

A wins because the sidecar cannot see the application's data model, so only what the origin declares cacheable is safe; B wins for origins that cannot be changed and serve public content; C wins only for authenticated read-heavy APIs, accepting the key rule. All three keep the tenant rule of Design Choice 6, which does not depend on this choice.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Cached responses never cross tenants</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The key is `{prefix}:a:{application}:t:{tenant}:{digest}`. `{application}` is the required `SidecarCacheOptions.ApplicationName` (no default: a blank value stops the start), escaped like the tenant, so two co-located sidecars (every one targets `127.0.0.1` and has the same default prefix) that share one Redis never serve each other's responses; Part A writes the application resource's name into `Encina__Sidecar__Cache__ApplicationName`. `{tenant}` is the value the tenant middleware validated (published in `HttpContext.Items` under the key owned by Design Choice 11, never read again from the header), escaped with the same two replacements as `CacheKeyRedactor.EscapeSegment` (`%` to `%25`, `:` to `%3A`, `src/Encina.Caching/KeyGeneration/CacheKeyRedactor.cs:64`), so two different tenants (or applications) can never produce one segment. `{digest}` is the lowercase hexadecimal SHA-256 of the three fields, each written as a 4-byte big-endian length followed by its UTF-8 bytes (method, path and query, `Accept-Encoding`), never a plain concatenation: with plain concatenation `/a?x=1g` with `zip` and `/a?x=1` with `gzip` would share a key and an attacker could store a response under a victim's key. The digest is 64 characters with no `:`, so the triple (application, tenant, request) maps to one key. With the tenant gate off the segment is the reserved `default`; with the gate on, a validated tenant equal to `default` (ordinal, ignoring case) and a missing validated tenant bypass the cache (no read, no write), the same fail-closed bypass as `TenantAllowsCache` (`QueryCachingPipelineBehavior.cs:143`)** | Injective per tenant; one instance with the gate on and another with it off sharing a cache cannot collide; the bypass costs only the cache | A tenant named `default` is never cached |
| **B) One key per request, shared by every tenant** | Highest hit rate | A tenant could read another tenant's response; the issue's acceptance criterion forbids it |

### Chosen Option: **A — tenant-qualified, injective keys with a bypass**

### Rationale

The acceptance criterion of #4656 ("Cached sidecar responses never cross tenants") and AGENTS.md section 3 (gates fail closed when context is missing) leave exactly one option. The tenant segment, the application segment, the length-prefixed digest and the bypass are the same under every option of every Dilemma: D5 option C only appends a further segment (a credential digest) after them, which cannot make two distinct (application, tenant, request) triples share a key. No tenant or key value is logged (Design Choice 9). An injectivity property test (Phase 3) covers the application, tenant and request parts together.

**Class:** Settled
**Settled by:** Issue #4656 acceptance criteria; AGENTS.md section 3 (security gates fail closed); `src/Encina.Caching/Behaviors/QueryCachingPipelineBehavior.cs:143` (the tenant bypass precedent)

</details>

<details>
<summary><strong>7. What an audit entry says about a forwarded request (Dilemma D7)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Minimal: `Action` is the normalized method (`Get`, `Post`, ..., `Other`), `EntityType` is `SidecarRoute`, `EntityId` is the configured ambassador route name or null for the sidecar's own target, `Outcome` and `ErrorMessage` (an error code, never a message) come from the result, `TenantId` only when the tenant gate validated it, `Metadata` holds only `status_class` (`2xx`...`5xx`), `cache` (`hit`, `miss`, `bypass`, `off`) and `method`; no path, query, header value, body, remote address or user agent; `UserId` is null because the sidecar does not authenticate** | Nothing personal; every field is a bounded set or a configured name | Forensics cannot say which URL was called |
| **B) A plus the route template or path, the remote address and the user agent (the entry has `IpAddress` and `UserAgent`)** | Useful for incident analysis | The path can carry identifiers and the address is personal data; neither is validated by the sidecar |

### Chosen Option: **A — minimal entries** (recommended, pending the maintainer)

### Rationale

A wins because the issue requires entries "without values or tenant leakage" and the sidecar cannot tell which parts of a path are identifiers; B wins in regulated environments that need the call detail and accept storing the address and the path under their retention policy (the application can then audit the same call itself with the path it understands). The required fields are filled as follows under both: `Id` a new `Guid`, `CorrelationId` the trace id of `Activity.Current` (which ASP.NET Core takes from the incoming W3C `traceparent` header, so it is caller-supplied but constrained to a 32-character hexadecimal trace id; no other request header is read) or a new `Guid` text, the three timestamps from `TimeProvider` (`TimestampUtc` equals the completion time).

**Class:** Dilemma

</details>

<details>
<summary><strong>8. When the audit write fails (Dilemma D8)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The entry is written after the response is complete (`Response.CompleteAsync()` first, so the client is not delayed), with its own bounded token (`WriteTimeout`, default 5 seconds, linked to application shutdown and never to the client's abort, which would drop evidence of a request the caller abandoned); a `Left` or a timeout is counted and logged by code (`encina.sidecar.audit_failed`) and the request is unaffected; an audit gap is visible in the counter and the log** | Simple; the store's own documentation allows it for a completed operation (`IOperationAuditStore.cs:36-49`) | A request can complete with no audit entry during a store outage |
| **B) A: and after a failed write the sidecar denies every new request with `encina.sidecar.audit_failed` until a write succeeds (a probe write per request, one at a time); the exposure is the requests already admitted when the first write fails: they can all finish forwarding and fail their own writes before the gate closes, so the number of unaudited requests is bounded by the concurrency in flight (Kestrel's connection limit and the sidecar's own limits), not by one** | New requests are denied once the gate closes, so the gap is limited to the in-flight ones; fails closed as compliance gates do | An audit store outage becomes a sidecar outage; the denial is state in a singleton |
| **C) Enqueue first: after `Response.CompleteAsync()` every entry is put on a bounded in-memory queue (1,000 entries) with no store call in the request, so a hanging store never holds request handlers; a hosted service drains the queue with 3 attempts (each bounded by `WriteTimeout`) and exponential backoff, keeping the entry's `Id` across attempts (a write that timed out but succeeded can come back from a store as a duplicate and is then counted as dropped); an entry that exhausts the attempts, an entry refused by a full queue and the entries still queued at process stop are counted and logged by code (EventId 80361, claimed with this plan)** | A short store outage loses nothing; no request is denied | Entries are lost on a long outage or a crash; a hosted service, a queue and their tests are new code; an outbox-backed write (an Encina outbox over a database) would be stronger and needs a database of its own, which a sidecar does not have |

### Chosen Option: **C — bounded retry** (recommended, pending the maintainer)

### Rationale

Deviation from acceptance criterion 3 ("every forwarded request produces an audit entry"), for the maintainer to see: under A the criterion holds only while the store is up, under C only while the store is up or recovers within the retries and the queue does not overflow, and B holds it for every request admitted after the first failed write, not for the requests already in flight when it failed (at the price of stopping traffic during an outage); no option holds it strictly for in-flight requests. The audit write is not a gate (AGENTS.md section 3 requires gates to fail closed; the write happens after the response is complete), and `IOperationAuditStore.cs:44-48` allows a caller that audits a completed operation to log the failure and carry on, so A and C comply; a failure is never silent because it is counted and logged by code. C is recommended because it narrows the gap at a small cost; A wins where simplicity matters more; B wins where the audit is evidence the operator must have (the reference application's health-data setting) and an outage of the store may stop traffic. The hosted service catches per iteration, never lets an exception escape and resolves the store through `IServiceScopeFactory` for each write (AGENTS.md section 3, background loops). Cancellation of the caller's token is never a `Left`, and the entry is written even when the client aborted.

**Class:** Dilemma

</details>

<details>
<summary><strong>9. Telemetry of the new instruments (Dilemma D9)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Log messages carry error codes, integers and enumerations only; the new instruments (`encina.sidecar.cache`, `encina.sidecar.audit`) carry the tag `outcome` only, with no tenant tag; a cache key is never logged, not even redacted** | Nothing identifying can leak through telemetry; no cardinality limit to document | A hit rate per tenant cannot be seen |
| **B) As A, plus a `tenant` tag only when the tenant gate is on and only after the value passed validation (ADR-054 D4), as #391's `encina.sidecar.requests` counter does** | Per-tenant hit rate; consistent with #391 | The header is unauthenticated, so a spoofed value raises tag cardinality (#391 documents the same limit) |

### Chosen Option: **A — the `outcome` tag only** (recommended, pending the maintainer)

### Rationale

Both options comply with ADR-054 D4 and AGENTS.md section 3 (`EncinaError.Message`, keys, paths and header values never reach logs or tags; errors by code); the log rule is the same under both. A wins because it needs no cardinality limit; B wins where a per-tenant hit rate is wanted and consistency with #391's counter matters.

**Class:** Dilemma

</details>

<details>
<summary><strong>10. Which cache providers the stock image carries (Dilemma D10)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Memory (pod-local, the default) and Redis (selected with `Encina:Sidecar:Cache:Provider`); the Redis-protocol servers (Valkey, Dragonfly, Garnet, KeyDB) are reached through the Redis provider, and any other provider through a custom host that registers its own `ICacheProvider` (the middleware depends only on the interface)** | A small image; the two shapes that matter (local and shared) | The Hybrid and the dedicated Valkey, Dragonfly, Garnet and KeyDB packages are not in the stock image |
| **B) All seven existing providers, chosen by the same setting** | Every provider of the category works with no custom host | Seven provider packages and their options in the image; Hybrid needs an L2 configuration of its own |

### Chosen Option: **A — Memory and Redis in the stock image** (recommended, pending the maintainer)

### Rationale

A wins because the feature is provider-agnostic by construction and the image should stay small; B wins when the maintainer wants the 1.0 promise "every cache provider" to hold with the stock image and not only with a custom host. The Redis provider keeps its own options type (`RedisCacheOptions`, `src/Encina.Caching.Redis/RedisCacheProvider.cs:315`); the connection string stays in that type and is supplied by the platform, never written by Part A. The selection, the `Memory` and `Redis` project references and the `AddEncinaSidecarCaching` call in `Program.cs` are pull request 9 (Phase 12).

**Class:** Dilemma

</details>

<details>
<summary><strong>11. Shared request state: who writes what (Dilemma D13)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One internal holder, `SidecarItemKeys` (pull request 8), names the `HttpContext.Items` keys: `ValidatedTenant` (written by `SidecarTenantMiddleware` only after the value passed validation, edited in pull request 8; #391's version does not publish it), `ErrorCode` (written by the limits middleware, the tenant middleware, the resilience middleware and `MapEncinaSidecar`'s mapping of the forwarder's `Left`, each edited in pull request 8) and `CacheOutcome` (written by `SidecarCacheMiddleware`, pull request 4); the readers (cache key, audit factory) read only those keys** | One owner for each key; no reader trusts a header | Pull request 8 edits four #391 files |
| **B) A typed request-state object (`SidecarRequestState`, set into `HttpContext.Features` by the first middleware) that the same four writers fill and the readers read** | Type-safe, no string keys | A feature object created by the outermost middleware that may be absent (audit off), so the cache and the gates must tolerate a missing object |
| **C) Each reader re-derives the value from the request** | No shared state | The tenant would be re-read from the unvalidated header, which Design Choice 6 forbids |

### Chosen Option: **A — a named holder with named writers** (recommended, pending the maintainer)

### Rationale

Design Choice 6 requires the tenant to come from the validated value (this excludes C), and the audit entry needs the error codes of the gates, which only the writers know. A and B both comply: A wins for the smaller change (one key holder, the writers add three assignments); B wins where string keys are unwelcome. Under B the file `SidecarItemKeys.cs` becomes `SidecarRequestState.cs` and no count changes.

**Class:** Dilemma

</details>

<details>
<summary><strong>12. EventId packing against #391's ambassador (D11, Settled)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Pull requests 4 and 6 wait for #391's pull request 5 (the ambassador, ids 80355-80356, which waits for #1233 and #607) so 80357-80361 follow 80356 with no gap** | Packed sequentially as the rule asks | Parts B and C wait for two unrelated plans |
| **B) Do not wait: #391's plan is amended so the ambassador takes the ids after this plan's (80362-80363), and this plan's pull requests need only #391's pull requests 1 to 4** | Parts B and C are independent of #1233 and #607 | The amendment is its own plan-amendment pull request on #391's plan (it states the ids at several places: the Summary, Phase 2 and the Event ID Allocation table, the 80357-80399 "spare" wording and the pull request 5 row), opened separately by the orchestrator and not one of this plan's 10 pull requests; it is an edit to a merged plan, and declared ids are not contiguous until the ambassador lands (80351-80356 are declared by #391's own pull requests 3 to 5 in order anyway) |

### Chosen Option: **A — pull requests 4 and 6 wait for #391's pull request 5**

### Rationale

AGENTS.md section 7 requires EventIds to be packed sequentially and forbids sparse allocation. A uses every id from 80350 without a gap. B would leave 80355-80356 unused until the ambassador is renumbered past this plan's ids, an internal gap that a contiguous outer range does not cure, so only A complies. The wait of pull requests 4 and 6 for #391's pull request 5 (which itself waits for #1233 and #607) is only ordering. Ids are re-verified against `docs/engineering/eventid-block-registry.md` when each pull request is briefed.

**Class:** Settled
**Settled by:** AGENTS.md section 7 (pack EventIds sequentially, never sparse allocations)

</details>

<details>
<summary><strong>13. Audit store of the stock image (Dilemma D12)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The stock image has no audit store: `Encina:Sidecar:Audit:Enabled` is not offered by it, because `AddEncinaSidecarAudit` stops the start without an `IOperationAuditStore`; audit is used with a custom host that registers the application's store (any of the 10 database providers)** | The image stays small and provider-neutral; no database client or credentials in it | Audit is not available with the stock image alone |
| **B) The image also carries one or more database audit stores chosen by configuration** | Audit works with the stock image | A database client and a connection secret in the image, and a choice among 10 providers the image would have to carry |

### Chosen Option: **A — caching only in the stock image** (recommended, pending the maintainer)

### Rationale

A wins because the audit store is application infrastructure; B wins when the maintainer wants every acceptance criterion reachable with the image from #4655 and accepts the provider set it needs. The guide of pull request 7 documents the custom host.

**Class:** Dilemma

</details>

---

## Implementation Phases

### Phase 1: Co-location model and the Docker Compose customization (pull request 1)

> **Goal**: `WithEncinaSidecar` validates its options and a Compose publish places the sidecar in the application's network namespace.

<details>
<summary>Tasks</summary>

1. Task 0 (before coding, in this pull request): read `Aspire.Hosting.Docker` 13.6.5's XML for the Compose network mode of a service and for adding a service to the compose file, and the mechanism #421 uses (`PublishAsDockerComposeService`); when a member is missing, stop and report (Design Choice 1).
2. `src/Encina.Aspire.Deployment/Sidecar/EncinaSidecarOptions.cs` (public sealed): `Image`, `Tag` (both required), `ListenPort` (default 8081, 1 to 65535), `TargetPort` (`int?`, default null: the application's `http` endpoint target port), `TenantHeader` (`string?`, a valid HTTP token), `HealthPath` (`string?`, default null: no probe, as #421's probe paths); an internal `Validate(...)` throwing `InvalidOperationException` that names the property (never a value that could be a credential); `latest` and a blank tag are rejected.
3. `Sidecar/EncinaSidecarAnnotation.cs` (public sealed, `IResourceAnnotation`, public constructor taking the validated options) and `Sidecar/EncinaSidecarBuilderExtensions.cs`: `WithEncinaSidecar<T>(this IResourceBuilder<T> builder, Action<EncinaSidecarOptions> configure) where T : IComputeResource, IResourceWithEndpoints` (the action is required because the image is required); a second call on the same resource throws, like `WithEncinaProcessor` of #421; registers the Compose callback through `PublishAsDockerComposeService`.
4. `Sidecar/EncinaSidecarEnvironment.cs` (internal static): builds the generated environment, only `Encina__Sidecar__ListenPort`, `Encina__Sidecar__TargetHost` (`127.0.0.1`: the application is in the same namespace), `Encina__Sidecar__TargetPort`, `Encina__Sidecar__Cache__ApplicationName` (the application resource's name, the required application segment of Design Choice 6) and, when set, `Encina__Sidecar__TenantHeader` and `Encina__Sidecar__HealthPath` (so the path the Kubernetes probe uses is the path the host serves). The class is `internal`, and `Encina.Aspire.Deployment.Kubernetes` calls it: `src/Encina.Aspire.Deployment/Encina.Aspire.Deployment.csproj` gains `InternalsVisibleTo` for `Encina.Aspire.Deployment.Kubernetes` (one project-file edit in pull request 1, which already edits that package; the Kubernetes pull request 2 only calls it).
5. `Compose/ComposeSidecarCustomizer.cs` (internal static): adds the sidecar service (`image`, `network_mode: service:<application service name>`, `restart: unless-stopped`, `depends_on` the application, the environment of task 4), and moves the published `ListenPort` to the application service because a service in another service's network namespace publishes no ports of its own.
6. Tests: unit (every validation rule, the second call, the environment, a Compose publish into a temporary directory with a Verify snapshot, and the case with no Compose environment); guard; a contract test in `Encina.ContractTests` that binds the generated environment (including a non-default `HealthPath` and a `TenantHeader`) into the real `SidecarOptions` of #391 (so a rename of a setting fails here, the parity idea of #440) with the `Encina.Sidecar` reference added to `Encina.ContractTests.csproj`; `PublicAPI.Unshipped.txt` and the manifest through `mechanical-fixer`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT:
- Issue #4656, plan docs/plans/sidecar-colocation-implementation-plan-4656.md. D1 to D3, D5, D7, D8 and D10 are recommended, pending the maintainer: follow the Maintainer Decisions section if it exists.
- Needs the merged code of #421 (pull request 2: the package, the processor model and the Compose customizer technique, and the `Encina.ContractTests.csproj` reference) and of #391 pull request 1 (SidecarOptions, for the contract test). Neither exists on main when this plan is written.

TASK:
Create EncinaSidecarOptions, EncinaSidecarAnnotation, WithEncinaSidecar, the environment builder and the Compose customizer with their tests.

KEY RULES:
- Image and Tag are required; latest and blank are rejected; no free-form environment and no secret in the model or in the output.
- Validation throws InvalidOperationException naming the property only; this package creates no EncinaError (an AppHost has no Encina runtime).
- Deterministic output; Docker is not required for the unit tests.
- Confirm every Aspire.Hosting.Docker member in its XML before using it; stop and report if one is missing.

REFERENCE FILES:
- docs/plans/aspire-deployment-implementation-plan-421.md (Phases 1 and 2)
- docs/plans/sidecar-ambassador-implementation-plan-391.md (Phase 1: options and the host configuration names)
- .github/coverage-manifest/Encina.Aspire.Testing.json
```

</details>

---

### Phase 2: The Kubernetes customization (pull request 2)

> **Goal**: A Kubernetes publish adds the sidecar container to the application's pod.

<details>
<summary>Tasks</summary>

1. Task 0: read `Aspire.Hosting.Kubernetes` 13.6.5-preview.1's XML for the pod's container list (`KubernetesResource.Workload`, `Deployment.Spec.Template.Spec.Containers`, `ContainerV1`, `EnvVarV1`, `ContainerPortV1`, `ProbeV1`); stop and report when the pod's container list is not reachable (Design Choice 1).
2. `src/Encina.Aspire.Deployment.Kubernetes/Sidecar/KubernetesSidecarCustomizer.cs` (internal static): adds a container named `encina-sidecar` with the image, the environment of `EncinaSidecarEnvironment` as literal values, the container port, and a readiness probe on `HealthPath` only when it is set (no probe by default); no resource requests, no security context (the platform's defaults, documented).
3. `Sidecar/EncinaSidecarKubernetesExtensions.cs`: `WithEncinaSidecarKubernetes<T>(this IResourceBuilder<T>)` (public, the Kubernetes counterpart of #421's `WithEncinaProcessorKubernetes`) registers the callback through `PublishAsKubernetesService` and requires the annotation of Phase 1 (an `InvalidOperationException` when it is missing).
4. Tests: unit and Verify snapshot over `AddKubernetesEnvironment` published to a temporary directory (the Deployment holds two containers; no probe by default; no Secret or literal secret in the output); guard; an integration test (`Category=Integration`) that validates the generated Deployment with `kubectl apply --dry-run=client` when `kubectl` is on the path and is skipped with a visible reason otherwise (a local cluster is the maintainer's manual check, never a CI requirement); `Encina.IntegrationTests.csproj` reference edit when #421's pull request 4 has not added it; manifest and `PublicAPI.Unshipped.txt` through `mechanical-fixer`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT:
- Issue #4656, Phase 2 (pull request 2). Phase 1 and #421 pull request 3 (the Kubernetes package) are merged. D1 and D2 are recommended, pending the maintainer.

TASK:
Add the Kubernetes sidecar customizer and its tests.

KEY RULES:
- The sidecar is a container of the application's pod, never a second Deployment.
- No probe unless HealthPath is set; no literal secret, no connection string, no free-form environment.
- Confirm every Aspire.Hosting.Kubernetes type in its XML before coding (a preview package: #421 D1).

REFERENCE FILES:
- docs/plans/aspire-deployment-implementation-plan-421.md (Phase 3)
- src/Encina.Aspire.Deployment (Phase 1 of this plan)
```

</details>

---

### Phase 3: Cache options, key and registration (pull request 3)

> **Goal**: The cache settings, the injective tenant-qualified key and the opt-in registration exist and are tested; nothing is wired into the request path yet.

<details>
<summary>Tasks</summary>

1. `src/Encina.Sidecar/Encina.Sidecar.csproj` edit: `ProjectReference` to `Encina.Caching` (a dependency decision recorded in Design Choice 4).
2. `Caching/SidecarCacheOptions.cs` (public sealed): `ApplicationName` (required, no default; Design Choice 6), `KeyPrefix` (default `encina-sidecar`, a first segment different from the `sm` default of `CachingOptions.KeyPrefix`, `src/Encina.Caching/Configuration/CachingOptions.cs:54`, so the two uses of a shared cache cannot collide), `MaxTtl` (default 5 minutes), `MaxBodyBytes` (default 1 MiB), `OperationTimeout` (default 250 milliseconds: a slow cache is a miss, never a delay), `AllowedMethods` is not an option (`GET` only).
3. `Caching/SidecarCacheOptionsValidator.cs` (internal, `IValidateOptions<SidecarCacheOptions>`): positive values, a non-blank `ApplicationName`, a `KeyPrefix` with no `:` and no whitespace.
4. `Caching/SidecarCacheKey.cs` (internal static): `Build(string prefix, string application, string? validatedTenant, bool tenantGateOn, HttpRequest request)` (the tenant is a parameter, so this pull request does not depend on pull request 8) returns the key of Design Choice 6 (the digest is SHA-256 over method, path and query and `Accept-Encoding`, each as a 4-byte big-endian length plus UTF-8 bytes) or a bypass result for a missing validated tenant (gate on), the reserved `default` value, a credentialed request (`Authorization`, `Proxy-Authorization`, `Cookie`) or a request with `Cache-Control: no-cache` or `no-store` or `Pragma: no-cache` (no read, no write; Design Choice 5); eligibility of the request part lives here, the response part in Phase 4.
5. `ServiceCollectionExtensions.AddEncinaSidecarCaching(this IServiceCollection, Action<SidecarCacheOptions>? configure = null)`: options through `IOptions<T>` with `ValidateOnStart`, `TryAddEnumerable` of the validator, and a start check (an `IValidateOptions` with `IServiceProviderIsService`) that fails when no `ICacheProvider` is registered; the middleware is added in Phase 4.
6. Tests: unit (defaults, validator, every bypass reason including request `no-cache`, `no-store` and `Pragma: no-cache`, key shape); a FsCheck property test (two different (application, tenant, method, path and query, `Accept-Encoding`) tuples never produce one key, including the boundary pair `/a?x=1g` with `zip` and `/a?x=1` with `gzip`; a tenant or application containing `:` or `%` cannot forge another's segment); guard (null request, null prefix, blank prefix); a DI test with `ValidateOnBuild` and `ValidateScopes`; `Encina.PropertyTests.csproj` reference edit; PublicAPI and manifest through `mechanical-fixer`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT:
- Issue #4656, Phase 3 (pull request 3). #391 pull requests 1 to 4 are merged (Encina.Sidecar exists with limits, tenant middleware, resilience and diagnostics). D4, D5 and D10 are recommended, pending the maintainer; Design Choice 6 is Settled.

TASK:
Add the cache options, validator, key builder and AddEncinaSidecarCaching with unit, property, guard and DI tests.

KEY RULES:
- Key is prefix:a:{application}:t:{tenant}:{digest}; application and tenant are escaped with % -> %25 and : -> %3A; the digest is SHA-256 hex over length-prefixed fields (never plain concatenation); with the gate off the tenant segment is default; a gate-on tenant equal to default, or missing, bypasses.
- Requests with Authorization, Proxy-Authorization or Cookie bypass (no read, no write).
- IOptions<T>, TryAdd registrations, no scoped service in a singleton.

REFERENCE FILES:
- src/Encina.Caching/KeyGeneration/CacheKeyRedactor.cs, DefaultCacheKeyGenerator.cs
- src/Encina.Caching/Behaviors/QueryCachingPipelineBehavior.cs
- src/Encina.Sidecar (#391)
```

</details>

---

### Phase 4: The response cache middleware (pull request 4)

> **Goal**: A strictly eligible `GET` response is stored and served through `ICacheProvider`; everything else flows unchanged.

<details>
<summary>Tasks</summary>

1. `Caching/SidecarCachedResponse.cs` (internal sealed record): `StatusCode`, a replay policy that makes a hit carry what a miss carried: the stored headers are the allowlist `Content-Type`, `Content-Encoding`, `Content-Language`, `ETag`, `Last-Modified`, `Vary` (only `Accept-Encoding` can be present, by eligibility), `Cache-Control` (replayed with `max-age` and `s-maxage` reduced by the entry's age, and an `Age` header added), and the CORS response headers `Access-Control-Allow-Origin`, `Access-Control-Allow-Credentials`, `Access-Control-Expose-Headers`; a response whose `Access-Control-Allow-Origin` is not `*` or that carries any other response header the policy cannot reproduce faithfully (anything outside the allowlist that is not hop-by-hop or a date or server-identity header) is not stored (counted as `Ineligible`), so a hit never loses a header that matters; `byte[] Body`.
2. `Caching/SidecarCacheMiddleware.cs` (internal, convention-based middleware; the `ICacheProvider`, options and `TimeProvider` come from the constructor, the per-request services from `InvokeAsync`): on a request that the key builder allows, `GetAsync` under `OperationTimeout` (a provider failure or a timeout is a miss and is logged as 80357, never a `Left`; an `OperationCanceledException` counts as a timeout miss only when the `OperationTimeout` source fired and the request's token is not cancelled, otherwise it propagates: the request was cancelled, which is not a miss and not an error); reads the validated tenant from `SidecarItemKeys.ValidatedTenant` (pull request 8) and publishes `SidecarItemKeys.CacheOutcome`; on a hit it writes the stored status, headers and body and does not forward; on a miss it forwards with the response body teed into a bounded buffer, and after the forward stores only an eligible response (Design Choice 5: status 200, explicit freshness, no `no-store`, `private`, `no-cache`, `must-revalidate`, `proxy-revalidate`, `Set-Cookie` or a `Vary` other than `Accept-Encoding`, a replayable header set per `SidecarCachedResponse`, body at most `MaxBodyBytes`) with the TTL from the origin capped by `MaxTtl`, `SetAsync` under `OperationTimeout` (a failure is 80358). Cancellation of the request is never a `Left` and never swallowed.
3. `SidecarEndpointRouteBuilderExtensions` edit: the middleware runs after the tenant middleware and before the resilience middleware when `AddEncinaSidecarCaching` was called.
4. `SidecarErrors` edit: `encina.sidecar.cache_failed` (`ErrorCategory.Internal`, rule R4 of ADR-062: a store failure; it is carried inside the middleware and logged by code, never returned to the client).
5. `Diagnostics/SidecarLog.cs` edit: 80357 cache lookup failed (Warning: error code), 80358 cache store failed (Warning: error code), 80359 response not cached (Debug: reason enumeration: `Ineligible`, `TooLarge`, `TenantBypass`). `docs/engineering/eventid-block-registry.md`: one row in the "Ids inside existing package ranges" table claiming 80357-80361 for this plan (the whole claim is recorded once, here). The ids follow Design Choice 12.
6. Tests: unit (hit, miss then store, every ineligibility, oversized body, provider throws, provider slow, timeout versus cancellation, tenant isolation with two tenants through one real `MemoryCacheProvider`, the reserved tenant, the `Vary`, `Set-Cookie`, response `no-cache` with `max-age` and `must-revalidate` cases, a header-parity test that a hit carries the same `Vary`, adjusted `Cache-Control`, `Age` and `Access-Control-Allow-Origin: *` as the miss that stored it, a variation test (`Accept-Encoding: gzip` and `identity` get separate entries and each replays its own `Content-Encoding`), and a response with an unreproducible header that is forwarded and not stored); guard edit; manifest through `mechanical-fixer`. The counter, the health probe and the cross-provider integration test are pull request 10 (Phase 14).

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT:
- Issue #4656, Phase 4 (pull request 4). Phases 3 and 13 and #391 pull request 5 (the ambassador, ids 80355-80356) are merged (Design Choice 12, Settled). D4 and D5 are recommended, pending the maintainer. EventIds 80357-80359 are claimed inside the Sidecar range 80350-80399 that #391 pull request 2 registers.

TASK:
Write the cache middleware, its wiring, the error code, the three log messages and the tests.

KEY RULES:
- Cache failures are misses: log by code, count, forward; cancellation is never caught as a failure.
- Nothing identifying (tenant, key, path, header) in logs or tags; no cache key in any log.
- Never cache a credentialed request, a Set-Cookie response, no-store or private; never cross tenants.
- Keep every method at cyclomatic complexity 8 or less (CRAP gate): split eligibility checks into small methods.

REFERENCE FILES:
- src/Encina.Caching/Behaviors/QueryCachingPipelineBehavior.cs
- src/Encina.Caching.Memory/MemoryCacheProvider.cs, src/Encina.Caching.Redis/RedisCacheProvider.cs
- docs/engineering/eventid-block-registry.md
```

</details>

---

### Phase 5: Audit entry and registration (pull request 5)

> **Goal**: The factory that builds a valid, value-free `OperationAuditEntry` and `AddEncinaSidecarAudit` exist and are tested.

<details>
<summary>Tasks</summary>

1. `src/Encina.Sidecar/Encina.Sidecar.csproj` edit: `ProjectReference` to `Encina.Security.Audit`.
2. `Audit/SidecarAuditOptions.cs` (public sealed): `WriteTimeout` (default 5 seconds, positive), `RequireStore` is not an option (a missing `IOperationAuditStore` is always a start error); `Audit/SidecarAuditOptionsValidator.cs` (internal, `IValidateOptions<SidecarAuditOptions>`: positive `WriteTimeout`; the `IOperationAuditStore` start check is a second internal class in the same file).
3. `Audit/SidecarAuditEntryFactory.cs` (internal static): `Create(SidecarAuditFacts facts, TimeProvider timeProvider)` fills the eight required members and the optional ones of Design Choice 7 (Option A): `Id` a new `Guid`, `CorrelationId` the trace id of `Activity.Current` (taken by ASP.NET Core from the incoming `traceparent` header) or a new `Guid` text, `Action` the method normalized to the nine standard methods plus `Other`, `EntityType` `SidecarRoute`, `EntityId` the configured route name, `Outcome` (`Success` for status below 400, `Failure` for a 4xx answer of the application, `Denied` for `Forbidden` and `InvalidRequest` results of the sidecar's own gates, `Error` for a 5xx answer or any other sidecar error), `ErrorMessage` an error code or the status class text (`http_4xx`, `http_5xx`), `TenantId` only from the validated value, `StartedAtUtc` and `CompletedAtUtc` from `TimeProvider`, `Metadata` as in Design Choice 7. `Audit/SidecarAuditFacts.cs` (internal record, its own file) carries those values so the factory has no `HttpContext` dependency; the middleware of Phase 6 fills it from `SidecarItemKeys` (Design Choice 11).
4. `ServiceCollectionExtensions.AddEncinaSidecarAudit(this IServiceCollection, Action<SidecarAuditOptions>? configure = null)`: options with `ValidateOnStart`, and a start check that fails when no `IOperationAuditStore` is registered (the store is supplied by whichever database provider package the application registers; the sidecar is provider-agnostic).
5. Tests: unit (the factory's every outcome mapping and every forbidden field absent: no path, no query, no address, no user agent, no payload, no hash); a contract test that builds a real `OperationAuditEntry` and checks the required members and that `Metadata` holds only the three keys; guard; DI test; PublicAPI and manifest through `mechanical-fixer`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT:
- Issue #4656, Phase 5 (pull request 5). #391 pull requests 1 to 4 are merged. D7 and D8 are recommended, pending the maintainer.

TASK:
Add the audit options, the entry factory and AddEncinaSidecarAudit with unit, contract, guard and DI tests.

KEY RULES:
- The entry fits OperationAuditEntry's required members (src/Encina.Security.Audit/OperationAuditEntry.cs:59-165); no value: no path, query, header, body, address, user agent or payload hash.
- TenantId only from the tenant middleware's validated value; CorrelationId is the Activity trace id (from traceparent) or a new Guid, no other header; time only from TimeProvider.
- ErrorMessage carries an error code or a status class, never a message.

REFERENCE FILES:
- src/Encina.Security.Audit/OperationAuditEntry.cs, Abstractions/IOperationAuditStore.cs
- src/Encina.Compliance.NIS2/NIS2CompliancePipelineBehavior.cs (an existing writer of OperationAuditEntry)
```

</details>

---

### Phase 6: The audit middleware (pull request 6)

> **Goal**: Every forwarded request produces one entry, outside the cache and the gates.

<details>
<summary>Tasks</summary>

1. `Audit/SidecarAuditMiddleware.cs` (internal, convention-based; `IOperationAuditStore` is resolved per request from `InvokeAsync` parameters because stores can be scoped, so no scoped service is held by the singleton middleware): records the start time, runs the rest of the pipeline, reads the validated tenant, the error code and the cache outcome from the `SidecarItemKeys` entries of Design Choice 11, calls `Response.CompleteAsync()`, then writes the entry under `WriteTimeout` with a token linked to application shutdown and never to the request's abort. A `Left` or a timeout is counted and logged (80360) and does not change the response (Design Choice 8). The request's cancellation does not drop the entry. With the recommended Option C no store call happens in the request: the entry is enqueued first, in `Audit/SidecarAuditWriteQueue.cs` (a bounded `Channel<OperationAuditEntry>`, 1,000 entries) drained by `Audit/SidecarAuditWriteService.cs` (a `BackgroundService` that catches per iteration, retries 3 times with exponential backoff, resolves the store through `IServiceScopeFactory` and uses `TimeProvider` for the backoff); 80361 is logged for an entry that is dropped (attempts exhausted or queue full).
2. `SidecarEndpointRouteBuilderExtensions` edit: audit is the outermost step when `AddEncinaSidecarAudit` was called.
3. `SidecarErrors` edit: `encina.sidecar.audit_failed` (`ErrorCategory.Internal`, rule R4: a store failure; logged by code, not returned).
4. `Diagnostics/SidecarLog.cs` edit: 80360 audit write failed (Error: error code), 80361 audit entry dropped (Error: error code, Option C only); `SidecarDiagnostics.cs` edit: counter `encina.sidecar.audit` with the tag `outcome` (`recorded`, `failed`, `dropped`). The registry claim of 80357-80361 was recorded in pull request 4.
5. Tests: unit (entry written for a success, a gate denial, a cache hit and an upstream 5xx; store `Left` and store timeout counted and the response untouched; client abort still writes; no scoped service captured; the queue retries, drops on overflow and on exhausted attempts, and the service survives a store exception, with a fake time provider); guard; manifest through `mechanical-fixer`. If the maintainer chooses D8 option B, this pull request adds `Audit/SidecarAuditCircuit.cs` (the denial state, one probe write at a time) instead of the queue and the service, with its tests.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT:
- Issue #4656, Phase 6 (pull request 6). Phase 5 is merged, and Phase 4 is merged or this pull request resolves the shared edits of SidecarEndpointRouteBuilderExtensions, SidecarLog and SidecarDiagnostics by rebasing. #391 pull request 5 (the ambassador, ids 80355-80356) is merged (Design Choice 12). D8 is recommended, pending the maintainer. EventId 80360 is claimed inside the Sidecar range.

TASK:
Write the audit middleware, its wiring, the error code, the log message, the counter and the tests.

KEY RULES:
- Order: audit outermost, then limits, tenant gate, cache, resilience, forward.
- Resolve the store per request; never hold a scoped service in the middleware.
- The write never uses the request's abort token; failures are counted and logged by code and never change the response (unless the maintainer chose D8 option B).

REFERENCE FILES:
- src/Encina.Sidecar (Phases 3 to 5)
- src/Encina.Security.Audit/Abstractions/IOperationAuditStore.cs
```

</details>

---

### Phase 7: Cross-Cutting Integration

> **Goal**: Evaluate the 12 functions.

<details>
<summary>Tasks</summary>

1. Caching (Part B), audit (Part C), multi-tenancy (Design Choice 6), structured logging and telemetry (Phase 8), validation (options validators and start checks), resilience (`OperationTimeout`, `WriteTimeout`), health (cache probe, Phase 14) are wired in Phases 3 to 6 and 14.
2. Fail closed: a missing or reserved tenant bypasses the cache, a credentialed request bypasses the cache, a missing `ICacheProvider` or `IOperationAuditStore` stops the start, an invalid co-location option stops the AppHost build.

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT:
- Issue #4656; Phases 1 to 6 exist.

TASK:
Check the matrix against the code and fix gaps; add no feature.

KEY RULES:
- Gates fail closed; no values in logs, tags or audit entries; no scoped service in a singleton.

REFERENCE FILES:
- AGENTS.md section 6
```

</details>

---

### Phase 8: Observability

> **Goal**: Logs and two counters, nothing identifying.

<details>
<summary>Tasks</summary>

1. Confirm ids 80357-80361 (80361 only with D8 option C) follow Design Choice 12 and stay inside 80350-80399, that the allocation and registry-agreement architecture tests pass, and that the new instruments are on the `Encina.Sidecar` meter that `Encina.OpenTelemetry` already subscribes (#391 pull request 4), so no change to `Encina.OpenTelemetry` is needed.
2. Part A adds no log class, `ActivitySource` or `Meter`: publishing runs inside the Aspire pipeline, as in #421.

</details>

<details>
<summary>Prompt for AI Agents — Phase 8</summary>

```text
CONTEXT:
- Issue #4656, Phase 8. Phases 4 and 6 created the logs and counters.

TASK:
Run the allocation and uniqueness architecture tests and fix any gap.

KEY RULES:
- No id outside 80350-80399; no sparse ids; no tag with a tenant, key, path or header value.

REFERENCE FILES:
- src/Encina/Diagnostics/EventIdRanges.cs
- tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs
```

</details>

---

### Phase 9: Testing

> **Goal**: Every flag reaches its target in the pull request that sets it.

<details>
<summary>Tasks</summary>

1. Unit, guard, DI, contract, property and integration tests are listed per phase. Load and benchmark: justification files in the documentation pull request (a thin middleware over the cache provider; the cost is the provider's). The audit integration test is not added: the feature consumes `IOperationAuditStore` and is not provider-dependent, each store has its own integration tests, and the middleware is tested with a fake store (a `.md` justification, since this is not a database feature).
2. **Per-file targets** (new files; no row exists on `origin/main` for any of them; each is reached by the pull request that creates it, with its test file in that same pull request; `n/a` is not used, every flag is a number):

   | File (pull request) | Unit | Guard | Contract | Property | Integration | Justification |
   |------|-----:|------:|---------:|---------:|------------:|---------------|
   | `EncinaSidecarOptions.cs` (1) | 95 | 0 | 0 | 0 | 0 | Every rule and default asserted; a property class with no guarded parameter |
   | `EncinaSidecarAnnotation.cs` (1) | 90 | 25 | 0 | 0 | 0 | Holds validated options; the guard test passes a null options object to the public constructor |
   | `EncinaSidecarBuilderExtensions.cs` (1) | 90 | 30 | 0 | 0 | 0 | Null builder and null action; the second-call and callback paths are unit |
   | `EncinaSidecarEnvironment.cs` (1) | 95 | 20 | 60 | 0 | 0 | The contract test binds the output into the real `SidecarOptions` and covers the file's lines; the guard flag passes a null options object |
   | `ComposeSidecarCustomizer.cs` (1) | 90 | 20 | 0 | 0 | 0 | Snapshot of the real publish output; the guard flag passes null arguments |
   | `KubernetesSidecarCustomizer.cs` (2) | 90 | 20 | 0 | 0 | 40 | Snapshot of the real Kubernetes output; the dry-run test drives the main path when `kubectl` is present (skipped otherwise, so the target is the share it can reach) |
   | `EncinaSidecarKubernetesExtensions.cs` (2) | 90 | 30 | 0 | 0 | 0 | Missing annotation and null builder |
   | `SidecarCacheOptions.cs` (3) | 95 | 0 | 0 | 0 | 0 | Defaults asserted; no guarded parameter |
   | `SidecarCacheOptionsValidator.cs` (3) | 95 | 25 | 0 | 0 | 0 | Each rule; null options |
   | `SidecarCacheKey.cs` (3) | 95 | 20 | 0 | 90 | 0 | Every bypass and the shape in unit tests; injectivity as a property; null request and prefix in guard |
   | `SidecarCachedResponse.cs` (4) | 0 | 0 | 0 | 0 | 0 | A record with no executable logic (generated members are not coverable lines); exercised through the middleware tests |
   | `SidecarCacheMiddleware.cs` (4; the integration target is reached in 10) | 90 | 25 | 0 | 0 | 0 in pull request 4, 70 from pull request 10 | Hits, misses and every ineligibility with a real `MemoryCacheProvider`; pull request 10's Redis run covers store and serve on a second provider; guard covers the constructor and `InvokeAsync` |
   | `SidecarAuditOptions.cs` (5) | 95 | 0 | 0 | 0 | 0 | Defaults asserted; no guarded parameter |
   | `SidecarAuditOptionsValidator.cs` (5) | 95 | 25 | 0 | 0 | 0 | Positive and non-positive timeout, store registered and missing; null options |
   | `SidecarAuditEntryFactory.cs` (5) | 95 | 20 | 70 | 0 | 0 | Every outcome mapping; the contract test pins the required members and the absence of values; guard passes null facts and a null time provider |
   | `SidecarAuditMiddleware.cs` (6) | 90 | 25 | 0 | 0 | 0 | Entry written for success, denial, hit and error; store failure and timeout; a fake store |
   | `SidecarItemKeys.cs` (8) | 100 | 0 | 0 | 0 | 0 | Constants read by the writers' tests; no parameters |
   | `SidecarAuditFacts.cs` (5) | 0 | 0 | 0 | 0 | 0 | A record with no executable logic (generated members are not coverable lines); exercised through the factory tests |
   | `SidecarAuditWriteQueue.cs`, `SidecarAuditWriteService.cs` (6, D8 option C) | 90 | 25 | 0 | 0 | 0 | Retry, overflow, exhausted attempts and a throwing store with a fake time provider; guard covers the constructors |
   | `ServiceCollectionExtensions.cs` of `Encina.Sidecar` (3, 5, 6; the `ICacheProvider` and `IOperationAuditStore` start checks are internal classes in the validator files of their own pull requests) | 95 (as #391 pull request 2 sets) | 90 (same) | 0 | 0 | 0 | The file is created by #391, so no manifest row exists on `origin/main` today; the plan keeps #391's numbers and its DI test covers the new registrations |
   | `SidecarEndpointRouteBuilderExtensions.cs` (4, 6, 8) | 95 (as #391 pull request 3 sets) | 90 (same) | 0 | 0 | 0 | Kept; the middleware order is asserted by a request through `TestHost` |
   | `SidecarErrors.cs` (4, 6) | 100 (as #391 pull request 1 sets) | 0 | 0 | 0 | 0 | Constants; kept |
   | `SidecarLog.cs`, `SidecarDiagnostics.cs` (4, 6, 10) | 90 (as #391 sets) | 0 | 0 | 0 | 0 | Generated and listener-tested; kept |
   | `SidecarHealthCheck.cs` (10) | 95 (as #391 pull request 3 sets) | 85 (same) | 0 | 0 | 0 | The cache probe adds a branch with its own test; kept |
   | `SidecarTenantMiddleware.cs`, `SidecarLimitsMiddleware.cs` (8) | 95 (as #391 pull request 3 sets) | 85 (same) | 0 | 0 | 0 | The published values are asserted by `SidecarRequestStateTests`; kept |
   | `SidecarResilienceMiddleware.cs` (8) | 90 (as #391 pull request 4 sets) | 85 (same) | 0 | 0 | 0 | Same; kept |
   | `Program.cs` of `Encina.Sidecar.Host` (9) | 70 (as #391 pull request 6 sets) | 0 | 0 | 0 | 0 | Host-level test cases for the cache provider selection; kept |
   Every "as #391 sets" number is read from #391's Phase 8 table (the guard numbers there are #391's choice, not repeated as an example here); if #391's own review changes one, this plan keeps the higher.

3. Run `crap-gate` locally (every touched method CRAP at most 10; the middleware methods are split to stay under complexity 8) and `coverage-report.cs --check-justifications`; never lower a manifest target.

</details>

<details>
<summary>Prompt for AI Agents — Phase 9</summary>

```text
CONTEXT:
- Issue #4656, Phase 9. Each pull request carries the tests that reach its targets.

TASK:
Measure per-flag coverage, close gaps, run crap-gate and the justification check.

KEY RULES:
- Tests execute real code (real MemoryCacheProvider, real publish into a temporary directory); guard tests in tests/Encina.GuardTests; the contract tests instantiate real classes.
- Never swallow an exception thrown by the code under test.

REFERENCE FILES:
- docs/testing/coverage-measurement-methodology.md
- .github/coverage-manifest/Encina.Caching.json
```

</details>

---

### Phase 10: Documentation & Finalization (pull request 7)

> **Goal**: A user can co-locate the sidecar and turn on caching and audit.

<details>
<summary>Tasks</summary>

1. Through `docs-writer`: READMEs of `Encina.Aspire.Deployment`, `Encina.Aspire.Deployment.Kubernetes` and `Encina.Sidecar` (the co-location option, the cache and audit options and their defaults), a guide page with the Compose and Kubernetes examples (the manual-manifest form too, which is Design Choice 1 Option B and stays valid for any publisher), and the justification for the audit integration test.
2. Through `mechanical-fixer`: three changelog fragments (`4656-aspire-sidecar-colocation.added.md`, `4656-sidecar-response-cache.added.md`, `4656-sidecar-request-audit.added.md`), the load and benchmark justification files.
3. XML docs with `<example>` on every public API of Phases 1 to 5.

</details>

<details>
<summary>Prompt for AI Agents — Phase 10</summary>

```text
CONTEXT:
- Issue #4656, Phase 10 (pull request 7). Code merged.

TASK:
Write the READMEs, the guide, the fragments and the justification files.

KEY RULES:
- No hand-typed coverage figures; English only; no private application names; image tags are versions, never latest.

REFERENCE FILES:
- .claude/skills/encina-docs/SKILL.md
- changelog.d/README.md
```

</details>

---

### Phase 11: Pull request split

> **Goal**: Each pull request builds and passes alone.

<details>
<summary>Tasks</summary>

1. The split below is the authority; a pull request that measures over 15 files or 1,500 lines when briefed is split again (pull request 6, at about 1,350 lines and 13 files, is the closest).

</details>

<details>
<summary>Prompt for AI Agents — Phase 11</summary>

```text
CONTEXT:
- Issue #4656, Phase 11.

TASK:
Before briefing each pull request, count its files and lines with git diff --shortstat and split if over the limits.

KEY RULES:
- Count tests, manifests, PublicAPI, csproj references, registry rows, DI tests and snapshots.

REFERENCE FILES:
- AGENTS.md section 11
```

</details>

---

### Phase 12: The stock host wires caching (pull request 9)

> **Goal**: `Encina.Sidecar.Host` (the image of #4655) can enable the response cache with Memory or Redis; audit is not in the image (Design Choice 13).

<details>
<summary>Tasks</summary>

1. `src/Encina.Sidecar.Host/Encina.Sidecar.Host.csproj` edit: `ProjectReference` to `Encina.Caching.Memory` and `Encina.Caching.Redis` (Design Choice 10).
2. `Program.cs` edit: when `Encina:Sidecar:Cache:Enabled` is true, read `Encina:Sidecar:Cache:Provider` (`Memory` or `Redis`; any other value stops the start with a message naming the setting), register that provider's `ICacheProvider` and call `AddEncinaSidecarCaching`, binding the whole `Encina:Sidecar:Cache` section to `SidecarCacheOptions` (so `ApplicationName`, `KeyPrefix`, `MaxTtl` and the others come from configuration, not only `Provider`); the Redis connection string comes from the provider's own options and the platform, never from this plan's code. `Encina:Sidecar:Audit` is not read: the image has no `IOperationAuditStore`, so the setting does not exist and the guide says audit needs a custom host.
3. Tests: the host-level test of #391 pull request 6 gains cases (cache off by default, Memory provider caches a second `GET`, an unknown provider fails the start); a new contract test `SidecarCacheEnvironmentContractTests.cs` that binds the environment generated by `EncinaSidecarEnvironment` (pull request 1) into the real `SidecarCacheOptions` (pull request 3), so a rename of `Encina__Sidecar__Cache__ApplicationName` fails there and not at deployment (pull request 1 cannot test it: `SidecarCacheOptions` does not exist yet); host manifest edit through `mechanical-fixer`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 12</summary>

```text
CONTEXT:
- Issue #4656, Phase 12 (pull request 9). #391 pull request 6 (the host) and this plan's pull requests 3, 4 and 10 are merged. D10 and D12 are recommended, pending the maintainer.

TASK:
Wire the response cache into the stock host and test it.

KEY RULES:
- Off by default; no secret in code or in the generated manifest; an unknown provider stops the start; no audit setting in the image.

REFERENCE FILES:
- src/Encina.Sidecar.Host (#391), src/Encina.Caching.Memory, src/Encina.Caching.Redis
```

</details>

---

### Phase 13: Shared request state (pull request 8)

> **Goal**: The `HttpContext.Items` keys that the cache and the audit read have one owner and named writers (Design Choice 11).

<details>
<summary>Tasks</summary>

1. `src/Encina.Sidecar/Middleware/SidecarItemKeys.cs` (internal static): the three key names `ValidatedTenant`, `ErrorCode`, `CacheOutcome`.
2. Edits of #391's files: `SidecarTenantMiddleware.cs` publishes the validated tenant only after validation succeeded and the error code on a denial; `SidecarLimitsMiddleware.cs` and `SidecarResilienceMiddleware.cs` publish their error code when they reject; `SidecarEndpointRouteBuilderExtensions.cs` publishes the code of the forwarder's `Left` where it maps `Either` to a status.
3. Tests: one new unit test file `SidecarRequestStateTests.cs` (each writer publishes its key, the tenant is absent when validation fails or the gate is off); manifest edit through `mechanical-fixer`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 13</summary>

```text
CONTEXT:
- Issue #4656, Phase 13 (pull request 8). #391 pull requests 1 to 4 are merged.

TASK:
Add SidecarItemKeys and make the four #391 files publish their values, with tests.

KEY RULES:
- The tenant is published only after validation; no value other than the validated tenant, an error code and a cache outcome enumeration is stored; no behavior change for a request.

REFERENCE FILES:
- src/Encina.Sidecar (#391 Phases 2 to 4)
```

</details>

---

### Phase 14: Cache telemetry, health probe and cross-provider test (pull request 10)

> **Goal**: The cache counter, the probe and the check that every provider behaves alike.

<details>
<summary>Tasks</summary>

1. `SidecarDiagnostics.cs` edit: counter `encina.sidecar.cache` with the tag `outcome` (`hit`, `miss`, `bypass`, `store`, `error`; no tenant tag unless the maintainer chooses D9 option B); `SidecarCacheMiddleware.cs` edit: records it.
2. `SidecarHealthCheck.cs` edit: a cache probe (`ExistsAsync` of a fixed probe key under the prefix and application) that reports `Degraded`, not `Unhealthy`, when it fails.
3. Tests: unit for the counter and the probe; an integration test (`Category=Integration`) run against `MemoryCacheProvider` and against Redis through the repository's Redis fixture (confirmed at work start; Testcontainers through `Encina.Testing.Testcontainers` when none fits) asserting the same behavior on both, with two applications on one Redis never reading each other's entries; `Encina.IntegrationTests.csproj` edit if the project does not reference `Encina.Sidecar`; manifest through `mechanical-fixer`. The test drives the public pipeline through `MapEncinaSidecar` over `TestHost`, so no `InternalsVisibleTo` entry is needed.

</details>

<details>
<summary>Prompt for AI Agents — Phase 14</summary>

```text
CONTEXT:
- Issue #4656, Phase 14 (pull request 10). Pull request 4 is merged.

TASK:
Add the cache counter, the cache probe and the two-provider integration test.

KEY RULES:
- Tags: outcome only; the probe reports Degraded; the integration test uses the shared fixtures and ClearAllDataAsync.

REFERENCE FILES:
- src/Encina.Sidecar (SidecarDiagnostics, SidecarHealthCheck), tests/Encina.IntegrationTests
```

</details>

---

### Proposed split into pull requests (limit 15 files and 1500 lines each)

| PR | Content | Files | Approx. lines |
|----|---------|------:|--------------:|
| 1 | `EncinaSidecarOptions`, `EncinaSidecarAnnotation`, `EncinaSidecarBuilderExtensions`, `EncinaSidecarEnvironment`, `ComposeSidecarCustomizer`, `Encina.Aspire.Deployment.csproj` edit (`InternalsVisibleTo` for the Kubernetes package), `Encina.Aspire.Deployment` `PublicAPI.Unshipped.txt`, `Encina.Aspire.Deployment.json` manifest, unit options test, unit Compose snapshot test, its verified snapshot, guard test, contract test, `Encina.ContractTests.csproj` edit | 14 | 1,100 |
| 2 | `KubernetesSidecarCustomizer`, `EncinaSidecarKubernetesExtensions`, Kubernetes `PublicAPI.Unshipped.txt`, `Encina.Aspire.Deployment.Kubernetes.json` manifest, unit snapshot test, its verified snapshot, guard test, dry-run integration test, `Encina.IntegrationTests.csproj` edit | 9 | 800 |
| 3 | `Encina.Sidecar.csproj` edit, `SidecarCacheOptions`, `SidecarCacheOptionsValidator`, `SidecarCacheKey`, `ServiceCollectionExtensions` edit, `Encina.Sidecar` `PublicAPI.Unshipped.txt`, `Encina.Sidecar.json` manifest, options and validator unit test, key unit test, key property test, guard test, DI test edit, `Encina.PropertyTests.csproj` edit | 13 | 1,000 |
| 4 | `SidecarCachedResponse`, `SidecarCacheMiddleware`, `SidecarEndpointRouteBuilderExtensions` edit, `SidecarErrors` edit, `SidecarLog` edit, `docs/engineering/eventid-block-registry.md` edit, `Encina.Sidecar.json` manifest edit, middleware unit test, guard test edit | 9 | 1,000 |
| 5 | `Encina.Sidecar.csproj` edit, `SidecarAuditOptions`, `SidecarAuditEntryFactory`, `SidecarAuditFacts`, `ServiceCollectionExtensions` edit, `Encina.Sidecar` `PublicAPI.Unshipped.txt` edit, `SidecarAuditOptionsValidator`, `Encina.Sidecar.json` manifest edit, factory unit test, validator unit test, entry contract test, guard test edit (also holds the validator's null-options case), DI test edit, `Encina.ContractTests.csproj` edit (if absent) | 14 | 1,100 |
| 6 | `SidecarAuditMiddleware`, `SidecarAuditWriteQueue`, `SidecarAuditWriteService`, `ServiceCollectionExtensions` edit, `SidecarEndpointRouteBuilderExtensions` edit, `SidecarErrors` edit, `SidecarLog` edit, `SidecarDiagnostics` edit, `Encina.Sidecar.json` manifest edit, middleware unit test, queue and service unit test, guard test edit, DI test edit (with D8 option B the queue, service and their test are replaced by `SidecarAuditCircuit.cs` and its test: 12 files) | 13 | 1,350 |
| 7 | Three READMEs (`Encina.Aspire.Deployment`, `.Kubernetes`, `Encina.Sidecar`), guide page, three changelog fragments, audit integration-test justification, load and benchmark justification files | 10 | 600 |
| 8 | `SidecarItemKeys`, `SidecarTenantMiddleware` edit, `SidecarLimitsMiddleware` edit, `SidecarResilienceMiddleware` edit, `SidecarEndpointRouteBuilderExtensions` edit, `SidecarRequestStateTests`, `Encina.Sidecar.json` manifest edit | 7 | 400 |
| 9 | `Encina.Sidecar.Host.csproj` edit, `Program.cs` edit, host test edit, `SidecarCacheEnvironmentContractTests`, `Encina.Sidecar.Host.json` manifest edit | 5 | 400 |
| 10 | `SidecarDiagnostics` edit, `SidecarCacheMiddleware` edit, `SidecarHealthCheck` edit, counter and probe unit test, cross-provider integration test, `Encina.IntegrationTests.csproj` edit (if absent), `Encina.Sidecar.json` manifest edit | 7 | 700 |

PR 1 needs #421's pull request 2 (the package, the processor model and the Compose technique) and #391's pull request 1; PR 2 needs PR 1 and #421's pull request 3; PR 8 needs #391's pull requests 1 to 4; PRs 3 and 5 need #391's pull requests 1 to 4 and are independent of each other and of PR 8; PR 4 needs PR 3 and PR 8; PR 10 needs PR 4; PR 6 needs PR 5, PR 8 and PR 4 (they edit the same wiring and log files, so they merge in this order); PR 9 needs #391's pull request 6, PR 1 (the environment builder) and PRs 3, 4 and 10; PR 7 is last. PRs 4 and 6 also wait for #391's pull request 5 (the ambassador, which waits for #1233 and #607), so their ids follow 80356 with no gap (Design Choice 12); PRs 10, 9 and 7, which depend on them, wait with them. The Part A pull requests and the Part B and C pull requests are independent of each other. No interface of another package is changed, so no implementer or test double is touched. Each count is from the file names of its row, not estimated.

---

## Research

### Relevant Standards & Specifications

| Reference | What it defines | Use in this feature |
|-----------|-----------------|---------------------|
| `AGENTS.md` sections 1, 3, 5, 6 | Opt-in, fail closed, no secrets in output, errors by code, the Caching category, 12 functions | Design Choices 3, 6 and 9 |
| ADR-018, ADR-021, ADR-036, ADR-054 (D4), ADR-062 | Cross-cutting check, EventIds, the audit stores, tenant tag only with tenancy on, error categories (R3, R4, R7) | Phases 4 to 8 |
| RFC 9111 (HTTP caching) | `Cache-Control` freshness, `no-store`, `private`, `Vary`, `Authorization` and shared caches | Design Choice 5 |
| RFC 9110 section 9.2.2 | Idempotent methods | `GET` only |
| SPEC-000 section 6, DEC-009 | Local-container features are in 1.0 | Scope |
| Aspire publishers (`Aspire.Hosting.Docker` 13.6.5, `Aspire.Hosting.Kubernetes` 13.6.5-preview.1) | `PublishAsDockerComposeService`, `PublishAsKubernetesService` | Design Choice 1 |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `ICacheProvider` and its seven providers | `src/Encina.Caching/Abstractions/ICacheProvider.cs`, `src/Encina.Caching.*` | The response store |
| `CacheKeyRedactor.EscapeSegment` (internal) | `src/Encina.Caching/KeyGeneration/CacheKeyRedactor.cs:64` | The escaping rule copied by `SidecarCacheKey` and pinned by a test |
| `QueryCachingPipelineBehavior` tenant bypass | `src/Encina.Caching/Behaviors/QueryCachingPipelineBehavior.cs:143` | The fail-closed precedent |
| `IOperationAuditStore`, `OperationAuditEntry`, `AuditOutcome` | `src/Encina.Security.Audit` | Part C |
| `Encina.Sidecar` (tenant middleware, `SidecarLog`, `SidecarDiagnostics`, `SidecarErrors`, health check, `MapEncinaSidecar`) | #391 (plan only) | Where Parts B and C live |
| Processor model, Compose and Kubernetes customizers | #421 (plan only) | Where Part A lives |
| `Encina.Aspire.Testing` | `src/Encina.Aspire.Testing` | The conventions of an Aspire package in this repository |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Sidecar` (`Sidecar`, registered by #391 pull request 2) | 80357-80361 of 80350-80399 (80350-80356 are #391's; 80361 only with D8 option C) | Cloud and integration zone, first block 80000-80999; ids claimed inside a range a merged plan reserves, free in `docs/engineering/eventid-block-registry.md` and in every merged plan on `origin/main` (80400-80449 is #425's, 80250-80349 is #387's); 80357-80359 in pull request 4, 80360-80361 in pull request 6. #391's pull request 5 (the ambassador) takes 80355-80356 and waits for #1233 and #607; pull requests 4 and 6 of this plan wait for it (Design Choice 12), so the ids stay packed. The ids are re-verified against the registry when each pull request is briefed |
| `Encina.Aspire.Deployment`, `.Kubernetes` | none | Publishing runs inside the Aspire pipeline and an AppHost has no application logger |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Production code | 20 | Part A (7), Part B (5: options, validator, key, cached response, middleware), Part C (7: options, validator, factory, facts, middleware, queue, service), shared state (1) |
| Edits of shared or earlier files | 10 | Sidecar csproj (2), registration, route builder (2), errors (2), log (2), diagnostics (2), health check, registry doc (2) |
| Public API and manifests | 10 | Per pull request |
| Tests and project files | 28 | Unit, guard, DI, contract, property, integration, snapshots, csproj references |
| Documentation | 10 | Three READMEs, guide, fragments, justification files |
| **Total** | **by the split table: 14 + 9 + 13 + 9 + 14 + 13 + 10 + 7 + 5 + 7 = 101 file touches over 10 pull requests** | The split table is the authority |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT:
- Encina is a pre-1.0 .NET 10 / C# 14 library; Either<EncinaError, T>; no [Obsolete], no compatibility layers.
- Issue #4656: Aspire co-location of the Encina sidecar, sidecar response caching, forwarded-request audit. Plan: docs/plans/sidecar-colocation-implementation-plan-4656.md; D1 to D5, D7 to D10, D12 and D13 are recommended, pending the maintainer; D11 is Settled (Design Choice 12). The code of #391 and #421 is not on main when this plan is written: each pull request waits for its predecessors, and pull requests 4 and 6 also wait for #391's pull request 5 (the ambassador, which waits for #1233 and #607).

IMPLEMENTATION OVERVIEW (10 pull requests, each builds alone; merge order 1, 2, 8, 3, 4, 10, 5, 6, 9, 7):
1. WithEncinaSidecar model and Compose customizer (Phase 1). 2. Kubernetes customizer (Phase 2).
3. Cache options, key, registration (Phase 3). 4. Cache middleware (Phase 4).
5. Audit options, entry factory, registration (Phase 5). 6. Audit middleware, retry queue (Phase 6). 7. Documentation (Phase 10).
8. Shared request state, SidecarItemKeys (Phase 13). 9. Stock host wiring of the cache (Phase 12). 10. Cache counter, probe, cross-provider test (Phase 14).

KEY PATTERNS:
- The sidecar is added to the application's pod or network namespace by the publisher customizers; image and tag are explicit, never latest; no free-form environment, no secret.
- Cache keys: {prefix}:a:{escaped application}:t:{escaped validated tenant}:{SHA-256 hex over length-prefixed method, path and query, Accept-Encoding}; gate off gives default; a gate-on tenant equal to default or missing, and any credentialed request, bypass.
- Audit entries carry no value; the write uses its own token and never changes the response (unless D8 option B).
- EncinaErrors.Create(code, category: ErrorCategory.Internal, message: <constant>) for cache_failed and audit_failed (ADR-062 R4); cancellation is never a Left; no scoped service in a singleton.
- EventIds 80357-80361 inside the Sidecar range (Design Choice 12); cache key is prefix:a:{application}:t:{tenant}:{length-prefixed SHA-256 digest}.

REFERENCE FILES:
- docs/plans/sidecar-ambassador-implementation-plan-391.md, docs/plans/aspire-deployment-implementation-plan-421.md
- src/Encina.Caching, src/Encina.Security.Audit, src/Encina/Diagnostics/EventIdRanges.cs
- .github/coverage-manifest/Encina.Caching.json
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ✅ | Part B: `ICacheProvider` response cache; tenant-qualified keys; one behavior on every provider (Memory and Redis tested, the rest through the interface) |
| 2 | OpenTelemetry | ✅ | Phase 8: counters `encina.sidecar.cache` and `encina.sidecar.audit` on the existing meter, tag `outcome` only; no tenant tag (ADR-054 D4) |
| 3 | Structured Logging | ✅ | Phases 4 and 6: EventIds 80357-80361, codes and enumerations only |
| 4 | Health Checks | ✅ | Phase 14: the cache probe reports `Degraded`; the audit store has no probe operation, so its failures are counted and logged |
| 5 | Validation | ✅ | Options validators, start checks for a missing `ICacheProvider` or `IOperationAuditStore`, AppHost build validation of the co-location options |
| 6 | Resilience | ✅ | `OperationTimeout` makes a slow cache a miss; `WriteTimeout` bounds the audit write; the forward keeps #391's resilience |
| 7 | Distributed Locks | ❌ | Not applicable: no shared mutable state; concurrent misses of one key each forward (stated in Not in scope) |
| 8 | Transactions | ❌ | Not applicable: no store is written by the sidecar itself; the audit store owns its own write |
| 9 | Idempotency | ❌ | Not applicable: only `GET` is cached, which is idempotent (RFC 9110 section 9.2.2), and each audit entry has a new `Id` for its single write |
| 10 | Multi-Tenancy | ✅ | Design Choice 6: injective tenant-qualified keys, the reserved `default` segment, fail-closed bypass; the tenancy signal is #391's `TenantHeader`, because `ITenantContext` does not exist and the sidecar has no `MultiTenancyMarker` |
| 11 | Module Isolation | ❌ | Not applicable: per service by design, as in #391 |
| 12 | Audit Trail | ✅ | Part C: one `OperationAuditEntry` per forwarded request, value-free |

---

## Prerequisites & Dependencies

- **Unmerged code (verified with `git grep` on `origin/main`, `e6d03e23d`)**: `Encina.Sidecar` and `Encina.Sidecar.Host` (#391), `Encina.Aspire.Deployment` and `.Kubernetes` (#421) and the `Aspire.Hosting` pin (#416) do not exist; only their plans do. Pull request 1 waits for #421's pull request 2 and #391's pull request 1, pull request 2 for #421's pull request 3, and pull requests 3, 5 and 8 for #391's pull requests 1 to 4; pull request 9 also waits for #391's pull request 6 (the host). The EventId range `Sidecar` is registered by #391's pull request 2; pull requests 4 and 6 of this plan wait for it and for #391's pull request 5 (the ambassador, which waits for #1233 and #607; Design Choice 12).
- Reading the Aspire 13.6.5 Docker and Kubernetes package XML (Compose network mode, adding a service from a per-resource callback, the pod's container list) is a prerequisite of Design Choice 1, done before it goes to the maintainer.
- The `[INFRA]` #4655 publishes the image: co-location generates a manifest that names an image the operator supplies, so none of the code here needs the publication, and the guide says that a published manifest runs only once the named image exists.
- The members of the Aspire Docker and Kubernetes packages that Part A needs beyond #421's are confirmed in its pull requests 1 and 2 (Design Choice 1).
- No follow-up issue file is written by this plan: the caching and audit parts are inside it (#4255), and the other limits are stated in Not in scope.

---

## Next Steps

1. Read the Aspire 13.6.5 package XML (Design Choice 1 prerequisite), then the maintainer answers D1 to D5, D7 to D10, D12 and D13 when work on #4656 starts; the answers go into `## Maintainer Decisions` and the markers are removed.
2. Pull requests in the order 1, 2, 8, 3, 4, 10, 5, 6, 9, 7: 1 and 2 after #421's code; 8, 3, 5 after #391's pull requests 1 to 4; 4 and 6 also after #391's pull request 5; 9 after #391's host; 7 last.

# Implementation Plan: SendToService — remote request dispatch by service name, and further endpoint selection strategies

> **Issue**: [#4596](https://github.com/dlrivada/Encina/issues/4596)
> **Type**: Feature
> **Complexity**: High (7 phases, 9 pull requests of 3 to 14 files)
> **Estimated Scope**: ~1,500 lines of production code + ~2,800 lines of tests
> **Family**: Aspire (aspire-2) follow-up. Sibling plans by number: #382 (its Design Choices 5 and 10 left `SendToService` and the extra strategies to this issue), #607 (`Encina.ServiceDiscovery`: `IServiceDiscoveryProvider`, `IEndpointSelector`), #1233 (`Encina.Http`: outbound auth, mTLS, rate limiting), #424, #425, #387, #391. **This plan owns the `Encina.Remote` package, the callee endpoint in `Encina.AspNetCore` and the three extra selectors.** Closed duplicate: #453.

---

## Summary

The issue asks for `IEncina.SendToService<TRequest, TResponse>(serviceName, request)` and the selection strategies `Random`, `LeastConnections` and `Weighted`. State of `origin/main` (`c3334270a`), verified by reading and grep:

| Item | Today | Owner of what remains |
|------|-------|-----------------------|
| A remote invocation protocol (wire format, endpoint mapping, authentication) | None. `IEncina` (`src/Encina/Abstractions/IEncina.cs:46`, `Send<TResponse>` returns `ValueTask<Either<EncinaError, TResponse>>`) is in-process; `Encina.Refit` sends REST requests to a fixed API through `IRestApiRequest<TApiClient, TResponse>` (`src/Encina.Refit/Abstractions/IRestApiRequest.cs:44`) | **This plan** (Design Choices 1 to 7) |
| Service discovery and `IEndpointSelector` | Plans only: `src/Encina.ServiceDiscovery` does not exist; the plan of #607 defines `IServiceDiscoveryProvider`, `IEndpointSelector` and a round robin default | #607 (code before pull requests 5 and 7 here) |
| Outbound authentication, mTLS, rate limiting | Plan only: `src/Encina.Http` does not exist; the plan of #1233 defines `AddEncinaHttpClient` and `IOutboundAuthProvider` | #1233 (Design Choice 6) |
| Tenant on the wire | The inbound side exists: `EncinaAspNetCoreOptions.TenantIdHeader` (`X-Tenant-ID`, `src/Encina.AspNetCore/EncinaAspNetCoreOptions.cs:24`) is honored only when `TrustTenantIdHeader` (`:44`, default `false`) is on and the principal carries no tenant claim (`:21`; the middleware logs a warning when it is on, `EncinaContextMiddleware.cs:86-88`) | **This plan** (Design Choice 5) |
| Callers' request context | `IRequestContext` carries `CorrelationId`, `CausationId`, `IdempotencyKey` and `TenantId` (`src/Encina/Abstractions/IRequestContext.cs`) | **This plan** forwards them |
| `Random`, `LeastConnections`, `Weighted` selectors | Missing | **This plan** (Design Choices 9 and 10) |

Differences from the issue text: (1) `IEncina` has two implementers on `main` (`Encina`, `src/Encina/Core/Encina.cs:41`, and `FakeEncina`, `src/Encina.Testing.Fakes/FakeEncina.cs:42`), and core cannot reference `Encina.ServiceDiscovery` (it references core), so a member on the interface would need a second abstraction in core; Design Choice 2 decides it and the recommended shape is a separate `IRemoteDispatcher`. (2) `SendToService` is an HTTP call to a peer, not an `IEncina.Send`: the caller's own pipeline behaviors do not run for it, the callee's pipeline runs once, in the callee. (3) The issue's `SendToService<TRequest, TResponse>` takes both type arguments; a request type already fixes its response (`IRequest<TResponse>`), so the method here is `SendToService<TResponse>(serviceName, IRequest<TResponse> request, ...)`, the shape of `IEncina.Send`.

**Delivered**: a new package `Encina.Remote` (wire contract, request registry, `SendToService` and the client that resolves, selects and posts), `MapEncinaRemote` in `Encina.AspNetCore` (the callee endpoint), `Random`, `Weighted` and `LeastConnections` selectors with a per-service strategy in `Encina.ServiceDiscovery` (#607), an ADR for the protocol, a guide page and READMEs.

**Not in scope**: outbound auth providers, mTLS and rate limiting (#1233); the discovery contract and its backends (#607); streaming requests and notifications over the wire (`Send` of one request only); response caching; cross-endpoint failover (Resilience row of the matrix).

**Affected packages**: `Encina.Remote` (new), `Encina.AspNetCore`, `Encina.ServiceDiscovery` (#607), `Encina` (EventId range for the client, to be assigned by the orchestrator).

**Provider category**: none of the AGENTS.md section 5 categories; the selectors apply to every discovery backend of #607 through `IEndpointSelector`.

**Scope check (SPEC-000 section 6, DEC-009)**: everything runs locally (two in-process hosts for the integration test, an in-memory discovery provider); no cloud service is needed, so the issue is in 1.0.

**Error contract (ADR-062)** — categories read from the rule text of `docs/architecture/adr/062-error-category-contract.md`; every code is created with `EncinaErrors.Create(code, category, message)` and its message is a constant that never carries a header, body or credential:

| Code | `ErrorCategory` | Rule | Meaning |
|------|-----------------|------|---------|
| `encina.remote.service_not_configured` | `Internal` | R1 (a configuration entry is not a runtime entity) | The service name is not in `RemoteOptions.Services` |
| `encina.remote.request_not_registered` | `Internal` | R1 and R4 (a missing handler is `Internal`) | The request type has no contract name (caller) or the name is unknown (callee) |
| `encina.remote.tenant_required` | `InvalidRequest` | R3 (a missing tenant is `InvalidRequest`) | The service requires a tenant and the context has none |
| `encina.remote.invalid_payload` | `InvalidRequest` | R3 (the caller of the endpoint sent a malformed body; R4 covers our own failures) | The callee could not read the body (malformed JSON, over the size limit) |
| `encina.remote.serialization_failed` | `Internal` | R4 | The caller could not serialize the request or read the response |
| `encina.remote.unavailable` | `Unavailable` | R7 (`network_error`) | No endpoint for the service, or the connection failed |
| `encina.remote.timeout` | `Timeout` | R7 (`timeout`) | The call exceeded `RemoteServiceOptions.Timeout` |
| `encina.remote.upstream_failed` | `UpstreamFailure` | R7 (`client_error`, `server_error`, `unexpected_response`; the upstream status is never passed through) | The callee answered a non-success status or an unreadable body |

Cancellation is never a `Left`: an `OperationCanceledException` of the caller's token propagates (AGENTS.md section 3, ADR-052), and a timeout of the HTTP call is told apart from it by the token.

---

## Design Choices

<details>
<summary><strong>1. The remote invocation protocol (Dilemma D1, issue D1 and D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A thin method over `Encina.Refit`: `SendToService` resolves an endpoint of the service, builds the Refit client on it and runs an `IRestApiRequest<TApiClient, TResponse>`** | Quick; no new endpoint or registry; works with non-Encina peers that already expose REST | Only requests that already are `IRestApiRequest` (they carry the call as code of their own), so the contract is the REST API and not the request type; no shared wire format, no tenant or idempotency convention |
| **B) A new Encina protocol: the callee maps one `POST /_encina/requests/{name}` endpoint (`MapEncinaRemote`) and runs the request through its own `IEncina.Send`; the caller posts the JSON of the request type registered under that name** | Both sides share one contract (the request type); the callee's pipeline (validation, authorization, audit, idempotency) runs unchanged; tenant, correlation and idempotency headers are defined once | A protocol to design and an ADR; both services must be Encina services |

### Chosen Option: **B — a new protocol** (recommended, pending the maintainer)

### Rationale

B wins when the services are Encina services and the request type is the contract, the case the issue describes ("send a request to a named service"); A wins when the peers are existing REST APIs and the request already has an endpoint, where it is the less work. Under A the plan shrinks to pull request 4 (the client over Refit) and Design Choices 3, 4 and 7 lose their callee half; the selectors (pull requests 6 and 7) are unaffected. The wire contract under B: method `POST`, path `/_encina/requests/{name}` (the prefix is configurable), `application/json` with `System.Text.Json`, success `200` with the response as the JSON body (`Unit` answers `204`), failure as the Problem Details of `ToProblemDetails` (`src/Encina.AspNetCore/ProblemDetailsExtensions.cs:63`). An ADR records the protocol (ADR number assigned when the ADR pull request opens).

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Where `SendToService` lives (Dilemma D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A separate interface `IRemoteDispatcher.SendToService<TResponse>(string serviceName, IRequest<TResponse> request, CancellationToken)` in `Encina.Remote`, injected where a handler needs it and registered by `AddEncinaRemote`** | No change to `IEncina` or its implementers; the package is opt-in; core stays free of discovery and HTTP | The call reads `dispatcher.SendToService(...)` and not `encina.SendToService(...)` |
| **B) A member of `IEncina`, backed by a core abstraction `IRemoteRequestDispatcher` that `Encina.Remote` implements** | The call site is exactly the issue's | Edits the two implementers on `main` (`Encina`, `src/Encina/Core/Encina.cs:41`, and `FakeEncina`, `src/Encina.Testing.Fakes/FakeEncina.cs:42`); core owns a remote abstraction every application carries |

### Chosen Option: **A — a separate dispatcher interface** (recommended, pending the maintainer)

### Rationale

A wins because pay-for-what-you-use (AGENTS.md section 1) keeps remote dispatch out of core and `IEncina` stays the in-process mediator; B wins if the maintainer wants the issue's literal call site on every `IEncina`, at the cost of the two implementers (a substitute made with NSubstitute stays valid). `SendToService` does not run the caller's pipeline: the behaviors of the callee run once, in the callee.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Package placement (Dilemma D3)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A new package `Encina.Remote` (contract, registry, client) and the callee endpoint in `Encina.AspNetCore` (`Remote/` folder), the host the issue names** | The client does not pull ASP.NET Core; the callee does not pull discovery; each side pays only for itself | Two places; `Encina.AspNetCore` gains a project reference to `Encina.Remote` for the shared contract |
| **B) Everything inside `Encina.ServiceDiscovery` (#607)** | One package for the issue | A discovery package would own an HTTP protocol, a registry of request types and a minimal-API endpoint |

### Chosen Option: **A — `Encina.Remote` plus the callee in `Encina.AspNetCore`** (recommended, pending the maintainer)

### Rationale

A wins on separation (the contract is shared, neither side drags the other's dependencies); B wins if the maintainer prefers fewer packages and accepts the dependency on `Microsoft.AspNetCore.App` inside the discovery package. The new package is `Encina.Remote` (SPEC-000 section 6 applies to cloud services only; nothing here needs one). The selectors stay in `Encina.ServiceDiscovery`, where `IEndpointSelector` lives, under both options.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Which request types may travel (Dilemma D4)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Explicit registration: `AddEncinaRemote(r => r.Add<CreateOrder, OrderId>("orders.create"))` on both sides; the wire carries the registered name only; an unknown name is refused** | An allow-list: no type is resolved from a name the peer sends, so no assembly-qualified type name from the wire is ever loaded; the name is stable across refactors; each registration compiles a delegate once, with no reflection on the request path | A line per request type |
| **B) Attribute scanning (`[RemoteRequest("orders.create")]`) at startup** | Less boilerplate | A scan of assemblies at startup, a hidden allow-list, and the same name-to-type table anyway |
| **C) The request type's `AssemblyQualifiedName` on the wire (the outbox convention, `OutboxWriter.cs:56`)** | Zero registration | Instantiating a type named by a peer is a deserialization risk; a rename breaks the contract |

### Chosen Option: **A — explicit registration with a stable name** (recommended, pending the maintainer)

### Rationale

A wins because the endpoint is reachable from the network, and fail closed (AGENTS.md section 3) means only registered names run; B wins if the number of remote requests is large enough that the registration lines hurt, in which case the attribute feeds the same registry; C wins only inside a single trusted deployment, which the outbox needs and a service boundary does not. The registry rejects duplicate names and invalid names (empty, whitespace, characters outside `[a-z0-9._-]`) at registration with `ArgumentException`, and an unknown name at call time is `encina.remote.request_not_registered`.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Tenant, correlation and the trust boundary (Dilemma D5)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The tenant travels in the header the callee already reads (`TenantIdHeader`, default `X-Tenant-ID`); the callee honors it only when its own `TrustTenantIdHeader` is on and the principal carries no tenant claim (the existing rule, `EncinaAspNetCoreOptions.cs:21,24,44`), otherwise the request has no tenant and a tenant-scoped handler fails closed with the callee's missing-tenant error** | No new trust rule; reuses the callee's existing, logged opt-in; right behind a gateway that sets or strips the header | A callee that never enabled the flag ignores the header; the tenant is as trustworthy as the network |
| **B) The tenant is a claim of the bearer token the caller's auth provider (#1233) sends, read by the callee as a verified claim** | The tenant is authenticated, no trust flag needed | Needs the token minting side to put the claim; couples tenancy to #1233 |

### Chosen Option: **A — the existing header and its trust flag** (recommended, pending the maintainer)

### Rationale

A wins because it adds no second trust rule and the callee's operator already decides it; B wins when services call each other directly with tokens and no gateway exists. On the caller, `RemoteServiceOptions.RequireTenant` is `true` by default when the container has an `ITenantProvider` registration (checked with `IServiceProviderIsService`, `src/Encina.Tenancy/Abstractions/ITenantProvider.cs:57`) and `false` otherwise; when it is true and `IRequestContext.TenantId` is null or whitespace the call returns `encina.remote.tenant_required` before any I/O (fail closed). The tenant id is forwarded verbatim: the registry and the load tracker are keyed by service name and endpoint, never by tenant, so no tenant-qualified key is created and the reserved `default` tenant segment has no special meaning here. Correlation (`X-Correlation-ID`), causation, and idempotency (`X-Idempotency-Key`) headers carry `IRequestContext.CorrelationId` and `IdempotencyKey`, with the callee's configured names (`EncinaAspNetCoreOptions.CorrelationIdHeader`, `IdempotencyKeyHeader`); W3C trace context is written by the HTTP client's own activity propagation, and no baggage is set (ADR-054 D4).

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Outbound authentication (Dilemma D6)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Each service is called through a named `HttpClient` the application configures (`AddEncinaHttpClient("orders", ...)` of #1233 for auth, mTLS and pacing); `SendToService` fails closed when the service has no configured client: `encina.remote.service_not_configured`** | No unauthenticated call by accident; auth stays in #1233 | A service needs its client configured even in a local setup |
| **B) A default anonymous `HttpClient` when none is configured, with a warning log** | Zero setup | An unauthenticated service-to-service call is the default |

### Chosen Option: **A — a configured named client is mandatory** (recommended, pending the maintainer)

### Rationale

A wins because the callee endpoint requires authorization by default (Design Choice 1) and a caller with no credentials would fail at run time instead of at configuration; B wins for a local two-host demo where both sides allow anonymous calls, which `AllowAnonymous = true` on the endpoint and `RemoteServiceOptions.AllowUnconfiguredClient = true` (logged) express explicitly. The package builds with the plain `IHttpClientFactory` and a named client `Encina.Remote.<service>`; #1233 code is a prerequisite for production use, not for the build.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. How a remote failure reaches the caller (Dilemma D7)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Every non-success answer becomes `encina.remote.upstream_failed` (`UpstreamFailure`), with the callee's error code in the error metadata (`remote.code`) and never its message; 503 or a connection failure is `unavailable`, a timeout is `timeout`** | Follows ADR-062 R7 (the upstream status is never passed through); the caller's error stays in one family | A callee `Validation` error reaches the caller as `UpstreamFailure` plus a code in metadata |
| **B) The callee's `ErrorCategory` is recreated on the caller (a callee `Validation` stays `Validation`)** | The caller handles the same categories as local calls | The caller would trust a category from the wire; the status mapping of R7 is bypassed |

### Chosen Option: **A — `UpstreamFailure` with the remote code in metadata** (recommended, pending the maintainer)

### Rationale

A wins because ADR-062 R7 defines outbound failures this way; B wins if the maintainer wants a remote call to be indistinguishable from a local one. The metadata value is the callee's error code only; messages, bodies and headers never enter an error, a log or a tag (AGENTS.md section 3, `EncinaError.Message` rule).

**Class:** Dilemma

</details>

<details>
<summary><strong>8. Endpoints come only from discovery, and only for configured services</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `SendToService` accepts a service name, checks it against `RemoteOptions.Services`, resolves its endpoints only through `IServiceDiscoveryProvider` and posts to the selected one; no URL, host or base address is ever accepted from the caller or the request** | The call can never reach a host discovery did not return; an unknown name is refused before any lookup | A service must be listed |
| **B) Accept any name the discovery backend knows, or a full URL** | Fewer settings | A caller-controlled name or URL reaches arbitrary hosts |

### Chosen Option: **A — configured names, discovery endpoints only**

### Rationale

The acceptance criterion forbids a target outside discovery, and only A satisfies it; a name check before the lookup keeps an unknown name from reaching the backend. The statement holds under every option of Design Choices 1 to 7 and 9 to 10, which change the protocol or the selection, not where endpoints come from.

**Class:** Settled
**Settled by:** issue #4596 acceptance criterion ("`SendToService` ... never targets a host outside discovery"); AGENTS.md section 3 (compliance and security gates fail closed)

</details>

<details>
<summary><strong>9. Strategy per service (Dilemma D8)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) An enum `EndpointSelectionStrategy` (`RoundRobin`, `Random`, `LeastConnections`, `Weighted`) in `ServiceDiscoveryOptions.Strategies` (service name to strategy, default `RoundRobin`); each strategy is a keyed `IEndpointSelector` service and a `PerServiceEndpointSelector` dispatches by service name** | Selectable per service, as the acceptance criterion asks; strategies are separate small classes; the default is unchanged | One dispatch class and one options map |
| **B) One selector class with a `switch` on the strategy** | One file | Mixes four algorithms and their state in one type |

### Chosen Option: **A — keyed selectors and a per-service dispatcher** (recommended, pending the maintainer)

### Rationale

A wins on isolation and testing; B wins if fewer files matter. `Random` takes an injectable `Random` (default `Random.Shared`) so tests are deterministic. `Weighted` is smooth weighted round robin over the endpoint metadata key `weight` (a positive integer; missing or unparseable is 1; `0` excludes the endpoint, so a drained endpoint gets no traffic; an all-zero list is `encina.servicediscovery.no_healthy_endpoint`, `Unavailable`, the code #607 defines). Every selector refuses an empty list with the same code and never returns an endpoint that is not in the list it was given. The `IEndpointSelector` shape is whatever #607 merges; this plan adds no member to it.

**Class:** Dilemma

</details>

<details>
<summary><strong>10. How `LeastConnections` learns that a call ended (Dilemma D9)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `IEndpointLoadTracker` (`Begin(endpoint)` returns a disposable, an in-flight counter per endpoint) used by `SendToService` and read by `LeastConnectionsEndpointSelector`; the selector contract is unchanged** | No change to #607's `IEndpointSelector`; counts exactly the calls this package makes | Traffic of other users of the discovery `HttpClient` handler (#607) is not counted |
| **B) `IEndpointSelector.Select` returns a lease the caller disposes (a contract change in #607 before its code merges)** | Counts every user of the selector | An interface change across #607's handler, tests and implementers |

### Chosen Option: **A — a load tracker beside the selector** (recommended, pending the maintainer)

### Rationale

A wins because the selector contract stays #607's; B wins if all HTTP traffic through discovery must count, at the price of editing an unmerged contract. The tracker is in-process per host (the strategy balances this host's own calls), a counter per endpoint address in a `ConcurrentDictionary` pruned when the count returns to zero, so it cannot grow without bound.

**Class:** Dilemma

</details>

---

## Implementation Phases

### Phase 1: Protocol ADR and the `Encina.Remote` contract (pull requests 1 and 2)

> **Goal**: The protocol is decided in an ADR and the shared contract (names, registry, errors) exists.

<details>
<summary>Tasks</summary>

1. **Pull request 1 — ADR**: `docs/architecture/adr/<number>-remote-request-protocol.md` (the number is assigned when the ADR pull request opens) recording Design Choices 1, 4, 5 and 7 as the maintainer answered them, through `docs-writer`. Its row in `docs/architecture/adr/index.md` and the line of `docs/INVENTORY.md`.
2. **Pull request 2 — package and contract**: `src/Encina.Remote/Encina.Remote.csproj` (net10.0; references `Encina`), `PublicAPI.Shipped.txt`, `PublicAPI.Unshipped.txt`, the project in `Encina.slnx`; `RemoteErrors.cs` (the eight codes of the Summary table, created with `EncinaErrors.Create(code, category, message)`); `IRemoteRequestRegistry.cs` and `RemoteRequestRegistry.cs` (`Add<TRequest, TResponse>(string name)` for `TRequest : IRequest<TResponse>`, `TryGetByName`, `TryGetByType`; duplicate and invalid names throw `ArgumentException`; each entry holds a compiled invoker delegate built once at registration); `ServiceCollectionExtensions.cs` (`AddEncinaRemote(this IServiceCollection, Action<RemoteRegistryBuilder>? = null)` registering the registry with `TryAddSingleton`); `.github/coverage-manifest/Encina.Remote.json`; the project reference in `tests/Encina.UnitTests/Encina.UnitTests.csproj` and `tests/Encina.GuardTests/Encina.GuardTests.csproj`; unit tests (names, duplicates, lookups, error categories), guard tests, a DI test with `ValidateOnBuild` and `ValidateScopes`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT:
- Issue #4596, plan docs/plans/remote-dispatch-implementation-plan-4596.md. The Dilemmas D1 to D9 are recommended, pending the maintainer: follow the Maintainer Decisions section if it exists.

TASK:
Create the Encina.Remote package with the error codes, the request registry and AddEncinaRemote, with unit, guard and DI tests.

KEY RULES:
- Create every error with EncinaErrors.Create(code, category: ErrorCategory.<X>, message: <constant text>); categories as in the plan's table; no header, body or credential in a message.
- The registry is an allow-list: only registered names resolve; duplicates and invalid names throw ArgumentException at registration.
- AddEncinaRemote uses TryAdd* and registers every dependency it resolves; IOptions<T> not T.

REFERENCE FILES:
- src/Encina.Refit/ServiceCollectionExtensions.cs
- docs/architecture/adr/062-error-category-contract.md
- src/Encina/Results/EncinaErrors.cs
```

</details>

---

### Phase 2: The callee endpoint (pull request 3)

> **Goal**: An Encina service answers `POST /_encina/requests/{name}` for registered requests.

<details>
<summary>Tasks</summary>

1. `src/Encina.AspNetCore/Encina.AspNetCore.csproj` (edited): a project reference to `Encina.Remote`.
2. `src/Encina.AspNetCore/Remote/RemoteEndpointOptions.cs` (public sealed): `PathPrefix` (default `/_encina/requests`), `MaxBodyBytes` (default 1,048,576, validated positive), `AllowAnonymous` (default `false`), `AuthorizationPolicy` (nullable).
3. `Remote/RemoteEndpointExtensions.cs`: `MapEncinaRemote(this IEndpointRouteBuilder, Action<RemoteEndpointOptions>? = null)` returning `RouteGroupBuilder`; calls `RequireAuthorization(policy)` unless `AllowAnonymous` is set (an anonymous mapping logs a warning, EventId 232); fails closed when `IRemoteRequestRegistry` is not registered (throws `InvalidOperationException` at startup).
4. `Remote/RemoteEndpointHandler.cs` (internal static): reads at most `MaxBodyBytes`, finds the name in the registry, deserializes with the registered type, calls the registered invoker through `IEncina.Send` with the context the existing `EncinaContextMiddleware` built, and answers `200` with the JSON response (`204` for `Unit`); a `Left` goes through `ToProblemDetails`; an unknown name is `encina.remote.request_not_registered`, a malformed or oversized body `encina.remote.invalid_payload`.
5. `Remote/RemoteEndpointLog.cs` (`[LoggerMessage]`): ids **232-235** inside the existing `AspNetCore` range 200-249 (the claim table of `docs/engineering/eventid-block-registry.md` lists 208-231 as taken and 200-207 are used in `src`): 232 anonymous mapping, 233 unknown request name (the name, truncated, never the body), 234 invalid payload (the error code), 235 request failed (the error code). The registry row `| AspNetCore 200-249 | 232-235 | #4596 |` is added in the same pull request; the log call sites are in `RemoteEndpointHandler.cs` and `RemoteEndpointExtensions.cs`.
6. `src/Encina.AspNetCore/PublicAPI.Unshipped.txt` and `.github/coverage-manifest/Encina.AspNetCore.json` (through `mechanical-fixer`); unit tests (a `TestServer`-free handler test with a `DefaultHttpContext`, anonymous-denied, unknown name, oversized body, `Unit` answer), guard tests, a DI/mapping test.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT:
- Issue #4596, Phase 2 (pull request 3). Pull request 2 (Encina.Remote contract) is merged.

TASK:
Add MapEncinaRemote, its options, the handler, the log class (ids 232-235) and their tests.

KEY RULES:
- Fail closed: authorization is required unless AllowAnonymous is explicitly set (then a warning is logged); a missing registry fails at startup.
- Only registered names run; never resolve a type from the wire.
- Log error codes and the truncated request name only; never the body, headers or EncinaError.Message.
- Tenant comes from the context EncinaContextMiddleware already built; do not read the tenant header here.

REFERENCE FILES:
- src/Encina.AspNetCore/EncinaContextMiddleware.cs
- src/Encina.AspNetCore/ProblemDetailsExtensions.cs
- src/Encina.AspNetCore/EncinaContextMiddlewareLog.cs
```

</details>

---

### Phase 3: The client and `SendToService` (pull requests 4 and 5)

> **Goal**: `SendToService` resolves the service through discovery, selects an endpoint and posts the request.

<details>
<summary>Tasks</summary>

1. **Pull request 4 — client**: `Encina.Remote.csproj` (edited: references `Encina.ServiceDiscovery` of #607 and `Microsoft.Extensions.Http`), `Client/RemoteServiceOptions.cs` (`Timeout` default 30 seconds validated positive, `RequireTenant`, `AllowUnconfiguredClient`; `RemoteOptions.Services` is a dictionary name to `RemoteServiceOptions`), `Client/IRemoteDispatcher.cs` (public, `SendToService<TResponse>`) and `Client/RemoteDispatcher.cs` (internal sealed, created by DI: resolves endpoints through `IServiceDiscoveryProvider`, selects with `IEndpointSelector`, serializes with the registry entry, posts, maps the answer by Design Choice 7; no `DateTime.UtcNow` is read; its argument checks run through the interface), the registration in `ServiceCollectionExtensions.cs` (`AddEncinaRemote` gains `RemoteOptions`, the dispatcher, named clients through `IHttpClientFactory`), PublicAPI, manifest, unit tests (selection, headers, tenant required, each error code, cancellation propagates), guard tests, a DI test. **Needs #607 code** (`IServiceDiscoveryProvider`, `IEndpointSelector`).
2. **Pull request 5 — observability**: `Diagnostics/RemoteDiagnostics.cs` (`ActivitySource` and `Meter` `Encina.Remote`; counter `encina.remote.requests` with tags `service.name`, `outcome` and, only when multi-tenancy is registered, the tenant tag of ADR-054 D4; span `encina.remote.send`), `Diagnostics/RemoteLog.cs` with the EventId range **to be assigned by the orchestrator** (claimed in `EventIdRanges.cs`, the registry and `EncinaEventIdAllocationTests` in this pull request once assigned), the call sites in `RemoteDispatcher.cs`, the `Encina` and `Encina.Remote` manifests and PublicAPI lines, unit tests. Logs carry the service name and error code, never an endpoint address, header or body.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT:
- Issue #4596, Phase 3 (pull requests 4 and 5). Pull request 4 starts after the #607 code (IServiceDiscoveryProvider, IEndpointSelector) is on main.

TASK:
Write the remote dispatcher, SendToService, the options and their tests; then the diagnostics.

KEY RULES:
- Endpoints come only from IServiceDiscoveryProvider for a name in RemoteOptions.Services (Design Choice 8); no URL from the caller.
- A missing tenant when RequireTenant is true returns encina.remote.tenant_required before any I/O (fail closed).
- Cancellation propagates as OperationCanceledException; an HTTP timeout is encina.remote.timeout.
- Never log or tag EncinaError.Message, bodies, headers or endpoint addresses; no tenant-qualified keys.
- No EventId range is invented: use the one the orchestrator assigns.

REFERENCE FILES:
- src/Encina.Refit/RestApiRequestHandler.cs
- src/Encina.Refit/OutboundTelemetry.cs
- docs/plans/service-discovery-implementation-plan-607.md
- docs/plans/http-implementation-plan-1233.md
```

</details>

---

### Phase 4: The extra selectors (pull requests 6 and 7)

> **Goal**: `Random`, `Weighted` and `LeastConnections` are selectable per service.

<details>
<summary>Tasks</summary>

1. **Pull request 6 — Random, Weighted, dispatch**: in `Encina.ServiceDiscovery` (#607): `Selection/EndpointSelectionStrategy.cs`, `Selection/RandomEndpointSelector.cs`, `Selection/WeightedEndpointSelector.cs`, `Selection/PerServiceEndpointSelector.cs`, `ServiceDiscoveryOptions.cs` and `ServiceCollectionExtensions.cs` (edited: `Strategies`, keyed registrations), PublicAPI, manifest, unit tests, guard tests, a contract test (every selector returns an element of the given list and refuses an empty list), DI test. **Needs the #607 code.**
2. **Pull request 7 — LeastConnections**: `Selection/IEndpointLoadTracker.cs`, `Selection/EndpointLoadTracker.cs`, `Selection/LeastConnectionsEndpointSelector.cs`, the tracker calls in `Encina.Remote` `RemoteDispatcher.cs`, registrations, PublicAPI, manifests, unit and guard tests, a property test (the counter never goes negative and returns to zero), the contract test extended.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT:
- Issue #4596, Phase 4 (pull requests 6 and 7). The #607 selector code is on main.

TASK:
Add the strategies, the per-service dispatcher, the load tracker and their tests.

KEY RULES:
- Do not change IEndpointSelector; strategies are keyed services dispatched by service name.
- Weighted: smooth weighted round robin, weight from endpoint metadata "weight" (missing or invalid = 1, 0 excludes); all excluded or an empty list is encina.servicediscovery.no_healthy_endpoint.
- Random takes an injectable Random; the tracker counts per endpoint address and prunes entries at zero.

REFERENCE FILES:
- docs/plans/service-discovery-implementation-plan-607.md (Selection)
- src/Encina.Compliance.Consent/ServiceCollectionExtensions.cs (registration pattern)
```

</details>

---

### Phase 5: Cross-Cutting Integration

> **Goal**: Every function of the matrix is evaluated and the integrated ones are done.

<details>
<summary>Tasks</summary>

1. Multi-tenancy, idempotency, observability, validation, logging: Phases 2 and 3; fail-closed behavior is tested for the missing tenant, the unknown service, the anonymous endpoint and the unknown request name.
2. Resilience is deferred to #1233 (its `AddEncinaHttpClient` adds the standard resilience handler); this plan adds no retry, and a retry of a command needs the idempotency key, which the dispatcher forwards.
3. No ModuleId is forwarded (the matrix row).

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT:
- Issue #4596; the code of Phases 1-4 exists.

TASK:
Verify the matrix against the code and fix any gap; add no feature.

KEY RULES:
- A gap in a gate fails closed; no new public API in this phase.

REFERENCE FILES:
- AGENTS.md section 6
```

</details>

---

### Phase 6: Testing (pull request 8 and the targets of every pull request)

> **Goal**: Every flag reaches its target in the pull request that sets it; two hosts talk to each other.

<details>
<summary>Tasks</summary>

1. **Unit, Guard** in pull requests 2 to 7. **Contract** (pull requests 2 and 6): the registry and every `IEndpointSelector` obey their contract. **Property** (pull request 7): the load tracker invariants. **Integration** (pull request 8): `tests/Encina.IntegrationTests/Remote/TwoHostRemoteTests.cs` starts two in-process hosts (the callee with `MapEncinaRemote`, the caller with `AddEncinaRemote`, an in-memory discovery provider returning the callee's address), sends a command and a query, checks tenant propagation with `TrustTenantIdHeader` on and off, the fail-closed cases (no tenant, anonymous endpoint, unknown name) and a timeout; no Docker is needed, so it carries no `[Collection]` fixture. **Load, Benchmark**: not applicable (a network client over `HttpClient`; justified in the pull request).
2. Per-file targets (each reached by the tests of the pull request named; new files have no baseline; the existing manifest rows quote `origin/main`):

   | File (pull request) | Unit | Guard | Contract | Property | Integration | Justification |
   |------|-----:|------:|---------:|---------:|------------:|---------------|
   | `RemoteErrors.cs` (2) | 90 | 0 | 0 | 0 | 0 | Constants and factories read by every error test; no parameters to guard |
   | `RemoteRequestRegistry.cs` (2) | 95 | 30 | 90 | 0 | 0 | Every branch of registration and lookup; guard reaches the argument checks, the contract suite the lookup rules |
   | `Encina.Remote` `ServiceCollectionExtensions.cs` (2, 4) | 90 | 30 | 0 | 0 | 0 | Registration and the DI test; guard reaches the null arguments |
   | `RemoteEndpointHandler.cs` (3) | 90 | 0 | 0 | 0 | 70 | Internal; every status path with a `DefaultHttpContext`; the two-host test adds the end-to-end flag; no checked parameter, so no guard test |
   | `RemoteEndpointExtensions.cs` (3) | 85 | 20 | 0 | 0 | 70 | Mapping and the fail-closed startup checks; guard reaches the null checks |
   | `RemoteEndpointOptions.cs`, `RemoteServiceOptions.cs` (3, 4) | 95 | 0 | 0 | 0 | 0 | Defaults and validation; no public method with parameters beyond property setters |
   | `RemoteEndpointLog.cs` (3) | 90 | 0 | 0 | 0 | 0 | Generated methods called by the handler tests |
   | `RemoteDispatcher.cs` (4, 5) | 90 | 20 | 0 | 0 | 75 | Selection, headers, each error code, cancellation; the guard flag reaches the argument checks of `SendToService` through the interface (the type is internal, its constructor is not tested directly); the two-host test is the integration flag |
   | `IRemoteDispatcher.cs` (4) | 0 | 0 | 0 | 0 | 0 | An interface with no executable code |
   | `RemoteDiagnostics.cs`, `RemoteLog.cs` (5) | 85 | 0 | 0 | 0 | 0 | Counters and spans asserted with a listener; generated log methods |
   | `Random`, `Weighted`, `PerService` selectors (6) | 95 | 25 | 90 | 0 | 0 | Deterministic with an injected `Random`; the contract suite runs every selector |
   | `LeastConnectionsEndpointSelector.cs`, `EndpointLoadTracker.cs` (7) | 95 | 25 | 90 | 80 | 0 | Counter invariants under the FsCheck property tests |
   | `EventIdRanges.cs` (5, edit) | 95 (current, unchanged) | 0 | 0 | 0 | 0 | One new field read by the allocation test; the existing target is not lowered |

3. Run `crap-gate` for every touched method and `coverage-report.cs --check-justifications`; the dispatcher's send path is split into small methods (resolve, select, build, send, map) so none exceeds CRAP 10.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT:
- Issue #4596, Phase 6. Each pull request carries the tests that reach its own targets.

TASK:
Measure per-flag coverage from the repository root, close the gaps, add the two-host integration test and run crap-gate and the justification check.

KEY RULES:
- Tests execute real code; guard tests live in tests/Encina.GuardTests; never lower a manifest target.
- The integration test uses in-process hosts and an in-memory discovery provider; no mocks of HttpClient.

REFERENCE FILES:
- .github/coverage-manifest/Encina.AspNetCore.json
- docs/testing/coverage-measurement-methodology.md
```

</details>

---

### Phase 7: Documentation & Finalization (pull request 9)

> **Goal**: A developer can expose and call a remote request and choose a strategy.

<details>
<summary>Tasks</summary>

1. XML docs with `<example>` on `AddEncinaRemote`, `MapEncinaRemote`, `SendToService` and the strategies.
2. A guide page and README sections for `Encina.Remote`, `Encina.AspNetCore` and `Encina.ServiceDiscovery` (through `docs-writer`): the wire contract, the trust boundary of the tenant header, authentication through #1233, the strategies and the weight metadata.
3. `changelog.d/4596-remote-dispatch.added.md` (through `mechanical-fixer`); `docs/INVENTORY.md`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT:
- Issue #4596, Phase 7 (pull request 9). Code merged.

TASK:
Write the guide, the README sections, the changelog fragment and the inventory line.

KEY RULES:
- No hand-typed coverage figures; English only; no private application names.

REFERENCE FILES:
- .claude/skills/encina-docs/SKILL.md
- changelog.d/README.md
```

</details>

---

### Proposed split into pull requests (limit 15 files and 1500 lines each)

| PR | Content | Files | Approx. lines |
|----|---------|------:|--------------:|
| 1 | ADR, `adr/index.md` row, `docs/INVENTORY.md` line | 3 | 220 |
| 2 | `Encina.Remote` project, 2 PublicAPI files, `Encina.slnx`, `RemoteErrors`, `IRemoteRequestRegistry`, `RemoteRequestRegistry`, `ServiceCollectionExtensions`, manifest, unit, guard and DI tests, 2 test project references | 14 | 900 |
| 3 | `Encina.AspNetCore.csproj`, options, extensions, handler, log, `PublicAPI.Unshipped.txt`, manifest, registry doc row, unit, guard and mapping tests | 11 | 1,000 |
| 4 | `Encina.Remote.csproj` edit, options, `IRemoteDispatcher`, `RemoteDispatcher`, `ServiceCollectionExtensions` edit, PublicAPI, manifest, unit (2), guard and DI tests | 11 | 1,100 |
| 5 | `RemoteDiagnostics`, `RemoteLog`, `RemoteDispatcher` edit, `EventIdRanges.cs`, allocation test map, registry doc, `Encina` and `Encina.Remote` PublicAPI, `Encina.json` and `Encina.Remote.json` manifests, unit test | 11 | 700 |
| 6 | Strategy enum, `Random`, `Weighted`, `PerService` selectors, `ServiceDiscoveryOptions` and `ServiceCollectionExtensions` edits, PublicAPI, manifest, unit (2), guard, contract and DI tests | 13 | 1,000 |
| 7 | Tracker interface and class, `LeastConnections` selector, `RemoteDispatcher` edit, PublicAPI, manifests (2), unit (2), guard, property tests, contract test edit | 12 | 800 |
| 8 | Two-host integration test, in-memory discovery fixture, 2 manifests (`Encina.Remote.json`, `Encina.AspNetCore.json` integration targets), integration csproj reference | 5 | 450 |
| 9 | Guide page, three README sections, changelog fragment | 5 | 320 |

PR 1 is first (it records the maintainer's answers); PR 2 needs nothing; PR 3 needs PR 2; PR 4 needs PR 2 and the #607 code; PR 5 needs PR 4 and the EventId range assigned by the orchestrator; PR 6 needs the #607 code; PR 7 needs PR 4 and PR 6; PR 8 needs PR 3 and PR 4; PR 9 is last. No interface of `main` changes and no implementer is touched under Design Choice 2 A; under option B, `Encina` and `FakeEncina` (the two implementers on `main`) are edited in PR 4, adding 2 files. A pull request that measures over 15 files or 1,500 lines when briefed is split again.

---

## Research

### Relevant Standards & Specifications

| Reference | What it defines | Use in this feature |
|-----------|-----------------|---------------------|
| ADR-062 | Error category contract (R1, R3, R4, R7) | The code table of the Summary |
| ADR-054 (D3, D4) | Telemetry names; tenant tags only where multi-tenancy is on; no baggage | Phase 3 diagnostics |
| ADR-052 | Cancellation propagates, is not an error | Design Choice 7 and Phase 3 |
| AGENTS.md sections 1, 3 and 6 | Opt-in, fail closed, 12 functions | Design Choices 4, 6 and 8 |
| SPEC-000 section 6 and DEC-009 | Scope: only local-emulator backends | Scope check |
| W3C Trace Context | `traceparent` propagation | Carried by the HTTP client, no custom code |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `IEncina.Send` | `src/Encina/Abstractions/IEncina.cs:46` | The callee runs the request through it |
| `IRequestContext` | `src/Encina/Abstractions/IRequestContext.cs` | Tenant, correlation, idempotency to forward |
| `EncinaContextMiddleware`, `TenantIdHeader`, `TrustTenantIdHeader` | `src/Encina.AspNetCore/EncinaContextMiddleware.cs`, `EncinaAspNetCoreOptions.cs:21-44` | The callee's trust boundary |
| `ToProblemDetails`, `ErrorCategoryHttp` | `src/Encina.AspNetCore/ProblemDetailsExtensions.cs:63` | Failure answers |
| `RestApiRequestHandler`, `OutboundTelemetry` | `src/Encina.Refit/` | Precedent for outbound telemetry and error mapping |
| `IServiceDiscoveryProvider`, `IEndpointSelector` | #607 (plan only) | Endpoints and selection |
| `AddEncinaHttpClient`, `IOutboundAuthProvider` | #1233 (plan only) | Authentication, mTLS, pacing |
| `ITenantProvider` | `src/Encina.Tenancy/Abstractions/ITenantProvider.cs:57` | Detect multi-tenancy for `RequireTenant` |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.AspNetCore` | ids 232-235 inside 200-249 | Spare ids after the claims 208-231 of the registry; used in `src` 200-207; the claim row is added in pull request 3 |
| `Encina.Remote` (new) | to be assigned by the orchestrator | A new range is claimed in `EventIdRanges.cs` in pull request 5, packed from its first id |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Production code (new) | 24 | `Encina.Remote` 11, callee 5, selectors and tracker 7, ADR 1 |
| Production code (edited) | 8 | `Encina.AspNetCore.csproj`, `ServiceCollectionExtensions` (2), `ServiceDiscoveryOptions`, `EventIdRanges.cs`, `RemoteDispatcher` edits, csproj of Remote |
| Public API and manifests | 14 | PublicAPI files and manifests of four packages |
| Tests | 14 | Unit, guard, DI, contract, property, integration |
| Documentation | 8 | ADR index, inventory, registry doc rows, guide, three READMEs, fragment |
| **Total** | **by the split table: 3 + 14 + 11 + 11 + 11 + 13 + 12 + 5 + 5 = 85 file touches over 9 pull requests** | The split table is the authority |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT:
- Encina is a pre-1.0 .NET 10 / C# 14 library; Either<EncinaError, T>; no [Obsolete], no compatibility layers.
- Issue #4596: SendToService and extra endpoint selection strategies. Plan: docs/plans/remote-dispatch-implementation-plan-4596.md; the Dilemmas D1 to D9 are recommended, pending the maintainer.

IMPLEMENTATION OVERVIEW (9 pull requests, each builds alone):
1. ADR. 2. Encina.Remote contract (registry, errors). 3. MapEncinaRemote in Encina.AspNetCore.
4. SendToService and the dispatcher (needs #607 code). 5. Diagnostics and EventIds. 6. Random, Weighted, per-service dispatch.
7. LeastConnections and the tracker. 8. Two-host integration test. 9. Documentation.

KEY PATTERNS:
- Only registered request names run; the wire carries a name, never a type name.
- Endpoints only from discovery for configured service names; fail closed on unknown names, missing tenant and anonymous endpoints.
- Remote failures are UpstreamFailure, Unavailable or Timeout (ADR-062 R7) with the remote code in metadata; cancellation propagates.
- The tenant header is trusted only under the callee's existing TrustTenantIdHeader flag.
- Never log or tag EncinaError.Message, bodies, headers or addresses.

REFERENCE FILES:
- src/Encina.AspNetCore/EncinaContextMiddleware.cs
- src/Encina.Refit/RestApiRequestHandler.cs
- docs/plans/service-discovery-implementation-plan-607.md
- docs/plans/http-implementation-plan-1233.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Not applicable: a remote call is not cached here; the endpoint cache is #607's |
| 2 | OpenTelemetry | ✅ | Pull request 5: `Encina.Remote` `ActivitySource` and `Meter`; W3C context by the HTTP client; tenant tag only where multi-tenancy is on (ADR-054 D4) |
| 3 | Structured Logging | ✅ | Callee ids 232-235 (pull request 3); client range to be assigned by the orchestrator (pull request 5) |
| 4 | Health Checks | ❌ | Not applicable: reachability of the registry is #607's health check; a per-call remote check would duplicate it |
| 5 | Validation | ✅ | Names, options and bodies validated; request validation runs in the callee's pipeline |
| 6 | Resilience | ⏭️ | Deferred to #1233 (open): `AddEncinaHttpClient` brings the standard resilience handler; this plan adds no retry |
| 7 | Distributed Locks | ❌ | Not applicable: no shared state beyond a per-process counter |
| 8 | Transactions | ❌ | Not applicable: a remote call is outside the caller's unit of work, stated in the guide |
| 9 | Idempotency | ✅ | The idempotency key is forwarded in the callee's configured header, so its inbox deduplicates |
| 10 | Multi-Tenancy | ✅ | Design Choice 5: forwarded tenant, `RequireTenant` fails closed, callee trust flag; no tenant-qualified key is created |
| 11 | Module Isolation | ❌ | Not applicable: `ModuleId` is an in-process scope and is not carried over the wire; the callee resolves its own modules |
| 12 | Audit Trail | ❌ | Not applicable on the caller: the callee audits through the pipeline behaviors that run for the request; the caller records only telemetry |

---

## Prerequisites & Dependencies

- #607 code (`Encina.ServiceDiscovery`: `IServiceDiscoveryProvider`, `IEndpointSelector`) before pull requests 4, 6 and 7; only its plan is on `main`.
- #1233 code (`Encina.Http`) is needed for authenticated production calls, not for the build or the tests of this plan.
- An EventId range for `Encina.Remote` assigned by the orchestrator before pull request 5.
- No package outside the .NET SDK is added: `Encina.Remote` uses `Microsoft.Extensions.Http` and `System.Text.Json`.

---

## Next Steps

1. The maintainer answers D1 to D9 when work on #4596 starts; the answers go into `## Maintainer Decisions` and the markers are removed.
2. Pull request 1 (ADR), then 2 and 3 in order; 4 to 7 after the #607 code; 8 and 9 last.

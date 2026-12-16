# Implementation Plan: `Encina.GraphQL` full HotChocolate integration

> **Issue**: [#195](https://github.com/dlrivada/Encina/issues/195)
> **Type**: Feature
> **Complexity**: High (6 phases, 1 package, about 45 files)
> **Estimated Scope**: about 1,100-1,500 lines of production code and 1,500-2,000 lines of tests
> **Status**: **Blocked by the open spike [#3400](https://github.com/dlrivada/Encina/issues/3400)**. No phase starts until Dilemma 1 is answered, and phases 1 to 6 exist only if that answer builds the full package.

## Summary

`Encina.GraphQL` today is `GraphQLEncinaBridge` (query and mutation calls into `IEncina.Send` with a timeout), `AddEncinaGraphQL`, `EncinaGraphQLOptions` (six of its eight options are read by no code) and the Relay pagination types under `Pagination/`. `SubscribeAsync` returns a not-implemented `Left`. This plan covers what the issue still asks for: schema construction from Encina requests, resolvers that carry identity and authorization, a DataLoader base, subscriptions and the HotChocolate error shape (the latter delivered by [#3396](https://github.com/dlrivada/Encina/issues/3396), not here). Query and mutation bridging and Relay pagination are already done and are reused.

- **Affected packages**: `Encina.GraphQL` (test projects `Encina.UnitTests`, `Encina.GuardTests`, `Encina.IntegrationTests`).
- **Provider category**: transports (`AGENTS.md` §5), GraphQL row. No database code. Redis appears only as an optional subscription backplane (Dilemma 5).
- **Delivery**: six pull requests (G1, G2, G3, G4a, G4b, G5), each at most 15 files and 1,500 changed lines.

## Design Choices

<details>
<summary><strong>1. Shape of <code>Encina.GraphQL</code> for 1.0 (spike #3400, Dilemma D-1g)</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **a) Thin adapter, fixed** (value types, error mapping, dead options and stubs removed) | Low effort; honest about what ships; wins when the only need is to dispatch from an existing GraphQL host and 1.0 capacity is limited | No schema generation, subscriptions or DataLoader; this plan is closed as not done |
| **b) Build the real package for 1.0** | First-class GraphQL front door; wins when the 1.0 promise includes it | Largest scope; adapter work done now may be thrown away |
| **c) Remove from the 1.0 contract** (SPEC-000 §6 amendment) | Frees capacity; wins when capacity is needed elsewhere | A public package is hidden or unshipped; DEC-009 puts it in scope, so it needs the maintainer's amendment; this plan is closed |
| **d) a) now and b) after 1.0** (with the SPEC-000 amendment) | Something safe ships at 1.0 | Two pieces of work and an amendment; phases below move after 1.0 unchanged |

### Chosen Option: **b) Build the real package** (recommended, pending the maintainer)
### Rationale
DEC-009 puts the package in scope by default, the issue sits in v0.18.0 and the project is pre-1.0, so the better design wins over compatibility with the current adapter. (d) is the fallback if capacity is short. Under (a) or (c) phases 1 to 6 are not executed.

**Class**: Dilemma (owned by #3400; this plan only mirrors it)

</details>

<details>
<summary><strong>2. The <code>SubscribeAsync</code> stub (spike #3400, Dilemma D-14)</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **a) Remove `SubscribeAsync` from the interface now, re-add with the real design** | No placeholder shape to be reshaped; wins when #195 would redesign it anyway | A later API addition |
| **b) Keep it and throw `NotSupportedException`** | Callers fail loudly | Public API with no design |
| **c) Keep as is** | No work; wins only if the full build is imminent | Callers must know to check the not-implemented code |

### Chosen Option: **a) Remove now** (recommended, pending the maintainer)
### Rationale
Phase 4 designs subscriptions on HotChocolate's `[Subscribe]` resolvers, not on a bridge method returning `IAsyncEnumerable`. Under a) the removal is in G1, which waits for no other issue (if this plan is closed, a #3400 child issue owns it); under b) or c) phase 4 removes the member.

**Class**: Dilemma (owned by #3400)

</details>

<details>
<summary><strong>3. How a request type becomes a GraphQL field</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **a) Host registration only** (`options.ExposeQuery<T>()`, `ExposeMutation<T>()`, same model as `SignalROptions.AllowRequest`) | Nothing is exposed by accident; one list to audit; consistent with the #2404 model; wins in hosts that hold personal data | Boilerplate per type; the issue's attribute sketch is not delivered |
| **b) `[GraphQLQuery]`/`[GraphQLMutation]` attributes found in assemblies the host passes** | Matches the issue; less registration code; wins when every request of one assembly is public API | Adding an attribute silently publishes a type; cannot mark library types |

### Chosen Option: **a) Host registration** (recommended, pending the maintainer)
### Rationale
#2404 rejected a marker attribute for client-named types because it exposes types by accident. A schema is host-built, so the argument is weaker here, hence a Dilemma. Phases 1 and 2 depend on it.

**Class**: Dilemma

</details>

<details>
<summary><strong>4. Schema construction</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **a) Runtime type module** built from the exposure list through HotChocolate's type system | No new build tooling; the list is the single source; wins for typical hosts | Reflection at startup; weaker under Native AOT (#3170) |
| **b) Roslyn source generator** emitting resolver classes | AOT and compile-time errors; wins if #3170 makes AOT a 1.0 value | A generator project to build and test; much larger |
| **c) No generation; resolver helpers and docs** | Smallest; wins if hosts want hand-written schemas | Does not meet the "auto-generate" acceptance criteria |

### Chosen Option: **a) Runtime type module** (recommended, pending the maintainer)
### Rationale
Smallest design that meets the acceptance criteria. The HotChocolate extension point must be verified against the pinned version 15.1.14 before coding.

**Class**: Dilemma

</details>

<details>
<summary><strong>5. Source of subscription events</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **a) HotChocolate topics**: an Encina notification handler forwards an exposed `INotification` through `ITopicEventSender`; Redis backplane via HotChocolate's own package | Uses HotChocolate's lifecycle and back-pressure; wins for event fan-out | Extra package for Redis; delivery is not durable |
| **b) `IStreamRequest<TItem>` run through `IEncina.Stream`**, exposed by `ExposeStreamSubscription(Type, bool allowAnonymous = false)` (a registry entry beside `ExposeQuery`; the type must implement `IStreamRequest<TItem>`; no notification filter, the handler scopes the feed by the context) | Reuses handlers and, after #4897, its gates; wins for per-subscriber computed feeds | One handler per subscriber; no fan-out; needs the #4897 fix, whose decision D5 also fails host startup when a stream request would be refused |
| **c) Encina `IPubSubProvider` backplane** | One pub/sub configuration for the app | Couples to the caching category; HotChocolate's receiver must be re-implemented |

### Chosen Option: **a) HotChocolate topics** (recommended, pending the maintainer)
### Rationale
The issue asks for "integration with existing pub/sub" and notifications; HotChocolate already owns the transport. Phase 4 depends on this choice; under b) it also depends on #4897.

**Class**: Dilemma

</details>

<details>
<summary><strong>6. DataLoader support</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **a) `EncinaBatchDataLoader<TKey, TValue, TQuery>` base class** over GreenDonut's batch loader | Error mapping and context in one place; meets the acceptance criterion | One more public type to keep |
| **b) Documentation of HotChocolate's own data loader generator only** | No code; wins if hosts already use it | Each host rewrites the `Left` handling and may leak `Message` |

### Chosen Option: **a) Base class** (recommended, pending the maintainer)
### Rationale
The hard part is turning a `Left` into a loader error without the message; a base class does it once. Phase 3 depends on it.

**Class**: Dilemma

</details>

<details>
<summary><strong>7. Filtering and sorting</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **a) Request records carry filter and sort arguments the handler applies**; the package adds docs and keeps `Connection<T>` | Handlers keep control of queries and tenancy; no `IQueryable` escapes the scope | Hosts write the filter code |
| **b) HotChocolate.Data filtering middleware over an `IQueryable` returned by the handler** | Rich client filtering for free; wins on EF-only read models | The query outlives the handler and its transaction; bypasses pipeline decisions; EF only |

### Chosen Option: **a) Arguments on the request** (recommended, pending the maintainer)
### Rationale
An `IQueryable` response conflicts with the provider-agnostic design (`AGENTS.md` §1), but EF-only hosts have a real case for b), so it stays open. Phase 2 depends on it.

**Class**: Dilemma

</details>

<details>
<summary><strong>8. Introspection and IDE defaults</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **a) Off by default; the host enables them** | The schema is not published by accident | One extra line in development |
| **b) Keep today's `true` defaults** (which no code reads yet) | Friendly first run; wins for internal-only services | Wiring the unread options turns the schema public in production |

### Chosen Option: **a) Off by default** (recommended, pending the maintainer)
### Rationale
The options become live in phase 1, so their default is chosen then. `MaxExecutionDepth` is wired at the same time.
**Class**: Dilemma

</details>

<details>
<summary><strong>9. Authorization, identity and context of every exposed field</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **a) Resolvers send with the ambient `IRequestContext`; an anonymous caller is denied unless the type was exposed with `allowAnonymous: true`** | Fails closed; same model as the SignalR allow-list | Each public query needs an explicit flag |
| **b) Anonymous by default** | Less ceremony | Breaks the fail-closed rule |

### Chosen Option: **a) Deny by default**
### Rationale
b) is eliminated by rule. Identity is never taken from GraphQL arguments. Over plain HTTP `UseEncinaContext()` binds it. It binds **nothing** on a WebSocket upgrade, extended CONNECT or SSE GET (`ConnectionRequestDetector`; anonymous connection marker), so phase 4 opens an inbound scope itself with `IRequestContextScopeFactory.RunInboundAsync`: one per delivered event, never nested, and for a stream one around the whole enumeration (`IEncina.Stream` is lazy and refuses an identity whose scope has ended as a stale replay, so the iteration runs inside the scope and feeds a bounded channel); it denies when it cannot. Over plain HTTP no second scope is opened (the request already has one; Dilemma 13). A notification forwarded to subscribers requires an explicit filter; broadcast is an explicit choice. A tenant is required when multi-tenancy is enabled (`MultiTenancyMarker`), not on single-tenant hosts. Whenever the principal comes from ambient credentials (cookie, client certificate, integrated authentication), the connection is refused unless its `Origin` is in a host allow-list (empty by default, a missing `Origin` is refused; an entry is matched exactly on scheme, host (case-insensitive) and port, with no wildcards and no implicit same-origin pass), because browsers send those credentials on cross-site WebSockets.

**Class**: Settled
**Settled by**: AGENTS.md §3 (gates fail closed); the #2404 comment of 2026-10-17 (allow-list plus per-type authorization); #1705 (one inbound scope per unit of work on a connection); RFC 6455 section 10.2 (https://www.rfc-editor.org/rfc/rfc6455#section-10.2, origin check)

</details>
<details>
<summary><strong>10. Error shape and message exposure</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **a) Reuse the `ErrorCategory` to `extensions.code` mapping delivered by #3396** | One mapping per protocol | Waits for #3396 |
| **b) This plan writes its own mapping and publishes `error.Message`** | Independent | Second table; leaks personal data |

### Chosen Option: **a) Reuse #3396**
### Rationale
ADR-062 gives GraphQL one column owned by `Encina.GraphQL`; #3396 builds the mapping (#3429 was closed as its duplicate). This plan adds no message opt-in of its own: `IncludeExceptionDetails` is **deleted**, because #3396 never publishes exception text. The only opt-in is the handler-message one #3396 owns. Unhandled exceptions in resolvers, data loaders and subscriptions are masked by HotChocolate's error handling, proven by a test. The issue's `throw new GraphQLException(error.Message)` sketch is not implemented.

**Class**: Settled
**Settled by**: ADR-062 (the protocol table), #3396, AGENTS.md §3 (Railway Oriented Programming)

</details>
<details>
<summary><strong>11. Package placement and unread options</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **a) Extend `Encina.GraphQL`; every option is read or deleted** | One package, no dead surface | Larger package |
| **b) New `Encina.GraphQL.HotChocolate` package** | Keeps the thin adapter small | A second package for one library the package already references |

### Chosen Option: **a) Extend the package**
### Rationale
The package already references `HotChocolate.AspNetCore`; #3392 handles unused references and is coordinated, not duplicated.

**Class**: Trivial
**Settled by**: AGENTS.md §3 (every line serves a current purpose; no legacy code)

</details>
<details>
<summary><strong>12. Principal source for a subscription connection</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **a) `HttpContext.User` of the connection request** (cookie or the host's own upgrade authentication) | No token handling in Encina; same source as `CreateInboundRequestInfo()` | Cross-site WebSocket hijacking with ambient cookies, so it needs the `Origin` allow-list of choice 9, which every cookie-based host must configure; browser WebSockets cannot send an `Authorization` header; wins for cookie-based apps |
| **b) A token in the `connection_init` payload, authenticated by a host-supplied delegate** | Works for bearer-token clients; wins for single-page and mobile apps | A second authentication path; expiry must be rechecked per event |

### Chosen Option: **a) Connection request principal** (recommended, pending the maintainer)
### Rationale
It adds no authentication code. Either way the scope is opened per delivered event, or once around a whole stream enumeration (choice 9), and a connection without a principal is anonymous, so only `allowAnonymous` types pass. Phase 4 depends on it.

**Class**: Dilemma

</details>
<details>
<summary><strong>13. Idempotency key of a mutation with several idempotent fields</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **a) A derived key per field**: `gql:` plus the hex SHA-256 of the request key, the alias-aware response path and the canonical arguments (always 68 characters, so never over the 255 limit); the resolver passes `context.WithIdempotencyKey(derived)` to `IEncina.Send(request, context, ct)`, with no nested scope | Batched mutations stay usable; a retry of the same document yields the same keys; wins for clients that send several idempotent fields | A key format to document; Inbox compares no payload, so reusing a key with changed arguments is a new operation, documented as such |
| **b) Reject** a mutation document that has more than one idempotent field, with `InvalidRequest` | Nothing to derive; wins when clients send one idempotent field per request | Clients split their batches |

### Chosen Option: **a) Per-field key** (recommended, pending the maintainer)
### Rationale
Both fields would otherwise inherit the one HTTP key, and `InboxPipelineBehavior` looks a response up by that key alone, so the second field would get the first field's cached result without running (verified in `src/Encina.Messaging/Inbox/InboxPipelineBehavior.cs`). Two fields never share one key under either option. `UseEncinaContext()` already holds an inbound scope around the HTTP request, and `RequestContextScopeFactory.CheckChain` refuses a nested `RunInboundAsync` with `ScopeConflict` before the mutation runs (verified), so the field context is derived with `WithIdempotencyKey`, never by a nested scope. A request with no key (absent, or over 255 and normalized to null by the middleware) derives no keys. Phase 2 depends on it; tests: a retried two-field mutation runs each handler once with its own result; a key of 250 characters works; the same key and alias with changed arguments runs again; no nested scope is opened.

**Class**: Dilemma

</details>

## Implementation Phases

Gates: every phase needs Dilemma 1 answered with (b) or (d); phases 2 to 4 also need #3396 merged; phase 4 under Dilemma 5 b) needs the #4897 refusal. The `SubscribeAsync` removal (Dilemma 2 a) waits for no other issue.
### Phase 1: Exposure list and live options (pull request G1)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.GraphQL/GraphQLExposureRegistry.cs`: `public sealed class GraphQLExposureRegistry` with `ExposeQuery(Type requestType, bool allowAnonymous = false)`, `ExposeMutation(Type, bool)`, frozen after configuration; a type must implement `IRequest<TResponse>`, duplicate field names throw at configuration.
2. **Modify** `src/Encina.GraphQL/EncinaGraphQLOptions.cs`: add the generic `ExposeQuery<T>()`/`ExposeMutation<T>()`; delete `IncludeExceptionDetails` (choice 10); wire or delete `Path`, `EnableGraphQLIDE`, `EnableIntrospection`, `MaxExecutionDepth`, `EnablePersistedQueries` (Dilemma 8 sets the defaults).
3. **Modify** `src/Encina.GraphQL/ServiceCollectionExtensions.cs`: register the registry, validate with `ValidateOnBuild` and `ValidateScopes`.
4. Under Dilemma 2 a): remove `SubscribeAsync` from `IGraphQLMediatorBridge.cs` and `GraphQLMediatorBridge.cs` with its tests, and delete `EnableSubscriptions` (phase 4 registers subscriptions through the exposure list). Tests: unit, guard; manifest; changelog fragments.
5. Under Dilemma 3 b), replace registration with attribute discovery restricted to assemblies the host passes.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina.GraphQL (net11.0, nullable) has GraphQLEncinaBridge and unread options. Issue #195, plan docs/plans/graphql-full-integration-implementation-plan-195.md. Spike #3400 must be answered.
TASK: add the exposure registry and wire or delete the unread options as listed in Phase 1.
KEY RULES: deny by default; allowAnonymous is explicit; no [Obsolete]; no unread option left; ArgumentNullException on public parameters; guard tests in Encina.GuardTests.
REFERENCE FILES: src/Encina.SignalR/SignalROptions.cs (AllowRequest), src/Encina.GraphQL/EncinaGraphQLOptions.cs, src/Encina.GraphQL/ServiceCollectionExtensions.cs, .github/coverage-manifest/Encina.GraphQL.json
```

</details>

### Phase 2: Schema construction and resolvers (pull request G2)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.GraphQL/Schema/EncinaTypeModule.cs` (`public sealed class EncinaTypeModule`, constructor `(GraphQLExposureRegistry registry)`): one field per exposed type; field name from the type name without `Query`/`Command`; arguments from record properties.
2. **Create** `src/Encina.GraphQL/Schema/EncinaFieldResolver.cs` (`public sealed class EncinaFieldResolver`, constructor `(IEncina encina, IRequestContextAccessor contextAccessor, IOptions<EncinaGraphQLOptions> options)`): deny when no identity and the type is not anonymous; send through `IGraphQLEncinaBridge`; `Left` goes to the #3396 mapping.
3. **Create** `src/Encina.GraphQL/Schema/RequestExecutorBuilderExtensions.cs`: `public static IRequestExecutorBuilder AddEncinaOperations(this IRequestExecutorBuilder builder)`.
4. **Modify** `Log.cs` (4558-4560), `tests/Encina.IntegrationTests/Encina.IntegrationTests.csproj` (add the project reference).
5. Tests: unit, guard, in-memory schema integration under `tests/Encina.IntegrationTests/Web/GraphQL/`.
6. Relay `Connection<T>` responses map unchanged; filtering and sorting follow Dilemma 7.
7. Idempotent mutations follow Dilemma 13: `EncinaFieldResolver` sends with `context.WithIdempotencyKey(derived)` and opens no nested inbound scope; tests as listed in Dilemma 13 (two fields, 250-character key, changed arguments).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Phase 1 merged. HotChocolate 15.1.14 (Directory.Packages.props); verify its dynamic-schema extension point before writing code.
TASK: build query and mutation fields from the registry and resolve them through IEncina.
KEY RULES: fail closed on missing identity; publish EncinaError.Message only through the #3396 opt-in, never exception text; ForLogging() for exceptions; CancellationToken everywhere; CRAP <= 10 on changed methods.
REFERENCE FILES: src/Encina.GraphQL/GraphQLMediatorBridge.cs, src/Encina/Abstractions/IRequestContextAccessor.cs, src/Encina.AspNetCore/EncinaContextMiddleware.cs, docs/architecture/adr/062-error-category-contract.md
```

</details>

### Phase 3: DataLoader base (pull request G3; Dilemma 6 = a)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.GraphQL/DataLoaders/EncinaBatchDataLoader.cs`: `public abstract class EncinaBatchDataLoader<TKey, TValue, TQuery>` over GreenDonut's batch loader; abstract `TQuery CreateQuery(IReadOnlyList<TKey> keys)` and `IReadOnlyDictionary<TKey, TValue> Map(...)`; a `Left` becomes a loader error with the code only.
2. Registration through the host's `AddDataLoader<T>()`; no assembly scan.
3. Tests: unit, guard, integration (N+1 counter asserts one `Send`); README.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: Phase 2 merged; error mapping from #3396 available.
TASK: add EncinaBatchDataLoader.
KEY RULES: one Send per batch; error code only, never the message; scoped IEncina; no sync-over-async.
REFERENCE FILES: src/Encina.GraphQL/GraphQLMediatorBridge.cs, src/Encina/Abstractions/IEncina.cs
```

</details>

### Phase 4: Subscriptions (pull requests G4a and G4b; Dilemmas 2, 5 and 12)

<details>
<summary><strong>Tasks</strong></summary>

1. G4a, identity (about 9 files): **create** `src/Encina.GraphQL/Subscriptions/SubscriptionScope.cs` (`public sealed class SubscriptionScope`, constructor `(IRequestContextScopeFactory scopes)`): builds the `InboundRequestInfo` from the Dilemma 12 principal and runs `RunInboundAsync` per delivered event (`RunEventAsync`), or once around a whole stream enumeration that feeds a bounded channel (`RunStreamAsync`, because `IEncina.Stream` is lazy and a returned stream outlives the scope); scopes are never nested; a refused scope denies. Plus `ServiceCollectionExtensions.cs`, `Log.cs`, unit, guard, manifest, changelog. If `CreateInboundRequestInfo()` is used, `Encina.GraphQL.csproj` also references `Encina.AspNetCore`. **Modify** `EncinaGraphQLOptions.cs`: `AllowSubscriptionOrigin(string origin)`; `SubscriptionScope` refuses an ambient-credential connection whose `Origin` is missing or not listed. Test: a foreign `Origin` with a valid cookie principal is refused, as are a missing one and an empty list; a listed one passes. Under Dilemma 2 b) or c), also remove `SubscribeAsync` and `EnableSubscriptions` before G4b, in its own pull request (G4c, about 8 files: both bridge files, `EncinaGraphQLOptions.cs`, `ServiceCollectionExtensions.cs` (line 34 copies `EnableSubscriptions`), their tests, manifest, changelog).
2. G4b: **modify** `GraphQLExposureRegistry.cs`: `ExposeSubscription(Type notificationType, bool allowAnonymous = false, Func<object, IRequestContext, bool>? filter = null, bool broadcast = false)`; no filter and not broadcast is refused.
3. **Create** `Subscriptions/GraphQLNotificationForwarder.cs` (open generic `INotificationHandler<TNotification>`, constructor `(ITopicEventSender sender)`): topic per type, and per tenant when multi-tenancy is enabled.
4. **Create** `Subscriptions/SubscriptionFieldModule.cs`: subscription fields, per-event scope, filter and authorization check.
5. Redis backplane: host calls HotChocolate's own registration; no Encina wrapper.
6. G4b files (at most 13): the three above, DI, `Log.cs` (4561-4563), `Directory.Packages.props`, `Encina.IntegrationTests.csproj`, unit, guard, integration, manifest, changelog. Tests: an **authenticated** subscription receives its events with identity and tenant; anonymous and cross-tenant are denied.
7. Under Dilemma 5 b) replace tasks 2 to 4 with `GraphQLExposureRegistry.ExposeStreamSubscription(Type streamRequestType, bool allowAnonymous = false)` (rejects a type that is not an `IStreamRequest<TItem>`; task 2's notification filter does not apply) and a subscription field per entry whose resolver enumerates `IEncina.Stream(request, context, ct)` inside `RunStreamAsync`; tests cover registration of a stream type, rejection of a non-stream type, anonymous denial, a gated stream request and an authenticated stream of several items (all delivered with identity; cancellation ends the scope). Blocked by #4897 (refusal of a gated stream request, and startup failure per its decision D5).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: Phase 2 merged; Dilemmas 5 and 12 answered. UseEncinaContext() gives a connection request no identity.
TASK: G4a opens an inbound scope per event or per stream enumeration; G4b adds subscriptions fed by notifications.
KEY RULES: deny without identity unless allowAnonymous; require a tenant only when multi-tenancy is enabled; refuse ambient credentials from an unlisted or missing Origin; never broadcast implicitly; a forwarder failure is a visible failure, not success (AGENTS.md §3); cancellation propagates.
REFERENCE FILES: src/Encina.AspNetCore/ConnectionRequestDetector.cs, src/Encina.AspNetCore/HttpContextInboundRequestExtensions.cs, src/Encina/Identity/IRequestContextScopeFactory.cs, src/Encina.SignalR/SignalRNotificationBroadcaster.cs
```

</details>

### Phase 5: Observability and cross-cutting (inside G2 and G4b)

<details>
<summary><strong>Tasks</strong></summary>

1. Spans for resolver calls come from the bridge instrumentation of #725 phase 4; do not create a second `ActivitySource` for the same call. Add subscription spans and a `Counter<long>` `encina.graphql.subscription.events` (tags: `result`) on the package source and meter (`Encina.GraphQL`).
2. Tenant and idempotency: on HTTP queries and mutations the headers reach `IRequestContext` through `UseEncinaContext()` (not on connections, phase 4); a test asserts the tenant reaches the handler.
3. Health: GraphQL has no external dependency; the decision whether to add a check is #622 Design Choice 3 (see matrix).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
CONTEXT: #725 phase 4 owns transport spans for gRPC and GraphQL; check it is merged.
TASK: add only subscription telemetry and the context propagation tests.
KEY RULES: error codes and exception types only in tags and logs; EventIds from the GraphQL range; no duplicate spans.
REFERENCE FILES: docs/plans/transport-opentelemetry-implementation-plan-725.md, src/Encina.GraphQL/Log.cs, docs/architecture/adr/054-observability-conventions-and-trace-propagation.md
```

</details>

### Phase 6: Testing and documentation (tests ship in G1-G4b; documentation is G5)

<details>
<summary><strong>Tasks</strong></summary>

Per-file targets (manifest entries; a figure is a floor, existing figures never go down). Contract is 0 for all files (one implementation, no interface contract across providers) and property is 0 except the registry (naming invariants).

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|-----:|------:|---------:|---------:|------------:|---------------|
| `GraphQLExposureRegistry.cs` | 95 | 80 | 0 | 60 | 0 | Pure validation logic; guard reaches every public method; field-name derivation is an FsCheck invariant. |
| `EncinaGraphQLOptions.cs` | 90 | 40 | 0 | 0 | 0 | New generic methods are one line each; guard reaches their checks. |
| `ServiceCollectionExtensions.cs` | 90 | 50 | 0 | 0 | 50 | DI wiring proven by a `ValidateOnBuild` test. |
| `Schema/EncinaTypeModule.cs` | 85 | 20 | 0 | 0 | 70 | Needs a real schema; the integration test builds it. |
| `Schema/EncinaFieldResolver.cs` | 95 | 25 | 0 | 0 | 60 | Authorization and `Left` branches are the security surface. |
| `Schema/RequestExecutorBuilderExtensions.cs` | 80 | 60 | 0 | 0 | 80 | Short registration method. |
| `DataLoaders/EncinaBatchDataLoader.cs` | 90 | 30 | 0 | 0 | 60 | Batch and error paths with a substitute `IEncina`. |
| `Subscriptions/GraphQLNotificationForwarder.cs` | 90 | 50 | 0 | 0 | 60 | Small forwarder. |
| `Subscriptions/SubscriptionFieldModule.cs` | 85 | 20 | 0 | 0 | 70 | Filter and authorization paths over a real executor. |
| `Subscriptions/SubscriptionScope.cs` | 95 | 40 | 0 | 0 | 70 | The identity boundary of connections; every refusal path is tested. |
| `GraphQLMediatorBridge.cs` | 95 | 20 | 0 | 0 | 30 | Keeps today's unit and guard figures and adds an integration floor from the schema tests. |

`IGraphQLMediatorBridge.cs` and `Log.cs` stay at 0 (no executable code of their own).

Documentation (G5): `src/Encina.GraphQL/README.md` (remove `error.Message` samples, with #1396), `docs/features/graphql.md`, `ROADMAP.md`, `docs/INVENTORY.md`, an ADR for the exposure and subscription model, changelog fragments, release notes. Check whether the package has `PublicAPI.*.txt` files (none found on `main`) before writing public symbols. Load and benchmark tests: write justification files (`Encina.LoadTests`, `Encina.BenchmarkTests`): the layer is a thin dispatch over `IEncina.Send`.

Pull request split (each within 15 files and 1,500 lines): G1 about 13 files, G2 about 12, G3 about 7, G4a about 9, G4c (only under Dilemma 2 b or c) about 8, G4b at most 13, G5 about 8.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 6</strong></summary>

```text
CONTEXT: all code phases merged.
TASK: finish documentation and justification files; verify per-flag coverage against the manifest.
KEY RULES: no hand-typed coverage figures in docs; no error.Message in samples; docs-writer owns docs/ and READMEs.
REFERENCE FILES: docs/testing/coverage-measurement-methodology.md, src/Encina.GraphQL/README.md, changelog.d/README.md
```

</details>

## Research

### Relevant Standards & Specifications

| Standard | Relevance |
|----------|-----------|
| GraphQL specification (October 2021), errors and `extensions` | Error shape and `extensions.code` |
| `graphql-transport-ws` protocol | Subscription transport; identity per connection |
| Relay cursor connections specification | Already followed by `Pagination/` |
| ADR-062 | `ErrorCategory` to `extensions.code` |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `GraphQLEncinaBridge` | `src/Encina.GraphQL/GraphQLMediatorBridge.cs` | Query and mutation dispatch with timeout |
| `Connection<T>`, `Edge<T>`, `ConnectionExtensions` | `src/Encina.GraphQL/Pagination/` | Reused unchanged |
| `UseEncinaContext()` / `IRequestContextAccessor` | `src/Encina.AspNetCore/`, `src/Encina/Abstractions/` | Identity, tenant, idempotency key on plain HTTP; connections use `IRequestContextScopeFactory` |
| `SignalROptions.AllowRequest` | `src/Encina.SignalR/SignalROptions.cs` | Exposure model to copy |
| `ErrorCategory` | `src/Encina/Errors/ErrorCategory.cs` | Via #3396 |
| `INotificationHandler<T>`, `IEncina.Publish` | `src/Encina` | Subscription source |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.GraphQL` | existing `GraphQL` 4550-4599 (`EventIdRanges.GraphQL`) | 4550-4557 used; this plan takes 4558-4563 (confirm at brief time: #622 may claim ids if its Design Choice 3 adds a check). #4007 TR-2 moves the range to 40450-40499; if merged first, use the same offsets there. No new range, so no registry row |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Production (new) | 7 | registry, schema, loader, subscriptions |
| Production (modified) | 6 | options, DI, bridge, log, csproj |
| Tests and manifest | 20 | unit, guard, property, integration, justifications |
| Documentation and metadata | 10 | README, feature page, ADR, changelog |

## Combined AI Agent Prompts

<details>
<summary><strong>Combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 11 / C# 14, pre-1.0, Railway Oriented Programming. Issue #195, blocked by spike #3400, #3396 (error mapping) and, for streaming-based subscriptions, #4897.
IMPLEMENTATION OVERVIEW: (G1) exposure registry and live options; (G2) schema fields and resolvers with identity; (G3) EncinaBatchDataLoader; (G4a) connection identity scope; (G4b) subscriptions; (G5) documentation. One pull request per group, at most 15 files and 1,500 lines.
KEY PATTERNS: deny by default; error.Message only through the #3396 opt-in, exception text never; inbound scope per connection event; ForLogging() for exceptions; IEncina.Send with the request context; no duplicate spans over #725; guard tests for every public parameter; per-file numeric targets from Phase 6.
REFERENCE FILES: src/Encina.GraphQL/, src/Encina.SignalR/SignalROptions.cs, docs/architecture/adr/062-error-category-contract.md, docs/plans/transport-opentelemetry-implementation-plan-725.md
```

</details>

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Query caching is applied by the request pipeline behind `Send`; the GraphQL layer adds nothing |
| 2 | OpenTelemetry | ✅ | Bridge spans from #725; subscription span and counter (Phase 5) |
| 3 | Structured Logging | ✅ | Ids 4558-4563 (Phase 2 and 4) |
| 4 | Health Checks | ⏭️ | No external dependency; #622 Design Choice 3 owns whether GraphQL gets a check |
| 5 | Validation | ✅ | GraphQL type checks plus the request pipeline validators on `Send` |
| 6 | Resilience | ⏭️ | #745 |
| 7 | Distributed Locks | ❌ | Stateless request layer |
| 8 | Transactions | ❌ | The transaction behavior of the request pipeline applies to mutations already |
| 9 | Idempotency | ✅ | `X-Idempotency-Key` reaches the context through `UseEncinaContext()`; Inbox applies it, with a distinct key per mutation field (Dilemma 13; tests in Phases 2 and 5) |
| 10 | Multi-Tenancy | ✅ | Tenant from the context; subscription topics and filters per tenant (Phase 4) |
| 11 | Module Isolation | ❌ | Exposure is per type by the host; module scoping happens in the handler pipeline |
| 12 | Audit Trail | ✅ | Queries and mutations pass the audit behaviors of `Send`; stream-based subscriptions wait for #4897 twins |

## Prerequisites & Dependencies

| Item | State on 2026-12-08 | Effect |
|------|---------------------|--------|
| #3400 (shape of the package, `SubscribeAsync`) | Open, `needs-decision` | **Blocks all phases** (Dilemmas 1 and 2) |
| #3396 (error mapping; #3429 closed as its duplicate) | Open | Blocks phases 2 to 4; #3400 notes the work may move into a rebuild |
| #4897 (`IEncina.Stream` skips gates; maintainer decision D3: refuse first, then stream twins) | Open | Blocks Dilemma 5 b) |
| #725 (transport spans) | Planned | Phase 5 order |
| #3392, #1396, #3391 | Open | Coordinate file renames, README, package references |
| #745 (resilience), #622 (health checks) | Open | Deferred items |
| #3170 (Native AOT) | Open | Input to Dilemma 4 |
| #257 (bidirectional streaming) | Open | Not needed: GraphQL has no client streaming |

## Next Steps

1. Answer #3400 (Dilemma 1, then 2); answer Dilemmas 3 to 8, 12 and 13 when work on #195 starts and record them in a `## Maintainer Decisions` section.
2. Add a comment on #195 linking this plan and noting that acceptance criterion "RequestContext propagation" is covered by phases 2 and 4.

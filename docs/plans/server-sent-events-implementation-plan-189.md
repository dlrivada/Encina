# Implementation Plan: Server-Sent Events for Encina stream requests in `Encina.AspNetCore`

> **Issue**: [#189](https://github.com/dlrivada/Encina/issues/189) - [FEATURE] Server-Sent Events (SSE) Support
> **Type**: Feature
> **Complexity**: Medium (3 pull requests, no persistence, no provider matrix)
> **Estimated Scope**: ~450-600 lines of production code, ~800-1,000 lines of tests

---

## Summary

Expose an Encina stream request as a Server-Sent Events endpoint. Core streaming already exists: `IStreamRequest<TItem>`, `IStreamRequestHandler<TRequest,TItem>`, `IStreamPipelineBehavior<TRequest,TItem>` and `IEncina.Stream<TItem>`, which yields `Either<EncinaError,TItem>`. What is missing is the HTTP side. The plan adds, in `Encina.AspNetCore`, a mapping method that turns a stream request into an SSE response built on .NET 10 `TypedResults.ServerSentEvents`, with heartbeats, a client retry hint, `Last-Event-ID`, cancellation and a defined wire form for a `Left`.

Facts checked on `origin/main` (`6e779becf`):

- No `IStreamQuery`, `StreamAsync`, `SseItem` or `ServerSentEvents` code exists in `src/`.
- `EncinaContextMiddleware` binds **no identity** to a GET whose `Accept` lists `text/event-stream` (`ConnectionRequestDetector`); the request runs under the anonymous connection marker. `CreateInboundRequestInfo()` is the documented opt-in.
- `AmbientRequestContext.Flow` reinstalls the holder of the **first** enumeration step on every later step. A scope opened per item therefore leaves one `IEncina.Stream` dispatch anonymous after its first item; identity lasts only while the scope that saw the first `MoveNextAsync` is alive (#1705 plan, "Streams").
- No `IStreamPipelineBehavior` ships in `src/`. `AuthorizationPipelineBehavior` and the validation behavior implement `IPipelineBehavior<,>` only, so `[Authorize]` on a stream request type and its validators are **ignored** by `IEncina.Stream` today.
- Stream responses are not PII-masked (#1840, open).

**Standards**: WHATWG HTML "Server-sent events" (`text/event-stream`, `Last-Event-ID`, `retry`), RFC 9457 for failures before the stream starts, ADR-062 for error categories.

**Affected packages**: `Encina.AspNetCore`; `Encina` (core) only for the EventId range registration.

**Provider category**: none (HTTP delivery). Cloud: SSE over AWS Lambda or Azure Functions is not covered; those hosts have their own response models.

**Test types**: unit, guard, integration (TestServer). Contract tests: not required, the plan adds no public interface or abstract class. Property tests: one invariant (item order and one terminal event) covered in unit cases; no property project. Load and benchmark: justification files in Phase 3.

---

## Design Choices

<details>
<summary><strong>1. Streaming contract the endpoint builds on (Dilemma D1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The existing `IStreamRequest<TItem>` and `IStreamRequestHandler`** | One streaming model; stream behaviors and the ambient context already apply; no new core type | The issue's names `IStreamQuery<T>` / `IStreamQueryHandler` do not appear |
| **B) Add markers `IStreamQuery<TItem> : IStreamRequest<TItem>` and a matching handler** | Mirrors the `IQuery` / `ICommand` naming | Two names for one concept; every scanner and registration must know both |

The issue's literal sketch, `IStreamQuery<T> : IRequest<IAsyncEnumerable<T>>`, is not an option: it returns raw items with no `Either`, against ADR-001 and ADR-006.

### Chosen Option: **A - existing stream request** (recommended, pending the maintainer)

### Rationale

A wins when the goal is delivery over HTTP. B wins if the maintainer wants CQRS naming for streams across the library, which is a core decision larger than SSE. Under A the two interface items of the issue's acceptance list are reworded.

- Class: Dilemma

</details>

<details>
<summary><strong>2. Identity of a stream dispatch behind an SSE connection (Dilemma D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One inbound scope around the enumeration of that one dispatch, ended at `MaxConnectionDuration`** (the client reconnects and is authenticated again) | Handlers and behaviors see the caller and tenant for every item; staleness of the principal is bounded | #1705 D2 says "per event or per dispatch, never around the whole stream"; one dispatch here is the whole response, so the maintainer must confirm that reading or amend it |
| **B) The dispatch stays under the anonymous connection marker; the endpoint authorizes at connect and passes the user and tenant as request properties** | Follows #1705 literally; no identity outlives a request | Identity gates, tenancy and audit inside the stream see anonymous; handlers must trust request properties |
| **C) No `IStreamRequest`: the endpoint sends one `IEncina.Send` per event, each in its own scope** | Follows #1705 literally with live identity per event | Only polling-shaped sources; core streaming is unused |

### Chosen Option: **A - one bounded scope per stream dispatch** (recommended, pending the maintainer)

### Rationale

A wins for user and tenant scoped streams, the common case in the issue (order status of one customer). B wins where the stream is public or the application wants no identity after connect. C wins where each event is a separate authorization decision. Under every option the endpoint authorizes at connect (choice 7). A request that is not a connection request (no `Accept: text/event-stream`) already has the middleware's scope, and no second scope is opened.

- Class: Dilemma

</details>

<details>
<summary><strong>3. Wire form of a failure (Dilemma D3)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Always 200; every `Left` is an `error` event** | One code path | `EventSource` cannot tell a bad request from a broken stream and reconnects for ever |
| **B) Wait for the first step, at most one heartbeat interval: a `Left` there answers ProblemDetails with the category status; later failures are `error` events** | Validation or not-found keep their HTTP status | Two paths; a first item slower than the interval gets 200 |
| **C) Wait for the first step without limit** | Always a correct status | No headers or heartbeats until the first item; proxies time out |

### Chosen Option: **B - bounded first-step wait** (recommended, pending the maintainer)

### Rationale

B keeps status codes for the failures that are known at once. A wins where all clients are custom and read events only; C where every stream yields immediately.

- Class: Dilemma

</details>

<details>
<summary><strong>4. What happens after a <code>Left</code> item mid-stream (Dilemma D4)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Send one `error` event and end the stream** | A client never mistakes a broken stream for a complete one | A handler that reports per-item failures and continues is cut short |
| **B) Send the `error` event and continue while the handler yields** | Keeps Railway per-item semantics of `IAsyncEnumerable<Either>` | Clients must treat errors as per item; a terminal failure looks the same |

### Chosen Option: **A - terminal** (recommended, pending the maintainer)

### Rationale

A wins for ordered feeds where a gap is wrong data. B wins for batch progress streams where one bad row must not stop the rest. An exception thrown by the handler ends the stream under both: one `error` event with code `encina.sse.stream_failed`, logged through `ForLogging()`.

- Class: Dilemma

</details>

<details>
<summary><strong>5. Content of the <code>error</code> event</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The same members `ToProblemDetails` writes: status, title, `errorCode`, trace and correlation ids; `detail` only under the Development-only option** | One disclosure rule for the whole host; #3426 applies in one place | Needs the problem-building code reused, not copied |
| **B) Add `EncinaError.Message` always** | Easier client debugging | Leaks internal text |

### Chosen Option: **A**

### Rationale

`EncinaError.Message` reaches a client only under the existing Development guard (`ShouldExposeErrorMessage`). B is eliminated by that rule. The event data is produced by the same internal helper as the ProblemDetails body, so a change from #3426 reaches both.

- Class: Settled
- Settled by: AGENTS.md section 3 (`EncinaError.Message` rule); `ProblemDetailsExtensions.ShouldExposeErrorMessage`

</details>

<details>
<summary><strong>6. Resume with <code>Last-Event-ID</code> (Dilemma D6)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The request factory receives the header value; an optional `eventId` selector sets each item's id** | No new core type; the handler decides what resuming means | Wiring is per endpoint |
| **B) Interfaces `IResumableStreamRequest` (set the last id) and `IStreamEvent` (expose an id)** | Automatic wiring | Two public interfaces; items and requests carry transport concepts |

### Chosen Option: **A - factory parameter and selector** (recommended, pending the maintainer)

### Rationale

A wins with a handful of endpoints; B with many streams that share one event envelope. Under both, the header value is client input: it is bounded in length and passed as data, and the handler validates it. No replay buffer is added: Encina stores no events, so resume works only if the handler's source can seek.

- Class: Dilemma

</details>

<details>
<summary><strong>7. Authorization of the endpoint and <code>[Authorize]</code> on a stream request (Dilemma D7)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `RequireAuthorization()` by default, explicit logged `AllowAnonymous()` opt-out; mapping a request type that carries `[Authorize]` or `[ResourceAuthorize]` throws at startup** | Fails closed; no silently ignored attribute | Attribute-style authorization is unavailable for streams until a stream behavior exists |
| **B) Same default; copy `[Authorize]` policies and roles to the endpoint metadata; `[ResourceAuthorize]` throws** | Attributes keep working over SSE | A second evaluation path that can drift from the pipeline's (elevation gate, auto-applied policies) |
| **C) Same default; first deliver an authorization `IStreamPipelineBehavior`, then map attributed types** | One authorization path for every transport | A prerequisite feature that blocks SSE |

Mapping an attributed type and ignoring the attribute is not an option, and neither is an anonymous default: security gates fail closed.

### Chosen Option: **A - refuse attributed types** (recommended, pending the maintainer)

### Rationale

A is the smallest safe form. B wins if applications already annotate their stream queries; C if stream authorization is wanted outside HTTP too. The gap in core is reported in the follow-up issue file listed in Next Steps. The default requirement and the refusal to ignore hold under every option.

- Class: Dilemma

</details>

<details>
<summary><strong>8. Validation of the stream request (Dilemma D8)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The endpoint calls `ValidationOrchestrator.ValidateAsync` when one is registered, before dispatch** | Same validators as `Send`; a 400 before any byte is streamed | Validation of streams happens only over this mapping |
| **B) A core stream validation behavior first** | Applies on every transport | Core work that this issue does not otherwise need |

### Chosen Option: **A - validate in the endpoint** (recommended, pending the maintainer)

### Rationale

A wins for HTTP-only streams. B wins when the same requests are streamed over gRPC or a hub. A registered validator that fails, or a validation that returns `Left`, never reaches the handler.

- Class: Dilemma

</details>

<details>
<summary><strong>9. Heartbeat form (Dilemma D9)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) An `SseItem` with event type `heartbeat` and empty data, through the framework formatter** | No own writer; `onmessage` handlers do not receive named events | A client that listens for `heartbeat` sees them |
| **B) A comment line (`:`) written by an Encina writer** | Invisible to every client | Encina owns the wire format instead of `TypedResults.ServerSentEvents` |

### Chosen Option: **A - named event** (recommended, pending the maintainer)

### Rationale

The issue asks for `TypedResults.ServerSentEvents`. B wins if clients must see nothing. Whether `SseItem` writes a data line for an empty heartbeat is not verified here; Phase 1 asserts the bytes. The interval is measured with `TimeProvider`.

- Class: Dilemma

</details>

<details>
<summary><strong>10. Package placement and registration</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Folder `ServerSentEvents/` in `Encina.AspNetCore`, opt-in `AddEncinaSse()`** | Reuses ProblemDetails, identity and the connection detector (internal) | Package grows |
| **B) New package** | Smaller core host package | Needs internals of `Encina.AspNetCore`; the issue names that package |

### Chosen Option: **A**

### Rationale

The identity opt-in needs the same connection predicate the middleware uses, which is internal to `Encina.AspNetCore`. The feature stays opt-in.

- Class: Trivial
- Settled by: AGENTS.md section 1 (every feature opt-in); issue #189 "Affected Packages"

</details>

---

## Implementation Phases

Phases 1 and 2 are written for the recommended options. If the maintainer chooses otherwise on D1, D2, D3, D7 or D8, re-plan the phase before briefing it.

### Phase 1: Options, event mapping and registration (PR 1, 13 files)

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.AspNetCore/ServerSentEvents/EncinaSseOptions.cs`: `HeartbeatInterval` (30 s), `RetryInterval` (`TimeSpan?`, 3 s), `MaxConnectionDuration` (15 min).
2. `ServerSentEvents/EncinaSseOptionsValidator.cs`: `internal sealed`, `IValidateOptions<EncinaSseOptions>`; all durations positive, heartbeat shorter than the maximum duration.
3. `ServerSentEvents/EncinaSseServiceCollectionExtensions.cs`: `AddEncinaSse(this IServiceCollection, Action<EncinaSseOptions>? configure = null)`; calls `AddEncinaAspNetCore()`, registers options, validator with `ValidateOnStart`, `TryAddSingleton(TimeProvider.System)`.
4. `ServerSentEvents/EncinaSseEventStream.cs`: `internal static` iterator `IAsyncEnumerable<SseItem<object?>> Map<TItem>(IAsyncEnumerator<Either<EncinaError,TItem>> source, bool hasPrefetched, string eventType, Func<TItem,string>? eventId, Func<EncinaError,object> problem, EncinaSseOptions options, TimeProvider time, CancellationToken ct)`: items, heartbeats, one terminal `error` event (D4), `retry` on the first item, stop at the maximum duration. No timer callback: it races `MoveNextAsync` against `Task.Delay(interval, time, ct)` and awaits the pending move before disposal.
5. `ServerSentEvents/EncinaSseLog.cs`: `[LoggerMessage]` 60700 stream opened (Debug, request type name), 60701 stream completed (Debug, count), 60702 stream failed with error code (Warning), 60703 stream handler threw (Error, `ForLogging()`), 60704 stream ended at maximum duration (Debug), 60705 endpoint mapped anonymous (Warning).
6. `src/Encina/Diagnostics/EventIdRanges.cs`: `AspNetCoreSse = (60700, 60749)`, core `PublicAPI.Unshipped.txt`, `docs/engineering/eventid-block-registry.md`, `AssemblyRanges` in `EncinaEventIdAllocationTests.cs`.
7. `src/Encina.AspNetCore/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.AspNetCore.json`.
8. `tests/Encina.UnitTests/AspNetCore/ServerSentEvents/EncinaSseEventStreamTests.cs` (order, heartbeat with `FakeTimeProvider`, terminal error, exception, cancellation, disposal, maximum duration, DI with `ValidateOnBuild` and `ValidateScopes`, validator cases) and `tests/Encina.GuardTests/AspNetCore/EncinaSseGuardTests.cs`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Issue #189, Encina (.NET 10, C# 14, Either<EncinaError,T>). Core streaming exists (IEncina.Stream). This phase adds no endpoint yet. Dilemmas of the plan must be answered before you start.
TASK: Execute the Phase 1 "Tasks" list. Register the EventId range before writing the log class; re-check that 60700-60749 is still unclaimed.
KEY RULES: time only from TimeProvider; no timer callback; a failure is never swallowed; EncinaError.Message only under the ProblemDetails Development guard; logs carry type names and error codes only; guard tests in Encina.GuardTests; CRAP <= 10; at most 15 files and 1500 lines.
REFERENCE FILES: src/Encina.AspNetCore/{ProblemDetailsExtensions,ServiceCollectionExtensions,EncinaContextMiddlewareLog}.cs, src/Encina/Core/Encina.Stream.cs, src/Encina/Diagnostics/EventIdRanges.cs
```

</details>

### Phase 2: Endpoint mapping, identity and gates (PR 2, 10 files)

<details>
<summary><strong>Tasks</strong></summary>

1. `ServerSentEvents/EncinaSseEndpointExtensions.cs`:
   `RouteHandlerBuilder MapEncinaServerSentEvents<TRequest,TItem>(this IEndpointRouteBuilder endpoints, string pattern, Func<HttpContext, string?, TRequest> requestFactory, Action<EncinaSseEndpointOptions<TItem>>? configure = null) where TRequest : IStreamRequest<TItem>`.
   The second factory argument is `Last-Event-ID` (null when absent or over 256 characters). At mapping time: throw `InvalidOperationException` when `AddEncinaSse` was not called or when `TRequest` carries `[Authorize]` or `[ResourceAuthorize]` (D7); apply `RequireAuthorization()` unless `AllowAnonymous` is set, and log 60705 when it is.
2. `ServerSentEvents/EncinaSseEndpointOptions.cs`: `EventType` (default `message`), `EventId` selector, `AllowAnonymous`.
3. `ServerSentEvents/EncinaSseResult.cs`: `internal sealed class : IResult`. Order: validate (D8); if `ConnectionRequestDetector.IsConnectionRequest`, open `IRequestContextScopeFactory.RunInboundAsync(context.CreateInboundRequestInfo(), ...)` and do all of the rest inside `work` (D2); take the first step of `IEncina.Stream` (D3); then execute `TypedResults.ServerSentEvents(...)` inside the same delegate. A refused scope answers 403 for the identity-ambiguity codes and 500 otherwise, as the middleware does, with no claim value. The linked token combines `RequestAborted`, the host stopping token and the maximum duration.
4. `ServerSentEvents/EncinaSseDiagnostics.cs`: `ActivitySource` and `Meter` `Encina.AspNetCore.ServerSentEvents`; counters `encina.sse.streams` (tag `outcome`) and `encina.sse.events`; no identity or payload tags.
5. `PublicAPI.Unshipped.txt`, manifest, changelog fragment `189-server-sent-events.added.md`.
6. Tests: `EncinaSseEndpointTests.cs` (unit: mapping refusals, scope opened only for connection requests, refused scope), additions to `EncinaSseGuardTests.cs`, and `tests/Encina.IntegrationTests/Web/ServerSentEventsEndpointTests.cs` (TestServer: items and ids; 401 anonymous; user and tenant claim visible on the **third** item; validation 400; first-step `Left` ProblemDetails; mid-stream `error` event without message; `Last-Event-ID`; client abort cancels the handler).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Phase 1 delivered options, the event iterator and logs. A GET with Accept text/event-stream has no identity (ConnectionRequestDetector). AmbientRequestContext.Flow keeps the first step's holder, so identity lives only while that scope is alive.
TASK: Execute the Phase 2 "Tasks" list.
KEY RULES: fail closed (authorization by default; attributed request types refuse to map; refused scope never dispatches); enumerate IEncina.Stream entirely inside the scope delegate; never capture HttpContext in the handler; no EncinaError.Message in logs, tags or events beyond the ProblemDetails rule; assert identity on a later item, not only the first.
REFERENCE FILES: src/Encina.AspNetCore/{ConnectionRequestDetector,EncinaContextMiddleware,HttpContextInboundRequestExtensions}.cs, src/Encina/Core/AmbientRequestContext.cs, src/Encina/Identity/IRequestContextScopeFactory.cs, src/Encina/Validation/ValidationOrchestrator.cs
```

</details>

### Phase 3: Documentation and justifications (PR 3, 6 files)

<details>
<summary><strong>Tasks</strong></summary>

1. XML docs with examples ship with each type in Phases 1 and 2.
2. `src/Encina.AspNetCore/README.md` section and guide `docs/en/guides/server-sent-events.md` (`docs-writer`): mapping, identity and its lifetime, authorization, errors on the wire, resume limits, proxy buffering, tenant from route or subdomain not available on this path, PII not masked until #1840.
3. `docs/INVENTORY.md` row; `ROADMAP.md` entry for #189 if present.
4. `tests/Encina.LoadTests/AspNetCore/ServerSentEvents.md` and `tests/Encina.BenchmarkTests/AspNetCore/ServerSentEvents.md` justification files.
5. `dotnet build --configuration Release` with 0 warnings; every flag at its manifest target.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: The feature of #189 is implemented and tested.
TASK: Write the README section, guide, INVENTORY row and the two justification files.
KEY RULES: English only; no hand-typed coverage figures; state the limits (identity lifetime, no replay buffer, #1840) plainly.
REFERENCE FILES: src/Encina.AspNetCore/README.md, docs/en/guides/TESTING.md, AGENTS.md section 9 (justification file format)
```

</details>

### Per-file coverage targets

Added to `.github/coverage-manifest/Encina.AspNetCore.json` (`-` = flag not applicable). Guard tests reach public members only: `Encina.AspNetCore` has no `InternalsVisibleTo` for `Encina.GuardTests`.

| File (`ServerSentEvents/`) | Unit | Guard | Integration | Justification |
|------|:----:|:-----:|:-----------:|---------------|
| `EncinaSseOptions.cs` | 90 | 0 | - | Auto-properties with no parameters for a guard to check |
| `EncinaSseOptionsValidator.cs` | 95 | 0 | - | Internal type, unreachable from guard tests; every branch has a unit case |
| `EncinaSseServiceCollectionExtensions.cs` | 95 | 60 | - | Registration proven by the DI test; guard covers the null check |
| `EncinaSseEventStream.cs` | 90 | 0 | 70 | Internal iterator; all outcomes driven with a fake clock |
| `EncinaSseLog.cs` | 0 | 0 | - | Source-generated `[LoggerMessage]` partials |
| `EncinaSseEndpointExtensions.cs` | 90 | 60 | 80 | Mapping refusals in unit tests; guard covers arguments |
| `EncinaSseEndpointOptions.cs` | 90 | 0 | - | Auto-properties only |
| `EncinaSseResult.cs` | 85 | 0 | 80 | Internal; the disconnect race needs the TestServer path |
| `EncinaSseDiagnostics.cs` | 90 | 0 | - | Internal instruments read with a meter listener |

---

## Research

### Relevant Standards & Specifications

| Standard | Reference | Relevance |
|----------|-----------|-----------|
| Server-sent events | WHATWG HTML, "Server-sent events" | Fields `event`, `data`, `id`, `retry`; automatic reconnect with `Last-Event-ID`; 204 stops reconnecting |
| .NET 10 SSE | `TypedResults.ServerSentEvents`, `System.Net.ServerSentEvents.SseItem<T>` | Framework formatter |
| RFC 9457 | Problem Details | Failures before the stream starts |
| ADR-001, ADR-006, ADR-062 | `docs/architecture/adr/` | `Either` and error categories |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `IEncina.Stream` | `src/Encina/Core/Encina.Stream.cs` | The source of items |
| `CreateInboundRequestInfo`, `IRequestContextScopeFactory` | `src/Encina.AspNetCore/HttpContextInboundRequestExtensions.cs`, `src/Encina/Identity/` | Identity opt-in |
| `ConnectionRequestDetector` | `src/Encina.AspNetCore/ConnectionRequestDetector.cs` | Decide whether a scope is needed |
| `ToProblemDetails` | `src/Encina.AspNetCore/ProblemDetailsExtensions.cs` | Error shape and disclosure rule |
| `ValidationOrchestrator` | `src/Encina/Validation/ValidationOrchestrator.cs` | Request validation |
| `Microsoft.AspNetCore.TestHost` | `Encina.UnitTests`, `Encina.IntegrationTests` | Streaming tests |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.AspNetCore` (area Observability and platform) | new `AspNetCoreSse` 60700-60749 | ids 60700-60705. First slot with no claim in the registry, `docs/plans` on `main`, the remote `docs/plan-*` branches and open PR diffs on 2026-12-07; 60550-60699 are claimed by #192, #191/#193/#190 and #731. Re-check at implementation (plans are written in parallel) |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Production (`src/Encina.AspNetCore/ServerSentEvents/`) | 9 | all new |
| Core and registry | 4 | range, PublicAPI, registry, allocation test |
| Tests | 4 | unit 2, guard 1, integration 1 |
| PublicAPI, manifest, changelog | 3 | |
| Docs and justifications | 5 | |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10 / C# 14, pre-1.0, Either<EncinaError,T>, host package Encina.AspNetCore. Rules in AGENTS.md. Dilemmas D1, D2, D3, D4, D6, D7, D8, D9 are recommended and pending the maintainer: do not start until answered.
IMPLEMENTATION OVERVIEW: Issue #189 in three pull requests: (1) options, event iterator, logs, EventIds 60700-60749; (2) MapEncinaServerSentEvents with identity scope, authorization, validation and diagnostics; (3) documentation.
KEY PATTERNS: build on IStreamRequest; one inbound scope around one stream dispatch with a maximum duration; RequireAuthorization by default; ProblemDetails before the stream, one terminal error event after; TimeProvider for heartbeat and duration; no EncinaError.Message in logs or events outside the Development guard; guard tests in Encina.GuardTests; per-file numeric targets; CRAP <= 10.
REFERENCE FILES: src/Encina.AspNetCore/{ConnectionRequestDetector,EncinaContextMiddleware,HttpContextInboundRequestExtensions,ProblemDetailsExtensions}.cs, src/Encina/Core/{Encina.Stream,AmbientRequestContext}.cs, docs/plans/security-context-population-implementation-plan-1705.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | A live stream is not a cacheable response |
| 2 | OpenTelemetry | ✅ | Span per connection and two counters (Phase 2) |
| 3 | Structured Logging | ✅ | EventIds 60700-60705 (Phases 1 and 2) |
| 4 | Health Checks | ❌ | No new external dependency |
| 5 | Validation | ✅ | Options validated at startup; request validated before dispatch (D8) |
| 6 | Resilience | ✅ | Heartbeat, retry hint, maximum duration, cancellation on abort and shutdown; no retry of a partly sent stream |
| 7 | Distributed Locks | ❌ | No shared state; each connection is independent |
| 8 | Transactions | ❌ | Read-only delivery |
| 9 | Idempotency | ❌ | A GET stream; `Last-Event-ID` is resume, not deduplication, and the handler owns it |
| 10 | Multi-Tenancy | ✅ | Tenant from the claim or trusted header flows through the scope (D2); a tenant resolved from route or subdomain is not available here (documented) |
| 11 | Module Isolation | ❌ | The stream pipeline is unchanged |
| 12 | Audit Trail | ⏭️ | Auditing stream dispatches needs a stream audit behavior; part of the issue file of Next Steps item 2 |

---

## Prerequisites & Dependencies

| Prerequisite | State | Effect |
|--------------|-------|--------|
| #1705 request identity model | On `main` | Provides the scope factory and the connection marker; D2 asks how its D2 rule reads for a stream dispatch |
| No SPIKE | - | No open SPIKE or ADR must precede: #3377 is about `Encina.SignalR` only |
| #1840 stream PII masking | Open | Not blocking; applications that mask PII must not expose such streams until it is fixed |
| #3426 published error codes | Open | The `error` event follows whatever ProblemDetails publishes |
| #191 problem details | Planned | If it lands first, reuse its builder for the event data |

---

## Next Steps

1. The maintainer answers D1, D2, D3, D4, D6, D7, D8 and D9 when work on #189 starts; answers go into `## Maintainer Decisions`.
2. The orchestrator opens `artifacts/issues/stream-requests-skip-authorization-validation.md` (core gap found by this plan: authorization, validation and audit do not run for stream requests).
3. Brief the three pull requests in order after the answers.

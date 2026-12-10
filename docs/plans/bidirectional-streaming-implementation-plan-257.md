# Implementation Plan: Bidirectional Streaming (#257)

## Summary

[#257](https://github.com/dlrivada/Encina/issues/257) adds inbound streaming: many items in, many responses out, with client streaming as the one-response case. Server streaming already exists (`IStreamRequest<TItem>`, `IStreamRequestHandler<,>`, `IEncina.Stream`).

This plan adds the core contracts (`IStreamingHandler<,>`, `IBidirectionalStream<,>`), an in-process dispatcher that refuses gated item types before reading the first item, and the SignalR adapter. The gRPC adapter is Phase 5 of the [#196 plan](grpc-strong-typing-streaming-implementation-plan-196.md) (Design Choice 8).

- **Packages**: `Encina`, `Encina.SignalR`.
- **Provider category**: transports (`AGENTS.md` §5); matrix below. No database code.
- **Delivery**: four pull requests (5, 14, 8 and 12 files), each at most 15 files and 1,500 changed lines (about 1,500 in total).
- **Hard prerequisite**: the [#4897](https://github.com/dlrivada/Encina/issues/4897) core refusal pull request (open). Without it a new entry point would widen the gap that issue describes.

### Transport support

| Transport (`AGENTS.md` §5) | Client / bidirectional streaming | How a user sees it |
|---|---|---|
| SignalR (not in the §5 list) | Supported (Phase 4) | Opt-in `AllowStream` entry; any other name is refused |
| gRPC | Delivered by #196 Phase 5 (Choice 8) | Until then `StreamAsync` keeps returning its not-implemented `Left` |
| InMemory, RabbitMQ, AzureServiceBus, AmazonSQS, Kafka, NATS, Redis.PubSub, MQTT | Not offered | These packages publish discrete messages and expose no stream session; none implements or registers `IBidirectionalStream<,>` |
| GraphQL | Not offered | GraphQL has no client streaming; server streaming is subscriptions ([#195 plan](graphql-full-integration-implementation-plan-195.md)) |
| Planned: GoogleCloudPubSub, AmazonEventBridge, Pulsar, Redis.Streams, ActiveMQ, Dapr | Not offered | The packages do not exist yet |
| WebSockets (no package) | Not offered | Choice 9 |

The documentation page (Phase 3) publishes this table.

## Design Choices

<details>
<summary><strong>1. Constraint on the inbound item type</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **a) Reuse `IStreamRequest<TResponse>`, as filed** | One marker; wins when one type is both opened as a server stream and fed as inbound items | `IEncina.Stream(item)` compiles for an inbound item and fails at run time; both handler kinds can close over one type |
| **b) New marker `IInboundStreamItem<out TResponse>`** | The compiler separates the two shapes; gate detection and startup checks cannot confuse them | One more public type |

### Chosen Option: **b) Separate marker** (recommended, pending the maintainer)

### Rationale

An item of an inbound stream is not a request that returns a stream. The type system should say so.

**Class**: Dilemma

</details>

<details>
<summary><strong>2. Entry point for callers</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **a) Injectable `IBidirectionalStream<TRequest, TResponse>`, registered open generic by `AddEncina`** | No change to `IEncina` or its implementers; the filed interface is the entry point; wins when streaming is a specialist feature | A second dispatch door beside `IEncina` |
| **b) `IEncina.Stream` overload taking `IAsyncEnumerable<TRequest>`** | One door, same shape as `Send` and `Stream`; wins when discoverability matters most | `IEncina`, `FakeEncina` and every decorator change in the same pull request; `IBidirectionalStream<,>` then wraps it |

### Chosen Option: **a) Injectable interface** (recommended, pending the maintainer)

### Rationale

The issue's acceptance criteria require `IBidirectionalStream`, and its filed shape is already a dispatcher.

**Class**: Dilemma

</details>

<details>
<summary><strong>3. Shape of client streaming (many items, one response)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **a) One handler interface; client streaming is a handler that yields exactly one item** | The filed API; one registration path | The cardinality is a runtime rule that each adapter must enforce |
| **b) A second `IClientStreamingHandler<,>` returning `ValueTask<Either<EncinaError, TResponse>>`** | The compiler enforces one response; wins when gRPC client streaming is the main use | Second scanner entry, dispatcher and contract |

### Chosen Option: **a) One interface** (recommended, pending the maintainer)

### Rationale

An adapter that needs exactly one response reports an error for zero or two, never picks one silently.

**Class**: Dilemma

</details>

<details>
<summary><strong>4. Item errors, cancellation and exceptions</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **a) Handler and client contract yield `Either<EncinaError, TResponse>`; cancellation propagates; handler exceptions propagate as in `IEncina.Stream`** | One error model for all streams | Callers unwrap each item |
| **b) Client contract yields bare `TResponse`** | Mirrors transport APIs | A `Left` has no representation and would be dropped or thrown |

### Chosen Option: **a) `Either` items**

### Rationale

`AGENTS.md` §3 requires `Either` and forbids swallowing a `Left`; cancellation is not an error.

**Class**: Settled
**Settled by**: `AGENTS.md` §3 (Railway Oriented Programming; errors are never swallowed), ADR-052

</details>

<details>
<summary><strong>5. Home of the abstractions</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **a) Core `Encina`, beside the existing stream types** | Adapters need no new dependency; the dispatcher reuses the internal context and gate code | The issue ticks `Encina.Messaging`, not core |
| **b) `Encina.Messaging`** | Matches the filed package box; core stays smaller | The dispatcher cannot reach core internals; wins only if inbound streaming becomes a messaging pattern with stores |

### Chosen Option: **a) Core** (recommended, pending the maintainer)

### Rationale

`IStreamRequest<TItem>` and the request-context flow live in core. The #196 plan, Choice 5, assumes it.

**Class**: Dilemma

</details>

<details>
<summary><strong>6. Compliance and security gates on an inbound stream</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **a) Refuse at stream open, before reading the first item, when the item type carries a gate or a pipeline step is not neutral; reuse the #4897 detector, startup check and opt-outs** | Fail closed; one rule for every stream | Authorized or validated item types cannot be streamed until twins exist |
| **b) Run unary behaviors per item** | Gates apply today | Unary behaviors expect one `TResponse` per request; transaction and idempotency have no meaning here (#4897 D3) |

### Chosen Option: **a) Refuse at open**

### Rationale

The refusal is a single `Left` of the category #4897 and ADR-062 fix (`Internal`), never `FailedPrecondition`. This issue adds no inbound behavior interface; per-item gates are the later twin work of #4897.

**Class**: Settled
**Settled by**: #4897 maintainer decisions D3, D5 and D10 (2026-12-08), ADR-062, `AGENTS.md` §3 (gates fail closed)

</details>

<details>
<summary><strong>7. Automatic reconnection</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **a) None in core; the transport reconnects the connection and the client opens a new stream** | Simple and honest; wins for telemetry and live feeds, where a gap is acceptable | The caller re-sends |
| **b) Resume from a checkpoint** | Needed when items must not be lost or repeated | Needs sequence numbers, a store on 10 providers and idempotency |

### Chosen Option: **a) No resume** (recommended, pending the maintainer)

### Rationale

No acceptance criterion asks for reconnection, and a resume protocol is a feature of its own.

**Class**: Dilemma

</details>

<details>
<summary><strong>8. Which plan ships each transport adapter</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **a) SignalR here (Phase 4); gRPC in #196 Phase 5** | No duplicate of the typed gRPC services | The "gRPC streaming implementation" criterion closes with #196 |
| **b) Both here** | #257 closes on its own; wins if #196 slips past 1.0 | Waits for #196 Phases 2 and 3 anyway and duplicates its Phase 5 |

### Chosen Option: **a) Split** (recommended, pending the maintainer)

### Rationale

Same answer as #196 Choice 5 option a). If that choice becomes c), add the adapter here as a fifth pull request after #196 Phase 3.

**Class**: Dilemma

</details>

<details>
<summary><strong>9. WebSockets and NATS</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **a) Follow-up issues** | Keeps the two accepted transports first | The issue's table stays partly unmet |
| **b) In this feature** | Wins if a non-.NET client without SignalR is a 1.0 requirement | A new package and a NATS session protocol |

### Chosen Option: **a) Follow-ups** (recommended, pending the maintainer)

### Rationale

Acceptance names only gRPC and SignalR.

**Class**: Dilemma

</details>

<details>
<summary><strong>10. Back-pressure and lifetime</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **a) Pull-through `IAsyncEnumerable`, no core buffer; one DI scope and one request context per stream** | The consumer sets the pace; memory is bounded | A slow consumer slows the producer |
| **b) A bounded `Channel` in the dispatcher** | Decouples bursts | A second buffer on top of the transport's |

### Chosen Option: **a) Pull-through**

### Rationale

It is what the existing stream dispatcher does. Transport buffering stays a transport setting.

**Class**: Trivial
**Settled by**: `src/Encina/Core/StreamDispatcher.cs` (pull-through enumeration, one scope per stream)

</details>

## Implementation Phases

### Phase 1: Contracts (pull request 1, 5 files)

<details>
<summary><strong>Tasks</strong></summary>

Blocked by Choices 1, 2, 3 and 5.

1. **Create** `src/Encina/Abstractions/IInboundStreamItem.cs`: `public interface IInboundStreamItem<out TResponse>` (under 1 a), drop it and constrain on `IStreamRequest<TResponse>`).
2. **Create** `src/Encina/Abstractions/IStreamingHandler.cs`: `IStreamingHandler<TRequest, TResponse> where TRequest : IInboundStreamItem<TResponse>` with `IAsyncEnumerable<Either<EncinaError, TResponse>> HandleStreamAsync(IAsyncEnumerable<TRequest> requests, CancellationToken cancellationToken)`.
3. **Create** `src/Encina/Abstractions/IBidirectionalStream.cs`: same constraint, `StreamAsync(requests, cancellationToken)` and `StreamAsync(requests, IRequestContext context, cancellationToken)`.
4. **Modify** `src/Encina/PublicAPI.Unshipped.txt` and `.github/coverage-manifest/Encina.json`.

Targets: the three files are interfaces, so every flag is 0 with the reason "interface declaration, no executable lines" (precedent: `Abstractions/IStreamPipelineBehavior.cs`). XML docs state the one-response rule of Choice 3. The changelog fragment ships with Phase 2.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina, .NET 10, ROP. Server streaming exists (IStreamRequest, IEncina.Stream). Issue #257.
TASK: add the three inbound-stream interfaces, their PublicAPI lines and manifest entries.
KEY RULES: follow the maintainer's answers to Choices 1, 2, 3, 5; XML docs; no implementation.
REFERENCE FILES: src/Encina/Abstractions/IStreamRequest.cs, IStreamRequestHandler.cs, IStreamPipelineBehavior.cs
```

</details>

### Phase 2: Dispatcher, registration and gate refusal (pull request 2, 14 files)

<details>
<summary><strong>Tasks</strong></summary>

Blocked by the #4897 core refusal pull request. Its detector and startup-check names do not exist yet; the brief reads them from `main`.

1. **Create** `src/Encina/Core/BidirectionalStream.cs`: `internal sealed class BidirectionalStream<TRequest, TResponse> : IBidirectionalStream<TRequest, TResponse>`, constructor `(IServiceScopeFactory, IRequestContextAccessor, TimeProvider, ILogger<...>)` plus whatever the #4897 detector needs. Order per call: null stream yields the same kind of `Left` as `Encina.Stream.cs`; resolve and flow the context with `AmbientRequestContext` (a refusal is a `Left`); run the #4897 detector; create a scope; resolve the handler (`EncinaErrorCodes.HandlerMissing`); only then enumerate `requests`. Start the stream activity with the existing `EncinaDiagnostics` methods.
2. **Create** `src/Encina/Diagnostics/InboundStreamLogMessages.cs`: EventIds 14600-14602.
3. **Modify** `Dispatchers/MediatorAssemblyScanner.cs` and `Core/ServiceCollectionExtensions.cs`: scan `IStreamingHandler<,>`, register handlers with the configured lifetime, `TryAdd` the open generic `IBidirectionalStream<,>` and every dependency it resolves.
4. **Modify** the #4897 D5 startup check so it also covers registered `IStreamingHandler<,>` services.
5. **Modify** `Diagnostics/EventIdRanges.cs` (`CoreInboundStreaming = (14600, 14649)`), `docs/engineering/eventid-block-registry.md`, `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs`, `PublicAPI.Unshipped.txt` and `Encina.json`.
6. **Create** tests: `tests/Encina.UnitTests/Core/InboundStreamTests.cs` (order, `Left` pass-through, missing handler, gated type refused with no item read, both D10 opt-outs, cancellation, `ValidateOnBuild`/`ValidateScopes`, startup failure), `tests/Encina.GuardTests/Core/InboundStreamGuardTests.cs`, `tests/Encina.ContractTests/Core/InboundStreamContractTests.cs`.
7. **Create** `changelog.d/257-inbound-streaming.added.md`.

Targets (unit / guard / contract): `BidirectionalStream.cs` 95 / 50 / 70 (precedent `Core/StreamDispatcher.cs` 100 / 60 / 76); `InboundStreamLogMessages.cs` 0 / 0 / 0, source-generated delegates with no hand-written logic (precedent `Encina.SignalR` `Log.cs`). Touched files keep their targets: `MediatorAssemblyScanner.cs` 98 / 92 / 98, `ServiceCollectionExtensions.cs` 96 / 86 / 92, `EventIdRanges.cs` 95 unit, and the startup-check file whatever #4897 sets.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Phase 1 and the #4897 core refusal are merged (verify in src/Encina/Core). Issue #257.
TASK: implement the in-process inbound-stream dispatcher, its registration and its tests.
KEY RULES: deny before reading the first item; never swallow a Left; log type names and counts only,
never item content or keys; one scope per stream; EventIds 14600-14602 registered first.
REFERENCE FILES: src/Encina/Core/Encina.Stream.cs, StreamDispatcher.cs, ServiceCollectionExtensions.cs,
src/Encina/Dispatchers/MediatorAssemblyScanner.cs
```

</details>

### Phase 3: Invariants and documentation (pull request 3, 8 files)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `tests/Encina.PropertyTests/Core/InboundStreamPropertyTests.cs`: order and count are preserved for any item sequence; a refused stream reads zero items.
2. **Create** justification files `tests/Encina.LoadTests/Core/InboundStreaming.md` (streams share no mutable state) and `tests/Encina.BenchmarkTests/Core/InboundStreaming.md` (pass-through over the existing enumeration).
3. **Modify** `Encina.json`: add property 55 to `Core/BidirectionalStream.cs`.
4. **Create** `docs/features/bidirectional-streaming.md` (usage, gate refusal, transport table, back-pressure) and the ADR (next free number); **modify** the ADR index and `src/Encina/README.md`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: Phase 2 merged. Issue #257.
TASK: property tests, justification files, property target, feature page, ADR, README.
KEY RULES: docs go to docs-writer; no hand-typed coverage figures; state what is not offered.
REFERENCE FILES: docs/plans/bidirectional-streaming-implementation-plan-257.md, src/Encina/Core/
```

</details>

### Phase 4: SignalR adapter (pull request 4, 12 files)

<details>
<summary><strong>Tasks</strong></summary>

Blocked by Choice 8, by [#3367](https://github.com/dlrivada/Encina/issues/3367) (per-item identity of returned streams) and by the [#194 plan](signalr-package-implementation-plan-194.md) keeping the inbound hub (its Choice 1, option A).

1. **Modify** `src/Encina.SignalR/SignalROptions.cs` and `HubTypeRegistration.cs`: `AllowStream<TRequest, TResponse>(bool allowAnonymous = false)`, which captures a typed invoker (no runtime reflection). Deny-all stays the default.
2. **Modify** `MediatorHub.cs`: `IAsyncEnumerable<object> StreamItems(string itemTypeName, IAsyncEnumerable<JsonElement> items, CancellationToken cancellationToken)`. Authorize the name before reading any item; an item that fails to deserialize ends the stream with an error response; a `Left` is sent as the hub's error shape with the error code, never `EncinaError.Message`, and is not counted as success.
3. **Modify** `SignalRAllowListStartupCheck.cs` (log anonymous stream entries), `Log.cs` (next free ids of the package's registered range), `PublicAPI.Unshipped.txt`, `Encina.SignalR.json`.
4. **Create** `tests/Encina.UnitTests/SignalR/EncinaHubStreamingTests.cs`, `tests/Encina.GuardTests/SignalR/EncinaHubStreamingGuardTests.cs`, `tests/Encina.IntegrationTests/SignalR/HubStreamingIntegrationTests.cs` (real host: ordering, cancellation, denial, gated type refused).
5. **Modify** `src/Encina.SignalR/README.md` (including `StreamBufferCapacity` as the transport buffer); **create** `changelog.d/257-signalr-streaming.added.md`.

Targets keep today's values and add no new files: `MediatorHub.cs` unit 95 / guard 15; `SignalROptions.cs` 95 / 45; `SignalRAllowListStartupCheck.cs` 95 / 80; `HubTypeRegistration.cs` unit 95; `Log.cs` 0 (source-generated). No integration target: the suite is acceptance evidence, not a per-file obligation.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: Phases 2 and 3, #3367 merged; #194 Choice 1 answered with A. Issue #257.
TASK: SignalR client and bidirectional streaming over IBidirectionalStream.
KEY RULES: deny-all allow-list; authorize before reading items; no message text or content in
responses or logs; tests drive the real hub.
REFERENCE FILES: src/Encina.SignalR/MediatorHub.cs, SignalROptions.cs, HubTypeRegistration.cs
```

</details>

## Research

### Standards and specifications

| Reference | Relevance |
|---|---|
| gRPC core concepts, bidirectional streaming RPC | Cardinality model; mapped by #196 |
| ASP.NET Core SignalR streaming | `IAsyncEnumerable<T>` hub parameters and results |
| ADR-062 | Category of the gate refusal |

### Existing infrastructure

| Component | Location | Use |
|---|---|---|
| Stream dispatch and context flow | `src/Encina/Core/Encina.Stream.cs`, `StreamDispatcher.cs` | Pattern for the new dispatcher |
| Assembly scanner and registration | `src/Encina/Dispatchers/MediatorAssemblyScanner.cs`, `Core/ServiceCollectionExtensions.cs` | Handler discovery |
| Gate detector, startup check, opt-outs | #4897 core pull request (not merged) | Refusal |
| Hub allow-list and startup check | `src/Encina.SignalR/` | SignalR exposure |
| Typed gRPC services | [#196 plan](grpc-strong-typing-streaming-implementation-plan-196.md) | gRPC adapter, not duplicated |

SSE and ASP.NET HTTP streaming are server-to-client only; no plan on `main` is reused for them. The server-streaming documentation is the [#903 plan](streaming-docs-implementation-plan-903.md).

### Event ID allocation

| Package | Range | Notes |
|---|---|---|
| `Encina` | 14600-14649 `CoreInboundStreaming` | Not registered on `main` and reserved by no plan; 14600 handler missing, 14601 opened, 14602 completed |
| `Encina.SignalR` | its registered range (4600-4649 today) | #4007 TR-2 moves it; the brief reads the current range |

### Estimated file count

| Category | Files |
|---|---|
| Production code | 14 |
| Tests and justification files | 10 |
| Manifests, PublicAPI, EventId registry | 8 |
| Docs, README, changelog | 7 |

Counts are by pull request (39 entries; shared files count once per pull request).

## Combined AI Agent Prompts

<details>
<summary><strong>Combined prompt</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10, C# 14, pre-1.0, Railway Oriented Programming. Issue #257.
IMPLEMENTATION OVERVIEW: four pull requests: contracts; dispatcher with gate refusal; invariants and
docs; SignalR adapter. gRPC belongs to #196 Phase 5. Phase 2 needs the #4897 core refusal.
KEY PATTERNS: Either per item; deny before reading items; one scope and context per stream; no buffer;
no content in logs; AddEncina registers every dependency; per-flag targets met in the same PR.
REFERENCE FILES: docs/plans/bidirectional-streaming-implementation-plan-257.md,
src/Encina/Core/Encina.Stream.cs, StreamDispatcher.cs, src/Encina.SignalR/MediatorHub.cs
```

</details>

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Stream items are not cached |
| 2 | OpenTelemetry | ✅ | Stream activity with item count (Phase 2); no new meter, as existing streams have none |
| 3 | Structured Logging | ✅ | EventIds 14600-14602 and SignalR range; no content |
| 4 | Health Checks | ❌ | The dispatcher has no external dependency; SignalR's check is unchanged |
| 5 | Validation | ⏭️ | Gated item types are refused; per-item twins belong to #4897 |
| 6 | Resilience | ❌ | A live stream cannot be retried (Choice 7) |
| 7 | Distributed Locks | ❌ | No shared state |
| 8 | Transactions | ❌ | No meaning on a stream; stays refused (#4897 D3) |
| 9 | Idempotency | ❌ | Same decision; the handler owns deduplication |
| 10 | Multi-Tenancy | ✅ | `TenantId` flows with the stream's request context |
| 11 | Module Isolation | ✅ | The module context flows with the same context; module behaviors count as gates for the #4897 detector |
| 12 | Audit Trail | ⏭️ | With audit registered the stream is refused; the audit twin belongs to #4897 |

No new issue is needed for rows 5 and 12.

## Prerequisites & Dependencies

| Prerequisite | State | Needed by |
|---|---|---|
| #4897 core refusal (D3 step 1, D5, D10) | Open, not implemented | Phase 2 |
| #3367 per-invocation SignalR identity | Open | Phase 4 |
| #194 Choice 1 (inbound hub) | Pending | Phase 4 |
| #196 Phases 2, 3 and 5 | Open (spike #3400 decided: full build) | gRPC criterion |

Related, not blocking: #3396 (error mapping), #256 (consumer groups).

## Next Steps

1. The maintainer answers Choices 1, 2, 3, 5, 7, 8 and 9 when work starts.
2. Run `check-plan.ps1` without `-Draft` before briefing Phase 1.
3. Follow-up issues for WebSocket and NATS streaming if Choice 9 stays a).

## Maintainer Decisions

- **1** (2026-12-10): pending. Recommended: separate `IInboundStreamItem<TResponse>` marker.
- **2** (2026-12-10): pending. Recommended: injectable `IBidirectionalStream<,>`.
- **3** (2026-12-10): pending. Recommended: one handler interface.
- **5** (2026-12-10): pending. Recommended: core `Encina`.
- **7** (2026-12-10): pending. Recommended: no resume.
- **8** (2026-12-10): pending. Recommended: SignalR here, gRPC in #196.
- **9** (2026-12-10): pending. Recommended: follow-up issues.

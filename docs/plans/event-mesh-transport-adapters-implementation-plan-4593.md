# Implementation Plan: Event Mesh transport adapters, one `Encina.EventMesh.<Transport>` package per transport, starting with Dapr

> **Issue**: [#4593](https://github.com/dlrivada/Encina/issues/4593)
> **Type**: Feature
> **Verified against**: origin/main `9bfcaedf5` (2026-11-30)
> **Complexity**: High (8 phases; the shared pieces and the Dapr adapter are 5 pull requests of 10, 3, 13, 7 and 9 files, then two pull requests of 13 and 13 files per further ingress adapter and one of 15 files per egress-only adapter)
> **Estimated Scope**: about 350 lines of production code and 600 lines of tests per adapter package; about 450 lines for the shared pieces
> **Family**: transport-new-2 follow-ups (#4592 Kinesis fan-out, #4593 this plan, #4597 and #4598 Dapr follow-ups). Related plans: #310 (the mesh and the port), #242 (the Dapr transport), #387 (the Dapr core).

---

## Summary

The mesh planned by #310 ships `IMeshTransportAdapter` and a delegate-based adapter and proves the cross-transport path with the in-process bus and Redis.PubSub; the issue's own examples (Kafka to RabbitMQ to Azure Service Bus) and its third package `Encina.EventMesh.Dapr` need one adapter per transport. State of `origin/main` (`dd6017116`, searched with `git grep` on 2026-11-30):

- Nothing exists yet: `src/` has no `Encina.EventMesh`, no `Encina.Dapr`, no `IMeshTransportAdapter` and no `IDaprMessagePublisher` (case-insensitive grep for `dapr`, `EventMesh` and `IMeshTransportAdapter` over `src` finds no hit). The plans of #310 (mesh, port in its pull request 5), #242 (Dapr pub/sub, publisher and streaming subscribe in its pull requests 2 and 3) and #387 (Dapr core, pull requests 1 and 2) are merged and their code is not, so every pull request below builds only after its prerequisites are on `main` (Prerequisites).
- The existing transports expose per-transport typed publishers, not one interface: `IMQTTMessagePublisher` and `IRedisPubSubMessagePublisher` publish and subscribe (`PublishAsync<TMessage>` and `SubscribeAsync<TMessage>`, both `ValueTask<IAsyncDisposable>` for subscribe), `IKafkaMessagePublisher` has `ProduceAsync`, `IRabbitMQMessagePublisher`, `INATSMessagePublisher`, `IAzureServiceBusMessagePublisher` and `IAmazonSQSMessagePublisher` publish only (#1609, open), `IInMemoryMessageBus` publishes and subscribes. gRPC and GraphQL have no outbound publisher (the publisher-interface grep over `src/Encina.*/I*Publisher.cs` finds seven transports), so they get no adapter. A publisher interface exists in `src/Encina.AmazonSQS/IAmazonSQSMessagePublisher.cs` with `string? messageId = null` at lines 22, 38 and 72; the outbox passes its row id there.
- The mesh event is `MeshEvent(object Payload, MeshEventMetadata Metadata, string SourceNode)` and the target is `MeshTarget(string NodeId, string? Region = null)`; the port is `PublishAsync(MeshEvent, MeshTarget, ct)`, `SubscribeAsync(pattern, handler, ct)` and `CanSubscribe` (the #310 plan, pull requests 2 and 5). Because `Payload` is an `object`, an adapter must put it on the wire in a form every consumer can read back (Design Choice 3).
- Tenancy: `MultiTenancyMarker` (`src/Encina/Abstractions/MultiTenancyMarker.cs`) is the container signal that tenancy is on; `ITenantContext` does not exist (grep of `src`). Tenant and module headers of mesh events are the deferred issue #4364 (open), and the new transports' own tenant and module metadata is #4363 (open); this plan only passes `MeshEventMetadata.Headers` through unchanged so it works when they land.

Delivered: the shared pieces in `Encina.EventMesh` (a public wire envelope and a public pattern matcher façade, Design Choices 3 and 4), a contract test base every adapter subclasses, the package `Encina.EventMesh.Dapr` over `IDaprMessagePublisher` (egress and ingress), and the repeatable recipe plus ordered list for the other transports: ingress-capable adapters (MQTT, Redis.PubSub, in-process bus, then Redis.Streams, Pulsar, ActiveMQ, Google Cloud Pub/Sub, Event Hubs, Kinesis, ZeroMQ once their plans are implemented) and egress-only adapters (RabbitMQ, Kafka, NATS, Azure Service Bus, Amazon SQS until #1609 is done).

**Provider category**: Messaging transports (AGENTS.md section 5): the feature touches transport-specific code, so every transport of the category that can carry events gets an adapter; gRPC and GraphQL are server bridges with no publisher and are listed as not applicable in the documentation. Amazon EventBridge (#238) is not in the issue's matrix; adding it is one more row of the wave table in Phase 6 when the maintainer wants it.

**Shared pieces and order**: this plan owns `MeshWireEnvelope`, `MeshEventMatcher` and the adapter contract test base (Phases 1 and 2). #310 owns the port, the delegate adapter, the ingress hosted service and the mesh health check; #242 owns `IDaprMessagePublisher`; #387 owns `AddEncinaDapr`. Order: Phases 1 and 2, then Dapr (Phases 3 to 5), then the waves (Design Choice 1), then documentation.

---

## Design Choices

<details>
<summary><strong>1. Order of the adapters (Dilemma D1, the issue's own)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Dapr first (the issue's named package), then the transports that subscribe, then the publish-only ones as egress targets** | Follows the issue's package name; the ingress-capable adapters prove the whole mesh path (publish, ingress, gateway) first | Waits for #242 pull requests 2 and 3 and #387 pull requests 1 and 2; the issue's examples (Kafka, RabbitMQ, Azure Service Bus) come last |
| **B) The existing ten transports first (RabbitMQ, Kafka, Azure Service Bus, NATS, Amazon SQS are the issue's examples and publish only today)** | Starts on code that is on `main` today; the demo of the issue works earlier | Egress-only: no adapter pair can both subscribe, so the cross-transport integration criterion cannot be met until #1609 or the ingress-capable adapters exist |

### Chosen Option: **A, Dapr first** (recommended, pending the maintainer)

### Rationale

A wins when #242 lands first, because the first adapter then proves publish, ingress and the contract base; B wins when the issue's demo scenario (Kafka to RabbitMQ to Azure Service Bus) is the priority and #242 is late. The phases below are written so the per-adapter recipe (Phase 6) works in either order.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Package per transport or adapter inside each transport package (Dilemma D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One package `Encina.EventMesh.<Transport>` per transport, referencing `Encina.EventMesh` and the transport package** | Transports stay independent of the mesh (pay-for-what-you-use, AGENTS.md section 1); a mesh user takes only the transports it uses | Up to 16 small packages to document, pack and keep in the manifests |
| **B) The adapter lives inside each transport package** | Discoverable; no extra package per transport | Every transport package references `Encina.EventMesh` and its dependencies |
| **C) One `Encina.EventMesh.Transports` package with every adapter** | One package | Takes every transport SDK as a dependency |

### Chosen Option: **A, one package per transport** (recommended, pending the maintainer)

### Rationale

A is the shape the #310 plan recommends (its Design Choice 7, also pending) and the issue names; B wins if discoverability matters more than the dependency graph, in which case the adapter classes move unchanged into the transport packages and every phase below still applies. C wins only for a single-download convenience.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. The wire envelope shared by every adapter (Dilemma D3)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A public `MeshWireEnvelope` record in `Encina.EventMesh` (`EventId`, `TypeName`, `SourceNode`, `OccurredAtUtc`, `Traceparent`, `Hops`, `Headers`, `Payload` as a `JsonElement`) with `Create(MeshEvent, JsonSerializerOptions?)` and `ToIncomingEvent(adapterName)` returning `Either`; this plan adds it in pull request 1** | One wire shape for every transport, so any two adapters interoperate; written and tested once | A public API in `Encina.EventMesh`, frozen at 1.0, that #310 did not plan |
| **B) Each adapter package keeps its own internal envelope** | No new public API in the mesh | Up to 16 copies; two adapters need not agree on a shape, so a Kafka-to-RabbitMQ hop can corrupt events |
| **C) Use the CloudEvents formatter of `Encina.EventMesh.CloudEvents` (#310 pull request 8) as the wire format** | A standard envelope | Every adapter takes `CloudNative.CloudEvents`; the typed publishers (`PublishAsync<TMessage>`) serialize their own JSON, so the CloudEvent would be encoded twice |

### Chosen Option: **A, a shared wire envelope** (recommended, pending the maintainer)

### Rationale

A wins because the mesh's value is cross-transport hops, which need one shape; B wins if the maintainer wants no new public API before 1.0 and accepts per-adapter drift; C wins if a CloudEvents wire format is wanted on every broker (the formatter can then be called inside `MeshWireEnvelope`, a later change). Serialization of the application's payload is `Internal` (R4) and a structurally invalid inbound envelope is `InvalidRequest` (R3), both ADR-062.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. How a Dapr topic and a mesh pattern meet (Dilemma D4)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Egress topic is `MeshTarget.NodeId`; the adapter holds one transport subscription per entry of `IngressTopics` (opened on the first `SubscribeAsync`) and a local dispatcher: each `SubscribeAsync(pattern, handler)` registers its handler and matcher with the dispatcher, and an event is delivered to every handler whose pattern matches (several matching handlers all run; if one fails the delivery fails and the transport redelivers, at-least-once). An event that matches no registered pattern is acknowledged and skipped, because no subscription of this node asked for it** | A mesh target is a node, so the topic is the node's inbox; Dapr topics have no wildcard grammar and the matcher gives the mesh pattern meaning; two patterns on one topic cannot steal each other's events (one subscription, local fan-out); no redelivery storm for events the node has no route for | The operator lists ingress topics in options; an event of a type no subscription wants is dropped without a trace at this layer (the gateway's fail-closed `route_not_found` of #310 only sees events that reach it); `MeshTarget.Region` is not mapped to a component (one adapter instance, one pub/sub component); consumer-group semantics stay the mesh's, the adapter has none |
| **B) Topic is the event type name; ingress subscribes one topic per exact type** | Pure publish-subscribe by type; no filter code | A pattern with `*` or `#` cannot be subscribed (Dapr topics are literal), and a target node has no address |

### Chosen Option: **A, node-addressed topics with an ingress filter** (recommended, pending the maintainer)

### Rationale

A wins for the gateway's node-addressed routing (the issue's `MeshTarget`); B wins for a deployment that wants Dapr's native subscriptions per event type and exact patterns only. Regions are expressed by registering one adapter per Dapr component and selecting it in the route table (#310 Design Choice 6).

**Class:** Dilemma

</details>

<details>
<summary><strong>5. A failed inbound delivery (Dilemma D5)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Every `Left` from the mesh handler fails the transport handler, so the transport's own policy applies (Dapr: redelivery, then the dead-letter topic of the #242 plan when configured)** | Nothing succeeds silently (AGENTS.md section 3); no classification code in 16 adapters | A permanently invalid envelope is retried until the transport gives up |
| **B) A `Left` of category `Validation` or `InvalidRequest` is written to `IDeadLetterStore` by the adapter and acknowledged; other categories fail the handler** | No retry of events that can never succeed | Every adapter then depends on the dead-letter store and duplicates the mesh's own dead-letter step (#310 Design Choice 8) |

### Chosen Option: **A, the transport's policy decides** (recommended, pending the maintainer)

### Rationale

A wins when the transports already have retry limits and dead-letter topics (Dapr, Pulsar, ActiveMQ); B wins for a transport with unbounded redelivery. A cancellation is never a `Left` and is never counted as a failure (ADR-062 R5).

**Class:** Dilemma

</details>

<details>
<summary><strong>6. How an adapter reports health to the mesh check (Dilemma D6)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A health member on the port, `CheckHealthAsync(ct)` returning `Either<EncinaError, Unit>`; each adapter delegates to its transport's own check** | The mesh health check and topology read every adapter the same way; the contract base can assert it | Amends the port of the merged #310 plan, which has no such member: the amendment is a plan delta of #310 pull request 5 owned by whoever implements #310 (the orchestrator opens the correction issue); it blocks only the health case of this plan |
| **B) No port member, as the #310 plan has it today: the mesh health check and topology read each adapter's health from the transport's registered health check (#310 Design Choice 10 and Phase 6), which the adapter registration names** | The port stays as planned; no amendment; the transport's own check (for Dapr `encina-dapr-pubsub` of #242) is reused | The name coupling is a string; a health check that reads other checks must avoid recursing into itself (#310's concern) |

### Chosen Option: **B, the port stays as #310 plans it** (recommended, pending the maintainer)

### Rationale

B is what the merged #310 plan decides, so it needs no amendment and no blocked pull request; A wins if the maintainer wants health on the port and accepts the #310 plan delta before any adapter exists. Phases 2 and 4 are written to hold under both answers: the contract base has no health case until D6 is answered (under A it gains one, under B the adapter registration carries the health check name), and the adapter's registration passes the transport's check name.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. Cross-transport integration tests (Dilemma D7)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Each ingress-capable adapter is paired once with the Redis.PubSub adapter (the one broker with a shared fixture today, `RedisCollection`); the Dapr adapter, built before the Redis.PubSub adapter, is first paired with the #310 delegate adapter over `IRedisPubSubMessagePublisher`, and the real pair test with the `Encina.EventMesh.RedisPubSub` adapter lands in that adapter's pull request** | N tests for N adapters; one container family; no pull request uses a package built later | Two non-Redis adapters are never tested together |
| **B) Every pair of ingress-capable adapters** | Finds pair-specific serialization faults | N squared tests and as many containers as adapters |

### Chosen Option: **A, each adapter against Redis.PubSub** (recommended, pending the maintainer)

### Rationale

A wins for cost and for the shared wire envelope (Design Choice 3), which makes pair-specific faults unlikely; B wins if an adapter ever adds its own wire handling. The criterion "a cross-transport integration test per adapter pair that both subscribe" is read as A until the maintainer answers.

**Class:** Dilemma

</details>

<details>
<summary><strong>8. The event id is the message id of the target transport</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Pass `MeshEventMetadata.EventId` as the `messageId` argument of the transport publisher** | The consumer deduplicates on one id across hops; the same rule every existing publisher applies to the outbox row id | A transport may constrain the id: Amazon SQS requires 1 to 128 printable ASCII characters without spaces when it is the deduplication id (`IAmazonSQSMessagePublisher.cs` line 64), so such an event id makes the egress return that transport's own `Left`, never a silently replaced id |
| **B) Let the transport generate a new id per hop** | No mapping code | The id changes at every hop, so idempotency (the inbox) cannot span the mesh |

### Chosen Option: **A, the event id travels as the message id**

### Rationale

Every publisher takes `messageId` and generates one only when the caller gives none: `IRedisPubSubMessagePublisher.cs` line 22, `IMQTTMessagePublisher.cs` line 26 (a `MessageId` user property), `IKafkaMessagePublisher.cs` lines 24 and 58 (a `MessageId` header), `IRabbitMQMessagePublisher.cs` lines 25 and 44, `INATSMessagePublisher.cs` lines 22 and 56 (`Nats-Msg-Id`, deduplicated by JetStream only inside its window), `IAzureServiceBusMessagePublisher.cs` lines 22, 38 and 56, `IAmazonSQSMessagePublisher.cs` lines 22, 38 and 72; a new id per hop would break the inbox rule of AGENTS.md section 3.

**Class:** Trivial
**Settled by:** the `messageId` parameter of the seven publisher interfaces listed above (`src/Encina.<Transport>/I<Name>MessagePublisher.cs`); AGENTS.md section 3 (Inbox: idempotent processing)

</details>

---

## Implementation Phases

### Phase 1: The shared wire envelope and the pattern matcher façade (pull request 1)

> **Goal**: `Encina.EventMesh` gains the two public pieces every adapter needs. Prerequisite: #310 pull requests 1 to 5 merged.

<details>
<summary>Tasks</summary>

1. `src/Encina.EventMesh/Wire/MeshWireEnvelope.cs` (public sealed record): the members of Design Choice 3, `static Either<EncinaError, MeshWireEnvelope> Create(MeshEvent @event, JsonSerializerOptions? options = null)` (serializes the payload with `JsonSerializer.SerializeToElement(payload, payload.GetType(), options)`; a payload that cannot be serialized is `encina.eventmesh.wire_serialize_failed`, `Internal`, R4, constant message, the exception goes to `ForLogging()` by the caller) and `Either<EncinaError, IncomingEvent> ToIncomingEvent(string adapterName)` (a blank event id or type name is `encina.eventmesh.wire_invalid`, `InvalidRequest`, R3). The member names of `IncomingEvent` are read from #310 pull request 4 when this pull request starts.
2. `src/Encina.EventMesh/Wire/MeshEventMatcher.cs` (public sealed): `static Either<EncinaError, MeshEventMatcher> Create(string pattern)` (a bad pattern is the existing `encina.eventmesh.invalid_pattern`) and `bool IsMatch(string eventType)`, a thin façade over the internal `MeshPattern` of #310 pull request 2 (no second matcher).
3. `src/Encina.EventMesh/Wire/MeshAdapterErrors.cs` (public static): `PublishOnly()` returning `encina.eventmesh.adapter_publish_only`, `Internal` (ADR-062 R4: a missing handler or capability is `Internal`, never 501; R3 covers field rules and missing headers, keys, ids and tenants, which this is not; `FailedPrecondition` is forbidden before #3420), the answer of `SubscribeAsync` on an adapter whose `CanSubscribe` is false. Constants for the three new codes are added to the `EventMeshErrorCodes.cs` of #310 (one constants class).
4. `PublicAPI.Unshipped.txt` of `Encina.EventMesh` (through `mechanical-fixer`: the lines are decided from the signatures above).
5. Tests: `MeshWireEnvelopeTests` (unit: round trip of a record payload, non-serializable payload, blank ids), `MeshEventMatcherTests` (unit: wildcards agree with the internal matcher), `MeshWireEnvelopePropertyTests` (FsCheck: `Create` then `ToIncomingEvent` preserves id, type, headers and hops for generated events), guard edit (`EventMeshGuardTests`: null event, null adapter name, null pattern), manifest edit (`Encina.EventMesh.json`).

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina.EventMesh (#310) is merged to pull request 5 and has IMeshTransportAdapter, MeshEvent, MeshEventMetadata, IncomingEvent and the internal MeshPattern. Every adapter needs one wire shape and a public way to match a pattern.
TASK: Add MeshWireEnvelope, MeshEventMatcher and MeshAdapterErrors to Encina.EventMesh with their error codes, PublicAPI lines, unit, property and guard tests.
KEY RULES: Either everywhere; ADR-062 categories named in code (serialize failure Internal R4, invalid envelope InvalidRequest R3, publish-only Internal R4); constant error messages; no payload or id in any message; no second matcher; targets never go down; CRAP <= 10; PublicAPI through mechanical-fixer.
REFERENCE FILES: src/Encina.AmazonSQS/ServiceCollectionExtensions.cs, .github/coverage-manifest/Encina.AmazonSQS.json, docs/architecture/adr/062-error-category-contract.md.
```

</details>

---

### Phase 2: The adapter contract test base (pull request 2)

> **Goal**: one contract every adapter must pass, proven first against the delegate adapter of #310.

<details>
<summary>Tasks</summary>

1. `tests/Encina.ContractTests/EventMesh/MeshTransportAdapterContractBase.cs` (abstract): `CreateAdapterAsync()` and `CanSubscribe` supplied by the subclass; cases: publish then ingress delivers an equal event (type, id, headers, hops, payload JSON) when `CanSubscribe`; `SubscribeAsync` on a publish-only adapter returns `adapter_publish_only`; a cancelled token propagates as `OperationCanceledException` and is never a `Left`; two patterns on one subscription source each receive only their matching events and an event matching neither is acknowledged. There is no health case: it is added when D6 is answered (under option A as a case of the base, under option B as a registration check), so this pull request holds under both answers.
2. `DelegateMeshTransportAdapterContractTests` (subclass over `MeshTransportAdapter.Create` of #310 pull request 5), so the base is proven against real code before any adapter uses it.
3. No production file: the contract and unit targets of the files under test are set by the pull requests that add them; this pull request has no per-file targets.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Phase 1 is merged. #240 defines TransportConformanceContractBase for the new transports; this base is the mesh-side equivalent.
TASK: Write MeshTransportAdapterContractBase and its first subclass over the delegate adapter.
KEY RULES: real implementations only (no reflection-only tests); cancellation is an exception, not a Left; one behavior per test; Shouldly through Encina.Testing.Shouldly.
REFERENCE FILES: tests/Encina.ContractTests (existing base classes), docs/plans/redis-streams-implementation-plan-240.md (the conformance base).
```

</details>

---

### Phase 3: The Dapr package skeleton, options and DI (pull request 3)

> **Goal**: `Encina.EventMesh.Dapr` exists with validated options. Prerequisites: Phase 1, #242 pull request 2, #387 pull requests 1 and 2.

<details>
<summary>Tasks</summary>

1. `src/Encina.EventMesh.Dapr/Encina.EventMesh.Dapr.csproj` (net10.0; project references `Encina.EventMesh` and `Encina.Dapr.PubSub`), `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt`, `Encina.slnx` entry.
2. `EncinaEventMeshDaprOptions` (public sealed): `AdapterName` (default `dapr`), `EnableIngress` (default false), `IngressTopics` (required, at least one, when `EnableIngress`), `SerializerOptions` (`JsonSerializerOptions?`). No secret (the sidecar token is `EncinaDaprOptions` of #387). There is no `PubSubName` here, unlike the issue's example `AddEncinaEventMeshDapr(o => o.PubSubName = "pubsub")`: the component name already lives in `EncinaDaprPubSubOptions.PubSubName` of #242, and a second setting would give two sources for one fact; the application sets it with `AddEncinaDaprPubSub(o => o.PubSubName = ...)`. `EncinaEventMeshDaprOptionsValidator : IValidateOptions<...>`.
3. `ServiceCollectionExtensions.AddEncinaEventMeshDapr(this IServiceCollection, Action<EncinaEventMeshDaprOptions>? configure = null)`: options with `ValidateOnStart`, the validator through `TryAddEnumerable`. The adapter registration is added in Phase 4, so this pull request registers only options and validator; a DI test builds the provider with `ValidateOnBuild` and `ValidateScopes`.
4. Tests: `EncinaEventMeshDaprOptionsTests`, `ServiceCollectionExtensionsTests` (unit), `EventMeshDaprGuardTests` (guard: null `services`, null `configure` accepted); `UnitTests.csproj` and `GuardTests.csproj` project references; manifest `.github/coverage-manifest/Encina.EventMesh.Dapr.json` with the unit and guard targets of these files and their one-sentence justifications at file and package level.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Encina.Dapr.PubSub (#242) provides IDaprMessagePublisher and AddEncinaDaprPubSub; Encina.EventMesh (#310 plus Phase 1) provides the port and the wire envelope.
TASK: Create the Encina.EventMesh.Dapr skeleton with validated options and AddEncinaEventMeshDapr, with unit and guard tests and the manifest.
KEY RULES: options hold no secret; validation fails at startup with OptionsValidationException; TryAdd registrations only; IOptions<T>, never T; public constructors for DI; a DI test with ValidateOnBuild and ValidateScopes; the namespace Encina.Dapr shadows Dapr, write using Dapr.Client; PublicAPI and the manifest through mechanical-fixer.
REFERENCE FILES: src/Encina.AmazonSQS/EncinaAmazonSQSOptions.cs, src/Encina.AmazonSQS/ServiceCollectionExtensions.cs, .github/coverage-manifest/Encina.AmazonSQS.json.
```

</details>

---

### Phase 4: The Dapr adapter, egress and ingress (pull request 4)

> **Goal**: `DaprMeshTransportAdapter` forwards events to and from a Dapr pub/sub component. Prerequisites: Phase 3, #242 pull request 3 (streaming subscribe), #310 pull request 5.

<details>
<summary>Tasks</summary>

1. `DaprMeshTransportAdapter : IMeshTransportAdapter` (public sealed; constructor `IServiceScopeFactory`, `IOptions<EncinaEventMeshDaprOptions>`; `IDaprMessagePublisher` is scoped in #242, so the singleton adapter never holds it: each `PublishAsync` creates a scope, and each ingress topic subscription holds one scope until it is disposed, which is sound only because #242's publisher keeps no per-call state (it holds the `DaprClient`, options and logger); a publisher with state would get a scope per call). `Name` is `AdapterName`; `CanSubscribe` is `EnableIngress`.
2. `PublishAsync(MeshEvent, MeshTarget, ct)`: `MeshWireEnvelope.Create`, then `IDaprMessagePublisher.PublishAsync(envelope, topic: target.NodeId, messageId: event id, headers: metadata headers)`; a `Left` (`encina.dapr.pubsub.publish_failed`, `Internal`) is returned unchanged; cancellation propagates as `OperationCanceledException`.
3. `SubscribeAsync(pattern, handler, ct)`: with `EnableIngress` off it returns `MeshAdapterErrors.PublishOnly()`; otherwise it builds the `MeshEventMatcher` (a bad pattern is a `Left`) and registers the handler with the adapter's local dispatcher (Design Choice 4); the first registration opens one `SubscribeAsync<MeshWireEnvelope>` per `IngressTopics` entry, so two patterns on one topic share one transport subscription; the dispatcher runs every matching handler, acknowledges an event no handler matches, and turns a `Left` from any handler into a failed delivery (Design Choice 5); because the redelivery re-runs handlers that already succeeded, every registered handler must be idempotent on the event id (documented and tested with a redelivery case); the returned `IAsyncDisposable` removes the handler and, with the last one, disposes the topic subscriptions and their scopes.
4. Health (Design Choice 6): under option B the adapter registration names the check of #242, `encina-dapr-pubsub` (`DaprPubSubHealthCheck`), which the mesh reads; under option A the adapter's `CheckHealthAsync` delegates to it. No logging and no telemetry of its own: failures are `Left` values logged by the mesh's forward and ingress messages (#310 range 40639-40643) and by the transport's own messages (#242 range 40550-40569); the mesh spans cover the hop.
5. DI: `AddEncinaEventMeshDapr` registers the adapter through the adapter registration of #310 pull request 5 (`AddEncinaEventMeshAdapter`, signature read from `main`), with `AddEncinaDaprPubSub` as its dependency (registration completeness); the DI test resolves the adapter and the mesh with `ValidateOnBuild` and `ValidateScopes`.
6. Tests: `DaprMeshTransportAdapterTests` (unit over a substituted `IDaprMessagePublisher`: topic, message id, headers, `Left` pass-through, two patterns on one topic each get only their events, an event matching none is acknowledged, handler `Left` fails the handler, dispose), `DaprMeshAdapterRegistrationTests`, guard edit (null arguments of the constructor and methods), manifest edit, `PublicAPI.Unshipped.txt` edit (through `mechanical-fixer`).

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: Phase 3 is merged. IDaprMessagePublisher (#242) is scoped and returns ValueTask<Either<EncinaError, string>>; subscribe is SubscribeAsync<TMessage>(Func<TMessage, ValueTask>, string? topic, ct) returning ValueTask<IAsyncDisposable>.
TASK: Implement DaprMeshTransportAdapter (egress and ingress), its registration through AddEncinaEventMeshAdapter and their tests.
KEY RULES: a singleton never holds a scoped service (IServiceScopeFactory); the event id is the message id; a Left is never turned into success; cancellation is an exception, never a Left; the ingress handler wrapper never lets an exception escape into the SDK loop except the deliberate failure that requests redelivery; no payload or id in any log or error message; an event that does not match the pattern is acknowledged, not an error.
REFERENCE FILES: docs/plans/dapr-pubsub-implementation-plan-242.md (phases 2 and 3), docs/plans/event-mesh-implementation-plan-310.md (phase 5), src/Encina.Redis.PubSub.
```

</details>

---

### Phase 5: Dapr contract and integration tests (pull request 5)

> **Goal**: the Dapr adapter passes the contract and crosses a real broker. Prerequisites: Phase 4, #242 pull request 5 (the sidecar fixture and collection), #240 pull request 5.

<details>
<summary>Tasks</summary>

1. `tests/Encina.ContractTests/EventMesh/Dapr/DaprMeshTransportAdapterContractTests.cs`, a subclass of the Phase 2 base in the sidecar collection of #242 (a Dapr in-memory pub/sub component).
2. `tests/Encina.IntegrationTests/EventMesh/Dapr/DaprMeshAdapterIntegrationTests.cs` (`[Trait("Category","Integration")]`, `[Trait("Transport","Dapr")]`): an event published to the Dapr adapter reaches a second node's ingress through the sidecar, and a pair test of the Dapr adapter with the #310 delegate adapter built over `IRedisPubSubMessagePublisher` in `RedisCollection` (Design Choice 7: the `Encina.EventMesh.RedisPubSub` package does not exist yet, so the pair test with the real Redis.PubSub adapter is in that adapter's pull request).
3. `ContractTests.csproj` and `IntegrationTests.csproj` project references; manifest edit entering the contract and integration targets of the table below with their justifications; the package README and the changelog fragment `changelog.d/4593-event-mesh-dapr-adapter.added.md` (through `docs-writer` and `mechanical-fixer`); one pair of load and benchmark justification `.md` files for the whole adapter family (`tests/Encina.LoadTests/EventMesh/Adapters/EventMeshAdapters.md` and the benchmark counterpart), so later adapter pull requests add none.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: The Dapr adapter is merged. The shared sidecar fixture and its collection come from #242 pull request 5; RedisCollection exists.
TASK: Add the contract subclass and the integration tests for the Dapr adapter, including the pair test with the delegate adapter over the Redis.PubSub publisher.
KEY RULES: shared [Collection] fixtures only, never a per-class container; ClearAllDataAsync in InitializeAsync; no Thread.Sleep; real implementations; targets never go down.
REFERENCE FILES: tests/Encina.IntegrationTests/MessageBrokers, docs/plans/dapr-pubsub-implementation-plan-242.md (phase 5).
```

</details>

---

### Phase 6: The ingress-capable adapters (one or two pull requests per adapter)

> **Goal**: the recipe of Phases 3 to 5 repeated per transport, in this order (Design Choice 1). It is not a sweep: each publisher interface differs, so each adapter is its own pull request group with its own tests.

<details>
<summary>Tasks</summary>

1. The wave table (package, publisher, ingress member, prerequisite): `Encina.EventMesh.RedisPubSub` (`IRedisPubSubMessagePublisher.PublishAsync` / `SubscribeAsync`, none), `Encina.EventMesh.MQTT` (`IMQTTMessagePublisher`, none), `Encina.EventMesh.InMemory` (`IInMemoryMessageBus`, none; the #310 tests build this one with the delegate factory), then `Encina.EventMesh.RedisStreams` (#240), `Encina.EventMesh.Pulsar` (#239), `Encina.EventMesh.ActiveMQ` (#241), `Encina.EventMesh.GoogleCloudPubSub` (#237), `Encina.EventMesh.AzureEventHubs` (#611), `Encina.EventMesh.AmazonKinesis` (#612) and `Encina.EventMesh.ZeroMQ` (#610), each after that transport's code is on `main`.
2. Per ingress adapter, two pull requests. (a) Skeleton, 13 files: csproj, 2 `PublicAPI` files, `Encina.slnx`, options, validator, DI, `UnitTests.csproj` and `GuardTests.csproj` references, manifest, options test, DI test, guard test. (b) Adapter and tests, 13 files: adapter, DI edit, `PublicAPI` edit, adapter unit test, registration test, guard edit, manifest edit, contract subclass, `ContractTests.csproj` and `IntegrationTests.csproj` references, pair integration test, README, changelog fragment. The family's load and benchmark justification files exist from Phase 5.
3. The `RedisPubSub` adapter is the first of the wave: its pull request (b) pairs it with the real Dapr adapter and replaces the delegate-adapter pair of Phase 5; each later ingress adapter pairs with the `RedisPubSub` adapter (Design Choice 7).

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT: The Dapr adapter (Phases 3 to 5) is the template; the contract base and the wire envelope exist.
TASK: Write the adapter package for the transport named in your brief, following the Dapr adapter file by file, with its tests.
KEY RULES: one package per transport; the event id is the message id; a Left fails the transport handler; subscribe on a publish-only adapter is adapter_publish_only; at most 15 files per pull request; a pull request builds alone.
REFERENCE FILES: src/Encina.EventMesh.Dapr (after Phase 5), the transport package of the adapter, tests/Encina.ContractTests/EventMesh.
```

</details>

---

### Phase 7: The egress-only adapters

> **Goal**: RabbitMQ, Kafka, NATS, Azure Service Bus and Amazon SQS become egress targets until #1609 gives them a subscribe member.

<details>
<summary>Tasks</summary>

1. `Encina.EventMesh.RabbitMQ`, `Encina.EventMesh.Kafka` (over `ProduceAsync`, the event id as its `messageId`, sent in the `MessageId` header), `Encina.EventMesh.NATS`, `Encina.EventMesh.AzureServiceBus` and `Encina.EventMesh.AmazonSQS` (whose deduplication-id rule makes an invalid event id a `Left`, Design Choice 8): `CanSubscribe` is false and `SubscribeAsync` returns `adapter_publish_only`; one pull request each of 15 files (csproj, adapter, DI, 2 `PublicAPI` files, `Encina.slnx`, three test project references, manifest, unit test, registration test that builds the provider with `ValidateOnBuild` and `ValidateScopes`, guard test, contract subclass, README; no options, no ingress, no pair test), with the changelog fragment of the five adapters in the documentation pull request.
2. When #1609 adds a subscribe member to a transport, its adapter gains ingress in a pull request of its own and moves to the table of Phase 6.

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT: These five transports publish only today (src/Encina.RabbitMQ, Kafka, NATS, AzureServiceBus, AmazonSQS publisher interfaces).
TASK: Write the egress-only adapter for the transport named in your brief.
KEY RULES: CanSubscribe false; the contract base proves adapter_publish_only; the event id is the message id; no invented subscribe.
REFERENCE FILES: src/Encina.EventMesh.Dapr, the transport's I*MessagePublisher.cs, tests/Encina.ContractTests/EventMesh.
```

</details>

---

### Phase 8: Documentation and finalization (last pull request)

<details>
<summary>Tasks</summary>

1. Each adapter pull request carries its package README (Phases 5 to 7); this documentation pull request holds the feature page `docs/features/event-mesh-adapters.md` listing the adapters, which are egress only and which transports (gRPC, GraphQL) have none; XML documentation on every public API; the changelog fragment of the egress-only adapters `changelog.d/4593-event-mesh-egress-adapters.added.md` (through `mechanical-fixer`); `docs/INVENTORY.md` rows; an ADR only if the maintainer's answer to D3 adds a public wire contract to the mesh (number assigned when the ADR pull request opens).
2. Per-file coverage targets, one-sentence justifications (the Dapr adapter; later adapters copy the pattern):

   | File | Unit | Guard | Contract | Property | Integration | Justification |
   |------|-----:|------:|---------:|---------:|------------:|---------------|
   | `Wire/MeshWireEnvelope.cs` | 95 | 25 | 0 | 90 | 0 | Pure mapping; the property test covers the round trip, unit tests the failure branches; guard reaches the null checks only |
   | `Wire/MeshEventMatcher.cs` | 100 | 20 | 0 | 0 | 0 | A façade over the tested matcher; every branch is unit tested |
   | `Wire/MeshAdapterErrors.cs` | 100 | 0 | 0 | 0 | 0 | One factory, no parameter to guard |
   | `EncinaEventMeshDaprOptions.cs` and validator | 100 | 0 | 0 | 0 | 0 | Pure data and rules, reached by unit tests |
   | `DaprMeshTransportAdapter.cs` | 90 | 25 | 60 | 0 | 60 | A substituted publisher drives every branch; contract and integration cover the real sidecar path and leave the failure branches that need a broken sidecar |
   | `ServiceCollectionExtensions.cs` (Dapr) | 90 | 40 | 0 | 0 | 0 | Registration, guards and the DI test |
   | Egress-only adapters (each) | 90 | 25 | 60 | 0 | 0 | No ingress; the contract base covers `adapter_publish_only` and cancellation; no integration target because the transport has no subscribe to pair (justified in the pull request) |

   The edited `Encina.EventMesh` files keep the targets #310 sets: no row of `Encina.EventMesh.json` exists on `main` (the manifest is created by #310 pull request 1), so nothing is lowered.
3. Build and test verification: `dotnet build --configuration Release` with zero warnings; every flag of every new file at its target; `coverage-report.cs --check-justifications`; the local CRAP gate on every touched method.

</details>

<details>
<summary>Prompt for AI Agents — Phase 8</summary>

```text
CONTEXT: The adapters of the current wave are merged.
TASK: Hand the READMEs, the feature page and INVENTORY rows to docs-writer, the changelog fragment and the PublicAPI and manifest lines to mechanical-fixer, and run the coverage and CRAP checks.
KEY RULES: documentation never types coverage figures (covref markers); names the adapters that are egress only and the transports with no adapter; no private application names; never edit CHANGELOG.md.
REFERENCE FILES: .claude/skills/encina-docs/SKILL.md, changelog.d/README.md, docs/features.
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard / Spec | Relevance | Notes |
|-----------------|-----------|-------|
| `AGENTS.md` sections 1, 3, 5, 6, 7, 9 | Pay-for-what-you-use, errors never swallowed, transport category rule, 12 functions, EventIds, coverage | All phases |
| SPEC-000 REQ-030 and DEC-009 | The mesh and the six new transports are in 1.0 | Scope |
| ADR-062, ADR-054 D2 and D4 | Error categories (R3, R4, R5); trace links and tenant tags | Phases 1 and 4 |
| Enterprise Integration Patterns (message translator, channel adapter) | The adapter is a channel adapter, the gateway the translator | Design Choices 2 and 3 |
| Dapr pub/sub building block | Literal topics, at-least-once redelivery, dead-letter topics | Design Choices 4 and 5 |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `IMeshTransportAdapter`, `MeshEvent`, `MeshTransportAdapter.Create` (planned, #310) | `src/Encina.EventMesh/` (not on `origin/main`) | The port every adapter implements; the delegate adapter proves the contract base |
| `IDaprMessagePublisher`, `DaprPubSubHealthCheck` (planned, #242) | `src/Encina.Dapr.PubSub/` (not on `origin/main`) | The Dapr adapter's publish, subscribe and health |
| `IRedisPubSubMessagePublisher`, `IMQTTMessagePublisher`, `IInMemoryMessageBus` | `src/Encina.Redis.PubSub/`, `src/Encina.MQTT/`, `src/Encina.InMemory/` | Ingress-capable adapters of Phase 6 |
| `IRabbitMQMessagePublisher`, `IKafkaMessagePublisher`, `INATSMessagePublisher`, `IAzureServiceBusMessagePublisher`, `IAmazonSQSMessagePublisher` | `src/Encina.<Transport>/I<Name>MessagePublisher.cs` | Egress-only adapters of Phase 7 |
| `RedisCollection` | `tests/Encina.IntegrationTests` (shared Redis fixture used by `RedisPubSubMessagePublisherIntegrationTests`) | The pair test of every ingress adapter |
| `MultiTenancyMarker` | `src/Encina/Abstractions/MultiTenancyMarker.cs` | Tenancy signal for #4364; not read by the adapters |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.EventMesh.<Transport>` (all adapters) | none | The adapters log nothing: a failure is a `Left` logged by the mesh's forward and ingress messages (`EventMesh` 40630-40649 of the #310 plan, ids 40639-40643) and by the transport's own messages. The issue's matrix proposes a range per adapter; this plan needs none, so no id is claimed and nothing is added to `EventIdRanges.cs` or the registry |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Shared production code | 4 | `MeshWireEnvelope`, `MeshEventMatcher`, `MeshAdapterErrors`, error-code constants edit |
| Dapr package production code | 6 | csproj, options, validator, adapter, DI, 2 PublicAPI files |
| Tests (shared and Dapr) | 14 | envelope, matcher, property, contract base and delegate subclass, options, DI, adapter, registration, guard x2, contract and integration subclass |
| Shared edits | 8 | `Encina.slnx`, manifests, 4 test `.csproj` files, `PublicAPI.Unshipped.txt` of the mesh |
| **Pull request 1** | **10** | envelope, matcher, errors, constants edit, PublicAPI edit, 3 tests (envelope, matcher, property), guard edit, manifest edit (11 if the `PropertyTests.csproj` reference to `Encina.EventMesh` is absent); about 450 lines |
| **Pull request 2** | **3** | contract base, delegate subclass, `ContractTests.csproj` edit if absent; about 200 lines |
| **Pull request 3** | **13** | csproj, 2 PublicAPI files, options, validator, DI, `Encina.slnx`, `UnitTests.csproj`, `GuardTests.csproj`, manifest, options test, DI test, guard test; about 450 lines |
| **Pull request 4** | **7** | adapter, DI edit, PublicAPI edit, adapter unit test, registration test (the DI test that resolves the adapter and the mesh with `ValidateOnBuild` and `ValidateScopes`, an edit of the Phase 3 DI test file), guard edit, manifest edit; about 600 lines |
| **Pull request 5** | **9** | contract subclass, integration test, `ContractTests.csproj` and `IntegrationTests.csproj` edits, manifest edit, README, changelog fragment, load and benchmark justification files (`.md`, one pair for the whole family); about 450 lines |
| **Each further ingress adapter** | **13 and 13** | two pull requests, (a) skeleton and (b) adapter and tests with README and fragment, as listed in Phase 6 |
| **Each egress-only adapter** | **15** | one pull request, as listed in Phase 7 |
| **Documentation pull request** | **4** | feature page, INVENTORY row, ROADMAP row, changelog fragment of the egress-only adapters |

Implementers and callers: `IMeshTransportAdapter` is new (#310), so there are no existing implementers other than the delegate adapter; the shared edits are additive. Under D6 option A the port gains `CheckHealthAsync` in a #310 plan delta (owner: whoever implements #310 pull request 5, via the orchestrator's correction issue) before any adapter exists, so no build breaks; under option B the port is unchanged. Each pull request builds alone in order after its prerequisites.

---

## Combined AI Agent Prompts

<details>
<summary>Combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina is a pre-1.0 .NET 10 / C# 14 library; no backward compatibility, zero warnings, ROP (Either<EncinaError, T>). Encina.EventMesh (#310) routes events across nodes and transports through IMeshTransportAdapter; each transport gets a small package Encina.EventMesh.<Transport> that adapts its publisher and, where it has one, its subscribe member.

IMPLEMENTATION OVERVIEW: PR1 shared wire envelope and pattern matcher façade in Encina.EventMesh; PR2 adapter contract base; PR3 Encina.EventMesh.Dapr skeleton; PR4 the Dapr adapter; PR5 Dapr contract and integration tests; then one adapter per transport (ingress-capable first, egress-only after); a last documentation pull request. Dilemmas D1 to D7 are implemented as the maintainer answers, the recommended options until then.

KEY PATTERNS: a Left is never success; the event id is the message id; singletons never hold scoped services; cancellation is an exception, never a Left; constant error messages, ids and payloads never logged; named ADR-062 category on every code; TryAdd registrations with a DI test (ValidateOnBuild, ValidateScopes); at most 15 files per pull request; targets never go down; CRAP <= 10.

REFERENCE FILES: docs/plans/event-mesh-implementation-plan-310.md, docs/plans/dapr-pubsub-implementation-plan-242.md, src/Encina.Redis.PubSub, src/Encina.MQTT, src/Encina.AmazonSQS, tests/Encina.ContractTests.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Adapters carry events, not data. |
| 2 | OpenTelemetry | ✅ | The mesh spans cover the hop and `traceparent` travels in the wire envelope; adapters add no source of their own (they emit nothing the mesh and the transport do not already trace). |
| 3 | Structured Logging | ❌ | No log message of their own (Event ID Allocation): a failure is a `Left` logged by the mesh and by the transport. |
| 4 | Health Checks | ✅ | The adapter's health is the transport's own registered check (for Dapr `encina-dapr-pubsub` of #242), reached through the registration (D6 option B) or a port member (option A); no new check. |
| 5 | Validation | ❌ | Option validation at startup only; payload validation belongs to the consuming handler. |
| 6 | Resilience | ⏭️ | Decorators of the egress adapters are part of #4364 (mesh deferred integrations) and #4363 (new transports); the transports' own retry applies meanwhile. |
| 7 | Distributed Locks | ❌ | No shared state. |
| 8 | Transactions | ❌ | Event routing; atomicity with business data is the outbox's (ADR-028). |
| 9 | Idempotency | ✅ | The event id is the message id of the target transport (Design Choice 8). |
| 10 | Multi-Tenancy | ⏭️ | #4364 (tenant and module scoping of the mesh) and #4363; adapters pass `MeshEventMetadata.Headers` through unchanged. |
| 11 | Module Isolation | ⏭️ | #4364. |
| 12 | Audit Trail | ⏭️ | #4364 lists the audit of cross-boundary flows. |

---

## Prerequisites & Dependencies

- **Blocking**: #310 pull requests 1 to 5 (the port) for Phase 1; #242 pull requests 2 and 3 and #387 pull requests 1 and 2 for the Dapr adapter; #240 pull request 5 for Phase 5; each transport's own plan for its adapter in Phase 6.
- **Related, not blocking**: #1609 (publish-only transports gain subscribe), #4364 and #4363 (tenant, module, audit and resilience), #4543 (tenant and module headers of the five new transports, a sibling adoption plan), #742 and #725 (resilience and telemetry of transports), #260 (CloudEvents, open).
- **Sibling plans**: #4592 (Kinesis fan-out, same family), #4597 and #4598 (Dapr follow-ups) share `Encina.Dapr`; none edits `Encina.EventMesh`.

---

## Next Steps

1. Ask the maintainer D1 to D7 when work on #4593 starts; record the answers in `## Maintainer Decisions`.
2. Pull requests 1 and 2: the shared envelope, matcher and contract base, after #310 pull request 5.
3. Pull requests 3 to 5: the Dapr adapter, after #242 pull requests 2 and 3.
4. Phases 6 and 7: one adapter at a time, in the order the maintainer picks.

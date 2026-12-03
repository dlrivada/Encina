# Implementation Plan: `IMessageRpcClient` — request/response (RPC) over message brokers

> **Issue**: [#127](https://github.com/dlrivada/Encina/issues/127)
> **Type**: Feature
> **Verified against**: origin/main `dbb991983` (2026-12-03)
> **Complexity**: Very high (7 phases, 16 pull requests)
> **Estimated Scope**: ~3,000 lines of production code + ~3,800 lines of tests

---

## Summary

The issue asks for synchronous-style request/response over message brokers: a transport-agnostic `IMessageRpcClient` with a timeout, correlation and reply routing, cleanup of pending requests and a circuit breaker. State of `origin/main` (read and grepped):

| Item | Today |
|------|-------|
| `INATSMessagePublisher.RequestAsync` | Implemented over core NATS request/reply (`src/Encina.NATS/NATSMessagePublisher.cs`); default timeout 30 s; no headers, no tenant, no correlation; a caller-cancelled token ends in `NATS_REQUEST_FAILED` (`Internal`) |
| `IRabbitMQMessagePublisher.RequestAsync` | Returns `Left` with `RABBITMQ_RPC_NOT_IMPLEMENTED` (`RabbitMQMessagePublisher.cs`); the package description promises request/reply (#3391) |
| Consumption on the responder side | RabbitMQ, Kafka, NATS, Azure Service Bus and Amazon SQS are publish-only (#1609); MQTT, Redis.PubSub and InMemory subscribe with handlers that return no result |
| `IMessageRpcClient`, `RpcOptions`, `RpcMessage`, `RpcResponse<T>` | Do not exist |
| Correlation | `IRequestContext.CorrelationId` is a `string` shared by a whole flow (`src/Encina/Abstractions/IRequestContext.cs`), so it cannot key one pending call |
| `Encina.Redis.PubSub`, `Encina.InMemory` | Do not reference `Encina.Messaging` (their `.csproj` files) |

**Delivered**: in `Encina.Messaging` the client contract, the options, the error codes, the wire envelopes, the transport adapter contract (`IRpcTransport`), the pending-call registry, the responder host and its health check, diagnostics; one adapter per broker transport; a circuit-breaker decorator in `Encina.Resilience`; documentation and an ADR.

**Family ownership** (shared with #248): this plan owns the call id, the correlation and reply-address headers, the request and reply envelopes, `IRpcTransport`, the pending-call registry and the destination map. The #248 plan (`#248`) builds on them and plans only the reply store, the long-running wait and the push notification. #130 and #249 (competing consumers) are out of scope.

**Provider category**: Transports (AGENTS.md section 5). Eight broker transports get an adapter; gRPC and GraphQL are not brokers (Design Choice 4); the six planned transports (#237 to #242) adopt `IRpcTransport` in their own pull requests.

**Scope check (SPEC-000 DEC-009)**: every adapter is tested with a local container or emulator.

**Error contract (ADR-062)**: every code is created with `EncinaErrors.Create(code, category, message)` with a constant message that carries no body, header or credential. No code uses `FailedPrecondition` (ADR-062 R2, before #3420).

| Code | `ErrorCategory` | Rule | Meaning |
|------|-----------------|------|---------|
| `encina.rpc.timeout` | `Timeout` | R7 (`timeout`) | No reply before the deadline |
| `encina.rpc.destination_not_configured` | `Internal` | R1 | No destination for the request type |
| `encina.rpc.request_not_registered` | `Internal` | R1, R4 | Responder or caller does not know the contract name |
| `encina.rpc.invalid_payload` | `Validation` | R3 | The responder cannot read the body |
| `encina.rpc.reply_address_rejected` | `Validation` | R3 | The reply address does not match the transport's reply naming |
| `encina.rpc.serialization_failed` | `Internal` | R4 | Serializing or reading a body failed |
| `encina.rpc.send_failed` | `Internal` | R4 (provider failure) | The broker did not accept the request or the reply |
| `encina.rpc.tenant_required` | `InvalidRequest` | R3 | Tenancy is on and no tenant is available |
| `encina.rpc.too_many_pending` | `Unavailable` | R7 analog; the bulkhead rejection row is owned by #3424 | The pending limit is reached |
| `encina.rpc.client_stopped` | `Unavailable` | R7 analog | The client was disposed while the call was pending |
| `encina.rpc.upstream_failed` | `UpstreamFailure` | R7 | The responder answered with a `Left` |

**Estimated size**: about 3,000 lines of production code and 3,800 of tests in 16 pull requests of at most 15 files and 1,500 lines.

---

## Design Choices

<details>
<summary><strong>1. Relation with #248 (Dilemma D1 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One feature with two modes: await now, or send and wait later** | One correlation contract | One large issue; the reply store delays the synchronous call |
| **B) Two issues; this one owns the correlation and reply-address contract, #248 adds the reply store on top** | The synchronous call ships first without a store; one contract | #248 depends on this plan |
| **C) Two independent designs** | No dependency | Two correlation schemes and two sets of transport adapters |

### Chosen Option: **B — two issues, this one owns the shared contract** (recommended, pending the maintainer)

### Rationale

B wins when the synchronous-style call is wanted first; A wins if both ship in the same release; C wins only if the two are expected to diverge. Under A this plan and the #248 plan merge; under C the #248 plan loses its reuse of `IRpcTransport`.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Public surface and the existing `RequestAsync` members (Dilemma D2 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A transport-agnostic `IMessageRpcClient`; remove `RequestAsync` from `IRabbitMQMessagePublisher` and `INATSMessagePublisher`** | Portable code; one request path; the RabbitMQ stub disappears | Breaking change to two publishers (allowed before 1.0) |
| **B) `IMessageRpcClient`, and keep the NATS `RequestAsync` beside it; remove only the stub** | NATS users keep a short path | Two ways to do the same thing, with different tenant and error rules |
| **C) Extend the per-transport `RequestAsync`, no new abstraction** | Smallest surface | Not portable; fails the issue's "transport-agnostic abstraction" acceptance criterion |

### Chosen Option: **A — one client, remove the per-publisher members** (recommended, pending the maintainer)

### Rationale

A is the only option that meets the acceptance criterion with no duplicate path; B wins if NATS callers need native request/reply without the envelope. The signatures are the three of the issue (`RequestAsync<TRequest, TResponse>` with `where TRequest : IRequest<TResponse>`: request and token; plus timeout; plus `RpcOptions`).

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Package placement and registration surface</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Encina.Messaging/Rpc/`; `AddEncinaMessageRpc(o => ...)` plus `AddEncina<Transport>Rpc()` per adapter** | Abstraction lives with the other messaging abstractions (AGENTS.md section 3); no database provider needed | `Encina.Redis.PubSub` and `Encina.InMemory` gain a reference to `Encina.Messaging` |
| **B) `Encina.Messaging/Rpc/` with `config.UseRpc` and `config.RpcOptions` on `MessagingConfiguration` (the issue's `config.Rpc.*`)** | Same shape as `UseOutbox` | `MessagingConfiguration` is applied by the database provider packages; RPC needs none of them |
| **C) New package `Encina.Messaging.Rpc`** | Smaller `Encina.Messaging` | A new package, manifest and README; adapters reference two packages |

### Chosen Option: **A — folder in `Encina.Messaging`, own registration** (recommended, pending the maintainer)

### Rationale

A wins while RPC stays independent of the stores; B wins if the maintainer wants every messaging pattern configured in one object; C wins if RPC is expected to outgrow the package. Registration is opt-in in all three and registers every option type and dependency it resolves (AGENTS.md section 3).

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Which transports get an adapter</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) RabbitMQ, NATS, Kafka, Azure Service Bus, Amazon SQS, Redis.PubSub, MQTT, InMemory; gRPC and GraphQL excluded** | Every broker covered; the two bridges already answer a request | The category has two documented exclusions |
| **B) Also adapters for gRPC and GraphQL** | Every category member implements `IRpcTransport` | They are in-process bridges with no broker, reply channel or consumer; an adapter would wrap a direct call |
| **C) NATS, RabbitMQ and InMemory only; the rest later** | Much smaller | Leaves five brokers inconsistent (AGENTS.md section 5) |

### Chosen Option: **A — eight broker adapters** (recommended, pending the maintainer)

### Rationale

A wins because gRPC (`IGrpcEncinaService`) and GraphQL (`IGraphQLEncinaBridge`) dispatch a request directly and have nothing to correlate; B wins if a uniform keyed registration across all ten matters; C only if the maintainer accepts the gap for 1.0. The six planned transports (#237 to #242) implement `IRpcTransport` in their own delivery.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Consumption on the responder side: own adapter or the consumer abstraction of #4392</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Each `IRpcTransport` owns its subscription (request side and reply side)** | NATS inbox, RabbitMQ direct reply-to and Kafka reply consumption do not fit a generic consumer; no dependency on #4392 and its prerequisites | A second consumption path beside #4392's `IMessageConsumer` |
| **B) The request side runs on `IMessageConsumer` (#4392); only replies are transport-specific** | One consumption path per transport | Waits for #4392 and its prerequisites (#742, #4380, #4382), whose consumer contract is itself a pending Dilemma; the headers of `ConsumedMessageContext` must carry the reply address and NATS reply subjects do not travel as headers |

### Chosen Option: **A — the adapter owns its subscription** (recommended, pending the maintainer)

### Rationale

A wins if RPC is wanted before the consumer abstraction lands; B wins if #4392 lands first and one consumption path matters more than order. Either way this plan does not close #1609: it adds no general subscription or dead-letter support.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Reply channel (Dilemma D3 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The native mechanism where one exists (NATS inbox, RabbitMQ direct reply-to, MQTT 5 response topic), a per-instance destination where cheap (SQS, Redis, Service Bus session), a shared reply topic for Kafka with a consumer group per instance** | Least filtering; fewest broker objects where they are expensive | Per-transport behavior to document |
| **B) A shared reply destination with correlation filtering on every transport** | One model | Every instance reads replies that are not its own; wasted work and replies visible to every instance |

### Chosen Option: **A — native, then per instance, Kafka shared** (recommended, pending the maintainer)

### Rationale

A wins where reply volume or confidentiality matters; B wins for operators who must pre-create every broker object. The transport table is below Phase 3.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. Key of a call (Dilemma D6 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A `Guid` per call** | Typed | Differs from every other id of the request context |
| **B) A `string` per call (a new `Guid` in `N` form); `IRequestContext.CorrelationId` travels separately** | Matches the string ids of the context and of broker headers; unique per call | A string needs validation on the wire |
| **C) Reuse `IRequestContext.CorrelationId` as the key** | One id | Two concurrent calls of one flow collide, so replies cross |

### Chosen Option: **B — a string call id** (recommended, pending the maintainer)

### Rationale

B wins by matching the context's types; A wins if the maintainer wants the issue's `Guid`. The responder's context gets the caller's correlation id and the call id as `CausationId`. The wire value is validated (32 hex characters) before it is used or logged.

**Class:** Dilemma

</details>

<details>
<summary><strong>8. How a request finds its destination</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) An explicit map `Send<TRequest>(destination)` in options; `RpcOptions.TargetService` overrides per call** | A typo fails with `destination_not_configured`; no accidental publication | One line per request type |
| **B) A convention from the type name (prefix plus type name, as the NATS publisher does)** | No configuration | A renamed type silently changes the destination; any request type can be sent |

### Chosen Option: **A — explicit map** (recommended, pending the maintainer)

### Rationale

A wins when a mis-routed request must fail loudly; B wins for prototypes with many request types. The destination is a queue, subject or topic per the transport.

**Class:** Dilemma

</details>

<details>
<summary><strong>9. Which request types a responder runs</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Explicit registration `Serve<TRequest, TResponse>(name, destination)` in this feature; the wire carries the name** | Allow-list; no type resolved from the wire | One line per served type; not shared with the registry of #4596 |
| **B) Resolve the .NET type from a name on the wire (the `Encina.gRPC` type resolver precedent)** | No registration | A peer on the broker can make the responder run any request |
| **C) Use the name registry of #1221 (stable message type names) or of #4596** | One naming system | Both are plans only; this feature waits for them |

### Chosen Option: **A — own explicit registration** (recommended, pending the maintainer)

### Rationale

A wins while neither registry exists; C wins if #1221 lands first and one naming system matters. A duplicate or invalid name throws at registration; a name not registered answers `request_not_registered`.

**Class:** Dilemma

</details>

<details>
<summary><strong>10. Timeout, deadline and a late reply</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Default 30 s; the client returns `encina.rpc.timeout`, forgets the call and discards a later reply; the request carries an absolute deadline and the responder drops a request already past it** | No work for a caller that gave up; matches the NATS publisher default | Clock skew between hosts can drop a request early |
| **B) Same client behavior, the responder always runs the request** | No clock dependency | The responder does work nobody reads |
| **C) No default timeout** | Caller decides | A call can wait forever and leak a pending entry |

### Chosen Option: **A — 30 s default, deadline on the wire** (recommended, pending the maintainer)

### Rationale

A wins for synchronous calls; B wins if hosts cannot keep clocks aligned. Both the per-call `timeout` argument and `RpcOptions.Timeout` must be greater than zero (`ArgumentOutOfRangeException`). Time comes from `TimeProvider` (AGENTS.md section 3); the wait is `Task.WaitAsync(timeout, timeProvider, token)`. The deadline relates to the one of #4382; when that lands, the earlier of the two applies.

**Class:** Dilemma

</details>

<details>
<summary><strong>11. Cancellation and client shutdown</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A cancelled caller token propagates `OperationCanceledException` and removes the pending entry; no cancel message is sent; disposing the client fails pending calls with `encina.rpc.client_stopped`** | Same as ADR-052; simple | The responder keeps working until the deadline |
| **B) Return a `Left` with `ErrorCategory.Cancelled` (ADR-062 R5)** | One failure channel | Differs from the lock contract of ADR-052 |
| **C) A plus a cancel message to the responder** | Stops remote work | A second message type and race handling on eight transports |

### Chosen Option: **A — propagate, no cancel message** (recommended, pending the maintainer)

### Rationale

A wins because the deadline already bounds remote work; B wins if every outcome must be a value; C wins for expensive handlers. The pending entry is removed on every exit path (reply, timeout, cancellation, send failure, dispose); that removal is the issue's cleanup criterion.

**Class:** Dilemma

</details>

<details>
<summary><strong>12. Retries (Dilemma D4 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `RpcOptions.MaxRetries` (default 0)** | Per-call control | A second retry layer beside the resilience pipeline (ADR-055 R4) |
| **B) No retry option; retry comes from the `Encina.Resilience` pipeline of the request type** | One owner of immediate retry | Needs that package; `RpcOptions` drops `MaxRetries` |

### Chosen Option: **B — no option here** (recommended, pending the maintainer)

### Rationale

B wins under the single-owner rule; A wins if a caller without `Encina.Resilience` needs retries. A retry of a non-idempotent command needs the Inbox (Design Choice 16).

**Class:** Dilemma

</details>

<details>
<summary><strong>13. Where the circuit breaker comes from</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A decorator `ResilientMessageRpcClient` in `Encina.Resilience` over the provider executor of #742** | One breaker per provider key | Waits for #4380 and #742 |
| **B) A breaker written inside the RPC client** | Ships with the client | A second engine, against ADR-055 R1 |

### Chosen Option: **A — decorator from `Encina.Resilience`**

### Rationale

ADR-055 R1 puts resilience in one package and R7 wraps operations with decorators.

**Class:** Settled
**Settled by:** ADR-055 R1 and R7; the issue's Alternatives Considered item 7

</details>

<details>
<summary><strong>14. What the breaker counts</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `timeout` and `send_failed` only; a responder `Left` is not a transport fault** | A validation failure never opens the breaker | A responder that fails every call stays closed |
| **B) Also `upstream_failed` whose remote category is `Internal` or `Unavailable`** | Sheds load from a broken responder | One bad request type can open the breaker for the whole provider |

### Chosen Option: **A — transport outcomes only** (recommended, pending the maintainer)

### Rationale

A wins when many request types share one provider key; B wins when one responder is the whole traffic. Cancellation is never counted (ADR-062 R5).

**Class:** Dilemma

</details>

<details>
<summary><strong>15. How a remote failure reaches the caller (Dilemma D5 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `RpcOptions.PropagateExceptions` (default `true`): `upstream_failed` with the remote code and category in metadata; `false`: `upstream_failed` with neither; the remote message and exception never travel** | Keeps the diagnosis; no message in a broker, which stores messages | The caller reads the code from metadata |
| **B) No option; always carry the remote code and category** | One behavior | A caller cannot hide internal codes |
| **C) Carry code, category and message** | Most detail | Puts `EncinaError.Message` in broker storage (AGENTS.md section 3) |

### Chosen Option: **A — option, code and category only** (recommended, pending the maintainer)

### Rationale

A wins on safety with diagnosis; B wins for simplicity; C only if the maintainer accepts messages on brokers. A remote code is validated (`[a-z0-9._-]`, at most 128) before it enters metadata. The remote category never becomes the caller's category (the ADR-062 R7 rule that the upstream status is not passed through), as the plan of #4596 recommends.

**Class:** Dilemma

</details>

<details>
<summary><strong>16. Duplicate requests and duplicate replies</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The responder sets `IdempotencyKey` to the call id, so an `IIdempotentRequest` behind the Inbox runs once; the client accepts the first reply and discards the rest** | Reuses the Inbox | A request that is not `IIdempotentRequest` can run twice on redelivery |
| **B) A call-id store of its own in the responder** | Covers every request type | A second deduplication store |
| **C) No deduplication** | Nothing to add | A redelivery repeats side effects |

### Chosen Option: **A — call id as idempotency key** (recommended, pending the maintainer)

### Rationale

A wins when handlers with side effects use the Inbox already; B wins if every served request must be exactly once. The guide states which requests run at least once. A duplicate that arrives while the first is in progress gets the Inbox's `idempotency.in_progress` `Conflict`, which travels back as `upstream_failed`.

**Class:** Dilemma

</details>

<details>
<summary><strong>17. Acknowledgement and failure on the responder</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Acknowledge only after the reply is published; a handler `Left` is a reply (acknowledged); a failed reply publish leaves the request unacknowledged for the broker's redelivery and dead letter; an unreadable or unregistered request is answered with its error and acknowledged** | A reply failure is never reported as success (AGENTS.md section 3) | Redelivery runs the handler again (Design Choice 16) |
| **B) Acknowledge on receipt** | No redelivery | A crash or a failed reply loses the call |

### Chosen Option: **A — acknowledge after the reply** (recommended, pending the maintainer)

### Rationale

A wins when losing a reply matters; B wins when running twice is worse than losing. Core NATS, Redis.PubSub and MQTT QoS 0 have no redelivery: there the failure is logged and counted and the caller times out. The request's deadline stops endless redelivery.

**Class:** Dilemma

</details>

<details>
<summary><strong>18. Tenant and identity from a broker message</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The client sends the tenant header; the responder uses it only when `TrustTenantHeader` is on (default off); with multi-tenancy on and no trusted tenant the call is denied with `tenant_required`; no user identity travels, so the responder context is anonymous** | Fail closed; the broker boundary is an explicit choice | Multi-tenant users must switch it on; authorization behaviors deny anonymous calls |
| **B) Trust the tenant header always** | Works by default | Any publisher with broker access chooses the tenant |
| **C) Also carry a signed identity** | Authorization works | Key management and a signing format; a separate design |

### Chosen Option: **A — opt-in tenant trust, no identity** (recommended, pending the maintainer)

### Rationale

A wins while the broker is the trust boundary decided by the operator; B wins on a private broker per tenant group; C is a different feature. The opt-in is logged once at startup. The tenant value is validated with `TenantId` rules and the reserved `default` segment is rejected as an input value.

**Class:** Dilemma

</details>

<details>
<summary><strong>19. Which reply addresses a responder accepts</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Each adapter validates the reply address against its own reply naming pattern (`ReplyPrefix`, or the broker's native form)** | A forged request cannot make the responder publish to an arbitrary destination | Clients and responders must share the prefix |
| **B) Publish to whatever the request names** | Any client library can call | A publisher chooses where the responder writes |

### Chosen Option: **A — validate against the pattern** (recommended, pending the maintainer)

### Rationale

A wins on a shared broker; B wins for interoperation with non-Encina callers. A rejected address is logged with its code, never answered.

**Class:** Dilemma

</details>

<details>
<summary><strong>20. Bounds on pending calls and on concurrent served requests</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `MaxPendingCalls` (default 1000) rejects with `too_many_pending`; `MaxConcurrentRequests` (default 16) on the responder** | Memory and handler load are bounded | A burst above the bound fails |
| **B) No bounds** | Never refuses | A slow responder grows the pending table without limit |

### Chosen Option: **A — bounded** (recommended, pending the maintainer)

### Rationale

A wins in production; B wins only in tests. These bounds belong to RPC; the producer admission of #131 is separate and not required.

**Class:** Dilemma

</details>

<details>
<summary><strong>21. Competing responders where the broker has none: Redis pub/sub</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A responder claims the call with `SET NX` and an expiry equal to the deadline before handling** | One responder runs each call | One extra round trip; an extra Redis key per call |
| **B) Every subscriber runs the request; first reply wins** | No claim | Commands run once per instance |
| **C) Allow one responder instance only and fail the second at startup** | Simple | No scale-out; startup detection is unreliable |

### Chosen Option: **A — claim by `SET NX`** (recommended, pending the maintainer)

### Rationale

A wins when commands have side effects; B only for pure queries. The claim key is `encina:rpc:claim:{tenant or default}:{destination}:{callId}` with each segment percent-encoded, so no two tenant and key pairs map to one key.

**Class:** Dilemma

</details>

<details>
<summary><strong>22. Orphaned reply destinations on Amazon SQS</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The client deletes its temporary queue on dispose; queues left by a crashed process are the operator's, documented with the name prefix** | The library never deletes a queue it did not create in this process | Orphans accumulate |
| **B) A startup sweep deletes prefixed queues whose heartbeat tag is stale (the issue's `CleanupOrphanedResponses`)** | Self-cleaning | Deletes broker objects; needs list and delete rights; a clock or tag mistake removes a live queue |

### Chosen Option: **A — delete own queue only** (recommended, pending the maintainer)

### Rationale

A wins for least privilege; B wins where instances are recreated often (containers) and nobody cleans queues. The pending-call cleanup criterion is met by Design Choice 11 either way. Under B, `CleanupOrphanedResponses` (default `true`) is added to the SQS options in the SQS pull request.

**Class:** Dilemma

</details>

<details>
<summary><strong>23. Wire envelope and the issue's `RpcMessage` and `RpcResponse<T>`</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A public `RpcMessage` (call id, reply address, requested-at, timeout) and public serializable envelopes for adapters; no `RpcResponse<T>`** | Serializable; `Either` never crosses the wire | Drops one type of the issue |
| **B) Also a public `RpcResponse<T>` with `Either<EncinaError, T>` and a custom converter** | The issue's types | An `Either` serializer to maintain; `EncinaError` carries exceptions |

### Chosen Option: **A — envelopes, no `RpcResponse<T>`** (recommended, pending the maintainer)

### Rationale

A wins because the client returns `Either` already; B wins if callers need `ProcessingTime` per reply, which the duration histogram of Phase 4 records instead.

**Class:** Dilemma

</details>

<details>
<summary><strong>24. Result type, time source and opt-in</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Either<EncinaError, T>`, `TimeProvider`, nothing registered unless asked** | Project rules | None |
| **B) Exceptions, `DateTime.UtcNow`, on by default** | None | Forbidden |

### Chosen Option: **A — the project rules**

### Rationale

AGENTS.md requires all three.

**Class:** Settled
**Settled by:** AGENTS.md sections 1 and 3; ADR-001, ADR-006

</details>

<details>
<summary><strong>25. Serialization of bodies</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `System.Text.Json`** | What every transport publisher does today | No binary format |
| **B) A pluggable serializer** | Flexible | New abstraction without a need |

### Chosen Option: **A — `System.Text.Json`**

### Rationale

Follows the publishers (`JsonSerializer.SerializeToUtf8Bytes` in `NATSMessagePublisher` and `RabbitMQMessagePublisher`).

**Class:** Trivial
**Settled by:** `src/Encina.NATS/NATSMessagePublisher.cs` and `src/Encina.RabbitMQ/RabbitMQMessagePublisher.cs` (the existing convention)

</details>

---

## Implementation Phases

### Phase 1: Core Models and Contracts (pull request 1)

> **Goal**: The public contract compiles and is tested; no behavior yet.

<details>
<summary>Tasks</summary>

1. `src/Encina.Messaging/Rpc/IMessageRpcClient.cs`: the three `RequestAsync<TRequest, TResponse>` overloads returning `Task<Either<EncinaError, TResponse>>`.
2. `Rpc/RpcOptions.cs`: record with `Timeout` (nullable, default null = client default), `TargetService`, `PropagateExceptions` (default `true`); `Rpc/RpcMessage.cs`: `CallId`, `ReplyTo`, `RequestedAtUtc`, `Timeout`.
3. `Rpc/RpcErrors.cs`: the codes of the Summary table, each with its category.
4. `Rpc/IRpcTransport.cs`: `string Name`; `ValueTask<Either<EncinaError, IRpcReplyChannel>> OpenReplyChannelAsync(Func<RpcReplyEnvelope, ValueTask> onReply, CancellationToken)`; `ValueTask<Either<EncinaError, Unit>> SendRequestAsync(RpcRequestEnvelope request, CancellationToken)`; `ValueTask<Either<EncinaError, IAsyncDisposable>> ListenAsync(string destination, Func<RpcRequestEnvelope, CancellationToken, ValueTask<RpcReplyEnvelope?>> handler, CancellationToken)` (the adapter publishes the reply, then acknowledges; `null` means acknowledge without reply). `IRpcReplyChannel : IAsyncDisposable { string Address; }`.
5. `Rpc/RpcEnvelopes.cs`: `RpcRequestEnvelope` (call id, contract name, destination, reply address, correlation id, tenant id, deadline UTC, body) and `RpcReplyEnvelope` (call id, body, error code, remote category name).
6. `PublicAPI.Unshipped.txt` and the `Encina.Messaging.json` manifest (through `mechanical-fixer`); tests `tests/Encina.UnitTests/Messaging/Rpc/RpcErrorsTests.cs` and `tests/Encina.GuardTests/Messaging/Rpc/RpcContractsGuardTests.cs`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT:
- Issue #127, plan docs/plans/rpc-over-messaging-implementation-plan-127.md. Dilemmas are pending: follow ## Maintainer Decisions if it exists.

TASK:
Add the contracts, envelopes and errors in Encina.Messaging/Rpc with unit and guard tests.

KEY RULES:
- Every EncinaErrors.Create passes the category of the Summary table; messages are constants.
- No FailedPrecondition. Envelopes carry no EncinaError.Message.
- XML docs on every public member; PublicAPI lines in the same pull request.

REFERENCE FILES:
- src/Encina.NATS/NATSMessagePublisher.cs
- docs/architecture/adr/062-error-category-contract.md
- src/Encina/Abstractions/IRequestContext.cs
```

</details>

---

### Phase 2: Client, Responder and Registration (pull requests 2 and 3)

> **Goal**: A caller and a responder work end to end over an in-process fake transport.

<details>
<summary>Tasks</summary>

1. **Pull request 2 (client)**: `Rpc/RpcPendingCalls.cs` (internal: `ConcurrentDictionary<string, TaskCompletionSource<RpcReplyEnvelope>>` with `RunContinuationsAsynchronously`; add rejects above `MaxPendingCalls`; complete is first-reply-wins; remove on every exit), `Rpc/MessageRpcClient.cs` (internal sealed, singleton; resolves `IRequestContext` from an `IRequestContextAccessor`; sends; waits with `WaitAsync(timeout, timeProvider, token)`; maps the reply), `Rpc/MessageRpcOptions.cs` (`DefaultTimeout` 30 s, `MaxPendingCalls` 1000, `MaxConcurrentRequests` 16, `ReplyPrefix` `encina.rpc.reply`, `TrustTenantHeader` false, the destination map and `Serve` list), `Rpc/MessageRpcOptionsValidator.cs`, `MessagingServiceCollectionExtensions.cs` or `Rpc/RpcServiceCollectionExtensions.cs` (`AddEncinaMessageRpc`, `TryAdd*`, `ValidateOnStart`). Tests: `RpcPendingCallsTests`, `MessageRpcClientTests` (timeout with `FakeTimeProvider`, cancellation, late reply, limit, destination missing), `MessageRpcGuardTests`, `AddEncinaMessageRpcTests` (DI with `ValidateOnBuild` and `ValidateScopes`), `RpcCorrelationProperties.cs` in `Encina.PropertyTests` (every reply completes only its own call).
2. **Pull request 3 (responder)**: `Rpc/RpcRequestRegistry.cs` (name to a compiled dispatch delegate), `Rpc/RpcServer.cs` (hosted service; one listener per served destination; builds the context with `RequestContext.CreateAnonymousAt` (correlation id, tenant when trusted, call id as idempotency key), dispatches through `IEncina.Send`, drops requests past the deadline, validates the reply address through the transport), `Rpc/RpcServerHealthCheck.cs` (unhealthy while a listener is down), registration edits. Tests: `RpcServerTests` (fail-closed tenant, unregistered name, `Left`, send failure leaves the request unacknowledged, shutdown), `RpcServerGuardTests`, `RpcServerHealthCheckTests`.
3. A listener fault restarts the subscription with a `TimeProvider`-based delay inside a loop that catches per iteration and logs by exception type (AGENTS.md section 3: background errors are never swallowed).

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT:
- Issue #127, pull requests 2 and 3; pull request 1 is merged.

TASK:
Implement the pending-call registry, client, responder host, health check, options and registration.

KEY RULES:
- Fail closed: tenancy on and no trusted tenant => tenant_required, before IEncina.Send.
- Never swallow: a failed reply publish leaves the request unacknowledged and is logged by code.
- Remove the pending entry on reply, timeout, cancellation, send failure and dispose.
- Singletons take IServiceScopeFactory for scoped services; never inject a scoped service into a singleton.
- No DateTime.UtcNow; TimeProvider injected; OperationCanceledException propagates.

REFERENCE FILES:
- src/Encina/Core/RequestContext.cs
- src/Encina.Messaging/Inbox/InboxPipelineBehavior.cs
- src/Encina.Messaging/MessagingServiceCollectionExtensions.cs
```

</details>

---

### Phase 3: Transport Implementations (pull requests 5 to 12)

> **Goal**: The eight broker adapters implement `IRpcTransport` and pass the shared behavior suite.

<details>
<summary>Tasks</summary>

Each pull request adds `<Transport>RpcTransport.cs` (public sealed), `AddEncina<Transport>Rpc()` in the transport's `ServiceCollectionExtensions.cs`, PublicAPI and manifest lines, a unit test, a guard test, a contract test file, an integration test against a real broker or emulator (the existing `MessageBrokers/<Transport>` folders) and the README section. Pull request 5 (InMemory) also adds the abstract contract suite `tests/Encina.TestInfrastructure/Messaging/RpcTransportContract.cs` (shared by the contract and integration projects), its InMemory run in `tests/Encina.ContractTests/Messaging/`, and the `Encina.Messaging` reference in `Encina.InMemory.csproj`.

RPC transport matrix (drafted locally, reviewed):

| Transport (PR) | Request path | Reply path | Competing responders | Notes |
|----------------|--------------|------------|----------------------|-------|
| InMemory (5) | In-process channel | In-process channel | One handler per destination | Tests only; bodies are still serialized; no redelivery |
| RabbitMQ (6) | Default exchange, routing key = queue | `amq.rabbitmq.reply-to` on the same channel, no acknowledgement | Native on a queue | Needs its own channel (the registered `IChannel` is shared); the `RequestAsync` stub is removed in pull request 15 (Design Choice 2) |
| NATS (7) | Request subject with headers | Native inbox subject | Queue group, `ReplyAsync` | Core NATS has no redelivery; `RequestAsync` is removed in pull request 16 (Design Choice 2) |
| Kafka (8) | Request topic keyed by call id | One shared reply topic, a consumer group per client instance; other replies discarded | Consumer group on the request topic | Offsets committed after the reply is produced; topics provisioned by the operator |
| AzureServiceBus (9) | Request queue | Session-enabled reply queue provisioned by the operator, one session per instance | Native | The integration test checks session support in the emulator at work start; if it is missing, stop and report |
| AmazonSQS (10) | Request queue | One temporary reply queue per instance, deleted on dispose | Native | Orphans: Design Choice 22; tested with LocalStack |
| Redis.PubSub (11) | Request channel | Reply channel per instance | `SET NX` claim (Design Choice 21) | Adds the `Encina.Messaging` reference |
| MQTT (12) | Request topic | MQTT 5 response topic and correlation data | Shared subscription (`$share/...`) | Startup fails on a broker that only speaks MQTT 3.1.1 |

gRPC and GraphQL: no adapter (Design Choice 4). Planned transports implement `IRpcTransport` when they are built.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT:
- Issue #127, one transport per pull request (5 to 12); pull requests 1 to 4 are merged.

TASK:
Implement <Transport>RpcTransport and its registration, with unit, guard, contract and integration tests and a README section.

KEY RULES:
- Acknowledge only after the reply is published; never report a failed publish as success.
- Validate the reply address against the transport's pattern before publishing to it.
- Never log bodies, header values or EncinaError.Message; pass exceptions through ForLogging().
- Integration tests use Testcontainers or a local emulator; no Thread.Sleep; async broker calls with the token.

REFERENCE FILES:
- src/Encina.<Transport>/
- src/Encina.Messaging/Rpc/IRpcTransport.cs
- tests/Encina.IntegrationTests/MessageBrokers/<Transport>/
```

</details>

---

### Phase 4: Observability (pull request 4)

> **Goal**: Calls and served requests are traced, counted and logged.

<details>
<summary>Tasks</summary>

1. `Rpc/RpcDiagnostics.cs`: `ActivitySource` and `Meter` named `Encina.Messaging.Rpc` (the naming of the existing `Encina.Messaging.*` sources); counter `encina.messaging.rpc.calls`, histogram `encina.messaging.rpc.call.duration` (unit `s`), up-down counter `encina.messaging.rpc.pending`. Tags: transport name, outcome (error code), and the tenant id only when multi-tenancy is registered (ADR-054 D4). Client span `rpc send`, server span `rpc process` as its child (the single-message rule of ADR-054 D2); the trace headers travel in the envelope headers; semantic-convention keys come from the constants of #177 when present.
2. `Rpc/RpcLog.cs` (`[LoggerMessage]`), range `MessagingRpc` **13100-13149** (Core and messaging area, block 13000-13999), ids packed: 13100 listener started, 13101 request received, 13102 unregistered name, 13103 tenant missing, 13104 deadline expired, 13105 reply publish failed, 13106 request failed (code), 13107 call timed out, 13108 late or duplicate reply discarded, 13109 pending limit reached, 13110 listener fault, 13111 tenant trust enabled, 13112 invalid payload or reply address, 13113 send failed. Per #4790 (decided), the 12200-12999 tail is filled first; it has no free slot, so this plan takes the next free one. Adapters report faults to the client or server, which logs them, so no transport package needs ids.
3. `EventIdRanges.cs`, the registry row (`reserved` to `registered`), the `AssemblyRanges` map of `EncinaEventIdAllocationTests`, `Encina` PublicAPI, manifests, unit tests with a meter and activity listener.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT:
- Issue #127, pull request 4; pull requests 2 and 3 are merged.

TASK:
Add the diagnostics and log class and register the EventId range.

KEY RULES:
- Register MessagingRpc = (13100, 13149) before using an id; re-check the registry and the open plan branches for the slot.
- Instrument names lowercase and dot separated, durations in seconds (ADR-054); tenant tag only when tenancy is on.
- Log error codes and validated ids only; StartActivity may return null.

REFERENCE FILES:
- src/Encina.Messaging/Diagnostics/OutboxActivitySource.cs
- docs/architecture/adr/054-observability-conventions-and-trace-propagation.md
- docs/engineering/eventid-block-registry.md
```

</details>

---

### Phase 5: Cross-Cutting Integration (pull request 13)

> **Goal**: The circuit breaker wraps the client.

<details>
<summary>Tasks</summary>

1. In `Encina.Resilience` (after #4380 and #742): `ResilientMessageRpcClient` (decorator over `IMessageRpcClient`, runs each call through the provider executor of #742 keyed by `IRpcTransport.Name`, retry off, counting only the outcomes of Design Choice 14), `AddEncinaMessageRpcResilience()`, PublicAPI, manifest, unit, guard and DI tests.
2. Verify every row of the matrix against the code; add no feature.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT:
- Issue #127, pull request 13; Encina.Resilience (#4380) and the executor of #742 exist.

TASK:
Add the decorator and its registration with tests.

KEY RULES:
- Never retry here; never count a cancellation.
- The decorator keeps the Either result and adds no new error codes.

REFERENCE FILES:
- docs/plans/transport-consumer-resilience-implementation-plan-4392.md
- docs/architecture/adr/055-resilience-family.md
```

</details>

---

### Phase 6: Testing (carried by every pull request)

> **Goal**: Every new file reaches its targets in the pull request that adds it.

<details>
<summary>Tasks</summary>

Per-file targets (new files, no baseline; manifest rows are written in the pull request that adds the file; no existing target is lowered):

| File (PR) | Unit | Guard | Contract | Property | Integration | Justification |
|-----------|-----:|------:|---------:|---------:|------------:|---------------|
| `RpcErrors.cs`, `RpcOptions.cs`, `RpcMessage.cs`, `RpcEnvelopes.cs` (1) | 90 | 0 | 0 | 0 | 0 | Constants and records; no checked parameter, so a guard test cannot add coverage |
| `RpcPendingCalls.cs` (2) | 95 | 25 | 0 | 80 | 0 | Guard `MessageRpcGuardTests` reaches its argument checks; the property test proves routing |
| `MessageRpcClient.cs` (2; contract in 5, integration in 6) | 90 | 20 | 60 | 0 | 60 | Every outcome; guard reaches the request check; the contract target is written with the shared suite (5) and the integration target with the RabbitMQ run (6) |
| `MessageRpcOptions.cs`, validator, registration (2) | 95 | 30 | 0 | 0 | 0 | Defaults, validation and the DI test; guard `MessageRpcGuardTests` reaches null services |
| `RpcServer.cs`, `RpcRequestRegistry.cs` (3; contract in 5, integration in 6) | 90 | 25 | 60 | 0 | 60 | Every denial path; guard `RpcServerGuardTests`; contract and integration targets are written with their tests (5, 6) |
| `RpcServerHealthCheck.cs` (3) | 90 | 25 | 0 | 0 | 0 | Health states; guard `RpcServerGuardTests` |
| `RpcDiagnostics.cs`, `RpcLog.cs` (4) | 85 | 0 | 0 | 0 | 0 | Generated methods asserted with listeners |
| `InMemoryRpcTransport.cs` (5) | 90 | 25 | 80 | 0 | 0 | Guard `InMemoryRpcGuardTests`; the contract suite runs it |
| Each broker `<Transport>RpcTransport.cs` (6 to 12) | 60 | 25 | 30 | 0 | 70 | Guard `<Transport>RpcGuardTests`; contract with a substituted SDK client; broker behavior in integration |
| Each edited transport `ServiceCollectionExtensions.cs` | keep | keep | keep | keep | keep | Existing manifest targets kept or raised |
| `ResilientMessageRpcClient.cs` (13) | 90 | 25 | 0 | 0 | 0 | Guard `ResilientRpcGuardTests` |

Test types: unit, guard, contract and property as above; integration against real brokers for the eight adapters (InMemory needs no container, its coverage comes from unit and contract); **load**: `tests/Encina.LoadTests` is justified by a `.md` file in pull request 6 (bounded by `MaxPendingCalls`, broker round-trip dominates) unless the maintainer asks; **benchmark**: justified by `.md` in pull request 6. Run `crap-gate` on every changed method and `coverage-report.cs --check-justifications`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT:
- Issue #127; each pull request carries its own tests.

TASK:
Reach every target of the table in the same pull request, then measure per flag from the repository root.

KEY RULES:
- Tests execute real code; guard tests live in tests/Encina.GuardTests; CRAP <= 10 on changed methods.
- No Thread.Sleep; FakeTimeProvider for timeouts; never lower a target.

REFERENCE FILES:
- .github/coverage-manifest/Encina.Messaging.json
- docs/testing/coverage-measurement-methodology.md
```

</details>

---

### Phase 7: Documentation and Finalization (pull request 14)

> **Goal**: A developer can call and serve a request over a broker.

<details>
<summary>Tasks</summary>

1. ADR for the RPC design (ADR number assigned when the ADR pull request opens), opened first so the choices are recorded; a `docs/features/messaging-rpc.md` guide: registration, the per-transport table, at-least-once behavior, the tenant trust boundary, "do not call RPC inside an open database transaction".
2. XML `<example>` on `AddEncinaMessageRpc`, `IMessageRpcClient`; package READMEs; `docs/INVENTORY.md`; `changelog.d/127-rpc-over-messaging.added.md`; update the `Encina.RabbitMQ` description (#3391 states the current truth until RPC lands).

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT:
- Issue #127, pull request 14; code is merged.

TASK:
Write the guide, README sections, ADR and changelog fragment through docs-writer.

KEY RULES:
- No hand-typed coverage figures; English only; state which transports redeliver.

REFERENCE FILES:
- .claude/skills/encina-docs/SKILL.md
- docs/messaging/transports.md
```

</details>

---

### Proposed split into pull requests (limit 15 files and 1,500 lines each)

| PR | Content | Files | Approx. lines |
|----|---------|------:|--------------:|
| 1 | 5 source files (Client, Options, Message, Errors, Transport contract with envelopes), PublicAPI, manifest, unit and guard tests | 10 | 700 |
| 2 | PendingCalls, Client, Options, validator, registration, PublicAPI, manifest, 2 unit tests, guard, DI, property test | 12 | 1,300 |
| 3 | Registry, Server, health check, registration edit, PublicAPI, manifest, 3 unit tests (server, health, registry), guard | 10 | 1,200 |
| 4 | Diagnostics, Log, Client and Server call sites, `EventIdRanges.cs`, allocation test, registry doc, 2 PublicAPI, 2 manifests, unit test | 12 | 700 |
| 5 | InMemory csproj, adapter, registration, PublicAPI, manifest, `Encina.Messaging.json` (contract targets), contract suite, InMemory contract test, unit, guard, DI test, `Encina.ContractTests.csproj` and `Encina.GuardTests.csproj` references | 13 | 900 |
| 6 | RabbitMQ adapter, SCE, PublicAPI, manifest, unit, guard, contract and integration tests, client and server manifest integration targets (`Encina.Messaging.json`), README, `Encina.ContractTests.csproj` reference, load and benchmark `.md` | 12 | 1,200 |
| 7 | NATS adapter, SCE, PublicAPI, manifest, unit, guard, contract, integration, README, `Encina.ContractTests.csproj` reference | 10 | 1,100 |
| 15 | After 6: remove the RabbitMQ stub: interface, publisher, PublicAPI, manifest, `RabbitMQMessagePublisherTests`, `RabbitMQErrorCategoryTests`, `RabbitMQGuardTests`, csproj description | 8 | 300 |
| 16 | After 7: remove NATS `RequestAsync`: interface, publisher, PublicAPI, manifest, `NATSMessagePublisherRequestAsyncTests`, `NATSMessagePublisherRequestPathsTests`, `NATSMessagePublisherTests`, `NATSErrorCategoryTests`, `NATSGuardTests` | 9 | 600 |
| 8 to 12 | One transport each (Kafka, ASB, SQS, Redis.PubSub, MQTT): adapter, SCE, csproj where needed, PublicAPI, manifest, unit, guard, contract, integration, README, test references | 9 to 13 | 900 to 1,300 |
| 13 | Decorator, registration, PublicAPI, manifest, unit, guard, DI test | 7 | 500 |
| 14 | ADR, ADR index, guide, READMEs, inventory, changelog fragment | 6 | 450 |

Order: 1, 2, 3, 4, 5; then 6 to 12 in any order (6 first, because it carries the integration targets of the core); 15 after 6 and 16 after 7; 13 waits for #4380 and #742; 14 last (the ADR part may open first). Each pull request builds alone: 15 and 16 remove members whose only callers on `origin/main` are the publishers' own unit, guard and error-category tests (`git grep RequestAsync`; the `RequestAsync` in `tests/Encina.NBomber` is the NATS client's own; re-checked at work start). Under Design Choice 2 B pull request 16 drops; under C both drop. Shared files and merge order: `Encina.Messaging` PublicAPI and manifest are edited by 1 to 4 (in order); `EventIdRanges.cs`, the registry and the allocation test are also edited by the #248 and #131 plans (13150-13199, 13450-13499) and by other messaging plans; the one merged second rebases. Transport `ServiceCollectionExtensions.cs` and PublicAPI files are also edited by #4392 and #4543; the later pull request rebases. A pull request that measures over 15 files or 1,500 lines when briefed is split again.

---

## Research

### Relevant Standards & Specifications

| Reference | What it defines | Use here |
|-----------|-----------------|----------|
| EIP Request-Reply, Correlation Identifier, Return Address | The pattern | Call id and reply address |
| RabbitMQ Direct Reply-to; NATS Request-Reply; MQTT 5 response topic | Native mechanisms | Adapters 6, 7, 12 |
| ADR-054 (D2, D4) | Trace relation and tenant tags | Phase 4 |
| ADR-055 (R1, R4, R7) | Resilience ownership | Design Choices 12 to 14 |
| ADR-062 | Error categories | Summary table |
| SPEC-002 DEC-006 | Gates fail closed | Design Choice 18 |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `IEncina.Send` | `src/Encina/Abstractions/IEncina.cs` | The responder dispatches through it |
| `RequestContext.CreateAnonymousAt` | `src/Encina/Core/RequestContext.cs` | Responder context |
| `InboxPipelineBehavior`, `IIdempotentRequest` | `src/Encina.Messaging/Inbox/InboxPipelineBehavior.cs` | Deduplication |
| `MultiTenancyMarker` | `src/Encina/Abstractions/MultiTenancyMarker.cs` | Tenancy detection through `IServiceProviderIsService` |
| NATS request/reply, publishers | `src/Encina.NATS/NATSMessagePublisher.cs` | Precedent |
| Provider executor | #742 plan | Breaker |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` (`MessagingRpc`, new) | 13100-13149, ids 13100-13113 | Core and messaging block 13000-13999 (ADR-021); 13000-13099 is taken by the plans of #642 and #645. Per #4790 (decided), the 12200-12999 tail is filled first; it has no free slot, so this plan takes the next free one. |
| Transport packages | none | Adapters report faults to the core, which logs them |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Production (new) | 24 | Core 12, adapters 8, decorator 1, other 3 |
| Production (edited) | 14 | `ServiceCollectionExtensions`, publishers, `EventIdRanges.cs`, csproj |
| PublicAPI, manifests, project references | 30 | Per package |
| Tests | 55 | Per the table above |
| Documentation | 12 | ADR, guide, READMEs, fragment |
| **Total** | **about 145 file touches over 16 pull requests** | The split table is the authority |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT:
- Encina is a pre-1.0 .NET 10 / C# 14 library; Either<EncinaError, T>; no [Obsolete]; opt-in features.
- Issue #127: RPC over messaging. Plan: docs/plans/rpc-over-messaging-implementation-plan-127.md; follow its Maintainer Decisions.

IMPLEMENTATION OVERVIEW (16 pull requests, each builds alone):
1 contracts; 2 client; 3 responder; 4 diagnostics; 5 InMemory adapter and contract suite; 6-12 RabbitMQ, NATS, Kafka, ASB, SQS, Redis.PubSub, MQTT; 13 resilience decorator; 14 docs; 15-16 remove the old RabbitMQ and NATS RequestAsync members.

KEY PATTERNS:
- One string call id per call; correlation id travels separately.
- Fail closed on tenant, unregistered names and reply addresses.
- Acknowledge only after the reply is published; never swallow a failure.
- Messages and bodies never reach logs, tags or error metadata; cancellation propagates.

REFERENCE FILES:
- src/Encina.NATS/NATSMessagePublisher.cs
- src/Encina.Messaging/Inbox/InboxPipelineBehavior.cs
- docs/architecture/adr/062-error-category-contract.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Not applicable: replies are never cached; the Redis claim of Design Choice 21 is a coordination key, not a cache |
| 2 | OpenTelemetry | ✅ | Phase 4: source, meter, tenant tag only with tenancy (ADR-054 D4) |
| 3 | Structured Logging | ✅ | Phase 4: `MessagingRpc` 13100-13149 |
| 4 | Health Checks | ✅ | `RpcServerHealthCheck` (pull request 3); broker health stays with the transport health checks |
| 5 | Validation | ✅ | Options, wire values, names and reply addresses; request validation runs in the responder's pipeline |
| 6 | Resilience | ✅ | Phase 5: breaker decorator; retry from the request pipeline (Design Choice 12) |
| 7 | Distributed Locks | ❌ | Not applicable: competing consumers are the brokers' own; Redis uses an atomic claim |
| 8 | Transactions | ✅ | The responder's pipeline keeps `TransactionPipelineBehavior`; nothing spans the broker; the guide forbids RPC inside an open transaction (the issue's "atomicity" item cannot be met across a broker) |
| 9 | Idempotency | ✅ | Design Choice 16 |
| 10 | Multi-Tenancy | ✅ | Design Choice 18: header, opt-in trust, fail closed |
| 11 | Module Isolation | ❌ | Not applicable: `ModuleId` is an in-process scope; the responder resolves its own modules |
| 12 | Audit Trail | ❌ | Not applicable here: the responder audits through the pipeline behaviors that already run |

---

## Prerequisites & Dependencies

- #4380 (`Encina.Resilience`) and the executor of #742 before pull request 13 only.
- No hard dependency on #4392 under Design Choice 5 A; under B, #4392 and its prerequisites come first.
- #1609 stays open: this plan adds RPC consumption only.
- #3391 describes the current RabbitMQ package; pull request 6 changes the facts it corrects.
- Related plans by number: #248 (builds on the shared contract), #1221, #4596, #4543, #4382, #176 and #177.

---

## Next Steps

1. The maintainer answers the Dilemmas when work on #127 starts; answers go into `## Maintainer Decisions` and the markers are removed.
2. Re-check the EventId slot and `git grep RequestAsync`, then pull requests 1 to 16 in the order above.

# Implementation Plan: competing consumers — concurrency, message locks and lifecycle for message transports

> **Issue**: [#130](https://github.com/dlrivada/Encina/issues/130) (Refs [#249](https://github.com/dlrivada/Encina/issues/249))
> **Type**: Feature
> **Verified against**: origin/main `e71d9fafd` (2026-12-07)
> **Complexity**: Very high (6 phases, 17 pull requests, plus 3 conditional)
> **Estimated Scope**: ~2,200 lines of production code + ~3,500 lines of tests

---

## Summary

#130 (consumer groups, assignment, rebalancing, scaling events) and #249 (competing consumers: concurrency, message locks, graceful shutdown) describe one capability. The orchestrator settled only that **one joint plan lives under #130**; every design choice below, including how the issues relate to #256, is for the maintainer.

State of `origin/main` (read and grepped):

| Item | Today |
|------|-------|
| `IConsumerGroupManager`, `IPartitionAssigner`, `IScalingEventHandler`, `ICompetingConsumerConfig`, `IMessageLock`, `MessageLockBehavior` | Do not exist |
| Consumption | RabbitMQ, Kafka, NATS, Azure Service Bus and Amazon SQS are publish-only (#1609); MQTT, Redis.PubSub and InMemory subscribe with handlers that return nothing |
| Consumer settings already on transport options, used by no consumer | `PrefetchCount` (RabbitMQ, Azure Service Bus), `MaxConcurrentCalls` and `MaxAutoLockRenewalDuration` (Azure Service Bus), `VisibilityTimeoutSeconds` (SQS), `GroupId` (Kafka), `ConsumerName` and `AckWait` (NATS) |
| `InMemoryMessageBus` | Calls every handler of a type for each message (fan-out, not competing) |

### Boundaries

| Plan or issue | It owns | This plan |
|---------------|---------|-----------|
| #4392 (plan on `main`) | `IMessageConsumer`, `IConsumerSubscription`, `ConsumedMessageContext`, `ConsumerHandler<TMessage>`, `ConsumerState`, one consumer per transport, the circuit-breaker decorator, pause; its choices 1, 2 and 7 are pending Dilemmas | Adds concurrency, locks, lifecycle and health on top (Design Choice 5) |
| #256 (open, no plan) | `IConsumerGroup`: join and leave, members, offsets and checkpoints, rebalancing notifications, member health. It defines no `IConsumerGroupManager`, group status, assignments query or member and rebalance metrics | Not planned here (Design Choice 1) |
| #1164 (open) and #4363 (open) | Restoring the request context of background messages; inbound tenant and module headers of the transports | Design Choice 19 says how a consumed message gets its context until they land |
| #725 (plan on `main`) | Transport spans, including the consumer span (ADR-054) | This plan adds no span, only metrics |
| #455 (plan on `main`) | In-flight request tracking, the shutdown orchestrator, `IShutdownHook` | Consumers stop themselves (Design Choice 17) |
| #1251 (plan on `main`) | Safe multi-instance outbox and scheduler processors (row claiming) | Not planned here; database-backed messaging competes through it |
| #264 and #263 (plans on `main`) | Queue depth and consumer-lag gauges, queue health checks | This plan adds no lag gauge |
| #469 (plan on `main`) | Ordered delivery per key through the outbox | Kafka partition order is respected (Design Choice 13) |
| #4393 and the planned-transport plans | Consumers of the six planned transports | They adopt the capability interface of this plan |

### Provider category: Transports (AGENTS.md section 5)

| Transport | Competing delivery | Message lock (expected mechanism, verified by the pull request author) | Lock extension |
|-----------|-------------------|---------------------------------------------------|----------------|
| RabbitMQ | Consumers on one queue | The unacknowledged delivery; release by negative acknowledgement with requeue | No API: `SupportsExtension` is false (the broker's consumer timeout is configuration) |
| Kafka | Native consumer group (`GroupId`) | Partition ownership; release by not committing | Keep polling while the partition is paused, within the maximum poll interval |
| AzureServiceBus | Competing receivers (sessions optional) | Peek lock; release by abandon | Renew the lock |
| AmazonSQS | Competing receivers | Visibility timeout; release by setting it to zero | Change the visibility timeout |
| NATS | Core: queue group. JetStream: shared durable consumer | Core: none. JetStream: ack wait; release by negative acknowledgement | JetStream in-progress acknowledgement |
| MQTT | MQTT 5 shared subscription | QoS 1 acknowledgement; no negative acknowledgement | None |
| Redis.PubSub | None: every subscriber receives every message | None | None (Design Choice 16) |
| InMemory | Round robin among the competing subscriptions in the consumer (Choice 24 A); the bus changes only under 24 B | In-process; release returns the message to the channel | Not needed |
| gRPC, GraphQL | Not applicable: request bridges with no queue | — | — |
| Planned (Google Cloud Pub/Sub, EventBridge, Pulsar, Redis Streams, ActiveMQ, Dapr) | They implement the capability interface with their consumer adoption (#4393, #240 for Redis Streams consumer groups) | Their own plans | Their own plans |

### Acceptance criteria and the options that meet them

| Criterion | Met by |
|-----------|--------|
| #249: `ICompetingConsumerConfig`, `IMessageLock`, auto-extension, concurrency, graceful shutdown with redelivery, tests, documentation | This plan with the recommended options (Choices 7, 8, 10, 15, 17) |
| #130: `IConsumerGroupManager`, consumer registration and group status, rebalance monitoring and events | Choice 1 option D or Choice 2 option A (conditional pull request C3). Under Choice 1 option A the criterion is met only if #256 is amended to carry the manager, group status and rebalance events; #256 today defines `IConsumerGroup` only, so otherwise the criterion is dropped or renamed |
| #130: `IPartitionAssigner` with strategies | Choice 2 option A (conditional pull request C1) |
| #130: `IScalingEventHandler` | Choice 4 option A (conditional pull request C2) |
| #130: health checks; metrics for members and rebalances | Local consumers here (Choice 20); group member and rebalance metrics only with C3 (#256's criteria list none); lag with #264 |

**Error contract (ADR-062)**: constant messages; no `FailedPrecondition`.

| Code | `ErrorCategory` | Rule | Meaning |
|------|-----------------|------|---------|
| `encina.consumer.competing_unsupported` | `Internal` | R1 (configuration) | The transport cannot deliver competing consumption |
| `encina.consumer.lock_unsupported` | `Internal` | R4 | The transport cannot extend or release this lock |
| `encina.consumer.lock_lost` | `Conflict` | R2 (invalid transition) | The broker no longer considers the message held |
| `encina.consumer.lock_extend_failed` | `Internal` | R4 | The broker rejected the renewal, release or dead-letter call |
| `encina.consumer.broker_unavailable` | `Unavailable` | R7 (`network_error`), as #4392 maps an unreachable broker | The broker could not be reached during one of those calls |
| `encina.consumer.tenant_required` | `InvalidRequest` | R3 | Tenancy is on and the message carries no trusted tenant |

---

## Design Choices

<details>
<summary><strong>1. Relation between #130, #249 and #256 (Dilemma D1 of both issues)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) #130 and #249 are one feature (this plan); #256 stays the group abstraction it consumes** | One owner per type; one consumer story | The group criteria of #130 wait for #256 |
| **B) Merge all three** | One design pass | Very large scope |
| **C) Three-way split: #256 membership and offsets, #249 locks and concurrency, #130 assignment, rebalancing and scaling events** | Smaller issues | Needs explicit contracts between three plans |
| **D) A, and this plan builds `IConsumerGroupManager` (join, leave, status, assignments, rebalance monitoring); #256 keeps `IConsumerGroup` and offsets** | Meets the group criteria of #130 here | Two group-shaped abstractions to reconcile with #256 |

### Chosen Option: **A — one competing-consumer feature, #256 apart** (recommended, pending the maintainer)

### Rationale

A wins if one consumer story is wanted; B if all three must ship together; C if #256 is far off and #130's rebalancing is wanted first; D if #130's group criteria must be met without waiting for #256. Under C, #130's assignment, rebalancing and scaling pull requests (the conditional C1 and C2 plus rebalance events) are added here; membership and offsets stay with #256. Under A the #130 group criteria need an amendment of #256 or are dropped. Under D conditional pull request C3 is added. The joint plan under #130 was settled by the orchestrator; it does not answer this question.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Who assigns partitions (Dilemma D2 of #130)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Encina's own group manager and assigners over every transport and database messaging** | Uniform behavior, also where brokers have no groups | Membership, heartbeats and rebalancing to implement and keep correct |
| **B) Broker-native groups; row claiming (#1251) for database processors** | Much less code, no coordinator | Behavior differs per transport; no portable partition view |

### Chosen Option: **B — broker-native** (recommended, pending the maintainer)

### Rationale

B wins when brokers already assign (Kafka) or need no assignment (queues); A wins if portable assignment over database-backed messaging is a requirement. A adds conditional pull requests C1 (assigners) and C3 (the group manager that membership and rebalancing need).

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Default assignment strategy and how many ship (Dilemma D3 of #130)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `CooperativeSticky` default; two implementations (round robin and cooperative sticky) where Encina assigns, and the broker setting where it does not** | Fewer pauses on rebalance | More complex |
| **B) `RoundRobin` default** | Simplest | Full reassignment on membership change |
| **C) All four strategies of the issue's enum** | Complete | Range and sticky have no user yet |

### Chosen Option: **A — cooperative sticky, two strategies** (recommended, pending the maintainer)

### Rationale

A wins for rolling deployments; B for the smallest first delivery; C if all four are expected. Under choice 2 B it only sets the default of Kafka's assignment strategy option.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Kubernetes scaling hooks (Dilemma D4 of #130)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `IScalingEventHandler` as in the issue** | Scale-up callbacks | The application has no reliable source for instance counts; a platform integration to invent |
| **B) No interface; graceful stop is Choice 17 and #455, scaling is the orchestrator's job** | Less surface | No scale-up callback |

### Chosen Option: **B — no interface** (recommended, pending the maintainer)

### Rationale

B wins when the platform scales and the process only needs to stop well; A wins if applications warm up or shed state on scale events. Under A, conditional pull request C2 and a source of instance counts are designed first.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Where the consumer behavior is built (Dilemma D5 of #249)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A capability interface `ICompetingMessageConsumer : IMessageConsumer` that each #4392 transport consumer implements (`SubscribeAsync(source, settings, handler, token)`), plus a host in `Encina.Messaging`** | One consume path; concurrency and locks reach the broker | Waits for #4392's consumers |
| **B) A gating decorator over `IMessageConsumer` that limits concurrent handler calls** | No transport work | Cannot set broker prefetch, concurrency or locks; the SDK may deliver one at a time |
| **C) A separate competing-consumer abstraction** | Can start earlier | Two consume contracts |

### Chosen Option: **A — capability interface** (recommended, pending the maintainer)

### Rationale

A wins because concurrency and locks are broker facts; B wins if only handler throttling is wanted; C if #4392 slips. All of A depends on #4392's pending choice 1 (the consumer abstraction); under its options B or C this plan is re-planned.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Package placement</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Encina.Messaging/Consumers/`, beside the #4392 contracts** | One package for consumption | `Encina.Messaging` grows |
| **B) New package `Encina.Messaging.CompetingConsumers`** | Opt-in at package level | A package, manifest and README; transports reference two |

### Chosen Option: **A — `Encina.Messaging`** (recommended, pending the maintainer)

### Rationale

A wins for coherence with the consumer contracts; B wins if the feature is expected to be used by few applications.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. Where the settings live (Dilemma D4 of #249)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One `ICompetingConsumerConfig` (`ConsumerGroup`, `ConsumerId`, `Concurrency`, `LockBehavior`) given per consumer registration; transport options keep broker-specific values (prefetch, sessions, ack wait), and the adapter makes prefetch at least the concurrency** | Portable code; meets the criterion | Two places to read for one consumer |
| **B) Properties on each transport's options class, as the issue's example shows** | Fits each broker | No common contract to program against |

### Chosen Option: **A — shared contract** (recommended, pending the maintainer)

### Rationale

A wins for portability; B wins for one-transport applications. How the existing transport settings that overlap relate to this contract is Design Choice 26.

**Class:** Dilemma

</details>

<details>
<summary><strong>8. Default lock behavior (Dilemma D2 of #249)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `AutoExtend`** | A long handler is not redelivered while running | A hung handler keeps the message until Choice 10's limit |
| **B) `Manual`** | Explicit | Each long handler must renew |
| **C) No default; the application must choose** | No surprise | More configuration |

### Chosen Option: **A — auto extend** (recommended, pending the maintainer)

### Rationale

A wins for ordinary services; B or C where handlers manage their own time budget.

**Class:** Dilemma

</details>

<details>
<summary><strong>9. Offering at-most-once (`FireAndForget`, Dilemma D3 of #249)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Omit it: every consumer is at least once** | Matches the Outbox and Inbox guarantees | Lossy feeds still pay for acknowledgements |
| **B) Offer it** | Suits telemetry | A mode that loses messages sits next to safe ones |

### Chosen Option: **A — omit** (recommended, pending the maintainer)

### Rationale

A wins for business messages; B for high-volume telemetry.

**Class:** Dilemma

</details>

<details>
<summary><strong>10. How long a lock is renewed automatically</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Renew until `MaxLockDuration` (default 5 min, the value of the Azure Service Bus option today), then stop renewing, cancel the handler token and leave the message for redelivery** | A hung handler cannot hold a message forever | A legitimately long job needs a larger value |
| **B) Renew without limit** | Never redelivers a slow job | A hung handler blocks its message and a concurrency slot forever |

### Chosen Option: **A — bounded** (recommended, pending the maintainer)

### Rationale

A wins for services; B only for batch jobs the operator watches. Renewal runs at half the lock duration on `TimeProvider`; its loop never lets an exception escape.

**Class:** Dilemma

</details>

<details>
<summary><strong>11. A lock that cannot be renewed (lock lost)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Cancel the handler token, do not acknowledge, count and log `lock_lost`** | The broker redelivers to a healthy holder; no double acknowledgement | Work already done is repeated |
| **B) Let the handler finish and try to acknowledge** | No repeated work if the ack still succeeds | Two instances may run the same message |

### Chosen Option: **A — cancel** (recommended, pending the maintainer)

### Rationale

A wins where concurrent execution is worse than repeated work; B where handlers are idempotent and expensive. A renewal call that fails transiently is retried until the lock would expire; then it is lost.

**Class:** Dilemma

</details>

<details>
<summary><strong>12. How a handler reaches its message lock</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) An optional `IMessageLock? Lock` property on `ConsumedMessageContext`** | The handler has it where it already looks | A new member on a type #4392 owns |
| **B) A scoped `IMessageLockAccessor`** | No change to #4392's type | Ambient state; harder to test |

### Chosen Option: **A — property** (recommended, pending the maintainer)

### Rationale

A wins for explicit code; B if the #4392 type must stay as planned. `IMessageLock` has `SupportsExtension`, `ExtendLockAsync(TimeSpan, CancellationToken)` and `ReleaseAsync(CancellationToken)` (plus the dead-letter members of Design Choice 23), returning `Either<EncinaError, Unit>` (AGENTS.md section 3; the issue's `Task<bool>` cannot say why).

**Class:** Dilemma

</details>

<details>
<summary><strong>13. Concurrency on Kafka and partition order</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One message in flight per partition; `Concurrency` spans partitions** | Order and offset commits stay simple | Throughput limited by partition count |
| **B) Parallel inside a partition with offset tracking** | Higher throughput | Order lost; a commit can pass an unfinished message |

### Chosen Option: **A — per partition** (recommended, pending the maintainer)

### Rationale

A wins when order matters, which is why messages share a partition; B for independent messages on few partitions.

**Class:** Dilemma

</details>

<details>
<summary><strong>14. Composing with the resilience decorator of #4392</strong></summary>

#4392's `ResilientMessageConsumer` implements only `IMessageConsumer`, so wrapping it hides the `ICompetingMessageConsumer` capability: the host would either bypass the breaker or find a transport that "cannot compete".

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) This plan adds a capability-preserving decorator `ResilientCompetingMessageConsumer` in `Encina.Resilience`, used when the inner consumer competes; the host keeps slot and lock renewal outside the decorator's handler wrapper** | The breaker stays on; no change to #4392's types | A second decorator to keep in step with #4392; `Encina.Resilience` depends on this contract; the transport wraps are edited |
| **B) #4392 changes its decorator to implement the capability when the inner one does** | One decorator | A change to a type another plan owns, with the same dependency of `Encina.Resilience` |
| **C) The competing host runs the executor itself and the #4392 decorator is not used for competing consumers** | No decorator work | Acknowledgements and commits bypass the breaker |

### Chosen Option: **A — a capability-preserving decorator** (recommended, pending the maintainer)

### Rationale

A wins while #4392 is unbuilt and this plan can carry its own decorator; B if #4392 is implemented with this contract in mind; C only if the breaker on broker operations is not wanted. Lock renewal failures never count as handler faults. **Registration under A**: pull request 3b adds the decorator. #4392 wraps the keyed `IMessageConsumer` in each transport's `AddEncina<Transport>ConsumerResilience()` (in that package's `ServiceCollectionExtensions.cs`); each transport pull request here (4 to 10) edits that method to build `ResilientCompetingMessageConsumer` when the inner consumer competes, and `AddEncina<Transport>Consumer()` registers a keyed `ICompetingMessageConsumer` that resolves the keyed `IMessageConsumer` at runtime and requires the capability, so it returns whatever wrap is in place, in either registration order. The host resolves only that keyed service. The composition test of each transport builds the real registrations (consumer, resilience, competing consumer) and asserts that the resolved instance is the decorator.

**Class:** Dilemma

</details>

<details>
<summary><strong>15. When every concurrency slot is busy</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Take no more from the broker (prefetch or credit equal to the free slots); no local buffer** | Messages stay with the broker, visible to other instances | Lower peak throughput |
| **B) A bounded local buffer** | Smooths latency | Locked messages wait in memory and may expire |

### Chosen Option: **A — no buffer** (recommended, pending the maintainer)

### Rationale

A wins for competing consumption; B for very high-rate, short handlers.

**Class:** Dilemma

</details>

<details>
<summary><strong>16. Transports that cannot compete or hold a lock</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Registration fails at startup when the transport cannot compete (Redis.PubSub); where it competes but cannot renew or release (RabbitMQ extension, core NATS, MQTT), the capability is reported false and `AutoExtend` degrades to none, logged once** | No silent duplication; the rest still compete | Behavior differs per transport |
| **B) Emulate competition on Redis.PubSub with a claim (`SET NX`) per message** | Redis.PubSub works | A claim store and duplicate handling; lost messages are not redelivered |
| **C) Allow it with a warning** | Simple | Every instance processes every message |

### Chosen Option: **A — fail or report** (recommended, pending the maintainer)

### Rationale

A wins for honesty about the broker; B if Redis.PubSub users need competition without moving to Redis Streams (#240); C only for idempotent broadcast. Under A the lock features on a lockless transport return `lock_unsupported`.

**Class:** Dilemma

</details>

<details>
<summary><strong>17. Stopping with redelivery (graceful shutdown)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The host is an `IHostedLifecycleService`: `StoppingAsync` stops intake, `StopAsync` waits up to `DrainTimeout` (20 s), then cancels handlers and releases their locks; startup fails when `DrainTimeout` is not below `HostOptions.ShutdownTimeout`** | No dependency on #455 | Departs from #455's rule that other drains implement `IShutdownHook`; budgets add up |
| **B) An `IShutdownHook` of #455** | One shutdown sequence | The package needs `Encina.GracefulShutdown`, which is not built |
| **C) A hook in `Encina.GracefulShutdown` that calls into the host** | Keeps `Encina.Messaging` free of it | A new contract between the two packages |

### Chosen Option: **A — own lifecycle** (recommended, pending the maintainer)

### Rationale

A wins now; C once #455 exists and one sequence matters; B if every drain must be a hook, which is what #455's plan states ("any other drain implement `IShutdownHook` in their own plans"): A and C depart from it. With #455 on, its sequence (up to 25 s with the default options) runs in `StoppingAsync` and this host then waits up to 20 s in `StopAsync`, against the default `ShutdownTimeout` of 30 s, so release for redelivery may never run; the guide requires raising `ShutdownTimeout` to cover both, and an unreleased message is redelivered only when its lock expires. Released messages are redelivered: the criterion "graceful shutdown with redelivery". The generic host calls every `StoppingAsync` before any `StopAsync`.

**Class:** Dilemma

</details>

<details>
<summary><strong>18. Consumer identity</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Default `{machine}-{process}-{random}`; configurable** | Unique, also for several processes on one host | Changes at every restart |
| **B) `Environment.MachineName` (the issue's example)** | Stable | Collides with two processes on one host |

### Chosen Option: **A — unique default** (recommended, pending the maintainer)

### Rationale

A wins for containers and multi-process hosts; B where a stable id matters (static membership). The id is validated (`[A-Za-z0-9_-]`, at most 128) and never carries a secret.

**Class:** Dilemma

</details>

<details>
<summary><strong>19. Tenant and identity of a consumed message</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The host runs each handler in `IRequestContextScopeFactory.RunInboundAsync` with no principal, the message id as idempotency key and the tenant header trusted only when `TrustTenantHeader` is on (default off); with tenancy on and no trusted tenant the handler is not called** | Fail closed; broker trust is explicit | Multi-tenant users must switch it on |
| **B) Trust the header always** | Works by default | Any publisher chooses the tenant |
| **C) `RunRestoredAsync` with `PersistedIdentitySource.External`: the tenant comes from the consumer's trusted configuration (`configuredTenantId`), never from the message** (the contract documented for an inbox fed by an external broker) | No header trust at all | One tenant per consumer; a multi-tenant queue cannot be served |

### Chosen Option: **A — opt-in header trust, deny without it** (recommended, pending the maintainer)

### Rationale

A wins because the gate must deny when context is missing (AGENTS.md section 3) and the opt-out is explicit; B on a private broker; C where each queue belongs to one tenant, and it is what the #1164 plan recommends for externally fed messages. What happens to a denied message is Design Choice 23. #4392 states no component denies such a message today; inbound tenant and module headers belong to #1164 and #4363, and the host adopts their restore path when it lands.

**Class:** Dilemma

</details>

<details>
<summary><strong>20. Local consumer status, health and metrics</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A local `ICompetingConsumerRegistry` (id, source, group, concurrency, in flight, state); health degraded when a consumer is paused, unhealthy when it stopped without being asked; metrics `encina.messaging.consumers.active`, in-flight, lock extensions and lock losses** | Works on every transport | Says nothing about other instances' consumers |
| **B) Group-wide status from the broker** | Real member count | Not available on most brokers; a group view is built here only in C3 (otherwise #256's) |

### Chosen Option: **A — local** (recommended, pending the maintainer)

### Rationale

A wins as the per-process view; B is a group view that this plan builds only in C3. Group member count and rebalance metrics come only with C3 (#256 lists none); lag is #264's.

**Class:** Dilemma

</details>

<details>
<summary><strong>21. Result type, time source, opt-in and transport coherence</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Either<EncinaError, T>`, `TimeProvider`, nothing registered unless asked, every transport covered or its gap stated** | Project rules | None |
| **B) Exceptions, system clock, on by default** | None | Forbidden |

### Chosen Option: **A — the project rules**

### Rationale

Settled in both issues.

**Class:** Settled
**Settled by:** AGENTS.md sections 1, 3 and 5; ADR-001, ADR-006

</details>

<details>
<summary><strong>22. Tenant tag on consumer telemetry</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Per-message instruments carry the tenant of the handled message when multi-tenancy is on; instance-level instruments (active consumers) carry none** | Follows the rule where a tenant exists | Instance metrics have no tenant split |
| **B) No tenant tag** | Low cardinality | Contradicts ADR-054 D4 |

### Chosen Option: **A — where a tenant exists**

### Rationale

Only A follows the rule.

**Class:** Settled
**Settled by:** ADR-054 D4

</details>

<details>
<summary><strong>23. What happens to a denied message</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Use the broker's terminal operation through `IMessageLock.DeadLetterAsync` where `SupportsDeadLetter` is true (the operator declares a RabbitMQ or SQS dead-letter target in the settings); otherwise pause the subscription, or dispose it where it cannot pause, and report unhealthy** | Bounded on every transport; nothing is silently lost | One bad publisher can stop a consumer; the declared target is the operator's word |
| **B) The same terminal operation, else acknowledge, count and log (discard)** | The consumer keeps running | The message is lost |
| **C) Release and let the broker redeliver** | Nothing is lost | Without a broker delivery limit it loops without end (InMemory and Kafka have none) |
| **D) As A, but the target is discovered from the broker (the SQS redrive policy attribute; the RabbitMQ management API)** | No setting to get wrong | Extra permissions and a management endpoint |

### Chosen Option: **A — dead-letter or stop receiving** (recommended, pending the maintainer)

### Rationale

A wins when losing a message is worse than stopping; B for telemetry-like streams; C only where every broker has a delivery limit; D where operators cannot be trusted to declare the target. This plan adds only the terminal call, not the dead-letter support of #1609.

**Contract and per-transport behavior.** `IMessageLock` gains `bool SupportsDeadLetter` and `ValueTask<Either<EncinaError, Unit>> DeadLetterAsync(string reasonCode, CancellationToken)`; after it succeeds the adapter ignores the handler's result for that delivery (no further acknowledgement or negative acknowledgement). `CompetingConsumerSettings.DeadLetterConfigured` (default `false`) declares a RabbitMQ dead-letter exchange or an SQS redrive policy.

| Transport | `SupportsDeadLetter` | `DeadLetterAsync` |
|-----------|----------------------|-------------------|
| Azure Service Bus | Yes | Dead-letters the message |
| RabbitMQ | When `DeadLetterConfigured` | Rejects without requeue, so the exchange receives it |
| Amazon SQS | When `DeadLetterConfigured` | Releases the message; the redrive policy moves it after its receive limit |
| NATS JetStream | Yes | Terminates the delivery |
| Kafka, core NATS, MQTT, InMemory | No (no lock or no operation: `Lock` null or false) | Not called |

Where it is not supported or returns `Left`, the host pauses the subscription (`IConsumerSubscription.PauseAsync`); where `SupportsPause` is false it disposes the subscription. Either way the message is not acknowledged and the health check reports unhealthy.

**Class:** Dilemma

</details>

<details>
<summary><strong>24. How InMemory consumers compete</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The InMemory competing consumer subscribes once per message type and distributes round robin among its own competing subscriptions; the bus is not changed; a release re-enqueues the message** | No change to `IInMemoryMessageBus` | Competition exists only among consumers of this consumer type; direct `Subscribe` users still get every message |
| **B) Add a group parameter to `IInMemoryMessageBus.Subscribe` and make the bus distribute** | Competition at the bus | An interface change, shared with #144, #251, #252 and #725 which also edit the bus |

### Chosen Option: **A — in the consumer** (recommended, pending the maintainer)

### Rationale

A wins because InMemory serves tests and single processes; B if the bus itself must offer groups. Under B, `InMemoryMessageBus.cs` takes the targets of Phase 6.

**Class:** Dilemma

</details>

<details>
<summary><strong>25. Defaults of <code>Concurrency</code> and <code>ConsumerGroup</code></strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Concurrency` 1; `ConsumerGroup` required (startup fails without it)** | No surprising parallelism or shared group | Two settings to write |
| **B) `Concurrency` equal to the processor count; `ConsumerGroup` derived from the application name** | Works out of the box | Parallel handlers by surprise; two services with one name share a group |

### Chosen Option: **A — one, and an explicit group** (recommended, pending the maintainer)

### Rationale

A wins where order and group identity matter; B for stateless throughput services. `Concurrency` is validated at least 1.

**Class:** Dilemma

</details>

<details>
<summary><strong>26. Transport settings that overlap the shared contract</strong></summary>

Today `EncinaKafkaOptions.GroupId`, `EncinaNATSOptions.ConsumerName` and the Azure Service Bus `MaxConcurrentCalls` and `MaxAutoLockRenewalDuration` overlap `ConsumerGroup`, `Concurrency` and `MaxLockDuration`; no consumer reads them.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The shared contract is the only source (`ConsumerGroup` becomes the Kafka group id and the NATS durable consumer name); remove the four transport settings (pre-1.0)** | One source for each value | Breaking change to three options classes |
| **B) A transport value wins when set** | No removal | Two places, with a hidden precedence |
| **C) Startup fails when both are set and differ** | No silent precedence | Two places to keep equal |

### Chosen Option: **A — one source** (recommended, pending the maintainer)

### Rationale

A wins because these settings have no reader today; B or C if the transport settings must stay. Under A, pull requests 13 to 15 remove them.

**Class:** Dilemma

</details>

---

## Implementation Phases

### Phase 1: Core Models, Contracts and Logging (pull requests 1 and 1b)

> **Goal**: The contracts exist; the log range is registered before any code logs.

<details>
<summary>Tasks</summary>

1. **Pull request 1** (after #4392's contracts): `src/Encina.Messaging/Consumers/ICompetingConsumerConfig.cs`, `CompetingConsumerSettings.cs` (record implementing it, with `MaxLockDuration`, `DrainTimeout`, `TrustTenantHeader`, `DeadLetterConfigured`), `MessageLockBehavior.cs` (`AutoExtend`, `Manual`), `IMessageLock.cs` (with `SupportsDeadLetter` and `DeadLetterAsync`, Design Choice 23), `ICompetingMessageConsumer.cs`, `CompetingConsumerErrors.cs`, the `Lock` property on `ConsumedMessageContext.cs`; PublicAPI, manifest, unit and guard tests (`CompetingConsumerSettingsGuardTests`).
2. **Pull request 1b**: `Consumers/CompetingConsumerLog.cs` (`[LoggerMessage]`), range `MessagingCompetingConsumers` **13800-13849**, ids packed: 13800 consumer started, 13801 consumer stopped, 13802 lock extended, 13803 lock extension failed, 13804 lock lost, 13805 renewal limit reached, 13806 drain timed out, 13807 message released for redelivery, 13808 tenant missing, 13809 consumer start failed, 13810 capability unavailable on the transport, 13811 denied message dead-lettered or consumer paused; `EventIdRanges.cs`, allocation test map, registry doc, `Encina` PublicAPI, manifests, unit test. Per AGENTS.md section 7 the 12200-12999 tail is filled first; every 50-id slot from 12200 to 13799 is claimed by plans on `main` and open plan branches, so this is the next free slot.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT:
- Issue #130 (with #249), plan docs/plans/competing-consumers-implementation-plan-130.md; follow ## Maintainer Decisions if it exists. The #4392 consumer contracts are merged.

TASK:
Add the contracts, settings, errors and the log class with tests.

KEY RULES:
- No FailedPrecondition; categories per the error table; Either on every fallible member.
- Do not add group membership, offsets or rebalance types here: offsets and IConsumerGroup are #256's, and membership and rebalancing exist only in the conditional C3.
- Register the EventId range 13800-13849 before using an id; re-check the registry and open plan branches.

REFERENCE FILES:
- docs/plans/transport-consumer-resilience-implementation-plan-4392.md
- docs/architecture/adr/062-error-category-contract.md
- docs/engineering/eventid-block-registry.md
```

</details>

---

### Phase 2: Lock Renewal, Host and Registry (pull requests 2 and 3)

> **Goal**: A configured consumer runs, renews, stops and releases, over an in-process fake transport.

<details>
<summary>Tasks</summary>

1. **Pull request 2**: `Consumers/MessageLockRenewer.cs` (public sealed, used by transport adapters: renews at half the lock duration on `TimeProvider`, enforces `MaxLockDuration`, cancels the handler token on loss; its loop catches per iteration), unit tests with `FakeTimeProvider`, guard test, property test `CompetingConsumerProperties` (renewals never exceed the maximum; a lost lock always cancels).
2. **Pull request 3**: `Consumers/CompetingConsumerHostedService.cs` (internal, `IHostedLifecycleService`: resolves the keyed `ICompetingMessageConsumer`, fails startup when the transport cannot compete, runs each handler in a DI scope inside `RunInboundAsync`, `StoppingAsync` stops intake, `StopAsync` drains then releases), `ICompetingConsumerRegistry.cs` and `CompetingConsumerRegistry.cs`, `CompetingConsumerServiceCollectionExtensions.cs` (`AddEncinaCompetingConsumer<TMessage>(name, provider, source, configure)`, `TryAdd*`, validated at startup), unit tests (stop and release order, tenant denial, unsupported transport), guard test, DI test with `ValidateOnBuild` and `ValidateScopes`, `tests/Encina.LoadTests/Messaging/CompetingConsumerLoadTests.cs` (in-flight never exceeds `Concurrency` under many deliveries).

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT:
- Issue #130, pull requests 2 and 3; pull requests 1 and 1b are merged.

TASK:
Write the renewer, the host, the registry and the registration.

KEY RULES:
- Release locks on shutdown; a lost lock cannot be released, only abandoned to redelivery. Never acknowledge a released or lost message.
- Startup fails when DrainTimeout is not below HostOptions.ShutdownTimeout; a denied message follows Design Choice 23.
- Background loops never let an exception escape; OperationCanceledException propagates.
- No scoped service in a singleton; one DI scope per message.
- Never log message bodies, header values or EncinaError.Message.

REFERENCE FILES:
- src/Encina/Identity/IRequestContextScopeFactory.cs
- src/Encina.Messaging/Purge/MessagePurgeService.cs
- docs/plans/graceful-shutdown-implementation-plan-455.md
```

</details>

---

### Phase 3: Transport Implementations (pull requests 4 to 10)

> **Goal**: Every competing transport implements `ICompetingMessageConsumer` on its #4392 consumer.

<details>
<summary>Tasks</summary>

Each pull request edits the transport's `<Transport>MessageConsumer.cs` (implements the capability, creates the per-delivery `IMessageLock`), adds `<Transport>MessageLock.cs` where the broker has a lock API, registration edits, PublicAPI, manifest, unit, guard and DI tests, the derived contract class, the integration class and the README. Order: InMemory (4, with the abstract suite `tests/Encina.TestInfrastructure/Messaging/CompetingConsumerContract.cs`, its run in `Encina.ContractTests`; only under Choice 24 B also the change to the bus), RabbitMQ (5), Kafka (6), Azure Service Bus (7), Amazon SQS (8), NATS (9), MQTT (10). Redis.PubSub gets no adapter: pull request 3 makes registration over it fail. Each waits for the #4392 consumer of its transport. Under Design Choice 26 A, three further pull requests remove the overlapping settings after the adapter of that transport: 13 (Kafka `GroupId`), 14 (NATS `ConsumerName`) and 15 (Azure Service Bus `MaxConcurrentCalls` and `MaxAutoLockRenewalDuration`), each with its options and registration edits, tests and a `changelog.d` fragment in the `removed` section. Under Choice 14 A, pull request 3b (before pull request 4) adds `ResilientCompetingMessageConsumer` in `Encina.Resilience`, and each transport pull request edits that transport's `AddEncina<Transport>ConsumerResilience()` and adds the composition test of Design Choice 14. Each transport pull request also implements `SupportsDeadLetter` and `DeadLetterAsync` per the table of Design Choice 23.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT:
- Issue #130, one transport per pull request (4 to 10); pull requests 1 to 3 and the #4392 consumer of this transport are merged.

TASK:
Implement ICompetingMessageConsumer and the message lock for <transport>, with tests against a real broker.

KEY RULES:
- Prefetch or credit never below the concurrency; no local buffer.
- Verify each broker mechanism before relying on it; report SupportsExtension honestly.
- Integration tests use Testcontainers or a local emulator; no Thread.Sleep; async broker calls with the token.

REFERENCE FILES:
- src/Encina.<Transport>/
- tests/Encina.IntegrationTests/MessageBrokers/<Transport>/
- docs/plans/transport-consumer-resilience-implementation-plan-4392.md
```

</details>

---

### Phase 4: Observability and Health (pull request 11)

> **Goal**: Consumers are visible.

<details>
<summary>Tasks</summary>

1. `Consumers/CompetingConsumerDiagnostics.cs` (a `Meter` `Encina.Messaging.Consumers`: `encina.messaging.consumers.active`, `encina.messaging.consumers.inflight`, `encina.messaging.consumers.lock_extensions`, `encina.messaging.consumers.lock_lost`; tags of Design Choice 22). No span: transport consumer spans are #725's.
2. `CompetingConsumerHealthCheck.cs` (an `EncinaHealthCheck` over the registry, Design Choice 20), registration, call sites in the host and renewer, PublicAPI, manifest, unit and guard tests.
3. `src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs`: add the meter to the subscribed names (`AddMeter` lists explicit names today), with its manifest row and test.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT:
- Issue #130, pull request 11.

TASK:
Add the instruments and the health check.

KEY RULES:
- Instrument names lowercase and dot separated (ADR-054); logical names only; no lag gauge (#264) and no rebalance metric (rebalance metrics come only with C3; #256 lists none).

REFERENCE FILES:
- src/Encina.Messaging/Health/EncinaHealthCheck.cs
- docs/architecture/adr/054-observability-conventions-and-trace-propagation.md
```

</details>

---

### Phase 5: Conditional work (only if the maintainer picks it)

> **Goal**: Nothing is built here unless Design Choice 2 A, 4 A, 1 C or 1 D is answered.

<details>
<summary>Tasks</summary>

1. **C1** (choice 2 A): `IPartitionAssigner`, `AssignmentStrategy`, round-robin and cooperative-sticky assigners, `TopicPartition`, property test (every partition assigned exactly once), contract tests, unit and guard tests.
2. **C2** (choice 4 A): `IScalingEventHandler` and its source of instance counts, designed in a plan amendment first.
3. **C3** (choice 1 D or 2 A): `IConsumerGroupManager` (`JoinGroupAsync`, `LeaveGroupAsync`, `GetStatusAsync`, `GetAssignmentsAsync`, `MonitorRebalancesAsync`, `Either` results), `ConsumerRegistration`, `ConsumerGroupStatus`, `PartitionAssignment`, the group member and rebalance metrics and the group health; its membership store and heartbeats are designed in a plan amendment before work starts.
4. Under choice 1 C, rebalance events are added to this plan by amendment before work starts.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT:
- Issue #130; run only when ## Maintainer Decisions selects the matching option.

TASK:
Build only the selected conditional pull request.

KEY RULES:
- Offsets and `IConsumerGroup` stay #256's; membership is built only in C3; amend the plan first for anything not listed here.

REFERENCE FILES:
- docs/plans/competing-consumers-implementation-plan-130.md
```

</details>

---

### Phase 6: Testing, Documentation and Finalization (every pull request; pull request 12)

> **Goal**: Targets land with their code; a developer can run several instances safely.

<details>
<summary>Tasks</summary>

Per-file targets (new files; manifest rows land with their tests; no existing target is lowered; the #4392 rows are kept):

| File (PR) | Unit | Guard | Contract | Property | Integration | Justification |
|-----------|-----:|------:|---------:|---------:|------------:|---------------|
| `ICompetingConsumerConfig.cs`, `IMessageLock.cs`, `ICompetingMessageConsumer.cs`, `MessageLockBehavior.cs` (1) | 0 | 0 | 0 | 0 | 0 | Interfaces and an enum: no executable code |
| `CompetingConsumerSettings.cs` (1) | 95 | 25 | 0 | 0 | 0 | Validation; guard `CompetingConsumerSettingsGuardTests` |
| `CompetingConsumerErrors.cs` (1) | 95 | 0 | 0 | 0 | 0 | Constants and factories without checked parameters |
| `ConsumedMessageContext.cs` (1, edit) | 95 | 40 | 0 | 0 | 0 | The targets #4392 sets, unchanged; guard `ConsumedMessageContextGuardTests` |
| `CompetingConsumerLog.cs` (1b) | 85 | 0 | 0 | 0 | 0 | Generated methods asserted with a fake logger |
| `EventIdRanges.cs` (1b, edit) | 95 | 0 | 0 | 0 | 0 | Manifest target unchanged |
| `MessageLockRenewer.cs` (2) | 95 | 25 | 0 | 80 | 0 | Guard `MessageLockRenewerGuardTests`; property tests of the bounds |
| `CompetingConsumerHostedService.cs` (3) | 90 | 20 | 0 | 0 | 0 | Every stop, denial and unsupported path; guard `CompetingConsumerHostGuardTests` |
| `CompetingConsumerRegistry.cs`, registration (3) | 90 | 30 | 0 | 0 | 0 | DI test; guard `CompetingConsumerRegistrationGuardTests` |
| `<Transport>MessageConsumer.cs` (4 to 10, edit) | 90 | 20 | 70 | 0 | 60 (InMemory 0) | The numbers #4392 sets, unchanged; guard `<Transport>CompetingGuardTests` |
| RabbitMQ, Kafka, NATS, MQTT, InMemory `<Transport>MessageLock.cs` (4 to 6, 9, 10) | 90 | 25 | 70 | 0 | 60 (InMemory 0) | Contract classes in `Encina.ContractTests` drive the adapter over substituted SDK clients; guard `<Transport>CompetingGuardTests` |
| Azure Service Bus lock (7) | 90 | 25 | 90 | 0 | 90 | At the package manifest numbers (contract 90, integration 90); guard `AzureServiceBusCompetingGuardTests` |
| Amazon SQS lock (8) | 90 | 25 | 75 | 0 | 85 | At the package manifest numbers (contract 75, integration 85); guard `AmazonSQSCompetingGuardTests` |
| Transport `ServiceCollectionExtensions.cs` (4 to 10, edit) | per #4392 | per #4392 | 0 | 0 | per #4392 | #4392's table: RabbitMQ 95/45, Kafka 95/38, NATS 85/55, ASB 95/95/90, SQS 85/30/55, MQTT 85/30, InMemory 85/30; guard `<Transport>CompetingGuardTests` |
| `InMemoryMessageBus.cs` (only under Choice 24 B) | 80 | 0 | 80 | 0 | 0 | The manifest unit 80 and the contract 80 the #252 plan adds, kept |
| `EncinaKafkaOptions.cs`, `EncinaNATSOptions.cs` (13, 14, edit) | 80 | 0 | 0 | 0 | 0 | No per-file target today; a removal needs no guard |
| `EncinaAzureServiceBusOptions.cs` (15, edit) | 80 | 0 | 0 | 0 | 85 | Integration target unchanged |
| Diagnostics and health check (11) | 90 | 25 | 0 | 0 | 0 | Listener asserts; guard `CompetingConsumerHealthGuardTests` |
| `Encina.OpenTelemetry` `ServiceCollectionExtensions.cs` (11, edit) | 90 | 35 | 0 | 0 | 0 | Manifest targets unchanged |
| `ResilientCompetingMessageConsumer.cs` (3b) | 90 | 25 | 0 | 0 | 0 | Unit tests over a fake competing consumer; guard `ResilientCompetingGuardTests`. The wrap edits are in the transport `ServiceCollectionExtensions.cs` row |

Contract tests: the `ICompetingMessageConsumer` and `IMessageLock` suite per transport in `Encina.ContractTests` (InMemory real; brokers over substituted SDK clients, adding the transport project references that #4392's contract classes have not added: only Redis.PubSub, Amazon SQS and Azure Service Bus are referenced today) and again against real brokers as integration. Integration: real brokers for 5 to 10 (Azure Service Bus emulator, LocalStack). Load: pull request 3. Benchmark: a `.md` justification in pull request 3 (the consume path is bounded by the broker round trip). Run `crap-gate` and `coverage-report.cs --check-justifications`.

**Pull request 12 (documentation)**: guide `docs/features/competing-consumers.md` (the per-transport table, what each lock can do, shutdown, what #256, #264 and #1251 cover), XML `<example>`s, package READMEs, `docs/messaging/transports.md`, `docs/INVENTORY.md`, ADR (number assigned when the ADR pull request opens), `changelog.d/130-competing-consumers.added.md`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT:
- Issue #130; tests land with their code; pull request 12 is documentation.

TASK:
Reach the table's targets in each pull request, then write the guide through docs-writer.

KEY RULES:
- Tests execute real code; FakeTimeProvider, no Thread.Sleep; every non-zero guard target names its guard test.
- No hand-typed coverage figures.

REFERENCE FILES:
- .github/coverage-manifest/Encina.Messaging.json
- .claude/skills/encina-docs/SKILL.md
```

</details>

---

### Proposed split into pull requests (limit 15 files and 1,500 lines each)

| PR | Content | Files | Approx. lines |
|----|---------|------:|--------------:|
| 1 | 6 source files, `ConsumedMessageContext` edit, PublicAPI, manifest, unit and guard tests | 11 | 700 |
| 1b | Log class, `EventIdRanges.cs`, allocation test, registry doc, `Encina` PublicAPI, 2 manifests, unit test | 8 | 300 |
| 2 | Renewer, PublicAPI, manifest, unit, guard, property test | 6 | 900 |
| 3 | Host, registry interface and class, registration, PublicAPI, manifest, 2 unit tests, guard, DI, load test, `Encina.LoadTests.csproj` reference, benchmark `.md` | 13 | 1,400 |
| 3b | Decorator, PublicAPI, manifest, unit, guard | 5 | 400 |
| 4 | InMemory consumer edit, lock, registration (including the resilience wrap and the keyed competing service), PublicAPI, manifest, abstract suite and run, unit, guard, DI and composition test, README | 11 | 1,150 |
| 5 to 10 | One transport each: consumer edit, lock, registration, PublicAPI, manifest, unit, guard, DI, contract, integration, README, contract project reference | 12 | 900 to 1,300 |
| 11 | Diagnostics, health check, call sites (2), registration, PublicAPI, manifest, `Encina.OpenTelemetry` edit, its manifest and test, unit and guard tests | 13 | 950 |
| 12 | Guide, ADR, ADR index, READMEs, transports page, inventory, changelog fragment | 8 | 600 |
| 13 | Kafka setting removal: options, registration, PublicAPI, manifest, options test, registration test, guard test, `removed` fragment | 8 | 250 |
| 14 | NATS setting removal, same file set | 8 | 250 |
| 15 | Azure Service Bus settings removal: options, registration, PublicAPI, manifest, `EncinaAzureServiceBusOptionsTests`, `ServiceCollectionExtensionsTests`, `removed` fragment | 7 | 300 |
| C1, C2, C3 | Conditional (sized when selected) | — | — |

Order: #4392 contracts; 1, 1b, 2, 3; 3b after #4392's decorator; then the #4392 consumer of a transport and this plan's pull request for it (InMemory first, after 3b); 11 after 3; 12 after the transports; 13 to 15 each after its transport. Each builds alone: `ICompetingMessageConsumer` is new, the `Lock` property is optional, and 13 to 15 remove settings no code reads. Shared files and merge order: the transport consumer, `ServiceCollectionExtensions.cs`, PublicAPI and manifest files are also edited by #4392, #127, #248 and #131; under Choice 24 B the in-memory bus also by #144, #251, #252 and #725; `EventIdRanges.cs`, the registry and the allocation test by other messaging plans; the later pull request rebases. Per-file transport targets set by several plans must take the highest number already in the manifest. A pull request over the limits when briefed is split again.

---

## Research

### Relevant Standards & Specifications

| Reference | What it defines | Use here |
|-----------|-----------------|----------|
| Competing Consumers pattern (Azure Architecture Center, EIP) | Several consumers share one channel | The feature |
| Kafka consumer groups; Service Bus peek lock; SQS visibility timeout; JetStream ack wait | Per-broker locks | Transport table |
| ADR-054 D4 | Tenant tag | Phase 4 |
| ADR-062 | Error categories | Summary table |
| AGENTS.md sections 3, 5 and 9 | Fail closed, transport category, tests | Choices 16, 19, Phase 6 |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `IMessageConsumer` family | #4392 plan | Consume path |
| `IRequestContextScopeFactory.RunInboundAsync` | `src/Encina/Identity/` | Context per message |
| `InboxPipelineBehavior` | `src/Encina.Messaging/Inbox/` | Deduplication of redeliveries (#4392 choice 7) |
| `EncinaHealthCheck` | `src/Encina.Messaging/Health/` | Health check base |
| Transport options | `src/Encina.<Transport>/` | Broker settings already present |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` (`MessagingCompetingConsumers`, new) | 13800-13849, ids 13800-13811 | Core and messaging area, block 13000-13999 (ADR-021, AGENTS.md section 7). Every 50-id slot from 12200 to 13799 is claimed by plans on `main` or open plan branches (checked 2026-12-07); 13800-13849 has no claim there. Re-checked before registration |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Production (new) | 22 | Core 12, transport locks 7, diagnostics and health 2, resilience decorator 1 |
| Production (edited) | 20 | Consumers, registrations, bus, options |
| PublicAPI, manifests, project references | 30 | Per package |
| Tests | 45 | Unit, guard, contract, property, load, integration |
| Documentation | 12 | Guide, ADR, READMEs, fragment |
| **Total** | **about 170 file touches over 17 pull requests (1, 1b, 2, 3, 3b, 4 to 15)** | The split table is the authority |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT:
- Encina pre-1.0, .NET 10 / C# 14; Either<EncinaError, T>; no [Obsolete]; opt-in.
- Issues #130 and #249: competing consumers. Plan: docs/plans/competing-consumers-implementation-plan-130.md; follow its Maintainer Decisions. Builds on the #4392 consumers.

IMPLEMENTATION OVERVIEW:
1 contracts; 1b log and EventIds; 2 lock renewal; 3 host, registry, registration; 3b resilience decorator; 4-10 InMemory, RabbitMQ, Kafka, ASB, SQS, NATS, MQTT; 11 diagnostics and health; 12 docs; 13-15 remove overlapping settings. Conditional C1, C2, C3.

KEY PATTERNS:
- Offsets and IConsumerGroup are #256's (membership and rebalancing only in C3); lag gauges are #264's; database processors are #1251's.
- Never acknowledge a lost or released lock; no local buffer; fail startup where a transport cannot compete.
- Fail closed on tenant; never log bodies, header values or EncinaError.Message.

REFERENCE FILES:
- docs/plans/transport-consumer-resilience-implementation-plan-4392.md
- src/Encina/Identity/IRequestContextScopeFactory.cs
- docs/architecture/adr/062-error-category-contract.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Not applicable: consumer state is runtime state |
| 2 | OpenTelemetry | ✅ | Phase 4 meter; tenant tag where a tenant exists; spans are #725's |
| 3 | Structured Logging | ✅ | `MessagingCompetingConsumers` 13800-13849 |
| 4 | Health Checks | ✅ | `CompetingConsumerHealthCheck` (pull request 11) |
| 5 | Validation | ✅ | Settings validated at startup; consumer ids validated |
| 6 | Resilience | ✅ | Breaker and pause stay with #4392; this plan adds renewal and redelivery, no retry layer |
| 7 | Distributed Locks | ❌ | Not applicable: the broker holds the message lock; leader election is not part of competing consumption |
| 8 | Transactions | ❌ | Not applicable: the handler's own pipeline owns its transaction |
| 9 | Idempotency | ✅ | At least once; the message id is the idempotency key for the Inbox (#4392 choice 7) |
| 10 | Multi-Tenancy | ✅ | Design Choice 19: opt-in header trust, fail closed |
| 11 | Module Isolation | ⏭️ | No component carries a module header on inbound messages yet; owned by #4363 and #1164 (both open), as both issues defer it |
| 12 | Audit Trail | ⏭️ | Both issues defer it; messaging processing audit is #749 (open). The handler's own pipeline audits its work meanwhile |

---

## Prerequisites & Dependencies

- #4392: its contracts before pull request 1, and each transport's consumer before that transport's pull request here. Its pending choices 1, 2 and 7 decide this plan's shape. #4392 itself waits for #4382, #4380 and the #742 implementation, so this plan waits for them too.
- #1609 (subscription and dead-letter support of five transports) is not closed by this plan.
- #455 is not required under Design Choice 17 A.
- #256 is required only for the group criteria of #130 under Choice 1 option A.
- Related by number: #240, #263, #264, #469, #725, #749, #1164, #1251, #4363, #4393.

---

## Next Steps

1. The maintainer answers every Dilemma when work on #130 starts, choices 1 and 2 first because the others depend on them; answers go into `## Maintainer Decisions`.
2. Re-check the EventId slot, then follow the split order.

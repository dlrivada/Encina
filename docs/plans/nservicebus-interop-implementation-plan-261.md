# Implementation Plan: NServiceBus interoperability (`Encina.Interop.NServiceBus`)

> **Issue**: [#261](https://github.com/dlrivada/Encina/issues/261)
> **Type**: Feature
> **Verified against**: origin/main `83944e21c` (2026-12-07)
> **Complexity**: High (6 phases, 9 pull requests of 5 to 15 files; one phase is blocked by #1609)
> **Estimated Scope**: about 1,100 lines of production code and 2,200 lines of tests
> **Family**: transport batch (#253, #258, #260, #261, #262). This plan is the **owner of the shared interop pieces** (`Encina.Interop`); the #262 plan reuses them and adds nothing to them. Ordered after #260 by #884.

---

## Summary

`main` has no interop package and no NServiceBus code (`ROADMAP.md` lists the older `Encina.NServiceBus` as deprecated; this is a different package). The issue asks to consume NServiceBus messages in Encina handlers and publish messages NServiceBus can consume, over RabbitMQ first, with header mapping, correlation and reply-to handling.

Two facts shape the plan:

- `Encina.RabbitMQ` is publish-only (#1609, open, no plan on `main`). Publishing and the inbound **processing** of a message (headers and body in, handler dispatched) can be built now; reading from a queue waits for #1609.
- `IRabbitMQMessagePublisher` takes no headers, so a foreign envelope cannot be sent through it.

**External facts to be verified, not asserted** (before Phase 2): the NServiceBus RabbitMQ transport's wire format (headers carried as AMQP headers and properties, raw serialized body, exchange and queue topology), the header names used below, the serializers in use, and the licence terms of NServiceBus for test use (it is understood to be commercially licensed).

**Affected packages**: new `Encina.Interop` (shared), new `Encina.Interop.NServiceBus`; `Encina.RabbitMQ` is referenced, not changed.

**Provider category**: Messaging transports (10 existing, 6 planned). This is interoperability with a third party's wire format, limited by the issue to RabbitMQ. The other transports are outside the first delivery: NServiceBus transports for them have different wire formats that this plan does not verify; Azure Service Bus interop can be a later issue built on `Encina.Interop`.

**Prerequisite order**: #260 (per #884), then this plan; #262 after this plan's Phase 1.

**How the acceptance criteria are met** (recommended options): envelope parsing and header mapping (Phase 2); publish in NServiceBus format (Phase 3); consume (Phase 4 processing, Phase 5 wiring after #1609); RabbitMQ (Phases 3 and 5); migration documentation (Phase 6); unit and integration tests (all phases, Design Choice 3); test types and coverage (all phases).

---

## Design Choices

<details>
<summary><strong>1. Configuration surface (Dilemma D1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Flags on `EncinaRabbitMQOptions`** (the issue's sample) | One registration call | The transport must know the interop package or expose hooks |
| **B) A separate `AddEncinaNServiceBusInterop` in the interop package** | Transport stays independent | Two calls |

### Chosen Option: **B, a registration in the interop package** (recommended, pending the maintainer)

### Rationale

B wins when more interop packages and transports follow; A wins if the transports gain a general format extension point (the `ICloudEventTransportFormatter` of #260 is specific to CloudEvents). B registers its dependencies and fails at start-up when the RabbitMQ connection is not registered.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Dependency on NServiceBus (Dilemma D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) No reference; Encina implements the header and body contract** | No licence obligation for users | Encina tracks the format |
| **B) Reference the NServiceBus packages** | Exact fidelity | The licence reaches every user of the package (terms to be verified) |

### Chosen Option: **A, no reference** (recommended, pending the maintainer)

### Rationale

A wins for migration away from NServiceBus; B wins only for permanent coexistence by existing licensees.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Verification against a real endpoint (Dilemma D3)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A test-only NServiceBus reference run under a developer or trial licence** | Real proof of the acceptance criterion | Licence terms and expiry in CI must be verified |
| **B) Recorded wire fixtures captured once from a real endpoint, replayed in tests** | No licence in CI | Drift goes unnoticed and the criterion changes |

### Chosen Option: **A, if the terms allow CI use** (recommended, pending the maintainer)

### Rationale

A wins when the terms allow it; B wins otherwise (the integration test then replays fixtures against a real RabbitMQ and records the capture date and version).

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Consumption while RabbitMQ is publish-only (Dilemma D4)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Wait for #1609 and wire the processor to its subscription contract** | One consumer implementation | Phase 5 is blocked |
| **B) The interop package brings its own consumer** | Unblocked | Duplicate consumer code and its own retry and dead lettering |

### Chosen Option: **A, wait for #1609** (recommended, pending the maintainer)

### Rationale

A wins if #1609 is scheduled before this issue (both are v0.19.0); B wins if migration support is needed earlier.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Body serialization (Dilemma D5)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) JSON only; other content types fail with `interop.unsupported_content`** | Matches Encina | XML-serializer estates cannot interoperate |
| **B) JSON and XML** | Covers older endpoints | More mapping and tests, and XML parser hardening |

### Chosen Option: **A, JSON only** (recommended, pending the maintainer)

### Rationale

A wins for modern endpoints; B wins for legacy migration. Which serializer NServiceBus estates use by default is to be verified.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Where the shared interop pieces live (Dilemma D6)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) In `Encina.Messaging/Interop/`** | No new package | Every messaging user carries interop types |
| **B) A new `Encina.Interop` package** (type map, inbound message model, dispatcher, metrics) referenced by both interop packages | Opt-in; one owner | One more package |

### Chosen Option: **B, `Encina.Interop`** (recommended, pending the maintainer)

### Rationale

B wins under pay-for-what-you-use; A wins if the maintainer wants fewer packages. #262 consumes it either way.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. Mapping a foreign type name to a .NET type (Dilemma D7)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Explicit registration only** (`map.Map<OrderCreated>("Sales.OrderCreated")`); anything else is rejected | No type loading from untrusted names; clear contract | Every type is declared |
| **B) Resolve by full name across configured assemblies** | Less configuration | Names from the broker choose types |

### Chosen Option: **A, explicit map** (recommended, pending the maintainer)

### Rationale

A wins when the broker is shared with other parties; B wins inside one trusted team. Under both, an unmapped name fails the message.

**Class:** Dilemma

</details>

<details>
<summary><strong>8. Identity and tenant of an inbound message (Dilemma D8)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Run through `IRequestContextScopeFactory.RunAsServiceAsync` with a declared service id per endpoint; the application maps a header or a fixed value to the tenant** | The dispatch has a real identity for audit and consent gates | The application declares the service and tenant rule |
| **B) Run through `RunInboundAsync` with no principal and the tenant header value** | Less configuration | Anonymous identity; gates that need identity deny |

### Chosen Option: **A, declared service identity** (recommended, pending the maintainer)

### Rationale

A wins for an application whose handlers run security and compliance gates; B wins for gate-free handlers. With multi-tenancy on, a message with no tenant fails with `interop.tenant_missing` under both (fail closed), and a tenant literally named `default` is refused because that segment is reserved.

**Class:** Dilemma

</details>

<details>
<summary><strong>9. Idempotency key of an inbound message (Dilemma D9)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A composite of source endpoint, tenant segment (`default` when multi-tenancy is off) and foreign message id, each part length prefixed** | No two sources, tenants or ids map to one inbox row | Longer keys |
| **B) The foreign message id alone** | Simple | Two sources or tenants can collide in the single inbox |

### Chosen Option: **A, the composite** (recommended, pending the maintainer)

### Rationale

A wins whenever more than one endpoint or tenant feeds one inbox; B wins only for one source and one tenant. The store key has a column length limit, so the composite is hashed (SHA-256) when it exceeds it, with the same property.

**Class:** Dilemma

</details>

<details>
<summary><strong>10. Reply-to handling (Dilemma D10)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The handler's response of a mapped command is sent to `NServiceBus.ReplyToAddress` with the correlation headers** | Request and reply interoperate | Needs the response type mapped; a send failure fails the message |
| **B) Only preserve the header on the context; the application replies itself** | Simple | The listed feature is left to the application |

### Chosen Option: **A, reply automatically** (recommended, pending the maintainer)

### Rationale

A wins when NServiceBus callers expect replies; B wins for fire-and-forget estates. A reply address is only used when it matches an allow list in the options, so a sender cannot make the service publish anywhere.

**Class:** Dilemma

</details>

<details>
<summary><strong>11. Topology owned by the publisher (Dilemma D11)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Send commands to the endpoint queue and publish events to the existing NServiceBus exchange; declare nothing** | No topology changes in a live estate | A missing exchange or queue is a failed publish |
| **B) Declare the exchanges and bindings NServiceBus conventions expect** | Works on an empty broker | Encina must copy the conventions exactly (to be verified) |

### Chosen Option: **A, declare nothing** (recommended, pending the maintainer)

### Rationale

A wins when NServiceBus endpoints already exist (the migration case); B wins when Encina starts first.

**Class:** Dilemma

</details>

<details>
<summary><strong>12. When a publish reports success</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) On a channel with publisher confirmations; a nack is a `Left`** | Success means the broker accepted the message | One more channel |
| **B) Fire and forget** | Faster | A lost message looks successful |

### Chosen Option: **A, confirmed publish**

### Rationale

Only A never reports success for a message the broker did not accept. Whether an accepted but unroutable message is a failure is Design Choice 15.

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (errors are never swallowed) and the #261 implicit choice 2

</details>

<details>
<summary><strong>13. Failures and duplicates of consumed messages</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Dispatch through the inbox; an unreadable or unmapped message and a handler `Left` fail the delivery (retry or dead letter by the consumer)** | At-least-once with exactly-once processing | Needs an inbox store |
| **B) Acknowledge and log** | Queue never blocks | Messages disappear |

### Chosen Option: **A**

### Rationale

The issue's implicit choices 2 and 3 and the project's rules leave one option.

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (Inbox for external messages; never report success on a `Left`) and #261 implicit choices 2 and 3

</details>

<details>
<summary><strong>14. A reply address that is not allowed (Dilemma D14)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The message fails with `interop.reply_refused` (`Forbidden`, ADR-062 R6); the inbox already holds the handler result, so a redelivery does not run the handler again, and the message ends in dead letter** | The refusal is visible and nothing is lost | The caller's work was done but the message is reported failed |
| **B) Log (13852), count it and acknowledge the message** | No redelivery for a handled command | A caller waiting for a reply gets none and the refusal is only in logs |

### Chosen Option: **A, fail the message** (recommended, pending the maintainer)

### Rationale

A wins when a refused address points to a wrong allow list or a hostile sender and someone must look; B wins when replies are optional. This applies only when Design Choice 10 is A.

**Class:** Dilemma

</details>

<details>
<summary><strong>15. An accepted publish that no queue receives (Dilemma D15)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Publish with `mandatory`; a returned command or event is a `Left` (`interop.publish_failed`)** | A missing binding is noticed | An event with no subscriber, which publish and subscribe allows, is an error |
| **B) `mandatory` for commands sent to an endpoint queue, not for events** | Matches the two delivery meanings | A mistyped event exchange binding is silent |

### Chosen Option: **B, commands only** (recommended, pending the maintainer)

### Rationale

B wins for event publishing with optional subscribers; A wins when every event must have a consumer during a migration.

**Class:** Dilemma

</details>

---

## Implementation Phases

Order: 1 (shared, three pull requests; #262 starts after all three), 2, 3, 4; 5 after #1609; 6 last. Merge order of the family: #260, then this plan, then #262. Coverage manifests are new for both packages. ADR-062 categories: `interop.unknown_type` and `interop.invalid_message` are `Internal` (R1 and R4), `interop.unsupported_content`, `interop.missing_header` and `interop.tenant_missing` are `InvalidRequest` (R3), `interop.publish_failed` is `Internal` (R4), `interop.reply_refused` is `Forbidden` (R6).

**Public surface and constructors**

| Type | Constructor dependencies | Main signature |
|------|--------------------------|----------------|
| `InteropMessageDispatcher` (scoped) | `IInteropTypeMap`, `IMessageSerializer`, `InboxOrchestrator`, `IEncina`, `IRequestContextScopeFactory`, `ILogger<InteropMessageDispatcher>`, `MultiTenancyMarker? tenancy = null` | `ValueTask<Either<EncinaError, object>> DispatchAsync(InboundForeignMessage message, InteropEndpointRule rule, CancellationToken cancellationToken)` |
| `NServiceBusPublisher` (singleton, own channel) | RabbitMQ `IConnection`, `IOptions<NServiceBusInteropOptions>`, `IInteropTypeMap`, `ILogger<NServiceBusPublisher>`, `TimeProvider? timeProvider = null` | `SendAsync<T>(T command, string endpoint, string? messageId, CancellationToken)`, `PublishAsync<T>(T @event, string? messageId, CancellationToken)`, both `ValueTask<Either<EncinaError, Unit>>` |
| `NServiceBusInboundProcessor` (scoped) | `NServiceBusHeaderMapper`, `InteropMessageDispatcher`, `NServiceBusPublisher`, `IOptions<NServiceBusInteropOptions>`, `ILogger<NServiceBusInboundProcessor>` | `ValueTask<Either<EncinaError, Unit>> ProcessAsync(IReadOnlyDictionary<string, string> headers, ReadOnlyMemory<byte> body, CancellationToken)` |

`InteropEndpointRule` (source name, service id, tenant rule) is part of the options model of Phase 1.

### Phase 1: Shared `Encina.Interop` (pull requests 1a, 1b and 1c: 15, 13 and 5 files)

<details>
<summary>Tasks</summary>

1. 1a (15 files): `Encina.Interop.csproj` (references `Encina` and `Encina.Messaging`), `InboundForeignMessage.cs` (source, message id, correlation id, headers, body, content type), `InteropEndpointRule.cs`, `IInteropTypeMap.cs` and `InteropTypeMap.cs`, `InteropErrorCodes.cs`, `README.md`, 2 PublicAPI files, `.github/coverage-manifest/Encina.Interop.json`, `Encina.slnx`, `UnitTests.csproj`, `GuardTests.csproj`, one unit and one guard file. `InteropErrorCodes.cs` holds every code of both plans' shared pipeline, including `interop.reply_refused`.
2. 1b (13 files): `InteropMessageDispatcher.cs` (signature above; resolves the type, deserializes, builds the composite key, runs inside the identity scope of Design Choice 8 and `InboxOrchestrator.ProcessAsync`, then `IEncina.Send` or `Publish`), `ServiceCollectionExtensions.cs` (`TryAdd*`), `Diagnostics/InteropLog.cs` (13650 message dispatched, 13651 message rejected, 13652 dispatch failed, 13653 tenant missing; error code only), `Diagnostics/InteropMetrics.cs` (`encina.interop.messages`, tags `encina.interop.source`, `encina.interop.direction`, `error.type`, tenant tag per ADR-054 D4), `EventIdRanges.cs` (`Interop = (13650, 13699)`), `src/Encina/PublicAPI.Unshipped.txt`, the registry row (`docs-writer`), `EncinaEventIdAllocationTests.cs` (`AssemblyRanges`), the `Encina.Interop` PublicAPI, manifest, unit dispatcher and DI tests, guard.
3. 1c (5 files, the shared test pieces that #262 subclasses): `ContractTests/Interop/InteropInboundContractTestBase.cs` (abstract: a subclass supplies the processing function), `PropertyTests/Interop/InteropTypeMapProperties.cs`, the `ContractTests.csproj` and `PropertyTests.csproj` references, and the manifest edit adding the type map property target.

Targets: type map unit 95, guard 80 (guard test: empty names, null types), property 70 (arrives with its test in 1c); dispatcher unit 95, guard 40; extensions unit 95, guard 60; records unit 90, guard 70.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Two interop packages (NServiceBus here, MassTransit in #262) need one inbound pipeline.
TASK: In three pull requests: the message model and explicit type map (1a); the dispatcher over InboxOrchestrator and the identity scope factory, DI, logs (EventIds 13650-13699), metrics and tests (1b); the contract base and type map property test (1c).
KEY RULES: Register the EventId range first and re-check docs/plans and open plan branches; reject unmapped types; length-prefixed composite key with the reserved default segment; fail closed on missing tenant; Either results; never log bodies or header values.
REFERENCE FILES: src/Encina.Messaging/Inbox/InboxOrchestrator.cs, src/Encina/Identity/IRequestContextScopeFactory.cs, src/Encina/Abstractions/MultiTenancyMarker.cs.
```

</details>

### Phase 2: NServiceBus format (pull request 3, 14 files)

<details>
<summary>Tasks</summary>

1. Record the verification of the wire format and headers in the pull request.
2. `Encina.Interop.NServiceBus.csproj` (references `Encina.Interop`, `RabbitMQ.Client`), `NServiceBusHeaders.cs`, `NServiceBusHeaderMapper.cs` (to and from `InboundForeignMessage`), `NServiceBusJsonBodySerializer.cs`, `NServiceBusInteropOptions.cs` (endpoint name, reply allow list, tenant rule, type map hooks), `README.md`, 2 PublicAPI files, manifest, `Encina.slnx`, `UnitTests.csproj` and `GuardTests.csproj`, unit and guard files.

Targets: mapper unit 95, guard 50; body serializer unit 95, guard 50; options unit 100, guard 60; header names 0 (constants).

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: The NServiceBus RabbitMQ wire format is external; verify it against the Particular documentation before coding.
TASK: Implement header names, mapper, JSON body serializer and options with tests.
KEY RULES: No reference to NServiceBus packages (Design Choice 2); unknown content types are InvalidRequest; no ids or bodies in logs.
REFERENCE FILES: src/Encina.Interop/, src/Encina.RabbitMQ/RabbitMQMessagePublisher.cs.
```

</details>

### Phase 3: Publishing (pull request 4, 13 files)

<details>
<summary>Tasks</summary>

1. `INServiceBusPublisher.cs` and `NServiceBusPublisher.cs` (signatures above) on its own confirmed channel from the RabbitMQ `IConnection` (Design Choices 11, 12 and 15).
2. `ServiceCollectionExtensions.cs` (`AddEncinaNServiceBusInterop`, start-up validation).
3. `Diagnostics/NServiceBusInteropLog.cs` (13850 published, 13851 publish failed, 13852 reply refused) and `EventIdRanges.cs` (`InteropNServiceBus = (13850, 13899)`), `src/Encina/PublicAPI.Unshipped.txt`, registry row (`docs-writer`), `AssemblyRanges` map.
4. The package PublicAPI, manifest, unit publisher, unit DI (`ValidateOnBuild`, `ValidateScopes`), guard (13 files).

Targets: publisher unit 95, guard 40; extensions unit 95, guard 60.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: IRabbitMQMessagePublisher takes no headers; interop publishes on its own channel.
TASK: Implement the NServiceBus publisher and registration with tests.
KEY RULES: Confirmed publish; Left on nack, and on return where Design Choice 15 says mandatory; TimeProvider for NServiceBus.TimeSent; async only; cancellation propagates; EventIds 13850-13852.
REFERENCE FILES: src/Encina.RabbitMQ/ServiceCollectionExtensions.cs, src/Encina.Interop.NServiceBus/.
```

</details>

### Phase 4: Inbound processing and contract (pull request 5, 11 files)

<details>
<summary>Tasks</summary>

1. `NServiceBusInboundProcessor.cs`: headers and body in, `InteropMessageDispatcher` out, reply per Design Choices 10 and 14; returns `Either<EncinaError, Unit>` for the consumer to act on. `ServiceCollectionExtensions.cs` registers it (scoped, with `TryAdd*`).
2. The NServiceBus subclass of the contract base of 1c, `PropertyTests/Interop/NServiceBusHeaderRoundTripProperties.cs`, and the two test project references to the package.
3. Unit processor, unit DI test of the processor registration (`ValidateOnBuild`, `ValidateScopes`), guard, PublicAPI, manifest (11 files).

Targets: processor unit 95, guard 40, contract 75, property 0 on the processor; mapper gains property 70 and contract 60 with these tests.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: The dispatcher and mapper exist; the processor joins them without a queue.
TASK: Implement the inbound processor with unit, guard, contract and property tests.
KEY RULES: A Left from the dispatcher or reply is returned; reply addresses outside the allow list are refused; no loss on failure.
REFERENCE FILES: src/Encina.Interop/InteropMessageDispatcher.cs, src/Encina.Interop.NServiceBus/.
```

</details>

### Phase 5: Queue consumption and real-broker tests (pull request 6, 10 files; blocked by #1609)

<details>
<summary>Tasks</summary>

1. Verify #1609's state and its subscription and dead-letter contract; if it is not merged, stop here and leave the issue open.
2. `NServiceBusSubscription.cs` and a registration that subscribes the processor; a `Left` follows the transport's retry and dead-letter path.
3. `IntegrationTests/Interop/NServiceBus/`: RabbitMQ container with the endpoint of Design Choice 3, publish from NServiceBus to Encina and back; manifest integration targets (processor 70, publisher 75), and a health note: `RabbitMQHealthCheck` covers the broker.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: This phase requires the subscription contract of #1609.
TASK: Wire the processor to the subscription and write the end-to-end tests.
KEY RULES: Do not write a second consumer; a failure is retried or dead lettered, never acknowledged; check the licence terms before adding a test-only package.
REFERENCE FILES: the merged #1609 contract, tests/Encina.IntegrationTests/MessageBrokers/.
```

</details>

### Phase 6: Documentation and ADR (pull request 7, 6 files)

<details>
<summary>Tasks</summary>

1. `docs/messaging/interop-nservicebus.md` (migration scenarios, limitations: no saga state sharing, no delayed retry interop).
2. ADR (dependency and test approach; number assigned when the ADR pull request opens), `ROADMAP.md` (relation to the deprecated `Encina.NServiceBus` row).
3. `tests/Encina.LoadTests/Interop/NServiceBus.md`, `tests/Encina.BenchmarkTests/Interop/NServiceBus.md`.
4. `changelog.d/261-nservicebus-interop.added.md`, `docs/INVENTORY.md`. The deferred integrations are #4875.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT: Implementation is complete or Phase 5 is recorded as blocked.
TASK: Write the guide, ADR, ROADMAP update, justification files, changelog fragment and inventory entry.
KEY RULES: English; external licence statements are phrased as verified facts only after verification; docs by docs-writer.
REFERENCE FILES: ROADMAP.md, changelog.d/README.md.
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Relevance | State |
|--------|-----------|-------|
| NServiceBus message headers documentation (Particular) | Header names and meanings | To be verified |
| NServiceBus RabbitMQ transport documentation | Wire format and topology | To be verified |
| NServiceBus licence terms | CI use and dependency | To be verified |
| EIP Messaging Bridge | Pattern | Background |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `InboxOrchestrator` | `src/Encina.Messaging/Inbox/` | Exactly-once processing |
| `IRequestContextScopeFactory` | `src/Encina/Identity/` | Identity and tenant of a dispatch |
| RabbitMQ `IConnection` registration | `src/Encina.RabbitMQ/ServiceCollectionExtensions.cs` | Interop channel |
| `ICloudEventSerializer` | planned by #260 | Not needed here; #884 order only |

### Event ID Allocation

Per #4790 (decided), the 12200-12999 tail is filled first; it has no free 50-id slot, so this plan takes the next free one.

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Interop` (new) | 13650-13699, ids 13650-13653 | A full 50-id slot; no 50-id slot of the 12200-12999 tail is free |
| `Encina.Interop.NServiceBus` (new) | 13850-13899, ids 13850-13852 | Next free slot: 13750-13799 is #127's and 13800-13849 is claimed by the plan of #130; verified free on 2026-12-07 in `docs/plans` of `origin/main` and the open `docs/plan-*` heads |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| `Encina.Interop` | 12 | Shared with #262 |
| `Encina.Interop.NServiceBus` | 16 | Format, publisher, processor |
| PublicAPI, manifests, solution | 10 | Both packages |
| Tests | 24 | Unit, guard, contract, property, integration |
| Documentation and changelog | 6 | Phase 6 |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Complete implementation prompt</strong></summary>

```text
PROJECT CONTEXT: Encina has no interop packages; RabbitMQ is publish-only until #1609.
IMPLEMENTATION OVERVIEW: PR1a-1c Encina.Interop (type map, dispatcher over the inbox and identity scope, EventIds 13650-13699, contract base); PR3 NServiceBus format; PR4 confirmed publisher (13850-13899); PR5 inbound processor; PR6 queue wiring and end-to-end tests after #1609; PR7 docs and ADR.
KEY PATTERNS: explicit type map; fail closed on tenant; length-prefixed inbox key; no NServiceBus dependency; Either results; no bodies in logs; ADR-054 D4.
REFERENCE FILES: src/Encina.Messaging/Inbox/, src/Encina/Identity/, src/Encina.RabbitMQ/.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Nothing is read repeatedly |
| 2 | OpenTelemetry | ✅ | `encina.interop.messages` counter; spans with #725 and trace headers when #132 lands |
| 3 | Structured Logging | ✅ | 13650-13653 and 13850-13852, error codes only |
| 4 | Health Checks | ❌ | Changed from "Deferred" in the issue to not applicable: the existing RabbitMQ health check covers the only dependency, and an endpoint cannot be probed through the broker |
| 5 | Validation | ✅ | Required headers, content type and type map are validated before dispatch |
| 6 | Resilience | ✅ | Confirmed publish; retry and dead letter come from the consumer of #1609; publisher retry is #742 |
| 7 | Distributed Locks | ❌ | The broker delivers; no shared state |
| 8 | Transactions | ⏭️ | Publishing through the outbox needs a foreign-format outbox adapter (#4875, with #2385) |
| 9 | Idempotency | ✅ | Inbox with the composite key |
| 10 | Multi-Tenancy | ✅ | Tenant rule per endpoint, fail closed |
| 11 | Module Isolation | ❌ | Interop is infrastructure; modules own their handlers |
| 12 | Audit Trail | ⏭️ | Cross-bus message audit (#4875) |

---

## Prerequisites & Dependencies

- **#260 first**, per #884's dependency order. No type of #260 is required by this plan's code.
- **#1609** (open, no plan on `main`): required for Phase 5 (consumption, retry, dead letter). Until it lands, the consume criterion cannot be closed.
- **Blocking verifications**: the wire format, headers and licence terms.
- **Related**: #262 (consumer of `Encina.Interop`), #725, #742, #132, #2385, #3626 (MassTransit guide, not this one).
- **Follow-up**: #4875 (interop outbox adapter and cross-bus audit).

## Next Steps

1. The maintainer answers D1 to D11, D14 and D15 when work starts.
2. Verify the external facts.
3. Land Phases 1 to 4, then 5 after #1609, then 6.

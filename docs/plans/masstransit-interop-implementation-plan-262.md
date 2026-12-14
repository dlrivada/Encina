# Implementation Plan: MassTransit interoperability (`Encina.Interop.MassTransit`)

> **Issue**: [#262](https://github.com/dlrivada/Encina/issues/262)
> **Type**: Feature
> **Verified against**: origin/main `83944e21c` (2026-12-07)
> **Complexity**: High (6 phases, 9 pull requests of 5 to 15 files; consumption is blocked by #1609)
> **Estimated Scope**: about 1,300 lines of production code and 2,600 lines of tests
> **Family**: transport batch (#253, #258, #260, #261, #262). The shared interop pieces are **owned by the #261 plan** (`Encina.Interop`: type map, inbound model, dispatcher, interop metrics, contract base). This plan adds nothing to them. Merge order: #260, #261, then this plan (#884; this plan needs #261 Phase 1).

---

## Summary

`main` has no interop package and no MassTransit code (`ROADMAP.md` lists the older `Encina.MassTransit` as deprecated; this is a different package). The issue asks to consume MassTransit messages in Encina handlers, publish messages MassTransit can consume, map headers and metadata, preserve conversation and correlation ids, on RabbitMQ and Azure Service Bus, and to consider outbox and scheduling interop.

`Encina.RabbitMQ` and `Encina.AzureServiceBus` are publish-only (#1609, open, no plan on `main`) and neither publisher interface takes headers, so the envelope is published on its own channel or sender.

**External facts to be verified, not asserted** (before Phase 1): the MassTransit message envelope JSON (field names, content type, `urn:message:` type names), the broker topology conventions on RabbitMQ and Azure Service Bus, the fault message behaviour, and the licence of each MassTransit version (a commercial licence was announced from version 9; which versions remain open source must be checked).

**Affected packages**: `Encina.Interop` (consumed, not changed), new `Encina.Interop.MassTransit` and, under Design Choice 6 option B, `.RabbitMQ` and `.AzureServiceBus` satellites.

**Provider category**: Messaging transports (10 existing, 6 planned). Interoperability with a third party's wire format, limited by the issue to RabbitMQ and Azure Service Bus (tested with the Azure emulator, SPEC-000 DEC-009). The other transports are outside this delivery: MassTransit's behaviour on them is not part of the issue.

**How the acceptance criteria are met** (recommended options): envelope parsing and header mapping (Phase 1); publish (Phases 3 and 4); consume (Phase 2 processing, Phase 5 wiring after #1609); RabbitMQ and Azure Service Bus (Phases 3 to 5); migration documentation (Phase 6); unit and integration tests (all phases, Design Choice 5); test types and coverage (all phases).

---

## Design Choices

<details>
<summary><strong>1. Configuration surface (Dilemma D1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Flags on the transport options** (the sample, repeated for Azure Service Bus) | One call | Both transports must know about interop |
| **B) Registrations in the interop packages** (`AddEncinaMassTransitInterop...`) | Transports stay independent | Two calls |

### Chosen Option: **B** (recommended, pending the maintainer)

### Rationale

B wins with two transports, as here; A wins if the transports gain a general format extension point. It matches the recommendation of #261 Design Choice 1.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Dependency on MassTransit (Dilemma D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) No reference; Encina implements the envelope** | No licence or version coupling for users | Encina tracks the format |
| **B) Reference MassTransit packages** | Exact fidelity | Version and licence coupling reaches every user (terms to be verified) |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

A wins for migration away from MassTransit; B wins for permanent coexistence.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Outbox interop (Dilemma D3)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Separate outboxes; interop happens only on the broker** | No dependency on a foreign table schema | No atomic hand-over between the two systems' tables |
| **B) Encina reads or writes the MassTransit outbox table** | In-process migration inside one application | Tracks a third-party schema on all 10 database providers (`AGENTS.md` section 5) |

### Chosen Option: **A, separate outboxes** (recommended, pending the maintainer)

### Rationale

A wins for service-by-service migration; B wins when one application hosts both during the move.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Consumption while the transports are publish-only (Dilemma D4)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Wait for #1609 and use its subscription contract** | One consumer implementation | Phase 5 is blocked |
| **B) The interop package brings its own consumers** | Unblocked | Duplicate code, own retry and dead lettering |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

A wins if #1609 is scheduled first; B wins if migration support is needed before it. The answer should be the same as #261 Design Choice 4.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Verification against a real MassTransit endpoint (Dilemma D5)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Test-only reference to a MassTransit version whose licence allows it** | Real proof | Pins an old or licensed version; terms to be verified |
| **B) Recorded wire fixtures from a real endpoint** | No dependency | Drift goes unnoticed and the criterion changes |

### Chosen Option: **A, if the terms allow it** (recommended, pending the maintainer)

### Rationale

A wins when a version is free to use in CI; B otherwise.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Package layout (Dilemma D6)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One `Encina.Interop.MassTransit` referencing both broker clients** | The package the issue names, one install | Every user takes both clients |
| **B) Base package (envelope, processor) plus `.RabbitMQ` and `.AzureServiceBus` satellites** | Pay-for-what-you-use | Three packages |

### Chosen Option: **B** (recommended, pending the maintainer)

### Rationale

B wins when applications use one broker; A wins when simplicity of installation matters more. The criteria are met either way. Phases 3 and 4 below assume B; under A they add publishers to the base package.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. Message type names (Dilemma D7)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Explicit `urn:message:` to .NET type map from `Encina.Interop`**, with outbound `messageType` from the same map | No type loading from broker input | Every type is declared |
| **B) Derive urns from namespace and class name** | Less configuration | Renames break the contract and unknown names are guessed |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

A wins for shared brokers; B wins inside one team. It rests on #261 Design Choice 7 (the map it defines), so it stays a Dilemma.

**Class:** Dilemma

</details>

<details>
<summary><strong>8. Identity, tenant and duplicate key of an inbound message (Dilemma D8)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The dispatcher of #261 as is: service identity per endpoint, application tenant rule, composite inbox key** | One behaviour for both interops | Follows #261's pending answers |
| **B) A MassTransit-specific rule (tenant from an envelope header, key from `messageId`)** | Closer to MassTransit usage | Two behaviours; the id alone can collide across sources |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

A wins for coherence; B wins only if MassTransit estates carry the tenant in a fixed header that no application rule can express. With multi-tenancy on, a message without a tenant fails with `interop.tenant_missing` (fail closed).

**Class:** Dilemma

</details>

<details>
<summary><strong>9. Message and conversation ids on publish (Dilemma D9)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `messageId` and `conversationId` must parse as GUIDs; a non-GUID Encina id is mapped deterministically (name-based GUID)** | MassTransit consumers deduplicate on a stable id | The original id travels only in a header |
| **B) Require GUID ids and fail otherwise** | No mapping | Applications with string ids cannot publish |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

A wins when Encina ids are strings; B wins when ids are already GUIDs and a mapping would hide errors. `correlationId` follows the same rule; MassTransit's GUID typing of these fields is to be verified.

**Class:** Dilemma

</details>

<details>
<summary><strong>10. Message scheduling interop (Dilemma D10)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Out of this issue: a follow-up built on the delayed delivery contract of #253** | Matches the draft's tasks and criteria | A listed feature is postponed |
| **B) Included** | Full feature list | Depends on the design of #253, which has open choices |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

A wins when MassTransit estates schedule locally; B wins when scheduled messages cross the two systems.

**Class:** Dilemma

</details>

<details>
<summary><strong>11. Fault messages when processing fails (Dilemma D11)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) No fault message: the consumer retries and dead-letters** | One failure path | A MassTransit caller waiting for `Fault<T>` sees nothing |
| **B) Publish a MassTransit-style fault after the retries are used up** | Callers learn of the failure | Needs the fault format verified and the retry count from #1609 |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

A wins for event consumption; B wins for request and response estates. The fault content, if B, never contains `EncinaError.Message` or exception text.

**Class:** Dilemma

</details>

<details>
<summary><strong>12. When a publish reports success</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Confirmed publish (RabbitMQ publisher confirms; Azure Service Bus send completion); failure is a `Left`** | Success means accepted by the broker | One channel more on RabbitMQ |
| **B) Fire and forget** | Faster | Lost messages look successful |

### Chosen Option: **A**

### Rationale

Only A never reports success for a message the broker did not accept. Whether an accepted but unroutable event is a failure is Design Choice 15.

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (errors are never swallowed) and #262 implicit choice 2

</details>

<details>
<summary><strong>13. Failures and duplicates of consumed messages</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Dispatch through the inbox; an unreadable or unmapped message fails visibly** | At-least-once with exactly-once processing | Needs an inbox store |
| **B) Acknowledge and log** | Queue never blocks | Messages disappear |

### Chosen Option: **A**

### Rationale

The issue's implicit choices 2 and 3 and the project's rules leave one option.

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (Inbox for external messages) and #262 implicit choices 2 and 3

</details>

<details>
<summary><strong>14. Broker topology owned by the publisher (Dilemma D14)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Send to the existing endpoint queue and publish to the existing message-type exchange or topic; declare nothing** | No topology changes in a live estate | A missing entity is a failed publish |
| **B) Declare the exchanges, topics and bindings MassTransit conventions expect** | Works on an empty broker | Encina must copy the conventions exactly (to be verified), and on Azure Service Bus needs manage rights |

### Chosen Option: **A, declare nothing** (recommended, pending the maintainer)

### Rationale

A wins when MassTransit endpoints already exist (the migration case); B wins when Encina starts first. It should match the answer to the same question in #261 Design Choice 11.

**Class:** Dilemma

</details>

<details>
<summary><strong>15. An accepted publish that nothing receives (Dilemma D15)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) RabbitMQ `mandatory` for commands and events; a returned message is a `Left`** | A missing binding is noticed | An event with no consumer, which publish and subscribe allows, is an error |
| **B) `mandatory` for sends to an endpoint queue only** | Matches the two delivery meanings | A wrong event binding is silent |

### Chosen Option: **B, commands only** (recommended, pending the maintainer)

### Rationale

B wins for events with optional consumers; A wins when every event must be consumed during a migration. Azure Service Bus has no return concept: a topic with no subscription accepts the message. It should match #261 Design Choice 15.

**Class:** Dilemma

</details>

---

## Implementation Phases

Order: merge order of the family is #260, #261, then this plan. #261 Phase 1 (its pull requests 1a to 1c, which include `InteropInboundContractTestBase`) first; then 1, 2, 3 and 4 (3 and 4 in either order), 5 after #1609, 6 last. The errors are those of `InteropErrorCodes` (#261); nothing new is added to it. Coverage manifests are new for every package of this plan.

**Public surface and constructors**

| Type | Constructor dependencies | Main signature |
|------|--------------------------|----------------|
| `IMassTransitPublisher` | implemented by the two broker publishers | `SendAsync<T>(T command, Uri destination, string? messageId, CancellationToken)`, `PublishAsync<T>(T @event, string? messageId, CancellationToken)`, both `ValueTask<Either<EncinaError, Unit>>` |
| `RabbitMqMassTransitPublisher` (singleton, own channel) | RabbitMQ `IConnection`, `MassTransitEnvelopeSerializer`, `IInteropTypeMap`, `IOptions<MassTransitInteropOptions>`, `ILogger<RabbitMqMassTransitPublisher>`, `TimeProvider? timeProvider = null` | the interface |
| `ServiceBusMassTransitPublisher` (singleton) | `ServiceBusClient`, serializer, type map, options, logger, `TimeProvider?` | the interface |
| `MassTransitInboundProcessor` (scoped) | `MassTransitEnvelopeSerializer`, `MassTransitHeaderMapper`, `InteropMessageDispatcher`, `IOptions<MassTransitInteropOptions>`, `ILogger<MassTransitInboundProcessor>` | `ValueTask<Either<EncinaError, Unit>> ProcessAsync(ReadOnlyMemory<byte> envelope, CancellationToken)` |

### Phase 1: Envelope, mapping and options (pull request 1, 15 files)

<details>
<summary>Tasks</summary>

1. Record the verification of the envelope and type names in the pull request.
2. `Encina.Interop.MassTransit.csproj` (references `Encina.Interop`), `MassTransitEnvelope.cs`, `MassTransitEnvelopeSerializer.cs` (`System.Text.Json`), `MassTransitHeaderMapper.cs` (to `InboundForeignMessage` and back: message, conversation, correlation ids, addresses, headers), `IMassTransitPublisher.cs`, `MassTransitInteropOptions.cs` (endpoint, tenant rule, type map hooks).
3. `README.md`, 2 PublicAPI files, `.github/coverage-manifest/Encina.Interop.MassTransit.json`, `Encina.slnx`, `UnitTests.csproj`, `GuardTests.csproj`, unit and guard files (15 files in all).

Targets: serializer unit 95, guard 50; mapper unit 95, guard 50; options unit 100, guard 60; envelope record unit 90, guard 0 (no checks), interface 0.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: The MassTransit envelope is external; verify it against the MassTransit documentation before coding. Encina.Interop (#261) already provides the inbound model.
TASK: Create the base package with envelope, serializer, mapper, publisher interface and options, with tests.
KEY RULES: No MassTransit reference (Design Choice 2); GUID mapping per Design Choice 9 is deterministic; unknown content is rejected; no ids or bodies in logs.
REFERENCE FILES: src/Encina.Interop/ (added by #261), docs/plans for the family.
```

</details>

### Phase 2: Inbound processing (pull requests 2a and 2b: 12 and 5 files)

<details>
<summary>Tasks</summary>

1. 2a (12 files): `MassTransitInboundProcessor.cs` (signature above), `ServiceCollectionExtensions.cs` (`TryAdd*`, start-up validation), `Diagnostics/MassTransitInteropLog.cs` (13700 message read, 13701 envelope rejected), `EventIdRanges.cs` (`InteropMassTransit = (13700, 13749)`), `src/Encina/PublicAPI.Unshipped.txt`, registry row (`docs-writer`), `EncinaEventIdAllocationTests.cs`, the package PublicAPI, manifest, unit processor test, unit DI test (`ValidateOnBuild`, `ValidateScopes`), guard.
2. 2b (5 files): `ContractTests.csproj` and `PropertyTests.csproj` references, the contract subclass of `InteropInboundContractTestBase` (#261 pull request 1c), an envelope round-trip property file, and the manifest edit that adds the contract and property targets.

Targets: processor unit 95, guard 40 (2a), contract 75 (2b); serializer and mapper gain contract 60 and property 70 in 2b with their tests.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: The shared dispatcher exists; add the MassTransit inbound adapter.
TASK: Implement the processor, DI, logs (13700-13701) and unit and guard tests (2a); then the contract and property tests (2b).
KEY RULES: Register the range first and re-check docs/plans and open plan branches; a Left is returned, never swallowed; subclass the shared contract base.
REFERENCE FILES: src/Encina.Interop/InteropMessageDispatcher.cs, src/Encina.Interop.MassTransit/.
```

</details>

### Phase 3: RabbitMQ publisher (pull requests 3a and 3b: 11 and 11 files)

<details>
<summary>Tasks</summary>

1. 3a (11 files): `Encina.Interop.MassTransit.RabbitMQ.csproj`, `RabbitMqMassTransitPublisher.cs` (own confirmed channel; send to endpoint queue and publish to the message-type exchange per Design Choices 14 and 15), `README.md`, 2 PublicAPI files, manifest, `Encina.slnx`, `UnitTests.csproj`, `GuardTests.csproj`, unit and guard publisher tests.
2. 3b (11 files): `ServiceCollectionExtensions.cs`, `Diagnostics/Log.cs` (13900 published, 13901 publish failed), the publisher edit that calls it, `EventIdRanges.cs` (`InteropMassTransitRabbitMQ = (13900, 13949)`), `src/Encina/PublicAPI.Unshipped.txt`, registry row, `EncinaEventIdAllocationTests.cs`, package PublicAPI, manifest, unit DI test (`ValidateOnBuild`, `ValidateScopes`), guard of the extensions.

Targets: publisher unit 95, guard 40 (3a); extensions unit 95, guard 60 (3b).

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: MassTransit topology on RabbitMQ is external; verify it first.
TASK: Implement the confirmed publisher and registration with tests.
KEY RULES: Topology per Design Choice 14; Left on nack, and on return where Design Choice 15 says mandatory; TimeProvider for sentTime; EventIds 13900-13901.
REFERENCE FILES: src/Encina.RabbitMQ/ServiceCollectionExtensions.cs.
```

</details>

### Phase 4: Azure Service Bus publisher (pull requests 4a and 4b: 11 and 11 files)

<details>
<summary>Tasks</summary>

1. Same two pull requests as Phase 3 on `ServiceBusClient`. 4a: project, `ServiceBusMassTransitPublisher.cs` (queue send and topic publish per Design Choice 14), `README.md`, 2 PublicAPI files, manifest, `Encina.slnx`, both test project references, unit and guard publisher tests (11 files).
2. 4b: registration, `Diagnostics/Log.cs` (13950 published, 13951 publish failed), the publisher edit, `EventIdRanges.cs` (`InteropMassTransitAzureServiceBus = (13950, 13999)`), `src/Encina/PublicAPI.Unshipped.txt`, registry row, allocation test, package PublicAPI, manifest, unit DI test, guard of the extensions (11 files).

Targets: as Phase 3.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: MassTransit topology on Azure Service Bus is external; verify it first.
TASK: Implement the publisher and registration with tests.
KEY RULES: Send completion decides success; no connection strings in logs; EventIds 13950-13951.
REFERENCE FILES: src/Encina.AzureServiceBus/AzureServiceBusMessagePublisher.cs.
```

</details>

### Phase 5: Consumption and end-to-end tests (pull request 5, 12 files; blocked by #1609)

<details>
<summary>Tasks</summary>

1. Verify #1609's state and its subscription and dead-letter contract; if it is not merged, stop and leave the issue open.
2. Subscriptions on both brokers that call the processor; a `Left` follows the transport's retry and dead-letter path.
3. `IntegrationTests/Interop/MassTransit/`: RabbitMQ container and Azure Service Bus emulator with the endpoint of Design Choice 5, both directions; manifest integration targets (processor 70, publishers 75). The emulator's support for the needed topology is verified first and any skip is recorded in the manifest justification.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: Requires the subscription contract of #1609.
TASK: Wire the processor to RabbitMQ and Azure Service Bus and write the end-to-end tests.
KEY RULES: Do not write a second consumer; never acknowledge a failure; shared collection fixtures; check the licence before a test-only package.
REFERENCE FILES: the merged #1609 contract, tests/Encina.IntegrationTests/MessageBrokers/.
```

</details>

### Phase 6: Documentation and ADR (pull request 6, 7 files)

<details>
<summary>Tasks</summary>

1. `docs/messaging/interop-masstransit.md` (configuration, coexistence); the migration how-to is #3626 and is linked, not repeated.
2. ADR (dependency and outbox choices; number assigned when the ADR pull request opens), `ROADMAP.md` (relation to the deprecated `Encina.MassTransit` row).
3. `tests/Encina.LoadTests/Interop/MassTransit.md`, `tests/Encina.BenchmarkTests/Interop/MassTransit.md`.
4. `changelog.d/262-masstransit-interop.added.md`, `docs/INVENTORY.md`. Scheduling interop and the other interop deferrals are #4875.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT: Implementation is complete or Phase 5 is recorded as blocked.
TASK: Write the guide, ADR, ROADMAP update, justification files, changelog fragment and inventory entry.
KEY RULES: English; licence statements only after verification; docs by docs-writer.
REFERENCE FILES: ROADMAP.md, changelog.d/README.md.
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Relevance | State |
|--------|-----------|-------|
| MassTransit message envelope documentation | Field names, content type, urns | To be verified |
| MassTransit broker topology (RabbitMQ, Azure Service Bus) | Destinations | To be verified |
| MassTransit licensing announcement | Version 9 licence | To be verified |
| EIP Messaging Bridge | Pattern | Background |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `Encina.Interop` | planned by #261 | Dispatcher, type map, metrics, contract base |
| RabbitMQ `IConnection`, `ServiceBusClient` registrations | `src/Encina.RabbitMQ/`, `src/Encina.AzureServiceBus/` | Publish channel and sender |
| `InboxOrchestrator` | `src/Encina.Messaging/Inbox/` | Through the #261 dispatcher |
| Delayed delivery contract | planned by #253 | Scheduling follow-up only |

### Event ID Allocation

Per #4790 (decided), the 12200-12999 tail is filled first; it has no free 50-id slot, so this plan takes the next free one.

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Interop.MassTransit` (new) | 13700-13749, ids 13700-13701 | No 50-id slot of the 12200-12999 tail is free; verified free on 2026-12-07 |
| `Encina.Interop.MassTransit.RabbitMQ` (new) | 13900-13949, ids 13900-13901 | 13750-13799 is #127's, 13800-13849 is claimed by the plan of #130, 13850-13899 is #261's |
| `Encina.Interop.MassTransit.AzureServiceBus` (new) | 13950-13999, ids 13950-13951 | Verified free on 2026-12-07 in `docs/plans` of `origin/main` and the open `docs/plan-*` heads |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Base package | 14 | Envelope, mapper, processor |
| Satellite publishers | 14 | Two packages |
| PublicAPI, manifests, solution, registry | 18 | Three packages |
| Tests | 28 | Unit, guard, contract, property, integration |
| Documentation and changelog | 7 | Phase 6 |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Complete implementation prompt</strong></summary>

```text
PROJECT CONTEXT: Encina.Interop (from #261) provides the inbound pipeline; MassTransit's wire format is external and verified first.
IMPLEMENTATION OVERVIEW: PR1 envelope and mapping; PR2a-2b inbound processor (13700-13749) and its contract and property tests; PR3a-3b RabbitMQ publisher (13900-13949); PR4a-4b Azure Service Bus publisher (13950-13999); PR5 subscriptions and end-to-end tests after #1609; PR6 docs and ADR.
KEY PATTERNS: no MassTransit dependency; explicit type map; fail closed on tenant; confirmed publish; Either results; no bodies in logs; ADR-054 D4; coverage targets with their tests.
REFERENCE FILES: src/Encina.Interop/, src/Encina.RabbitMQ/, src/Encina.AzureServiceBus/.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Nothing is read repeatedly |
| 2 | OpenTelemetry | ✅ | The `encina.interop.messages` counter of #261 with a `masstransit` source tag; spans with #725 and #132 |
| 3 | Structured Logging | ✅ | 13700-13701, 13900-13901, 13950-13951; error codes only |
| 4 | Health Checks | ❌ | Changed from "Deferred" in the issue to not applicable: the existing broker health checks cover the dependencies, and an endpoint cannot be probed through the broker |
| 5 | Validation | ✅ | Envelope, content type and type map validated before dispatch |
| 6 | Resilience | ✅ | Confirmed publish; consumer retry and dead letter from #1609; publisher retry is #742 |
| 7 | Distributed Locks | ❌ | The broker delivers; no shared state |
| 8 | Transactions | ⏭️ | Outbox interop is Design Choice 3; a foreign-format outbox adapter is #4875 |
| 9 | Idempotency | ✅ | Inbox with the composite key of #261 |
| 10 | Multi-Tenancy | ✅ | Tenant rule per endpoint, fail closed |
| 11 | Module Isolation | ❌ | Interop is infrastructure; modules own their handlers |
| 12 | Audit Trail | ⏭️ | Cross-bus audit, #4875 (shared with #261) |

---

## Prerequisites & Dependencies

- **#260 first**, per #884's dependency order. No #260 type is required by this plan's code.
- **#261 Phase 1** (pull requests 1a to 1c: `Encina.Interop` and its contract base) before Phase 2a and Phase 2b (Phase 2a needs the dispatcher of 1b), and 1a before Phase 1.
- **#1609** (open, no plan on `main`): required for Phase 5; until then the consume criterion cannot be closed.
- **Blocking verifications**: envelope, topology and licence.
- **Related**: #253 (scheduling follow-up), #3626 (migration guide), #742, #725, #132, #2385.
- **Follow-up**: #4875 (MassTransit scheduling interop, interop outbox adapter and audit, shared with #261).

## Next Steps

1. The maintainer answers D1 to D11, D14 and D15 when work starts; D1, D4, D8, D14 and D15 should match #261.
2. Verify the external facts.
3. Land #261 Phase 1, then Phases 1 to 4, 5 after #1609, then 6.

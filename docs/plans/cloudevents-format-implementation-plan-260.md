# Implementation Plan: CloudEvents 1.0 format support for the message transports

> **Issue**: [#260](https://github.com/dlrivada/Encina/issues/260)
> **Type**: Feature
> **Verified against**: origin/main `83944e21c` (2026-12-07)
> **Complexity**: High (7 phases, 11 pull requests of 7 to 15 files)
> **Estimated Scope**: about 1,300 lines of production code and 2,600 lines of tests
> **Family**: transport batch (#253, #258, #260, #261, #262). This plan owns the CloudEvents model and formatter; #261 and #262 come after it in the order of #884 and use the shared interop pieces decided in their own plans.

---

## Summary

`main` has no CloudEvents code in the library packages (`Encina.Cdc.Debezium` reads Debezium's own format). Three merged plans handle CloudEvents on their own, none creating the abstraction of this issue:

| Plan | What it does | Reuse here |
|------|--------------|------------|
| #310 Design Choice 9 | `Encina.EventMesh.CloudEvents` maps `MeshEvent` to CloudEvents structured JSON with `CloudNative.CloudEvents` and its `SystemTextJson` formatter, library types internal | Same library and version pins; its mapper can delegate to this serializer (Design Choice 5) |
| #238 Design Choice 4 | `CloudNative.CloudEvents` behind an internal formatter for the EventBridge `Detail`; its attribute mapping is the table of this issue | The same attribute mapping |
| #242 Design Choice 7 | Dapr's native wrapping: attributes set through `PublishOptions`, envelope read from the delivery | Dapr keeps its envelope; only the mapping rules are shared |

**Affected packages**: `Encina.Messaging` (abstractions), a new `Encina.CloudEvents` (Design Choice 2), `Encina.RabbitMQ`, `Encina.AzureServiceBus`, `Encina.Kafka`, `Encina.NATS`, `Encina.MQTT`, `Encina.Redis.PubSub`, `Encina.AmazonSQS`.

**Provider category**: Messaging transports (10 existing, 6 planned; `AGENTS.md` section 5). Seven publishers wrap on publish; MQTT and Redis Pub/Sub also unwrap on receive; RabbitMQ, Kafka, NATS, Azure Service Bus and SQS are publish-only (#1609), so unwrapping there arrives with #1609. InMemory passes objects with no wire bytes, and gRPC and GraphQL are request bridges, not publishers: not applicable. Planned transports adopt it when they land (#4870).

**Attribute mapping** (from the issue, with the open points marked): `id` = the publisher's message id; `source` = a required option; `type` = Design Choice 9; `time` = `TimeProvider.GetUtcNow()`; correlation id = Design Choice 8; trace context = the `traceparent`/`tracestate` extensions (ADR-054, through the propagator of #132); tenant and module = Design Choice 7.

**How the acceptance criteria are met** (recommended options): `ICloudEvent`, `CloudEvent<T>`, `ICloudEventFactory` (Phase 1 and 2); CloudEvents 1.0 compliance (Phase 2, contract tests against the SDK formatter); binary and structured modes (Phase 2); extension attributes (Phases 1 and 2); "works with all transports" (Phases 4 to 6, with the three exclusions above); tests, documentation, coverage (Phases 1 to 7).

---

## Design Choices

<details>
<summary><strong>1. Event model and library (Dilemma D1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Encina's own `ICloudEvent` and `CloudEvent<T>`, spec rules written by hand** | `Either` results; no third-party dependency | Spec details maintained by Encina |
| **B) Expose a mapper over `CloudNative.CloudEvents` only** | Maintained compliance | The types of the acceptance criteria are not created |
| **C) Encina types in public, `CloudNative.CloudEvents` (CNCF, Apache-2.0) internally** | Criteria met and compliance maintained; one library with #238 and #310 | A mapping layer to maintain |

### Chosen Option: **C, Encina types over the CNCF library** (recommended, pending the maintainer)

### Rationale

C wins when both a stable Encina surface and maintained spec rules matter; A wins when no third-party dependency is wanted; B wins when compliance matters more than owning the model (it drops two acceptance criteria).

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Package placement (Dilemma D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Everything in `Encina.Messaging`** | Automatic wrapping beside outbox and inbox | Every messaging user takes the CloudEvents dependency |
| **B) Abstractions in `Encina.Messaging`, implementation in a new opt-in `Encina.CloudEvents`** | Pay-for-what-you-use; transports depend only on abstractions | One more package |

### Chosen Option: **B, abstractions plus opt-in package** (recommended, pending the maintainer)

### Rationale

B wins with D1 option C or B (a library dependency); A wins with D1 option A, where there is no dependency to isolate.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Default content mode (Dilemma D3)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Structured** | Works on every transport, including text-only ones | Larger payload; broker filters cannot read attributes |
| **B) Binary where the transport has headers, structured elsewhere** | Payload stays the raw data | Behaviour differs per transport |

### Chosen Option: **A, structured by default, binary selectable** (recommended, pending the maintainer)

### Rationale

A wins for portability; B wins when non-CloudEvents consumers read the body. Both modes ship in either case.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Avro (Dilemma D4)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) JSON here; Avro with the schema serializers of #259** | No schema or Avro dependency now | The feature list is delivered in two steps |
| **B) JSON and Avro together** | Full list | New dependency and schema handling in this issue |

### Chosen Option: **A, JSON now** (recommended, pending the maintainer)

### Rationale

A wins when JSON covers current needs; B wins for Kafka-centric users. No acceptance criterion names Avro.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Relationship with the formatters of #238, #310 and #242 (Dilemma D5)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) This plan is the single model: #238 and #310 consume `ICloudEventSerializer` (their public surfaces unchanged); #242 keeps Dapr's envelope and only shares the mapping rules** | One CloudEvents implementation | Those packages gain a dependency; rework if they land first |
| **B) They stay independent and this issue covers the other transports only** | No rework | Up to three mappings that can drift |

### Chosen Option: **A, single model** (recommended, pending the maintainer)

### Rationale

A wins when #260 is implemented early (the order of #884 puts it before #261, #262, #309 and #310); B wins when those packages ship first. Under A the change to them is #4870; their plans are not edited here.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Result shape of event creation and serialization</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Either<EncinaError, T>`; `Deserialize` never returns null** | An invalid event is a visible failure | Differs from the sketch's signatures |
| **B) The sketch's `byte[]` and nullable results** | Shorter | Silent failure paths, against ADR-001 |

### Chosen Option: **A**

### Rationale

Only A satisfies the project's rule, whichever model Design Choice 1 picks. Errors: `cloudevents.invalid_event` is `Validation` (ADR-062 R3), `cloudevents.serialization_failed` is `Internal` (R4), `cloudevents.source_required` is `Internal` (R1 configuration).

**Class:** Settled
**Settled by:** ADR-001, ADR-062 (R1, R3, R4), `AGENTS.md` section 3, and the #260 implicit choice 3

</details>

<details>
<summary><strong>7. Extension names for tenant and module (Dilemma D7)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `encinatenantid` and `encinamoduleid`, taken from the constants of #4543** (`TransportContextHeaders`) | One name on every carrier; valid CloudEvents extension names | Depends on the pending choice of that plan |
| **B) Names owned by this plan, such as `encinatenant`** | Independent | Two names for one value |

### Chosen Option: **A, the #4543 names** (recommended, pending the maintainer)

### Rationale

A wins when #4543's header contract lands first or its choice is accepted; B wins if #4543 is rejected or rescoped. This row is a Dilemma because #4543's own Design Choice 2 is pending; if #4543 has not landed, Phase 1 declares the two constants with the same values and #4543 reuses them. A tenant attribute is written only when multi-tenancy is on and the context carries a tenant (ADR-054 D4 for telemetry; the same rule for the envelope).

**Class:** Dilemma

</details>

<details>
<summary><strong>8. Carrying the correlation id (Dilemma D8)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `subject`, as the issue's mapping table and the #238 plan** | Consistent with the merged plan | `subject` means the thing the event is about, so it is lost for that use |
| **B) A `encinacorrelationid` extension, leaving `subject` to the application** | Faithful to the spec's meaning | Differs from #238 and the issue table |

### Chosen Option: **A, `subject`** (recommended, pending the maintainer)

### Rationale

A wins for consistency with the issue and #238; B wins for consumers that filter on `subject` as the entity.

**Class:** Dilemma

</details>

<details>
<summary><strong>9. The `type` attribute (Dilemma D9)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A `[CloudEventType("com.example.order.created")]` attribute, falling back to the notification's full type name** | Stable names across refactors where declared | A second naming mechanism |
| **B) Always the type name** | Nothing to declare | Renaming a class breaks consumers; leaks namespaces |

### Chosen Option: **A, attribute with fallback** (recommended, pending the maintainer)

### Rationale

A wins when events cross teams; B wins for one-team systems.

**Class:** Dilemma

</details>

<details>
<summary><strong>10. How notifications are wrapped (Dilemma D10)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Registering `AddEncinaCloudEvents` makes every publisher wrap, through an optional `ICloudEventTransportFormatter` constructor dependency** | The "automatic wrapping" feature; no call-site change | Every message on those publishers becomes a CloudEvent |
| **B) Explicit: the application creates and serializes events and publishes the bytes itself** | No hidden behaviour | Publishers take typed messages, so bytes cannot be sent as they are today; the feature is not delivered |
| **C) A, plus a per-message opt-out attribute** | Mixed topics possible | One more rule |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

A wins when a service speaks one format; C wins when one service publishes both. Under all options a wrapping failure is a `Left` and nothing is sent.

**Class:** Dilemma

</details>

<details>
<summary><strong>11. Carriers without an official protocol binding (Dilemma D11)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) SQS, SNS and Redis Pub/Sub use structured mode only, whatever the configured mode** | Spec-conformant JSON, no invented names | Binary mode is not available there |
| **B) Binary mode with `ce-` prefixed message attributes (SQS, SNS) or wrapper fields (Redis)** | Same modes everywhere | Names no specification defines; SQS allows 10 attributes |

### Chosen Option: **A, structured only** (recommended, pending the maintainer)

### Rationale

A wins for interoperability with unknown consumers; B wins when filtering by attributes in SNS matters. A binary configuration on these transports fails at start-up, never silently changes the mode. Mechanism: each transport registration adds an instance of the shared record `CloudEventCarrier` (`Transport`, `SupportsBinary`) with `AddSingleton` (not `TryAddEnumerable`, which deduplicates by implementation type and would keep only the first transport's instance), and `AddEncinaCloudEvents` validates the configured mode against all registered descriptors at start-up, in any registration order, tolerating duplicates of one transport.

**Class:** Dilemma

</details>

<details>
<summary><strong>12. Order with payload compression (Dilemma D12)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Build the CloudEvent first, then compress the bytes (structured) or the data (binary) with the codec of #258 and mark `content-encoding`** | Spec attributes describe the real data | A consumer must decompress before parsing |
| **B) Refuse to combine the two** | No interplay | Large events cannot be compressed |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

A wins when payloads are large; B wins when third-party CloudEvents consumers cannot decompress. It only applies once #258 is implemented. This plan owns the combination and its test (pull request 6d); the #258 plan only provides the codec.

**Class:** Dilemma

</details>

<details>
<summary><strong>13. Constraint of the data type (Dilemma D13)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `where T : class`**, as the transport publishers use | Any published message type can be wrapped | Wraps requests as well as notifications |
| **B) `where T : INotification`**, as the issue's sketch | CloudEvents describe events, which are notifications | Commands sent through the same publishers cannot be wrapped, so automatic wrapping (Design Choice 10 A) would skip or fail them |

### Chosen Option: **A, `class`** (recommended, pending the maintainer)

### Rationale

A wins when the publishers carry commands too; B wins when only events should ever take the CloudEvents form.

**Class:** Dilemma

</details>

---

## Implementation Phases

Order: 1, 2, 3 (3a then 3b), then 4, 5 and 6a to 6c in any order, 6d after #258 and after those, 7 last. `Encina.Messaging` public API and manifest are edited only in Phase 1. The transport packages have no `PublicAPI` files and no README. #252, #253 and #258 edit the same publishers: rebase on whichever lands first. Settled rules in every phase: unreadable or invalid events fail the delivery or publish (`AGENTS.md` section 3); no `Message` text in logs; protocol bindings are followed where one exists (verify the AMQP, Kafka, NATS and MQTT CloudEvents bindings, attribute prefixes included, before Phase 4).

### Phase 1: Abstractions (pull request 1, 14 files)

<details>
<summary>Tasks</summary>

1. `src/Encina.Messaging/CloudEvents/ICloudEvent.cs` and `CloudEvent.cs` (`record CloudEvent<T>`: `SpecVersion` "1.0", `Id`, `Source` (`Uri`), `Type`, `Time`, `DataContentType`, `Subject`, `Data`, `Extensions`; extension names validated as lowercase letters and digits).
2. `ICloudEventFactory.cs` (`Either<EncinaError, CloudEvent<T>> Create<T>(T data, string? messageId = null)`, constraint per Design Choice 13), `ICloudEventSerializer.cs` (`Serialize`, `Deserialize` returning `Either`) and `CloudEventCarrier.cs` (sealed record, Design Choice 11; unit 100 and guard 80, with the empty-name case in the Phase 1 guard file).
3. `ICloudEventTransportFormatter.cs`: for a given transport binding, returns body bytes, content type and headers; and reads them back.
4. `CloudEventErrorCodes.cs`, `CloudEventAttributeNames.cs`.
5. PublicAPI (through `mechanical-fixer`), `.github/coverage-manifest/Encina.Messaging.json`.
6. Tests: unit, guard, contract base `CloudEventSerializerContractTestBase`, property `CloudEventValidationProperties` (invalid extension names rejected).

Targets: `CloudEvent.cs` unit 95, guard 60 (guard tests: empty id, source, type), property 70; interfaces and constant files 0.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina has no CloudEvents model; transports need one behind abstractions in Encina.Messaging.
TASK: Add the model, factory, serializer, transport formatter interfaces, error codes and attribute names, with unit, guard, contract and property tests.
KEY RULES: CloudEvents 1.0; Either results; TimeProvider only; extension names lowercase letters and digits; no third-party dependency in this package.
REFERENCE FILES: docs/plans/amazon-eventbridge-implementation-plan-238.md (attribute mapping), docs/architecture/adr/062-error-category-contract.md.
```

</details>

### Phase 2: `Encina.CloudEvents` package (pull request 2, 15 files)

<details>
<summary>Tasks</summary>

1. `src/Encina.CloudEvents/Encina.CloudEvents.csproj` (`CloudNative.CloudEvents`, `CloudNative.CloudEvents.SystemTextJson`, pins 2.9.0 as in #310, verify the current version), `CloudEventFactory.cs`, `JsonCloudEventSerializer.cs` (structured and binary, `System.Text.Json`), `EncinaCloudEventsOptions.cs` (`Source` required, `ContentMode`, `Serialization` JSON), `CloudEventTypeAttribute.cs`, `README.md`.
2. `Encina.slnx`, `Directory.Packages.props`, 2 PublicAPI files, `.github/coverage-manifest/Encina.CloudEvents.json`.
3. `UnitTests.csproj` and `GuardTests.csproj` references, one unit and one guard test file.

Targets: factory unit 95, guard 50; serializer unit 95, guard 40 (its contract and property targets arrive with their tests in 3a); options unit 100, guard 50; attribute guard 90 (guard test: empty name), unit 100.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Phase 1 defines the abstractions; implement them over the CNCF SDK, types kept internal.
TASK: Create Encina.CloudEvents with factory, JSON serializer (both modes), options and attribute.
KEY RULES: A missing Source fails at start-up; CNCF types never appear in public signatures; map SDK exceptions to Left without their messages.
REFERENCE FILES: src/Encina.Messaging/CloudEvents/, docs/plans/event-mesh-implementation-plan-310.md.
```

</details>

### Phase 3: Formatter, registration and observability (pull requests 3a and 3b: 10 and 12 files)

<details>
<summary>Tasks</summary>

**3a, formatter (10 files)**: `CloudEventTransportFormatter.cs` (structured `application/cloudevents+json` and binary encodings per binding; Design Choice 11), `PublicAPI.Unshipped.txt` of `Encina.CloudEvents`, manifest, `UnitTests/CloudEvents/CloudEventTransportFormatterTests.cs`, `GuardTests/CloudEvents/CloudEventTransportFormatterGuardTests.cs`, `ContractTests/CloudEvents/CloudEventTransportFormatterContractTests.cs`, `ContractTests/CloudEvents/JsonCloudEventSerializerContractTests.cs`, `PropertyTests/CloudEvents/CloudEventRoundTripProperties.cs`, and the `ContractTests.csproj` and `PropertyTests.csproj` references.

**3b, registration and observability (12 files)**: the edit of `CloudEventTransportFormatter.cs` that calls the log messages and the counter, `ServiceCollectionExtensions.cs` (`AddEncinaCloudEvents` with `TryAdd*`, start-up validation of source and of the mode against the `CloudEventCarrier` descriptors), `Diagnostics/CloudEventsLog.cs` (13600 event wrapped, 13601 wrap failed, 13602 event rejected on receive, 13603 unsupported mode for transport), `Diagnostics/CloudEventsMetrics.cs` (counter `encina.cloudevents.events`; tags `cloudevents.event_type` only if declared, `encina.cloudevents.mode`, `error.type`, tenant tag only when multi-tenancy is on, ADR-054 D4; never event ids), `EventIdRanges.cs` (`CloudEvents = (13600, 13649)`), `src/Encina/PublicAPI.Unshipped.txt`, the registry row (`docs-writer`), `EncinaEventIdAllocationTests.cs` (`AssemblyRanges`), the `Encina.CloudEvents` PublicAPI and manifest, `UnitTests/CloudEvents/CloudEventsRegistrationTests.cs` (`ValidateOnBuild`, `ValidateScopes`, mode check, including two transports registered where the second does not support binary and a binary configuration must fail in either registration order) and `GuardTests/CloudEvents/CloudEventsExtensionsGuardTests.cs`.

Targets: formatter unit 95, guard 40, contract 80, property 80; serializer gains contract 80 and property 80 with the 3a tests; extensions unit 95, guard 60; log and metrics files 0.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: The serializer exists; transports need a formatter and registration.
TASK: Pull request 3a adds the formatter with its unit, guard, contract and property tests; 3b adds DI, logs (EventIds 13600-13603), metrics and their unit and guard tests.
KEY RULES: Register CloudEvents (13600, 13649) first and re-check docs/plans and open plan branches; traceparent through the #132 propagator when present; no baggage (ADR-054 D4); DI test.
REFERENCE FILES: src/Encina/Diagnostics/EventIdRanges.cs, tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs.
```

</details>

### Phase 4: RabbitMQ and Azure Service Bus (pull request 4, 13 files)

<details>
<summary>Tasks</summary>

1. Publishers gain `ICloudEventTransportFormatter? cloudEvents = null`; all send paths use it when present. Each registration adds its `CloudEventCarrier` descriptor with `AddSingleton`.
2. Unit, guard (null formatter accepted), integration (read with the raw client and parse), the Azure Service Bus contract file, manifests (RabbitMQ publisher unit 95, guard 20; Azure Service Bus publisher unit 90, guard 15, integration 90, contract 90, none lowered). Files: 2 publishers, 2 registrations, 2 manifests, 2 unit, 2 guard, 2 integration, 1 contract (13).

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: AMQP carries CloudEvents through application properties in binary mode (verify the binding prefix).
TASK: Wrap on publish in RabbitMQ and Azure Service Bus.
KEY RULES: No change when the formatter is not registered; a failure is a Left; coverage never lowered.
REFERENCE FILES: src/Encina.RabbitMQ/RabbitMQMessagePublisher.cs, src/Encina.AzureServiceBus/AzureServiceBusMessagePublisher.cs.
```

</details>

### Phase 5: Kafka and NATS (pull request 5, 12 files)

<details>
<summary>Tasks</summary>

1. Same shape: Kafka headers per the Kafka binding (`ce_` prefix, to verify), message key unchanged; NATS headers per the NATS binding; JetStream publish included; `RequestAsync` is unchanged.
2. Each registration adds its `CloudEventCarrier` descriptor with `AddSingleton`; unit, guard, integration tests, manifests (Kafka publisher unit 95, guard 15; NATS unit 95, guard 15, integration 30). Files: 2 publishers, 2 registrations, 2 manifests, 2 unit, 2 guard, 2 integration (12).

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: Kafka and NATS are publish-only here.
TASK: Wrap on publish using the protocol bindings.
KEY RULES: Preserve MessageType and MessageId headers; verify the binding documents before writing names.
REFERENCE FILES: src/Encina.Kafka/KafkaMessagePublisher.cs, src/Encina.NATS/NATSMessagePublisher.cs.
```

</details>

### Phase 6: MQTT, Redis Pub/Sub, SQS and SNS, and compression (pull requests 6a to 6d: 8, 8, 7 and 12 files)

<details>
<summary>Tasks</summary>

1. 6a MQTT (8 files): publish wraps, both subscribers unwrap before the handler, invalid or unreadable events are not handed to the handler; publisher, registration with the carrier descriptor, manifest, unit, guard, integration, contract file, `ContractTests.csproj` reference (absent today).
2. 6b Redis Pub/Sub (8 files): the same behaviour; publisher, registration with the descriptor, `Encina.Redis.PubSub.csproj` referencing `Encina.Messaging` if #252 or #258 has not added it (the package references only `Encina` today), manifest, unit, guard, integration, contract.
3. 6c SQS and SNS (7 files): structured mode (Design Choice 11), all send paths including FIFO and batch; publisher, registration with the descriptor, manifest, unit, guard, integration, contract.
4. 6d compression combination (after #258, following the answer to #258 Design Choice 3): under its recommended option A the Encina codec is not applied to Kafka, so six publishers (RabbitMQ, Azure Service Bus, NATS, MQTT, Redis Pub/Sub, SQS and SNS) format first and then call `MessagePayloadCodec` (MQTT and Redis decompress, then unwrap), and six unit test files prove that a compressed CloudEvent round-trips and that `content-encoding` is set (12 files). Kafka then compresses natively on top of the CloudEvent. Under #258 option B, Kafka joins (14 files).
5. Manifests keep their numbers (MQTT publisher unit 85, guard 10; Redis publisher unit 70, guard 20, integration 85; SQS unit 95, guard 10, integration 85, contract 75, none lowered).

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT: MQTT and Redis are the transports with Encina subscribers.
TASK: Wrap and unwrap in MQTT (6a) and Redis (6b); wrap in SQS and SNS (6c); after #258, combine the formatter with the codec (6d).
KEY RULES: A failed unwrap never reaches the handler and is logged by code; SQS keeps its MessageType and MessageId attributes.
REFERENCE FILES: src/Encina.MQTT/MQTTMessagePublisher.cs, src/Encina.Redis.PubSub/RedisPubSubMessagePublisher.cs, src/Encina.AmazonSQS/AmazonSQSMessagePublisher.cs.
```

</details>

### Phase 7: Documentation, ADR and follow-ups (pull request 7, 7 files)

<details>
<summary>Tasks</summary>

1. `docs/messaging/cloudevents.md` (configuration guide), `docs/messaging/transports.md`.
2. ADR (event model, placement, content mode; number assigned when the ADR pull request opens).
3. `tests/Encina.BenchmarkTests/Messaging/CloudEvents.md` and `tests/Encina.LoadTests/Messaging/CloudEvents.md` (format conversion is stateless).
4. `changelog.d/260-cloudevents.added.md`, `docs/INVENTORY.md`.
5. The adoption by #238 and #310 (Design Choice 5), by the planned transports and by the #1609 consumers is #4870.

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT: Implementation is complete.
TASK: Write guide, ADR, justification files, changelog fragment and the inventory entry.
KEY RULES: English; no hand-typed figures; docs by docs-writer; never edit CHANGELOG.md.
REFERENCE FILES: docs/messaging/transports.md, changelog.d/README.md.
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Relevance | State |
|--------|-----------|-------|
| CloudEvents 1.0 core specification | Attributes, naming | Settled by the issue |
| CloudEvents protocol bindings (AMQP, Kafka, NATS, MQTT) and the JSON event format | Carriers | Verify prefixes before Phases 4 to 6 |
| CloudEvents distributed tracing extension | `traceparent`, `tracestate` | ADR-054 settles W3C propagation |
| `CloudNative.CloudEvents` SDK (CNCF) | Formatters | Apache-2.0 per the plans of #238 and #310; verify version at pick-up |
| ADR-062, ADR-054 | Error categories, telemetry | Settled |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| Publishers and MQTT, Redis subscribers | `src/Encina.*/` | Wrap and unwrap points |
| `IRequestContext` (`CorrelationId`, `TenantId`) | `src/Encina/Abstractions/IRequestContext.cs` | Attribute mapping |
| `IContextPropagator` | planned by #132 | Trace context |
| `TransportContextHeaders` | planned by #4543 | Tenant and module names |
| `MultiTenancyMarker` | `src/Encina/Abstractions/MultiTenancyMarker.cs` | Tenant attribute and tag |

### Event ID Allocation

Per #4790 (decided), the 12200-12999 tail is filled first; it has no free 50-id slot, so this plan takes the next free one.

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.CloudEvents` (new) | 13600-13649, ids 13600-13603 | No 50-id slot of the tail is free; verified free on 2026-12-07 in `docs/plans` of `origin/main` and the open `docs/plan-*` heads |
| Transport packages | none | The formatter logs |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Abstractions | 8 | Phase 1 |
| New package | 12 | Phases 2 and 3 |
| Transport changes | 32 | Phases 4 to 6 |
| PublicAPI and manifests | 20 | Per package |
| Tests | 30 | Unit, guard, contract, property, integration |
| Documentation and changelog | 6 | Phase 7 |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Complete implementation prompt</strong></summary>

```text
PROJECT CONTEXT: Encina publishers serialize typed messages themselves; CloudEvents exists only in merged plans (#238, #310, #242).
IMPLEMENTATION OVERVIEW: PR1 abstractions; PR2 Encina.CloudEvents package over CloudNative.CloudEvents; PR3a formatter, PR3b DI, EventIds 13600-13649 and metrics; PR4, PR5 and PR6a-6c the seven publishers (MQTT and Redis also unwrap); PR6d compression combination; PR7 docs, ADR, changelog.
KEY PATTERNS: Either results; opt-in registration; a failure never passes through silently; protocol bindings followed; ADR-054 D4 tenant tag; no ids in telemetry; coverage targets never lowered.
REFERENCE FILES: src/Encina.Messaging/, src/Encina.MQTT/, src/Encina.Redis.PubSub/, docs/plans/amazon-eventbridge-implementation-plan-238.md.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Format conversion has no state |
| 2 | OpenTelemetry | ✅ | Counter here; spans with #725; no event ids in tags |
| 3 | Structured Logging | ✅ | 13600-13603 |
| 4 | Health Checks | ❌ | No dependency to check |
| 5 | Validation | ✅ | Spec validation in the model, `Validation` category |
| 6 | Resilience | ❌ | No external call is added |
| 7 | Distributed Locks | ❌ | No shared state |
| 8 | Transactions | ❌ | Stateless mapping |
| 9 | Idempotency | ✅ | `id` carries the publisher's message id so consumers deduplicate |
| 10 | Multi-Tenancy | ✅ | Tenant extension and tag only when multi-tenancy is on; restore on receive is #1164 and #1609 |
| 11 | Module Isolation | ✅ | Module extension with the names of Design Choice 7, when #4543 provides the value |
| 12 | Audit Trail | ❌ | Format, not data access |

---

## Prerequisites & Dependencies

- **#1609** (open, no plan on `main`) is required for consuming on RabbitMQ, Kafka, NATS, Azure Service Bus and SQS; this plan delivers publishing there and consuming on MQTT and Redis. #1609 must call `ICloudEventTransportFormatter` on receive (#4870).
- **#132** for the trace context propagator and **#725** for spans; without them the extensions are omitted and stated in the pull request.
- **Related**: #4543 (names), #238, #310, #242, #258 (compression order), #1164, #259 (Avro).

## Next Steps

1. The maintainer answers D1 to D5 and D7 to D13 when work starts.
2. Verify the protocol binding documents and the SDK version.
3. Land Phases 1 to 7; #261 and #262 start after Phase 3.

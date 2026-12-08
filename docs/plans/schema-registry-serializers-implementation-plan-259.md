# Implementation Plan: Schema Registry serializers, the Confluent wire format and the Kafka integration

> **Issue**: [#259](https://github.com/dlrivada/Encina/issues/259)
> **Type**: Feature
> **Complexity**: High (9 phases, 13 pull requests of 3 to 14 files)
> **Estimated Scope**: ~1,900 lines of production code + ~3,000 lines of tests
> **Family**: schema registry (plan batch #3387): #4594 (merged plan, owns the abstraction, the in-memory and REST backends and the startup verifier), #602 (formats at the registry level, schema references, native Apicurio), **#259** (this plan: serializers, wire format, Kafka), #309 (umbrella: event upcasting link and CI check). Related: #2696 (Azure, post-1.0), #231 and #3999 (JSON Schema engine question), #122 (claim check: it also touches the Kafka publisher body), #4545 (Amazon EventBridge registry).

---

## Summary

The merged plan of #4594 (`docs/plans/schema-registry-implementation-plan-4594.md`) leaves out of #259 exactly the list on its issue comment 7342185018: `ISchemaSerializer<T>`, Avro and Protobuf serializers, the schema id embedded in the message, the own evolution policies (`CompatibilityLevel`, `AutoRegisterSchemas`) and the Kafka integration. This plan covers that list and nothing of #4594. It cites the #4594 Design Choices by number and never restates them.

State of `origin/main` (`c95c29853`), verified by reading and grep:

| Item | Today |
|------|-------|
| Kafka serialization | `KafkaMessagePublisher` (`src/Encina.Kafka/KafkaMessagePublisher.cs`) is asynchronous and byte-based already (`IProducer<string, byte[]>`) and serializes by itself with `JsonSerializer.SerializeToUtf8Bytes(message)` at lines 70 and 192 (`ProduceAsync` and `ProduceWithHeadersAsync`); `ProduceBatchAsync` goes through `ProduceAsync` |
| Kafka consumer | None. The csproj description says "publish-only"; the only consumer code of the repository is `Encina.Cdc.Debezium`. The consumer side of this feature is therefore `ISchemaSerializer<T>.DeserializeAsync`, called by the application's own consumer (the same position the claim-check plan of #122 takes for all transports) |
| `IMessageSerializer` | Synchronous, returns `string` (`src/Encina.Messaging/Serialization/IMessageSerializer.cs`), used by outbox, inbox, saga and scheduling; unchanged by this plan (Design Choice 3) |
| Packages | `Directory.Packages.props` has `Confluent.Kafka` 2.14.0 and `Google.Protobuf` 3.36.1; no Avro, schema-client or serdes package |
| Kafka logs | Range 4150-4199 (`EventIdRanges.Kafka`, it moves to 40050-40099 in #4007 TR-1); `Log.cs` uses 4150 to 4155 |
| Kafka tests | 16 `new KafkaMessagePublisher(` sites in 4 test files (`KafkaGuardTests` 10, `KafkaMessagePublisherTests` 4, `KafkaMessagePublisherBatchTests` 1, `KafkaPublisherMessageIdTests` 1) plus the target-typed `new(` of `KafkaErrorCategoryTests`; `Encina.Kafka` has no `PublicAPI` files |

**Piece ownership inside the family (one owner each):**

| Piece | Owner | Others |
|-------|-------|--------|
| Registry abstraction, in-memory and REST backends, verifier, `Json` format, subject map (`options.Map<T>`) | #4594 | cite it |
| `SchemaFormat.Avro` and `.Protobuf`, REST `schemaType`, `SchemaReference` | #602 | this plan uses the members and never edits them |
| `ISchemaSerializer<T>`, `ISchemaPayloadCodec<T>`, the Confluent wire framing, `SchemaSerializer<T>`, the three codecs, `FindSchemaAsync` and `GetCompatibilityLevelAsync` on the provider, the policy options, the Kafka integration | **this plan (#259)** | #309 builds nothing of it |
| Event upcasting link, CI compatibility step | #309 | none |

**Delivered under the recommended answers**: a serializer contract beside `IMessageSerializer`, one generic `SchemaSerializer<T>` that resolves the schema id from the registry and frames the payload in the Confluent wire format (magic byte 0, four-byte big-endian schema id, payload; for Protobuf the message-index path after the id), three payload codecs (Json in `Encina.SchemaRegistry.Serialization`, Avro in `Encina.SchemaRegistry.Avro`, Protobuf in `Encina.SchemaRegistry.Protobuf`), two read operations on `ISchemaRegistryProvider`, a `CompatibilityLevel` policy checked by the startup verifier, telemetry and logs, and the Kafka publisher using a registered serializer for its type.

**Differences from the issue text**: the package `Encina.SchemaRegistry.Confluent` of the first draft is not created, because the Confluent-compatible REST backend lives in `Encina.SchemaRegistry` (Design Choice 4 of #4594); the registry operations of the draft sketch are those of `ISchemaRegistryProvider`; the draft's `AutoRegisterSchemas` is the `AutoRegister` option of #4594; the global `SerializationFormat` option is replaced by a per-type registration (Design Choice 9).

**Not in scope**: a Kafka consumer (none exists, see above; options of the consumers of six transports read nowhere are #3411); the schema id on the six other broker publishers unless Design Choice 4 picks option B; Azure Schema Registry (#2696).

**Affected packages**: `Encina.SchemaRegistry` (provider extension), `Encina.Messaging` (one interface), `Encina.SchemaRegistry.Serialization`, `Encina.SchemaRegistry.Avro`, `Encina.SchemaRegistry.Protobuf` (new), `Encina.Kafka`, `Encina` (EventId range).

**Provider category**: transports, for the Kafka integration only (AGENTS.md section 5: every transport applies when a feature is transport-agnostic; Design Choice 4 asks whether this one is); the formats are this feature's own set.

**Scope check (SPEC-000 section 6, DEC-009)**: Kafka and the registry run as local containers, so all of it is in 1.0.

**Error contract (ADR-062)**: every code is created with `EncinaErrors.Create(code, category, message)` and a constant message with no schema text, URL, credential or payload.

**`FailedPrecondition` prerequisite**: two codes below use `ErrorCategory.FailedPrecondition` (HTTP 409). ADR-062 R2 on `main` still reads "Do not use `FailedPrecondition` before #3420", and #3420 is open. The #3420 slice that amends ADR-062 must be merged before pull request 2, the first one that creates such a code (pull request 7 creates the second). The #3420 D4 list names consent and DPIA codes only; this plan extends its meaning, a missing prerequisite state, to these two codes, as #3733 D30 and #3734 D25 did for further codes.

| Code | `ErrorCategory` | Rule | Meaning |
|------|-----------------|------|---------|
| `encina.schemaregistry.schema_not_registered` | `FailedPrecondition` | The caller addressed no id (so not R1 `NotFound`: the subject comes from the configured map); the state required to publish (the contract registered, with `AutoRegister` off) does not hold; extends #3420 D4 | The exact schema is not registered under the subject and `AutoRegister` is off |
| `encina.schemaregistry.compatibility_level_mismatch` | `FailedPrecondition` | Same extension of #3420 D4: the registry's configured level is weaker than the required one | The startup check of the policy (Design Choice 10) failed |
| `encina.schemaregistry.invalid_wire_format` | `Validation` | R3 (a field rule on external input) | Wrong magic byte, truncated header or unknown message index |
| `encina.schemaregistry.payload_invalid` | `Validation` | R3 | The payload does not satisfy its schema (Design Choice 7) |

The existing codes of #4594 are reused: `subject_not_mapped` (`Internal`, R1 configuration entry), `schema_not_found` (`NotFound`, R1, the id comes from the bytes the caller supplied), `serialization_failed` (`Internal`, R4), and the outbound ones (`unavailable`, `timeout`, `upstream_failed`, R7). Cancellation propagates and is never a `Left` (ADR-052).

---

## Design Choices

<details>
<summary><strong>1. Names and owner of the registry abstraction (Dilemma D1 of #259)</strong></summary>

### Options Considered

This is Dilemma D1 of #4594 (its Design Choice 1). The options, their trade-offs and the recommendation live there and are not posed again here.

| Option (as in #4594 D1) | Pros | Cons |
|--------|------|------|
| **A) #4594 D1 option A** | See #4594 D1 | See #4594 D1 |
| **B) #4594 D1 option B** | See #4594 D1 | See #4594 D1 |

### Chosen Option: **the answer to #4594 D1** (its option A is recommended there, pending the maintainer)

### Rationale

One answer serves the family. This plan's own delta: if the answer is option B, only names and namespaces change in these phases.

**Class:** Dilemma (the same one as #4594 D1)

</details>

<details>
<summary><strong>2. Serializer implementation (Dilemma D2 of #259)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Vendor serdes (`Confluent.SchemaRegistry.Serdes.Avro`, `.Protobuf`, `.Json`)** | Wire-format fidelity with the Confluent ecosystem, maintained | New packages; they throw exceptions that must be wrapped into `Left`; tied to the Confluent client and its own registry client, so the abstraction of #4594 is bypassed |
| **B) Own codecs over `Apache.Avro` and `Google.Protobuf` that write the Confluent wire format and call the `Either` abstraction** | `Either` results; one registry abstraction (Apicurio too); no Confluent client coupling; the framing is 5 bytes of code with golden-byte tests | More code to maintain; wire-format drift risk |

### Chosen Option: **B - own codecs** (recommended, pending the maintainer)

### Rationale

B wins when the registry backend must stay swappable and `Either` is the contract; A wins when interoperability with non-.NET Confluent consumers is the priority and the maintainer accepts a second registry client. The drift risk of B is bounded by a unit test with the published byte layout and an integration test that reads the bytes back through the Confluent framing rules. Under A, the codecs of Phases 3 and 5 are replaced by wrappers over the vendor serdes and the registry abstraction is not used for serialization.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Serializer contract (Dilemma D3 of #259)</strong></summary>

### Options Considered

This is Dilemma D3 of #4594 (its Design Choice 3: how the registry binds to message serialization). The options and their trade-offs live there and are not posed again here.

| Option (as in #4594 D3) | Pros | Cons |
|--------|------|------|
| **A) #4594 D3 option A (a startup verifier, `IMessageSerializer` untouched)** | See #4594 D3 | See #4594 D3 |
| **B) #4594 D3 option B (a decorator over `IMessageSerializer`)** | See #4594 D3 | See #4594 D3 |

### Chosen Option: **the answer to #4594 D3** (its option A is recommended there, pending the maintainer)

### Rationale

This plan's delta under each answer. Under option A the per-message schema id needs a separate, opt-in, asynchronous and byte-oriented `ISchemaSerializer<T>` beside `IMessageSerializer`, which the Kafka publisher uses (`KafkaMessagePublisher.cs:70` and `:192` serialize their own bytes); the phases below assume this. Under option B `IMessageSerializer` becomes asynchronous and byte-based first (a breaking change to `JsonMessageSerializer`, `EncryptingMessageSerializer` and the test doubles), and Phases 2 and 3 target that contract.

**Class:** Dilemma (the same one as #4594 D3)

</details>

<details>
<summary><strong>4. Where the schema id is embedded (Dilemma D4 of #259)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Kafka only (Confluent wire format on the value bytes)** | The standard consumers understand it; scoped to `Encina.Kafka` | Other transports get no schema ids |
| **B) Every broker publisher that serializes its own body (the seven publishers named in the plan of #122), with a header marker where the broker has headers** | Consistent across transports (AGENTS.md section 5 rule of thumb for transport-agnostic features) | Touches seven packages, no standard wire format outside Kafka; one pull request per package |

### Chosen Option: **A - Kafka only** (recommended, pending the maintainer)

### Rationale

A wins when the consumers are Confluent-ecosystem clients; B wins when contract enforcement must not depend on the broker, and then Phase 6 is repeated per transport package (one pull request each, planned when the answer arrives). The `ISchemaSerializer<T>` contract is transport-agnostic, so B adds no change to the packages of Phases 1 to 5.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Default of the auto-registration flag (Dilemma D5 of #259)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `true`, the draft's value and the Confluent client default** | Works out of the box in development | Any application instance can change a production contract |
| **B) `false`; schemas are registered by CI or by the startup verifier of #4594** | Production contracts change only through review; matches the `AutoRegister` default of #4594 | A missing subject fails the first publish (`schema_not_registered`) |

### Chosen Option: **B - `false`** (recommended, pending the maintainer)

### Rationale

B wins in production and regulated environments and is the default the #4594 options already propose; A wins in development and prototypes, where the application sets it explicitly. The flag is the single `AutoRegister` option of #4594 (the draft's `AutoRegisterSchemas`), so the answer applies to both plans.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Compatibility levels exposed (Dilemma D6 of #259)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The four values of the draft: `Backward`, `Forward`, `Full`, `None`** | Small and readable | No transitive modes |
| **B) The seven Confluent levels (the draft's four plus the three transitive ones)** | Parity with the registry | Larger surface, a mapping for Apicurio needed |

### Chosen Option: **A - four values** (recommended, pending the maintainer)

### Rationale

A wins for simple evolution; B wins when long-lived topics need transitive checks. The enum is `SchemaCompatibility`, and adding the three transitive members later does not change any value of the first four.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. JSON Schema validation engine (Dilemma D7 of #259)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Reuse the engine #231 picks, behind a small internal adapter** | One engine in the repository; payloads validated in process | Waits on #231, whose candidate engine ships under a non-SPDX licence and has unverified AOT support (the same open question in #3999) |
| **B) A dependency-free approach: derive the schema with `System.Text.Json.Schema` (#4594); no payload validation in process or in the registry** | No new dependency, nothing waits | A payload that parses as `T` but violates its schema is accepted (Schema Registry does not inspect payloads) |

### Chosen Option: **B - no in-process engine** (recommended, pending the maintainer)

### Rationale

B is chosen only when unvalidated JSON payloads are acceptable; A when conformance is required (the `payload_invalid` code is then produced by the Json codec). Under B the code `payload_invalid` is produced only by the Avro and Protobuf codecs, whose libraries validate while writing and reading.

**Class:** Dilemma

</details>

<details>
<summary><strong>8. Where `ISchemaSerializer<T>` lives (Dilemma D8)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Encina.Messaging.Serialization`, beside `IMessageSerializer`** | `Encina.Kafka` already references `Encina.Messaging` and gains no package edge; abstractions live in `Encina.Messaging` (AGENTS.md section 3, provider coherence) | One more interface in a large package |
| **B) `Encina.SchemaRegistry`** | One package for everything registry-related | `Encina.Kafka` would reference the registry package and its HTTP and resilience dependencies for one interface |

### Chosen Option: **A - `Encina.Messaging.Serialization`** (recommended, pending the maintainer)

### Rationale

A wins when pay-for-what-you-use at package level matters for Kafka-only users; B wins when the maintainer wants every registry type under one namespace. Under B, `Encina.Kafka.csproj` gains a `ProjectReference` to `Encina.SchemaRegistry` in Phase 6 and the interface file moves to Phase 1; nothing else changes.

**Class:** Dilemma

</details>

<details>
<summary><strong>9. How a message type gets its serializer (Dilemma D9)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) An explicit per-type registration (`AddEncinaAvroSchemaSerializer<T>()`, `AddEncinaProtobufSchemaSerializer<T>()`, `AddEncinaJsonSchemaSerializer<T>()`), the subject taken from the subject map of #4594** | An allow-list: an unregistered type keeps today's plain JSON, a registered type without a subject is `subject_not_mapped` (fail closed); per-type formats | One line per type |
| **B) The draft's global `options.SerializationFormat` that applies to every message** | One line of configuration | One format for all types; an unmapped type cannot be told from one that should not be framed |

### Chosen Option: **A - explicit per-type registration** (recommended, pending the maintainer)

### Rationale

A wins when topics mix formats or only some message types are contracts; B wins when every message of the application uses one format. The Avro and Protobuf registrations constrain the type (`ISpecificRecord`, `IMessage<T>`), which a global option cannot.

**Class:** Dilemma

</details>

<details>
<summary><strong>10. What the compatibility level option does (Dilemma D10)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Verify: `SchemaRegistryOptions.CompatibilityLevel` is the level the application requires; the startup verifier reads the subject's configured level (`GetCompatibilityLevelAsync`) and fails closed with `compatibility_level_mismatch` when it is weaker** | The application never writes registry configuration; one read operation | The level is set elsewhere (registry admin or CI) |
| **B) Apply: with `AutoRegister` on, the verifier writes the level to the registry (`SetCompatibilityLevelAsync`)** | One place configures everything | A second provider write operation on every implementer; an application instance changes the registry's policy |

### Chosen Option: **A - verify** (recommended, pending the maintainer)

### Rationale

A wins when production policy is owned by review and operations (the same reasoning as Design Choice 5); B wins in development where the application owns a throwaway registry. Under B the interface extension of Phase 1 carries one more method, with the same implementers.

**Class:** Dilemma

</details>

<details>
<summary><strong>11. Format codecs and where the schema comes from</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Codec per format over a small contract `ISchemaPayloadCodec<T>` (format, writer schema, encode, decode); the generic `SchemaSerializer<T>` owns registry resolution, framing, telemetry and logs. The Avro writer schema comes from the generated class (`ISpecificRecord.Schema`), the Protobuf one from the generated message descriptor (`IMessage<T>`), the Json one from the `JsonSchemaExporter` of #4594** | One place for the logic that must fail closed; the format packages hold only the library call | A third small public interface |
| **B) One full serializer class per format** | No codec interface | Registry resolution, framing and logging duplicated three times |

### Chosen Option: **A - codecs under one serializer** (recommended, pending the maintainer)

### Rationale

This choice applies only under Design Choice 2 option B (own codecs). A wins when the fail-closed registry resolution, framing, telemetry and logs should exist once; B wins when a format needs its own resolution or framing behavior, or when the maintainer does not want a third public interface (the Confluent serdes are one serializer class per format). The schema source is the same under both options and follows the comparable product: the Confluent serdes take generated classes (`ISpecificRecord` for Avro, `IMessage<T>` for Protobuf).

**Class:** Dilemma

</details>

<details>
<summary><strong>12. Caching the id of an exact schema</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Cache the pair (subject, schema content) to the registered id and version after `RegisterSchemaAsync` or `FindSchemaAsync` succeeded, in a capped in-process dictionary (the `MaxCachedSchemas` cap of #4594); the id-to-schema lookup on read is the cache of #4594** | No registry call per message; the pair asserts only that this exact schema is registered under the subject, which changes only by an explicit delete in the registry | After a soft or hard delete (and re-register) in the registry the process must restart (documented; #4594 documents the same for a hard delete) |
| **B) No cache** | Never stale | One network call per message |

### Chosen Option: **A - cache the exact pair**

### Rationale

"Latest" and compatibility answers stay uncached as in #4594; this entry is an exact association that, like the cached lookups by id, does not change in normal operation (a delete is an operator action, see the Cons of A), and it is what the Confluent client does (`CachedSchemaRegistryClient`).

**Class:** Trivial
**Settled by:** `CachedSchemaRegistryClient` of the Confluent .NET client (caches subject plus schema to id), and the immutable-lookups rule of Design Choice 7 of #4594

</details>

<details>
<summary><strong>13. A registry failure fails the operation</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A `Left` from the registry or a codec fails the publish or the deserialize (retry or dead letter by the caller), never publishes an unframed message or one its codec rejected** | Honest outcome; fail closed | A registry outage blocks publishing of registered types |
| **B) Fall back to plain JSON when the registry is unreachable** | Publishing continues | Consumers receive bytes without a schema id: a silent contract break |

### Chosen Option: **A - fail the operation**

### Rationale

Only A complies: the rule says a `Left` inside infrastructure fails that operation and gates fail closed, so B is not a valid option. `KafkaMessagePublisher` returns the serializer's `Left` as it is.

**Class:** Settled
**Settled by:** AGENTS.md section 3 (errors are never swallowed in background infrastructure; gates fail closed)

</details>

---

## Implementation Phases

### Phase 1: EventIds and the provider extension (pull requests 1 and 2)

> **Goal**: The range exists and the provider can answer what a serializer must ask.

<details>
<summary>Tasks</summary>

1. Pull request 1: register `SchemaRegistrySerialization = (12800, 12849)` in `src/Encina/Diagnostics/EventIdRanges.cs` (50 ids, claimed for this plan, packed from 12800), the block row and the row `Kafka | 4178-4179 | #259` of the table "Ids inside existing package ranges" in `docs/engineering/eventid-block-registry.md`, the `AssemblyRanges` entries of `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs` and the PublicAPI line in `src/Encina/PublicAPI.Unshipped.txt` (through `mechanical-fixer`).
2. Pull request 2: in `Encina.SchemaRegistry` (files of #4594): `ISchemaRegistryProvider.FindSchemaAsync(string subject, SchemaDefinition schema, CancellationToken)` returning `ValueTask<Either<EncinaError, RegisteredSchema>>` (the registered id and version of that exact schema under the subject, `schema_not_registered` when absent) and `GetCompatibilityLevelAsync(string subject, CancellationToken)` returning `ValueTask<Either<EncinaError, SchemaCompatibility>>`; `SchemaCompatibility.cs` (four members, Design Choice 6); `SchemaRegistryErrors.cs` (`SchemaNotRegistered`, `FailedPrecondition`); implementers in the same pull request: `InMemorySchemaRegistryProvider` and `ConfluentCompatibleSchemaRegistryProvider` (`POST /subjects/{subject}` and `GET /config/{subject}?defaultToGlobal=true` (the effective level, with the global fallback for a subject without its own config), 404 with the registry's schema-not-found code is `schema_not_registered`, the status mapping stays one `switch`) and the fakes of the #4594 tests (grep `: ISchemaRegistryProvider` in `tests/` when briefed; the native Apicurio provider of #602 implements them in its own pull request, listed there as an implementer).
3. PublicAPI lines, manifest, unit tests of both implementers (including a REST-provider case for a subject without subject-level config, which gets the global level), the contract suite cases, one guard test file `tests/Encina.GuardTests/SchemaRegistry/SchemaRegistryLookupGuardTests.cs` for the two new operations of both providers.
4. Prerequisites of pull request 2: #4594 pull requests 1 to 5, #309 pull request 1 (when built), #602 pull requests 1 and 2 (family merge order below) and the #3420 slice that amends ADR-062 (`FailedPrecondition`).

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT:
- Issue #259, plan docs/plans/schema-registry-serializers-implementation-plan-259.md. Pull request 2 starts only when #4594 pull requests 1 to 5, #309 pull request 1 (when built), #602 pull requests 1 and 2 and the #3420 slice that amends ADR-062 are merged. The Dilemmas of the plan are recommended, pending the maintainer: follow the Maintainer Decisions section if it exists.

TASK:
Pull request 1: register the EventId range. Pull request 2: add FindSchemaAsync and GetCompatibilityLevelAsync to ISchemaRegistryProvider with every implementer and test fake in the same pull request, plus SchemaCompatibility and the schema_not_registered code.

KEY RULES:
- The interface and all implementers change in one pull request so the build never breaks; grep implementers and fakes first.
- Errors via EncinaErrors.Create with ErrorCategory.FailedPrecondition for schema_not_registered; no schema text, URL or credential in a message.
- Register the EventId range first (EventIdRanges.cs, registry document, allocation test, PublicAPI); ids packed.
- Guard tests live in tests/Encina.GuardTests.

REFERENCE FILES:
- docs/plans/schema-registry-implementation-plan-4594.md
- src/Encina/Diagnostics/EventIdRanges.cs
- docs/architecture/adr/062-error-category-contract.md
```

</details>

---

### Phase 2: The contract, the package skeleton and the wire format (pull request 3)

> **Goal**: `ISchemaSerializer<T>` exists and the Confluent framing is proven byte for byte.

<details>
<summary>Tasks</summary>

1. `src/Encina.Messaging/Serialization/ISchemaSerializer.cs`: `ISchemaSerializer<T>` with `ValueTask<Either<EncinaError, byte[]>> SerializeAsync(T value, CancellationToken)` and `ValueTask<Either<EncinaError, T>> DeserializeAsync(ReadOnlyMemory<byte> data, CancellationToken)`; `T : class`; PublicAPI of `Encina.Messaging` and its manifest edited.
2. `src/Encina.SchemaRegistry.Serialization/Encina.SchemaRegistry.Serialization.csproj` (net10.0; references `Encina.SchemaRegistry` and `Encina.Messaging`), `PublicAPI.Shipped.txt`, `PublicAPI.Unshipped.txt`, the project in `Encina.slnx`, the manifest `Encina.SchemaRegistry.Serialization.json`.
3. `ConfluentWireFormat.cs` (internal static): `Write(int schemaId, ReadOnlySpan<int> messageIndexes, ReadOnlySpan<byte> payload)` and `TryRead(ReadOnlyMemory<byte> data, bool hasMessageIndexes, out int schemaId, out int[] messageIndexes, out ReadOnlyMemory<byte> payload)` returning `Either<EncinaError, ...>` (`invalid_wire_format` for a wrong magic byte, a header shorter than 5 bytes or a bad index); `hasMessageIndexes` is true for Protobuf only (Avro and Json write an empty `messageIndexes`, which adds no bytes, and read an empty array); the Protobuf message-index path is the Confluent varint array (a single zero byte for the first message).
4. Tests: project references in `tests/Encina.UnitTests` and `tests/Encina.PropertyTests`, unit tests with the published byte layout (`ConfluentWireFormatTests`), a property test (write then read returns schema id, indexes and payload for any id and payload, with and without message indexes).

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT:
- Issue #259, Phase 2 (pull request 3). Pull requests 1 and 2 are merged.

TASK:
Create the contract ISchemaSerializer<T>, the Encina.SchemaRegistry.Serialization package skeleton and the internal wire framing with unit and property tests.

KEY RULES:
- Either results with a CancellationToken; no exceptions for a malformed frame (invalid_wire_format, ErrorCategory.Validation).
- Big-endian schema id; magic byte 0; golden bytes in a unit test.
- Tests execute the real framing code; property tests use FsCheck through Encina.Testing.FsCheck.

REFERENCE FILES:
- src/Encina.Messaging/Serialization/IMessageSerializer.cs
- src/Encina.Kafka/KafkaMessagePublisher.cs
```

</details>

---

### Phase 3: The generic serializer and the Json codec (pull requests 4 and 5)

> **Goal**: A registered Json type is framed with its schema id.

<details>
<summary>Tasks</summary>

1. Pull request 4: no new options type (the cap `MaxCachedSchemas`, the subject map and `AutoRegister` are the options of #4594, the policy option arrives in Phase 4); `SchemaSerializationErrors.cs` (`InvalidWireFormat` and `PayloadInvalid`, both `Validation`), `ISchemaPayloadCodec.cs` (`SchemaFormat Format`, `Either<EncinaError, SchemaDefinition> GetWriterSchema()`, `Either<EncinaError, byte[]> Encode(T value)`, `Either<EncinaError, T> Decode(ReadOnlyMemory<byte> payload, SchemaDefinition writerSchema)`; message-index path property for Protobuf), `Json/JsonPayloadCodec.cs` (System.Text.Json, schema through the internal `MessageSchemaGenerator` of #4594), the `InternalsVisibleTo("Encina.SchemaRegistry.Serialization")` edit in `src/Encina.SchemaRegistry/Encina.SchemaRegistry.csproj`, the project reference to the Serialization package in `tests/Encina.GuardTests/Encina.GuardTests.csproj`, unit tests, guard tests of the public constructors (`JsonPayloadCodecGuardTests`), PublicAPI and manifest edits.
2. Pull request 5: `SchemaSerializer.cs` (public sealed, `ISchemaSerializer<T>`; dependencies `ISchemaRegistryProvider`, `ISchemaPayloadCodec<T>`, `IOptions<SchemaRegistryOptions>`; serialize: subject from the map or `subject_not_mapped`, writer schema, cached exact pair or `RegisterSchemaAsync` when `AutoRegister` is on or `FindSchemaAsync` otherwise, then frame; deserialize: read the frame (`hasMessageIndexes` true when the codec has a message-index path), `GetSchemaByIdAsync` (cached by id), decode with the writer schema), `ServiceCollectionExtensions.cs` (`AddEncinaSchemaSerialization(this IServiceCollection)` registers the shared services with `TryAdd*`, `AddEncinaJsonSchemaSerializer<T>(this IServiceCollection) where T : class` registers the codec and `ISchemaSerializer<T>`), the project reference to the Serialization package in `tests/Encina.ContractTests/Encina.ContractTests.csproj`, an abstract contract suite `SchemaSerializerContractTests` (round trip, unmapped type, unregistered schema with `AutoRegister` off, truncated frame) run for Json, unit tests with the in-memory provider and a failing fake, guard tests, a DI test with `ValidateOnBuild` and `ValidateScopes`, PublicAPI and manifest edits.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT:
- Issue #259, Phase 3 (pull requests 4 and 5). Pull request 3 is merged.

TASK:
Write the codec contract, the Json codec, the generic SchemaSerializer, its registration and the contract suite with tests.

KEY RULES:
- Never cache "latest" or a compatibility answer; cache only the exact (subject, schema) pair and ids (capped).
- A Left from the registry or a codec is returned as is; cancellation propagates; no EncinaError.Message, payload or schema text in logs or tags.
- AddEncinaSchemaSerialization uses TryAdd*, registers every dependency it resolves, proven by a DI test with ValidateOnBuild and ValidateScopes.
- Guard tests for every public constructor with parameters in tests/Encina.GuardTests.

REFERENCE FILES:
- docs/plans/schema-registry-implementation-plan-4594.md
- src/Encina.Compliance.Consent/ServiceCollectionExtensions.cs
```

</details>

---

### Phase 4: Diagnostics and the compatibility policy (pull requests 6 and 7)

> **Goal**: Serialization is observable and the required compatibility level is verified at startup.

<details>
<summary>Tasks</summary>

1. Pull request 6: `Diagnostics/SerializationDiagnostics.cs` (`ActivitySource` and `Meter` `Encina.SchemaRegistry.Serialization`, ADR-054 D3; counter `encina.schemaregistry.serializations` with tags `format` (`json`, `avro`, `protobuf`), `operation` (`serialize`, `deserialize`) and `outcome` with the vocabulary of the #4594 counter; spans `encina.schemaregistry.serialize` and `encina.schemaregistry.deserialize` with the same tags; no schema text, subject, URL, payload or credential; no tenant tag, schemas are not tenant data, ADR-054 D4), `Diagnostics/SerializationLog.cs` (`[LoggerMessage]`, EventIds 12800 onward packed: serialization failed, deserialization failed, schema resolved, wire format invalid, registry lookup failed, each with the error code only; exceptions through `ForLogging()`), the call sites in `SchemaSerializer`, PublicAPI, manifest, unit tests with a listener and a fake logger.
2. Pull request 7: `SchemaRegistryOptions.CompatibilityLevel` (default `Backward`, the registry's own default; the property is added to the options of #4594), `SchemaRegistryContractVerifier` edit (after the compatibility check of each mapped subject, `GetCompatibilityLevelAsync`; a configured level weaker than required is `compatibility_level_mismatch`; any `Left` fails the start with the error code only; when #309 pull request 1 is built it merges first, so the level check goes into its `VerifyAsync` path and runs for the host start and for the on-demand call), `SchemaRegistryErrors.cs` edit, PublicAPI, manifest, unit tests of every branch, guard test edit.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT:
- Issue #259, Phase 4 (pull requests 6 and 7). The EventId range of pull request 1 is merged.

TASK:
Add the serialization diagnostics and log class, then the CompatibilityLevel option and its verifier check.

KEY RULES:
- EventIds only inside 12800-12849, packed from 12800; metric and span names lowercase and dot-separated with no _total suffix.
- Log error codes and operation names only; never EncinaError.Message, payloads, schema text, subjects or URLs.
- The verifier fails closed: any Left stops the start with the error code only.

REFERENCE FILES:
- src/Encina/Diagnostics/EventIdRanges.cs
- docs/architecture/adr/054-telemetry-conventions.md
- docs/plans/schema-registry-implementation-plan-4594.md
```

</details>

---

### Phase 5: The Avro and Protobuf codecs (pull requests 8 and 9)

> **Goal**: Avro and Protobuf types are framed with their schema ids.

<details>
<summary>Tasks</summary>

1. Pull request 8: `src/Encina.SchemaRegistry.Avro/Encina.SchemaRegistry.Avro.csproj` (references `Encina.SchemaRegistry.Serialization` and the new `Apache.Avro` package), `Directory.Packages.props` (the `Apache.Avro` PackageVersion, chosen at implementation by the repository's LTS-or-stable rule and checked for the NuGet audit), `Encina.slnx`, `AvroPayloadCodec.cs` (`T : class, ISpecificRecord`; writer schema from `ISpecificRecord.Schema`; encode and decode with the library's specific writer and reader; library exceptions mapped to `payload_invalid` for malformed data and `serialization_failed` otherwise), `ServiceCollectionExtensions.cs` (`AddEncinaAvroSchemaSerializer<T>()`), PublicAPI (2 files), manifest, project references of the three test projects, unit tests (codec, registration with a DI test), guard test (`AvroPayloadCodecGuardTests` and `AvroRegistrationGuardTests` in one file), contract-suite run.
2. Pull request 9: the same shape for `src/Encina.SchemaRegistry.Protobuf` (`T : class, IMessage<T>, new()`, writer schema from the descriptor, the message-index path from the descriptor's containing-type chain, `Google.Protobuf` already in `Directory.Packages.props`), without the central package edit; its guard test file holds `ProtobufPayloadCodecGuardTests` and `ProtobufRegistrationGuardTests`. A message whose `.proto` file imports other `.proto` files needs schema references, and neither this plan nor #602 derives or registers the references of imported files, so publishing a message with such an import fails with `serialization_failed` (returned by the codec's `GetWriterSchema`, with `AutoRegister` on or off) and a unit test pins it. This is a stated limitation of this plan; who derives the references is Design Choice 8 of the #602 plan (`docs/plans/schema-registry-providers-implementation-plan-602.md`), pending the maintainer, and it is answered before pull request 9 is briefed. The `google/protobuf/*` well-known imports are excluded from that failure; this is to be verified by a test case in the same pull request (a message with a `Timestamp` field publishes successfully).

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT:
- Issue #259, Phase 5 (pull requests 8 and 9). Pull requests 1 to 7 are merged; #602 added SchemaFormat.Avro and .Protobuf.

TASK:
Create the Avro and Protobuf format packages with a codec, a registration extension and tests.

KEY RULES:
- A library exception never escapes: map it to Left (payload_invalid or serialization_failed, constant messages).
- The new PackageVersion is chosen by the LTS-or-stable rule; tell the maintainer in the pull request.
- Each pull request builds and tests alone; guard tests in tests/Encina.GuardTests; the contract suite of pull request 5 runs for each codec.

REFERENCE FILES:
- src/Encina.SchemaRegistry.Serialization (pull requests 3 to 5)
- Directory.Packages.props
```

</details>

---

### Phase 6: The Kafka publisher integration (pull request 10)

> **Goal**: `KafkaMessagePublisher` uses a registered `ISchemaSerializer<TMessage>`.

<details>
<summary>Tasks</summary>

1. `src/Encina.Kafka/KafkaMessagePublisher.cs`: an optional last constructor parameter `IServiceProvider? serviceProvider = null`; `ProduceAsync` and `ProduceWithHeadersAsync` replace the value computation (lines 70 and 192) by one private method: when a serializer for `TMessage` is registered (`GetService(typeof(ISchemaSerializer<TMessage>))`), call `SerializeAsync` and return its `Left` as it is (Design Choice 13), otherwise keep `JsonSerializer.SerializeToUtf8Bytes`; the publisher is scoped and the serializer singleton, so no scoped service is injected into a singleton. With the parameter optional, the 16 `new KafkaMessagePublisher(` sites and the target-typed one stay valid.
2. `src/Encina.Kafka/Log.cs` edit: ids 4178 and 4179 (4156-4175 are claimed by #587 and 4176-4177 by #252; serializer resolved, serializer failed, error code only), inside the existing Kafka range (it moves with #4007 TR-1); `.github/coverage-manifest/Encina.Kafka.json` edit (the `KafkaMessagePublisher.cs` targets 95 unit and 15 guard are kept or raised); `tests/Encina.UnitTests/Kafka/Publishing/KafkaMessagePublisherSchemaSerializerTests.cs` (new: registered serializer used and bytes forwarded, serializer `Left` returned and nothing produced, none registered keeps plain JSON, batch path), an edit of `tests/Encina.GuardTests/Kafka/KafkaGuardTests.cs` (a null provider is accepted: the valid-result test the guard rule asks for).
3. Under Design Choice 8 option B the csproj gains a `ProjectReference`; under Design Choice 4 option B this phase is repeated per transport package.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT:
- Issue #259, Phase 6 (pull request 10). Pull request 5 is merged.

TASK:
Make KafkaMessagePublisher use a registered ISchemaSerializer<TMessage> for its value bytes, with unit and guard test updates.

KEY RULES:
- A Left from the serializer is returned, never turned into success; cancellation propagates.
- No scoped service is injected into a singleton; the new constructor parameter is optional so existing call sites compile unchanged.
- Log error codes only; EventIds 4178 and 4179 inside the Kafka range; never EncinaError.Message.

REFERENCE FILES:
- src/Encina.Kafka/KafkaMessagePublisher.cs
- src/Encina.Kafka/Log.cs
- tests/Encina.UnitTests/Kafka/Publishing/KafkaMessagePublisherTests.cs
```

</details>

---

### Phase 7: Cross-Cutting Integration

> **Goal**: Every function of the matrix is evaluated and the integrated ones are done.

<details>
<summary>Tasks</summary>

1. Caching (Design Choice 12), telemetry and logs (Phase 4), validation (options and the wire format), resilience (the registry client's handler), fail-closed behavior (Design Choice 13) are integrated in Phases 1 to 6.
2. Health checks, locks, transactions, idempotency, multi-tenancy, module isolation and audit are justified in the matrix.

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT:
- Issue #259; the code of Phases 1-6 exists.

TASK:
Verify the matrix against the code and fix any gap; add no feature.

KEY RULES:
- A gap in a gate fails closed; no new public API in this phase.

REFERENCE FILES:
- AGENTS.md section 6
```

</details>

---

### Phase 8: Testing (pull requests 11 and 12)

> **Goal**: Every flag reaches its target and the whole path runs against real containers.

<details>
<summary>Tasks</summary>

1. Pull request 11: `tests/Encina.IntegrationTests/SchemaRegistry/KafkaSchemaSerializationIntegrationTests.cs` with a collection `SchemaRegistry-Kafka` (a `Collections.cs` definition combining the `KafkaFixture` of `tests/Encina.TestInfrastructure/Fixtures/KafkaFixture.cs` and the Apicurio fixture of #4594 PR 6), `[Trait("Category", "Integration")]`: publish each format, read the record with a plain Kafka consumer in the test, check the magic byte and schema id against the registry, deserialize through `ISchemaSerializer<T>`, and the registry-stopped case (the publish is a `Left`, nothing is produced); no hard-coded ports or versions; project references to the Serialization, Avro and Protobuf packages in `tests/Encina.IntegrationTests/Encina.IntegrationTests.csproj` (it references Messaging and Kafka today); integration targets in the three package manifests (6 files). Needs the Apicurio fixture of #4594 pull request 6.
2. Pull request 12: `tests/Encina.BenchmarkTests/Encina.Benchmarks/SchemaRegistry/SchemaSerializerBenchmarks.cs` (serialize and deserialize against the plain JSON serializer, through `BenchmarkSwitcher`, results to `artifacts/performance/`), the project references in `tests/Encina.BenchmarkTests/Encina.Benchmarks/Encina.Benchmarks.csproj` and the load justification `tests/Encina.LoadTests/SchemaRegistry/SchemaSerializer.md` (stateless serializers, a capped cache).
3. Per-flag targets (new files have no baseline; the existing `KafkaMessagePublisher.cs` row is not lowered), each guard target names a guard test of the same pull request:

   | File (pull request) | Unit | Guard | Contract | Property | Integration | Justification |
   |------|-----:|------:|---------:|---------:|------------:|---------------|
   | `ISchemaSerializer.cs` (3) | 0 | 0 | 0 | 0 | 0 | An interface with no executable code |
   | `SchemaCompatibility.cs` (2) | 0 | 0 | 0 | 0 | 0 | An enum with no executable code |
   | `ISchemaRegistryProvider.cs` (2, edit) | 0 | 0 | 0 | 0 | 0 | An interface with no executable code |
   | `InMemorySchemaRegistryProvider.cs` (2, edit) | 95 | 30 | 90 | 0 | 0 | Row of #4594 kept; guard test `SchemaRegistryLookupGuardTests` reaches the new argument checks; the contract suite cases run here |
   | `ConfluentCompatibleSchemaRegistryProvider.cs` (2, edit) | 92 | 25 | 90 | 0 | 75 | Row of #4594 kept; the new status rows tested with a fake handler; guard test `SchemaRegistryLookupGuardTests` |
   | `RegistryWire.cs` (2, edit) | 0 | 0 | 0 | 0 | 0 | Internal DTOs with no executable logic (row of #4594) |
   | `SchemaRegistryErrors.cs` (2, 7, edit) | 90 | 0 | 0 | 0 | 0 | Row of #4594 kept; the new factories are read by the error tests |
   | `SchemaRegistryOptions.cs` (7, edit) | 95 | 30 | 0 | 0 | 0 | Row of #4594 kept; the default and the property tested; the guard test edit of pull request 7 |
   | `ISchemaPayloadCodec.cs` (4) | 0 | 0 | 0 | 0 | 0 | An interface with no executable code |
   | `ConfluentWireFormat.cs` (3) | 95 | 0 | 0 | 90 | 0 | Internal framing, every branch; the property test writes then reads; no guard-reachable parameter |
   | `SchemaSerializationErrors.cs` (4) | 90 | 0 | 0 | 0 | 0 | Constants and factories read by the error tests |
   | `JsonPayloadCodec.cs` (4; contract in 5) | 92 | 25 | 90 | 0 | 0 | Every branch; guard test `JsonPayloadCodecGuardTests` reaches the constructor checks; the contract figure is set by the manifest edit of pull request 5, which adds the contract suite |
   | `SchemaSerializer.cs` (5; integration in 11) | 95 | 30 | 90 | 0 | 80 | Every branch with the in-memory provider and a failing fake; guard test `SchemaSerializerGuardTests`; the container run of pull request 11 adds the integration flag |
   | `ServiceCollectionExtensions.cs` of Serialization, Avro, Protobuf (5, 8, 9) | 90 | 30 | 0 | 0 | 0 | Registration orders by DI test; guard tests `SchemaSerializationRegistrationGuardTests`, `AvroRegistrationGuardTests`, `ProtobufRegistrationGuardTests` reach the null arguments |
   | `AvroPayloadCodec.cs`, `ProtobufPayloadCodec.cs` (8, 9; integration in 11) | 92 | 25 | 90 | 0 | 75 | Every branch with generated sample types; guard tests `AvroPayloadCodecGuardTests` and `ProtobufPayloadCodecGuardTests` in the same pull requests; the contract suite runs here |
   | `SerializationDiagnostics.cs`, `SerializationLog.cs` (6) | 85 | 0 | 0 | 0 | 0 | Counters and spans asserted with a listener; generated log methods |
   | `SchemaRegistryContractVerifier.cs` (7, edit) | 92 | 0 | 0 | 0 | 70 | Row of #4594 kept; the level branches tested with fakes; internal constructor, no guard flag |
   | `KafkaMessagePublisher.cs` (10, edit) | 95 | 15 | 0 | 0 | 0 | The existing targets are kept; the new serializer branches are tested; the guard test of the optional provider is in `KafkaGuardTests` |
   | `EventIdRanges.cs` (1, edit) | 95 (current, unchanged) | 0 | 0 | 0 | 0 | One new field read by the allocation test |

4. Run `crap-gate` for every touched method and `coverage-report.cs --check-justifications`; the status mapping of the REST provider stays one `switch` marked `// crap-exempt: single-question switch — maps one registry answer to one error`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 8</summary>

```text
CONTEXT:
- Issue #259, Phase 8 (pull requests 11 and 12). Pull requests 1 to 10 are merged.

TASK:
Add the Kafka plus registry integration test, the benchmark and the load justification; measure per-flag coverage and close gaps.

KEY RULES:
- Shared [Collection] fixtures only, never a per-class container; no Thread.Sleep; no hard-coded ports or versions.
- BenchmarkSwitcher, never BenchmarkRunner.Run<T>(); outputs under artifacts/.
- Never lower a manifest target.

REFERENCE FILES:
- tests/Encina.TestInfrastructure/Fixtures/KafkaFixture.cs
- docs/testing/integration-tests.md
- .github/coverage-manifest/Encina.Kafka.json
```

</details>

---

### Phase 9: Documentation (pull request 13)

> **Goal**: A developer can publish a schema-registered message to Kafka and read it back.

<details>
<summary>Tasks</summary>

1. XML docs with `<example>` on the contract, the three registration extensions and the options (written with the code).
2. Through `docs-writer`: a guide page, the three package READMEs, the ADR for the serializer contract and the wire format (ADR number assigned when the ADR pull request opens), `changelog.d/259-schema-registry-serializers.added.md` (through `mechanical-fixer`), the `ROADMAP.md` line (Azure is #2696).

</details>

<details>
<summary>Prompt for AI Agents — Phase 9</summary>

```text
CONTEXT:
- Issue #259, Phase 9 (pull request 13). Code merged.

TASK:
Write the guide, the READMEs, the ADR, the changelog fragment and the ROADMAP line.

KEY RULES:
- No hand-typed coverage figures; English only; no private application names; state that no Kafka consumer exists and what the application's consumer calls.

REFERENCE FILES:
- .claude/skills/encina-docs/SKILL.md
- changelog.d/README.md
```

</details>

---

### Proposed split into pull requests (limit 15 files and 1500 lines each)

| PR | Content | Files | Approx. lines |
|----|---------|------:|--------------:|
| 1 | `EventIdRanges.cs`, registry document, allocation test, `Encina` PublicAPI | 4 | 60 |
| 2 | Provider interface extension: `ISchemaRegistryProvider`, `SchemaCompatibility`, `SchemaRegistryErrors`, in-memory provider, REST provider and wire DTOs, PublicAPI, manifest, 2 unit test files, contract suite edit, test fakes edit, guard test file | 13 | 950 |
| 3 | `ISchemaSerializer`, `Encina.Messaging` PublicAPI and manifest, Serialization csproj, `Encina.slnx`, 2 PublicAPI, manifest, wire format, 2 test project references, unit test, property test | 13 | 750 |
| 4 | Codec contract, errors, Json codec, `InternalsVisibleTo` csproj edit, PublicAPI and manifest edits, 2 unit test files, guard test (`JsonPayloadCodecGuardTests`), `Encina.GuardTests.csproj` reference | 10 | 660 |
| 5 | `SchemaSerializer`, registration, PublicAPI and manifest edits, contract suite, `Encina.ContractTests.csproj` reference, 2 unit test files, 2 guard test files, DI test | 11 | 1,200 |
| 6 | Diagnostics, log class, serializer call-site edits, manifest, unit test | 5 | 500 |
| 7 | `CompatibilityLevel` option, verifier edit, errors edit, PublicAPI, manifest, unit test, guard test edit | 7 | 450 |
| 8 | Avro package (csproj, `Encina.slnx`, `Directory.Packages.props`, codec, registration, 2 PublicAPI, manifest, 3 test project references), unit test (with DI test), guard test, contract run | 14 | 900 |
| 9 | Protobuf package (as 8 without `Directory.Packages.props`) | 13 | 900 |
| 10 | `KafkaMessagePublisher`, `Log.cs`, manifest, new unit test file, `KafkaGuardTests` edit | 5 | 450 |
| 11 | Integration test, `Collections.cs`, `Encina.IntegrationTests.csproj` references, 3 manifests | 6 | 460 |
| 12 | Benchmark, `Encina.Benchmarks.csproj` references, load justification | 3 | 210 |
| 13 | Guide, 3 READMEs, ADR, changelog fragment, ROADMAP line | 7 | 600 |

Order: 1, 2, 3, 4, 5, then 6 and 7, then 8 and 9, then 10 (needs 5), then 11 and 12, then 13. Each builds alone: the interface extension (PR 2) lands with all its implementers and fakes; `KafkaMessagePublisher` gains an optional parameter, so no existing call site changes; no existing interface other than `ISchemaRegistryProvider` changes, and a grep for its implementers and `new ` sites on `origin/main` finds none today (the package is not implemented yet), which must be re-run when PR 2 is briefed. #602 PR 7 (the native Apicurio provider, conditional) implements the two new operations in its own pull request and is ordered after PR 2.

**Family merge order** for the shared files (`ISchemaRegistryProvider`, the in-memory and REST providers, `RegistryWire`, `SchemaRegistryContractVerifier`), stated the same way in the plans of #259, #602 and #309: #4594 pull requests 1 to 5, then #309 pull request 1 (not built under #309 Design Choice 6 option B), then #602 pull requests 1 and 2, then #259 pull request 2, then #259 pull request 7, then #309 pull request 4 (conditional), then #602 pull request 7 (conditional). Each one starts after the earlier ones that are built have merged; a conditional one that is not built is skipped.

---

## Research

### Relevant Standards & Specifications

| Reference | What it defines | Use in this feature |
|-----------|-----------------|---------------------|
| Confluent Schema Registry wire format | Magic byte 0, four-byte big-endian schema id, payload; Protobuf message-index array | Phase 2 |
| Confluent Schema Registry REST API (`POST /subjects/{subject}`, `GET /config/{subject}?defaultToGlobal=true`) | Exact-schema lookup and the configured compatibility level | Phase 1 |
| Avro specification, Protocol Buffers | Specific record schemas and descriptors | Phase 5 |
| ADR-062 | Error category contract (R1, R3, R4, R7; R2 bars `FailedPrecondition` until the #3420 slice amends it) | Error contract of the Summary |
| ADR-054 (D3, D4) | Telemetry names; tenant tags only where multi-tenancy is on | Phase 4 |
| ADR-052 | Cancellation propagates, is not an error | Phases 3 and 6 |
| AGENTS.md sections 1, 3, 5, 6, 7; SPEC-000 section 6 and DEC-009 | Opt-in, fail closed, transports, 12 functions, EventIds; 1.0 scope | All |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `KafkaMessagePublisher`, `Log.cs`, `EncinaKafkaOptions` | `src/Encina.Kafka/` | The integration point, lines 70 and 192 |
| `IMessageSerializer`, `JsonMessageSerializer` | `src/Encina.Messaging/Serialization/` | Left unchanged (Design Choice 3) |
| `Encina.SchemaRegistry` types of #4594 | `docs/plans/schema-registry-implementation-plan-4594.md` (no code on `main` yet) | Provider, subject map, verifier, `MessageSchemaGenerator`, cache cap |
| `KafkaFixture` | `tests/Encina.TestInfrastructure/Fixtures/KafkaFixture.cs` | Integration collection |
| `EncinaErrors.Create`, `ErrorCategory` | `src/Encina/Results/EncinaErrors.cs`, `src/Encina/Errors/ErrorCategory.cs` | Every error |
| EventId registry | `src/Encina/Diagnostics/EventIdRanges.cs`, `docs/engineering/eventid-block-registry.md` | Phase 1 |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.SchemaRegistry.Serialization` (new) | 12800-12849 (claimed, Core and messaging, 50 ids, packed from 12800) | Registered in pull request 1; used by the generic serializer for every format; 12850-12899 is claimed by #309 and 12900-12949 by #602 (both conditional) |
| `Encina.Kafka` | 4178-4179 inside the existing range 4150-4199 | 4156-4175 are claimed by #587 and 4176-4177 by #252; pull request 1 records the claim in the registry; moves to 40050-40099 with #4007 TR-1 |
| `Encina.SchemaRegistry` (#4594) | to be assigned by the orchestrator | Not used by this plan |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Production code (new) | 13 | Contract, wire format, codec contract, errors, serializer, 3 codecs, 3 registrations, diagnostics, log |
| Production code (edited) | 8 | Provider interface and implementers, errors, verifier, options, csproj, Kafka publisher and log |
| Public API and manifests | 20 | PublicAPI and manifests of five packages, `Encina` |
| Tests | 24 | Unit, guard, contract, property, integration, benchmark, justification |
| Documentation | 7 | Guide, READMEs, ADR, changelog fragment, ROADMAP line |
| **Total** | **by the split table: 4 + 13 + 13 + 10 + 11 + 5 + 7 + 14 + 13 + 5 + 6 + 3 + 7 = 111 file touches over 13 pull requests** | The split table is the authority |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT:
- Encina is a pre-1.0 .NET 10 / C# 14 library; Either<EncinaError, T>; no [Obsolete], no compatibility layers.
- Issue #259: the serializer contract, the Confluent wire format, Avro, Protobuf and Json codecs and the Kafka publisher integration. Plan: docs/plans/schema-registry-serializers-implementation-plan-259.md; the Dilemmas of the plan are recommended, pending the maintainer. The abstraction itself is #4594; format members and references are #602.

IMPLEMENTATION OVERVIEW (13 pull requests, each builds alone):
1. EventId range. 2. Provider extension with all implementers. 3. Contract, package skeleton, wire format. 4. Codec contract, errors, Json codec. 5. SchemaSerializer and registration. 6. Diagnostics and logs. 7. CompatibilityLevel check. 8. Avro. 9. Protobuf. 10. Kafka publisher. 11. Integration. 12. Benchmark and load justification. 13. Documentation.

KEY PATTERNS:
- One generic SchemaSerializer<T> owns registry resolution, framing, telemetry and logs; the codecs hold only the library call.
- A Left from the registry or a codec fails the publish; cancellation propagates; no plain-JSON fallback.
- Cache only ids and exact (subject, schema) pairs, capped; never "latest" or compatibility.
- Never log or tag EncinaError.Message, payloads, schema text, subjects, URLs or credentials; no tenant tag.
- EventIds only from 12800-12849 (and 4178-4179 in the Kafka range), packed.
- Pull request 2 waits for #4594 pull requests 1 to 5, #309 pull request 1 (when built), #602 pull requests 1 and 2 and the #3420 slice that amends ADR-062.

REFERENCE FILES:
- src/Encina.Kafka/KafkaMessagePublisher.cs
- src/Encina.Messaging/Serialization/IMessageSerializer.cs
- docs/plans/schema-registry-implementation-plan-4594.md
- docs/architecture/adr/062-error-category-contract.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ✅ | Design Choice 12: the exact (subject, schema) pair and the id lookups of #4594 in capped in-process dictionaries; "latest" and compatibility never cached |
| 2 | OpenTelemetry | ✅ | Phase 4: counter and spans with `format`, `operation`, `outcome`; no tenant tag, schemas are not tenant data (#4594) |
| 3 | Structured Logging | ✅ | Phase 4: range 12800-12849 claimed; Kafka ids 4178-4179; error codes only |
| 4 | Health Checks | ❌ | Not applicable: the serializer has no dependency of its own; registry connectivity is the check of #4594 |
| 5 | Validation | ✅ | Wire format validated (`invalid_wire_format`); Avro and Protobuf payloads checked by their codecs (`payload_invalid`); options validated on start; JSON payload validation per Design Choice 7 (none under option B) |
| 6 | Resilience | ✅ | Registry calls go through the resilience handler of the #4594 client; the Kafka produce path is unchanged |
| 7 | Distributed Locks | ❌ | Not applicable: no shared mutable state beyond a capped cache; the registry owns concurrency |
| 8 | Transactions | ❌ | Not applicable: serialization is independent of any unit of work; the outbox publishes through the publisher unchanged |
| 9 | Idempotency | ❌ | Not applicable: the `MessageId` header and deduplication of the publisher are unchanged; registration idempotency is the registry's (#4594) |
| 10 | Multi-Tenancy | ❌ | Not applicable: schemas and subjects are contract identity, not tenant data (#4594); no tenant-qualified key, no tenant tag, and the reserved `default` segment does not appear |
| 11 | Module Isolation | ❌ | Not applicable: subjects are application-wide configuration of the subject map |
| 12 | Audit Trail | ❌ | Not applicable: no Encina audit event; the registry keeps its own version history |

---

## Prerequisites & Dependencies

- #4594 pull requests 1 to 5 (provider, in-memory and REST backends, options, verifier, diagnostics) merged: this plan edits files they create. #4594 pull request 6 (the Apicurio fixture) merged before pull request 11.
- #3420: the slice that amends ADR-062 so `FailedPrecondition` may be used is merged before pull request 2.
- Shared files follow the family merge order stated under the split table: #4594 pull requests 1 to 5, #309 pull request 1 (when built), #602 pull requests 1 and 2, #259 pull request 2, #259 pull request 7, #309 pull request 4, #602 pull request 7.
- Design Choices 1 to 11 answered when work starts (1 and 3 by the answers to #4594 D1 and D3); the answers go into `## Maintainer Decisions`.
- #122 (claim check) also changes the value bytes of `KafkaMessagePublisher`; whichever merges second rebases on the other's private serialization method. #122 is blocked by its own pending decision, so no ordering is assumed.
- #231 and #3999 for Design Choice 7 option A only.
- Docker for the integration tests only; Kafka and Apicurio images are pinned in one place each by the LTS-or-stable rule.

---

## Next Steps

1. The maintainer answers Design Choices 1 to 11 when work on #259 starts (1 and 3 through #4594 D1 and D3); the answers go into `## Maintainer Decisions` and the markers are removed.
2. Pull requests 1 to 13 in the order above; 8 and 9 and 11 and 12 can run in parallel with each other.

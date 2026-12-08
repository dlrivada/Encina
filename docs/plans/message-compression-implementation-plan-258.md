# Implementation Plan: Message Compression for the message transports

> **Issue**: [#258](https://github.com/dlrivada/Encina/issues/258)
> **Type**: Feature
> **Verified against**: origin/main `83944e21c` (2026-12-07)
> **Complexity**: Medium (7 phases, 8 pull requests of 5 to 15 files)
> **Estimated Scope**: about 900 lines of production code and 2,000 lines of tests
> **Family**: transport batch (#253, #258, #260, #261, #262). This plan owns `IMessageCompressor` and the payload codec. The combination of compression with the CloudEvents envelope (#260 Design Choice 12) is owned and tested by the #260 plan, which calls this codec.

---

## Summary

No transport compresses a payload today. State of `origin/main`, read from the publishers and subscribers:

| Transport | How the payload is built | Consumer in Encina | Compression here |
|-----------|--------------------------|--------------------|------------------|
| RabbitMQ | `JsonSerializer.SerializeToUtf8Bytes` | none (#1609) | publish |
| Azure Service Bus | same, in each send method | none (#1609) | publish |
| NATS | same | none (#1609), `RequestAsync` reads a reply | publish and request reply |
| Amazon SQS and SNS | `JsonSerializer.Serialize` (text body) | none (#1609) | publish, text encoding (Design Choice 6) |
| Kafka | bytes plus headers | none (#1609) | broker-native (Design Choice 3) |
| MQTT | bytes | `SubscribeAsync`, `SubscribePatternAsync` | publish and receive |
| Redis.PubSub | `RedisMessageWrapper<T>` JSON string | `SubscribeAsync`, `SubscribePatternAsync` | publish and receive |
| InMemory | objects, no wire bytes | in process | not applicable |
| gRPC, GraphQL | request bridges; the host frameworks compress (gRPC message compression, ASP.NET Core response compression) | n/a | not applicable |

`IMessageSerializer` is string based (`Serialize<T>` returns `string`) and is not used by the publishers. Outbox, scheduled and dead letter payloads are therefore out of reach of a transport-level codec (Design Choice 2).

**Affected packages**: `Encina.Messaging`, a new `Encina.Messaging.Compression.LZ4` (Design Choice 1), `Encina.RabbitMQ`, `Encina.AzureServiceBus`, `Encina.NATS`, `Encina.MQTT`, `Encina.AmazonSQS`, `Encina.Redis.PubSub`.

**Provider category**: Messaging transports (10 existing, 6 planned; `AGENTS.md` section 5). Planned transports adopt the codec when they land (Pulsar and Kafka use native compression under Design Choice 3); #4872 tracks them, Zstd and the receive side of #1609.

**How the acceptance criteria are met** (recommended options):

| Criterion of #258 | Met by |
|--------------------|--------|
| `IMessageCompressor` | Phase 1 |
| GZip and Brotli | Phase 1 |
| LZ4 (if library available) | Design Choice 1 option D or B, Phase 3 (option A defers it) |
| Conditional compression by size | Phase 2 codec |
| `Content-Encoding` header handling | Design Choice 5, Phases 2 and 4 to 6 |
| Compression metrics | Phase 2 |
| Unit tests, benchmarks, all test types | Phases 1 to 7 |

---

## Design Choices

<details>
<summary><strong>1. Algorithms and dependencies (Dilemma D1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) GZip and Brotli only (built into .NET); LZ4 and Zstd as follow-ups** | No new dependency | The sketch's sample uses LZ4 |
| **B) All four, LZ4 and Zstd in opt-in satellite packages** (the issue's option B) | The full table; no cost for those who do not opt in | Two new packages; the Zstd library (native binding or managed port) must be chosen |
| **C) All four in `Encina.Messaging`** | One package | Every messaging user takes third-party libraries, against `AGENTS.md` section 1 |
| **D) GZip and Brotli built in, LZ4 in an opt-in satellite `Encina.Messaging.Compression.LZ4`, Zstd later (#4872)** | Every acceptance criterion with one new package; the `K4os.Compression.LZ4` licence and version are to be verified first | Zstd is not delivered here |

### Chosen Option: **D, built-ins plus an LZ4 satellite** (recommended, pending the maintainer)

### Rationale

D wins when LZ4 is wanted now and the Zstd library choice can wait; B wins for high-throughput users who need Zstd from the start (Phase 3 then gains a second satellite of the same shape); A wins when dependency count matters most; C wins only if packaging overhead is judged worse than the dependency.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Where compression is applied (Dilemma D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) In each transport publisher and consumer, on the wire bytes, with the encoding in a header** | Reduces broker traffic; stored rows unchanged | Work in every transport; headerless brokers need an envelope |
| **B) An `IMessageSerializer` decorator beside `EncryptingMessageSerializer`** | One place; also shrinks outbox and scheduled rows | The serializer returns strings, so compressed bytes need text encoding; the publishers do not use the serializer, so broker traffic is not reduced |

### Chosen Option: **A, on the wire** (recommended, pending the maintainer)

### Rationale

A wins when the goal is bandwidth cost, which the issue states first; B wins when storage cost matters most. Under A the encrypted-message question does not arise for the wire: the publisher compresses the bytes it serialized (Design Choice 8 covers B).

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Brokers with native compression (Dilemma D3)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Kafka and Pulsar use the broker's producer compression** (`CompressionType` of the plan of #252, `PulsarCompressionType` of the plan of #239); the Encina codec is not applied there | No double compression; any consumer decompresses | Options and metrics differ per transport |
| **B) The Encina codec on every transport** | One behaviour and one set of metrics | Overlaps the native settings and needs an Encina-aware consumer |

### Chosen Option: **A, native where it exists** (recommended, pending the maintainer)

### Rationale

A wins when non-Encina consumers read the topic; B wins when both ends are Encina. Under A, `AddEncinaMessageCompression` does not change Kafka and the documentation says to set `EncinaKafkaOptions.CompressionType` (added by #252, which lands first).

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Compressor contract</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `IMessageCompressor` with `ContentEncoding`, `Either<EncinaError, byte[]> Compress(ReadOnlySpan<byte>)` and `Either<EncinaError, byte[]> Decompress(ReadOnlySpan<byte>, int maxBytes)`** | Failures are values; matches ROP; the limit travels with the call | One more allocation per call |
| **B) The sketch's `byte[]` methods that throw** | Shorter | Exceptions for failure flow, against ADR-001 |

### Chosen Option: **A, `Either` results**

### Rationale

The project's rule leaves one option. The calls are synchronous because compression is CPU work with no I/O.

**Class:** Settled
**Settled by:** ADR-001 and `AGENTS.md` section 3 (operations return `Either<EncinaError, T>`)

</details>

<details>
<summary><strong>5. How the encoding travels (Dilemma D5)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The native property where one exists (`BasicProperties.ContentEncoding` on RabbitMQ), otherwise a header or attribute named `content-encoding`** with the tokens `gzip`, `br`, `lz4` | Standard tooling understands it | Carriers differ per transport |
| **B) One Encina header name on every transport** | One lookup | Ignores native properties; generic consumers do not see it |

### Chosen Option: **A, native property or `content-encoding`** (recommended, pending the maintainer)

### Rationale

A wins with non-Encina consumers; B wins for a single diagnostic rule. Carriers: AMQP property (RabbitMQ), `ApplicationProperties` (Azure Service Bus), message attribute (SQS, SNS), header (NATS), MQTT 5 user property (verify the configured protocol version supports user properties; today the publisher already sets one), and a field of the Redis wrapper. `gzip` and `br` are registered HTTP content codings; `lz4` is not registered and is documented as an Encina token.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Text-only transports (Dilemma D6)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) SQS, SNS and the Redis wrapper carry base64 of the compressed bytes; the message stays uncompressed when the base64 text is not smaller** | Compression works where it saves bytes | About one third overhead on the encoded form; SQS limits count the encoded size |
| **B) No compression on text transports; the option is ignored with a logged warning** | Simple | The transport criterion is not met for them |

### Chosen Option: **A, base64 when smaller** (recommended, pending the maintainer)

### Rationale

A wins for large JSON payloads, which compress far more than base64 costs; B wins if consumers of those queues cannot decode.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. Maximum decompressed size (Dilemma D7)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `MaxDecompressedBytes` with a default of 16 MiB; over it, decompression fails and the message is not handed to the handler** | A small hostile payload cannot exhaust memory | Applications with larger messages must raise it |
| **B) A limit the application must set to enable compression** | No default to get wrong | One more mandatory setting |

### Chosen Option: **A, default 16 MiB** (recommended, pending the maintainer)

### Rationale

A wins for safe defaults on typical messages; B wins for large-payload systems that must think about the number. The decompressors stop as soon as the limit is passed (streamed output, never allocate from the declared length).

**Class:** Dilemma

</details>

<details>
<summary><strong>8. Order with message encryption (Dilemma D8)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Compress, then encrypt: under Design Choice 2 B the compression decorator wraps the serializer and the encrypting decorator wraps the compression** | Ciphertext does not compress, so this is the only useful order | Registration order matters and needs a test |
| **B) Do not compress messages marked for encryption** | No length side channel from compression | Marked messages stay large |

### Chosen Option: **A, compress before encrypting** (recommended, pending the maintainer)

### Rationale

A applies only if Design Choice 2 is B; under 2 A nothing in this plan touches encryption. B wins where payload length must not leak how repetitive the content is. It rests on D2, so it stays a Dilemma.

**Class:** Dilemma

</details>

<details>
<summary><strong>9. Incoming messages that cannot be decompressed</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Unknown encoding, corrupt data or limit exceeded fails the delivery: the handler is not called and the failure is logged by error code** | Never passes garbage to a handler | The message is not processed |
| **B) Hand the raw bytes to the deserializer** | Something happens | Silent corruption or a confusing JSON error |

### Chosen Option: **A, fail the delivery**

### Rationale

The issue's implicit choice 2 and the project's rule that errors are never swallowed leave one option. MQTT and Redis Pub/Sub have no redelivery after the handler, so the failure is visible in logs and metrics; dead lettering is #1609.

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (a failure fails the operation, never reports success) and the #258 implicit choice "Failures"

</details>

<details>
<summary><strong>10. Receiving compressed messages when compression is not configured (Dilemma D10)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A subscriber decompresses whenever the header is present and a matching compressor is registered, even if publishing compression is off** | Mixed fleets keep working during rollout | A producer decides the consumer's CPU work (bounded by Design Choice 7) |
| **B) Decompress only when compression is enabled** | Nothing runs unless asked | Rollout order matters |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

A wins for rolling upgrades; B wins where inbound input must be strictly configured. When no codec is registered at all, a message carrying `content-encoding` fails the delivery (Design Choice 9): the MQTT and Redis subscribers check the marker even with no codec, so compressed bytes never reach the JSON deserializer.

**Class:** Dilemma

</details>

<details>
<summary><strong>11. Configuration entry point (Dilemma D11)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One `AddEncinaMessageCompression(options => ...)` in `Encina.Messaging`; transports take the codec as an optional constructor dependency** | One setting for every transport; no transport option duplication | No per-transport override |
| **B) A `Compression` property on each transport's options** | Per-transport settings | Seven copies of the same options |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

A wins when one policy applies to all brokers; B wins when brokers need different algorithms. The sample's `AddEncinaMessaging` does not exist in `src/`.

**Class:** Dilemma

</details>

<details>
<summary><strong>12. Defaults (Dilemma D12)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `gzip`, `MinSizeBytes` 1024, `CompressionLevel.Fastest`** (the sketch) | Universally decodable; cheap | Larger output than Brotli |
| **B) `br`, 1024, `Fastest`** | Better ratio | Fewer foreign consumers decode it |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

A wins for interoperability; B wins when both ends are .NET. Compression itself is off unless `AddEncinaMessageCompression` is called (pay-for-what-you-use).

**Class:** Dilemma

</details>

<details>
<summary><strong>13. Error categories (Dilemma D13)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) All four codes are `Internal`** (serialization and configuration failures, ADR-062 R1 and R4) | One rule; nothing in this feature is the caller's field input | A host cannot tell an oversized payload from a server fault |
| **B) `size_limit_exceeded` is `Validation` (R3), `unknown_encoding` `InvalidRequest`, the other two `Internal`** | A client that sends bad input learns it | The limit is a setting of this service, not a field rule |

### Chosen Option: **A, all `Internal`** (recommended, pending the maintainer)

### Rationale

A wins for message consumers, where no HTTP caller exists; B wins if the codec is also used on request payloads. Codes: `message_compression.compress_failed`, `.decompress_failed`, `.unknown_encoding`, `.size_limit_exceeded`; `FailedPrecondition` is not used (R2, before #3420).

**Class:** Dilemma

</details>

---

## Implementation Phases

Order: Phases 1 and 2 first; Phase 3 (LZ4) any time after 1; Phases 4 to 6 after 2; Phase 7 last. `Encina.Messaging` PublicAPI and manifest are edited only in Phases 1 and 2. The transport packages have no `PublicAPI` files and no README, so none is listed for them. #252 and #253 also edit transport publishers: rebase on whichever lands first.

Error codes and categories: Design Choice 13.

### Phase 1: Contract and built-in compressors (pull request 1, 12 files)

<details>
<summary>Tasks</summary>

1. `src/Encina.Messaging/Compression/IMessageCompressor.cs` (Design Choice 4).
2. `Compression/MessageCompressionOptions.cs`: `Algorithm` (encoding token string, default `gzip`), `MinSizeBytes`, `Level`, `MaxDecompressedBytes`; validation of positive values.
3. `Compression/GZipMessageCompressor.cs` and `BrotliMessageCompressor.cs`.
4. `Compression/MessageCompressionErrorCodes.cs`.
5. `PublicAPI.Unshipped.txt` (through `mechanical-fixer`), `.github/coverage-manifest/Encina.Messaging.json`.
6. Tests: `UnitTests/Messaging/Compression/CompressorTests.cs`, `GuardTests/Messaging/Compression/CompressorGuardTests.cs`, `ContractTests/Messaging/Compression/MessageCompressorContractTestBase.cs`, `ContractTests/.../BuiltInCompressorContractTests.cs`, `PropertyTests/Messaging/Compression/CompressorRoundTripProperties.cs`.

Targets: compressors unit 95, guard 40 (guard tests: invalid `maxBytes`), contract 80 (round trip through the base), property 80 (round trip of random bytes); options unit 100, guard 50; interface and codes 0.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina transports have no compression; add the contract and the two built-in compressors in Encina.Messaging.
TASK: Implement IMessageCompressor, MessageCompressionOptions, GZip and Brotli compressors, error codes, with unit, guard, contract and property tests.
KEY RULES: Either<EncinaError, byte[]>; decompression is streamed and stops at maxBytes; never allocate from a length field; ErrorCategory.Internal; no third-party dependency; XML docs.
REFERENCE FILES: src/Encina.Messaging/Serialization/IMessageSerializer.cs, docs/architecture/adr/062-error-category-contract.md.
```

</details>

### Phase 2: Codec, registration, logging and metrics (pull request 2, 15 files)

<details>
<summary>Tasks</summary>

1. `Compression/MessagePayloadCodec.cs`: public sealed, constructor `(IEnumerable<IMessageCompressor> compressors, IOptions<MessageCompressionOptions> options, ILogger<MessagePayloadCodec> logger, TimeProvider? timeProvider = null, MultiTenancyMarker? tenancy = null, IRequestContextAccessor? requestContext = null)`. `Encode(bytes)` returns the bytes plus the encoding or `null` when below the threshold or not smaller; `Decode(bytes, encoding)` applies Design Choices 7, 9 and 10. A text variant for Design Choice 6.
2. `Compression/MessageCompressionServiceCollectionExtensions.cs`: `AddEncinaMessageCompression` with `TryAdd*` and validation at start-up (the configured token must have a compressor).
3. `Diagnostics/MessageCompressionMetrics.cs`: histograms `encina.messaging.compression.duration` (unit `s`) and `encina.messaging.compression.ratio` (unit `1`), counters of original and compressed bytes (unit `By`), tags `encina.compression.encoding`, `encina.compression.operation`, tenant tag only when multi-tenancy is on (ADR-054 D4); no `_total` suffix.
4. `Diagnostics/MessageCompressionLog.cs`: 13550 payload compressed (Debug), 13551 decompression failed (Warning, error code), 13552 size limit exceeded (Warning), 13553 unknown encoding (Warning, token).
5. `EventIdRanges.cs`: `MessagingCompression = (13550, 13599)`; registry row through `docs-writer`; `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs`: add the range to `AssemblyRanges["Encina.Messaging"]`.
6. `Compression/ContentEncodingMarker.cs`: public static helper that tells whether a carrier value marks a compressed payload; subscribers use it even when no codec is registered.
7. PublicAPI for `Encina` and `Encina.Messaging`, manifest.
8. Tests: unit codec, unit DI (`ValidateOnBuild`, `ValidateScopes`), one guard file for the codec, `ContentEncodingMarker` (its null and empty carrier values) and the extensions, `PropertyTests/Messaging/Compression/CodecThresholdProperties.cs` (below, at and above `MinSizeBytes`).

Targets: codec unit 95, guard 50 (guard tests: constructor and null arguments), property 80 (threshold boundary); marker unit 100, guard 50; extensions unit 95, guard 60; metrics and log files 0 (recorded through the codec tests).

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Compressors exist; transports will call one codec.
TASK: Add the codec, registration, metrics, log messages (EventIds 13550-13553) and tests.
KEY RULES: Register MessagingCompression (13550, 13599) first and re-check docs/plans and open plan branches; log token and error code only, never payload bytes; TimeProvider for durations; ADR-054 D4 tenant tag; DI test proves registration.
REFERENCE FILES: src/Encina.Messaging/DeadLetter/DeadLetterManager.cs (MultiTenancyMarker), src/Encina/Diagnostics/EventIdRanges.cs.
```

</details>

### Phase 3: LZ4 satellite package (pull requests 3 and 4: 13 and 5 files)

<details>
<summary>Tasks</summary>

1. Pull request 3: `src/Encina.Messaging.Compression.LZ4/` (`.csproj`, `LZ4MessageCompressor.cs`, `ServiceCollectionExtensions.cs`, `README.md`, 2 PublicAPI files), `.github/coverage-manifest/Encina.Messaging.Compression.LZ4.json`, `Encina.slnx`, `Directory.Packages.props`, `UnitTests.csproj` and `GuardTests.csproj` references, one unit and one guard test file. Verify the library licence and size before adding it.
2. Pull request 4: `ContractTests.csproj` and `PropertyTests.csproj` references, the contract subclass and property file, manifest edit adding the contract and property targets with their tests.

Targets (pull request 3): compressor unit 95, guard 40; registration unit 95, guard 60. Pull request 4 adds contract 80 and property 80 on the compressor.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: LZ4 is opt-in and brings a third-party library (Design Choice 1).
TASK: Create the satellite package with the compressor, registration, tests and manifest, in two pull requests.
KEY RULES: Respect MaxDecompressedBytes; frame format must round trip; no reference from Encina.Messaging to the library; DI test with ValidateOnBuild.
REFERENCE FILES: src/Encina.Messaging/Compression/, an existing satellite package layout.
```

</details>

### Phase 4: RabbitMQ and Azure Service Bus (pull request 5, 13 files)

<details>
<summary>Tasks</summary>

1. Publishers gain `MessagePayloadCodec? codec = null`; RabbitMQ sets `BasicProperties.ContentEncoding`; Azure Service Bus sets the `content-encoding` application property on send, publish and schedule. A compression failure returns a `Left` and nothing is sent.
2. Unit tests (publish with and without codec, below threshold, failure), guard tests (null codec is accepted), contract and integration additions (with the `ContractTests.csproj` reference to `Encina.RabbitMQ`, absent today), both manifests (RabbitMQ publisher unit 95, guard 20; Azure Service Bus publisher unit 90, guard 15, integration 90, contract 90, none lowered).

Files: 2 publishers, 2 manifests, 2 unit, 2 guard, 2 integration, 2 contract, `ContractTests.csproj` (13).

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: The codec is registered by AddEncinaMessageCompression; publishers resolve it optionally.
TASK: Compress on publish in RabbitMQ and Azure Service Bus, with tests.
KEY RULES: Publishing is unchanged when no codec is registered (subscribers still reject marked payloads, Phases 5 and 6); failures are Left; never lower a coverage target; tests execute real publisher code.
REFERENCE FILES: src/Encina.RabbitMQ/RabbitMQMessagePublisher.cs, src/Encina.AzureServiceBus/AzureServiceBusMessagePublisher.cs.
```

</details>

### Phase 5: NATS and MQTT (pull request 6, 10 files)

<details>
<summary>Tasks</summary>

1. NATS: compress in `PublishAsync`, `JetStreamPublishAsync` and the request path; decompress the `RequestAsync` reply through the codec; header `content-encoding`.
2. MQTT: compress in `PublishAsync`; both subscription types decompress before `Deserialize` and fail the delivery per Design Choice 9; user property. With no codec registered they check `ContentEncodingMarker` and fail the delivery for a marked message; a unit test covers a marked message with no codec.
3. Unit, guard, integration tests (MQTT round trip through a broker), manifests (NATS publisher unit 95, guard 15, integration 30; MQTT publisher unit 85, guard 10, none lowered). Files: 2 publishers, 2 manifests, 2 unit, 2 guard, 2 integration (10).

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: MQTT is the first transport with an Encina subscriber that must decompress.
TASK: Wire the codec into NATS and MQTT, with tests.
KEY RULES: A decompression failure never reaches the handler and is logged by code; receive limit applied; no payload in logs.
REFERENCE FILES: src/Encina.NATS/NATSMessagePublisher.cs, src/Encina.MQTT/MQTTMessagePublisher.cs.
```

</details>

### Phase 6: SQS, SNS and Redis Pub/Sub (pull request 7, 11 files)

<details>
<summary>Tasks</summary>

1. SQS and SNS: all send paths including batch and FIFO; base64 when smaller (Design Choice 6); attribute `content-encoding`; the SQS attribute limit of 10 per message is checked.
2. Redis: the wrapper gains an encoding field; both subscribe methods decompress, and with no codec registered they fail a message whose wrapper is marked (unit test).
3. Unit, guard, integration (Redis; LocalStack for SQS), manifests (SQS unit 95, guard 10, integration 85, contract 75; Redis unit 70, guard 20, integration 85, none lowered).
4. `Encina.Redis.PubSub.csproj` references `Encina.Messaging` if not already added. Files: 2 publishers, 1 project file, 2 manifests, 2 unit, 2 guard, 2 integration (11).

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT: SQS, SNS and Redis carry text bodies.
TASK: Wire the codec with the text encoding of Design Choice 6, with tests.
KEY RULES: SQS size limits count the encoded text; keep MessageType and MessageId attributes; guard tests for null codec accepted.
REFERENCE FILES: src/Encina.AmazonSQS/AmazonSQSMessagePublisher.cs, src/Encina.Redis.PubSub/RedisPubSubMessagePublisher.cs.
```

</details>

### Phase 7: Benchmarks, documentation and ADR (pull request 8, 7 files)

Files: benchmark, load justification, guide, ADR, `transports.md`, `docs/INVENTORY.md`, changelog fragment.

<details>
<summary>Tasks</summary>

1. `tests/Encina.BenchmarkTests/Messaging/CompressionBenchmarks.cs` per algorithm and level (`BenchmarkSwitcher`, results in `artifacts/performance/`).
2. `tests/Encina.LoadTests/Messaging/Compression.md`: stateless compressors.
3. `docs/messaging/compression.md` (configuration, Kafka and Pulsar native settings, limits), ADR (number assigned when the ADR pull request opens), `docs/messaging/transports.md`, `changelog.d/258-message-compression.added.md`.
4. `docs/INVENTORY.md`. Planned transports, Zstd and the #1609 receive side stay in #4872.

Documentation by `docs-writer`, the fragment by `mechanical-fixer`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT: All transports are wired.
TASK: Add benchmarks, the load justification, the guide, the ADR and the changelog fragment.
KEY RULES: No hand-typed coverage or benchmark figures; English; never edit CHANGELOG.md.
REFERENCE FILES: tests/Encina.BenchmarkTests, docs/messaging/transports.md.
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Relevance | State |
|--------|-----------|-------|
| RFC 9110 section 8.4 (content codings) | Tokens `gzip`, `br` | `lz4` is not registered |
| RFC 1952 (gzip), RFC 7932 (Brotli) | Formats | Built into .NET |
| Kafka `compression.type` producer setting | Native path | Exposed by #252 |
| EIP Claim Check | Large payloads | #122 and #599 compress on their own path; unchanged |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| Transport publishers and MQTT, Redis subscribers | `src/Encina.*/` | Codec call sites |
| `EncryptingMessageSerializer` | `src/Encina.Messaging.Encryption/Serialization/` | Order rule under Design Choice 2 B |
| `MultiTenancyMarker`, `IRequestContextAccessor` | `src/Encina/Abstractions/` | Tenant tag |
| `TransportTelemetry` | planned by #725 | Spans |

### Event ID Allocation

Per #4790 (decided), the 12200-12999 tail is filled first; it has no free 50-id slot, so this plan takes the next free one.

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` (`MessagingCompression`, new) | 13550-13599, ids 13550-13553 | No 50-id slot of the tail is free; verified free on 2026-12-07 in `docs/plans` of `origin/main` and the open `docs/plan-*` heads; 13500-13549 is #253 |
| Transport packages | none | The codec logs; transports add no message |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Contract, codec, observability | 12 | Phases 1 and 2 |
| LZ4 package | 18 | Pull requests 3 and 4 |
| Transport changes | 28 | Phases 4 to 6 |
| PublicAPI and manifests | 20 | Per package |
| Tests | 30 | Unit, guard, contract, property, integration, benchmarks |
| Documentation and changelog | 6 | Phase 7 |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Complete implementation prompt</strong></summary>

```text
PROJECT CONTEXT: Encina publishers serialize JSON themselves; MQTT, Redis Pub/Sub and InMemory also subscribe; the other brokers are publish-only (#1609).
IMPLEMENTATION OVERVIEW: PR1 compressor contract with GZip and Brotli; PR2 codec, DI, metrics, EventIds 13550-13599; PR3-4 LZ4 satellite; PR5 RabbitMQ and Azure Service Bus; PR6 NATS and MQTT; PR7 SQS, SNS and Redis; PR8 benchmarks, docs, ADR, changelog.
KEY PATTERNS: Either<EncinaError, T>; off unless registered; decompression bounded by MaxDecompressedBytes; Internal category; content-encoding carrier per transport; no payload in logs; coverage targets never lowered.
REFERENCE FILES: src/Encina.Messaging/, src/Encina.MQTT/MQTTMessagePublisher.cs, src/Encina.Redis.PubSub/RedisPubSubMessagePublisher.cs.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Transport messages are not cached (cache compression is #274) |
| 2 | OpenTelemetry | ✅ | Compression metrics here; spans and send/receive tracing through #725 |
| 3 | Structured Logging | ✅ | 13550-13553; token and error code only |
| 4 | Health Checks | ❌ | Stateless codec; broker health checks already exist |
| 5 | Validation | ✅ | Options validated at start-up; bounded input size on decompression |
| 6 | Resilience | ❌ | No external call is added |
| 7 | Distributed Locks | ❌ | No shared state |
| 8 | Transactions | ❌ | Compression is part of one send |
| 9 | Idempotency | ❌ | Message ids are unchanged |
| 10 | Multi-Tenancy | ✅ | Tenant tag on metrics when multi-tenancy is on; payload headers belong to #4543 |
| 11 | Module Isolation | ❌ | No module data is read or written |
| 12 | Audit Trail | ❌ | No compliance decision |

---

## Prerequisites & Dependencies

- **#252** first for `EncinaKafkaOptions.CompressionType` (Design Choice 3) and because it edits the same publishers.
- **#725** for spans (metrics of this plan stand alone).
- **#1609** is not a blocker: publish-side compression works for every publisher; receive-side decompression for RabbitMQ, Kafka, NATS, Azure Service Bus and SQS exists only when #1609 adds consumers, which must call the codec (#4872).
- **#260** uses this codec for compressed CloudEvents and owns that combination (its Design Choice 12).
- **Related**: #253 (same publishers), #3379, #122, #599, #239.
- **Follow-up**: #4872 (planned transports, Zstd, #1609 receive side).

## Next Steps

1. The maintainer answers D1, D2, D3, D5 to D8 and D10 to D13 when work starts.
2. Verify the LZ4 library licence and the MQTT user-property support.
3. Land #252, then Phases 1 to 7.

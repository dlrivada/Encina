# Implementation Plan: Amazon Kinesis enhanced fan-out consumer (`RegisterStreamConsumer` and `SubscribeToShard`)

> **Issue**: [#4592](https://github.com/dlrivada/Encina/issues/4592)
> **Type**: Feature
> **Verified against**: origin/main `dd6017116` (2026-11-30)
> **Complexity**: Medium (5 phases, 5 pull requests of 13, 14, 9, 7 and 6 files)
> **Estimated Scope**: about 600 lines of production code and about 1,300 lines of tests
> **Family**: transport-new-2 follow-ups (#4592 this plan, #4593 Event Mesh adapters, #4597 and #4598 Dapr follow-ups). It extends the plan of #612 (the Kinesis transport) and uses #240 (the conformance base).

---

## Summary

The first release of `Encina.AmazonKinesis` (#612) reads each shard by polling `GetRecords`, which shares 2 MiB per second per shard among all consumers of the stream. The criterion "Enhanced fan-out support (optional)" was left out of the #612 plan because it is a second read path with its own failure handling. This issue adds it as an opt-in: a registered stream consumer with dedicated throughput, delivered by `SubscribeToShard`. State of `origin/main` (`dd6017116`):

- `src/` has no `Encina.AmazonKinesis` (grep of `src` for `Kinesis` finds nothing) and `Directory.Packages.props` pins no `AWSSDK.Kinesis`; the whole package is the plan of #612 (merged, code not on `main`). This plan therefore starts after #612 pull requests 1 to 7 are implemented and merged (Prerequisites) and edits files that plan creates: `EncinaAmazonKinesisOptions`, its validator, the consumer host and shard reader of its pull requests 4 and 5, the health check and metrics of its pull request 6, and the conformance and integration tests of its pull request 7.
- The #612 plan verified on 2026-11-23, by downloading the package, that `AWSSDK.Kinesis` 4.1.1 (Apache-2.0, net10.0) exposes `RegisterStreamConsumerAsync` and `SubscribeToShardAsync`. The repository already runs a pinned LocalStack (`LocalStackFixture`, `localstack/localstack:4.14.0`, collection `Cloud-LocalStack`); whether it supports `SubscribeToShard` is recorded by the probe test of #612 pull request 7 and again in Phase 4 here.
- The issue says the log range is `AmazonKinesis` 40060-40079. That block belongs to Kafka: the registry reserves `40050-40099` for `Kafka` (`docs/engineering/eventid-block-registry.md`, Blocks table, #4007 TR-1). The #612 plan registers `AmazonKinesis` as 40610-40629 and uses 40610-40627, so this plan takes the two spare ids 40628-40629 (Event ID Allocation).
- Tenancy and module metadata of the Kinesis envelope is #4363 (open, covers Dapr, ZeroMQ, Event Hubs and Kinesis); this plan adds no tenant tag. `ITenantContext` does not exist (grep of `src`); `MultiTenancyMarker` (`src/Encina/Abstractions/MultiTenancyMarker.cs`) is the tenancy signal and is not read here.

Delivered: option `UseEnhancedFanOut` with `ConsumerName`-based registration (`CreateConsumerIfMissing`, `ConsumerActivationTimeout`), a stream consumer registrar, an enhanced fan-out shard reader that re-subscribes when the service ends a subscription, the read-path tag on the existing telemetry, health state, two log messages, unit, guard, contract and integration tests (with the conformance base of #240 run with the option on), and documentation. Checkpoints and shard assignment stay exactly as in #612: the lease and checkpoint table owns who reads which shard; only how a held shard is read changes.

**Provider category**: Messaging transports (AGENTS.md section 5). One provider (Amazon Kinesis); the category rule is met by #612 and this plan adds no second transport. The cloud-tied transport is tested with the local emulator.

**Shared pieces (family)**: #612 owns the package, the options class, the host, the reader contract, the lease table and the health check; this plan only adds to them. #240 owns the conformance base. The EventId range `AmazonKinesis` 40610-40629 is #612's; this plan claims its two spare ids. Order: after #612 pull request 7.

---

## Design Choices

<details>
<summary><strong>1. Who registers the stream consumer (Dilemma D1, the issue's own)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The transport registers the consumer at start when an opt-in option `CreateConsumerIfMissing` is true (default false), and otherwise only requires it to exist** | One setting; works in tests and development; the default needs no extra permission | With the opt-in on the application needs `kinesis:RegisterStreamConsumer`, which operations often withhold |
| **B) The consumer is always provisioned outside the application (infrastructure as code); the option only names it** | Least privilege everywhere; no registration code | One more setup step; a clear error is needed when the consumer is missing |

### Chosen Option: **A, with B available by leaving the opt-in off** (recommended, pending the maintainer)

### Rationale

A wins for development and small deployments; B wins for production accounts with separated permissions, and it is what the default does (`CreateConsumerIfMissing` false, as `CreateLeaseTableIfMissing` of #612 is false). The registrar never deregisters a consumer: all instances of an application share the `ConsumerName`, so one instance shutting down must not remove it for the others, and deregistering is an operator action. A missing consumer with the opt-in off is `encina.kinesis.consumer_missing`, logged and shown by the health check, never a silent fallback.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. When a held shard cannot be read through its subscription (Dilemma D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Retry the registration or subscription with a capped backoff; the shard is not read meanwhile; the failure is logged by code and the health check is unhealthy** | One read path per run, so the behavior is predictable and the checkpoint has one writer; nothing is hidden | A stuck subscription (for example the consumer limit of the stream) stops reads of that shard until it is fixed |
| **B) Fall back to the polling reader of #612 for that shard until the subscription works, then switch back** | Reads continue during an incident | Two read paths in one run; the dedicated throughput is silently lost; switching back needs a hand-over of the position |

### Chosen Option: **A, retry and report, no fallback** (recommended, pending the maintainer)

### Rationale

A wins for operators who chose enhanced fan-out because the shared 2 MiB per second is not enough: a silent fallback to the shared path would bring the problem back unseen; B wins when availability of reads matters more than throughput during an AWS incident. Cancellation of the stopping token ends the loop and is never counted as a failure (ADR-062 R5).

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Re-subscribing when the service ends a subscription</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Subscribe again as soon as the event stream ends (the service ends every subscription after five minutes, or earlier on an error), starting `AFTER_SEQUENCE_NUMBER` at the last continuation sequence number delivered and checkpointed** | The only correct way: a shard has at most one active subscription per consumer, so a second call while one is open fails; no gap and no duplicate beyond the at-least-once rule | The reader must treat a normal end as "reconnect", not as an error |
| **B) Close the stream proactively before the five minutes and subscribe again** | Looks like the issue's wording "before the limit" | Needs a client-side timer for a limit the service already enforces; a close and re-open races the service's own end |

### Chosen Option: **A, re-subscribe on the end of the stream**

### Rationale

The Kinesis Client Library (Java, version 2) re-subscribes from its fan-out publisher when a subscription completes, and the AWS documentation of `SubscribeToShard` limits a consumer to one active subscription per shard for five minutes; both make A the only option that keeps the position without error. The issue's "before the five-minute limit" is met by re-subscribing at the limit with no read gap.

**Class:** Settled
**Settled by:** Amazon Kinesis Client Library 2.x `FanOutRecordsPublisher` and the AWS Kinesis `SubscribeToShard` documentation (one active subscription per consumer and shard, five minutes)

</details>

<details>
<summary><strong>4. Error codes and their categories</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Four codes in `AmazonKinesisErrorCodes.cs`, each created with the named `category:` argument: `encina.kinesis.consumer_registration_failed` `Internal` (R4), `encina.kinesis.consumer_missing` `Internal` (R1, a configuration entry), `encina.kinesis.consumer_activation_timeout` `Timeout` (R7), `encina.kinesis.subscribe_to_shard_failed` `Internal` (R4)** | Every code has the category its ADR-062 rule names; the codes are logged and shown by the health check, never returned to a caller of a background loop | Four new constants |
| **B) Reuse `encina.kinesis.subscribe_failed` of #612 for all of them** | No new constants | The health check and logs cannot tell a missing consumer from a throttled subscription |

### Chosen Option: **A, four codes with named categories**

### Rationale

ADR-062 R1 makes a missing configuration entry `Internal`, R4 makes provider failures `Internal` (never 501), R7 makes `timeout` `Timeout`; `FailedPrecondition` is forbidden before #3420 (R2). No message carries a stream, consumer name or exception text (AGENTS.md section 3, `EncinaError.Message` rule).

**Class:** Trivial
**Settled by:** ADR-062 rules R1, R2, R4 and R7; AGENTS.md section 3 (`EncinaError.Message` never reaches logs)

</details>

<details>
<summary><strong>5. Where the enhanced path is tested</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Unit tests over a substituted subscriber seam for every branch, plus LocalStack contract and integration tests if the probe shows `SubscribeToShard` is supported; otherwise those two flags are not claimed and the gap is listed in the pull request and the README** | Honest coverage; no cloud account; follows the local-emulator rule | The real event stream is untested when LocalStack lacks the call |
| **B) Run the integration tests against real AWS** | Tests the real service | A cloud service without a free local emulator is outside 1.0 testing (SPEC-000 section 6, DEC-009); credentials in CI |

### Chosen Option: **A, emulator or a listed gap**

### Rationale

AGENTS.md section 5 says the cloud-tied transports are tested with local emulators (LocalStack for AWS), which excludes B whatever the answers to D1 and D2.

**Class:** Settled
**Settled by:** AGENTS.md section 5 (Transports row: cloud-tied ones are tested with local emulators); SPEC-000 DEC-009

</details>

---

## Implementation Phases

### Phase 1: Options and the stream consumer registrar (pull request 1)

> **Goal**: the opt-in option, its validation and the registrar. Prerequisite: #612 pull requests 1 to 6 merged.

<details>
<summary>Tasks</summary>

1. `EncinaAmazonKinesisOptions` gains `UseEnhancedFanOut` (default false), `CreateConsumerIfMissing` (default false) and `ConsumerActivationTimeout` (default 60 seconds); `ConsumerName` already exists in #612. `EncinaAmazonKinesisOptionsValidator` requires a non-blank `ConsumerName` of 1 to 128 characters from `[A-Za-z0-9_.-]` when `UseEnhancedFanOut`, a positive timeout, and rejects `CreateConsumerIfMissing` without `UseEnhancedFanOut`. No secret is added.
2. `KinesisStreamConsumerRegistrar` (internal, with an internal interface): `DescribeStreamSummaryAsync` for the stream ARN, `DescribeStreamConsumerAsync`; when the consumer is missing and `CreateConsumerIfMissing`, `RegisterStreamConsumerAsync` (an already existing consumer from a concurrent instance is treated as found), then polls until `ACTIVE` bounded by `ConsumerActivationTimeout` on `TimeProvider`; returns the consumer ARN as `Either<EncinaError, string>`. It never deregisters (Design Choice 1).
3. Codes added to `AmazonKinesisErrorCodes.cs` (Design Choice 4), `Log.cs` 40628 (consumer ready, Information, no names), DI (`TryAddSingleton` of the registrar; the DI test builds the provider with `ValidateOnBuild` and `ValidateScopes`), the claim row `AmazonKinesis | 40628-40629 | #4592` in the "Plan claims inside existing ranges and blocks" table of `docs/engineering/eventid-block-registry.md` (through `docs-writer`), and the `PublicAPI.Unshipped.txt` lines for the three options members (through `mechanical-fixer`).
4. Tests: `KinesisStreamConsumerRegistrarTests` (unit over substituted `IAmazonKinesis` and a fake clock: found, missing with opt-in off, registered, concurrent registration, activation timeout, cancellation propagates), `EncinaAmazonKinesisOptionsTests` edit, registration test edit, guard edit, manifest edit.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina.AmazonKinesis (#612) is merged: options, validator, publisher, shard reader, leases, health check. Enhanced fan-out is opt-in and needs a registered stream consumer.
TASK: Add UseEnhancedFanOut, CreateConsumerIfMissing and ConsumerActivationTimeout with validation, the internal consumer registrar, four error codes, the log message 40628 and their tests.
KEY RULES: no secret in options; ADR-062 categories named in code (Internal R4, Internal R1, Timeout R7); constant error messages, no stream or consumer name in a message; time only through TimeProvider; cancellation propagates, never a Left; never deregister; TryAdd registrations with a DI test (ValidateOnBuild, ValidateScopes); PublicAPI, manifest and changelog through mechanical-fixer, the registry row through docs-writer.
REFERENCE FILES: src/Encina.AmazonKinesis (after #612), src/Encina.AmazonSQS/EncinaAmazonSQSOptionsValidator.cs, docs/engineering/eventid-block-registry.md.
```

</details>

---

### Phase 2: The enhanced fan-out shard reader (pull request 2)

> **Goal**: a held shard is read through `SubscribeToShard` when the option is on. Prerequisite: Phase 1 and #612 pull request 5 (leases).

<details>
<summary>Tasks</summary>

1. `IKinesisShardReadLoop` (internal): the one operation the consumer host calls per held shard. The polling `KinesisShardReader` of #612 pull request 4 implements it (an edit, behavior unchanged), the host takes a read-loop factory selected by `UseEnhancedFanOut`, and a unit test proves the polling path is unchanged.
2. `KinesisEnhancedFanOutShardReader` (internal) behind a seam `IKinesisEventStreamSubscriber` that wraps the SDK's concrete event stream (a probe test at the start of the pull request, recorded in it, confirms the pinned SDK's request and stream shapes, as #242 does for its subscribe seam): start position from the checkpoint (`AFTER_SEQUENCE_NUMBER`) or `TRIM_HORIZON` when none, as the polling reader does; each event's records go through the handler, retry and dead-letter path of #612 and the checkpoint advances only as there (after success or a successful dead-letter write); the continuation sequence number carries the position across subscriptions; the end of the stream re-subscribes at once (Design Choice 3); a child-shard list on a closed shard marks it complete for the shard sync of #612. Records are consumed one event at a time, so a slow handler slows the stream through HTTP/2 flow control and nothing is buffered without bound.
3. Failure handling per Design Choice 2: the loop catches per iteration and never lets an exception escape; a failed subscribe or a stream error is `encina.kinesis.subscribe_to_shard_failed`, retried with a capped backoff, logged as 40629 (Warning: code, shard index never the shard id value), and reported to the health state; the stopping token ends the loop.
4. `Log.cs` 40629 (subscription ended abnormally or could not be re-established); `AmazonKinesisMetrics` gains the tag `read_path` (`polling` or `enhanced_fan_out`) on the existing `processed` and `dead_lettered` counters and the spans (no new instrument; the `Encina.OpenTelemetry` subscription is unchanged); DI registers the factory and the subscriber seam with `TryAdd`.
5. Tests: `KinesisEnhancedFanOutShardReaderTests` (unit over the seam and a fake clock: position carried across subscriptions, resubscribe on end, handler failure retried then dead-lettered, checkpoint only after success, closed shard with children, backoff on failure, cancellation), `KinesisReadLoopSelectionTests`, `AmazonKinesisDiagnosticsTests` edit, registration test edit, manifest edit.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Phase 1 is merged. The consumer host of #612 reads held shards with KinesisShardReader (GetRecords loop) and owns leases, checkpoints, retry and dead lettering.
TASK: Extract the per-shard read loop behind an internal interface, add the enhanced fan-out reader behind an SDK seam, select it with UseEnhancedFanOut, and test every branch.
KEY RULES: a checkpoint advances only after success or a successful dead-letter write; a record is never skipped silently; loops catch per iteration and never let an exception escape; cancellation ends the loop and is not a failure; one subscription per shard at a time; no fallback to polling; no stream, shard id value, consumer name or exception message in logs or tags; time through TimeProvider; CRAP <= 10 (small private methods).
REFERENCE FILES: src/Encina.AmazonKinesis/KinesisShardReader.cs (after #612), docs/plans/amazon-kinesis-implementation-plan-612.md (phases 4 and 5), docs/plans/dapr-pubsub-implementation-plan-242.md (the SDK seam and probe).
```

</details>

---

### Phase 3: Health state (pull request 3)

> **Goal**: the health check is unhealthy when a subscription cannot be re-established.

<details>
<summary>Tasks</summary>

1. `IKinesisReadPathHealth` (public interface, `bool IsHealthy { get; }`) and an internal singleton implementation the reader writes (healthy after a successful subscription or when the option is off; unhealthy after the retries of Design Choice 2 start, and while a missing consumer is reported). The existing `AmazonKinesisHealthCheck` (#612 pull request 6) takes the interface as a new constructor parameter (a public constructor never takes the internal type) and adds the state to its result text by check name only; its `DescribeStreamSummaryAsync` check stays.
2. DI registers the implementation with `TryAddSingleton`; the registration test resolves the health check with `ValidateOnBuild` and `ValidateScopes`.
3. Tests: `AmazonKinesisHealthCheckTests` edit (healthy, unhealthy by state), `KinesisReadPathHealthTests`, guard edit (null state throws), manifest edit, `PublicAPI.Unshipped.txt` (through `mechanical-fixer`).

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: The enhanced reader writes failure state; the health check of #612 only calls DescribeStreamSummary.
TASK: Add the public health-state interface, its internal implementation and the health check change, with tests.
KEY RULES: the result text names the check and the exception type only, never an error message; a public constructor never takes an internal type; TryAdd with a DI test.
REFERENCE FILES: src/Encina.AmazonKinesis/Health/AmazonKinesisHealthCheck.cs (after #612), src/Encina.Messaging/Health.
```

</details>

---

### Phase 4: Contract and integration tests (pull request 4)

> **Goal**: the conformance base passes with the option on, or the gap is listed.

<details>
<summary>Tasks</summary>

1. A probe test, first, records whether the pinned LocalStack supports `RegisterStreamConsumer`, `DescribeStreamConsumer` and `SubscribeToShard` (the #612 probe of its pull request 7 recorded the last one); the result is written in the pull request.
2. When supported: `AmazonKinesisEnhancedFanOutConformanceTests`, a subclass of `TransportConformanceContractBase` (#240) with `UseEnhancedFanOut` and `CreateConsumerIfMissing` on, in `[Collection(LocalStackFixture.CollectionName)]`; `AmazonKinesisEnhancedFanOutIntegrationTests` (`[Trait("Category","Integration")]`, `[Trait("Transport","AmazonKinesis")]`): records arrive through the subscription, a restart resumes from the checkpoint, the consumer is registered once by two instances, a missing consumer with the opt-in off is reported unhealthy. The `LocalStackFixture` change (an additive `RegisterStreamConsumer` helper) and the project references are counted here.
3. When not supported: no contract or integration targets are entered, the pull request lists the gap and the README says enhanced fan-out is unit tested only; the files of this phase shrink to the probe.
4. One manifest edit entering the contract and integration targets of the table below with their justifications (and nothing for a flag that has no test file in this pull request).

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: Phases 1 to 3 are merged. LocalStackFixture and the Cloud-LocalStack collection exist (#612 pull request 7).
TASK: Write the probe test and, when LocalStack supports the calls, the conformance subclass and the integration tests for the enhanced path.
KEY RULES: shared [Collection] fixtures only, never a per-class container; ClearAllDataAsync in InitializeAsync; no Thread.Sleep; no skipped test: a test that cannot run is not written and the gap is listed; targets never go down.
REFERENCE FILES: tests/Encina.IntegrationTests/MessageBrokers/AmazonSQS, docs/plans/amazon-kinesis-implementation-plan-612.md (phase 7), docs/plans/redis-streams-implementation-plan-240.md.
```

</details>

---

### Phase 5: Documentation and finalization (pull request 5)

<details>
<summary>Tasks</summary>

1. The `Encina.AmazonKinesis` README and its configuration guide gain a section: the options, the permissions needed (`kinesis:DescribeStreamConsumer`, `kinesis:SubscribeToShard`, and `kinesis:RegisterStreamConsumer` only with `CreateConsumerIfMissing`), the stream quotas of AWS (consumers per stream and subscriptions per second per shard, read again from the AWS documentation when the section is written), the no-fallback and no-deregister rules, and the LocalStack gap if any. XML documentation on the three new options members and the health interface; changelog fragment `changelog.d/4592-kinesis-enhanced-fan-out.added.md` (through `mechanical-fixer`); `docs/INVENTORY.md` unchanged (no new package); Load and Benchmark justification `.md` files (throughput is the service's).
2. Per-file targets, each set by the pull request that carries its test file (`--` means the flag is not claimed for that file):

   | File (pull request) | Unit | Guard | Contract | Property | Integration | Justification |
   |------|-----:|------:|---------:|---------:|------------:|---------------|
   | `KinesisStreamConsumerRegistrar.cs` (1) | 92 | 0 | 0 | 0 | 50 in 4 | A substituted client drives every branch; guard 0 because the type is internal and #612 sets guard 0 for its internal lease manager for the same reason; the integration target lands with its test file in pull request 4 |
   | `KinesisEnhancedFanOutShardReader.cs` (2) | 88 | 0 | 40 in 4 | 0 | 55 in 4 | The seam lets unit tests reach retry, resubscribe and checkpoint branches; the real event stream is reached only by the contract and integration tests |
   | Read-loop selection and factory (2) | 95 | 0 | 0 | 0 | 0 | A small switch on one option, fully unit tested; internal |
   | `Diagnostics` and `Log.cs` edits (2) | 90 | 0 | 0 | 0 | 0 | Tag and generated methods called by the reader |
   | `KinesisReadPathHealth.cs` (3) | 100 | 0 | 0 | 0 | 0 | One state holder, internal |
   | `AmazonKinesisHealthCheck.cs` (3, edit) | 90 | 40 | 0 | 0 | 50 | The new constructor parameter is guarded (guard 40); healthy and unhealthy branches unit tested |
   | Options, validator, `AmazonKinesisErrorCodes.cs` (1, edits) | 100 | 0 | 0 | 0 | 0 | New rules and constants asserted one by one; no new guarded parameter |

   No row of `Encina.AmazonKinesis.json` exists on `main` (the manifest is created by #612 pull request 1); the edited files keep the targets that plan sets and none is lowered.
3. Build and test verification: zero warnings; every flag of every file at its target; `coverage-report.cs --check-justifications`; the local CRAP gate on the touched methods.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: The enhanced path and its tests are merged (or the LocalStack gap is recorded).
TASK: Hand the README and configuration guide to docs-writer, the changelog fragment and the justification files to mechanical-fixer, and run the coverage and CRAP checks.
KEY RULES: documentation never types coverage figures (covref markers); say what is not covered if LocalStack lacks the call; no private application names; never edit CHANGELOG.md.
REFERENCE FILES: .claude/skills/encina-docs/SKILL.md, changelog.d/README.md, src/Encina.AmazonKinesis/README.md (after #612).
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard / Spec | Relevance | Notes |
|-----------------|-----------|-------|
| `AGENTS.md` sections 3, 5, 6, 7, 9 | Background loops never throw, errors never swallowed, transport category and emulators, 12 functions, EventIds, coverage | Phases 1 to 5 |
| SPEC-000 DEC-009 and section 6 | Cloud transports tested with local emulators; no cloud service without one | Design Choice 5 |
| ADR-062, ADR-054 D2 and D4 | Error categories R1, R2, R4, R5, R7; trace links; tenant tags (none here) | Design Choice 4 |
| AWS Kinesis Data Streams enhanced fan-out | Registered consumers, `SubscribeToShard` (one subscription per consumer and shard, five minutes), consumer and subscription quotas | Design Choices 1 to 3 |
| Amazon Kinesis Client Library 2.x | Comparable product that re-subscribes from the continuation sequence number | Design Choice 3 |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `Encina.AmazonKinesis` (planned, #612) | `src/Encina.AmazonKinesis/` (not on `origin/main`) | Options, host, shard reader, leases, checkpoints, health check, metrics: all edited, none created |
| `LocalStackFixture` and `Cloud-LocalStack` collection | `tests/Encina.TestInfrastructure`, `tests/Encina.IntegrationTests/MessageBrokers/AmazonSQS/LocalStackCollection.cs` | Emulator for the contract and integration tests |
| `TransportConformanceContractBase` (planned, #240) | `tests/Encina.ContractTests/` (not on `origin/main`) | Run with the option on |
| `EncinaAmazonSQSOptionsValidator` | `src/Encina.AmazonSQS/EncinaAmazonSQSOptionsValidator.cs` | Pattern for the validator additions |
| `EventIdRanges` and the registry | `src/Encina/Diagnostics/EventIdRanges.cs`, `docs/engineering/eventid-block-registry.md` | Claim row for 40628-40629 |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `AmazonKinesis` (#612) | 40628-40629 | The two spare ids of the range 40610-40629 that the #612 plan registers (ids 40610-40627 used there); 40628 consumer ready (Phase 1), 40629 subscription ended abnormally (Phase 2). The registry on `main` has no `AmazonKinesis` row yet (#612 pull request 2 registers it), so the claim row is added to the "Plan claims inside existing ranges and blocks" table in Phase 1. A need for more than two ids is not planned; if one appears the orchestrator assigns the next block of the Transports zone. The issue's 40060-40079 is not used (it lies inside Kafka's reserved 40050-40099) |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Production code | 6 | registrar, read-loop interface, enhanced reader, subscriber seam, health-state interface and implementation (plus edits to the options, validator, codes, `Log`, host, metrics, health check, DI) |
| Tests | 9 | registrar, reader, selection, health state, conformance subclass, integration test, probe, 2 edited test files counted in the pull requests |
| **Pull request 1** | **13** | options edit, validator edit, registrar, codes edit, `Log` edit, DI edit, `PublicAPI.Unshipped.txt`, registrar test, options test edit, registration test edit, guard edit, manifest edit, registry doc edit; about 600 lines |
| **Pull request 2** | **14** | read-loop interface, polling reader edit, host edit, enhanced reader, subscriber seam, codes edit, `Log` edit, metrics edit, DI edit, reader tests, selection test, diagnostics test edit, registration test edit, manifest edit; about 1,000 lines |
| **Pull request 3** | **9** | health-state interface, implementation, health check edit, DI edit, health test edit, state test, guard edit, manifest edit, `PublicAPI.Unshipped.txt`; about 350 lines |
| **Pull request 4** | **7** | probe test, conformance subclass, integration test, fixture edit, `ContractTests.csproj` and `IntegrationTests.csproj` edits (if absent), manifest edit; about 600 lines |
| **Pull request 5** | **6** | README edit, configuration guide, changelog fragment, load and benchmark justification files, `docs/` index row; about 300 lines |

Implementers and callers: the polling reader is the only implementer of `IKinesisShardReadLoop`, edited in pull request 2 together with its one caller, the consumer host; `AmazonKinesisHealthCheck` gains one constructor parameter and is created only by DI (verified by grep when pull request 3 starts, `new AmazonKinesisHealthCheck(` sites in tests are listed in that pull request). Each pull request builds alone in order 1 to 5.

---

## Combined AI Agent Prompts

<details>
<summary>Combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina is a pre-1.0 .NET 10 / C# 14 library; no backward compatibility, zero warnings, ROP (Either<EncinaError, T>). Encina.AmazonKinesis (#612) reads shards by polling GetRecords with leases and checkpoints in DynamoDB; this issue adds an opt-in enhanced fan-out read path.

IMPLEMENTATION OVERVIEW: PR1 options, validation, consumer registrar, codes, log 40628; PR2 read-loop interface and the enhanced reader with re-subscription and the read_path tag, log 40629; PR3 health state; PR4 probe, conformance and integration tests (or the listed gap); PR5 documentation. Dilemmas D1 and D2 are implemented as the maintainer answers, the recommended options until then.

KEY PATTERNS: one read path per run, no fallback; re-subscribe on the end of the stream from the continuation sequence number; checkpoint only after success or a successful dead-letter write; loops catch per iteration; cancellation is never a failure; named ADR-062 categories; constant error messages, no names or exception text logged; TimeProvider for time; TryAdd with a DI test; a public constructor never takes an internal type; targets never go down; CRAP <= 10.

REFERENCE FILES: docs/plans/amazon-kinesis-implementation-plan-612.md, src/Encina.AmazonSQS, tests/Encina.IntegrationTests/MessageBrokers/AmazonSQS, docs/engineering/eventid-block-registry.md.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | A transport does not cache messages. |
| 2 | OpenTelemetry | ✅ | Reuses the `Encina.AmazonKinesis` source and meter of #612 and adds the `read_path` tag; no tenant tag (ADR-054 D4, #4363). |
| 3 | Structured Logging | ✅ | Two ids, 40628-40629, inside the `AmazonKinesis` range of #612; error codes only. |
| 4 | Health Checks | ✅ | Unhealthy when a subscription cannot be re-established or the consumer is missing (Phase 3). |
| 5 | Validation | ❌ | Option validation at startup only (Phase 1). |
| 6 | Resilience | ⏭️ | The decorator model of #742 and the Kinesis resilience in #4363; the reader's own backoff is Design Choice 2. |
| 7 | Distributed Locks | ❌ | Shard ownership stays the lease table of #612; no `IDistributedLockProvider`. |
| 8 | Transactions | ❌ | The checkpoint is the only commit point. |
| 9 | Idempotency | ✅ | The message id travels in the envelope of #612; at-least-once delivery means a record can repeat after a restart. |
| 10 | Multi-Tenancy | ⏭️ | #4363 (tenant and module metadata of the new transports). |
| 11 | Module Isolation | ⏭️ | #4363. |
| 12 | Audit Trail | ❌ | Transport is infrastructure. |

---

## Prerequisites & Dependencies

- **Blocking**: #612 pull requests 1 to 7 (the package, the host, leases, health check and the LocalStack tests) for every pull request; #240 pull request 5 (the conformance base) for Phase 4.
- **Related, not blocking**: #4363 (tenant and module metadata, resilience of the new transports), #742 (resilience decorators), #725 (transport telemetry), #4593 (an Event Mesh adapter for Kinesis reads through the publisher and is unaffected by the read path).
- **Sibling plans**: #237 and #612 answer the same provisioning question (`CreateConsumerIfMissing` follows `CreateLeaseTableIfMissing`).

---

## Next Steps

1. Ask the maintainer D1 and D2 when work on #4592 starts; record the answers in `## Maintainer Decisions`.
2. Pull request 1: options and registrar (13 files), after #612 pull request 7.
3. Pull requests 2 and 3: the enhanced reader (14) and the health state (9).
4. Pull requests 4 and 5: probe and contract and integration tests (7), documentation (6).

# ADR-050: A Module May Require Other Modules When It Needs Them for Its Guarantees

## Status

**Accepted** - 2026-10-17, issue [#2381](https://github.com/dlrivada/Encina/issues/2381). The general rule was decided by the maintainer on 2026-10-16 (decision 1, option a, in the comment thread of [#2239](https://github.com/dlrivada/Encina/issues/2239)). The enforcement mechanism (Option A) was decided by the maintainer on 2026-10-17; the other seven design choices were settled by elimination the same day and are recorded under "Sub-decisions" below.

> **Amendment 2026-10-24 ([#2691](https://github.com/dlrivada/Encina/issues/2691), [ADR-055](055-resilience-family.md)):** the closed list gains one conditional requirement, Messaging requires `Encina.Resilience` when `RecoverabilityOptions.ImmediateRetries > 0` (registration error), and the Resilience row names the modules `Encina.Resilience` and Http.Resilience in place of Polly and Extensions.Resilience. Recoverability's immediate and delayed phases are one retry layer in two phases, not two stacked layers.
>
> **Amendment 2026-10-26 ([#2248](https://github.com/dlrivada/Encina/issues/2248)):** the "Delayed retries (Recoverability)" row is resolved. `RecoverabilityOptions.EnableDelayedRetries` now defaults to `false`, so the `IDelayedRetryStore` requirement becomes conditional on that flag (with the flag on, the store and an `IDelayedRetryMessageFactory` are required even when `DelayedRetries` is empty). Until the [#2382](https://github.com/dlrivada/Encina/issues/2382) validator exists, an internal hosted check in `Encina.Messaging` (`DelayedRetryStartupCheck`) fails the startup with `InvalidOperationException`, and it migrates into that validator.

## Context

`AGENTS.md` section 3 used to say that every messaging pattern is optional and disabled by default, and that no pattern may be made mandatory. Applied to every module without exception, that rule makes several guarantees false: an Outbox without a transaction, a row-claiming lock or a transport publisher does not deliver "at least once"; a compliance gate without an audit store cannot prove anything; an in-memory key or nonce store loses data on restart. The module dependency matrix study of 2026-10-16 (summarised in [#2239](https://github.com/dlrivada/Encina/issues/2239)) found these cases.

The pay-for-what-you-use principle (every feature opt-in) is still correct for everything a module does not need. The conflict is only about what a module needs for the guarantee it advertises.

## Decision

**A module MAY require other modules when it needs them for its guarantees.** Opt-in remains the rule for everything a module does not need.

Definitions:

| Term | Meaning |
| --- | --- |
| Required | The module's guarantee is false without the other module. Enabling the module without it is a startup error. |
| Conditional | Required only under a stated condition (multi-instance, multi-tenant, personal data, an environment other than Development). The condition is written in the table. |
| Forbidden | Enabling both modules together breaks a guarantee. The combination is a startup error. |

Rules:

1. The closed list of required, conditional and forbidden modules of each module is the table in this ADR. A requirement that is not in the table does not exist; adding one is an amendment to this ADR.
2. Each row is enforced by the earliest safe mechanism of the next section. Every failure names the module, the requirement and ADR-050, and says how to add the missing module. The startup validator is implemented by [#2382](https://github.com/dlrivada/Encina/issues/2382).
3. Enforcement is by `TryAdd` registration, startup validation or a registration error, never by a silent default: a module never starts in a state where its guarantee is false without saying so.

### Closed list per module

Reading the columns:

- "Condition" is `Required` when the requirement always applies, otherwise the exact condition (multi-instance, multi-tenant, personal data, an environment other than Development, a feature switched on).
- "Mechanism" is one of the three mechanisms of the next section and is binding, like the rest of the row.
- A name followed by "planned (#n)" does not exist in `src/` yet; the issue delivers it, and the row is enforced when it lands.
- "(decision pending, #n)" marks a requirement whose options the maintainer has not chosen; the row is final only after that issue records the choice.
- Rows that follow sub-decisions 2 and 5 are listed per module: every module that ships an in-memory key, token, nonce, chain or store carries the Development-only rule in its own row.

| Module | Requires | Forbids | Condition | Mechanism | Source |
| --- | --- | --- | --- | --- | --- |
| Event sourcing (`Encina.Marten`) | Outbox (`OutboxStoreMarten`, planned (#2383), written in the Marten session); Inbox for domain events, enlisted in the Marten transaction as [ADR-048](048-inbox-record-vs-business-transaction.md) defines; Recoverability and Dead Letter Queue; processor health and metrics ([#2396](https://github.com/dlrivada/Encina/issues/2396)); multi-instance coordination ([#1251](https://github.com/dlrivada/Encina/issues/1251)) | `TransactionPipelineBehavior` (the Marten session is already transactional) | Required. Conditional: multi-tenancy, scheduling. Multi-instance is always assumed; there is no single-instance opt-out for this row | Outbox, Inbox, Recoverability, Dead Letter Queue, multi-instance coordination, processor health and metrics: startup validation of the resolved implementation (several providers, in-memory defaults). `TransactionPipelineBehavior`: registration error from both modules' `AddEncina*` methods, and startup validation when the order of the two calls cannot decide it | [#2239](https://github.com/dlrivada/Encina/issues/2239), [#2383](https://github.com/dlrivada/Encina/issues/2383) |
| Pipeline core | Stage-order contract (planned (#2184), ADR-049 reserved) | The same behavior registered twice | Required | Registration error (idempotent registration, [#1784](https://github.com/dlrivada/Encina/issues/1784)) | [#2184](https://github.com/dlrivada/Encina/issues/2184) |
| Transactions (ADO.NET, Dapper, EF Core) | A transaction accessor shared with the stores | Marten; MongoDB without a replica set | Required | Startup validation (the stores resolve the accessor of the transaction; several providers). The Marten pair follows the event-sourcing row | [#2382](https://github.com/dlrivada/Encina/issues/2382), [#2239](https://github.com/dlrivada/Encina/issues/2239) |
| Outbox | Transactions, so the write joins the business transaction ([#718](https://github.com/dlrivada/Encina/issues/718)); row claiming or a lock ([#1251](https://github.com/dlrivada/Encina/issues/1251)); Dead Letter Queue; processor health ([#2396](https://github.com/dlrivada/Encina/issues/2396)); transport publisher (planned (#2385)) | The CDC outbox handler together with the polling processor ([#1968](https://github.com/dlrivada/Encina/issues/1968)) | Required. Conditional: multi-tenancy (`TenantId` on the row) | Startup validation (ten database providers plus in-memory default). The CDC pair is a registration error, order-independent as described below | [#718](https://github.com/dlrivada/Encina/issues/718), [#1251](https://github.com/dlrivada/Encina/issues/1251), [#2385](https://github.com/dlrivada/Encina/issues/2385) |
| Inbox | Transactions ([ADR-048](048-inbox-record-vs-business-transaction.md)); purge processor ([#1969](https://github.com/dlrivada/Encina/issues/1969)) | | Required. Conditional: row claiming or a lock when consumers run concurrently ([#2401](https://github.com/dlrivada/Encina/issues/2401)) | Startup validation (several providers, in-memory default) | [#2401](https://github.com/dlrivada/Encina/issues/2401), [#1969](https://github.com/dlrivada/Encina/issues/1969) |
| Saga | Saga state persistence results honoured ([#1581](https://github.com/dlrivada/Encina/issues/1581)); concurrency control on the saga row (planned, [#2213](https://github.com/dlrivada/Encina/issues/2213)); timeout processor ([#2208](https://github.com/dlrivada/Encina/issues/2208)) | | Required. Conditional: Outbox when the saga sends messages; lock when timeouts run on several instances; multi-tenancy | Startup validation (several store providers) | [#1581](https://github.com/dlrivada/Encina/issues/1581), [#2208](https://github.com/dlrivada/Encina/issues/2208) |
| Routing slips, choreography | A persistent `IRoutingSlipStore` (no implementation exists; [#590](https://github.com/dlrivada/Encina/issues/590) (planned)) | | Required | Startup validation (no store registered) | Module dependency study of 2026-10-16 |
| Scheduling | Row claiming or a lock ([#1251](https://github.com/dlrivada/Encina/issues/1251)); idempotent dispatch ([#735](https://github.com/dlrivada/Encina/issues/735)); a default `ICronParser` (planned (#1222)) | | Required. Conditional: `ICronParser` only when `EnableRecurringMessages` is on; multi-tenancy ([#739](https://github.com/dlrivada/Encina/issues/739)) | `ICronParser`: `TryAdd` once the single default exists. Claiming or lock and dispatch idempotency: startup validation | [#1222](https://github.com/dlrivada/Encina/issues/1222), [#735](https://github.com/dlrivada/Encina/issues/735) |
| Recoverability | Dead Letter Queue | Placement inside Transactions (retries would reuse the open transaction; checked once [#2184](https://github.com/dlrivada/Encina/issues/2184) defines stages) | Required | Dead Letter Queue: startup validation. Placement: registration error once stages exist | [#2184](https://github.com/dlrivada/Encina/issues/2184) |
| Delayed retries (Recoverability) | An `IDelayedRetryStore` (no implementation exists; planned (#594)) | | Conditional: `RecoverabilityOptions.EnableDelayedRetries` is on (the default is `false`, amendment 2026-10-26) | Startup validation (several store providers); interim check `DelayedRetryStartupCheck` in `Encina.Messaging`, which migrates into the [#2382](https://github.com/dlrivada/Encina/issues/2382) validator | [#2248](https://github.com/dlrivada/Encina/issues/2248), [#594](https://github.com/dlrivada/Encina/issues/594) |
| Recoverability (immediate retries) | `Encina.Resilience` (planned, [ADR-055](055-resilience-family.md)): the immediate retry of a message is done by the resilience pipeline of its request type, and Recoverability keeps only delayed retries and the dead letter queue | | Conditional: `RecoverabilityOptions.ImmediateRetries > 0` | Registration error | [#2691](https://github.com/dlrivada/Encina/issues/2691), [ADR-055](055-resilience-family.md) |
| Dead Letter Queue | An operation-audit adapter (planned (#2013)); a tenant on every entry (already met, [ADR-046](046-persistent-dead-letter-queue.md)) | | Required | Startup validation of the resolved `IOperationAuditStore` (several providers, in-memory default) | [#2013](https://github.com/dlrivada/Encina/issues/2013), a feature issue, not a recorded decision |
| Transports (10) | Outbox to publish ([ADR-028](028-domain-events-versus-integration-events.md)); Inbox and acknowledgement after success to consume; Dead Letter Queue | | Required | Startup validation (Outbox and Inbox registered for the transport) | [#2385](https://github.com/dlrivada/Encina/issues/2385) |
| Cloud (AwsLambda, AzureFunctions) | Inbox or idempotency by `MessageId` for queue triggers; tenant taken from a verified source | The tenant header ranked above the verified claim ([#2399](https://github.com/dlrivada/Encina/issues/2399)) | Required | Startup validation | [#2399](https://github.com/dlrivada/Encina/issues/2399) |
| CDC | A persistent `ICdcPositionStore` (planned (#2393)); a reachable dead letter queue ([#2344](https://github.com/dlrivada/Encina/issues/2344)); row claiming, lock or leader ([#1251](https://github.com/dlrivada/Encina/issues/1251)); idempotent handlers | The CDC outbox handler together with the polling Outbox processor | Required. Conditional: multi-tenancy | Startup validation (in-memory default position store). The pair is a registration error | [#2393](https://github.com/dlrivada/Encina/issues/2393), [#2343](https://github.com/dlrivada/Encina/issues/2343) |
| Hangfire, Quartz | A persistent scheduler store | An in-memory Quartz store outside Development | Required outside Development. Conditional: tenant propagation; idempotent handlers on retries | Startup validation | [#2382](https://github.com/dlrivada/Encina/issues/2382) |
| Caching (8) | Backplane for L1 caches on several instances; invalidation after commit (planned (#2408)) | Query caching in a multi-tenant application with no tenant resolved | Conditional: multi-tenancy (tenant in the key, [#1913](https://github.com/dlrivada/Encina/issues/1913)); multi-instance (backplane); personal data (purge on DSR erasure, [#2407](https://github.com/dlrivada/Encina/issues/2407)) | Startup validation (several providers) | [#1913](https://github.com/dlrivada/Encina/issues/1913), [#2408](https://github.com/dlrivada/Encina/issues/2408) |
| Distributed locks (5) | A real provider (Redis, SQL Server today; PostgreSQL and MySQL planned (#207, #208)) | The in-memory provider on several instances, including the one `AddEncinaMemoryCache` registers | Conditional: multi-instance (assumed) | Startup validation (several providers) | [#2382](https://github.com/dlrivada/Encina/issues/2382) |
| Validation (3) | Exactly one validation provider | A second provider (the first registered would win silently) | Required | Registration error for two providers, order-independent as described below; startup validation when validators exist and no provider is registered | [#2382](https://github.com/dlrivada/Encina/issues/2382) |
| Resilience (`Encina.Resilience`, Http.Resilience) | Idempotency before retrying a command, and retry only errors classified retryable (ADR-029) (settled 2026-10-17, [#2411](https://github.com/dlrivada/Encina/issues/2411)) | Several retry layers on the same request | Required | Registration error | [#2411](https://github.com/dlrivada/Encina/issues/2411) |
| Security (RBAC, ASP.NET Core authorization) | An `ISecurityContextAccessor` populated from `HttpContext.User` by `Encina.AspNetCore`; a missing context denies by default (settled 2026-10-17, [#2400](https://github.com/dlrivada/Encina/issues/2400)) | | Required | Startup validation | [#2400](https://github.com/dlrivada/Encina/issues/2400) |
| ABAC | Operation audit, awaited (sub-decision 5) | | Conditional: `DecisionAudit` enabled. Conditional: multi-tenancy | Startup validation (exists: `ABACDecisionAuditStartupCheck`) | [#2382](https://github.com/dlrivada/Encina/issues/2382) |
| Audit stores (operation, read, entity change) | A persistent store; the write is awaited ([ADR-036](036-three-audit-stores.md)) | The in-memory stores outside Development | Required outside Development. Conditional: same transaction as the data for evidence reads ([SPEC-002](../../specifications/SPEC-002-eu-regulatory-readiness.md) REQ-007) | Startup validation (several providers, in-memory default) | [#2382](https://github.com/dlrivada/Encina/issues/2382) |
| Operation audit (PII masking) | An `IPiiMasker` | | Required unless the explicit, logged opt-out is set | Startup validation (exists: `OperationAuditMaskingStartupValidator`) | [#1835](https://github.com/dlrivada/Encina/issues/1835) |
| Encryption, Messaging.Encryption | A persistent key store | A KMS key provider together with `InMemoryKeyProvider` (the first registered wins, [#2403](https://github.com/dlrivada/Encina/issues/2403)); the in-memory key store outside Development | Required. Conditional: per-tenant keys | Startup validation of the resolved `IKeyProvider` (the KMS and in-memory pair is order-dependent, so it is not a registration error) | [#2403](https://github.com/dlrivada/Encina/issues/2403) |
| AntiTampering | An atomic, distributed `INonceStore` | In-memory nonces on several instances or outside Development | Conditional: multi-instance (assumed); an environment other than Development | Startup validation (in-memory default) | [#2412](https://github.com/dlrivada/Encina/issues/2412) |
| Secrets | A cache when `EnableCaching` is on; Operation audit when `EnableAccessAuditing` is on | Access auditing switched on with no audit store, skipped silently | Conditional: each option switched on | Startup validation | [#1875](https://github.com/dlrivada/Encina/issues/1875) |
| GDPR | A persistent processing-activity registry; a real `IGDPRComplianceValidator` | The default validator that always reports compliant, outside Development | Required | Startup validation ([#2409](https://github.com/dlrivada/Encina/issues/2409) sets the Block default) | [#2409](https://github.com/dlrivada/Encina/issues/2409) |
| LawfulBasis | The Consent adapter for `IConsentStatusProvider` (planned (#1920)) | | Required | `TryAdd` (one adapter) | [#1920](https://github.com/dlrivada/Encina/issues/1920) |
| Data subject rights (DSR) | Operation audit, awaited (sub-decision 5); legal holds from Retention (`ILegalHoldService`, [#1188](https://github.com/dlrivada/Encina/issues/1188)); cache purge and reliable processor notification of the erasure (Art. 19, planned (#2407)) | | Required. Conditional: crypto-shredding when event sourcing is on; multi-tenancy | Startup validation of the resolved `IOperationAuditStore` | [#2407](https://github.com/dlrivada/Encina/issues/2407), [#1188](https://github.com/dlrivada/Encina/issues/1188) |
| Crypto-shredding (`Encina.Marten.GDPR`) | A persistent subject key store; purge of projections and cache; operation audit | `InMemorySubjectKeyProvider` outside Development (fails host startup with `CryptoShreddingConfigurationProblem.InMemoryKeyStoreOutsideDevelopment`, no switch to allow it; [#1191](https://github.com/dlrivada/Encina/issues/1191)) | Required | Startup validation (`CryptoShreddingStartupValidationHostedService`, which runs this check even with `ValidateOnStartup = false`) | [#1191](https://github.com/dlrivada/Encina/issues/1191) |
| Crypto-shredding locators | Every registered locator is reachable through the resolved one | | Required | Startup validation | [#1773](https://github.com/dlrivada/Encina/issues/1773) |
| Retention | A lock or Scheduling ([#1158](https://github.com/dlrivada/Encina/issues/1158)); an application `IRetentionDataEraser` | | Required | Startup validation | [#1158](https://github.com/dlrivada/Encina/issues/1158) |
| BreachNotification | Reliable delivery (Outbox); a lock on the deadline monitor; a real `IBreachNotifier`; operation audit | The no-op notifier outside Development ([#2391](https://github.com/dlrivada/Encina/issues/2391)) | Required | Startup validation | [#2391](https://github.com/dlrivada/Encina/issues/2391), [#2390](https://github.com/dlrivada/Encina/issues/2390) |
| NIS2 | BreachNotification; operation audit, awaited (sub-decision 5, [#2413](https://github.com/dlrivada/Encina/issues/2413)); a real `IMFAEnforcer` | The default MFA enforcer outside Development ([#2389](https://github.com/dlrivada/Encina/issues/2389)) | Required | Startup validation | [#2413](https://github.com/dlrivada/Encina/issues/2413), [#2389](https://github.com/dlrivada/Encina/issues/2389) |
| CrossBorderTransfer | DataResidency registrations (already satisfied for `IAdequacyDecisionProvider`) | | Required | `TryAdd` (one DataResidency registration) | [#1285](https://github.com/dlrivada/Encina/issues/1285) |
| DPIA, ProcessorAgreements, PrivacyByDesign | A lock for reminders; Scheduling for DPA expiration ([#2406](https://github.com/dlrivada/Encina/issues/2406)); ProcessorAgreements subscribes to DSR erasures (Art. 19, 28) | | Conditional: multi-instance (assumed) | Startup validation | [#2406](https://github.com/dlrivada/Encina/issues/2406) |
| AI Act | Operation audit, awaited (sub-decision 5; Art. 12 record keeping, [#842](https://github.com/dlrivada/Encina/issues/842)); an AI-system registry | Treating an unregistered system as `MinimalRisk` ([#2388](https://github.com/dlrivada/Encina/issues/2388)) | Required | Startup validation | [#2388](https://github.com/dlrivada/Encina/issues/2388), [#842](https://github.com/dlrivada/Encina/issues/842) |
| Anonymization | A persistent key provider and token mapping store | The in-memory key and token stores outside Development | Required | Startup validation (in-memory defaults) | [#2412](https://github.com/dlrivada/Encina/issues/2412) |
| Attestation | A persistent chain; a stable HMAC key; a lock across instances | The in-memory hash chain outside Development | Required. Conditional: multi-instance (assumed) | Startup validation | [#2412](https://github.com/dlrivada/Encina/issues/2412) |
| Multi-tenancy | The verified claim always ranked above the header, which is accepted only from a configured trusted source; `RequireTenant` on by default (settled 2026-10-17, [#2399](https://github.com/dlrivada/Encina/issues/2399)) | | Conditional: the application is multi-tenant | Startup validation | [#2399](https://github.com/dlrivada/Encina/issues/2399) |
| Module isolation | A behavior that sets the module for every provider (planned, [#2442](https://github.com/dlrivada/Encina/issues/2442)) | | Required | Startup validation | [#2442](https://github.com/dlrivada/Encina/issues/2442) (related) |
| Read/write separation and sharding | Reads inside a command go to the primary; the Outbox lives in the entity's shard (planned, [#645](https://github.com/dlrivada/Encina/issues/645), [#2472](https://github.com/dlrivada/Encina/issues/2472)) | An atomic Outbox with an entity on another shard | Conditional: sharding is on | Startup validation | Module dependency study of 2026-10-16 |
| ID generation (Snowflake) | A unique `MachineId` per instance from a lease (`IDistributedLockProvider`) or an explicit value (settled 2026-10-17, [#2394](https://github.com/dlrivada/Encina/issues/2394)) | The default `MachineId` of 0 on several replicas | Conditional: multi-instance (assumed) | Startup validation | [#2394](https://github.com/dlrivada/Encina/issues/2394) |
| Health and observability | Liveness health for each background processor (planned (#2396)) | | Required | Startup validation (a processor registered without its health check) | [#2396](https://github.com/dlrivada/Encina/issues/2396) |
| Testing, Aspire testing | Test-only environments | `Encina.Testing.Fakes` in an environment other than Development or Test | Required | Startup validation (the fakes use `TryAdd` and could block the real services) | [#2382](https://github.com/dlrivada/Encina/issues/2382) |

Publishing directly from a handler instead of through the Outbox is not detectable by registration or startup checks, so it has no row (an architecture test is the place for it). A module family that is not in the table has no requirement; adding a row is an amendment to this ADR with its source issue. The table was transcribed from the module dependency study of 2026-10-16 and updated against `origin/main` of the same date.

### Enforcement mechanism per row (sub-decision 1, Option A)

Each row uses the earliest safe mechanism. The decisive question is how many implementations of the required dependency exist across all providers of `AGENTS.md` section 5, not how many adapters one module ships.

| Situation | Mechanism |
| --- | --- |
| Exactly one implementation exists across all providers | Auto-registration with `TryAdd`; the application's own registration wins |
| Several providers exist, or an in-memory default exists (Outbox, Inbox, Dead Letter Queue, the audit stores, locks, key stores, the CDC position store), or the registered one is test-only outside Development | Startup validation of the resolved implementation: an `IHostedService` that throws in `StartAsync`. A `TryAdd` default may supply the in-memory implementation in Development, but never counts as satisfying the requirement elsewhere |
| The combination is detectable statically (a forbidden pair, a missing option) | A registration error thrown by an `AddEncina*` method |

A forbidden pair whose two modules register through separate `AddEncina*` calls cannot be decided by whichever call runs first. Each of the two methods checks for the other, and a startup check on the final service collection decides when the order of the calls leaves it undecided. The failure is a startup error either way.

The validator is [#2382](https://github.com/dlrivada/Encina/issues/2382); every row names its mechanism, and the issue that implements a row follows it.

### Sub-decisions

Sub-decision 1 is the table above. Sub-decisions 2 to 8 were settled by elimination on 2026-10-17: in each, one option is the only one that satisfies the existing rules, the law and comparable products, so no maintainer choice was needed.

| # | Question | Decision | Forcing reason |
| --- | --- | --- | --- |
| 2 | In-memory implementations outside Development | Startup error; the only escape is an explicit, logged opt-out (superseded: no opt-out, see the amendment below) | [SPEC-002](../../specifications/SPEC-002-eu-regulatory-readiness.md) DEC-006 (fail closed, the only opt-out is explicit and logged); GDPR art. 32 (in-memory key and nonce stores lose data on restart) |
| 3 | How multi-instance is declared | Multi-instance is assumed; an application declares single-instance explicitly | The safe default must be the default (GDPR art. 25 "by default", fail-closed rule); the reverse makes duplicate processing the silent default. For event sourcing it is always on ([#2239](https://github.com/dlrivada/Encina/issues/2239) decision 5) |
| 4 | Default `EnforcementMode` of the compliance modules listed in #2409 | Enforce (block) by default; warn-only is the explicit opt-out | SPEC-002 DEC-006; implemented in [#2409](https://github.com/dlrivada/Encina/issues/2409) |
| 5 | When Audit is mandatory for DSR, NIS2, AI Act and ABAC decision audit | Mandatory whenever the module is enabled; the audit write is awaited and its failure fails the operation | GDPR art. 5(2) accountability, NIS2 art. 21, AI Act art. 12 record-keeping; `AGENTS.md` section 3 "errors are never swallowed" |
| 6 | How the Outbox reaches brokers | Follows its own feature issue, not decided here | [#2385](https://github.com/dlrivada/Encina/issues/2385) already covers it |
| 7 | Forbidden combinations: registration errors or warnings | Errors, never warnings; a startup error for Marten with `TransactionPipelineBehavior` ([#2239](https://github.com/dlrivada/Encina/issues/2239) decision 4), checked order-independently as the mechanism section describes | Sub-decision 1: statically detectable combinations fail fast |
| 8 | Build order | Not a design decision: [#2184](https://github.com/dlrivada/Encina/issues/2184) (stages, ADR-049) and [#1251](https://github.com/dlrivada/Encina/issues/1251) (row claiming, ADR-043) first, then the requirements validator [#2382](https://github.com/dlrivada/Encina/issues/2382) | Ordering follows priority and dependencies |

### Amendment 2026-12-24: sub-decision 2 has no opt-out

Sub-decision 2 above (2026-10-17) allowed "an explicit, logged opt-out". It is superseded by the maintainer principle of 2026-10-30 that compliance controls are never optional ([#3089](https://github.com/dlrivada/Encina/issues/3089)); the amendment comment of 2026-10-31 on [#2974](https://github.com/dlrivada/Encina/issues/2974) applied it to the operation audit store: the application fails at startup outside Development with no opt-out. The rule for every row of the table that names an in-memory implementation outside Development is therefore: startup error, no switch; only Development may run the in-memory implementation. The crypto-shredding row ([#1191](https://github.com/dlrivada/Encina/issues/1191)) follows this rule: #1191 implements it and is not its source. This resolves the earlier contradiction between this sub-decision and the crypto-shredding row of the table.

## Alternatives considered

- **Documentation only** (publish the matrix, rely on guides): rejected. The guarantees stay false by default, which contradicts the fail-closed rule of SPEC-002 DEC-006.
- **Startup validation only, no auto-registration**: rejected as the general rule. Where a dependency has exactly one implementation, `TryAdd` removes the failure at no cost and the application's own registration still wins. Startup validation remains the mechanism when a dependency has several providers.
- **Keep the blanket rule** ("NEVER make a pattern mandatory"): rejected. It forbids the modules from stating what they need to be correct.

## Consequences

- `AGENTS.md` section 3 was amended in the same change to state the rule and cite this ADR ("(why: #2239, #2381; ADR-050)").
- [ADR-019](019-compliance-event-sourcing-marten.md) and [ADR-028](028-domain-events-versus-integration-events.md) carry dated amendment notes for the event-sourcing route (publication by the behavior is superseded; domain events of event-sourced modules are also delivered with guarantees, [#2383](https://github.com/dlrivada/Encina/issues/2383)).
- Each module's requirement list is checkable by a DI test that builds the provider with `ValidateOnBuild` and `ValidateScopes`.
- An application that enabled a module without its requirements now fails at startup. Pre-1.0 policy accepts this.
- The table is closed: adding a requirement needs an amendment, which keeps the list reviewable.

## Related

- [ADR-018](018-cross-cutting-integration-principle.md) (cross-cutting integration check)
- [ADR-019](019-compliance-event-sourcing-marten.md), [ADR-028](028-domain-events-versus-integration-events.md), [ADR-029](029-recoverability-error-classification.md), [ADR-036](036-three-audit-stores.md), [ADR-046](046-persistent-dead-letter-queue.md), [ADR-048](048-inbox-record-vs-business-transaction.md)
- [SPEC-002](../../specifications/SPEC-002-eu-regulatory-readiness.md) DEC-006 (fail-closed gates)
- Reserved: ADR-049 (pipeline execution order, [#2184](https://github.com/dlrivada/Encina/issues/2184)), ADR-043 (row claiming, [#1251](https://github.com/dlrivada/Encina/issues/1251))
- [ADR-037](037-transactional-outbox.md) (transactional outbox, [#718](https://github.com/dlrivada/Encina/issues/718); written 2026-10-20, so no longer reserved)
- [About the module dependency matrix](../module-dependency-matrix.md) (the published explanation page for the table above)
- Issues [#2381](https://github.com/dlrivada/Encina/issues/2381), [#2239](https://github.com/dlrivada/Encina/issues/2239), [#2382](https://github.com/dlrivada/Encina/issues/2382)

## Date

2026-10-17

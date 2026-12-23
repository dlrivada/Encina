# Implementation Plan: Affected tenants of a detected breach (BreachNotification, Art. 33-34)

> **Issue**: [#5427](https://github.com/dlrivada/Encina/issues/5427) (`[FEATURE]`, follow-up of the #5324 D5 decision of 2026-12-22)
> **Type**: Feature
> **Complexity**: Medium-High (10 pull requests, 0 new packages, 51 distinct files by name in the PR table)
> **Estimated Scope**: ~1,600 lines of production code + ~4,900 lines of tests + ~500 lines of documentation (the PR rows, without the plan, add up to about 7,000 changed lines)
> **Prerequisites**: [#5413](https://github.com/dlrivada/Encina/issues/5413) (merged through #5479) and [#5414](https://github.com/dlrivada/Encina/issues/5414) (PR #5508) merged; the strict matching of #5358 PR 2 (the owner check this plan must not widen; no sub-issue yet); [#2383](https://github.com/dlrivada/Encina/issues/2383) (the outbox that delivers linked records in B's context, S19, with the header checks, the conjoined-tenancy delivery test and the delivery observer this plan asks of it; PR-6b waits for it, and PR-3b too under Q4 option A)
> **Body used**: the issue body corrected on 2026-12-22: the claim that B1 exposes the caller's user id and IP address is false on `main`, and B2 carries a cost against #5426 (both below)
> **Updated 2026-12-23**: after the register verification (`artifacts/decisions/5427-verification-2026-12-23.md`, read on `main` `a600e740c` and PR #5508 `fbbf03f0e`): D18 settled (S17), S-row corrections, four gaps made plan content (S18 to S21), PR-3 split into PR-3 and PR-3b, three open questions (Q2, Q3, Q4); after the security review of PR #5615: the proof of delivery S22 (PR-6a, PR-6b and PR-7), what counts as informed S23 (formerly Q5, screened as Settled), and a third option in Q4; Q2, Q3 and Q4 stay open

## Summary

A user of tenant A runs a `[BreachMonitored]` request over data of tenant B and a rule detects it. `BreachDetectionPipelineBehavior` records the breach under `context.TenantId` (tenant A), so tenant B, the party whose data is exposed and who owns the 72-hour clock of GDPR Art. 33(1) (Art. 33(2): a processor tells the controller without undue delay), never learns of it. This plan lets a detection rule name the affected tenants, records them next to the caller's tenant, and gives each affected tenant its own linked record, as the maintainer decided on 2026-12-22 (Q1, option B). Scope is Spain and the EU (SPEC-002: GDPR Art. 33 and 34).

**Provider category: none of the database, cache, transport or lock matrices apply.** The module is event sourced: `DefaultBreachNotificationService` takes `IAggregateRepository<BreachAggregate>` and `IReadModelRepository<BreachReadModel>` (Marten on PostgreSQL). AGENTS.md section 3 says event-sourced compliance modules have no InMemory stores and are tested on Marten/PostgreSQL through Testcontainers, and section 5 excludes event sourcing (Marten) from the 10-provider rule. No ADO.NET, Dapper, EF Core or MongoDB code is touched, so there is no SQL, store factory or per-provider test.

**Affected packages**: `Encina.Compliance.BreachNotification` (all code). `Encina.Compliance.NIS2` (`DefaultNIS2IncidentHandler.cs`) is not changed: the public `RecordBreachAsync` signature stays as it is (S4).

### What is in the code today (read on `origin/main` `dd2d15820`)

| Item | Location | State |
|---|---|---|
| Tenant of a breach | `BreachDetectionPipelineBehavior.cs` (`tenantId` from `context.TenantId`, empty counts as none), `Aggregates/BreachAggregate.cs` `Detect`, `Events/BreachNotificationEvents.cs` `BreachDetected(... TenantId, ModuleId)`; after #5414 (PR #5508) `RecordBreachAsync` resolves it with `BreachTenantScope.TryResolveWrite` (EventIds 8794-8796 taken) | One tenant, the resolved ambient one; every later event repeats it |
| What a rule can say | `Model/PotentialBreach.cs` (`DetectionRuleName`, `Severity`, `Description`, `SecurityEvent`, `DetectedAtUtc`, `RecommendedActions`); `Model/SecurityEvent.cs` has `Metadata` (line 99) but no tenant | A rule has no typed way to name another tenant |
| How the pipeline records | `RecordBreachesAsync` calls `IBreachNotificationService.RecordBreachAsync(... tenantId, ct)` and **discards the `Left`** (#2390) | A failed record is lost silently; this plan does not fix it (M4 below) |
| Persistence | `Services/DefaultBreachNotificationService.cs` (internal, `TryAddScoped`; after PR #5508 its constructor also takes `IOptions<BreachNotificationOptions>`, `IRequestContextAccessor` and an optional `ITenantProvider`); `IAggregateRepository` offers `LoadAsync`, `SaveAsync`, `CreateAsync` for one aggregate, no multi-stream save; `ReadModels/BreachProjection.cs` copies `TenantId` | One stream per breach |
| Event metadata | `MartenAggregateRepository` calls `EventMetadataEnrichmentService.EnrichSession` with the injected `IRequestContext` before every create and save (lines 193-194 and 292-293): session correlation and causation ids and the `UserId` and `TenantId` headers (`EventMetadataEnrichmentService.cs` lines 54-101, on by default) | A record created in the request's session carries the caller's tenant, user and correlation (S18) |
| Domain events | `EventPublishingPipelineBehavior` publishes them after a command succeeds (`Encina.Marten`); `INotificationHandler<T>.Handle` returns `Either` and the first `Left` stops the propagation | **Verified now, not deferred**: it publishes nothing when the result is a `Left` (`EventPublishingPipelineBehavior.cs` lines 92-95), and `BreachDetectionPipelineBehavior.cs` line 205 returns a `Left` after recording in Block mode, so a Block-mode breach is never published; in Warn mode it is published only if the Marten behavior is outer to the breach behavior, and that order is the application's registration order (`TryAddEnumerable`, Marten `ServiceCollectionExtensions.cs` line 70, BreachNotification line 103), not enforced. A handler of `BreachDetected` is therefore not a trigger (Q1) |

### Alignment with the siblings (no overlap)

- **#5358 / #5413 / #5414**: #5414 refuses a `RecordBreachAsync` whose `tenantId` contradicts the ambient tenant (#5358 D20); the affected tenant therefore never travels in that argument (S3, S4). Files overlap (`BreachNotificationErrors.cs`, `BreachNotificationLogMessages.cs`, `ServiceCollectionExtensions.cs`, the manifest): each PR here is briefed after the previous sibling merges and re-reads the open siblings' file lists.
- **#5426** (operator path, PR #5450): its Q2 (assigning a null-tenant breach to a tenant) was decided on 2026-12-22 with a limit that depends on Q1 here: a breach that affects several tenants is not assigned to one of them (S16). "Tenantless" means the owner `TenantId` is null in both plans. The EventId slot of #5426 is 53400-53449; this plan takes 53450-53499.
- **#5324** (D5 decided: a request without a tenant records a null-tenant breach and no error): its sense is not changed; under the decided model an affected tenant reaches its own linked record, and the null-tenant owner record stays with #5426. **#5356** (tenant of a forwarded NIS2 breach) stays its own issue (S12). **#2390** (discarded `Left`) stays its own issue. **#813** (8792-8794), **#1964** (8795-8799), **#5353**, **#4007 SC-5**: untouched (8794-8796 are now taken by #5414, PR #5508).

## Design Choices

Classes follow the decision register of #5427 (31 choices) as screened by the adversarial reviewer on 2026-12-22: after grouping, **one** real question remained (Q1: the record model of D8 grouped with D7), and the maintainer decided it the same day (option B, see `## Maintainer Decisions`). D1, D2, D5, D10, D13, D15, D16, D21, D22, D24 to D31 are Settled or Trivial with an opened citation; D3, D4, D6, D9, D11, D12, D14, D17, D19, D20 and D23 follow from Q1 and are described in its table; D18 (the bound) is Settled as S17 after the verification of 2026-12-23, which found it was not decided by Q1; D32 to D38 come from that verification and its reviews (S18 to S21 and the open Q2, Q3 and Q4, which the screening of 2026-12-23 left open because no rule decides them); S22 (the proof of delivery) and S23 (what counts as informed, screened from Q5 as Settled) apply the Q1 decision after the security review of PR #5615; B1 of the issue (one record that the affected tenant reads and handles) was excluded by the screening: it lets tenant B change a record owned by tenant A and one party's report or close silences the other's deadline, the bug class of #5358. The Settled rows are open to the maintainer's veto.

### Settled and Trivial choices

| Id | Choice | Class | Settled by | Verified |
|---|---|---|---|---|
| S1 (D1) | `TenantId` stays the caller's tenant; the affected tenants are a separate member next to it. After #5414 the owner tenant is the resolved ambient tenant (`BreachTenantScope.TryResolveWrite`), not `context.TenantId`; the linked records take tenant B, a departure from SPEC-002 REQ-061 (tenant from the request context) that Q1 covers | Settled | Maintainer comment of 2026-12-22 on #5324 (https://github.com/dlrivada/Encina/issues/5324#issuecomment-7948109193); SPEC-002 REQ-061 | adversarial-reviewer 2026-12-23 |
| S2 (D2) | The member is optional; empty means not known and behaviour is as today | Settled | AGENTS.md section 1 (pay-for-what-you-use); acceptance criterion 3 of #5427 | adversarial-reviewer 2026-12-23 |
| S6 (D10) | The persisted shape of `BreachDetected` changes in place, with no upcaster and no migration; the new members are trailing optional parameters (`AffectedTenantIds`, `LinkedFromBreachId`, `LinkedAtUtc` default to null, and `Detect` gains a trailing optional `affectedTenantIds`), so the 29 existing call sites in 9 files keep compiling and PR-1 stays within its file list; an optional member of a record is not a compatibility layer | Settled | AGENTS.md sections 1 and 3 (no compatibility layers); SPEC-000 section 6 (excluded from 1.0: backward compatibility with any pre-1.0 version); AGENTS.md section 1 (no migration support) | adversarial-reviewer 2026-12-23 |
| S7 (D13, D15, D16) | Matching is ordinal, `null` and empty equal; blank entries are dropped (a rule of this plan, not of #5358 D5); a tenant that is not the owner of a record gets `breach.not_found`, as for an unknown id (an affected tenant reads its own linked record, by the decision of Q1); that refusal arrives with #5358 PR 2, which has no sub-issue yet | Settled | #5358 register D1, D5 and D22 (https://github.com/dlrivada/Encina/issues/5358#issuecomment-7947208570); `src/Encina.Compliance.ProcessorAgreements/Services/ProcessorAgreementTenantScope.cs` lines 99-115 | adversarial-reviewer 2026-12-23 |
| S8 (D21) | One Warning when a breach crosses tenants, counts only, no tenant id, no `EncinaError.Message`; it fires only after the breach Warning already fired. The service already logs a tenant id at Debug in `GetBreachesByTenantAsync`; this plan adds none | Settled | Maintainer decision of Q1 (https://github.com/dlrivada/Encina/issues/5427#issuecomment-7950504863: an affected tenant does not learn which tenant caused the breach, the owner sees how many, not which); issue text ("without personal data"); AGENTS.md section 3; sibling convention (`BreachDetectionPipelineBehavior.cs` line 194) | adversarial-reviewer 2026-12-23 |
| S9 (D23) | The span carries the boolean `breach.cross_tenant` and the metric the count of affected tenants as a dimension-free value; never ids. There is no record span today (no `Start*` helper of `BreachNotificationDiagnostics` has a caller), so PR-3b starts one around the recording | Settled | S8 (same principle); issue text "when an affected tenant differs" | adversarial-reviewer 2026-12-23 |
| S11 (D24) | Mechanism only: the four built-in rules and `DefaultNIS2IncidentHandler` stay unchanged | Settled | Affected Packages of the issue; AGENTS.md section 11; #5356 D1 = (c) (NIS2 gets its own caller-side tenant); a built-in rule has no lookup to know the owner | adversarial-reviewer 2026-12-23 |
| S12 (D25) | No provider matrix; integration tests on Marten and PostgreSQL | Settled | AGENTS.md sections 3 and 5 | adversarial-reviewer 2026-12-23 |
| S13 (D26, D27) | No module work (the module is the request's, #5324 D2) and no cache work (#5413 removed the cache, merged through #5479) | Settled | #5324 D2 (same comment as S1); #5358 register D17 | adversarial-reviewer 2026-12-23 |
| S14 (D28, D29) | Unit, guard, contract and integration tests, no property tests, justification files for load and benchmark (never for contract tests); PublicAPI lines, XML docs, README, changelog fragment `changelog.d/5427-breach-affected-tenants.added.md`. No PR changes a public interface or abstract class (`PotentialBreach` and `BreachDetected` are sealed records, `BreachAggregate` a sealed class, the recorder and the writer are internal), so no PR needs a contract test for a changed contract; the one contract test, that `IBreachDetector` returns a rule's `AffectedTenantIds` unchanged (`IBreachDetectorContractTests.cs`), lands in PR-1, which adds the member, so that PR-2 stays within 15 files (see "Test types per PR") | Settled | AGENTS.md sections 8, 9 and 11 | adversarial-reviewer 2026-12-23 |
| S16 (late naming) | A tenantless breach whose rule named no tenant can get its affected tenants from the platform operator after detection, without being assigned to one of them. The mechanism lives here (PR-4: event `BreachAffectedTenantsAdded` carrying only the NEW ids, `BreachAggregate.AddAffectedTenants`, the writer of PR-3 creating the linked records, an internal method of the recorder); the operator-facing method `AddAffectedTenantsAsync(breachId, tenantIds, reason)` lives in the #5426 operator service (its PR-3 with the assignment, after PR-4 here and after its PR-0, the core permission seam), because only that plan owns the permission, the reason and the write-ahead audit entry. It reaches only null-tenant breaches (#5426 S6), tenant ids are normalized as #5358 D5, and the deadline stays the original detection. A refusal by `AddAffectedTenants` (a tenant-owned breach) is a `Left`, never a new `throw` (ADR-053) | Settled | Maintainer decision on #5426 Q2 (https://github.com/dlrivada/Encina/issues/5426#issuecomment-7950563814: "the plan has to say how the operator names those tenants after the detection"); #5426 S1 to S3 (permission, reason, audit) and S6 | adversarial-reviewer 2026-12-23 |
| S15 (D30, D31) | Pull requests of at most 15 files and 1500 lines, briefed after #5413, #5414 and #5358 PR 2. #5487 listed 14 files; wiring the writer into the service adds tests to `DefaultBreachNotificationServiceGuardTests.cs` (the new parameter) and `DefaultBreachNotificationServiceExtendedTests.cs` (16 files), and the isolation of S18 to S20 deserves its own review, so PR-3 is split into PR-3 (the writer, reviewable on its own) and PR-3b (the service wiring), with no size exception | Settled | AGENTS.md section 11; #5414 body ("Order: after #5413") | adversarial-reviewer 2026-12-23 |
| S17 (D18) | Every affected tenant id is kept on the owner's `BreachDetected` (the stored list is never cut); only the immediate creation of linked records is bounded, at 500 per call, and the remaining tenants are completed by the reconciliation of #5489. Rejected: cutting the stored list at 500, because tenants 501 and above would have neither a record nor a trace, #5489 could not recover them and their Art. 33 clock would never start | Settled | AGENTS.md section 3 (errors are never swallowed; compliance gates fail closed); GDPR Art. 33(5) (every breach is documented: no omission goes unrecorded) | adversarial-reviewer 2026-12-23 |
| S18 (D32) | Linked records never carry tenant A's request context: the writer creates each one in its own unit of work, a session from `IDocumentStore.LightweightSession()` with a `MartenAggregateRepository<BreachAggregate>` built on it with `RequestContext.CreateAnonymousAt(now, a new correlation id, tenant B)` and its own `MartenInlineProjectionDispatcher` on that session, and no `IEventMetadataEnricher` (an enricher may read the ambient context of A). Marten tenancy: with conjoined tenancy the session is `LightweightSession(tenantB)`, so B's own sessions find the record (PR-3 integration test); a store with a database per tenant is not supported by the writer, which returns `breach.linked_record_failed` (pending) and PR-5 documents it (follow-up issue). An application's own `IAggregateRepository<BreachAggregate>` applies to the owner record, not to linked records. Rejected: a context override inside `Encina.Marten`, another package outside #5427's Affected Packages that wins in no named scenario (no second consumer) | Settled | Q1 decision (comment 7950504863: an affected tenant does not learn which tenant caused the breach); the Event metadata row above; `IRequestContextAccessor` remarks (a tenant change is refused during a dispatch) and `IRequestContextScopeFactory` remarks (a scope inside a user's request is refused), so the ambient context cannot be switched; the public constructors of `MartenAggregateRepository` and `MartenInlineProjectionDispatcher` and the production factory `RequestContext.CreateAnonymousAt` | adversarial-reviewer 2026-12-23 |
| S19 (D33) | A linked `BreachDetected` is never published in A's scope: the writer's session has no `CommittedEventCollector`. It is delivered in tenant B's context by the Marten outbox of #2383: its store-wide session listener writes an outbox document for every committed `INotification` event of any session, the writer's included, copying `TenantId` from the event headers, and its processor publishes with a request context it builds itself with that `TenantId` (#2383 plan, phases 2, 3 and 6). The writer's repository stamps the `TenantId` header of tenant B from its own context (S18; `MartenAggregateRepository.cs` line 293, `EventMetadataEnrichmentService.cs` lines 75 and 101), and PR-3's integration test asserts it. That header exists only while Encina's `HeadersEnabled` and `CaptureTenantId` are on (the defaults) and the built store persists headers (`StoreOptions.Events.MetadataConfig.HeadersEnabled`, set by the application's own store configuration or by `ConfigureMartenEventMetadata` when `AddEncinaMarten` lets Marten build the store); header storage is store configuration, so the writer cannot force it. PR-3a adds `Services/BreachAffectedTenantStartupValidator.cs`, registered by `BreachNotificationMartenExtensions.cs`, which fails startup when any of the three is off in a multi-tenant application (fail closed: B's handlers would otherwise run with no tenant). An application is multi-tenant for this check when any of three signals is present: the core `MultiTenancyMarker` registered (the signal of `DeadLetterManager` and query caching on `main`), an `ITenantProvider` registered (the signal #5508 gives the package through `BreachTenantScope`), both checked with `IServiceProviderIsService`, or `BreachNotificationOptions.RequireTenantContext == true` (the option #5508 adds, read by `BreachTenantScope`). Tenancy that none of them shows (for example a tenant taken only from a claim by `Encina.AspNetCore`'s context middleware) cannot be seen at startup, so the writer checks again at write time: when the `TenantId` header would not be persisted it logs an Error by code (no tenant id) and still creates the linked record, because the record is B's Art. 33 duty and only its delivery is at risk. A host that runs no hosted services (an AWS Lambda or Azure Functions host) runs neither this validator nor the #2383 processor: the write-time Error fires only when the header would not be persisted, and with headers on nothing signals that delivery never happens, so PR-5 documents that such a host must run the outbox processor elsewhere. Delivery through the outbox is at least once: B's handlers may run more than once for the same linked record, so any external notification they send must be idempotent by breach id (PR-5 documents it). #2383 is asked to check the header flags store-wide in its own requirement rows, so this is not the only check, to add "headers are visible in `BeforeSaveChangesAsync`" to its Phase 1 proof test, and to test the delivery of an event written by a `LightweightSession(tenantB)`; PR-3 keeps its own check, and delivery under conjoined tenancy is unproven until that #2383 test exists. No permanent marker event or publication pass of #5489 beside the outbox: either would tell B's handlers twice once #2383 lands; nor a temporary one (Q4 option B is excluded). A linked `BreachDetected` written before #2383 is deployed would never be delivered later: the #2383 listener writes outbox documents only in `BeforeSaveChangesAsync` of new commits and its plan has no backfill; how B is told in that window is Q4 (recommended: PR-3b, the first PR that writes linked records, is not merged before #2383 and PR-6b) | Settled | ADR-019 amendment of 2026-10-16 (domain events of event-sourced modules are delivered through the Outbox written in the Marten session, #2383); ADR-050 (that Outbox is required for event sourcing); `docs/plans/es-reliable-delivery-implementation-plan-2383.md` (store-wide listener, `TenantId` restored in the dispatch context); `EventPublishingPipelineBehavior.cs` lines 116-127 (while it exists, the collector is attached per session, so nothing reaches A's scope); AGENTS.md section 3 and ADR-050 (fail closed, enforced by startup validation); `ConfigureMartenEventMetadata.cs` line 72 and `EventMetadataOptions.cs` lines 73 and 132 (the three flags) | adversarial-reviewer 2026-12-23 |
| S20 (D35) | A projection failure after a durable stream is never a success. With `ThrowOnProjectionError` (default `false`, `ProjectionOptions.cs` line 54) the create returns a projection `Left` and a retry gets `marten.stream_already_exists`; with the default the relay logs the failure and returns `Right` (`InlineProjectionRelay.cs` lines 130-140). So after every create, and after `marten.stream_already_exists`, the writer loads B's read model by the linked id through its own session for tenant B (S18), never through the injected scoped `IReadModelRepository<BreachReadModel>`, whose session is tenant A's (`MartenReadModelRepository.cs` lines 24-33), and counts the record as done only when it exists; otherwise it returns `breach.linked_record_failed`, and #5489 treats a linked stream without a read model as a gap and re-projects that stream | Settled | AGENTS.md section 3 (a `Left` is never reported as success); M5 | adversarial-reviewer 2026-12-23 |
| S21 (D36) | `RecordDetectedAsync` resolves the owner tenant through `BreachTenantScope.TryResolveWrite`, exactly as `RecordBreachAsync` (refusal 8794, missing required tenant 8795), and the resolved tenant, not the `tenantId` argument, is the one dropped from the affected list | Settled | #5414 (PR #5508) and #5358 D20: otherwise the internal path reopens #5414 | adversarial-reviewer 2026-12-23 |
| S22 (Q1 decision, evidence) | The moment the affected tenant was informed is stored as evidence, as the maintainer decided; `LinkedAtUtc` is not that moment (it is when the record became available to B, who learns of it only when the outbox delivers the linked `BreachDetected`). PR-6 adds a durable proof of delivery: an event `BreachAffectedTenantInformed(BreachId, InformedAtUtc, ModuleId)` appended to B's linked stream, in B's own session as in S18, projected to a read-model `InformedAtUtc`, and idempotent (a later success after an at-least-once redelivery keeps the first `InformedAtUtc`). It lives in the event store, so it survives the purge of processed outbox documents (`PurgeProcessedAfter` of #2383). What counts as "informed" is S23: the application's `IBreachAffectedTenantNotifier` returned `Right` (a handler run is not proof), or the operator confirmed it (PR-7). The proof is never written when the delivery context's `TenantId` differs from the linked record's tenant (the header was not persisted, S19), and #2383 is asked to make that check before dispatch, so B's handlers never run in a wrong context; nor when no notifier is registered (startup already fails then, S23). In an excluded case the recorder logs an Error by code and returns a `Left` (`breach.tenant_not_informed`), so the message is retried and then dead-lettered and the dead-letter alert fires. The recorder reads `InformedAtUtc` first and does not call the notifier again when it is set; on a concurrency conflict of the append it reloads and retries; a proof already appended to the stream counts as success even if its projection fails, and #5489 re-projects it (S20); the notifier must be idempotent by linked breach id, and its XML docs say so. The success signal is a seam of the #2383 processor, asked of #2383 (Prerequisites) with five properties: the observer runs for every delivered message whatever the handlers returned (a failing unrelated handler must not stop B being told), it runs before the outbox message is marked processed, it receives the request context the processor restored (for the tenant comparison), it returns `Either`, and its `Left` or exception fails the message (retry, then dead letter), so a crash or a failed append is retried; after the last retry the message is dead-lettered and, with no replay through the processor yet, the proof is lost for that record (Risks). On a retry `InformedAtUtc` is the time of the retry that wrote it, not of the first handler success. A `BreachDetected` handler of the package is rejected because handler order is not guaranteed and it could record "informed" while another handler fails. A delivery that is dead-lettered leaves `InformedAtUtc` empty while B's clock runs: the Risks table and PR-5 cover it | Settled | Maintainer decision of Q1 (https://github.com/dlrivada/Encina/issues/5427#issuecomment-7950504863: "the moment the tenant was informed is stored as evidence"); GDPR Art. 33(5) (documentation of the breach); AGENTS.md section 3 (a `Left` is never reported as success; compliance gates fail closed: no proof without a delivery in B's tenant); `docs/plans/es-reliable-delivery-implementation-plan-2383.md` Phase 3 (a `Left` from `IEncina.Publish` fails the message) and `MartenOutboxOptions.PurgeProcessedAfter` | adversarial-reviewer pending |

### Settled choices with their options (S3 to S5 and S10)

<details>
<summary><strong>S3 (D5). Who may name another tenant as affected</strong></summary>

#### Options Considered
| Option | Pros | Cons |
|---|---|---|
| A: any caller of the service | Smallest | A tenant-A user who can reach the service fills tenant B's view with false records or triggers B's notifications: the write #5414 refuses |
| B: only trusted code (pipeline and rules) | Keeps #5414's refusal meaningful; needs no new permission | The operator route is #5426's, behind the core permission seam it delivers as its PR-0 (decided 2026-12-22) |
| C: accept from anyone, mark the claim unverified | B hears even an unverified claim | A spoofed record is accepted into B: fail-open; a status field on the record |

#### Chosen Option: B
#### Rationale
No tenant user can pass the list itself. That does not make a record that names B unforgeable: rules see `AffectedEntityType` and `AffectedEntityId`, which `SecurityEventFactory` copies from request properties, and detection also runs when the request returned a `Left`, so a user of A can send B's ids and cause records in B. A rule that derives tenants from request data must check them against data it owns: a duty of the rule author that PR-5 documents. #5358 D20 refuses a contradicting tenant only when an ambient tenant exists. Verified in the PR #5600 review.

Class: Settled
Settled by: #5358 D20 and #5414 (a caller cannot write under another tenant); #5358 D14 and #2972-D22 (https://github.com/dlrivada/Encina/issues/2972#issuecomment-6633607162, no public cross-tenant path); AGENTS.md section 3 and SPEC-002 DEC-006 (fail closed)
Verified: adversarial-reviewer 2026-12-23
</details>

<details>
<summary><strong>S4 (D3). How the affected tenants enter the service</strong></summary>

#### Options Considered
| Option | Pros | Cons |
|---|---|---|
| A: a new optional parameter of `RecordBreachAsync` | Smallest diff | A public path any caller can use (against S3); an omitted argument is not reported by the compiler (#5356) |
| B: a new overload | Source callers keep working | A compatibility layer (AGENTS.md section 3) and a public path |
| C: one request object | Room for more fields | Larger breaking change and still a public path |
| D: an internal path used only by the pipeline | No public cross-tenant path; the public signature, `DefaultNIS2IncidentHandler` and every test double stay unchanged | One internal interface |

#### Chosen Option: D (`IBreachDetectionRecorder`, implemented by the service and used by the pipeline when the service implements it)
#### Rationale
Follows S3; the same shape as the internal marker of #5358 D14. Cost: a decorator or application code that calls `IBreachDetector` and then `RecordBreachAsync` loses the ids for good, and #5489 cannot repair that (the owner event never held them); PR-5 documents it. Verified in the PR #5600 review.

Class: Settled
Settled by: S3; AGENTS.md section 3 (no compatibility layers)
Verified: adversarial-reviewer 2026-12-23
</details>

<details>
<summary><strong>S5 (D4). Who states the affected tenants</strong></summary>

#### Options Considered
| Option | Pros | Cons |
|---|---|---|
| A: the detection rule, through `PotentialBreach` | Only the rule can tell whose data matched | A rule with no lookup cannot know it; on the pipeline path `SecurityEventFactory` never sets `SecurityEvent.Metadata` (lines 80-85) and `SecurityEvent` carries no request tenant, so the rule has only its own lookup |
| B: the `SecurityEvent` factory, from request properties | Every rule inherits it | `Detection/SecurityEventFactory.cs` lines 80-85 copy request properties by reflection, which a tenant user controls: it reopens S3 |
| C: a declaration on the request or `[BreachMonitored]` | Natural for a bulk export | Same trust problem as B |

#### Chosen Option: A
#### Rationale
Only code can be trusted. Verified in the PR #5600 review.

Class: Settled
Settled by: S3; #5358 D14 and #2972-D22 (https://github.com/dlrivada/Encina/issues/2972#issuecomment-6633607162)
Verified: adversarial-reviewer 2026-12-23
</details>

<details>
<summary><strong>S10 (D22). EventIds of the new messages</strong></summary>

#### Options Considered
| Option | Pros | Cons |
|---|---|---|
| A: free ids 8737-8739 of the package range | Close semantic match | Only three ids, shared with five sibling claimants, and the range moves with #4007 SC-5 |
| B: the tail 8792-8799 | None | All of it is claimed (#813, #1964, #5353) |
| C: a new slot in the 10000+ zone, 53450-53499 | Room for the cluster; no collision with 53400-53449 of #5426 | A new registered range, registry row and `AssemblyRanges` entry |

#### Chosen Option: C
#### Rationale
New blocks are born only in the 10000+ zone and ids are packed from the first free one; the orchestrator may re-pick the slot at briefing. PR-2 edits three tables of `docs/engineering/eventid-block-registry.md` (Registered ranges, Blocks, and the Current block row of Security and compliance) or `EventIdRegistryAgreementTests` fails; #5426 PR-1 edits the same rows, so the second of the two rebases. 8770-8779 (freed by #5479) is below 10000 and not allocatable (AGENTS.md section 7). Verified in the PR #5600 review.

Class: Settled
Settled by: AGENTS.md section 7; registry read: Security and compliance is claimed up to 53449 by plans 4997, 5147 and 5426
Verified: adversarial-reviewer 2026-12-23
</details>

### Decided question

<details>
<summary><strong>Q1. The record model of the affected tenant, with how many tenants one finding names (D8 grouped with D7); decided 2026-12-22</strong></summary>

When a breach crosses tenants, does the affected tenant get its **own linked record** (B3: each tenant is a controller with its own clock, authority notification and closure) or **read one record owned by the caller's tenant** (B2: one controller, one clock)? And does one finding name one tenant or a list? The code cannot tell which deployment applies: B3 is right when tenant B is a separate controller (Art. 33(1) and 33(2)); B2 is right on a single-controller platform where B3 would mean N authority notifications and N clocks for one breach. Whether B is a controller or a processor is a legal fact of the deployment.

Facts read on `main`: the pipeline passes `nature`, `severity`, `detectedByRule`, `estimatedAffectedSubjects: 0`, a generic description and `tenantId`; no `detectedByUserId`, no IP address, and `SecurityEvent` is not stored. What a non-owner would read is the request type name and source text in `Nature` and `Description`, the owner tenant id, `DetectedByUserId` (set only by manual callers) and the `SubmittedByUserId` of phased reports (`ReadModels/BreachReadModel.cs`). The deadline query returns breaches with `ReportedToDPAAtUtc == null` and a status other than `Closed` (`DefaultBreachNotificationService.cs` lines 458-462 on `a600e740c`): one shared record means a report or a close by one party silences the warning of the other (the bug class of #5358), which is why B1 is not offered.

#### Options Considered

| Option | Record model | Pros | Cons |
|---|---|---|---|
| A: B2 with a list | One record owned by the caller's tenant; each affected tenant reads it; only the owner changes it | One clock, one authority notification, no linked-record consistency; wins on a single-controller platform | Cost against the siblings (below); an affected tenant that is passive in the owner cannot act; B reads the owner's wording |
| B: B3 with a list | The owner record plus one linked record per affected tenant, created by the recording service itself, right after the owner record is saved (a handler of `BreachDetected` does not work: see the trigger row) | Isolation: each controller has its own deadline, authority and closure (Art. 33(1)); no sibling criterion changes; wins when tenants are separate controllers | More records; needs idempotency and a failure path (M4, M5); one breach can mean N notifications |
| C: B3, one tenant per finding | As B; a rule returns one finding per affected tenant | Simplest member and tests | A bulk export spanning N tenants records N owner breaches and N detection rows |
| D: B2, one tenant per finding | As A, one tenant per finding | Smallest member | The costs of A and the cardinality of C |

**Cost of B2 (options A and D), stated inside the question.** It amends #5358 acceptance criterion 2 (`GetBreachAsync` would return a non-owner's record) and criterion 3 (list queries return only the ambient tenant's breaches; a new query is needed), and it conflicts with #5426: its criterion 3 ("never returns or changes a breach that has a tenant") makes "or a platform operator changes it" undeliverable, so B2 reduces to "only the caller's tenant changes it"; with a null caller tenant (the case #5324 D5 = (a) creates) B2 would let B read a null-tenant breach against #5426 criterion 4 and #5358 D22. The only way to keep both is that a null-owner record is never readable by an affected tenant, which then leaves B without any path in exactly that case. B3 conflicts with neither: the owner record stays tenantless or tenant-owned and #5426 serves it, the linked records are tenant-owned. Choosing B2 is therefore a decision that also reopens #5358 and #5426; it does not change the sense of the maintainer's #5324 D5.

#### What each option leads to (derived choices, not separate questions)

| Subject | A and D (B2) | B and C (B3) |
|---|---|---|
| Member and events (D6, D9) | `AffectedTenantIds` (A) or `AffectedTenantId` (D) on `PotentialBreach` and on `BreachDetected` only (a detection-time fact; the other six events do not repeat it); the read model holds the ids | Same member; the owner's `BreachDetected` carries the list, the linked record's `BreachDetected` carries `LinkedFromBreachId` and the owner's tenant is not on it (M1) |
| Query surface (D14) | A new method `GetBreachesAffectingTenantAsync`; `GetBreachesByTenantAsync` stays strict (#5358 D18 and D19) | Nothing new: tenant B reads its linked record with the existing methods |
| 72-hour clock (D12) | One clock, the owner's `DetectedAtUtc` | Decided: the linked record's deadline counts from the original detection time, never from the moment the linked record is created. The linked `BreachDetected` therefore carries the owner's original detection time in `DetectedAtUtc` (the field that starts the 72 hours, `BreachNotificationEvents.cs` line 32), so the aggregate (`BreachAggregate.cs` line 457), the projection (`BreachProjection.cs` line 68) and every handler of B keep computing `DetectedAtUtc + 72 h` unchanged; the moment the linked record was created goes in its own field, `LinkedAtUtc`. Neither of them is the moment B was informed: the maintainer decided that moment is stored as evidence, so S22 adds a durable proof, written when the application's `IBreachAffectedTenantNotifier` returned `Right` or an operator confirmed it (S23). Limit: the owner's own `DetectedAtUtc` is today the recording time, not the detection time (`RecordBreachAsync` takes no detection time, #5577), so the linked records inherit that limit until #5577 lands |
| Trigger of the linked records (found in the code) | Not applicable | (a) A handler of `BreachDetected`: rejected, it never runs in Block mode and in Warn mode only under one registration order, so B would hear of nothing in the strict mode (fail-open for B); that reason holds for today's `EventPublishingPipelineBehavior`, and after #2383 the outbox delivers in every mode, but (b) still keeps the creation independent of any handler. (b) **The recording service creates the linked records itself** after the owner create succeeds: independent of the mode and the order; cost: two or more saves, no atomicity. (c) A publish from the breach behavior: ties the linked records to the pipeline and duplicates the publisher. Option (b) is the one the maintainer decided ("the recording service creates them right after it saves the owner's record") |
| Linked-record consistency (D11) | Not applicable | The owner stream is saved first, so a crash never loses the owner record; nothing replays a failed linked create (the pipeline discards the `Left`, #2390, and a retried request gets a new owner id), so the real repair is the separate reconciliation issue the maintainer decided on, never a compensating step (AGENTS.md section 3, Art. 33(5)); atomic creation would need a new `Encina.Marten` capability, another issue |
| Idempotency (M5) | Not applicable | The linked stream id is a deterministic Guid of the owner breach id and the tenant; `CreateAsync` on an existing id returns a `Left` with `marten.stream_already_exists` (`MartenAggregateRepository.cs` lines 314-318, `ErrorCategory.AlreadyExists`): the writer maps exactly that code to success, only when B's read model exists (S20), and returns every other `Left`; a test covers the mapping (the issue's "N/A" for idempotency does not hold) |
| Failure (M4) | The record is one `RecordBreachAsync` and keeps #2390's discarded `Left` | The writer returns the `Left` of a failed linked create (code, never the message) and logs it by code, so the failure is visible even though the pipeline discards it (#2390, its own issue); it never reports success. While any linked record is missing (a failed create, or tenants beyond the bound of S17), `RecordDetectedAsync` returns a `Left` (`breach.linked_record_failed` or `breach.linked_records_pending`, the owner id in its details), logs an Error by code with the pending count (no ids) and adds the pending count to a counter whose only dimension is the outcome; how the gap stays visible before #5489 is Q2. The reconciliation of owner breaches without linked records is #5489, a sub-issue of #5427 (decided) |
| Null-owner record (D19) | A null-owner record is not readable by B (see cost) | The owner record is null-tenant and #5426 serves it; the linked records are tenant-owned, so there is no conflict |
| Warnings (D20) | One warning in the owner's context; B is not warned | Each linked record is an ordinary tenant breach, so #5358 D16 (publish in that tenant's context, after #5353) applies; its `BreachDetected` is never published in A's scope (S19) |
| Duplicates and own tenant (D17) | List only (A): duplicates collapse ordinally (#5358 D5); the caller's own tenant is kept | List only (B): duplicates collapse; the owner tenant resolved by S21 is dropped (it would create a record duplicating the owner's); one tenant (C): the rules are moot |
| Bound (D18, list options) | Not applicable (B2 not chosen) | Settled as S17: the breach is never refused and the stored list is never cut; at most 500 linked records are created per call, the rest are reported pending (M4) and completed by #5489 |
| M1: fields copied to a linked record | None: B reads the owner's record | `Severity`, the rule name, the original detection time and `LinkedFromBreachId`, plus a **generic** `Nature` and `Description` built by the writer (the owner's texts carry the request type and source and can name the originating tenant, so they are never copied literally); **not** the owner's tenant id, `DetectedByUserId` or phased reports, and not A's request context in the event metadata (S18). Decided: an affected tenant does not learn which tenant caused the breach; test `WriteAsync_LinkedRecordCarriesGenericText_NotTheOwnerNatureOrDescription` in `BreachLinkedRecordWriterTests.cs` |
| M2: does the owner see the affected ids | Yes: B reads them from the record | Decided: the owner sees how many tenants are affected, not which; the read model exposes only the count and the ids stay in the event stream (audit trail) and in the writer's input. The owner's `BreachDetected` is an `INotification`: A-side handlers receive the ids (in Warn mode today; in every mode once the #2383 outbox delivers it), and PR-5 documents that they must not expose or forward them |
| M3: the affected tenant is not checked to exist | A typo makes a record nobody reads | A typo makes an orphan linked record nobody reads, which loses the breach for the real tenant; there is no tenant registry in the package, so the plan documents it and logs the count (the same sub-choice as #5426 D28) |

#### Chosen Option: B, B3 with a list (decided by the maintainer on 2026-12-22: https://github.com/dlrivada/Encina/issues/5427#issuecomment-7950504863)

#### Rationale

Decided; the options above stay as the record of what was weighed. The deadline, closure and authority notification are per controller; B3 keeps each tenant's lifecycle isolated and conflicts with neither #5358 nor #5426. The cost of B3 is more records and a failure path. Class: Dilemma, answered by the maintainer.
</details>

### Open questions

<details>
<summary><strong>Q2 (D34). How a pending linked record stays visible until #5489 is deployed</strong></summary>

Settled for both options (M4): the `Left` is returned, never a success; an Error by code (`breach.linked_record_failed` or `breach.linked_records_pending`, EventIds in 53450-53499) with the pending count and no tenant id; the counter `breach.linked_records.total` with only an `outcome` dimension (`created`, `existing`, `failed`, `pending`); the owner's `BreachDetected` keeps every id (S17), so the gap stays derivable from the store. The question is whether PR-3b also writes a durable marker before #5489 exists. Whether the operator watches logs and metrics is a fact of the deployment that the code cannot tell.

#### Options Considered

| Option | Pros | Cons |
|---|---|---|
| A: log, counter and returned `Left` only; durable visibility comes with #5489's health check (number of unreconciled breaches) | No extra write on a path that usually fails because the store fails; no new event, read model field or query; nothing redundant once #5489 ships. Wins where logs and metrics are monitored (the OpenTelemetry deployments Encina targets) or #5489 ships in the same release | Before #5489, an unmonitored deployment sees the gap only in logs it does not read, and a restart loses the counter |
| B: A plus an owner event `BreachLinkedRecordsPending(PendingCount)`, a read-model `PendingLinkedRecordCount` and a Degraded entry in `BreachNotificationHealthCheck` while it is above 0 | Durable and visible without log monitoring, across restarts; the owner sees it in its own record. Wins on a small deployment with no log monitoring (the SPEC-002 reference practice) if PR-3b ships before #5489, and for records pending because of the 500 bound of S17: there the store works, so the marker is written | A write on the failing path (lost when the store is down, then A applies); a new event, field and health query (about 4 more files in PR-3b); redundant after #5489 |

#### Chosen Option: open; recommended A, with #5489 released together with PR-3b

#### Rationale

The marker of B fails when the store is down, though it is written for records left pending by the 500 bound, and it duplicates #5489's health check; releasing #5489 with PR-3b removes the window in which B wins. No rule decides it: both options return the `Left` and keep every id in the store (AGENTS.md section 3 and Art. 33(5) are met either way), and the last bullet of the Q1 decision ("returned and logged by code; a separate issue adds the reconciliation") supports A without forbidding B, and which one an operator sees is a fact of the deployment. Class: Dilemma, for the maintainer.
</details>

<details>
<summary><strong>Q3 (D37). Which identity runs per-tenant background publication (the #5358 D16 warnings)</strong></summary>

The outbox route of S19 (#2383) does not need it: its processor builds the request context itself from the outbox document, and Q4 excludes the temporary publication pass (its option C, an informing pass, may need it). The question remains for the #5358 D16 deadline warnings. A scope inside a user's request is refused, so such a publication runs in a background pass. The public `RunAsServiceAsync` takes a tenant (`IdentityScopeOptions.TenantId`) but needs a service identity the application declares (`encina.` names are reserved); the built-in scope a package may open carries no tenant (`RequestContextScopeFactory.cs` line 115 passes `tenantId: null`). The #5358 D16 follow-up (deadline warnings per tenant) needs the same thing.

#### Options Considered

| Option | Pros | Cons |
|---|---|---|
| A: the application declares a service identity and names it in `BreachNotificationOptions`; without it the pass logs by code and does not publish | Uses the public API as it is; no core change. Wins when the application already declares service identities | One more setting; an application that skips it is never warned per tenant (visible only in the log) |
| B: core gains a tenant-carrying built-in scope, used by the D16 follow-up | No application setting; one seam for both uses. Wins when several features or packages need per-tenant background work | A core change in another package and its own issue before the D16 follow-up |

#### Chosen Option: open; recommended B, opened as its own issue with the D16 follow-up

#### Rationale

With the outbox route and no temporary publication pass, only the #5358 D16 warnings need it (and the informing pass if Q4 chooses C), all in `Encina.Compliance.BreachNotification`; a setting that an application can forget leaves B unwarned, but no second package is named, which weakens the case for a core change. No rule decides it: both use public or core API within AGENTS.md section 3, and whether a core seam is worth it is a design trade-off, not a compliance question. Class: Dilemma, for the maintainer.
</details>

<details>
<summary><strong>Q4 (D38). How affected tenants are told before #2383 lands</strong></summary>

S19 delivers a linked `BreachDetected` through the #2383 outbox. Until #2383 is merged, the writer's session publishes nothing, so B's `BreachDetected` handlers are not called, and a linked record written in that window is **never** delivered afterwards: the #2383 listener writes outbox documents only in `BeforeSaveChangesAsync` of the commit that appends the event, and its plan has no backfill of events committed before it was deployed. The chain is long: the #2383 plan has nine phases, it depends on #2382, #1251 and #207, which are open, and it carries the label `p1-recommended`, not a release date. Whether PR-3b and #2383 reach users in the same release is a fact of the release plan, not of the code.

#### Options Considered

| Option | Pros | Cons |
|---|---|---|
| A: wait for #2383; until then B gets nothing proactive by default and learns only by reading its own record (the monitor is off by default and, when on, warns near the deadline with no tenant context) | No second delivery path; nothing to remove later; no marker and no identity question. Wins when #2383 is merged before the feature reaches users (pre-1.0, no users today) | Requires either a hard order (PR-3b is not merged before #2383, so the whole feature waits for #2383's nine phases and its open prerequisites #2382, #1251 and #207) or asking #2383 for a backfill of events committed before its deployment; without one of the two, every linked record written before #2383 is never delivered to B's handlers, not merely delivered late, and S22 never records B as informed |
| B: a temporary pass in #5489 publishes each linked record once in B's context, and #2383 removes it | B's handlers run before #2383 | Excluded: a path built only to be removed, against AGENTS.md section 3 line 21 (the #2383 plan reads the rule the same way for itself), with a marker, the identity of Q3 and a cut-over that must not tell B twice |
| C: a permanent informing pass of the package (in #5489's reconciliation, outside any request) calls the S23 notifier for each linked record with no `InformedAtUtc` and appends the proof on `Right`; the #2383 observer of S22 is then not needed for the proof | Meets Q1 without #2383: the notifier takes its data explicitly, the empty `InformedAtUtc` is the queue (no marker), it retries without the dead-letter-without-replay hole of the Risks table, and it is not transitional. PR-3b, PR-4 and #5489 no longer wait for #2383, #2382, #1251 and #207. Wins if the feature must reach users before #2383 | B's `BreachDetected` handlers still miss linked records written before #2383 (only the notifier tells B); a pass needs a lock or leader election and may need the identity of Q3 to run per tenant; telling B depends on the pass interval, not on the commit |

#### Chosen Option: open; recommended A with the hard order (PR-3b is not merged before #2383 and PR-6b)

#### Rationale

Pre-1.0 with no users, the window in which C wins does not reach anyone if the hard order holds, and A keeps one path that tells B at commit time; C is the better choice if the release cannot wait for #2383. Why A's backfill alternative loses: it asks #2383 for a one-off scan of events committed before its deployment, a migration helper AGENTS.md section 3 line 21 forbids. No rule decides between A and C: both meet the Q1 decision and AGENTS.md section 3; the choice is a release-plan trade-off. Class: Dilemma, for the maintainer. PR-3b is not briefed until Q4 is answered.
</details>

### Settled after screening (S23, formerly Q5)

<details>
<summary><strong>S23 (formerly Q5). What counts as "the affected tenant was informed"</strong></summary>

The maintainer decided that the moment the tenant was informed is stored as evidence (Q1), and S22 stores it durably. `BreachDetected` handlers are registered application-wide, not per tenant, and one that only logs or audits succeeds without telling anyone in B; `IEncina.Publish` returns `Right` with zero handlers (`Encina.NotificationDispatcher.cs` lines 68-73). So a handler run is not proof that the tenant was informed.

#### Options Considered

| Option | Pros | Cons |
|---|---|---|
| A: informed = the delivery of the linked `BreachDetected` in B's tenant context ran at least one handler and every handler returned `Right` | No new public API | Excluded: a logging or audit handler that succeeds, or no handler at all, would store a false moment, against the Q1 decision |
| B: informed = the application's `IBreachAffectedTenantNotifier.NotifyAsync` (`Abstractions/`) (public, implemented by the application, idempotent by linked breach id) returned `Right` for the delivered linked record | The proof means what it says: the application states which code tells the tenant | One more public interface (PublicAPI lines, a contract test in PR-6b) |
| C alone: only the operator confirmation below, with no notifier | No public interface, no startup check, no #2383 seam | Excluded: B is never told unless an operator acts, and the #5426 operator service does not exist yet, so nothing tells B and no moment is stored, against the Q1 decision |
| C: an explicit confirmation path, added to B: the platform operator records "B was informed at T" for a linked record through an internal method used by the #5426 operator service (permission, reason, audit), appending the same `BreachAffectedTenantInformed` with the confirming user | Covers the tenant told by hand (after a dead letter, or on a host with no processor) | A further method in the #5426 operator service and its audit entry |

#### Chosen Option: B plus C

#### Rationale

Screened as Settled (open to the maintainer's veto). The Q1 decision requires the stored moment to be the moment the tenant was informed; A can store a moment when nobody was told, so it is excluded; B is the only automatic option whose success means the tenant was told, and C is the only way a tenant told by hand gets its moment stored. Fail closed: in a multi-tenant application (the signals of S19) with no notifier registered the application does not start (`BreachAffectedTenantStartupValidator`, PR-6b); the same principle as ADR-050 line 80, which requires a real `IBreachNotifier` for this module. A single-tenant application has no other tenant to inform and starts as today (S2), and at run time a missing notifier returns `breach.tenant_not_informed`, so no notice is marked processed silently. C is its own pull request (PR-7).

Class: Settled
Settled by: maintainer decision of Q1 (https://github.com/dlrivada/Encina/issues/5427#issuecomment-7950504863, "the moment the tenant was informed is stored as evidence"); S22; AGENTS.md section 3 line 28 (fail closed); ADR-050 line 80 (same principle for `IBreachNotifier`); S2
Verified: adversarial-reviewer 2026-12-23
</details>

## Implementation Phases

PR-1 the model, PR-2 the internal pipeline path (affected tenants are recorded on the owner's event and reported pending, never accepted silently), PR-3a the startup validation of S19, PR-3 the linked-record writer in its own unit of work, PR-6a the proof-of-delivery model, PR-6b the recorder and the notifier of S22 and S23 (after #2383), PR-3b the service wiring and the end-to-end proof (after #2383 and PR-6b under Q4 option A), PR-4 the late naming of S16, PR-7 the operator confirmation of S23, PR-5 documentation (last). "PR-6" alone means PR-6a and PR-6b.

### Phase 1: Model, events, aggregate, projection (PR-1)
<details>
<summary>Tasks</summary>

1. `Model/PotentialBreach.cs`: `IReadOnlyList<string>? AffectedTenantIds { get; init; }` (S2: optional, empty means not known; XML docs name S5: the rule is the only writer).
2. `Services/AffectedTenantScope.cs` (`internal static`): `Normalize(IReadOnlyList<string>? ids, string? ownerTenantId)` returns the ordinal distinct, non-blank list without the owner tenant and never cuts it (S7, S17); the constant `FanOutBound = 500` lives here for the writer; `LinkedId(Guid ownerBreachId, string tenantId)` returns the deterministic Guid (SHA-256 of the two inputs, first 16 bytes).
3. `Events/BreachNotificationEvents.cs`: `BreachDetected` gains `IReadOnlyList<string>? AffectedTenantIds`, `Guid? LinkedFromBreachId`, `DateTimeOffset? LinkedAtUtc` (S6: in place, no upcaster).
4. `Aggregates/BreachAggregate.cs`: `Detect(..., string? moduleId = null, IReadOnlyList<string>? affectedTenantIds = null)` (trailing optional, S6) and `DetectLinked(ownerBreachId, originalDetectedAtUtc, linkedAtUtc, ...)`: the linked `BreachDetected` carries `DetectedAtUtc = originalDetectedAtUtc` and `LinkedAtUtc = linkedAtUtc`, so the deadline stays `DetectedAtUtc + 72 h` in `Apply` and in the projection, with no new branch there; the projection's `LastModifiedAtUtc` (today `domainEvent.DetectedAtUtc`, `BreachProjection.cs` line 71) becomes `LinkedAtUtc ?? DetectedAtUtc`, or a record created 60 hours late would claim it was last modified at detection; the XML docs of `DetectedAtUtc` (event, aggregate, read model) say that on a linked record it is the owner breach's original detection time, not the moment the record was created (`LinkedAtUtc`) nor the moment B was informed (S22), and name the #5577 limit; the aggregate state keeps the ids (private, never exposed on the read model); `ReadModels/BreachReadModel.cs` and `ReadModels/BreachProjection.cs`: `AffectedTenantCount` (no ids on the read model, M2), `LinkedFromBreachId`, `LinkedAtUtc`.
5. Tests: aggregate and projection unit tests (both shapes; `DetectLinked_LinkedSixtyHoursAfterDetection_DeadlineIsOriginalPlus72Hours`: a record linked 60 hours after detection has 12 hours left and its `BreachDetected.DetectedAtUtc` is the original time), `AffectedTenantScopeTests.cs` (dedupe, blank, owner dropped, 501 ids all kept, deterministic id), guard tests for the scope and for the aggregate, and the contract test `DetectAsync_RuleNamesAffectedTenants_ReturnsThemUnchanged` in `IBreachDetectorContractTests.cs` (S14; no public interface or abstract class changes).
</details>
<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina #5427, plan docs/plans/breach-affected-tenants-implementation-plan-5427.md, Phase 1 (PR-1). #5413 and #5414 are on main.
TASK: Add PotentialBreach.AffectedTenantIds, AffectedTenantScope, the BreachDetected fields, BreachAggregate.Detect/DetectLinked and the read model and projection fields.
KEY RULES: no upcaster; no tenant ids on the read model; ordinal matching; the owner tenant is dropped from the list; the list is never cut (S17); a linked BreachDetected carries the owner's original detection time in DetectedAtUtc (the deadline stays DetectedAtUtc + 72 h) and the creation moment in LinkedAtUtc, and neither is called the moment B was informed (S22); no public cross-tenant method; real aggregate and projection in tests; guard tests only in tests/Encina.GuardTests; CRAP check of AGENTS.md section 9.
REFERENCE FILES: src/Encina.Compliance.BreachNotification/Aggregates/BreachAggregate.cs, ReadModels/BreachProjection.cs, src/Encina.Compliance.ProcessorAgreements (ProcessorAgreementTenantScope.cs)
```
</details>

### Phase 2: The internal pipeline path, log messages, diagnostics (PR-2)
<details>
<summary>Tasks</summary>

1. `Services/IBreachDetectionRecorder.cs` (`internal interface`): `RecordDetectedAsync(PotentialBreach, string requestTypeName, string? tenantId, CancellationToken)` returning `ValueTask<Either<EncinaError, Guid>>`. `DefaultBreachNotificationService` implements it next to `IBreachNotificationService`: it resolves the owner tenant with `BreachTenantScope.TryResolveWrite` and logs 8795 for a missing required tenant, exactly as `RecordBreachAsync` (S21), normalizes the list against that resolved tenant and passes it to `BreachAggregate.Detect`; until PR-3b wires the writer, a non-empty normalized list never counts as accepted: after the owner save `RecordDetectedAsync` returns `breach.linked_records_pending` (`BreachNotificationErrors.cs`, the owner id in its details) and logs an Error by code with the pending count, exactly the M4 result PR-3b keeps for tenants it cannot create; `ServiceCollectionExtensions.cs` registers the same scoped instance for both (`TryAdd`, either order).
2. `BreachDetectionPipelineBehavior.cs`: `RecordBreachesAsync` uses the recorder when `_breachService` implements it, else the old call with no affected tenants and a counts-only Warning by code that they were not recorded (the breach is never denied; a test double of the public interface keeps compiling: `tests/Encina.LoadTests/.../BreachNotificationLoadTests.cs` line 544 and the NIS2 tests are unchanged). When the breach names affected tenants it logs the Warning of S8; the `Left` is still discarded (#2390, its own issue).
3. `Diagnostics/BreachNotificationLogMessages.cs`: ids from 53450 (cross-tenant Warning with counts; the pending Error with the count; linked-record outcomes in Phase 3); `BreachNotificationErrors.cs`: `breach.linked_records_pending`. The record span and the `breach.cross_tenant` tag of S9 (`Diagnostics/BreachNotificationDiagnostics.cs`) move to PR-3b, which wires the recording end to end, so PR-2 stays within 15 files. `src/Encina/Diagnostics/EventIdRanges.cs` (`ComplianceBreachNotificationAffectedTenants = (53450, 53499)`), `src/Encina/PublicAPI.Unshipped.txt`, the three registry tables of S10, the `AssemblyRanges` entry of `EncinaEventIdAllocationTests.cs`.
4. Tests: pipeline unit tests (affected tenants reach the recorder; a double of the public interface still records; two breaches in one request; empty list as today), service unit tests (a contradicting `tenantId` is refused with 8794; the resolved ambient tenant, not the argument, is dropped from the list; `RecordDetectedAsync_AffectedTenantsNamed_ReturnsPendingLeftWithOwnerId`: the owner is saved with every id and the result is `breach.linked_records_pending`, never `Right`), guard tests of `RecordDetectedAsync` (null breach, null or blank request type name) in `DefaultBreachNotificationServiceGuardTests.cs` so the service keeps its guard target; `dotnet build` of the LoadTests and NIS2 test projects proves they still compile.
</details>
<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Encina #5427, plan docs/plans/breach-affected-tenants-implementation-plan-5427.md, Phase 2 (PR-2). PR-1 is merged.
TASK: Add the internal IBreachDetectionRecorder, wire the pipeline to it, add the log messages 53450-53499 and the pending error code, and register the EventId range.
KEY RULES: the public IBreachNotificationService is not changed; RecordDetectedAsync resolves the owner tenant with BreachTenantScope.TryResolveWrite (8794, 8795) and drops that resolved tenant from the list; affected tenants are never accepted silently: with a non-empty list it returns breach.linked_records_pending (owner id in details) and logs an Error by code with the count; no tenant id or EncinaError.Message in logs; ids packed from 53450; the record span and tag are PR-3b's; range registered in EventIdRanges.cs, the registry and AssemblyRanges first; both registration orders; real service in tests with substituted repositories.
REFERENCE FILES: src/Encina.Compliance.BreachNotification/BreachDetectionPipelineBehavior.cs, Services/DefaultBreachNotificationService.cs, docs/engineering/eventid-block-registry.md
```
</details>

### Phase 3a: Startup validation of the affected-tenant preconditions (PR-3a, new sub-issue)
<details>
<summary>Tasks</summary>

1. `Services/BreachAffectedTenantStartupValidator.cs` (`internal sealed`, `IHostedLifecycleService`, the pattern of `OperationAuditMaskingStartupValidator`), registered by `BreachNotificationMartenExtensions.cs`: when `MultiTenancyMarker` or an `ITenantProvider` is registered (`IServiceProviderIsService`) or `BreachNotificationOptions.RequireTenantContext` is `true`, it fails startup unless the built store's `IDocumentStore.Options.Events.MetadataConfig.HeadersEnabled` and Encina's `Metadata.HeadersEnabled` and `CaptureTenantId` are all on (S19). PR-6b adds to the same validator the notifier check of S23. `AddEncinaBreachNotification` stays free of Marten types, so its `ValidateOnBuild` test of PR #5508 is unchanged.
2. The startup failure is user-visible in this PR, so this PR (not PR-5) adds its README section and its bullet to `changelog.d/5427-breach-affected-tenants.added.md` (by `docs-writer` and `mechanical-fixer`).
3. Tests: `BreachAffectedTenantRegistrationTests.cs` (`ValidateOnBuild`, `ValidateScopes`; each of the three flags off fails under each of the three signals; with none of them startup passes), `BreachAffectedTenantStartupValidatorGuardTests.cs` (constructor null checks and a valid construction, as `OperationAuditMaskingStartupValidatorGuardTests.cs` does), `BreachAffectedTenantStartupValidatorIntegrationTests.cs` (a host whose store is built with headers off and `MultiTenancyMarker` registered fails to start; the same host with headers on starts).
</details>
<details>
<summary>Prompt for AI Agents — Phase 3a</summary>

```text
CONTEXT: Encina #5427, plan docs/plans/breach-affected-tenants-implementation-plan-5427.md, Phase 3a (PR-3a). PR-1 and PR #5508 are merged.
TASK: Add BreachAffectedTenantStartupValidator and register it in BreachNotificationMartenExtensions.
KEY RULES: multi-tenant = MultiTenancyMarker or ITenantProvider registered (IServiceProviderIsService) or RequireTenantContext true; fail startup unless the built store's Options.Events.MetadataConfig.HeadersEnabled and Encina's HeadersEnabled and CaptureTenantId are on (S19); README and changelog bullet in this PR; guard tests only in tests/Encina.GuardTests; integration tests use a shared collection fixture.
REFERENCE FILES: src/Encina.Security.Audit/OperationAuditMaskingStartupValidator.cs, src/Encina.Marten/ConfigureMartenEventMetadata.cs, src/Encina.Marten/EventMetadataOptions.cs
```
</details>

### Phase 3: The linked-record writer in its own unit of work (PR-3, #5487)
<details>
<summary>Tasks</summary>

1. `Services/BreachLinkedRecordWriter.cs` (`internal sealed`, no publish dependency, trigger decided in Q1): `WriteAsync(ownerBreachId, tenants, original detection time, ...)` creates, for at most `AffectedTenantScope.FanOutBound` (500) tenants per call (S17), `BreachAggregate.DetectLinked` with the stream id `AffectedTenantScope.LinkedId(breachId, tenant)`, tenant B as `TenantId`, the M1 fields only (a generic text the writer builds, never the owner's `Nature` or `Description`), the owner's original detection time as `DetectedAtUtc` and `TimeProvider` for `LinkedAtUtc` (Q1, 72-hour row). Each create runs in its own unit of work (S18): a session from `IDocumentStore.LightweightSession()`, a `MartenAggregateRepository<BreachAggregate>` on it with `RequestContext.CreateAnonymousAt(now, new correlation id, tenant B)`, its own `MartenInlineProjectionDispatcher` on that session, no enrichers; nothing is published (S19); before the create the writer checks that the `TenantId` header will be persisted (store `MetadataConfig.HeadersEnabled`, Encina `HeadersEnabled` and `CaptureTenantId`) and, when it will not, logs an Error by code and still creates the record (S19). A create counts as done, after a `Right` or `marten.stream_already_exists`, only when B's read model exists, loaded through the writer's own session for B (M5, S20); any other `Left` is returned and logged by code only (M4); tenants beyond the bound and failed creates are reported as pending (an Error by code with the count, no ids, Q2); a linked record never triggers linking.
2. `BreachNotificationMartenExtensions.cs`, which already registers the projection and needs Marten, registers the writer with `TryAddScoped` (the startup validator is PR-3a's; the service does not call the writer yet: PR-3b); `BreachNotificationErrors.cs` (`breach.linked_record_failed`; `breach.linked_records_pending` is PR-2's), log messages and the counter `breach.linked_records.total` (outcome dimension only).
3. Tests: writer unit tests (one record per tenant, the bound leaves 1 of 501 pending, a create or `marten.stream_already_exists` with a read model becomes success and without one stays a `Left` (default options included), another `Left` is returned, a database-per-tenant store is pending, no cascade, fake clock: a write 60 hours after detection gives `DetectedAtUtc` the original time and `LinkedAtUtc` the clock's time), the write-time header check (header off: Error logged, record still created), guard tests, the writer's registration test with `ValidateOnBuild` and `ValidateScopes` in `BreachAffectedTenantRegistrationTests.cs`, `BreachLinkedRecordWriterIntegrationTests.cs` on Marten/PostgreSQL through the shared collection fixture, whose store already has headers on (`MartenFixture.cs` line 51; keep it so, or the `TenantId` assertion cannot pass), inside a request context of tenant A: B's events carry the `TenantId` header of tenant B (the #2383 outbox route depends on it, S19) and neither A's tenant, user nor correlation id in their metadata, nothing reaches the `CommittedEventCollector` of A's session (only while that collector exists: #2383 deletes it), B's read model is built and found by a session of B under conjoined tenancy, the writer returns `Right` there while the application's scoped session belongs to A (S20), no id of A's ambient `Activity` reaches B's events, a repeated write is idempotent, a projection `Left` with `ThrowOnProjectionError` followed by a retry is not reported as success.
</details>
<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Encina #5427, plan docs/plans/breach-affected-tenants-implementation-plan-5427.md, Phase 3 (PR-3, #5487). PR-1 and PR-2 are merged; the maintainer decided Q1 with B3 and a list. PR-3b wires the writer into the service.
TASK: Add BreachLinkedRecordWriter (each linked create in its own Marten session with a context of tenant B), its registration, the error codes, log messages and counter, and prove the isolation on PostgreSQL.
KEY RULES: never the request's session or IRequestContext, LightweightSession(tenantB) under conjoined tenancy (S18); nothing published, and B's events carry the TenantId header of tenant B, asserted in the integration test (the startup validator is PR-3a's), and the writer logging an Error by code at write time when the header will not be persisted while still creating the record; the integration fixture has headers on (S19); a linked BreachDetected carries the owner's original DetectedAtUtc and the creation moment in LinkedAtUtc; at most 500 creates per call, the rest pending (S17); a create or marten.stream_already_exists is done only when the read model exists, read through the writer's own session for B, never the scoped IReadModelRepository, default options included (S20); register in BreachNotificationMartenExtensions; a Left is returned, never swallowed; deterministic stream id; the owner's tenant id, user ids, phased reports, Nature and Description are never copied (generic text); integration tests use the shared Marten collection fixture and ClearAllDataAsync; guard tests only in tests/Encina.GuardTests.
REFERENCE FILES: src/Encina.Marten/MartenAggregateRepository.cs, src/Encina.Marten/EventMetadataEnrichmentService.cs, src/Encina.Marten/Projections/InlineProjectionDispatcher.cs, src/Encina/Core/RequestContext.cs
```
</details>

### Phase 3b: The service wiring and the end-to-end proof (PR-3b, new sub-issue, not briefed before Q4 is answered; after #2383 and PR-6b under option A)
<details>
<summary>Tasks</summary>

0. `Diagnostics/BreachNotificationDiagnostics.cs`: the record span around the recording (none exists, S9) with the tag `breach.cross_tenant` and the count of affected tenants, moved here from PR-2.
1. `Services/DefaultBreachNotificationService.cs`: the constructor takes an optional `BreachLinkedRecordWriter` (absent when the Marten extension is not registered: a non-empty list then fails closed as pending, M4); `RecordDetectedAsync` calls it after the owner `CreateAsync` succeeded, with the normalized list and the owner's detection time, and returns the owner id only when no linked record is pending; otherwise the `Left` of M4.
2. Tests: service unit tests (writer called after the owner create, never before or on its failure; a pending result is a `Left` carrying the owner id; the span and tag of S9), the constructor guard tests and the extended tests that build the service, `BreachAffectedTenantIntegrationTests.cs` (two tenants plus a third on Marten/PostgreSQL through the shared collection fixture and the real pipeline in Block and Warn mode: B reads its linked record by the existing methods, the third tenant gets `breach.not_found`, the owner's read model shows the count and no ids, the linked deadline counts from the original detection: B's `BreachDetected` and read model carry the owner's `DetectedAtUtc`, and a linked record repaired 60 hours later on a fake clock still shows 12 hours left).
</details>
<details>
<summary>Prompt for AI Agents — Phase 3b</summary>

```text
CONTEXT: Encina #5427, plan docs/plans/breach-affected-tenants-implementation-plan-5427.md, Phase 3b (PR-3b). PR-3 (the writer) is merged and the maintainer answered Q4 (under option A, #2383 and PR-6b are merged too).
TASK: Call BreachLinkedRecordWriter from RecordDetectedAsync after the owner record is saved, add the record span and tag of S9, and prove the whole path on PostgreSQL.
KEY RULES: owner first; a pending or failed linked record is a Left carrying the owner id, never a success (M4); the writer is called by the service, never by a BreachDetected handler; update every test that builds the service; integration tests use the shared Marten collection fixture; guard tests only in tests/Encina.GuardTests.
REFERENCE FILES: src/Encina.Compliance.BreachNotification/Services/BreachLinkedRecordWriter.cs, tests/Encina.IntegrationTests/Compliance/BreachNotification/BreachDetectionPipelineTenantIntegrationTests.cs
```
</details>

### Phase 4: Naming the affected tenants after detection (PR-4, S16)
<details>
<summary>Tasks</summary>

1. `Events/BreachNotificationEvents.cs`: `BreachAffectedTenantsAdded` (breach id, only the NEW ids, `OccurredAtUtc`, module id); `Aggregates/BreachAggregate.cs`: `AddAffectedTenants` (only on a breach whose `TenantId` is null, any other state refused by the aggregate; it keeps all known ids and raises the event only with the ones not yet known, none when there are none); `ReadModels/BreachProjection.cs` and `BreachReadModel.cs`: the count grows by the new ids, no ids (M2). A retry or a repeated naming therefore never inflates the owner's counter.
2. `Services/IBreachDetectionRecorder.cs` gains `AddAffectedTenantsAsync(Guid breachId, IReadOnlyList<string> tenantIds, CancellationToken)`: it loads the breach, refuses a tenant-owned one with `breach.not_found`, appends the event for the new ids only, then calls the writer of PR-3 for **all** requested tenants with the original detection time (so a retry after a failed create completes the missing records; `marten.stream_already_exists` is success under S20; the bound of S17 and the pending `Left` of M4 apply, and above 500 tenants a retry reaches the same first 500 again, so #5489 completes the rest from the missing ids). It is `internal`: the only caller is the operator service of #5426 (same package), after its gate; no public method crosses tenants (S3). Log messages in 53450-53499 (the writer's counter of PR-3 already counts the linked creates, so no new counter dimension); `PublicAPI.Unshipped.txt` and the manifest; guard tests of the new method in `DefaultBreachNotificationServiceGuardTests.cs`, so the service keeps its guard target of 15.
3. Tests: aggregate, projection and service unit tests, guard tests for the public `AddAffectedTenants` in `BreachAggregateGuardTests.cs` (null and empty list, blank entries; guard target 25 as in the table, precedent: that file's existing tests and the package guard target of 20). Named tests: `AddAffectedTenants_AlreadyKnownTenants_RaisesEventWithOnlyNewIds` (`BreachAggregateTests.cs`), `AddAffectedTenantsAsync_RetryAfterFailedCreate_CreatesMissingRecordsAndCountsOnce` (`DefaultBreachNotificationServiceTests.cs`), and the integration test (a null-tenant breach, two tenants named later, each reads its linked record, naming one again leaves the count unchanged, a tenant-owned breach is refused).
</details>
<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: Encina #5427, plan docs/plans/breach-affected-tenants-implementation-plan-5427.md, Phase 4 (PR-4). PR-3 and PR-3b are merged. The public operator method lives in #5426 (its PR-3, which comes after this PR), not here.
TASK: Add BreachAffectedTenantsAdded, BreachAggregate.AddAffectedTenants, the projection change and the internal recorder method that reuses the PR-3 writer.
KEY RULES: only null-tenant breaches, a refusal is a Left (ADR-053); internal only; the deadline stays the original detection; counts only on the read model and in logs; the event carries only the new ids and the writer gets all requested tenants; the Left of a linked create is returned and logged by code; guard tests only in tests/Encina.GuardTests.
REFERENCE FILES: src/Encina.Compliance.BreachNotification/Services/BreachLinkedRecordWriter.cs, Aggregates/BreachAggregate.cs
```
</details>

### Phase 6: Proof of delivery to the affected tenant (PR-6a the model, PR-6b the recorder; S22)
<details>
<summary>Tasks</summary>

PR-6a (task 1) needs only PR-1. PR-6b (tasks 2 and 3) comes after #2383, PR-3a, PR-3 and PR-6a. A linked record delivered before PR-6b would never get a proof, so with Q4 option A PR-3b is blocked by PR-6b; option C of Q4 moves the notifier call from the #2383 observer to a pass and changes task 2 accordingly.

1. PR-6a. `Events/BreachNotificationEvents.cs`: `BreachAffectedTenantInformed(Guid BreachId, DateTimeOffset InformedAtUtc, string Source, string? ConfirmedByUserId, string? ModuleId)` (`Source` is `notifier` or `operator`, S23; the user id only for an operator confirmation, PR-7); `Aggregates/BreachAggregate.cs`: `RecordTenantInformed(informedAtUtc)`, only on a linked record (`LinkedFromBreachId` set), refused with a `Left` otherwise (ADR-053), no event when `InformedAtUtc` is already set (the first recorded delivery wins); `ReadModels/BreachReadModel.cs` and `ReadModels/BreachProjection.cs`: `InformedAtUtc`; `BreachNotificationErrors.cs`: `breach.tenant_not_informed` (used by PR-6b).
PR-6a tests: aggregate and projection unit tests (first delivery wins, refusal on an owner record), `RecordTenantInformed` in `BreachAggregateGuardTests.cs`, the new code in `BreachNotificationErrorsTests.cs`.
2. PR-6b. `Abstractions/IBreachAffectedTenantNotifier.cs` (public, next to `IBreachNotifier`: `NotifyAsync(Guid linkedBreachId, string tenantId, BreachSeverity severity, DateTimeOffset detectedAtUtc, CancellationToken)` returning `ValueTask<Either<EncinaError, Unit>>`, `detectedAtUtc` being the original detection time; XML docs require it to be idempotent by linked breach id). `Services/BreachTenantInformedRecorder.cs` (`internal sealed`): implements the per-message delivery observer asked of #2383 (it runs before the outbox message is marked processed, whatever the handlers returned, so a failing unrelated handler never stops B being told; it receives the restored request context, returns `Either`, and its `Left` or exception, like a handler failure, fails the message: retry, then dead letter). It acts only for a `BreachDetected` with `LinkedFromBreachId`. It reads B's read model first: when `InformedAtUtc` is set it returns `Right` without calling the notifier again. It writes nothing, logs an Error by code and returns `breach.tenant_not_informed` (code of PR-6a, log message in `Diagnostics/BreachNotificationLogMessages.cs`, ids in 53450-53499) when the restored context's `TenantId` differs from the record's tenant or no notifier is registered (S22, S23). Otherwise it calls the notifier and, only on `Right`, opens B's own session as the writer does (S18) and appends `BreachAffectedTenantInformed` (`Source = notifier`) with `TimeProvider` time; on a concurrency conflict it reloads and retries; once the event is in the stream the step is a success even if the projection fails, and #5489 re-projects a linked stream whose read model lacks `InformedAtUtc` while the stream has the event (S20). `BreachAffectedTenantStartupValidator.cs` gains the S23 check, gated on the same multi-tenancy signals as S19: in a multi-tenant application, no `IBreachAffectedTenantNotifier` registered fails startup (fail closed); a single-tenant application has no other tenant to inform and starts as today (S2). PR-6b updates the "headers on starts" case of `BreachAffectedTenantStartupValidatorIntegrationTests.cs` to register a test notifier. Registered by `BreachNotificationMartenExtensions.cs`. That startup failure is user-visible in this PR, so this PR adds its README section and changelog bullet. If #2383 ships without a seam with those properties, this phase stops and reports, and the seam becomes a #2383 follow-up.
3. PR-6b tests: recorder unit tests (non-linked events ignored; already informed: notifier not called; a delivery with no tenant or another tenant, or no notifier, writes nothing and returns `breach.tenant_not_informed`; a notifier `Left` writes nothing and is returned; a concurrency conflict is retried; a projection failure after the append is a success; fake clock), `BreachTenantInformedRecorderGuardTests.cs`, `IBreachAffectedTenantNotifierContractTests.cs` (a real test notifier: same id twice is idempotent), the registration tests in `BreachAffectedTenantRegistrationTests.cs` (`ValidateOnBuild`, `ValidateScopes`; no notifier fails startup under each multi-tenancy signal and passes in a single-tenant application), and `BreachTenantInformedIntegrationTests.cs` on Marten/PostgreSQL through the shared collection fixture: a linked record delivered through the #2383 outbox gets `InformedAtUtc`; a failing notifier leaves it empty and the message is retried; a failed append fails the message and the retry writes the proof with the retry time; a redelivery keeps the first value and does not call the notifier; after the processed outbox documents are purged (`PurgeProcessedAfter`) the proof is still in B's stream and read model; B's handler sees `DetectedAtUtc` as the original detection time when the record was repaired 60 hours later.
</details>
<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT: Encina #5427, plan docs/plans/breach-affected-tenants-implementation-plan-5427.md, Phase 6 (PR-6a after PR-1; PR-6b after #2383 with its delivery observer, PR-3a, PR-3 and PR-6a).
TASK: Store the moment the affected tenant was informed as durable evidence: BreachAffectedTenantInformed on B's linked stream (PR-6a), written by the recorder after the application's IBreachAffectedTenantNotifier returned Right (PR-6b, S23).
KEY RULES: the maintainer decided the moment the tenant was informed is stored as evidence (S22, S23); LinkedAtUtc is not that moment and a handler run is not proof; read InformedAtUtc first and never call the notifier again when it is set; never written when the restored delivery TenantId differs from the record's tenant or no notifier is registered; an excluded case returns breach.tenant_not_informed so the message dead-letters; no notifier fails startup; reload and retry on a concurrency conflict; an appended proof is a success even if its projection fails; the observer runs before the message is marked processed and its Left fails the message; never from a BreachDetected handler; B's own session (S18); first recorded delivery wins; it survives the outbox purge; a Left is returned, never swallowed; guard tests only in tests/Encina.GuardTests.
REFERENCE FILES: docs/plans/es-reliable-delivery-implementation-plan-2383.md, src/Encina.Compliance.BreachNotification/Services/BreachLinkedRecordWriter.cs
```
</details>

### Phase 7: Operator confirmation that a tenant was informed (PR-7, S23 option C)
<details>
<summary>Tasks</summary>

1. `Services/IBreachDetectionRecorder.cs` gains `RecordTenantInformedAsync(Guid linkedBreachId, DateTimeOffset informedAtUtc, string confirmedByUserId, CancellationToken)`, implemented by `DefaultBreachNotificationService`: it loads the record, refuses an owner record (`breach.not_found`), appends `BreachAffectedTenantInformed` (`Source = operator`, the confirming user) unless `InformedAtUtc` is already set, in B's own session (S18); `internal`: the only caller is the operator service of #5426 after its gate (permission, reason, write-ahead audit entry), as S16. Log message in 53450-53499.
2. Tests: service unit tests (owner record refused, already informed keeps the first value, the confirming user is stored), guard tests of the new method in `DefaultBreachNotificationServiceGuardTests.cs`, and an operator case in `BreachTenantInformedIntegrationTests.cs`.
</details>
<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT: Encina #5427, plan docs/plans/breach-affected-tenants-implementation-plan-5427.md, Phase 7 (PR-7). PR-2, PR-3 and PR-6b are merged. The operator-facing method lives in #5426, after this PR.
TASK: Add the internal RecordTenantInformedAsync that stores an operator's confirmation that tenant B was told by hand.
KEY RULES: S23 option C; linked records only; first recorded moment wins; Source operator with the confirming user; internal only, behind the #5426 gate; B's own session (S18); a Left is returned, never swallowed; guard tests only in tests/Encina.GuardTests.
REFERENCE FILES: src/Encina.Compliance.BreachNotification/Services/IBreachDetectionRecorder.cs, Aggregates/BreachAggregate.cs
```
</details>

### Phase 5: Documentation and finalization (PR-5)
<details>
<summary>Tasks</summary>

1. `src/Encina.Compliance.BreachNotification/README.md` and `docs/features/breach-notification.md` (by `docs-writer`): how a rule names affected tenants and must check tenants derived from request data (S3), that a decorator calling `IBreachDetector` then `RecordBreachAsync` loses them (S4), what the owner and the affected tenant read, the clock and its #5577 limit, the pending linked records (Q2), the orphan-tenant note (M3), the Spain and EU scope, a pointer to the startup failures that PR-3a and PR-6b already documented (S19, S23); that a host with no hosted services (AWS Lambda, Azure Functions) runs neither that validator nor the #2383 processor, so it must run the processor elsewhere (S19), and with headers on nothing signals that delivery never happens there; that B's handlers are called at least once, so their external notifications must be idempotent by breach id (S19); `LinkedAtUtc` against the proof of delivery `InformedAtUtc` and how to implement `IBreachAffectedTenantNotifier` idempotently (S22, S23), and the operator alert for a linked record whose delivery was dead-lettered while B's clock runs (no `InformedAtUtc`), that these dead letters are not replayed with `DeadLetterManager`, and the remediation until #2383 replays through its processor: tell B outside the system and record it through the operator confirmation of PR-7 (S23 option C, Risks); no hand-typed coverage figures.
2. Load and benchmark justification files (AGENTS.md section 9 format): the path adds a handful of stream creates per detection, neither concurrent nor hot. Changelog fragment `changelog.d/5427-breach-affected-tenants.added.md` (by `mechanical-fixer`): the feature bullets, next to the startup-failure bullets PR-3a and PR-6b already added. No ADR (no cross-tenant visibility model: each tenant reads only its own record); no ROADMAP change.
3. Verification: `dotnet build --configuration Release` with 0 warnings, `dotnet test` of the four flags, per-flag measurement and the CRAP table.
</details>
<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: Encina #5427, plan docs/plans/breach-affected-tenants-implementation-plan-5427.md, Phase 5 (PR-5, after PR-4, PR-6b and PR-7 merge).
TASK: Document the affected tenants and add the two justification files.
KEY RULES: follow .claude/skills/encina-docs/SKILL.md; the startup failures are already documented by PR-3a and PR-6b, point to them; document hosts without hosted services, at-least-once delivery (idempotent notifier and handlers by breach id), LinkedAtUtc versus InformedAtUtc (S22, S23), the dead-letter alert and the operator confirmation of PR-7; English only; every identifier exists in src/; no hand-typed coverage figures; justification format of AGENTS.md section 9.
REFERENCE FILES: src/Encina.Compliance.BreachNotification/README.md, docs/features/breach-notification.md
```
</details>

## Research

### Relevant Standards & Specifications

| Standard | Relevance |
|---|---|
| GDPR Art. 33(1), 33(2), 33(3), 33(5), Art. 34 | 72 hours from awareness; the processor tells the controller; the content a controller needs (nature, contact point, consequences, measures, the M1 field set); documentation; communication to data subjects |
| SPEC-002 DEC-006, REQ-061 | Compliance gates fail closed; persisted records carry the tenant id of the request |
| ADR-046, ADR-050, ADR-018, ADR-021 | Tenant key in persisted shapes before 1.0; modules and required audit; cross-cutting check; EventIds |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|---|---|---|
| `BreachAggregate`, `BreachProjection`, `BreachReadModel` | `src/Encina.Compliance.BreachNotification/` | Owner and linked records |
| `IAggregateRepository<BreachAggregate>` | `src/Encina.Marten/` | One stream per record; `CreateAsync` on an existing id gives the idempotency |
| `MartenAggregateRepository` (`CreateAsync`, `marten.stream_already_exists`), `MartenInlineProjectionDispatcher`, `RequestContext.CreateAnonymousAt` | `src/Encina.Marten/`, `src/Encina/Core/RequestContext.cs` | The writer's idempotency mapping and its own unit of work per linked record (S18); `EventPublishingPipelineBehavior` is not used (Q1, S19) |
| `BreachNotificationDiagnostics`, `BreachNotificationLogMessages`, `BreachNotificationErrors` | `src/Encina.Compliance.BreachNotification/` | Tag, count, ids, code |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Compliance.BreachNotification` (affected tenants) | 53450-53499 | S10; claimed up to 53449 by plans 4997 (53300-53349), 5147 (53350-53399) and 5426 (53400-53449); `git branch -r --list "origin/docs/*"` shows docs/plan-5426 as the only sibling plan branch; the registry reserves up to 52349; 8700-8799 is untouched |

EventId range: 53450-53499

### Coverage targets

Current targets `Encina.Compliance.BreachNotification`: unit 70, guard 20, contract 15, property 15, integration 67

Current targets `cov:Encina.Compliance.BreachNotification/BreachDetectionPipelineBehavior.cs`: unit 100, guard 17, contract 33, integration 67

Current targets `cov:Encina.Compliance.BreachNotification/Services/DefaultBreachNotificationService.cs`: unit 96, guard 3

Targets of `Services/DefaultBreachNotificationService.cs` after PR #5508 (the ones PR-1 to PR-4 keep): unit 96, guard 15

Manifest per-file targets on `origin/main` `3feec4757`, re-read for every row on 2026-12-23: `BreachNotificationErrors.cs` (unit 100), `Diagnostics/BreachNotificationLogMessages.cs` (unit 0, no executable lines), `Diagnostics/BreachNotificationDiagnostics.cs` (unit 46, guard 12), the two files quoted above; the other files of the table have none. PR #5508 (#5414, a prerequisite) raises them before PR-1: `ServiceCollectionExtensions.cs` unit 94 and guard 76, `Services/DefaultBreachNotificationService.cs` unit 96 and guard 15 (measured 15.1), `Services/BreachTenantScope.cs` unit 100 and guard 91. No row may go below the manifest as it stands when its PR is briefed; the brief re-reads it. No target is lowered; property is 0 for every new file (no complex logic, S14).

Proposed targets for the files of this plan:

| File | unit | guard | contract | integration | Justification |
|---|---:|---:|---:|---:|---|
| `Services/AffectedTenantScope.cs` | 100 | 50 | 0 | 40 | Every branch of the pure helper is unit-driven; guard reaches the null list; contract 0: internal type; integration reaches it through the writer |
| `Services/BreachLinkedRecordWriter.cs` | 95 | 40 | 0 | 70 | Create, replay, read-model check, bound, failure, generic-text and no-cascade branches are unit-driven; guard reaches the constructor and method arguments; contract 0: internal type; PostgreSQL drives the isolated sessions and real streams |
| `Services/IBreachDetectionRecorder.cs`, `Abstractions/IBreachAffectedTenantNotifier.cs`, `Diagnostics/BreachNotificationLogMessages.cs` | 0 | 0 | 0 | 0 | Interfaces and source-generated delegates have no executable lines; the notifier's contract test runs a real implementation in the test project |
| `Aggregates/BreachAggregate.cs` | 90 | 25 | 0 | 60 | `Detect`, `DetectLinked`, `AddAffectedTenants` and `RecordTenantInformed` branches are unit-driven; guard reaches the argument checks; contract 0: no public contract of its own |
| `ReadModels/BreachProjection.cs`, `ReadModels/BreachReadModel.cs` | 90 | 0 | 0 | 60 | Copy of the new members is unit-driven; no guarded parameters; integration proves the real projection |
| `Model/PotentialBreach.cs`, `Events/BreachNotificationEvents.cs` | 0 | 0 | 0 | 0 | Records with init properties: no executable lines worth a target; the members are exercised through the aggregate and the rules |
| `BreachNotificationErrors.cs` | 100 | 0 | 0 | 0 | Unchanged target of 100; static factories with no parameters worth guarding |
| `Diagnostics/BreachNotificationDiagnostics.cs` | 80 | 12 | 0 | 0 | Raised from the current unit 46 by the counter of PR-3 and the record span and tag of PR-3b, which unit tests drive; guard stays at the current 12 (guard tests call the three outcome recorders with a null activity); no contract surface; integration is not an obligation for instrumentation |
| `BreachNotificationMartenExtensions.cs` | 100 | 20 | 0 | 100 | One registration method; PR-3a, PR-3 and PR-6b add three registrations (the startup validator, the writer, the recorder) and no branch, the logic lives in their own files: the registration tests run every line; guard reaches its null check and the method entry (about two lines in nine); no public contract of its own; the integration tests register through it. No manifest target on `origin/main` to keep |
| `Services/BreachAffectedTenantStartupValidator.cs` | 95 | 30 | 0 | 60 | New in PR-3a (S19), extended in PR-6b with the notifier check (S23): the no-signal, each-signal-with-each-flag-off, all-on and no-notifier branches are unit-driven through the registration tests; guard reaches the constructor null checks and a valid construction (the precedent `OperationAuditMaskingStartupValidator.cs` has guard 45); contract 0: internal type; integration runs it at host start with headers on and in the host that fails with headers off, but not every flag combination |
| `Services/BreachTenantInformedRecorder.cs` | 95 | 40 | 0 | 70 | New in PR-6b (S22, S23): the non-linked-event, already-informed, wrong-tenant, no-notifier, notifier-`Left`, conflict-retry and projection-failure branches are unit-driven; guard reaches the constructor and method arguments; contract 0: internal type; PostgreSQL drives the real delivery, a failing notifier and the purge |
| `BreachDetectionPipelineBehavior.cs`, `Services/DefaultBreachNotificationService.cs` | unchanged | unchanged | unchanged | unchanged | The targets above stay (the service at unit 96 and guard 15, the values after #5508); the new branches are unit-driven and PR-2's guard tests keep the service's guard target |
| `ServiceCollectionExtensions.cs` | 94 | 76 | 0 | 0 | The targets PR #5508 sets (unit 94, guard 76), kept: DI tests build the provider in both orders and guard tests reach the null checks; no contract surface |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Production (member, scope, events, aggregate, read model, projection, recorder, service, pipeline, writer, startup validator, informed recorder, notifier, errors, log messages, diagnostics, extensions, Marten extensions) | 18 | PR-1 to PR-4, PR-6a, PR-6b, PR-7 |
| Event ID registration (ranges, registry, test map, core PublicAPI) | 4 | PR-2 |
| `PublicAPI.Unshipped.txt`, manifest, changelog fragment | 3 | PublicAPI and manifest edited in most PRs; the fragment in PR-3a, PR-6b and PR-5 |
| Tests (unit, registration, guard, contract, integration) | 22 | PR-1 to PR-4, PR-6a, PR-6b, PR-7 |
| Documentation and justifications | 4 | README in PR-3a, PR-6b and PR-5; the rest in PR-5 (the changelog fragment is counted above) |

### Pull Request Split

New files: `src/Encina.Compliance.BreachNotification/Services/AffectedTenantScope.cs`, `src/Encina.Compliance.BreachNotification/Services/IBreachDetectionRecorder.cs`, `src/Encina.Compliance.BreachNotification/Services/BreachLinkedRecordWriter.cs`, `src/Encina.Compliance.BreachNotification/Services/BreachAffectedTenantStartupValidator.cs`, `src/Encina.Compliance.BreachNotification/Services/BreachTenantInformedRecorder.cs`, `src/Encina.Compliance.BreachNotification/Abstractions/IBreachAffectedTenantNotifier.cs`, `tests/Encina.ContractTests/Compliance/BreachNotification/IBreachAffectedTenantNotifierContractTests.cs`, `tests/Encina.IntegrationTests/Compliance/BreachNotification/BreachAffectedTenantStartupValidatorIntegrationTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachTenantInformedRecorderTests.cs`, `tests/Encina.GuardTests/Compliance/BreachNotification/BreachTenantInformedRecorderGuardTests.cs`, `tests/Encina.IntegrationTests/Compliance/BreachNotification/BreachTenantInformedIntegrationTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/AffectedTenantScopeTests.cs`, `tests/Encina.GuardTests/Compliance/BreachNotification/AffectedTenantScopeGuardTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachLinkedRecordWriterTests.cs`, `tests/Encina.GuardTests/Compliance/BreachNotification/BreachLinkedRecordWriterGuardTests.cs`, `tests/Encina.GuardTests/Compliance/BreachNotification/BreachAffectedTenantStartupValidatorGuardTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachAffectedTenantRegistrationTests.cs`, `tests/Encina.IntegrationTests/Compliance/BreachNotification/BreachLinkedRecordWriterIntegrationTests.cs`, `tests/Encina.IntegrationTests/Compliance/BreachNotification/BreachAffectedTenantIntegrationTests.cs`, `tests/Encina.LoadTests/Compliance/BreachNotification/BreachAffectedTenants.md`, `tests/Encina.BenchmarkTests/Compliance/BreachNotification/BreachAffectedTenants.md`, `changelog.d/5427-breach-affected-tenants.added.md`

New types: `AffectedTenantScope`, `IBreachDetectionRecorder`, `BreachLinkedRecordWriter`, `BreachAffectedTenantStartupValidator`, `BreachTenantInformedRecorder`, `BreachAffectedTenantInformed`, `IBreachAffectedTenantNotifier`

| PR | Files | Lines |
|----|-------|-------|
| Plan | `docs/plans/breach-affected-tenants-implementation-plan-5427.md` | 640 |
| PR-1 | `src/Encina.Compliance.BreachNotification/Model/PotentialBreach.cs`, `src/Encina.Compliance.BreachNotification/Events/BreachNotificationEvents.cs`, `src/Encina.Compliance.BreachNotification/Aggregates/BreachAggregate.cs`, `src/Encina.Compliance.BreachNotification/ReadModels/BreachReadModel.cs`, `src/Encina.Compliance.BreachNotification/ReadModels/BreachProjection.cs`, `src/Encina.Compliance.BreachNotification/Services/AffectedTenantScope.cs`, `src/Encina.Compliance.BreachNotification/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.BreachNotification.json`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachAggregateTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachProjectionTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/AffectedTenantScopeTests.cs`, `tests/Encina.GuardTests/Compliance/BreachNotification/AffectedTenantScopeGuardTests.cs`, `tests/Encina.GuardTests/Compliance/BreachNotification/BreachAggregateGuardTests.cs`, `tests/Encina.ContractTests/Compliance/BreachNotification/IBreachDetectorContractTests.cs` | 950 |
| PR-2 | `src/Encina.Compliance.BreachNotification/Services/IBreachDetectionRecorder.cs`, `src/Encina.Compliance.BreachNotification/Services/DefaultBreachNotificationService.cs`, `src/Encina.Compliance.BreachNotification/BreachDetectionPipelineBehavior.cs`, `src/Encina.Compliance.BreachNotification/ServiceCollectionExtensions.cs`, `src/Encina.Compliance.BreachNotification/Diagnostics/BreachNotificationLogMessages.cs`, `src/Encina.Compliance.BreachNotification/BreachNotificationErrors.cs`, `src/Encina/Diagnostics/EventIdRanges.cs`, `src/Encina/PublicAPI.Unshipped.txt`, `docs/engineering/eventid-block-registry.md`, `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs`, `.github/coverage-manifest/Encina.Compliance.BreachNotification.json`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachDetectionPipelineBehaviorTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/DefaultBreachNotificationServiceTests.cs`, `src/Encina.Compliance.BreachNotification/PublicAPI.Unshipped.txt`, `tests/Encina.GuardTests/Compliance/BreachNotification/DefaultBreachNotificationServiceGuardTests.cs` | 800 |
| PR-3a (new sub-issue, S19) | `src/Encina.Compliance.BreachNotification/Services/BreachAffectedTenantStartupValidator.cs`, `src/Encina.Compliance.BreachNotification/BreachNotificationMartenExtensions.cs`, `.github/coverage-manifest/Encina.Compliance.BreachNotification.json`, `src/Encina.Compliance.BreachNotification/README.md`, `changelog.d/5427-breach-affected-tenants.added.md`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachAffectedTenantRegistrationTests.cs`, `tests/Encina.GuardTests/Compliance/BreachNotification/BreachAffectedTenantStartupValidatorGuardTests.cs`, `tests/Encina.IntegrationTests/Compliance/BreachNotification/BreachAffectedTenantStartupValidatorIntegrationTests.cs` | 550 |
| PR-3 (#5487) | `src/Encina.Compliance.BreachNotification/Services/BreachLinkedRecordWriter.cs`, `src/Encina.Compliance.BreachNotification/BreachNotificationMartenExtensions.cs`, `src/Encina.Compliance.BreachNotification/BreachNotificationErrors.cs`, `src/Encina.Compliance.BreachNotification/Diagnostics/BreachNotificationLogMessages.cs`, `src/Encina.Compliance.BreachNotification/Diagnostics/BreachNotificationDiagnostics.cs`, `src/Encina.Compliance.BreachNotification/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.BreachNotification.json`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachLinkedRecordWriterTests.cs`, `tests/Encina.GuardTests/Compliance/BreachNotification/BreachLinkedRecordWriterGuardTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachAffectedTenantRegistrationTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachNotificationErrorsTests.cs`, `tests/Encina.IntegrationTests/Compliance/BreachNotification/BreachLinkedRecordWriterIntegrationTests.cs` | 950 |
| PR-3b (new sub-issue, after #2383 and PR-6b) | `src/Encina.Compliance.BreachNotification/Services/DefaultBreachNotificationService.cs`, `src/Encina.Compliance.BreachNotification/Diagnostics/BreachNotificationDiagnostics.cs`, `.github/coverage-manifest/Encina.Compliance.BreachNotification.json`, `tests/Encina.UnitTests/Compliance/BreachNotification/DefaultBreachNotificationServiceTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/DefaultBreachNotificationServiceExtendedTests.cs`, `tests/Encina.GuardTests/Compliance/BreachNotification/DefaultBreachNotificationServiceGuardTests.cs`, `tests/Encina.IntegrationTests/Compliance/BreachNotification/BreachAffectedTenantIntegrationTests.cs` | 650 |
| PR-4 (S16) | `src/Encina.Compliance.BreachNotification/Events/BreachNotificationEvents.cs`, `src/Encina.Compliance.BreachNotification/Aggregates/BreachAggregate.cs`, `src/Encina.Compliance.BreachNotification/ReadModels/BreachProjection.cs`, `src/Encina.Compliance.BreachNotification/ReadModels/BreachReadModel.cs`, `src/Encina.Compliance.BreachNotification/Services/IBreachDetectionRecorder.cs`, `src/Encina.Compliance.BreachNotification/Services/DefaultBreachNotificationService.cs`, `src/Encina.Compliance.BreachNotification/Diagnostics/BreachNotificationLogMessages.cs`, `src/Encina.Compliance.BreachNotification/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.BreachNotification.json`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachAggregateTests.cs`, `tests/Encina.GuardTests/Compliance/BreachNotification/BreachAggregateGuardTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachProjectionTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/DefaultBreachNotificationServiceTests.cs`, `tests/Encina.GuardTests/Compliance/BreachNotification/DefaultBreachNotificationServiceGuardTests.cs`, `tests/Encina.IntegrationTests/Compliance/BreachNotification/BreachAffectedTenantIntegrationTests.cs` | 850 |
| PR-6a (S22, the model) | `src/Encina.Compliance.BreachNotification/Events/BreachNotificationEvents.cs`, `src/Encina.Compliance.BreachNotification/Aggregates/BreachAggregate.cs`, `src/Encina.Compliance.BreachNotification/ReadModels/BreachReadModel.cs`, `src/Encina.Compliance.BreachNotification/ReadModels/BreachProjection.cs`, `src/Encina.Compliance.BreachNotification/BreachNotificationErrors.cs`, `src/Encina.Compliance.BreachNotification/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.BreachNotification.json`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachAggregateTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachProjectionTests.cs`, `tests/Encina.GuardTests/Compliance/BreachNotification/BreachAggregateGuardTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachNotificationErrorsTests.cs` | 500 |
| PR-6b (S22, S23, after #2383) | `src/Encina.Compliance.BreachNotification/Services/BreachTenantInformedRecorder.cs`, `src/Encina.Compliance.BreachNotification/Abstractions/IBreachAffectedTenantNotifier.cs`, `src/Encina.Compliance.BreachNotification/Services/BreachAffectedTenantStartupValidator.cs`, `src/Encina.Compliance.BreachNotification/BreachNotificationMartenExtensions.cs`, `src/Encina.Compliance.BreachNotification/Diagnostics/BreachNotificationLogMessages.cs`, `src/Encina.Compliance.BreachNotification/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Compliance.BreachNotification.json`, `src/Encina.Compliance.BreachNotification/README.md`, `tests/Encina.IntegrationTests/Compliance/BreachNotification/BreachAffectedTenantStartupValidatorIntegrationTests.cs`, `changelog.d/5427-breach-affected-tenants.added.md`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachTenantInformedRecorderTests.cs`, `tests/Encina.GuardTests/Compliance/BreachNotification/BreachTenantInformedRecorderGuardTests.cs`, `tests/Encina.ContractTests/Compliance/BreachNotification/IBreachAffectedTenantNotifierContractTests.cs`, `tests/Encina.UnitTests/Compliance/BreachNotification/BreachAffectedTenantRegistrationTests.cs`, `tests/Encina.IntegrationTests/Compliance/BreachNotification/BreachTenantInformedIntegrationTests.cs` | 950 |
| PR-7 (S23 option C) | `src/Encina.Compliance.BreachNotification/Services/IBreachDetectionRecorder.cs`, `src/Encina.Compliance.BreachNotification/Services/DefaultBreachNotificationService.cs`, `src/Encina.Compliance.BreachNotification/Diagnostics/BreachNotificationLogMessages.cs`, `.github/coverage-manifest/Encina.Compliance.BreachNotification.json`, `tests/Encina.UnitTests/Compliance/BreachNotification/DefaultBreachNotificationServiceTests.cs`, `tests/Encina.GuardTests/Compliance/BreachNotification/DefaultBreachNotificationServiceGuardTests.cs`, `tests/Encina.IntegrationTests/Compliance/BreachNotification/BreachTenantInformedIntegrationTests.cs` | 450 |
| PR-5 | `src/Encina.Compliance.BreachNotification/README.md`, `docs/features/breach-notification.md`, `tests/Encina.LoadTests/Compliance/BreachNotification/BreachAffectedTenants.md`, `tests/Encina.BenchmarkTests/Compliance/BreachNotification/BreachAffectedTenants.md`, `changelog.d/5427-breach-affected-tenants.added.md` | 350 |

Split before the verification of 2026-12-23: PR-3 with 14 listed files, 16 real. After: PR-1 14 (it takes the contract test of S14), PR-2 15 (it gains `BreachNotificationErrors.cs` and the package `PublicAPI.Unshipped.txt` for the pending `Left`, and gives the record span's `BreachNotificationDiagnostics.cs` to PR-3b and the contract test to PR-1), PR-3a 8 (the startup validator of S19 with its README and changelog lines, split out of PR-3), PR-3 12, PR-3b 7, PR-4 15 (its new service method takes guard tests; it adds no counter dimension, so `BreachNotificationDiagnostics.cs` leaves it), PR-6a 11 (it takes `breach.tenant_not_informed` and its test from PR-6b), PR-6b 15 (the recorder and the notifier of S22 and S23 with the notifier startup check, its update of the PR-3a integration test, README and changelog lines), PR-7 7 (the operator confirmation of S23), PR-5 5 files.

#### Test types per PR

| PR | Unit | Guard | Contract | Integration |
|---|---|---|---|---|
| PR-1 | Required | Required | Required: `IBreachDetectorContractTests.cs`, the rule's `AffectedTenantIds` come back unchanged (S14); no public interface or abstract class changes | No: no write path yet |
| PR-2 | Required | Required: no public member with parameters changes (the recorder, the service and the diagnostics are internal; `AddEncinaBreachNotification` and the pipeline behavior keep their signatures), but `RecordDetectedAsync` adds lines to the service, whose guard target is 15 after #5508 (measured 15.1), so `DefaultBreachNotificationServiceGuardTests.cs` gains its argument tests | No: the contract test landed in PR-1 (S14); no public interface or abstract class changes | No: in PR-3 and PR-3b |
| PR-3a | Required | Required | No: internal validator | Required: a host that fails to start with headers off |
| PR-3 | Required | Required | No: internal writer | Required: the isolation of S18 to S20 |
| PR-3b | Required | Required | No: public contract unchanged | Required: the end-to-end path |
| PR-4 | Required | Required | No: internal recorder method | Required |
| PR-6a | Required | Required | No: the new event is a sealed record, `BreachAggregate` a sealed class | No: no delivery path yet |
| PR-6b | Required | Required | Required: `IBreachAffectedTenantNotifierContractTests.cs` for the public notifier (S23) | Required: delivery through the real #2383 outbox, a failing notifier and the purge |
| PR-7 | Required | Required | No: internal recorder method | Required: an operator confirmation stored on B's linked record |

## Combined AI Agent Prompts

<details>
<summary>Combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina (pre-1.0, .NET 10, C# 14). Issue #5427: a detected breach names the tenants whose data is affected, next to the caller's tenant. Package src/Encina.Compliance.BreachNotification (Marten on PostgreSQL only; no 10-provider matrix).
IMPLEMENTATION OVERVIEW: (1) PotentialBreach.AffectedTenantIds written only by the rule (never by request properties); (2) BreachDetected, aggregate, projection and read model carry the list (count only on the read model); (3) an internal IBreachDetectionRecorder is the only path that accepts the list, resolves the owner tenant with BreachTenantScope.TryResolveWrite, and no public method crosses tenants; (4) the recording service itself (not a BreachDetected handler) creates one idempotent linked record per affected tenant, each in its own Marten session with a context of tenant B, never published in A's scope, at most 500 per call, with a generic text and no owner data; every id stays on the owner's event and a missing linked record is a Left, never a success; a linked BreachDetected carries the owner's original DetectedAtUtc and its creation moment in LinkedAtUtc; until PR-3b, a named affected tenant makes RecordDetectedAsync return the pending Left (never accepted silently); delivery in B's context is planned through the #2383 outbox (still open; how B is told before it lands is Q4) through the TenantId header, and BreachAffectedTenantStartupValidator fails startup of a multi-tenant application (MultiTenancyMarker or ITenantProvider registered, or RequireTenantContext true) whose store or Encina options do not persist that header, with a write-time Error when tenancy is not visible at startup; (5) the operator names tenants later through an internal method whose event carries only the new ids; (6) after #2383, a durable proof BreachAffectedTenantInformed written when the application's IBreachAffectedTenantNotifier returned Right (S22, S23; no notifier fails startup; never written when the restored delivery tenant is not B); (7) an internal operator confirmation for a tenant told by hand (PR-7); (8) docs and justification files.
KEY PATTERNS: Either<EncinaError,T>, a Left is returned never swallowed; EncinaError.Message and tenant ids never reach logs or tags; ordinal matching, owner dropped, blank dropped; deterministic linked stream id; TimeProvider; ids 53450-53499 registered first; the public IBreachNotificationService signature is unchanged; Q1 is decided (B3 with a list); guard tests only in tests/Encina.GuardTests; per-flag targets of the plan; CRAP check.
REFERENCE FILES: docs/plans/breach-affected-tenants-implementation-plan-5427.md, src/Encina.Compliance.BreachNotification/BreachDetectionPipelineBehavior.cs, src/Encina.Compliance.BreachNotification/Services/DefaultBreachNotificationService.cs
```
</details>

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | #5413 removed the cache of this service (S13) |
| 2 | OpenTelemetry | ✅ | S9: `breach.cross_tenant` tag and a count; no ids |
| 3 | Structured Logging | ✅ | S8, S10: Warning with counts, ids 53450-53499; an Error by code with the pending count of linked records (M4, Q2) |
| 4 | Health Checks | ❌ | No new dependency; the existing check reads every tenant through the marker of #5358 D14 and a test shows it still sees breaches that name affected tenants; the unreconciled-breach check is #5489's (option B of Q2 would add one earlier) |
| 5 | Validation | ✅ | S7: blank and duplicate entries, owner dropped; every id kept, linked creation bounded at 500 per call (S17) |
| 6 | Resilience | ❌ | No new external system |
| 7 | Distributed Locks | ❌ | The deterministic stream id makes a concurrent replay safe; no shared state |
| 8 | Transactions | ✅ | The owner and linked streams are separate saves: "stored together" is not available (no multi-stream save); consistency is owner-first ordering plus idempotency (Q1 rows) |
| 9 | Idempotency | ✅ | The deterministic linked stream id (M5) and an event with only the new ids; the issue's "N/A" is corrected |
| 10 | Multi-Tenancy | ✅ | The subject: S1, S3, S7, S21; the record model decided in Q1; linked records written and published outside A's context (S18, S19) |
| 11 | Module Isolation | ❌ | The module is the request's (S13, #5324 D2) |
| 12 | Audit Trail | ✅ | The event stream records the affected tenants (ids on `BreachDetected`, count on the read model) and, per linked record, when it was created (`LinkedAtUtc`) and when B was informed (`BreachAffectedTenantInformed`, S22) |

## Prerequisites & Dependencies

| Prerequisite | State | Effect |
|---|---|---|
| #5413 (merged through #5479), #5414 (PR #5508), strict matching of #5358 PR 2 (no sub-issue yet) | #5414 and #5358 PR 2 open | PR-1 starts after them; same files |
| #2383 (reliable delivery of Marten domain events through the outbox, required by ADR-050) | Open | Delivery of a linked `BreachDetected` in tenant B's context (S19); PR-6b waits for it, and PR-3b too under Q4 option A. Same files (`BreachNotificationEvents.cs`, `BreachNotificationMartenExtensions.cs`), and it deletes `CommittedEventCollector`. Under Marten conjoined tenancy (S18) its processor loads the event with its own session, and Marten native tenancy is left to #1257 by that plan: #2383 is asked for a delivery test of an event written by a `LightweightSession(tenantB)`. #2383 is also asked to check the header flags store-wide in its requirement rows (the built store's `Events.MetadataConfig.HeadersEnabled` and Encina's `HeadersEnabled` and `CaptureTenantId`) and to add "headers are visible in `BeforeSaveChangesAsync`" to its Phase 1 proof test; these are in addition to PR-3a's startup validator, not instead of it; and to refuse, before dispatch, a delivery whose `TenantId` header is missing or does not match the stream's tenant, so B's handlers never run in a wrong context. PR-6b needs from #2383 a per-message delivery observer called after `IEncina.Publish` for every delivered message whatever the handlers returned (a failing unrelated handler must not stop B being told), before the message is marked processed, receiving the restored request context, returning `Either`, whose `Left` or exception fails the message (S22), and a dead-letter replay through its processor (today `DeadLetterManager` replays through `IEncina.Publish` under the replaying caller's ambient context, the operator's tenant or none, and would deserialize the reference content of an outbox document as the notification, `DeadLetterManager.cs` lines 355-364 and 414-416). Its listener has no backfill, so a linked record written before #2383 is deployed would never be delivered (Q4) |
| Per-tenant background publication identity (Q3), for the #5358 D16 follow-up | Open question | Not needed by S19; only by the D16 warnings and, if Q4 chooses C, the informing pass; it moves to the #5358 D16 follow-up issue when that is opened |
| #5426 operator service | Open plan | The operator-facing method that calls PR-7's `RecordTenantInformedAsync` (permission, reason, audit), after PR-7 |
| #5426 PR #5450 and its Q2 | Open plan | Both decided on 2026-12-22 (Q1 here, Q2 there); EventId slots are disjoint; S16 ties PR-4 here to the operator method of #5426 |
| #5426 PR-0 (core permission seam, decided 2026-12-22) and its PR-3 | Open | Only the operator-facing method of S16; PR-1 to PR-4 here do not need it, and the order is #5427 PR-4 before #5426 PR-3 |
| #5353, #5356, #2390, #4007 SC-5 | Open | No file overlap; #2390 stays the owner of the discarded `Left` |

### Risks

| Risk | Mitigation |
|---|---|
| A crash or a failed create between the owner save and a linked create leaves B without its record | Owner-first order; the `Left` is returned and logged by code; nothing replays it (#2390, a retried request gets a new owner id), so the repair is the reconciliation sub-issue of #5427 |
| #2390 loses the owner record before any linked record exists | Its own issue; Phase 3's integration test seeds the owner stream directly |
| A service that is not the default (a decorator or a custom one) cannot take the list (S4 fallback) | The breach is still recorded under the caller's tenant, never denied, and the pipeline logs a counts-only Warning by code that the affected tenants were not recorded; a test covers it; the ids are lost for good and PR-5 documents it (S4) |
| A linked record carries or publishes tenant A's context | S18 and S19; PR-3's integration test asserts the metadata of B's events and A's collector |
| The delivery of a linked `BreachDetected` is dead-lettered by the #2383 processor while B's 72-hour clock runs, because a handler or the notifier failed, the recorder's append failed or an exclusion of S22 returned `breach.tenant_not_informed`: no `InformedAtUtc` is written, although some handlers may have run and B may have been told | S22 leaves the proof empty. PR-5 documents an operator alert on dead-lettered `BreachDetected` messages (the dead-letter store of #2383 Phase 3, ADR-046); the package offers no cross-tenant query of records without `InformedAtUtc` (S3), so a count of them, without ids, is asked of #5489's health check (added once PR-6a has merged), which reads every tenant through the internal marker of #5358 D14. There is no replay that restores B's context yet: `DeadLetterManager` replays through `IEncina.Publish` under the replaying caller's ambient context (the operator's tenant or none) and would not rebuild `BreachDetected` from the outbox's reference content (`DeadLetterManager.cs` lines 355-364 and 414-416), so these dead letters must not be replayed with `DeadLetterManager` (PR-5 says so) and #2383 is asked for a replay through its processor. Until it exists, the remediation is to tell B outside the system and record that moment through the operator confirmation of PR-7 (S23) |
| More than 500 affected tenants, or a failed linked create, before #5489 is deployed | Every id stays on the owner's event (S17); the `Left`, the Error log and the counter of M4; Q2 decides whether a durable marker is added |

## Next Steps

1. Commit this plan, open its pull request and link it from #5427. The reconciliation issue is #5489, a **sub-issue of #5427**, so this plan covers it (AGENTS.md section 11; `check-feature-plans` accepts a child through its parent). PR-3b is a new sub-issue split from #5487 (S15). Before any of them is briefed, their bodies follow this update: #5485 (no cut, S17; no contract test, S14), #5486 (contract test, S14; guard tests of `RecordDetectedAsync`, 15 files; S21), #5487 (12 files, no service file; S18 to S20; the startup validator moves to PR-3a), PR-3a (a new sub-issue for the startup validator of S19), #2383 (a comment asking for: the store-wide header checks in its requirement rows, the `BeforeSaveChangesAsync` header proof in its Phase 1, a delivery test of an event written by a `LightweightSession(tenantB)` (until then delivery under conjoined tenancy is unproven), a pre-dispatch refusal of a missing or mismatched `TenantId`, the per-message delivery observer of S22 with its properties (runs for every delivered message whatever the handlers returned, before the message is marked processed, receives the restored request context, returns `Either`, a `Left` or exception fails the message), and a dead-letter replay that goes through its processor, restoring the tenant and calling the observer), PR-6a, PR-6b and PR-7 (new sub-issues for the proof of delivery of S22 and S23: PR-6a blocked by PR-1, PR-6b by #2383, PR-3a, PR-3 and PR-6a, PR-7 by PR-2, PR-3 and PR-6b), PR-3b (blocked by Q4, and under option A by #2383 and PR-6b), #5488 (S16 `Left`; the bound), #5489 (blocked by PR-3b, not PR-3, because the writer is called only from PR-3b; re-projection of S20, the database-per-tenant follow-up of S18; its health check also counts linked records with no `InformedAtUtc`, counts only, once PR-6a has merged, Risks; no publication pass: linked records are delivered by the #2383 outbox, S19; the informing pass only if Q4 chooses C; it also re-projects a linked stream whose read model lacks `InformedAtUtc` while the stream has `BreachAffectedTenantInformed`).
2. Brief PR-1 after #5413, #5414 and #5358 PR 2 merge; PR-2 after PR-1; PR-3a after PR-1 and #5508; PR-3 after PR-2 and PR-3a; PR-6a after PR-1; PR-6b after #2383, PR-3a, PR-3 and PR-6a; PR-7 after PR-2, PR-3 and PR-6b; PR-3b after PR-3 and the answer to Q4 (under option A also after #2383 and PR-6b, so no linked record is delivered without its proof); PR-4 and #5489 after PR-3b; PR-5 after PR-4, PR-6b and PR-7; the operator method of #5426 (its PR-3, S16) after PR-4.

## Maintainer Decisions

### Q1. The record model of the affected tenant (2026-12-22)

Decided by the maintainer in https://github.com/dlrivada/Encina/issues/5427#issuecomment-7950504863: **Option B, a linked record for each affected tenant, and one finding can name a list of tenants.**

- The owner's record stays as it is; each affected tenant also gets its own record, linked to the owner's, with its own deadline, authority notification and closure; the recording service creates them right after it saves the owner's record.
- The deadline of a linked record counts from the original detection time; the moment the tenant was informed is stored as evidence.
- An affected tenant does not learn which tenant caused the breach; the owner sees how many tenants are affected, not which ones.
- When a linked record cannot be created, the failure is returned and logged by code; a separate issue adds the reconciliation that completes the missing records.

Related decision, same day, https://github.com/dlrivada/Encina/issues/5426#issuecomment-7950563814 (#5426 Q2 = A): a breach that affects several tenants is not assigned to one of them; each gets its linked record, and this plan says how the operator names those tenants after detection (S16).

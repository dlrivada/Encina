# Implementation Plan: scheduled message webhook notifications

> **Issue**: [#160](https://github.com/dlrivada/Encina/issues/160) | **Type**: Feature | **Complexity**: High (17 pull requests in 5 phases, all 10 database providers, one outbound integration)
> **Family**: scheduling and outbound webhooks. Part of EPIC [#3405](https://github.com/dlrivada/Encina/issues/3405). The sender, its security rules and its delivery mechanism are OWNED by the #202 plan (`docs/plans/webhook-support-implementation-plan-202.md`, 24 PRs including 7b and 11b, on `origin/docs/plan-202-v2`; its PR numbers below are those of its head `af2c19d1c`; requirements of SPIKE [#3389](https://github.com/dlrivada/Encina/issues/3389): [outbound webhook requirements](../architecture/outbound-webhook-requirements.md) and [ADR-065](../architecture/adr/065-outbound-webhook-security.md), on `main` since #5151). #160 only decides WHEN a scheduled message asks for a delivery and WHAT it stores for it. The tenant column of the same row is #739; the fields of #147, #151, #155 and #1222 touch the same classes.

---

## Summary

Lets a scheduled message ask for a webhook when it succeeds, fails or is dead-lettered. Checked against the tree:

- Nothing exists: `IScheduledMessage` has 13 implementers and no webhook member; `SchedulingOptions` has `ProcessingInterval`, `BatchSize`, `MaxRetries`, `BaseRetryDelay`, `EnableProcessor` and `EnableRecurringMessages`; there is no sender in `src/`.
- The outcome points are in `SchedulerOrchestrator`: success in `CompleteDispatchedMessageAsync` (one-time: `MarkAsProcessedAsync`; recurring: reschedule), failure and dead letter in `MarkAsFailedAsync`. The stored `ErrorMessage` is already an error code, an exception type or a fixed text, never `EncinaError.Message` (`SchedulerOrchestrator.cs:530-531`). `SchedulerOrchestrator.ProcessDueMessagesAsync` commits the batch itself (`SaveChangesAsync` at lines 325 and 370) and returns only a count; `ScheduledMessageProcessor` never commits. The outcome members take only the id (`MarkAsProcessedAsync(id)`, `MarkAsFailedAsync(id, errorMessage, nextRetryAtUtc)`, `RescheduleRecurringMessageAsync(id, next)`), so a store cannot know the event kind or an error code today. Dapper and ADO stores write immediately, the EF store at `SaveChangesAsync`.
- The stores read rows two ways: `SELECT *` (ADO and Dapper on SQL Server and MySQL) and an explicit column list (ADO and Dapper on PostgreSQL), plus an EF configuration and a MongoDB class map. `FakeScheduledMessageStore` copies fields by name in `AddAsync` and `Clone`.
- `ROADMAP.md:597-598` lists #159 as "Webhook Notifications" and #160 as "Multi-Region Scheduling"; the real titles are "Scheduled Message Analytics & Metrics API" and "Scheduled Message Webhook Notifications". The documentation PR corrects both lines.

- **Affected packages**: `Encina.Messaging`, the 8 provider packages (3 ADO, 3 Dapper, EF Core, MongoDB), `Encina.Webhooks` (#202), `Encina.Testing.Fakes`, `Encina.Testing.Bogus`, `Encina.Testing.FsCheck`, `Encina.OpenTelemetry`, `src/Encina/Diagnostics/EventIdRanges.cs`.
- **No Dilemma is decided here.** Choices 4 to 9 are open; each says what every option leads to for #160, and choices 1 to 3 and 10 (Settled) hold under every option. Every ADR-065 Dilemma that touches #160 (D1, D2, D4, D5, D8, D9, D11, D12, D17, D18) stays open; those that do not (D3, D6, D7, D10, D13 to D16) are proven only through the sender and change nothing here.
- **Gate**: no phase is briefed before the maintainer decides choices 4, 5, 6 and 9 (each adds or removes a column or a store member) and ADR-065 is Accepted with D1 to D18 recorded; #739 and the #202 attempt sender (its PR 6), tenant and audit (its PR 7b) and facade (PR 8 or 11) are merged first.
- **Provider category**: Database (10) applies: the row gains columns (`AGENTS.md` section 5).

## Design Choices

<details>
<summary><strong>1. Who opens the HTTP connection</strong></summary>
**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (gates fail closed; no second unchecked outbound path) and ADR-065 (fixed connect-time check, OWH-R05; the #3389 criteria for #160 say the same).

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) Every delivery goes through the #202 sender** | One address policy, signing and limit set; no second SSRF surface | #160 waits for the #202 attempt sender |
| **B) The scheduler uses its own `HttpClient`** | No dependency on #202 | A second sender that must repeat OWH-R01 to R34; a default client follows redirects and resolves DNS unchecked |

### Chosen Option: **A**
### Rationale
- B cannot satisfy the connect-time check (OWH-R05) without becoming a second #202. Which package hosts the integration code is choice 7, not this one.
</details>
<details>
<summary><strong>2. A failing webhook never decides the outcome</strong></summary>
**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (background errors are never swallowed, a `Left` fails that operation; a failed delivery is never reported as success, OWH-R18 as ADR-065 fixes it); ADR-065 proposes the same independence as OWH-R21.

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) The outcome (processed, retry, dead letter) is written first and is never touched by the delivery; a refused or failed trigger fails only the trigger, visibly** | A third party cannot make a business message run again or fail | The trigger has its own state to keep |
| **B) The webhook result feeds the message state (retry or dead-letter on a webhook failure)** | One state machine | A receiver outage re-runs a business command: forbidden by OWH-R21 |

### Chosen Option: **A**
### Rationale
- Holds under every option of choices 4 to 9: no delivery path writes `ProcessedAtUtc`, `RetryCount`, `NextRetryAtUtc` or the dead letter, and a pending trigger never makes `GetDueMessagesAsync` return the message again.
</details>
<details>
<summary><strong>3. What #160 itself defines</strong></summary>
**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (every messaging pattern is opt-in and disabled by default), issue #160 and #155 (no skipped outcome exists until #155 creates it). Timeout, retry and limits are NOT decided here: they are choice 9.

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) `WebhookTrigger` flags `None`, `OnSuccess`, `OnFailure`, `OnDeadLetter` and `All` of those three; `SchedulingOptions.EnableWebhooks` (default false) is the only new switch** | No promise of an outcome that never fires; opt-in | `OnSkip` returns with #155 |
| **B) The issue's `OnSkip` now, and `EnableWebhooks` on by default** | Matches the issue text | A trigger that can never fire; a pattern that is on without being asked for |

### Chosen Option: **A**
### Rationale
- #155 adds `OnSkip` to the flags when it creates the outcome (an additive change). `WebhookTriggers` is stored as an integer column.
</details>
<details>
<summary><strong>4. Where the destination lives and how it is validated (D1, D2, D11, D12)</strong></summary>
**Class:** Dilemma (every row open; recommendations are ADR-065's, pending the maintainer)

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **D2 (a) raw `Uri? WebhookUrl` and `string? WebhookHeaders` per message (the issue)** | No registry; ad hoc callbacks. Leads to: both columns hold ciphertext only (OWH-R27, T26), the encryption piece (candidate: `IMessageEncryptionProvider`) is named as needed by the #202 plan but no file lists it, so a gap to close there, as an issue opened only if D2 (a) is chosen; the provider PRs gain its call; `IScheduledMessage` gains `WebhookUrl`, `WebhookHeaders`; D13 needs a key per URL | Encryption at rest on 10 providers; no endpoint identity |
| **D2 (b) a registered endpoint per tenant; the message stores `WebhookEndpointId`** | One place to validate, rotate and disable. Leads to: no URL or header on the scheduled row, headers live in the endpoint; needs the #202 endpoint store (its added phase E) merged before PR 13 (the scheduling-time check needs it); `WebhookHeaders` is dropped | A new store and a prerequisite |
| **D11 (a) validate at send only; (b) also at scheduling** | (b) the caller gets a `Left` at once and nothing forbidden is stored. Leads to: (b) the orchestrator calls the #202 destination validator before `AddAsync`, scheduling returns `Left` with the sender's error, and T01 to T07 run at scheduling too | (a) a forbidden value is stored and fails later; (b) two places to keep in step |

### Chosen Option: **D2 (b), D11 (b); D1 and D12 as ADR-065 recommends** (all recommended, pending the maintainer)
### Rationale
- D2 (a) wins when each message has its own callback (then OWH-R27 needs the protector). Phase 1 ships the columns of the chosen option only; `WebhookTriggers` is in both. D1 (egress mode) and D12 (exceptions) lead to nothing in #160: the row never carries an exception flag, only the operator's configuration relaxes a rule.
</details>
<details>
<summary><strong>5. How the trigger is recorded with the outcome (OWH-R21)</strong></summary>
**Class:** Dilemma (recommended, pending the maintainer)

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) Ask the sender to enqueue right after the outcome write** | No new column | A crash between the outcome and the enqueue loses the trigger; not atomic (OWH-R21) |
| **B) The outcome write also stores a pending trigger on the same row (`WebhookPendingEvent`, `WebhookPendingAtUtc`, `WebhookPendingErrorCode`, occurrence, attempts, next attempt, data subject: 7 columns); each processor cycle hands pending triggers to the sender after the orchestrator's own commit and clears them** | Atomic on all 10 providers by construction (one row update); survives a restart | 7 columns, the three outcome members gain a trigger record (event kind, code, time; null means no webhook) and 3 new members on the 10 providers; a recurring message that fires again while a trigger is still pending keeps the older one, and the drop is not observable by the store contract |
| **C) Enqueue in the outcome's own transaction (the #202 outbox under D5 (a))** | No column | Atomic only where the scheduled store and the outbox share one connection or `DbContext`, true for EF and unproven for ADO and Dapper |
| **D) A dedicated pending-trigger table with one row per event** | No dropped event; history | A new store on the 10 providers; the largest option |

### Chosen Option: **B** (recommended, pending the maintainer)
### Rationale
- A wins when losing a notification on a crash is acceptable; C when only EF is used; D when no event may be dropped. B is the smallest option that records the outcome and its trigger atomically on every provider; the single slot can still lose a later trigger (for example a dead letter behind a pending failure), so OWH-R21 holds for the outcome only and every loss is returned, logged (14751) and counted. The #202 facade returns a delivery id and accepts none, so the stable id needs an optional idempotency key added to its PR 8 or 11 (a dependency); the occurrence is stored because rescheduling overwrites `ScheduledAtUtc`. The delivery id is derived from the message id, the event and the occurrence, so a duplicate enqueue repeats the same id (OWH-R22).
</details>
<details>
<summary><strong>6. What the payload carries (D8, OWH-R26)</strong></summary>
**Class:** Dilemma (recommended, pending the maintainer)

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **D8 (a) error code only** | Leaks nothing. Leads to: `ErrorCode` from the stored `ErrorMessage` only when it is a code (today it can also be an exception type or a fixed text, so the code is its own column `WebhookPendingErrorCode`, written with the outcome) | Receivers map codes |
| **D8 (b) code and exception type; (c) code and application text** | (b) diagnosis; (c) readable alerts. Leads to: (b) `ErrorType` from the stored type name; (c) a new application hook and personal-data risk | (b) internal names; (c) personal data |
| **Request name: (a) `Type.Name` without assembly; (b) no request name, `MessageId` only** | (a) readable. `RequestType` is stored assembly-qualified, which OWH-R26 forbids in a payload | (b) the receiver correlates by id |
| **`ProcessingDuration` (the issue): (a) dropped; (b) measured around the callback and stored with the pending trigger** | (a) no column. Leads to: (b) a column `WebhookPendingDurationMs` and a clock read around the callback | (a) less data |

### Chosen Option: **D8 (a), request name (a), duration (a)** (recommended, pending the maintainer)
### Rationale
- The issue's `ErrorMessage` field is never filled with the stored text under (a). The record is `ScheduledMessageWebhookPayload`: `MessageId`, `Event`, `EventAtUtc`, `ScheduledAtUtc`, `RetryCount`, `RequestName`, `ErrorCode`; the sender adds the tenant.
</details>
<details>
<summary><strong>7. Where the integration code lives (#3405)</strong></summary>
**Class:** Dilemma (recommended, pending the maintainer)

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) `Encina.Messaging` references the sender package** | One package | Every messaging user pulls HTTP code: breaks pay-for-what-you-use |
| **B) `Encina.Messaging` holds only `IScheduledMessageWebhookDispatcher`; `Encina.Webhooks` implements it and `AddEncinaSchedulingWebhooks()` registers it** | Opt-in; messaging stays HTTP-free | `Encina.Webhooks` references `Encina.Messaging` (it does under #202 D5 (a) already) |
| **C) A third package for the bridge** | No cross reference | One more package to ship |

### Chosen Option: **B** (recommended, pending the maintainer)
### Rationale
- Paths below are written for B; under A or C the PR 14 files move and the content stays. With no dispatcher registered a trigger stays pending and `EnableWebhooks` fails startup validation (ADR-050).
</details>
<details>
<summary><strong>8. How a caller asks for a webhook</strong></summary>
**Class:** Dilemma (recommended, pending the maintainer)

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) Webhook members on the schedule and recurring options records of #1222** | One options pattern; no overload explosion | Needs #1222 P2 merged |
| **B) `ScheduleWithWebhookAsync` extension methods as in the issue** | Matches the issue sample | One more overload family beside #1222 |

### Chosen Option: **A** (recommended, pending the maintainer)
### Rationale
- B wins if #1222 is delayed past this plan. Under every option the orchestrator validates (D11) and sets `TenantId` as #739 does, and the webhook fields are copied by name into the fake store.
</details>
<details>
<summary><strong>9. Mechanism, limits, signing and tenancy inherited from #202 (D4, D5, D9, D17, D18)</strong></summary>
**Class:** Dilemma (every row open; recommendations are ADR-065's, pending the maintainer)

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **D5 (a) outbox notification (its webhook lane and store filter are phase 5b of #202, Dilemma 8 there for OWH-R29); (b) dedicated delivery store** | Decided in #202. Leads to for #160: no column changes; PR 15 runs the end-to-end scenario against the sender the maintainer chose | Cross-checked at PR 15 |
| **D17 (a) enqueue; (b) one attempt; (c) both** | (a) retry and dead letter apply. Leads to: under (a) or (c) the issue's `WebhookTimeout`, `RetryWebhookOnFailure` and `MaxWebhookRetries` are not created (the sender owns them, D4); under (b) alone the sender has no retry, so the attempts cap and next-attempt time of choice 5 become #160's own retry rule, option and loop | (b) a retry loop and options here |
| **D4 limits; D9 signing (opt-out per destination)** | Leads to: nothing stored on the scheduled row under D17 (a) or (c); a D9 opt-out is a property of the destination (D2) | |
| **D18 single-tenant mode** | Leads to: a message with no `TenantId` outside single-tenant mode is denied by the sender, the trigger is discarded with 14751 (a terminal `Forbidden`, never retried) | |

### Chosen Option: **D5 (b), D17 (a), D18 (a), D4 (a), D9 (b)** (recommended by ADR-065, pending the maintainer)
### Rationale
- #160 never reads or sets limit or signing values; the dispatcher passes the tenant and delivery id and the processor maps the sender's `Left`: `Forbidden` and `InvalidRequest` are discarded and logged, any other `Left` leaves the trigger pending (an enqueue is a local write, so a retry is cheap).
</details>
<details>
<summary><strong>10. Fixed rules that hold under every option</strong></summary>
**Class:** Settled
**Settled by:** `AGENTS.md` sections 3, 5 and 9 (provider coherence, tenant scoping, secret-bearing types, `TimeProvider`, `EncinaError.Message` never stored or sent), SPEC-002 REQ-061, #739; ADR-065 fixes OWH-R23 and R24 and proposes R26 and R27, which `AGENTS.md` section 3 already imposes for `EncinaError.Message`.

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) All 10 providers or none; the row carries the tenant of #739 and the sender gets it explicitly, never from ambient context; no URL, header or credential in plaintext; secret-bearing types `[JsonIgnore]` and `ToString()`; time from `TimeProvider`; nothing written to a log but codes** | Holds whichever Dilemma is answered | More files per provider |
| **B) Providers one at a time in separate releases** | Smaller steps | Switching provider would change behavior (`AGENTS.md` section 5) |

### Chosen Option: **A**
### Rationale
- A row of an unsupported provider would silently ignore the webhook. Denial maps to the existing `ErrorCategory` values only (ADR-062).
</details>

## Implementation Phases

Each phase is one or more pull requests of at most 15 files and 1,500 lines. Order rule (as #739): implementers first, interfaces last, so every pull request compiles; the three changed outcome members are added as overloads with the trigger record first (PRs 1 to 8) and the old signatures are removed everywhere in PR 16. Prerequisites: #739 (tenant column), the #202 attempt sender (its PR 6), tenant and audit (PR 7b) and facade merged, plus its endpoint store (D2 (b)), webhook lane (phase 5b, D5 (a)) or retry and dead letter PR 11b (D5 (b)) as the maintainer's answers require; choices 4, 5, 6 and 9 answered.

New types: `ScheduledMessageWebhookPersonalDataLocator`, `ScheduledMessageWebhookErasureStrategy`, `WebhookTrigger`, `ScheduledWebhookTriggerRecord`, `ScheduledMessageWebhookPayload`, `IScheduledMessageWebhookDispatcher`, `SchedulingWebhookLog`, `ScheduledMessageWebhookDispatcher`, `ScheduledMessageWebhookPayloadMapper`.

New files: `src/Encina.Webhooks/Scheduling/ScheduledMessageWebhookPersonalDataLocator.cs`, `src/Encina.Webhooks/Scheduling/ScheduledMessageWebhookErasureStrategy.cs`, `tests/Encina.UnitTests/Webhooks/ScheduledMessageWebhookErasureTests.cs`, `src/Encina.Messaging/Scheduling/WebhookTrigger.cs`, `src/Encina.Messaging/Scheduling/ScheduledWebhookTriggerRecord.cs`, `tests/Encina.UnitTests/Testing/Fakes/FakeScheduledMessageStoreTests.cs`, `tests/Encina.PropertyTests/Messaging/Scheduling/ScheduledMessageWebhookPropertyTests.cs`, `src/Encina.Messaging/Scheduling/ScheduledMessageWebhookPayload.cs`, `src/Encina.Messaging/Scheduling/IScheduledMessageWebhookDispatcher.cs`, `src/Encina.Messaging/Diagnostics/SchedulingWebhookLog.cs`, `src/Encina.Webhooks/Scheduling/ScheduledMessageWebhookDispatcher.cs`, `src/Encina.Webhooks/Scheduling/ScheduledMessageWebhookPayloadMapper.cs`, `src/Encina.Webhooks/Scheduling/SchedulingWebhooksServiceCollectionExtensions.cs`, `tests/Encina.IntegrationTests/Messaging/Scheduling/ScheduledMessageWebhookScenarioBase.cs`, `tests/Encina.IntegrationTests/Messaging/Scheduling/ScheduledMessageWebhookAdoSqlServerTests.cs`, `tests/Encina.IntegrationTests/Messaging/Scheduling/ScheduledMessageWebhookAdoPostgreSqlTests.cs`, `tests/Encina.IntegrationTests/Messaging/Scheduling/ScheduledMessageWebhookAdoMySqlTests.cs`, `tests/Encina.IntegrationTests/Messaging/Scheduling/ScheduledMessageWebhookDapperSqlServerTests.cs`, `tests/Encina.IntegrationTests/Messaging/Scheduling/ScheduledMessageWebhookDapperPostgreSqlTests.cs`, `tests/Encina.IntegrationTests/Messaging/Scheduling/ScheduledMessageWebhookDapperMySqlTests.cs`, `tests/Encina.IntegrationTests/Messaging/Scheduling/ScheduledMessageWebhookEfSqlServerTests.cs`, `tests/Encina.IntegrationTests/Messaging/Scheduling/ScheduledMessageWebhookEfPostgreSqlTests.cs`, `tests/Encina.IntegrationTests/Messaging/Scheduling/ScheduledMessageWebhookEfMySqlTests.cs`, `tests/Encina.IntegrationTests/Messaging/Scheduling/ScheduledMessageWebhookMongoDbTests.cs`, `tests/Encina.LoadTests/Messaging/Scheduling/ScheduledMessageWebhook.md`, `tests/Encina.BenchmarkTests/Messaging/Scheduling/ScheduledMessageWebhook.md`, `docs/features/scheduled-message-webhooks.md`.

### Pull request split
Shown for the recommended route (choice 4 D2 (b) and D11 (b), choice 5 B, choices 7 and 8 A). Under D2 (a) the provider PRs carry `WebhookUrl` and `WebhookHeaders` (ciphertext, through the encryption call) instead of `WebhookEndpointId`; under choice 5 A or C the pending columns, the trigger record and the two store members drop out; D17 (b) adds `WebhookPendingAttempts`; choice 6 (b) options add columns (fewer or more lines, same files). The test database schemas (`tests/Encina.TestInfrastructure/Schemas/*Schema.cs`) are listed in the ADO PR of each database, the Dapper PRs reuse them. The two scripts per SQL package are `000_CreateAllTables.sql` and `004_CreateScheduledMessagesTable.sql`; the factory is listed because it is where a state class is built, and changes only if it copies fields.

| PR | Files | Lines |
|----|-------|-------|
| 1 ADO SqlServer | `src/Encina.ADO.SqlServer/Scheduling/ScheduledMessage.cs`, `src/Encina.ADO.SqlServer/Scheduling/ScheduledMessageFactory.cs`, `src/Encina.ADO.SqlServer/Scheduling/ScheduledMessageStoreADO.cs`, `src/Encina.ADO.SqlServer/Scripts/000_CreateAllTables.sql`, `src/Encina.ADO.SqlServer/Scripts/004_CreateScheduledMessagesTable.sql`, `src/Encina.ADO.SqlServer/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.ADO.SqlServer.json`, `tests/Encina.TestInfrastructure/Schemas/SqlServerSchema.cs`, `tests/Encina.GuardTests/ADO/SqlServer/ScheduledMessageStoreADOGuardTests.cs`, `tests/Encina.IntegrationTests/ADO/SqlServer/Scheduling/ScheduledMessageStoreADOTests.cs` | 700 |
| 2 ADO PostgreSQL | `src/Encina.ADO.PostgreSQL/Scheduling/ScheduledMessage.cs`, `src/Encina.ADO.PostgreSQL/Scheduling/ScheduledMessageFactory.cs`, `src/Encina.ADO.PostgreSQL/Scheduling/ScheduledMessageStoreADO.cs`, `src/Encina.ADO.PostgreSQL/Scripts/000_CreateAllTables.sql`, `src/Encina.ADO.PostgreSQL/Scripts/004_CreateScheduledMessagesTable.sql`, `src/Encina.ADO.PostgreSQL/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.ADO.PostgreSQL.json`, `tests/Encina.TestInfrastructure/Schemas/PostgreSqlSchema.cs`, `tests/Encina.GuardTests/ADO/PostgreSQL/ScheduledMessageStoreADOGuardTests.cs`, `tests/Encina.IntegrationTests/ADO/PostgreSQL/Scheduling/ScheduledMessageStoreADOTests.cs` | 700 |
| 3 ADO MySQL | `src/Encina.ADO.MySQL/Scheduling/ScheduledMessage.cs`, `src/Encina.ADO.MySQL/Scheduling/ScheduledMessageFactory.cs`, `src/Encina.ADO.MySQL/Scheduling/ScheduledMessageStoreADO.cs`, `src/Encina.ADO.MySQL/Scripts/000_CreateAllTables.sql`, `src/Encina.ADO.MySQL/Scripts/004_CreateScheduledMessagesTable.sql`, `src/Encina.ADO.MySQL/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.ADO.MySQL.json`, `tests/Encina.TestInfrastructure/Schemas/MySqlSchema.cs`, `tests/Encina.GuardTests/ADO/MySQL/ScheduledMessageStoreADOGuardTests.cs`, `tests/Encina.IntegrationTests/ADO/MySQL/Scheduling/ScheduledMessageStoreADOTests.cs` | 700 |
| 4 Dapper SqlServer | `src/Encina.Dapper.SqlServer/Scheduling/ScheduledMessage.cs`, `src/Encina.Dapper.SqlServer/Scheduling/ScheduledMessageFactory.cs`, `src/Encina.Dapper.SqlServer/Scheduling/ScheduledMessageStoreDapper.cs`, `src/Encina.Dapper.SqlServer/Scripts/000_CreateAllTables.sql`, `src/Encina.Dapper.SqlServer/Scripts/004_CreateScheduledMessagesTable.sql`, `src/Encina.Dapper.SqlServer/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Dapper.SqlServer.json`, `tests/Encina.GuardTests/Dapper/SqlServer/ScheduledMessageStoreDapperGuardTests.cs`, `tests/Encina.IntegrationTests/Dapper/SqlServer/Scheduling/ScheduledMessageStoreDapperTests.cs` | 700 |
| 5 Dapper PostgreSQL | `src/Encina.Dapper.PostgreSQL/Scheduling/ScheduledMessage.cs`, `src/Encina.Dapper.PostgreSQL/Scheduling/ScheduledMessageFactory.cs`, `src/Encina.Dapper.PostgreSQL/Scheduling/ScheduledMessageStoreDapper.cs`, `src/Encina.Dapper.PostgreSQL/Scripts/000_CreateAllTables.sql`, `src/Encina.Dapper.PostgreSQL/Scripts/004_CreateScheduledMessagesTable.sql`, `src/Encina.Dapper.PostgreSQL/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Dapper.PostgreSQL.json`, `tests/Encina.GuardTests/Dapper/PostgreSQL/ScheduledMessageStoreDapperGuardsTests.cs`, `tests/Encina.IntegrationTests/Dapper/PostgreSQL/Scheduling/ScheduledMessageStoreDapperTests.cs` | 700 |
| 6 Dapper MySQL | `src/Encina.Dapper.MySQL/Scheduling/ScheduledMessage.cs`, `src/Encina.Dapper.MySQL/Scheduling/ScheduledMessageFactory.cs`, `src/Encina.Dapper.MySQL/Scheduling/ScheduledMessageStoreDapper.cs`, `src/Encina.Dapper.MySQL/Scripts/000_CreateAllTables.sql`, `src/Encina.Dapper.MySQL/Scripts/004_CreateScheduledMessagesTable.sql`, `src/Encina.Dapper.MySQL/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Dapper.MySQL.json`, `tests/Encina.GuardTests/Dapper/MySQL/ScheduledMessageStoreDapperGuardsTests.cs`, `tests/Encina.IntegrationTests/Dapper/MySQL/Scheduling/ScheduledMessageStoreDapperTests.cs` | 700 |
| 7 EF Core | `src/Encina.EntityFrameworkCore/Scheduling/ScheduledMessage.cs`, `src/Encina.EntityFrameworkCore/Scheduling/ScheduledMessageConfiguration.cs`, `src/Encina.EntityFrameworkCore/Scheduling/ScheduledMessageFactory.cs`, `src/Encina.EntityFrameworkCore/Scheduling/ScheduledMessageStoreEF.cs`, `src/Encina.EntityFrameworkCore/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.EntityFrameworkCore.json`, `tests/Encina.GuardTests/EntityFrameworkCore/Stores/ScheduledMessageStoreEFGuardTests.cs`, `tests/Encina.IntegrationTests/Infrastructure/EntityFrameworkCore/SqlServer/Scheduling/ScheduledMessageStoreEFSqlServerTests.cs`, `tests/Encina.IntegrationTests/Infrastructure/EntityFrameworkCore/PostgreSQL/Scheduling/ScheduledMessageStoreEFPostgreSqlTests.cs`, `tests/Encina.IntegrationTests/Infrastructure/EntityFrameworkCore/MySQL/Scheduling/ScheduledMessageStoreEFMySqlTests.cs` | 800 |
| 8 MongoDB | `src/Encina.MongoDB/Scheduling/ScheduledMessage.cs`, `src/Encina.MongoDB/Scheduling/ScheduledMessageFactory.cs`, `src/Encina.MongoDB/Scheduling/ScheduledMessageStoreMongoDB.cs`, `src/Encina.MongoDB/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.MongoDB.json`, `tests/Encina.GuardTests/MongoDB/StoreGuardTests.cs`, `tests/Encina.UnitTests/MongoDB/Transactions/MessagingStoresSessionTests.cs`, `tests/Encina.IntegrationTests/Infrastructure/MongoDB/Stores/ScheduledMessageStoreMongoDBIntegrationTests.cs` | 600 |
| 9 test doubles | `src/Encina.Testing.Fakes/Models/FakeScheduledMessage.cs`, `src/Encina.Testing.Fakes/Stores/FakeScheduledMessageStore.cs`, `src/Encina.Testing.Fakes/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Testing.Fakes.json`, `tests/Encina.UnitTests/Testing/Fakes/FakeScheduledMessageStoreTests.cs`, `src/Encina.Testing.Bogus/ScheduledMessageFaker.cs`, `tests/Encina.UnitTests/Testing/Bogus/ScheduledMessageFakerTests.cs`, `src/Encina.Testing.Bogus/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Testing.Bogus.json`, `src/Encina.Testing.FsCheck/ArbitraryMessages.cs`, `.github/coverage-manifest/Encina.Testing.FsCheck.json` | 600 |
| 10 benchmarks and telemetry | `tests/Encina.BenchmarkTests/Encina.ADO.Benchmarks/Infrastructure/BenchmarkEntityFactory.cs`, `tests/Encina.BenchmarkTests/Encina.Dapper.Benchmarks/Infrastructure/BenchmarkEntityFactory.cs`, `tests/Encina.BenchmarkTests/Encina.ADO.Benchmarks/Infrastructure/AdoSchemaBuilder.cs`, `tests/Encina.BenchmarkTests/Encina.Dapper.Benchmarks/Infrastructure/DapperSchemaBuilder.cs`, `tests/Encina.UnitTests/Dapper/Messaging/DapperStoreEnlistmentTests.cs`, `src/Encina.OpenTelemetry/MessagingStores/InstrumentedScheduledMessageStore.cs`, `.github/coverage-manifest/Encina.OpenTelemetry.json`, `tests/Encina.UnitTests/OpenTelemetry/MessagingStores/InstrumentedScheduledMessageStoreTests.cs` | 500 |
| 11 core abstractions | `src/Encina.Messaging/Scheduling/IScheduledMessage.cs`, `src/Encina.Messaging/Scheduling/IScheduledMessageStore.cs`, `src/Encina.Messaging/Scheduling/WebhookTrigger.cs`, `src/Encina.Messaging/Scheduling/ScheduledWebhookTriggerRecord.cs`, `src/Encina.Messaging/Scheduling/ScheduledMessageWebhookPayload.cs`, `src/Encina.Messaging/Scheduling/IScheduledMessageWebhookDispatcher.cs`, `src/Encina.Messaging/Scheduling/SchedulingOptions.cs`, `src/Encina.Messaging/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Messaging.json`, `tests/Encina.UnitTests/Messaging/Scheduling/ScheduledMessageWebhookTypesTests.cs`, `tests/Encina.GuardTests/Messaging/Scheduling/SchedulingWebhookOptionsGuardTests.cs`, `tests/Encina.ContractTests/Messaging/Scheduling/ScheduledMessageWebhookStoreContractTests.cs` | 700 |
| 12 diagnostics | `src/Encina/Diagnostics/EventIdRanges.cs`, `src/Encina/PublicAPI.Unshipped.txt`, `docs/engineering/eventid-block-registry.md`, `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs`, `src/Encina.Messaging/Diagnostics/SchedulingWebhookLog.cs`, `tests/Encina.UnitTests/Messaging/Scheduling/SchedulingWebhookLeakTests.cs` | 300 |
| 13 orchestrator, processor, health | `src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs`, `src/Encina.Messaging/Scheduling/ScheduledMessageProcessor.cs`, `src/Encina.Messaging/Health/SchedulingHealthCheck.cs`, `tests/Encina.UnitTests/Messaging/Health/SchedulingHealthCheckTests.cs`, `src/Encina.Messaging/MessagingServiceCollectionExtensions.cs`, `src/Encina.Messaging/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Messaging.json`, `tests/Encina.UnitTests/Messaging/Scheduling/SchedulerOrchestratorWebhookTests.cs`, `tests/Encina.UnitTests/Messaging/Scheduling/ScheduledMessageProcessorWebhookTests.cs`, `tests/Encina.GuardTests/Messaging/Scheduling/SchedulerOrchestratorWebhookGuardTests.cs`, `tests/Encina.UnitTests/Messaging/Scheduling/SchedulingWebhooksStartupValidationTests.cs` | 1100 |
| 14 sender bridge | `src/Encina.Webhooks/Scheduling/ScheduledMessageWebhookDispatcher.cs`, `src/Encina.Webhooks/Scheduling/ScheduledMessageWebhookPayloadMapper.cs`, `src/Encina.Webhooks/Scheduling/SchedulingWebhooksServiceCollectionExtensions.cs`, `src/Encina.Webhooks/Scheduling/ScheduledMessageWebhookPersonalDataLocator.cs`, `src/Encina.Webhooks/Scheduling/ScheduledMessageWebhookErasureStrategy.cs`, `tests/Encina.UnitTests/Webhooks/ScheduledMessageWebhookErasureTests.cs`, `src/Encina.Webhooks/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Webhooks.json`, `tests/Encina.UnitTests/Webhooks/ScheduledMessageWebhookDispatcherTests.cs`, `tests/Encina.UnitTests/Webhooks/ScheduledMessageWebhookPayloadMapperTests.cs`, `tests/Encina.UnitTests/Webhooks/SchedulingWebhooksRegistrationTests.cs`, `tests/Encina.GuardTests/Webhooks/ScheduledMessageWebhookGuardTests.cs`, `tests/Encina.PropertyTests/Messaging/Scheduling/ScheduledMessageWebhookPropertyTests.cs`, `changelog.d/160-scheduled-message-webhooks.added.md` | 1000 |
| 15 scenarios | `tests/Encina.IntegrationTests/Messaging/Scheduling/ScheduledMessageWebhookScenarioBase.cs`, `tests/Encina.IntegrationTests/Messaging/Scheduling/ScheduledMessageWebhookAdoSqlServerTests.cs`, `tests/Encina.IntegrationTests/Messaging/Scheduling/ScheduledMessageWebhookAdoPostgreSqlTests.cs`, `tests/Encina.IntegrationTests/Messaging/Scheduling/ScheduledMessageWebhookAdoMySqlTests.cs`, `tests/Encina.IntegrationTests/Messaging/Scheduling/ScheduledMessageWebhookDapperSqlServerTests.cs`, `tests/Encina.IntegrationTests/Messaging/Scheduling/ScheduledMessageWebhookDapperPostgreSqlTests.cs`, `tests/Encina.IntegrationTests/Messaging/Scheduling/ScheduledMessageWebhookDapperMySqlTests.cs`, `tests/Encina.IntegrationTests/Messaging/Scheduling/ScheduledMessageWebhookEfSqlServerTests.cs`, `tests/Encina.IntegrationTests/Messaging/Scheduling/ScheduledMessageWebhookEfPostgreSqlTests.cs`, `tests/Encina.IntegrationTests/Messaging/Scheduling/ScheduledMessageWebhookEfMySqlTests.cs`, `tests/Encina.IntegrationTests/Messaging/Scheduling/ScheduledMessageWebhookMongoDbTests.cs`, `tests/Encina.LoadTests/Messaging/Scheduling/ScheduledMessageWebhook.md`, `tests/Encina.BenchmarkTests/Messaging/Scheduling/ScheduledMessageWebhook.md` | 1100 |
| 16 old signatures removed | `src/Encina.Messaging/Scheduling/IScheduledMessageStore.cs`, `src/Encina.ADO.SqlServer/Scheduling/ScheduledMessageStoreADO.cs`, `src/Encina.ADO.PostgreSQL/Scheduling/ScheduledMessageStoreADO.cs`, `src/Encina.ADO.MySQL/Scheduling/ScheduledMessageStoreADO.cs`, `src/Encina.Dapper.SqlServer/Scheduling/ScheduledMessageStoreDapper.cs`, `src/Encina.Dapper.PostgreSQL/Scheduling/ScheduledMessageStoreDapper.cs`, `src/Encina.Dapper.MySQL/Scheduling/ScheduledMessageStoreDapper.cs`, `src/Encina.EntityFrameworkCore/Scheduling/ScheduledMessageStoreEF.cs`, `src/Encina.MongoDB/Scheduling/ScheduledMessageStoreMongoDB.cs`, `src/Encina.Testing.Fakes/Stores/FakeScheduledMessageStore.cs`, `src/Encina.OpenTelemetry/MessagingStores/InstrumentedScheduledMessageStore.cs`, `src/Encina.Messaging/PublicAPI.Unshipped.txt` | 400 |
| 17 documentation | `docs/features/scheduled-message-webhooks.md`, `ROADMAP.md`, `docs/INVENTORY.md`, `src/Encina.Messaging/README.md` | 500 |

### Per-file coverage targets

Numeric and reachable; a 0 has its reason. Targets never go down: a file that already has a target keeps it.

| File | unit | guard | contract | property | integration | Justification |
|---|:-:|:-:|:-:|:-:|:-:|---|
| `src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs` | 90 | 30 | 0 | 0 | 0 | Existing targets kept (`Encina.Messaging.json`); recording and validation branches are mocked; the full path is PR 15 |
| `src/Encina.Messaging/Scheduling/ScheduledMessageProcessor.cs`, `src/Encina.Messaging/Health/SchedulingHealthCheck.cs` | 85 | 10 | 0 | 0 | 0 | No target today; precedent the orchestrator (90/30); the cycle catches and logs, constructor checks only |
| `src/Encina.Messaging/MessagingServiceCollectionExtensions.cs` | 95 | 60 | 0 | 0 | 70 | Existing targets kept (PR 13 touches the file) |
| `src/Encina/Diagnostics/EventIdRanges.cs` | 95 | 0 | 0 | 0 | 0 | Existing unit 95 kept; one new static field |
| `src/Encina.Messaging/Scheduling/IScheduledMessage.cs`, `src/Encina.Messaging/Scheduling/IScheduledMessageStore.cs` | 0 | 0 | 0 | 0 | 0 | Interfaces, no coverable lines (manifest default rule `^I[A-Z].*\.cs$`); the contract test of PR 11 covers their members through the fake |
| `src/Encina.Messaging/Scheduling/SchedulingOptions.cs`, `src/Encina.Messaging/Scheduling/ScheduledMessageWebhookPayload.cs`, `src/Encina.Messaging/Scheduling/ScheduledWebhookTriggerRecord.cs` | 100 | 0 | 0 | 0 | 0 | One bool and records with init properties, no argument checks; precedent `Outbox/OutboxOptions.cs` |
| `src/Encina.Messaging/Scheduling/WebhookTrigger.cs`, `src/Encina.Messaging/Scheduling/IScheduledMessageWebhookDispatcher.cs` | 0 | 0 | 0 | 0 | 0 | An enum and an interface: no coverable lines |
| `src/Encina.Messaging/Diagnostics/SchedulingWebhookLog.cs` | 0 | 0 | 0 | 0 | 0 | Source-generated logging, no parameters to guard; precedent `DeadLetter/DeadLetterLog.cs` (unit 0); leaks proven by `SchedulingWebhookLeakTests.cs` |
| `src/Encina.Webhooks/Scheduling/ScheduledMessageWebhookDispatcher.cs` | 95 | 40 | 0 | 0 | 70 | Fail-closed branches with a fake sender; integration through PR 15 on 10 providers; precedent `Outbox/OutboxOrchestrator.cs` (95/85/-/-/85) |
| `src/Encina.Webhooks/Scheduling/ScheduledMessageWebhookPayloadMapper.cs` | 100 | 40 | 0 | 80 | 0 | Pure mapping; delivery id determinism and no-text invariants in the property test; the T27 case in the unit test |
| `src/Encina.Webhooks/Scheduling/SchedulingWebhooksServiceCollectionExtensions.cs` | 90 | 30 | 0 | 0 | 0 | `ValidateOnBuild` DI test; precedent `MessagingServiceCollectionExtensions.cs` (95/60/-/-/70) |
| `Scheduling/ScheduledMessageStoreADO.cs` (3 packages) | 0 | 10 | 0 | 0 | 90 | Existing 90/10 kept; a SQL wrapper has no mockable seam, so unit stays 0 |
| `Scheduling/ScheduledMessageStoreDapper.cs` (3 packages) | 0 | 18 | 0 | 0 | 90 | Existing 90/18 kept (guard tests for the new members raise coverage, never the target down) |
| `src/Encina.EntityFrameworkCore/Scheduling/ScheduledMessageStoreEF.cs` | 0 | 10 | 0 | 0 | 90 | No target today; precedent the ADO stores (90/10) |
| `src/Encina.MongoDB/Scheduling/ScheduledMessageStoreMongoDB.cs` | 92 | 10 | 0 | 0 | 95 | Existing 92/10/95 kept; the new members get unit tests in its existing unit test file and the integration round trip |
| Provider `Scheduling/ScheduledMessage.cs`, `ScheduledMessageFactory.cs`, `ScheduledMessageConfiguration.cs` | 0 | 0 | 0 | 0 | 80 | State classes with properties only; exercised by the round-trip tests of PRs 1 to 8; a unit or guard test would cover no new line |
| `src/Encina.Testing.Fakes/Stores/FakeScheduledMessageStore.cs`, `src/Encina.Testing.Fakes/Models/FakeScheduledMessage.cs` | 95 | 0 | 0 | 0 | 0 | New `FakeScheduledMessageStoreTests.cs` in PR 9 (field copy by name in `AddAsync` and `Clone`, pending-trigger members); no checked parameters |
| `src/Encina.Testing.Bogus/ScheduledMessageFaker.cs` | 95 | 28 | 0 | 0 | 0 | Existing 95/28 kept; `ScheduledMessageFakerTests.cs` extended in PR 9 |
| `src/Encina.OpenTelemetry/MessagingStores/InstrumentedScheduledMessageStore.cs` | 76 | 71 | 0 | 0 | 0 | Existing 76/71 kept; new members covered by the extended unit test |
| `src/Encina.Testing.FsCheck/ArbitraryMessages.cs` | 0 | 0 | 0 | 0 | 0 | Generator code exercised only by property tests of other packages; no test of its own can reach a new line honestly |

### Requirement and test map
| Phase (PR) | Requirements | Tests |
|---|---|---|
| 1 (1 to 10) | OWH-R23, R27; #739 tenant | Round trip of every column per provider (test schemas included); ciphertext or id only on the row; tenant filter; fake store copies fields by name |
| 2 (11, 12) | OWH-R24, R26 | Payload has no assembly-qualified type and no error text (T27 case); options guard; EventId allocation test |
| 3 (13, 14) | OWH-R10, R18, R21 to R23, R26, R32, R33; D11 | `FailingSenderLeavesOutcomeUntouched` (R21: `ProcessedAtUtc`, `RetryCount` and dead letter unchanged, never due again); `RefusedDestinationReturnsLeftAndStoresNothing` (D11); `DuplicateEnqueueRepeatsDeliveryId` (R22, property); `MissingTenantDeniesTrigger` and `TenantComesFromRowNotAmbient` (R10, R23, T17, T34, through the dispatcher); `DeniedTriggerIsAudited` (R33, T36); `PayloadHasNoErrorTextOrTypeName` (R26); `ErasureClearsDestinationAndPending` with hold and both registration orders (R32, T35); `PendingTriggerDispatchedWhenNoDueMessage`; `CancelledTokenEndsCycleWithoutEscaping`; `EndpointChangedDisabledOrForbiddenBetweenOccurrences` (T09, T13, T18, recurring message); two-cycle no-resend test per provider; `OneTenantCannotStarveAnother` (R28, R29) |
| 4 (15, 16) | All of the above on 10 providers | Scenario per provider with a fake sender and `FakeTimeProvider`; old signatures gone |

### Phase 1: Provider columns and pending-trigger members
<details>
<summary>Tasks</summary>

Pull requests 1 to 10. Per provider: the columns of the chosen choices 4, 5, 6 and 9 (`WebhookTriggers` integer, `WebhookEndpointId` or the ciphertext columns, `WebhookPendingEvent`, `WebhookPendingAtUtc`, `WebhookPendingErrorCode`, `WebhookPendingOccurrenceAtUtc`, `WebhookPendingAttempts`, `WebhookPendingNextAttemptAtUtc`, `WebhookDataSubjectId` or its no-personal-data flag), every real `SELECT` column list (PostgreSQL ADO and Dapper name the columns; SQL Server and MySQL use `SELECT *`), `INSERT`, the table definition in both scripts and in the test schema, EF configuration and Mongo class map, and the members: overloads of `MarkAsProcessedAsync`, `MarkAsFailedAsync` and `RescheduleRecurringMessageAsync` that take the trigger record and write it in the same statement as the outcome, returning whether the trigger was stored; `GetPendingWebhookTriggersAsync(int perTenantLimit, int batchSize, CancellationToken)` (a system read across tenants, as the due fetch of #739, returning only rows whose `WebhookPendingNextAttemptAtUtc` is due, a fair share per tenant, oldest first within it; a pending trigger never makes `GetDueMessagesAsync` return the row); `MarkWebhookTriggerDispatchedAsync(Guid id, string tenantId, DateTime occurrenceAtUtc, CancellationToken)` (clears only if the occurrence matches and the tenant owns the row); `RecordWebhookAttemptAsync(Guid id, string tenantId, DateTime nextAttemptAtUtc, CancellationToken)` (attempts cap, then discard); `FindWebhookDataBySubjectAsync` and `ClearWebhookDataAsync(Guid id, string tenantId, CancellationToken)` (erasure: tenant passed, destination columns and pending trigger cleared). Each provider test includes a two-cycle test: an EF store writes only in `SaveChangesAsync`, so the dispatch step commits after every clear. PR 9 teaches the fake store (`AddAsync` and `Clone` copy the fields by name), the faker and the generator; PR 10 the benchmark factories and schema builders and the instrumented store.
</details>
<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: IScheduledMessage has 13 implementers; the #739 column is merged; choices 4, 5, 6 and 9 are answered.
TASK: Add the webhook columns, the trigger-carrying outcome overloads and the two pending-trigger members to one provider package and its test schema (pull requests 1 to 8), then the test doubles and benchmark pieces (pull requests 9 and 10).
KEY RULES: all 10 providers; no URL, header or credential in plaintext; a tenant filter on every query; TimeProvider; async with CancellationToken; the outcome write and the pending event in one statement; a pending trigger never makes GetDueMessagesAsync return the message; guard tests only in Encina.GuardTests; shared [Collection] fixtures.
REFERENCE FILES: src/Encina.ADO.PostgreSQL/Scheduling/ScheduledMessageStoreADO.cs, src/Encina.Testing.Fakes/Stores/FakeScheduledMessageStore.cs, docs/plans/scheduled-message-tenant-id-implementation-plan-739.md.
```
</details>

### Phase 2: Abstractions and diagnostics
<details>
<summary>Tasks</summary>
Pull request 11: the new interface members last, `WebhookTrigger`, `ScheduledWebhookTriggerRecord`, the payload record per choice 6, `IScheduledMessageWebhookDispatcher` (one call per pending trigger, returning `Either<EncinaError, Unit>`, and `ValidateDestinationAsync(tenant, destination)`), `SchedulingOptions.EnableWebhooks`. Pull request 12: register `MessagingSchedulingWebhooks = (14750, 14799)` first, then the internal `SchedulingWebhookLog`, used only by the processor in `Encina.Messaging`: 14750 trigger could not be handed to the sender (message id, error code, Warning), 14751 trigger discarded (message id, reason code).
</details>
<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Every implementer already has the members (pull requests 1 to 10).
TASK: Add the interface members, the trigger enum and record, the payload record, the dispatcher abstraction and the option (pull request 11); register the EventId range and the log (pull request 12).
KEY RULES: no OnSkip until #155; the payload never carries EncinaError.Message or a CLR assembly-qualified name; re-check 14750-14799 against the registry, docs/plans and git branch -r --list "origin/docs/*" before registering; log codes only.
REFERENCE FILES: docs/engineering/eventid-block-registry.md, src/Encina.Messaging/Diagnostics/SchedulingProcessorLog.cs.
```
</details>

### Phase 3: Orchestrator, processor and sender bridge
<details>
<summary>Tasks</summary>

Pull request 13: `SchedulerOrchestrator` validates the destination (D11 (b)) through the dispatcher's `ValidateDestinationAsync(tenant, destination)` (added in PR 11, implemented in PR 14 on the #202 validator; with no dispatcher registered scheduling a webhook is denied; an unknown endpoint and another tenant's endpoint get the same answer) and sets the tenant before `AddAsync`, and passes the trigger record to the outcome members at the three outcome points (success of a one-time or recurring message, failure, dead letter); its own commit (`SaveChangesAsync`, lines 325 and 370) is untouched. `ScheduledMessageProcessor` gains a step in each cycle, after `ProcessDueMessagesAsync` returns and also when it returned 0 (so a restart drains triggers left pending): read `GetPendingWebhookTriggersAsync`, call the dispatcher per trigger and commit (`SaveChangesAsync`) after each clear or attempt record, because the orchestrator's own commit has already happened and an EF store would otherwise resend forever: clear on `Right`; discard and log 14751 on `Forbidden`, `InvalidRequest` or `NotFound` (an unknown endpoint is terminal); on any other `Left` record the attempt with a next-attempt time (capped backoff from `TimeProvider`) and log 14750, discarding with 14751 at the attempts cap; catching per cycle. Startup validation fails when `EnableWebhooks` is on with no dispatcher; `SchedulingHealthCheck` reports the pending count. Pull request 14: `ScheduledMessageWebhookDispatcher` implements `ValidateDestinationAsync`, maps the trigger to the payload, derives the delivery id from message id, event and occurrence, passes the stored tenant explicitly and calls the #202 facade; `AddEncinaSchedulingWebhooks()`. Tenant and audit are wired in this real path: the dispatcher passes the row's stored tenant and the message id to the #202 facade, whose send path calls the resolver and auditor of #202 PR 7b (a row without a tenant outside single-tenant mode is denied, R10 and R23); #160 tests T17, T34 and T36 through the dispatcher and the scenarios. Erasure (R32): `ScheduledMessageWebhookPersonalDataLocator` is composed through `CompositePersonalDataLocator` (the last registered `IPersonalDataLocator` would otherwise hide the application's own; tested in both registration orders without Marten) and its erasure goes through the #202 routing strategy (PR 21: routes by entity type, delegates to the previous `IDataErasureStrategy`, fails on unknown types, both registration orders tested; today `DefaultDataErasureExecutor` injects one strategy). With Marten GDPR the resolved strategy must be `CryptoShredRoutingErasureStrategy`, which checks it at startup: mandatory order. #5256 (default strategy fails closed) is a prerequisite of that PR, not done. A trigger row needs a data-subject id on the row or an explicit "no personal data" declaration, otherwise it falls outside erasure. `ScheduledMessageWebhookErasureStrategy` is the route for the scheduled-row type (finds by subject, clears with `ClearWebhookDataAsync`, asks the legal hold first, fails on an unknown type); retention: the attempts cap discards stale triggers, and the purge of processed rows of #1200 must clear the webhook columns. The `Content` of a scheduled message is outside this plan (a separate issue). Under D2 (b) the row holds an id and a code only. The dead letter source, flag and retry rules are #202 PR 11b's, not repeated here.
</details>
<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: The columns, abstractions and EventIds exist; the #202 attempt sender and facade are merged.
TASK: Record triggers in the orchestrator, dispatch them from the processor every cycle and bridge to the sender (pull requests 13 and 14).
KEY RULES: a webhook failure never changes ProcessedAtUtc, RetryCount, NextRetryAtUtc or the dead letter (OWH-R21); a Left is never reported as success; no exception escapes the cycle; tenant explicit, never ambient; registration proven with ValidateOnBuild and ValidateScopes; TimeProvider; no URL, header or EncinaError.Message in logs.
REFERENCE FILES: src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs, src/Encina.Messaging/Scheduling/ScheduledMessageProcessor.cs, docs/plans/webhook-support-implementation-plan-202.md.
```
</details>

### Phase 4: Scenarios on 10 providers
<details>
<summary>Tasks</summary>

Pull request 15: one scenario base and ten provider classes (shared `[Collection]` fixtures): schedule with a webhook, run the processor with a fake sender, assert the delivery, the cleared trigger, the unchanged outcome under a failing sender, the tenant, a restart between outcome and dispatch. Load and benchmark `.md` justifications (thin, sequential dispatch). Pull request 16: remove the old outcome signatures from the interface, the 8 stores, the fake and the instrumented store, and update the PublicAPI file.
</details>
<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: Phases 1 to 3 are merged.
TASK: Add the 10-provider scenarios and the two justification files (pull request 15), then remove the old signatures (pull request 16).
KEY RULES: shared [Collection] fixtures, no IClassFixture; never an .md instead of a database integration test; FakeTimeProvider; the fake sender, never a real URL.
REFERENCE FILES: docs/testing/integration-tests.md, tests/Encina.IntegrationTests/ADO/SqlServer/Scheduling/ScheduledMessageStoreADOTests.cs.
```
</details>

### Phase 5: Documentation (pull request 17, by `docs-writer`)
<details>
<summary>Tasks</summary>
The guide (opt-in, triggers, payload fields, what is never sent; the receiver contract is #202's), inventory, the `ROADMAP.md` lines 597-598 correction, package README.
</details>
<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: The feature is merged.
TASK: Write the guide and fix the roadmap lines (pull request 17).
KEY RULES: encina-docs skill; coverage only via covref; no hand-typed figures.
REFERENCE FILES: .claude/skills/encina-docs/SKILL.md, ROADMAP.md.
```
</details>

## Research

### Relevant Standards & Specifications

| Source | What it requires |
|--------|------------------|
| SPEC-000 DEC-009; SPEC-002 REQ-061; ADR-018, ADR-050, ADR-062 | In 1.0 scope; tenant stored with each delivery; cross-cutting check, startup validation, error categories |
| ADR-065 and OWH requirements (#3389); OWASP SSRF Prevention | R21 to R23, R26, R27 bind #160, D1 to D18 stay open; a stored URL is a stored-SSRF vector |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `SchedulerOrchestrator`, `ScheduledMessageProcessor`, `DeadLetterSourceCapture` | `src/Encina.Messaging/` | Outcome points; post-commit dispatch; the dead letter point |
| The #202 sender | `Encina.Webhooks` (plan) | All HTTP, signing, limits and retry |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| PRs 1 to 8 / PRs 9 to 17 | 75 / 91 | Providers with test schemas; doubles, benchmarks, abstractions, runtime, scenarios, cleanup, docs |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` | `MessagingSchedulingWebhooks` = 14750-14799 (14750-14751 used) | `MessagingScheduling` 11100-11199 is full (11107-11118, 11126-11199 held by plans, 11119 alone free). Plans on `main` claim 14000-14749 (`StartupTelemetry` 14700-14749 last). No claim of 14750-14799 found on 2026-12-17 in the registry, `EventIdRanges.cs`, `docs/plans` or `git branch -r --list "origin/docs/*"`; re-check before registering |

## Combined AI Agent Prompts

<details>
<summary>Combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina, .NET 10, ROP, pre-1.0. Rules in AGENTS.md. The sender comes from the #202 plan; #160 stores a trigger and hands it over.
IMPLEMENTATION OVERVIEW: columns and two store members on 10 providers and the doubles; abstractions and EventIds; orchestrator and processor recording and dispatch; the sender bridge; 10-provider scenarios; docs.
KEY PATTERNS: a webhook failure never changes the outcome; no plaintext URL or header; tenant explicit; EventIds 14750-14799; numeric per-file targets; build only the branches the maintainer decided.
REFERENCE FILES: src/Encina.Messaging/Scheduling/, docs/plans/scheduled-message-tenant-id-implementation-plan-739.md, docs/plans/webhook-support-implementation-plan-202.md.
```

</details>

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | A trigger is a one-shot write |
| 2 | OpenTelemetry | ⏭️ | Delivery spans and counters are the sender's (#202); the scheduling tag is #152 |
| 3 | Structured Logging | ✅ | 14750-14751, PR 12 |
| 4 | Health Checks | ✅ | `SchedulingHealthCheck` reports the pending-trigger count (PR 13); the sender's own health check is #202's |
| 5 | Validation | ✅ | D11 (b) at scheduling; payload and URL rules are the sender's |
| 6 | Resilience | ✅ | Retry, deadline, breaker are the sender's (D4, OWH-R19); pending triggers survive a restart |
| 7 | Distributed Locks | ⏭️ | Multi-instance claiming is [#1251](https://github.com/dlrivada/Encina/issues/1251) and [#716](https://github.com/dlrivada/Encina/issues/716); OWH-R22 allows a duplicate meanwhile |
| 8 | Transactions | ✅ | Trigger stored with the outcome (choice 5 B, OWH-R21) |
| 9 | Idempotency | ✅ | Stable delivery id from message id, event and occurrence |
| 10 | Multi-Tenancy | ✅ | #739 column; tenant passed explicitly (OWH-R23) |
| 11 | Module Isolation | ⏭️ | [#747](https://github.com/dlrivada/Encina/issues/747) adds `ModuleId` to the same row |
| 12 | Audit Trail | ✅ | Delivery denials and outcomes are audited by the #202 auditor (OWH-R33, its PR 7b) on the send path the dispatcher calls (T36 through it, PR 14 and 15); #160 adds no audit store of its own |

## Prerequisites & Dependencies

| Issue | State | Effect |
|-------|-------|--------|
| [#739](https://github.com/dlrivada/Encina/issues/739) | planned | Tenant column and strict members first |
| #202 plan (its PRs 6, 7, 8 or 11, 11b, 21 and #5256 before PR 21; if D2 = (b) the endpoint store is opened as a sub-issue of #202, if D5 = (a) phase 5b likewise), [#3389](https://github.com/dlrivada/Encina/issues/3389), [#3405](https://github.com/dlrivada/Encina/issues/3405) | open | Sender, tenant, audit, erasure routing; ADR-065 Accepted with D1 to D18 recorded; package home. #160 owns none of them and defers to them: endpoint management and the protection of the stored URL are #202's open questions |
| [#1222](https://github.com/dlrivada/Encina/issues/1222), [#155](https://github.com/dlrivada/Encina/issues/155) | planned | Options records (choice 8); `OnSkip` outcome |

## Next Steps

1. The maintainer decides ADR-065 (#3389) and choices 4 to 9; then this plan is amended to the chosen route.
2. Implement #739 and the #202 attempt sender; then brief PRs 1 to 8.

## Maintainer Decisions

None yet: choices 4 to 9 are open (2026-12-17).

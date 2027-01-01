# Implementation Plan: `Encina.Cli` database schema commands (`db script`, `db apply`, `db verify`) for all providers

> **Issue**: [#2609](https://github.com/dlrivada/Encina/issues/2609) (parent EPIC [#2614](https://github.com/dlrivada/Encina/issues/2614))
> **Type**: Feature
> **Complexity**: High (17 PRs, 1 new package, all 10 database provider variants)
> **Estimated Scope**: about 9,000 changed lines (about 3,300 production, 5,700 tests and docs)
> **Decided by**: [ADR-058](../architecture/adr/058-encina-cli-command-architecture.md) (D2, D6, D7, D8, D10, D13 to D19, D20, D21, D27, D32)
> **Depends on**: #2983 (command host and contract; its plan is merged on `main`, cited here as "the #2983 contract"; only its Dilemmas are pending the maintainer)
> **Related**: #2610 plan (shares the administration key and the lock question), #718 (open) and #719 (closed) store changes the DDL must follow, #2972 (administration surface), #2519 (startup project handling)
> **Code read**: `origin/main` at `87acef00d`

---

## Summary

Three commands that produce, apply and check the messaging tables (outbox, inbox, saga, scheduling, and dead letter under Dilemma D1) for the active provider, with drift detection:

| Command | `CommandName` segments | Contract interface | Output |
|---|---|---|---|
| `encina db script` | `["db","script"]` | `IEncinaQueryCommand` | The DDL as a `CommandDocument` (free text, printed verbatim) |
| `encina db apply` | `["db","apply"]` | `IEncinaMutatingCommand` (`PlanAsync` is the dry-run) | Rows: object, action (`create`, `exists`, `differs`) |
| `encina db verify` | `["db","verify"]` | `IEncinaQueryCommand` | Rows per finding; status `Failed` (exit 1) when drift exists |

The issue body writes names as `("script", "db")`; the #2983 contract (`CommandName(IReadOnlyList<string> Segments)`, group first) is used here. None of the contract types exist in `src/` today.

**Provider category**: Database, all 10 variants (`AGENTS.md` section 5). The packages on `origin/main` are 8: `Encina.ADO.SqlServer`, `Encina.ADO.PostgreSQL`, `Encina.ADO.MySQL`, `Encina.Dapper.SqlServer`, `Encina.Dapper.PostgreSQL`, `Encina.Dapper.MySQL`, `Encina.EntityFrameworkCore` (one package serving SqlServer, PostgreSQL and MySQL through the application's `DbContext`) and `Encina.MongoDB`. **Affected packages**: `Encina.Messaging`, one new package `Encina.Messaging.Schema` (Dilemma D7), the 8 provider packages, `Encina` (EventId ranges, PublicAPI).

### What the code says today (verified on `origin/main`)

| Fact | Where | Consequence |
|---|---|---|
| No store has a schema operation; no `EnsureCreated`, `SchemaScripts` or schema helper exists in `src/` for messaging | `src/Encina.Messaging/` | New interface (choice 10) |
| ADO and Dapper (6 packages) ship the DDL as loose files `src/Encina.{ADO\|Dapper}.{SqlServer\|PostgreSQL\|MySQL}/Scripts/*.sql`: `000_CreateAllTables.sql`, `001` outbox, `002` inbox, `003` saga, `004` scheduled, `029` dead letter; **not embedded** in the assemblies; the same text exists six times | `Scripts/` (for example `001_CreateOutboxMessagesTable.sql:6-19`), csproj has no `EmbeddedResource` | A CLI inside the application cannot read them; they are duplicated |
| EF Core hard-codes the table names in `IEntityTypeConfiguration` classes (`OutboxMessages`, `InboxMessages`, `SagaStates`, `ScheduledMessages`, `DeadLetterMessages`); the application applies them itself | `src/Encina.EntityFrameworkCore/Outbox/OutboxMessageConfiguration.cs:14` and siblings | EF has no DDL of its own; Dilemma D2 |
| MongoDB creates indexes in `MongoDbIndexCreator` (`CreateOutbox/Inbox/Saga/Scheduling/DeadLetterIndexesAsync`), collection names in `EncinaMongoDbOptions.Collections` | `src/Encina.MongoDB/MongoDbIndexCreator.cs:64-72`, `EncinaMongoDbOptions.cs:305-325` | Collections and indexes instead of DDL |
| ADO and Dapper table names are constructor parameters validated by `SqlIdentifierValidator.ValidateTableName`; the stores contain only DML | `OutboxStoreADO.cs:30-52`, `SqlIdentifierValidator.cs:55` | The expected schema must take the configured names |
| Test infrastructure holds its own hand-written DDL that already differs from the scripts (index names) | `tests/Encina.TestInfrastructure/Schemas/{SqlServerSchema,PostgreSqlSchema,MySqlSchema}.cs` | Dilemma D8 |
| `tests/Encina.IntegrationTests/SchemaScripts/*SchemaScriptsIntegrationTests.cs` runs the real scripts on Testcontainers (`FindScriptsFolder`) | same folder | Precedent and parity oracle for the renderers |
| `IDistributedLockProvider` has InMemory, Redis and SQL Server implementations; PostgreSQL and MySQL providers are not built | `src/Encina.DistributedLock.*` | Dilemma D5 |
| Module schema isolation exists but is about per-module schemas and permissions, not messaging DDL | `src/Encina/Modules/Isolation/` | Out of scope |

### Rules already settled (not asked again)

| Rule | Source |
|---|---|
| In-app execution as a child process; processors do not run in command mode | ADR-058 D2, D6 |
| Module contributes commands from its own `AddEncina*`; only registered modules contribute | ADR-058 D7, D8 |
| Mutating commands: dry-run by default, explicit confirmation; audit written ahead and awaited | ADR-058 D10, D15 to D17 |
| Fail closed on missing tenant or principal | ADR-058 D13, `AGENTS.md` section 3 |
| Commands depend on abstractions; provider-specific code stays in the provider packages | ADR-058 D20, D21, `AGENTS.md` section 3 |
| Database calls are asynchronous with a `CancellationToken` | `AGENTS.md` section 3 |
| Error rendering: code only; `AllowRemote` defaults to false | `AGENTS.md` section 3; decision D7 on #2972 |

### Error codes (all new, `ErrorCategory` per ADR-062)

| Code | Category | When |
|---|---|---|
| `cli.schema.administration_unavailable` | `Internal` | No schema administration registered under `EncinaAdministrationKey` |
| `cli.schema.unsupported_dialect` | `Internal` | The EF Core provider name maps to no known dialect |
| `cli.schema.connection_failed` | `Unavailable` | The database cannot be reached |
| `cli.schema.lock_required` | `InvalidRequest` | Dilemma D5 option (a): no lock provider (no `FailedPrecondition` before #3420, ADR-062) |
| `cli.schema.lock_unavailable` | `Conflict` | Another apply holds the lock |
| `cli.schema.plan_stale` | `Conflict` | The objects to create changed between plan and execution |
| `cli.schema.tenant_scope_invalid` | `Validation` | A tenant argument that does not match the schema strategy (Dilemma D6) |

A `verify` with drift is not an error: it returns rows and status `Failed`.

---

## Design Choices

Choices 1 to 6 are the issue's Dilemmas D1 to D6 (same numbers); 7 and 8 are Dilemmas raised by this plan; 9 to 13 are Settled or Trivial. The phases are written for the recommended options. Every Dilemma is answered by the maintainer when work starts.

<details>
<summary><strong>1. (D1) Which tables the commands cover</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Outbox, inbox, saga and scheduling only** | Smallest; as the Summary says | The dead-letter table (`029`) is left out of the one script |
| B) Also the dead-letter table | One script for everything `Encina.Messaging` persists | One more table and index set to render and verify |
| C) Any registered module contributes its schema through the same contract (audit, compliance, others) | Complete | Much larger surface; each module needs its description |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins for a first delivery; B wins for operators who need one script for the messaging module (the description of phase 2 makes adding a table one entry); C wins for completeness and is a follow-up through the same contract. Only the patterns the application registered appear.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. (D2) Source of the DDL inside the provider packages</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| A) Hand-written scripts per database, embedded and shared by ADO.NET, Dapper and EF | One truth per database; parity | Sharing needs one home (choice 7); can drift from the EF model; verify has no structured expectation to compare |
| B) EF Core generates from its model; ADO.NET and Dapper ship scripts | Honors a customized EF mapping | Two sources per database |
| **C) A provider-neutral schema description rendered per dialect** | Also drives `verify`; one description for 3 relational dialects and MongoDB; table names configurable | A renderer to build and test; a customized EF mapping is not seen |

### Chosen Option: **C (recommended, pending the maintainer)**

### Rationale

- C wins when drift detection is a requirement (it is: `db verify`). A wins when the checked-in scripts must stay the only artifact. B wins when applications customize the EF mapping. The existing scripts become generated artifacts or tests oracles (choice 8).

**Class:** Dilemma

</details>

<details>
<summary><strong>3. (D3) What `verify` reports as drift</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Missing tables and columns, and wrong types** | Few false positives | A missing index passes |
| B) Also indexes and constraints | Catches performance and uniqueness guarantees (inbox idempotency) | Index names differ between existing scripts and test DDL |
| C) Also unexpected extra objects | Strict environments | Noisy where operators add their own indexes |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins for a first release; B wins when a missing unique index would break idempotency (the description records indexes, so adding B is a comparer rule); C wins for locked-down environments. Findings carry object name and kind only, never row data.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. (D4) What `apply` does when a table exists but differs</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Create missing objects only and report the difference** | Never touches data; matches "no migration helpers" (`AGENTS.md` sections 1 and 3); wins pre-1.0 | A differing table needs manual work |
| B) Apply additive changes (new columns, indexes) | Wins when upgrading a database that has data | It is a migration mechanism |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins pre-1.0 (no existing users); B wins after 1.0. Differences come back as rows with action `differs` and status `Partial`.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. (D5) The lock of `apply` when no `IDistributedLockProvider` is registered</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| A) Refuse (fail closed) | Wins in multi-operator production | Lock providers exist for Redis, SQL Server and InMemory only; a first install on PostgreSQL or MySQL could never run `apply` |
| **B) A database-native lock from the dialect (SQL Server `sp_getapplock`, PostgreSQL `pg_advisory_lock`, MySQL `GET_LOCK`)** | No extra registration; three snippets in the shared dialect package (choice 7), not ten implementations | MongoDB has none (its index creation is idempotent, so none is needed) |
| C) Proceed with a logged warning | Development | Concurrent applies |

### Chosen Option: **B (recommended, pending the maintainer)**

### Rationale

- B wins because it works on every relational provider and a registered `IDistributedLockProvider` is not needed for a first install; A wins where one lock provider is mandatory anyway; C wins for development only. The lock is held for the whole `apply` and released on cancellation.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. (D6) Tenancy of the three commands</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| A) `Platform` (platform permission and `--reason`), applying to every tenant store | One run for operators of many tenants | A wide blast radius |
| B) `Tenant`, one `--tenant` per run | Smallest blast radius | Schema-per-tenant and database-per-tenant need the tenant to resolve the connection; shared-schema applications have nothing tenant-specific to apply |
| **C) `None` for `script`, `Platform` for `apply` and `verify` when multi-tenancy is registered (`None` otherwise)** | Scripts are generated in CI with no tenant; the tables are application-wide | A per-tenant operator cannot apply |

### Chosen Option: **C (recommended, pending the maintainer)**

### Rationale

- C wins when scripts are generated in CI and the messaging tables are shared; B wins for database-per-tenant deployments; A wins for hosting providers. The descriptor factory picks the tenancy from what is registered.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. (D7) Where the SQL dialect renderers live</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| A) Each provider package renders its own dialect | Strict provider isolation | Six copies of three dialects (as the scripts today) |
| **B) A new package `Encina.Messaging.Schema`: three dialect renderers, introspection and apply over `System.Data.Common.DbConnection` (no driver reference); ADO.NET, Dapper and EF supply the connection and the dialect** | One implementation per dialect; EF maps `DbContext.Database.ProviderName` to a dialect | One more package, README and manifest |
| C) In `Encina.Messaging` | No new package | Database-specific text inside the abstractions package (provider coherence, `AGENTS.md` section 3) |

### Chosen Option: **B (recommended, pending the maintainer)**

### Rationale

- B wins when the same SQL would otherwise exist six times; A wins when a package must not reference a shared SQL package; C wins for the smallest change but breaks the rule that abstractions hold no provider-specific code. MongoDB keeps its own implementation (collections and indexes).

**Class:** Dilemma

</details>

<details>
<summary><strong>8. (D8) The fate of the existing loose scripts and test DDL</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The scripts stay as checked-in artifacts and become the parity oracle: a test fails when the rendered DDL no longer equals them under the comparison contract below** | No behavior change for people who read the scripts; `SchemaScripts` integration tests keep working | Two sources until the scripts are generated; the contract must be satisfiable |
| B) Delete the scripts; tests and docs use the renderer | One source | Many tests and docs read `Scripts/*.sql` |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins while the renderer is new; B wins afterwards. The follow-up issue #4992 removes the duplicated test DDL in `tests/Encina.TestInfrastructure/Schemas/` and the benchmark schema builders.
- Comparison contract under A (verified against `src/`): the oracle is the per-table scripts `001` to `004` and `029`; `001_CreateOutboxMessagesTable.sql` is identical in `Encina.ADO.SqlServer` and `Encina.Dapper.SqlServer`, and the other per-table scripts are compared pairwise the same way when the test is written. `000_CreateAllTables.sql` is not an oracle: it differs between the two packages in six lines (the banner `Encina.ADO` or `Encina.Dapper` on line 2 and the footer `PRINT` lines near the end) and wraps each table in an `IF NOT EXISTS (SELECT ... sys.objects ...)` guard. The test normalizes both sides before comparing: comment lines (`--`), `PRINT` lines and `GO` separators are dropped, whitespace is collapsed, and the remaining statements are compared one by one; the renderer's own banner and the idempotent guard it adds (`IF NOT EXISTS` on SQL Server, `CREATE ... IF NOT EXISTS` on PostgreSQL and MySQL) are not part of the compared text. One rendered output therefore satisfies both the ADO and the Dapper scripts of a database.

**Class:** Dilemma

</details>

<details>
<summary><strong>9. Where the three commands live and register</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) In `Encina.Messaging`, registered by its own `AddEncina*` method, one set for the enabled patterns** | Written once over the abstraction; only registered modules contribute | `Encina.Messaging` references `Encina.Cli.Abstractions` |
| B) In each provider package | Close to the SQL | Provider-specific copies of each command |

### Chosen Option: **A**

### Rationale

- Only A is written once and works on every provider.

**Class:** Settled
**Settled by:** ADR-058 D7, D8, D20; `AGENTS.md` section 3 (provider coherence)

</details>

<details>
<summary><strong>10. The schema interface is a separate administration interface</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `IMessagingSchemaAdministration` in `Encina.Messaging`, registered keyed under `EncinaAdministrationKey` inside `AddForEncinaCommands`** | Business code cannot inject `apply` | One interface to implement per provider |
| B) Members on the store interfaces | Fewer types | Breaks every implementer and exposes apply to business code |

### Chosen Option: **A**

### Rationale

- Only A is ADR-058 D21 (runtime stores stay minimal).

**Class:** Settled
**Settled by:** ADR-058 D21

</details>

<details>
<summary><strong>11. Naming and configurable table names</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `MessagingSchemaAdministration{ADO\|Dapper\|EF\|MongoDB}` per package; the expected description takes the table names the stores are configured with (validated by `SqlIdentifierValidator`)** | Matches `AGENTS.md` section 4; verify checks the tables the application really uses | The description needs the configured names at call time |
| B) Fixed default names | Simple | Verify checks tables the application does not use |

### Chosen Option: **A**

### Rationale

- Follows the naming rule and the stores' own configuration.

**Class:** Trivial
**Settled by:** `AGENTS.md` section 4; `src/Encina.Messaging/SqlIdentifierValidator.cs:55`

</details>

<details>
<summary><strong>12. EventId placement</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Two ranges in the Testing and tooling slot 70200-70249: `CliSchema` 70200-70224 (commands in `Encina.Messaging`) and `CliSchemaSql` 70225-70249 (`Encina.Messaging.Schema`)** | Free packed slot after #2983 (70100-70149) and #2608 (70150-70199); one range per assembly for the allocation test | Two registrations |
| B) Existing messaging ranges | No new range | They are being migrated (#4007) |

### Chosen Option: **A**

### Rationale

- Re-check `docs/plans` and the open `docs/plan-*` heads before phase 1. Ids are packed from 70200 and 70225.

**Class:** Trivial
**Settled by:** `AGENTS.md` section 7

</details>

<details>
<summary><strong>13. Permission names</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One closed permission per command shaped like `CommandPermissions.PlatformOperator`: `encina.messaging.schema.script`, `encina.messaging.schema.apply` and `encina.messaging.schema.verify`** | The contract requires a closed per-command value and rejects a blank one | None |
| B) One shared permission | Fewer values | The contract is per command |

### Chosen Option: **A**

### Rationale

- A worker does not invent the strings.

**Class:** Trivial
**Settled by:** the #2983 plan, "The shared command contract" (closed per-command permission; `CommandPermissions.PlatformOperator`)

</details>

---

## Implementation Phases

Seventeen pull requests, in order: 1, 2, 4a, 4b, 4c, 5a to 5h (any order after 4c), 3a, 3b, 3c, 6. Each builds and passes alone; #2983 phases 1 and 2 are merged first, and running needs its phases 7a and 7c. Interfaces land before implementers; a provider without the schema administration yields `cli.schema.administration_unavailable`.

### Phase 1: EventId ranges (PR 1)

> **Size**: 3 files, about 70 lines. The merge order of the first PR of the five CLI plans is in Prerequisites.

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina/Diagnostics/EventIdRanges.cs` (`CliSchema = (70200, 70224)`, `CliSchemaSql = (70225, 70249)`), `src/Encina/PublicAPI.Unshipped.txt`, `docs/engineering/eventid-block-registry.md` (through `docs-writer`). The `AssemblyRanges` entries of `EncinaEventIdAllocationTests.cs` are **not** added here: `AssemblyRanges_HasNoStaleEntries` fails for a mapped range without EventIds, so `Encina.Messaging` maps `CliSchema` in PR 3a and `Encina.Messaging.Schema` maps `CliSchemaSql` in PR 4b, each with its first `[LoggerMessage]`. `EventIdRanges.cs` keeps its manifest row in `Encina.json` (unit 95, unchanged).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina, issue #2609, plan docs/plans/cli-database-schema-commands-implementation-plan-2609.md, choice 12.
TASK: Register the two CliSchema EventId ranges (AGENTS.md section 7 workflow).
KEY RULES: re-check claims in docs/plans and open docs/plan-* heads first; PublicAPI and registry through mechanical-fixer and docs-writer; run the allocation and registry-agreement tests.
REFERENCE FILES: src/Encina/Diagnostics/EventIdRanges.cs; docs/engineering/eventid-block-registry.md.
```

</details>

### Phase 2: Schema description, drift comparer, interface and fake (PR 2)

> **Size**: 15 files (4 sources, 1 fake, 2 PublicAPI, 2 manifests, 5 test classes, changelog), about 1,000 lines.

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.Messaging/Schema/MessagingSchemaDescription.cs` (public records: `SchemaTable(string Name, IReadOnlyList<SchemaColumn> Columns, IReadOnlyList<SchemaIndex> Indexes)`, `SchemaColumn(string Name, SchemaType Type, bool Nullable, bool PrimaryKey, int? MaxLength = null, string? DefaultValue = null)` (`Text` with `MaxLength = 500` renders `NVARCHAR(500)`, `VARCHAR(500)`; `LongText` renders `NVARCHAR(MAX)`, `TEXT`; `DefaultValue` is a logical literal such as `0` or `false`, rendered per dialect, matching `[RetryCount] INT NOT NULL DEFAULT 0` and `isrecurring BOOLEAN NOT NULL DEFAULT FALSE` of the scripts), `SchemaType` enum (`Guid`, `Text`, `LongText`, `Int`, `Boolean`, `TimestampUtc`), `SchemaIndex(string Name, IReadOnlyList<string> Columns, bool Unique, IReadOnlyList<string>? IncludedColumns = null, SchemaIndexFilter? Filter = null)` (`IncludedColumns` renders `INCLUDE (...)` as in the SQL Server and PostgreSQL outbox scripts; `SchemaIndexFilter(string Column, bool IsNotNull)` renders `WHERE column IS NOT NULL` as in `002_CreateInboxMessagesTable.sql:21` and the PostgreSQL inbox index; MySQL has no filtered or included index, so its renderer ignores both and says so in the script banner, as `002_CreateInboxMessagesTable.sql` of MySQL already does), the nested `SchemaIndexFilter` record, and `SchemaFinding(string Object, string Kind, string? Expected, string? Actual)`, never data), `Schema/MessagingSchemaCatalog.cs` (**public static**, `Build(...)`: `SqlSchemaAdministration` lives in `Encina.Messaging.Schema`, another assembly, and the provider packages call it too, so an accessible API in this phase replaces an `InternalsVisibleTo` from `Encina.Messaging` to the new package; its `PublicAPI.Unshipped.txt` line is in the file counted below. It builds the expected tables for the enabled patterns with the configured table names; columns taken from the entity interfaces (`IOutboxMessage`, `IInboxMessage`, `ISagaState`, `IScheduledMessage`) and the checked-in scripts at brief time, including the lengths, defaults, included columns and filters of the records above), `Schema/SchemaDriftComparer.cs` (internal static, pure: expected against actual, rules of choice 3), `Schema/IMessagingSchemaAdministration.cs` (`ScriptAsync`, `PlanApplyAsync`, `ApplyAsync(plan)`, `ReadActualAsync`; all `Either`, all with a `CancellationToken`).
2. `src/Encina.Testing.Fakes/Administration/FakeMessagingSchemaAdministration.cs`.
3. `PublicAPI.Unshipped.txt` (Messaging, Fakes), manifests `Encina.Messaging.json`, `Encina.Testing.Fakes.json`.
4. Tests (the test projects already reference `Encina.Messaging` and `Encina.Testing.Fakes`, so no csproj is edited): `tests/Encina.UnitTests/Messaging/Schema/MessagingSchemaTests.cs` (catalog and drift comparer cases, and the fake), `tests/Encina.GuardTests/Messaging/Schema/MessagingSchemaGuardTests.cs` (records, catalog and the fake), `tests/Encina.ContractTests/Messaging/Schema/FakeSchemaAdministrationContractTests.cs` (the interface contract run against the fake), `tests/Encina.IntegrationTests/Messaging/Schema/MessagingSchemaScenarioBase.cs` (an abstract scenario class in the integration project; the provider PRs derive from it), `tests/Encina.PropertyTests/Messaging/Schema/SchemaDriftProperties.cs` (a description compared with itself has no findings; removing any column yields exactly one finding). Changelog fragment `changelog.d/2609-messaging-schema-description.added.md`.

| File | unit | guard | contract | property | Justification |
|------|------|-------|----------|----------|---------------|
| `Schema/IMessagingSchemaAdministration.cs` | 0 | 0 | 0 | 0 | Interface with no executable code. |
| `Schema/MessagingSchemaDescription.cs` | 85 | 40 | 0 | 0 | Records; guard tests (`MessagingSchemaGuardTests`) reach the checked constructors (blank names); no non-BCL interface. |
| `Schema/MessagingSchemaCatalog.cs` | 95 | 30 | 0 | 0 | Per-pattern branches, configured names and the lengths, defaults, includes and filters of the scripts; `MessagingSchemaGuardTests` passes invalid names; public static, so no `InternalsVisibleTo` is needed. |
| `Schema/SchemaDriftComparer.cs` | 95 | 30 | 0 | 90 | Pure function; the property test is its main proof; guard by `MessagingSchemaGuardTests` (null tables). |
| `FakeMessagingSchemaAdministration.cs` | 90 | 25 | 60 | 0 | Unit by `MessagingSchemaTests`, guard by `MessagingSchemaGuardTests` (null arguments), contract by `FakeSchemaAdministrationContractTests`. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Encina, issue #2609, plan phase 2, choices 1 to 3, 10, 11; phase 1 merged.
TASK: Add the provider-neutral schema description, the catalog of expected tables, the drift comparer, the administration interface and a fake, with tests, and the abstract scenario base in Encina.IntegrationTests that the provider PRs derive from.
KEY RULES: no provider-specific text in Encina.Messaging; table names validated with SqlIdentifierValidator; findings never carry row data; Either and CancellationToken; XML docs; PublicAPI and manifests through mechanical-fixer; CRAP <= 10 (lookup tables, not large switches); at most 15 files.
REFERENCE FILES: src/Encina.ADO.SqlServer/Scripts/*.sql; src/Encina.Messaging/Outbox/IOutboxMessage.cs; src/Encina.Messaging/SqlIdentifierValidator.cs.
```

</details>

### Phase 4a: `Encina.Messaging.Schema`, base and SQL Server dialect (PR 4a)

> **Size**: 15 files (csproj, 3 sources, solution file, 2 PublicAPI, manifest, README, 3 test project references, 3 test classes), about 1,300 lines. The changelog fragment arrives with PR 5a (the package is not usable before a provider registers it).

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.Messaging.Schema/Encina.Messaging.Schema.csproj` (references `Encina.Messaging` and `System.Data.Common` only; `InternalsVisibleTo` the three test projects), `SqlDialects.cs` (holds the internal `ISqlDialect`: render a table, read actual columns and indexes, lock acquire and release statements; and the internal lookup by enum and by EF provider name), `SqlServerDialect.cs`, `SqlSchemaAdministration.cs` (public sealed, implements `IMessagingSchemaAdministration`: takes a `DbConnection` factory, a public `SchemaDialect` enum value and the configured table names; runs `ScriptAsync`, `ReadActualAsync` and `ApplyAsync` for any dialect; asynchronous calls only; one transaction per apply where the dialect allows it, lock per choice 5). There is no separate registration helper: each provider registers its own thin class (phase 5). Logging (`Diagnostics/SchemaSqlLogMessages.cs`, 70225 onward) arrives in PR 4b.
2. `Encina.slnx`, `PublicAPI.Shipped.txt`, `PublicAPI.Unshipped.txt` (public: `SqlSchemaAdministration`, `SchemaDialect`), manifest `Encina.Messaging.Schema.json`, `src/Encina.Messaging.Schema/README.md` (through `docs-writer`, `AGENTS.md` section 8), and project references to the new package in `Encina.UnitTests`, `Encina.GuardTests` and `Encina.IntegrationTests`.
3. Tests: `tests/Encina.UnitTests/Messaging/Schema/Sql/SqlServerDialectTests.cs` (rendered text against the per-table `Scripts/001` to `004` of both `Encina.ADO.SqlServer` and `Encina.Dapper.SqlServer` under the comparison contract of choice 8, not against `000_CreateAllTables.sql`; lock refused and connection failed with a fake connection factory), `tests/Encina.GuardTests/Messaging/Schema/Sql/SqlSchemaGuardTests.cs` (null factory, unknown provider name, invalid table names), `tests/Encina.IntegrationTests/Messaging/Schema/SqlServerSchemaIntegrationTests.cs` (`[Collection("ADO-SqlServer")]`: apply, apply twice, verify clean, drop a column, verify drift, apply reports `differs`).

| File | unit | guard | contract | integration | Justification |
|------|------|-------|----------|-------------|---------------|
| `SqlServerDialect.cs` | 95 | 25 | 0 | 80 | Pure text plus catalog queries; `SqlServerDialectTests` and `SqlSchemaGuardTests`; the integration test runs them on a real container. |
| `SqlDialects.cs` | 95 | 30 | 0 | 0 | Lookup table; `SqlSchemaGuardTests` passes unknown provider names; no database needed (the interface in it has no executable code). |
| `SqlSchemaAdministration.cs` | 85 | 25 | 0 | 80 | Branches (lock refused, connection failed) are unit cases with a fake connection factory; guard by `SqlSchemaGuardTests`; real flow in integration; contract 0 because the provider PRs' scenario classes run in the integration project. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4a</strong></summary>

```text
CONTEXT: Encina, issue #2609, plan phase 4a, choices 2, 4, 5, 7; phase 2 merged.
TASK: Create the Encina.Messaging.Schema package with the dialect abstraction, the SQL Server dialect and the generic SQL administration over DbConnection.
KEY RULES: no database driver reference (System.Data.Common only); asynchronous calls with a CancellationToken, never synchronous Open; identifiers validated, never concatenated from input; create missing objects only (choice 4); no row data in findings or logs; at most 15 files and 1500 lines.
REFERENCE FILES: src/Encina.ADO.SqlServer/Scripts/001_CreateOutboxMessagesTable.sql; tests/Encina.IntegrationTests/SchemaScripts/SqlServerSchemaScriptsIntegrationTests.cs; src/Encina.DistributedLock.SqlServer/SqlServerDistributedLockProvider.cs (sp_getapplock).
```

</details>

### Phase 4b: PostgreSQL dialect (PR 4b)

> **Size**: 12 files (dialect, `SqlDialects.cs` edit, log messages, `SqlSchemaAdministration.cs` edit, `Encina.Messaging.Schema.csproj` edit for the logging abstractions reference, `PublicAPI.Unshipped.txt` edit for the new public constructor parameter (RS0016/RS0017), `EncinaEventIdAllocationTests.cs` edit, manifest, 3 new test classes, guard class extended), about 780 lines.

<details>
<summary><strong>Tasks</strong></summary>

1. `PostgreSqlDialect.cs` (`LIMIT`, `true/false`, `pg_advisory_lock`; **identifiers are rendered unquoted, as the stores interpolate them**: `OutboxStoreDapper` and `OutboxStoreADO` of `Encina.Dapper.PostgreSQL` and `Encina.ADO.PostgreSQL` put the validated configured name into `INSERT INTO {_tableName}` and `FROM {_tableName}` without quotes, so PostgreSQL folds a configured `OutboxMessages` to `outboxmessages`; quoting it in the renderer would create `"OutboxMessages"`, a different table than the one the store addresses. The existing scripts agree (`CREATE TABLE IF NOT EXISTS outboxmessages`). Introspection compares the folded (lower-case) name. The dead-letter table is the exception in the scripts and stores (`029` quotes `"RequestType"` and `DeadLetterStoreADO` selects `"Id"`), so the dialect follows the convention of each table's own store, read at brief time, and tests both), registration in `SqlDialects.cs`, `Diagnostics/SchemaSqlLogMessages.cs` (70225 to 70231, used by `SqlSchemaAdministration`, edited), `PostgreSqlDialectTests.cs`, `SchemaSqlLogMessagesTests.cs` (EventIds asserted with a fake logger), `tests/Encina.IntegrationTests/Messaging/Schema/PostgreSqlSchemaIntegrationTests.cs` (`[Collection("ADO-PostgreSQL")]`; includes a mixed-case configured-name case: apply with the table name `Outbox_Mixed`, then insert and read a message through `OutboxStoreADO` and `OutboxStoreDapper` configured with the same name, and assert `verify` is clean), `PostgreSqlDialectTests.cs` also asserts the rendered DDL has no quoted table name for the four unquoted tables, manifest edit, `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs` (`AssemblyRanges`: `Encina.Messaging.Schema` with `CliSchemaSql`; this PR is the first with EventIds in that range), `SqlSchemaGuardTests.cs` extended (null logger, PostgreSQL names).

| File | unit | guard | integration | Justification |
|------|------|-------|-------------|---------------|
| `PostgreSqlDialect.cs` | 95 | 25 | 80 | Same shape as the SQL Server dialect; guard by `SqlSchemaGuardTests`. |
| `Diagnostics/SchemaSqlLogMessages.cs` | 70 | 20 | 0 | Source-generated bodies; `SchemaSqlLogMessagesTests` asserts the EventIds; guard by `SqlSchemaGuardTests` (null logger). |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4b</strong></summary>

```text
CONTEXT: Encina, issue #2609, plan phase 4b; PR 4a merged.
TASK: Add the PostgreSQL dialect and its tests.
KEY RULES: same contract as the SQL Server dialect; parity with src/Encina.ADO.PostgreSQL/Scripts/*.sql; at most 15 files.
REFERENCE FILES: the phase 4a files; src/Encina.ADO.PostgreSQL/Scripts/.
```

</details>

### Phase 4c: MySQL dialect (PR 4c)

> **Size**: 6 files, about 550 lines.

<details>
<summary><strong>Tasks</strong></summary>

1. `MySqlDialect.cs` (backtick identifiers, `0/1`, `GET_LOCK`), registration in `SqlDialects.cs`, `MySqlDialectTests.cs`, `tests/Encina.IntegrationTests/Messaging/Schema/MySqlSchemaIntegrationTests.cs` (`[Collection("ADO-MySQL")]`), manifest edit, `SqlSchemaGuardTests.cs` extended.

| File | unit | guard | integration | Justification |
|------|------|-------|-------------|---------------|
| `MySqlDialect.cs` | 95 | 25 | 80 | Same shape; guard by `SqlSchemaGuardTests`; the MySQL container runs the real statements. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4c</strong></summary>

```text
CONTEXT: Encina, issue #2609, plan phase 4c; PR 4b merged.
TASK: Add the MySQL dialect and its tests.
KEY RULES: same contract as the other dialects; parity with src/Encina.ADO.MySQL/Scripts/*.sql; at most 15 files.
REFERENCE FILES: the phase 4a files; src/Encina.ADO.MySQL/Scripts/.
```

</details>

### Phase 5: Provider implementations (PRs 5a to 5h)

> **Size**: relational PRs 8 files (class, csproj, registration, PublicAPI, manifest, integration class, guard class, changelog), about 400 lines; MongoDB 10 files (adds the `MongoDbIndexCreator` edit and a unit class), about 900 lines. Gated by #2983 phases 1 and 2 (the registration API and `EncinaAdministrationKey`). Eight PRs: 5a ADO SqlServer, 5b ADO PostgreSQL, 5c ADO MySQL, 5d Dapper SqlServer, 5e Dapper PostgreSQL, 5f Dapper MySQL, 5g EF Core, 5h MongoDB.

<details>
<summary><strong>Tasks</strong></summary>

1. Relational packages: `Schema/MessagingSchemaAdministration{ADO|Dapper}.cs` (a thin class: connection factory of the package, fixed dialect, configured table names, delegates to `SqlSchemaAdministration`), the package csproj with `ProjectReference`s to `Encina.Messaging.Schema` and `Encina.Cli.Abstractions` (the latter for `AddForEncinaCommands` and `EncinaAdministrationKey`; if the #2610 plan's provider PRs landed first the reference already exists and is not added again), registration keyed under `EncinaAdministrationKey` inside `AddForEncinaCommands` in `AddEncinaADO` or `AddEncinaDapper`, `PublicAPI.Unshipped.txt`, the package manifest, `tests/Encina.IntegrationTests/{Family}/{Provider}/MessagingSchemaAdministration{Provider}IntegrationTests.cs` (derives from `MessagingSchemaScenarioBase` in the shared `[Collection]` (`ADO-*`, `Dapper-*`), with a DI case under `ValidateOnBuild` where an unkeyed resolve fails), `tests/Encina.GuardTests/{Package}/MessagingSchemaAdministrationGuardTests.cs` (null connection factory, invalid table names), changelog fragment (PR 5a also covers the new package).
2. EF Core (5g): `MessagingSchemaAdministrationEF.cs` (connection from `DbContext.Database.GetDbConnection()`, dialect from `ProviderName`, `cli.schema.unsupported_dialect` otherwise), integration class run on the three collections `EFCore-SqlServer`, `EFCore-PostgreSQL`, `EFCore-MySQL`.
3. MongoDB (5h): `Schema/MessagingSchemaAdministrationMongoDB.cs` (expected collections from `EncinaMongoDbOptions.Collections`; indexes by extending `MongoDbIndexCreator` with a describe method that returns the index specifications instead of creating them; `ScriptAsync` returns a JSON document of collections and indexes; `ReadActualAsync` uses `ListCollections` and `Indexes.List`; `ApplyAsync` creates missing collections and indexes, idempotent, no lock), `tests/Encina.UnitTests/MongoDB/MessagingSchemaMongoDbTests.cs` (spec building and `MongoDbIndexCreator`'s new describe method, so the changed method is reached and its CRAP reported), integration class in the MongoDB collection.

| File | unit | guard | contract | integration | Justification |
|------|------|-------|----------|-------------|---------------|
| `MessagingSchemaAdministration{ADO\|Dapper\|EF}.cs` | 0 | 40 | 0 | 80 | A thin delegate with no branch: behavior is proven by `MessagingSchemaAdministration{Provider}IntegrationTests` on the real database, so unit is 0; guard by `MessagingSchemaAdministrationGuardTests` (constructor); contract is 0 because the shared scenario base runs in `Encina.IntegrationTests`, not in the project the contract classifier counts. |
| `MessagingSchemaAdministrationMongoDB.cs` | 70 | 40 | 0 | 80 | Spec building is covered by `MessagingSchemaMongoDbTests`; guard by `MessagingSchemaAdministrationGuardTests`; listing and creation run in the MongoDB integration class; contract 0 as above. |
| `MongoDbIndexCreator.cs` (edited) | unchanged | unchanged | unchanged | unchanged | The describe method is reached by `MessagingSchemaMongoDbTests` and the MongoDB integration class; the existing targets stay and are not lowered. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
CONTEXT: Encina, issue #2609, plan phase 5, choices 2, 7, 10, 11; phases 2 and 4a to 4c merged. One provider package per PR.
TASK: Implement IMessagingSchemaAdministration for one provider package and register it keyed under EncinaAdministrationKey inside AddForEncinaCommands, with integration, guard and DI tests.
KEY RULES: provider coherence (the shared scenario base proves identical behavior); asynchronous database calls with a CancellationToken; shared [Collection] fixtures, never IClassFixture; an unkeyed resolve fails; at most 15 files and 1500 lines.
REFERENCE FILES: src/Encina.MongoDB/MongoDbIndexCreator.cs; src/Encina.EntityFrameworkCore/Outbox/OutboxMessageConfiguration.cs; tests/Encina.IntegrationTests/Infrastructure/EntityFrameworkCore/Collections.cs.
```

</details>

### Phase 3a: Commands and `db script` (PR 3a)

> **Size**: 13 files (`Encina.Messaging.csproj`, 4 sources, registration edit, PublicAPI, manifest, `EncinaEventIdAllocationTests.cs` edit, 3 test classes, changelog), about 850 lines.

<details>
<summary><strong>Tasks</strong></summary>

1. `Encina.Messaging.csproj`: reference `Encina.Cli.Abstractions` (if the #2610 plan landed first it already exists), and `InternalsVisibleTo` for `Encina.UnitTests`, `Encina.GuardTests` and `Encina.ContractTests` (the commands are `internal sealed`; the test projects reach the new reference through their existing reference to `Encina.Messaging`, so no test csproj is edited). `Cli/DbScriptCommand.cs` (document `schema.sql` or `schema.json` with media type, never a row), `Cli/SchemaCliDescriptors.cs` (internal; `Module = "Encina.Messaging"`, `Category = CommandCategories.Schema`, tenancy factory of choice 6, closed `Permission` per command from choice 13: `encina.messaging.schema.script`, `.apply` and `.verify`; `db script` takes three parameters: `--format` (`sql` default or `json`; MongoDB is always `json`), `--pattern` (repeatable; outbox, inbox, saga, scheduling, dead letter under Dilemma D1) and `--schema` (the SQL schema name, validated by `SqlIdentifierValidator`)), `Cli/SchemaCliErrors.cs`, `Diagnostics/SchemaCliLogMessages.cs` (70200 to 70209), registration in `AddEncinaMessaging`, `PublicAPI.Unshipped.txt`, manifest, `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs` (`AssemblyRanges`: `Encina.Messaging` also maps `CliSchema`), tests `DbScriptCommandTests.cs`, `tests/Encina.GuardTests/Messaging/Cli/SchemaCliGuardTests.cs`, `tests/Encina.ContractTests/Messaging/Cli/SchemaCommandContractTests.cs` (`ValidateOnBuild` and `ValidateScopes`). Changelog fragment.

| File | unit | guard | contract | Justification |
|------|------|-------|----------|---------------|
| `Cli/DbScriptCommand.cs` | 90 | 25 | 40 | Document building and unavailable branch; guard by `SchemaCliGuardTests`. |
| `Cli/SchemaCliDescriptors.cs` | 90 | 20 | 40 | Factories with and without multi-tenancy; guard by `SchemaCliGuardTests`. |
| `Cli/SchemaCliErrors.cs` | 90 | 30 | 0 | Internal factories; guard by `SchemaCliGuardTests` (blank values). |
| `Diagnostics/SchemaCliLogMessages.cs` | 70 | 20 | 0 | Source-generated; guard by `SchemaCliGuardTests` (null logger). |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3a</strong></summary>

```text
CONTEXT: Encina, issue #2609, plan phase 3a, choices 6, 9; #2983 phases 1 and 2 merged.
TASK: Add the Encina.Messaging command infrastructure and db script.
KEY RULES: only enabled patterns appear; the document is free text, printed by the host verbatim; error codes only; at most 15 files.
REFERENCE FILES: the #2983 plan section "The shared command contract"; src/Encina.Messaging/MessagingServiceCollectionExtensions.cs.
```

</details>

### Phase 3b: `db verify` (PR 3b)

> **Size**: 8 files, about 450 lines.

<details>
<summary><strong>Tasks</strong></summary>

1. `Cli/DbVerifyCommand.cs` (rows per `SchemaFinding`; status `Failed` when any exist, so exit 1; unavailable branch), descriptor edit, registration, manifest, `DbVerifyCommandTests.cs`, guard and contract extended. Changelog fragment.

| File | unit | guard | contract | Justification |
|------|------|-------|----------|---------------|
| `Cli/DbVerifyCommand.cs` | 90 | 25 | 40 | Clean, drift and unavailable cases; guard by `SchemaCliGuardTests`. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3b</strong></summary>

```text
CONTEXT: Encina, issue #2609, plan phase 3b; PR 3a merged.
TASK: Add db verify returning findings as rows with status Failed.
KEY RULES: findings carry object and kind only; the command is read-only.
REFERENCE FILES: the phase 3a files; the #2983 plan, CommandOutputStatus.
```

</details>

### Phase 3c: `db apply` (PR 3c)

> **Size**: 9 files, about 600 lines.

<details>
<summary><strong>Tasks</strong></summary>

1. `Cli/DbApplyCommand.cs` (`PlanAsync` lists objects with actions `create`, `exists`, `differs`; `AffectedIds` are object names; `ExecuteAsync` re-reads and returns `cli.schema.plan_stale` when the objects to create changed; `differs` yields status `Partial`), descriptor and error edits, registration, manifest, `DbApplyCommandTests.cs`, guard and contract extended. Changelog fragment.

| File | unit | guard | contract | Justification |
|------|------|-------|----------|---------------|
| `Cli/DbApplyCommand.cs` | 90 | 25 | 40 | Plan, execute, stale plan, differs, unavailable; guard by `SchemaCliGuardTests`. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3c</strong></summary>

```text
CONTEXT: Encina, issue #2609, plan phase 3c, choice 4; PR 3b merged; #2983 phase 7c is needed to run.
TASK: Add db apply (dry-run by the host, confirmation bound to the plan).
KEY RULES: create missing objects only; never alter or drop; PlanAsync writes nothing; names, not data, in the plan.
REFERENCE FILES: the phase 3a files; the #2983 plan, choices 5 and 6.
```

</details>

### Phase 6: Documentation (PR 6)

> **Size**: about 7 files, about 500 lines.

<details>
<summary><strong>Tasks</strong></summary>

1. Through `docs-writer`: `docs/features/cli-database-schema-commands.md`, `src/Encina.Messaging/README.md`, `docs/INVENTORY.md` (the README of `Encina.Messaging.Schema` is created in PR 4a).
2. Load and benchmark justification `.md` files (one-shot operator commands). Verify the build with zero warnings and every flag at its target.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 6</strong></summary>

```text
CONTEXT: Encina, issue #2609, plan phase 6; the other PRs merged.
TASK: Document the schema commands for operators.
KEY RULES: one Diataxis quadrant per page; identifiers verified in src/; no hand-typed coverage figures.
REFERENCE FILES: this plan; ADR-058; .claude/skills/encina-docs/SKILL.md.
```

</details>

---

## Research

### Standards and specifications

| Standard | Relevance |
|----------|-----------|
| SQL Server, PostgreSQL, MySQL `INFORMATION_SCHEMA` catalogs | Introspection for `verify` |
| `sp_getapplock`, `pg_advisory_lock`, `GET_LOCK` | Native locks for `apply` |
| MongoDB `listCollections`, `listIndexes`, `createIndex` | MongoDB script, verify, apply |
| ADR-058 D21, ADR-054, ADR-062 | Administration interfaces; telemetry tags; error categories |

### Existing infrastructure to leverage

| Component | Location | Use |
|-----------|----------|-----|
| Loose scripts `Scripts/*.sql` | `src/Encina.{ADO,Dapper}.*/Scripts/` | Parity oracle |
| `SchemaScripts` integration tests | `tests/Encina.IntegrationTests/SchemaScripts/` | Template for dialect tests |
| `MongoDbIndexCreator`, `EncinaMongoDbOptions.Collections` | `src/Encina.MongoDB/` | MongoDB |
| `SqlIdentifierValidator` | `src/Encina.Messaging/` | Table names |
| Collection fixtures | `tests/Encina.IntegrationTests/{ADO,Dapper}/Collections.cs`, `Infrastructure/EntityFrameworkCore/Collections.cs`, `Infrastructure/MongoDB/` | Provider tests |
| Command contract and host | #2983 plan (merged; its Dilemmas pending) | Registration, gates, audit |

### Event ID allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` (`CliSchema`, new) | 70200-70224 | Registered in phase 1; ids packed from 70200 |
| `Encina.Messaging.Schema` (`CliSchemaSql`, new) | 70225-70249 | Registered in phase 1; ids packed from 70225 |

### Estimated file count

| Category | Files |
|----------|-------|
| Production source, new | 24 |
| Production source, edited (registrations, csproj, `MongoDbIndexCreator`) | 18 |
| PublicAPI, manifests, solution | 30 |
| Tests | 38 |
| Documentation and changelog | 26 |

---

## Combined AI Agent Prompts

<details>
<summary><strong>All phases</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10, C# 14, nullable, pre-1.0, Either-based errors. Issue #2609 adds db script, db apply and db verify on the #2983 command contract for all 10 database provider variants.
IMPLEMENTATION OVERVIEW: 1 EventId ranges 70200-70249; 2 schema description, drift comparer, interface, fake; 4a to 4c the Encina.Messaging.Schema package with three dialects; 5a to 5h provider implementations; 3a to 3c the commands; 6 documentation.
KEY PATTERNS: apply the maintainer's answers first; one provider-neutral description rendered per dialect; create missing objects only; asynchronous database calls with a CancellationToken; table names validated; findings carry names, never data; provider coherence proven by one shared contract base; each PR at most 15 files and 1500 lines with its own tests; PublicAPI, manifests and changelog through mechanical-fixer, documentation through docs-writer.
REFERENCE FILES: docs/plans/cli-database-schema-commands-implementation-plan-2609.md; docs/architecture/adr/058-encina-cli-command-architecture.md; src/Encina.*.*/Scripts/; src/Encina.MongoDB/MongoDbIndexCreator.cs.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | Schema reads must be fresh. |
| 2 | OpenTelemetry | ✅ | The #2983 host owns span `encina.cli.command` and counter `encina.cli.command.executions`; the placeholder attribute `db.system` is set on the span by `SqlSchemaAdministration` through the active activity; the tenant tag only when multi-tenancy is enabled (ADR-054 D4). |
| 3 | Structured Logging | ✅ | `SchemaCliLogMessages` (70200 onward) and `SchemaSqlLogMessages` (70225 onward); object names and codes only. |
| 4 | Health Checks | ❌ N/A | `verify` is a command, not a probe; the existing messaging health checks are unchanged. |
| 5 | Validation | ✅ | Table names validated with `SqlIdentifierValidator`; arguments validated by the host. |
| 6 | Resilience | ✅ | Connection failures return `cli.schema.connection_failed`; no retry (a DDL retry is the operator's choice); command timeouts via the host's cancellation token. |
| 7 | Distributed Locks | ✅ | Database-native lock for `apply` (Dilemma D5). |
| 8 | Transactions | ✅ | One transaction per apply where the dialect allows it (SQL Server and PostgreSQL DDL; MySQL DDL auto-commits, so no atomicity is claimed there). |
| 9 | Idempotency | ✅ | `apply` is idempotent (create missing only; second run reports `exists`). |
| 10 | Multi-Tenancy | ✅ | Dilemma D6; reserved tenant `default` refused by the host. |
| 11 | Module Isolation | ✅ | Only enabled patterns appear; the per-module schema concept of `src/Encina/Modules/Isolation/` is out of scope. |
| 12 | Audit Trail | ✅ | Host-written write-ahead operation audit for `apply`; `script` and `verify` read no personal data. |

---

## Prerequisites & Dependencies

| Item | State | Effect |
|------|-------|--------|
| #2605 and ADR-058 | Closed, accepted | Architecture |
| #2983 | Open; plan merged, its Dilemmas pending | Phases 1 and 2 gate phases 3a to 3c **and** phase 5 (the provider registration uses its API); phases 7a and 7c gate running; phases 1, 2 and 4 do not need it |
| #2610 plan | Batch sibling | Both plans edit `Encina.Messaging.csproj` (reference to `Encina.Cli.Abstractions`), `MessagingServiceCollectionExtensions.cs`, `EventIdRanges.cs`, `EncinaEventIdAllocationTests.cs` and each provider's `ServiceCollectionExtensions.cs`/csproj; whichever lands second does not re-add the reference |
| Merge order of the first PR of the five CLI plans (all edit `EventIdRanges.cs`, the `Encina` PublicAPI file, `EncinaEventIdAllocationTests.cs` and `eventid-block-registry.md`) | #2608, #2609, #2610, #2611, #2612 | The order of their slots (70150, 70200, 70250, 70300, 70350), so the registry stays packed; each later PR rebases on the earlier one's lines |
| #718 | Open | Changes ADO outbox tables; the description is re-read at brief time |
| #719 | Closed | Settled |
| #2610 plan | Batch sibling | Shares `EncinaAdministrationKey` and the lock question |
| #3420 | Open | `FailedPrecondition` not used until it lands |

**Risks**: the description drifts from the stores' SQL (the parity test against the scripts guards it); MySQL DDL is not transactional; a customized EF mapping is invisible to the description; test DDL in `tests/Encina.TestInfrastructure/Schemas/` stays duplicated until the follow-up.

## Next Steps

1. The maintainer answers the Dilemmas (choices 1 to 8) when work starts.
2. Re-check the EventId claims before phase 1.
3. The follow-up issue #4992 removes the duplicated DDL of the test infrastructure.

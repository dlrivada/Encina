# Implementation Plan: `Encina.Cli` compliance commands (`gdpr export`, `gdpr erase`, `compliance ropa`, `breach timeline`, `aiact inventory`)

> **Issue**: [#2612](https://github.com/dlrivada/Encina/issues/2612) (parent EPIC [#2614](https://github.com/dlrivada/Encina/issues/2614))
> **Type**: Feature
> **Complexity**: High (7 PRs, no new package)
> **Estimated Scope**: about 4,300 changed lines (about 1,600 production, 2,700 tests and docs)
> **Decided by**: [ADR-058](../architecture/adr/058-encina-cli-command-architecture.md) (D2, D7, D8, D10, D13 to D19, D32)
> **Depends on**: #2983 (command host and contract; its plan is pending, cited here as "the #2983 contract")
> **Related**: #3112 plan (compliance dry-run, shares the in-app host), #2407 (erasure completion), #2847 (audit erasure recording), #3397 (history queries answer "not available"), #2972 (administration surface)
> **Code read**: `origin/main` at `87acef00d`

---

## Summary

Five operator commands for the SPEC-002 reference scenario (a psychology practice in Spain that handles health data), contributed by the compliance module that owns each building block:

| Command | `CommandName` segments | Contract interface | Owning package | Building block |
|---|---|---|---|---|
| `encina gdpr export <subject>` | `["gdpr","export"]` | `IEncinaQueryCommand`, `ReadsPersonalData` | `Encina.Compliance.DataSubjectRights` | `IDSRService.HandleAccessAsync`, `IDataPortabilityExporter.ExportAsync` |
| `encina gdpr erase <subject>` | `["gdpr","erase"]` | `IEncinaMutatingCommand`, `Irreversible`, `ReadsPersonalData` | `Encina.Compliance.DataSubjectRights` | `IDSRService.HandleErasureAsync` |
| `encina compliance ropa` | `["compliance","ropa"]` | `IEncinaQueryCommand` | `Encina.Compliance.GDPR` | `IProcessingActivityRegistry`, `IRoPAExporter` |
| `encina breach timeline` | `["breach","timeline"]` | `IEncinaQueryCommand` | `Encina.Compliance.BreachNotification` | `IBreachNotificationService` |
| `encina aiact inventory` | `["aiact","inventory"]` | `IEncinaQueryCommand` | `Encina.Compliance.AIAct` | `IAISystemRegistry.GetAllSystemsAsync` |

The issue body writes names as `("export", "gdpr")`; the #2983 contract (`CommandName(IReadOnlyList<string> Segments)`, group first) is used here, as the #2983 plan owns the shape.

None of the contract types exist in `src/` today (`Encina.Cli` has only `new`, `generate` and `add`). Everything below follows the **recommended** options of the #2983 plan and changes with the maintainer's answers.

**Provider category**: none for the commands; the 10-provider database rule applies to the compliance modules' own stores (they already implement it), not to the commands. Event sourcing follows its own category (Marten on PostgreSQL). **Affected packages**: `Encina.Compliance.DataSubjectRights`, `Encina.Compliance.GDPR`, `Encina.Compliance.BreachNotification`, `Encina.Compliance.AIAct` (each gains a reference to `Encina.Cli.Abstractions`), `Encina` (EventId ranges, PublicAPI).

### What the code says today (verified on `origin/main`)

| Fact | Where | Consequence for the plan |
|---|---|---|
| The default `IDataErasureStrategy` is `HardDeleteErasureStrategy` (`TryAddSingleton`) | `src/Encina.Compliance.DataSubjectRights/ServiceCollectionExtensions.cs:102-103` | Crypto-shredding is not the default |
| `AddEncinaMartenGdpr` registers `CryptoShredRoutingErasureStrategy` (scoped): locations from `MartenEventPersonalDataLocator` go to `CryptoShredErasureStrategy`, everything else to the previously registered strategy, or fails with `crypto.erasure_strategy_missing` | `src/Encina.Marten.GDPR/ServiceCollectionExtensions.cs:152`, `Erasure/CryptoShredRoutingErasureStrategy.cs:30` | Option (a) of Dilemma D1 already reaches crypto-shredding for Marten data |
| `HandleErasureAsync(ErasureRequest)` takes no request id and no actor; `ErasureRequest(SubjectId, Reason, Scope?)` | `Abstractions/IDSRService.cs:207`, `Requests/` | Linking to a request record needs #2407 (it adds the real request id) |
| The DSR service does not call `IOperationAuditStore` or `IReadAuditStore` | `grep` in `src/Encina.Compliance.DataSubjectRights`: no hits | The host's audit (ADR-058 D15, D19) is the only audit of these commands |
| `GetBreachHistoryAsync` always returns `Left` `breach.event_history_unavailable` | `DefaultBreachNotificationService.cs:499-509` | Dilemma D4 option (a) cannot work on `main`; #3397 decides how history is read back |
| `GetApproachingDeadlineBreachesAsync` returns breaches not yet reported with `DeadlineUtc <= now + 24h`, including overdue ones | `DefaultBreachNotificationService.cs:474-489` | A usable overview exists today |
| `JsonRoPAExporter` and `CsvRoPAExporter` are registered as concrete singletons, not as `IRoPAExporter`; `RoPAExportMetadata` starts with `ControllerName` and `ControllerEmail` and no options class holds them | `Compliance.GDPR/ServiceCollectionExtensions.cs:90-91`, `Export/RoPAExportMetadata.cs:14` | Registration edit and Dilemma D6 |
| `GDPRAutoRegistrationHostedService` and `AIActAutoRegistrationHostedService` fill their in-memory registries only in `StartAsync`; command mode never calls `StartAsync` | `GDPRAutoRegistrationHostedService.cs`, `AIActAutoRegistrationHostedService.cs` | The #2983 contract marks them `IEncinaCommandInitializer` (keys `gdpr.processing-activities`, `aiact.systems`) and `RequiredInitializers` lists the key, so no command prints an empty registry |
| `PersonalDataLocation.CurrentValue` may hold the raw personal value | `Model/PersonalDataLocation.cs:18` | An export holds personal data: it is a `Sensitive` document |
| Tenant: `SubmitRequestAsync` takes `tenantId`; other DSR members read the ambient `IRequestContext.TenantId`; `DataSubjectRightsOptions.RequireTenantContext` | `DefaultDSRService.cs:137` | Commands run in the tenant context the host opens |

### Rules already settled (not asked again)

| Rule | Source |
|---|---|
| In-app execution as a child process in command mode; module contributes commands from its own `AddEncina*`; only registered modules contribute | ADR-058 D2, D7, D8 |
| Mutating commands: dry-run by default, explicit confirmation | ADR-058 D10 |
| Fail closed on missing tenant or principal; opt-out explicit and logged | ADR-058 D13, `AGENTS.md` section 3 |
| Mutating executions in `IOperationAuditStore`, written ahead and awaited; reads of personal data in `IReadAuditStore` when read audit is enabled | ADR-058 D15 to D19 |
| Error rendering: code only, never `EncinaError.Message` | `AGENTS.md` section 3 |
| `AllowRemote` defaults to false | maintainer decision D7 on #2972 |
| In 1.0 | ADR-058 D32, SPEC-000 REQ-030 |

### Error codes (all new, `ErrorCategory` per ADR-062)

| Code | Category | When |
|---|---|---|
| `cli.compliance.subject_required` | `Validation` | Blank or malformed subject id |
| `cli.compliance.erasure_reason_invalid` | `Validation` | `--erasure-reason` is not a known `ErasureReason` |
| `cli.compliance.request_not_found` | `NotFound` | Dilemma D2 option (a): no request with that id |
| `cli.compliance.request_not_verified` | `Conflict` | The request exists but identity is not verified or it is in a closed state (no `FailedPrecondition` before #3420, ADR-062) |
| `cli.compliance.erasure_partial` | `Internal` | Fields failed while others were erased (rows printed, status `Partial`) |
| `cli.compliance.export_unavailable` | `Internal` | The portability exporter returned `Left` |
| `cli.compliance.registry_unavailable` | `Internal` | The processing-activity or AI-system registry returned `Left` |

Codes of the modules (`dsr.*`, `breach.*`, `crypto.*`) pass through unchanged; a `Left` is rendered by the host as its code.

---

## Design Choices

Choices 1 to 8 are Dilemmas (1 to 5 are the issue's D1 to D5, with the same numbers; 6 to 8 are raised by this plan). Choices 9 to 11 are Settled or Trivial. The phases are written for the recommended options. Every Dilemma is answered by the maintainer when work starts.

<details>
<summary><strong>1. (D1) Which path `gdpr erase` takes</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `IDSRService.HandleErasureAsync` with the application's registered strategy** | Respects exemptions and retention; with `AddEncinaMartenGdpr` the routing strategy already crypto-shreds Marten locations | The default strategy is a hard delete; crypto-shredding depends on configuration |
| B) `ISubjectKeyProvider.DeleteSubjectKeysAsync` directly | Exactly crypto-shredding | Skips exemptions and non-Marten data; the DSR package cannot reference `Encina.Marten.GDPR` (the reverse reference exists), so the command would live in the Marten package |
| C) DSR path and then key deletion in one command | Widest coverage | Partial-failure handling; the strategy already shreds, so the second step repeats it |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins when the application registers `AddEncinaMartenGdpr` (the reference application does): the routing strategy already sends event data to `CryptoShredErasureStrategy` and the rest to the registered strategy. B wins for an application whose only personal data is in event streams and which must skip DSR exemptions. C wins when the strategy cannot be changed. Under A, `PlanAsync` and the documentation state which strategy is active.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. (D2) Whether `export` and `erase` create and advance a data subject request record</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Require an existing request id with verified identity; the command calls `StartProcessingAsync`, the handler and `CompleteRequestAsync`** | Full evidence for the data protection officer; identity verification stays a separate human step | Today the handler cannot be linked to the id (`ErasureRequest` has none; #2407 adds it), so the link is by sequence only |
| B) The command submits, verifies and completes the request itself | One step | Verification rests on the operator |
| C) Call the handlers with no request record | Smallest | Only operation and read audit remain; no deadline evidence |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins for a data protection officer's workflow; B wins when requests arrive by phone and the operator is the verifier; C wins for a development database. Under A the commands take `--request <id>` (parameter type `Identifier`); `PlanAsync` reads the request (`GetRequestAsync`) and returns `cli.compliance.request_not_found` or `cli.compliance.request_not_verified`.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. (D3) How `gdpr export` delivers the data</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A `CommandDocument` marked `Sensitive`; the #2983 host writes it only to `--out` (create-new, owner-only) and returns counts and the location** | No personal data on the terminal; fits the contract | `--out` becomes mandatory (`cli.document.sensitive_requires_file`) |
| B) Print to standard output | Scriptable | Data in CI logs and shell history; changes the contract rule |
| C) An application-registered export destination | Best custody | One more abstraction to design and test |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins when exports are handed over on a file. B wins for a throwaway development store. C wins when custody (a vault, a secure share) is a legal requirement. The command uses `IDataPortabilityExporter.ExportAsync` (`ExportedData.Content` bytes); the `CommandDocument.Content` is a string, so only text formats are offered (the plan lists the formats of `ExportFormat` at brief time and refuses a binary one with `cli.arguments.invalid`).

**Class:** Dilemma

</details>

<details>
<summary><strong>4. (D4) What `breach timeline` shows</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| A) History of one breach id (`GetBreachHistoryAsync`) | Detail for one incident | Returns `Left` `breach.event_history_unavailable` on `main`; works only after #3397 |
| **B) Breaches approaching or past the 72-hour deadline (`GetApproachingDeadlineBreachesAsync`)** | Works today; an overview without arguments; deadline hours from `BreachReadModel.DeadlineUtc` | No per-incident detail |
| C) Both, the id being optional | Covers both | The id path is dead until #3397 |

### Chosen Option: **B (recommended, pending the maintainer)**

### Rationale

- B wins until history can be read; A or C win once #3397 lands (a follow-up then adds the optional id). Rows carry breach id, status, severity, `DetectedAtUtc`, `DeadlineUtc`, remaining hours and overdue flag; never `Nature`, `Description`, `AssessmentSummary` or `ContainmentMeasures` (free text that may hold personal data).

**Class:** Dilemma

</details>

<details>
<summary><strong>5. (D5) Output of `compliance ropa`</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| A) The common rows output only | One behaviour for all commands | Not a document for a supervisory authority |
| B) The `IRoPAExporter` document (JSON or CSV) only | Hand-over ready | No quick on-screen view |
| **C) Rows by default; `--document json\|csv` adds the exporter's document (not `Sensitive`: a record of processing holds categories, not subject data)** | Both uses | One more parameter; exporters need a keyed registration |

### Chosen Option: **C (recommended, pending the maintainer)**

### Rationale

- A wins for an interactive check, B for a scheduled hand-over, C when the same operator does both. With C, `AddEncinaGDPR` also registers `IRoPAExporter` keyed by `json` and `csv` (today only the concrete classes are registered).

**Class:** Dilemma

</details>

<details>
<summary><strong>6. (D6) Where the RoPA export metadata comes from</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A new `GDPROptions.Controller` section (name, email, DPO) read by the command** | Configured once with the application; no personal contact data in shell history | New public options; a secret-free options class |
| B) Command arguments (`--controller-name`, `--controller-email`) | No new options | Typed on every call; email in shell history |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins for a fixed controller; B wins when one tool serves several controllers. No options class holds `ControllerName` today (`RoPAExportMetadata.cs:14`).

**Class:** Dilemma

</details>

<details>
<summary><strong>7. (D7) Tenancy of `compliance ropa` and `aiact inventory`</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `CommandTenancy.None`** | Both registries are application-wide (no `TenantId` on `ProcessingActivity` or `AISystemRegistration`) | The "fail closed on missing tenant" rule applies to nothing |
| B) `Tenant` | Uniform with the other three commands | `--tenant` required for data that is not tenant-scoped |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins while the models carry no tenant; B wins when #845 (AI Act multi-tenancy) adds tenant scoping to the registry. `gdpr export`, `gdpr erase` and `breach timeline` are `Tenant` (breach read models carry `TenantId`, DSR uses the ambient tenant).

**Class:** Dilemma

</details>

<details>
<summary><strong>8. (D8) `gdpr erase` and `gdpr export` when no `IDistributedLockProvider` is registered</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| A) Refuse (fail closed) | No two operators erase the same subject at once | Forces a lock provider for a single-node practice |
| **B) Proceed without a lock** | Erasure is idempotent (`CryptoShredErasureStrategy` is subject-wide and idempotent; a hard delete of absent rows changes nothing) | Two concurrent runs both write audit entries |

### Chosen Option: **B (recommended, pending the maintainer)**

### Rationale

- A wins when several operators and nodes are normal; B wins for a small practice and keeps pay-for-what-you-use (`AGENTS.md` section 1). With a provider registered, both commands take the lock `gdpr:{tenant}:{subject}`.

**Class:** Dilemma

</details>

<details>
<summary><strong>9. Where the five commands live and register</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Each in its owning compliance package, registered inside its `AddEncina*` method** | Only registered modules contribute commands; no extra package | Each package references `Encina.Cli.Abstractions` |
| B) One central package referencing every compliance module | One place | A host that uses one module pulls all five |

### Chosen Option: **A**

### Rationale

- Only A satisfies "only registered modules contribute" (ADR-058 D8).

**Class:** Settled
**Settled by:** ADR-058 D7 and D8; `AGENTS.md` section 1 (every feature opt-in)

</details>

<details>
<summary><strong>10. EventId placement</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Four ranges inside the slot 70350-70399 of the Testing and tooling area, one per package** | Free packed slot after the claims of #441, #445 and #2983 (70100-70149) and the plans of #2608 to #2611 in this batch; the allocation test maps one range per assembly | Four registrations |
| B) The compliance packages' existing pre-zone ranges (8300-8349, 8100-8199, 8700-8799, 9500-9599) | No new range | They are being migrated (#4007); adding to them contradicts the plan |

### Chosen Option: **A**

### Rationale

- `CliComplianceDSR` 70350-70364, `CliComplianceGDPR` 70365-70374, `CliComplianceBreach` 70375-70384, `CliComplianceAIAct` 70385-70394 (70395-70399 stays free). The #2608 plan holds 70150-70199, #2609 70200-70249, #2610 70250-70299, #2611 70300-70349. Re-check `docs/plans` and the open `docs/plan-*` heads before phase 1.

**Class:** Trivial
**Settled by:** `AGENTS.md` section 7 (new blocks only in the 10000+ zone, packed)

</details>

<details>
<summary><strong>11. `gdpr erase` is dry-run by default and irreversible</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Descriptor `Irreversible = true`; `PlanAsync` lists the fields and counts; execution only after the host's confirmation** | Matches D10 | The plan needs the locator, not the values |
| B) Execute directly with a flag | Less code | Contradicts D10 |

### Chosen Option: **A**

### Rationale

- Only A complies. The confirmation mechanism itself (typing the subject id, `--confirm <digest>`) is the #2983 plan's choice 6; this plan only sets `CommandPlan.ConfirmationSubject` to the subject id.

**Class:** Settled
**Settled by:** ADR-058 D10; issue #2612 ("`--dry-run` by default, explicit confirmation")

</details>

---

## Implementation Phases

Seven pull requests, in order: 1, 2, 3, 4, 5, 6, 7. Each builds and passes alone and needs the #2983 phases 1 and 2 (contract and registration) merged first; running them needs #2983 phases 7a (queries) and 7c (mutations). A flag not listed is 0 only for a file the `--check-zeros --enforce` classifier does not count for that flag. Every new project reference adds the package to the test projects that already reference it.

### Phase 1: EventId ranges (PR 1)

> **Size**: 5 files, about 120 lines.

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina/Diagnostics/EventIdRanges.cs`: the four ranges of choice 10 (`public static readonly (int Min, int Max) CliComplianceDSR = (70350, 70364);` and the others).
2. `src/Encina/PublicAPI.Unshipped.txt` (four fields), `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs` (`AssemblyRanges`: the four assemblies), `docs/engineering/eventid-block-registry.md` (rows, through `docs-writer`).
3. No new file needs a per-file target; `EventIdRanges.cs` keeps its entry in `.github/coverage-manifest/Encina.json`. The registry-agreement and allocation tests run in `Encina.UnitTests`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina (.NET 10, C# 14), issue #2612, plan docs/plans/cli-compliance-commands-implementation-plan-2612.md, choice 10.
TASK: Register the four CliCompliance* EventId ranges (AGENTS.md section 7 workflow) and nothing else.
KEY RULES: re-check docs/plans and open docs/plan-* heads for claims in 70350-70399 first; PublicAPI and registry rows through mechanical-fixer and docs-writer; run the architecture and registry-agreement tests.
REFERENCE FILES: src/Encina/Diagnostics/EventIdRanges.cs; docs/engineering/eventid-block-registry.md; tests/Encina.UnitTests/Testing/Architecture/EventIdRegistryAgreementTests.cs.
```

</details>

### Phase 2: `gdpr export` and `gdpr erase` (PR 2)

> **Size**: 14 files, about 1,300 lines.

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.Compliance.DataSubjectRights/Encina.Compliance.DataSubjectRights.csproj`: reference `Encina.Cli.Abstractions`.
2. `Cli/GdprExportCommand.cs` (`IEncinaQueryCommand`; `ExecuteAsync` reads the request (choice 2), calls `HandleAccessAsync` and `IDataPortabilityExporter.ExportAsync`, returns rows (counts per category) and one `Sensitive` `CommandDocument`), `Cli/GdprEraseCommand.cs` (`IEncinaMutatingCommand`; `PlanAsync` uses `IPersonalDataLocator` for field identifiers and counts, never values; `ExecuteAsync(invocation, plan, ct)` calls `StartProcessingAsync`, `HandleErasureAsync`, `CompleteRequestAsync`; `FieldsFailed > 0` returns status `Partial` with `cli.compliance.erasure_partial` in the rows), `Cli/DsrCliDescriptors.cs` (internal: the two `CommandDescriptor` values, `Permission` from the module's options, `Tenancy = Tenant`, `Category = CommandCategories.Compliance`, `Irreversible` and `ReadsPersonalData`), `Cli/DsrCliErrors.cs` (internal factories for the codes of this plan), `Diagnostics/DsrCliLogMessages.cs` (`[LoggerMessage]`, 70350 to 70354: started, finished with counts, export produced, request refused by code, lock unavailable).
3. `ServiceCollectionExtensions.cs` (`AddEncinaDataSubjectRights`): `services.AddEncinaCommand<GdprExportCommand>(descriptor)` and the erase twin; options edit for the two permissions (choice of the closed permission names is made when the #2983 contract is answered).
4. `PublicAPI.Unshipped.txt` (options members only; the commands are `internal sealed`), manifest `.github/coverage-manifest/Encina.Compliance.DataSubjectRights.json`, project references in `Encina.UnitTests`, `Encina.GuardTests`, `Encina.ContractTests`.
5. Tests: `tests/Encina.UnitTests/Compliance/DataSubjectRights/Cli/GdprExportCommandTests.cs`, `GdprEraseCommandTests.cs` (NSubstitute `IDSRService`; plan lists no values; partial status; request states), `tests/Encina.GuardTests/Compliance/DataSubjectRights/DsrCliGuardTests.cs`, `tests/Encina.ContractTests/Compliance/DataSubjectRights/DsrCommandContractTests.cs` (registration with `EnableEncinaCommands`, `ValidateOnBuild` and `ValidateScopes`; descriptor `Irreversible`/`ReadsPersonalData`). Changelog fragment `changelog.d/2612-gdpr-cli-commands.added.md`.

| File | unit | guard | contract | Justification |
|------|------|-------|----------|---------------|
| `Cli/GdprExportCommand.cs` | 90 | 25 | 40 | Branches are request states and exporter results; guard tests (`DsrCliGuardTests`) pass null invocation and token; contract test runs it as a module author's command. |
| `Cli/GdprEraseCommand.cs` | 90 | 25 | 40 | Plan, execute, partial and refused cases; same guard class. |
| `Cli/DsrCliDescriptors.cs` | 90 | 20 | 40 | Pure factories; `DsrCommandContractTests` builds the descriptors; guard test passes null options. |
| `Cli/DsrCliErrors.cs` | 90 | 30 | 0 | Internal factories with no interface; guard tests pass blank values; no non-BCL interface implemented. |
| `Diagnostics/DsrCliLogMessages.cs` | 70 | 20 | 0 | Source-generated bodies; unit tests assert EventIds with a fake logger; guard tests pass null loggers. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Encina, issue #2612, plan phase 2, choices 1, 2, 3, 8, 9, 11; #2983 contract (pending) phases 1 and 2 merged; phase 1 merged.
TASK: Add gdpr export and gdpr erase to Encina.Compliance.DataSubjectRights with unit, guard and contract tests.
KEY RULES: Either everywhere; error code only in rows and logs; an export is a Sensitive CommandDocument; PlanAsync reads field identifiers, never values; fail closed when tenant or request is missing; TimeProvider; CancellationToken; CRAP <= 10; at most 15 files and 1500 lines; PublicAPI and manifest through mechanical-fixer.
REFERENCE FILES: src/Encina.Compliance.DataSubjectRights/Abstractions/IDSRService.cs; Erasure/DefaultDataErasureExecutor.cs; Services/DefaultDSRService.cs; the #2983 plan section "The shared command contract".
```

</details>

### Phase 3: Erase and export on a real store (PR 3)

> **Size**: 6 files, about 650 lines. Tests only.

<details>
<summary><strong>Tasks</strong></summary>

1. `tests/Encina.IntegrationTests/Infrastructure/Marten/GDPR/GdprCommandsIntegrationTests.cs` (`[Collection(MartenCollection.Name)]`, the `MartenFixture` PostgreSQL container; template: `DSRIntegrationTests.cs` and its `StaticPersonalDataLocator`): erase a subject through `GdprEraseCommand` with `AddEncinaMartenGdpr` and assert the key is gone (`IsSubjectForgottenAsync`), the fields read back as forgotten and a second run changes nothing; export of a subject before erase and after.
2. `tests/Encina.PropertyTests/Compliance/DataSubjectRights/GdprEraseProperties.cs` (FsCheck: for any generated set of locations, after erase no location of the subject remains readable, and a second erase is a no-op).
3. Project references for the property and integration projects; changelog fragment not needed (tests only).

| File | integration | property | Justification |
|------|-------------|----------|---------------|
| `Cli/GdprEraseCommand.cs` (PR 2) | 70 | 40 | The Marten test drives `PlanAsync` and `ExecuteAsync` end to end; the property test covers the no-readable-data invariant through the same class. Targets are added to the manifest in this PR. |
| `Cli/GdprExportCommand.cs` (PR 2) | 70 | 0 | Integration drives export; there is no invariant worth a property test (named: `GdprCommandsIntegrationTests.Export_*`). |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: Encina, issue #2612, plan phase 3; PR 2 merged.
TASK: Prove gdpr erase and gdpr export against Marten on PostgreSQL (Testcontainers) and add the FsCheck invariant.
KEY RULES: shared [Collection] fixture, never IClassFixture; ClearAllDataAsync in InitializeAsync; tests execute real command code; Encina.Testing.Shouldly assertions.
REFERENCE FILES: tests/Encina.IntegrationTests/Infrastructure/Marten/GDPR/DSRIntegrationTests.cs; tests/Encina.IntegrationTests/Infrastructure/Marten/Fixtures/MartenFixture.cs.
```

</details>

### Phase 4: `compliance ropa` (PR 4)

> **Size**: 12 files, about 800 lines.

<details>
<summary><strong>Tasks</strong></summary>

1. `Encina.Compliance.GDPR.csproj` reference to `Encina.Cli.Abstractions`; `Cli/ComplianceRopaCommand.cs` (`IEncinaQueryCommand`; descriptor `RequiredInitializers = ["gdpr.processing-activities"]`, `Tenancy = None`; rows: activity id, name, lawful basis, retention days, recipient count; with `--document` the exporter output as a non-sensitive `CommandDocument`), `Cli/GdprCliDescriptors.cs`, `Cli/GdprCliErrors.cs`, `Diagnostics/GdprCliLogMessages.cs` (70365 to 70368).
2. `ServiceCollectionExtensions.cs` (`AddEncinaGDPR`): register the command, and `IRoPAExporter` keyed `json` and `csv` (choice 5), and `GDPROptions.Controller` (choice 6, `ControllerName`, `ControllerEmail`, DPO fields; plain strings, no secret).
3. `PublicAPI.Unshipped.txt`, manifest `Encina.Compliance.GDPR.json`, test project references.
4. Tests: `tests/Encina.UnitTests/Compliance/GDPR/Cli/ComplianceRopaCommandTests.cs` (empty registry returns rows empty with status `Ok`, a `Left` registry returns `cli.compliance.registry_unavailable`, document formats), `tests/Encina.GuardTests/Compliance/GDPR/GdprCliGuardTests.cs`, `tests/Encina.ContractTests/Compliance/GDPR/GdprCommandContractTests.cs` (keyed exporters resolve; `ValidateOnBuild`; initializer key present in the descriptor). Changelog fragment `changelog.d/2612-compliance-ropa-command.added.md`.

| File | unit | guard | contract | Justification |
|------|------|-------|----------|---------------|
| `Cli/ComplianceRopaCommand.cs` | 90 | 25 | 40 | Rows, document and registry error branches; guard tests in `GdprCliGuardTests`. |
| `Cli/GdprCliDescriptors.cs` | 90 | 20 | 40 | Pure factory; contract test builds it. |
| `Cli/GdprCliErrors.cs` | 90 | 30 | 0 | Internal factories, no interface. |
| `Diagnostics/GdprCliLogMessages.cs` | 70 | 20 | 0 | Source-generated; EventIds asserted. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: Encina, issue #2612, plan phase 4, choices 5, 6, 7; the #2983 initializer markers (phase 5c) merged.
TASK: Add compliance ropa to Encina.Compliance.GDPR with keyed exporters and the controller options.
KEY RULES: the command lists RequiredInitializers so the registry is never empty by accident; no free text of activities in logs; options class has no secret; CRAP <= 10; at most 15 files.
REFERENCE FILES: src/Encina.Compliance.GDPR/Export/*.cs; Abstractions/IProcessingActivityRegistry.cs; ServiceCollectionExtensions.cs.
```

</details>

### Phase 5: `breach timeline` (PR 5)

> **Size**: 10 files, about 650 lines.

<details>
<summary><strong>Tasks</strong></summary>

1. `Encina.Compliance.BreachNotification.csproj` reference; `Cli/BreachTimelineCommand.cs` (`Tenancy = Tenant`; rows per choice 4 with remaining hours computed from `TimeProvider`, `CommandOutputStatus.Failed` when any breach is overdue so a scheduled check exits 1), `Cli/BreachCliDescriptors.cs`, `Cli/BreachCliErrors.cs`, `Diagnostics/BreachCliLogMessages.cs` (70375 to 70377).
2. `ServiceCollectionExtensions.cs` (`AddEncinaBreachNotification`) registration; PublicAPI; manifest `Encina.Compliance.BreachNotification.json`; references.
3. Tests: `BreachTimelineCommandTests.cs` (overdue, approaching, none, `Left`; fake clock), `BreachCliGuardTests.cs`, `BreachCommandContractTests.cs`. Changelog fragment.

| File | unit | guard | contract | Justification |
|------|------|-------|----------|---------------|
| `Cli/BreachTimelineCommand.cs` | 90 | 25 | 40 | Deadline arithmetic and the failed-status rule are unit cases. |
| `Cli/BreachCliDescriptors.cs` | 90 | 20 | 40 | Pure factory. |
| `Cli/BreachCliErrors.cs` | 90 | 30 | 0 | Internal factories. |
| `Diagnostics/BreachCliLogMessages.cs` | 70 | 20 | 0 | Source-generated. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
CONTEXT: Encina, issue #2612, plan phase 5, choice 4, 7.
TASK: Add breach timeline to Encina.Compliance.BreachNotification.
KEY RULES: never print Nature, Description, AssessmentSummary or ContainmentMeasures; the 72-hour deadline is read from BreachReadModel.DeadlineUtc, not recomputed; TimeProvider for "now"; error codes only.
REFERENCE FILES: src/Encina.Compliance.BreachNotification/Services/DefaultBreachNotificationService.cs; ReadModels/BreachReadModel.cs.
```

</details>

### Phase 6: `aiact inventory` (PR 6)

> **Size**: 10 files, about 600 lines.

<details>
<summary><strong>Tasks</strong></summary>

1. `Encina.Compliance.AIAct.csproj` reference; `Cli/AiActInventoryCommand.cs` (`RequiredInitializers = ["aiact.systems"]`, `Tenancy = None`; rows: system id, name, category, risk level, registered at), `Cli/AiActCliDescriptors.cs`, `Cli/AiActCliErrors.cs`, `Diagnostics/AiActCliLogMessages.cs` (70385 to 70387); `AddEncinaAIAct` registration; PublicAPI; manifest `Encina.Compliance.AIAct.json`.
2. Tests: `AiActInventoryCommandTests.cs`, `AiActCliGuardTests.cs`, `AiActCommandContractTests.cs`. Changelog fragment.

| File | unit | guard | contract | Justification |
|------|------|-------|----------|---------------|
| `Cli/AiActInventoryCommand.cs` | 90 | 25 | 40 | Rows and registry error branches. |
| `Cli/AiActCliDescriptors.cs` | 90 | 20 | 40 | Pure factory. |
| `Cli/AiActCliErrors.cs` | 90 | 30 | 0 | Internal factories. |
| `Diagnostics/AiActCliLogMessages.cs` | 70 | 20 | 0 | Source-generated. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 6</strong></summary>

```text
CONTEXT: Encina, issue #2612, plan phase 6.
TASK: Add aiact inventory to Encina.Compliance.AIAct.
KEY RULES: list the initializer key; rows carry ids, enums and timestamps only (no Description); read-only.
REFERENCE FILES: src/Encina.Compliance.AIAct/Abstractions/IAISystemRegistry.cs; Model/AISystemRegistration.cs.
```

</details>

### Phase 7: Documentation (PR 7)

> **Size**: about 7 files, about 500 lines.

<details>
<summary><strong>Tasks</strong></summary>

1. Through `docs-writer`: `docs/features/cli-compliance-commands.md` (the five commands, the erase safety model, the active erasure strategy, export custody, exit codes), the four package READMEs, `docs/INVENTORY.md`.
2. Load and benchmark justification `.md` files (one-shot operator commands) in the test projects. Verify `dotnet build --configuration Release` with zero warnings and every flag at its target.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 7</strong></summary>

```text
CONTEXT: Encina, issue #2612, plan phase 7; PRs 1 to 6 merged.
TASK: Document the five compliance commands for operators and module authors.
KEY RULES: one Diataxis quadrant per page; identifiers verified in src/; no hand-typed coverage figures; never name the reference application's client.
REFERENCE FILES: this plan; ADR-058; .claude/skills/encina-docs/SKILL.md.
```

</details>

---

## Research

### Standards and specifications

| Standard | Relevance |
|----------|-----------|
| GDPR Art. 15 (access), 17 (erasure), 20 (portability) | `gdpr export`, `gdpr erase` |
| GDPR Art. 30 (record of processing) | `compliance ropa` |
| GDPR Art. 33 (72-hour notification) | `breach timeline` |
| GDPR Art. 5(1)(f), 32 | No subject data on the terminal; audit of access |
| EU AI Act (system inventory) | `aiact inventory` |
| SPEC-002 (regulatory readiness), SPEC-000 REQ-030 | Reference scenario; 1.0 scope |

### Existing infrastructure to leverage

| Component | Location | Use |
|-----------|----------|-----|
| `IDSRService`, `IDataPortabilityExporter`, `IDataErasureExecutor`, `IPersonalDataLocator` | `src/Encina.Compliance.DataSubjectRights/` | Export and erase |
| `CryptoShredRoutingErasureStrategy`, `ISubjectKeyProvider` | `src/Encina.Marten.GDPR/` | Crypto-shredding path |
| `IRoPAExporter`, `IProcessingActivityRegistry` | `src/Encina.Compliance.GDPR/` | RoPA |
| `IBreachNotificationService`, `BreachReadModel` | `src/Encina.Compliance.BreachNotification/` | Timeline |
| `IAISystemRegistry` | `src/Encina.Compliance.AIAct/` | Inventory |
| Command contract, host, audit | #2983 plan (pending) | Registration, gates, audit |
| `MartenFixture`, `DSRIntegrationTests` | `tests/Encina.IntegrationTests/Infrastructure/Marten/` | Integration template |

### Event ID allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Compliance.DataSubjectRights` (`CliComplianceDSR`) | 70350-70364 | Registered in phase 1 |
| `Encina.Compliance.GDPR` (`CliComplianceGDPR`) | 70365-70374 | Registered in phase 1 |
| `Encina.Compliance.BreachNotification` (`CliComplianceBreach`) | 70375-70384 | Registered in phase 1 |
| `Encina.Compliance.AIAct` (`CliComplianceAIAct`) | 70385-70394 | Registered in phase 1 |

### Estimated file count

| Category | Files |
|----------|-------|
| Production source, new | 17 |
| Production source, edited (registrations, csproj, options) | 12 |
| PublicAPI, manifests | 10 |
| Tests | 18 |
| Documentation and changelog | 12 |

---

## Combined AI Agent Prompts

<details>
<summary><strong>All phases</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10, C# 14, nullable, pre-1.0, Either-based errors. Issue #2612 adds five compliance commands on the #2983 command contract (pending): gdpr export, gdpr erase, compliance ropa, breach timeline, aiact inventory.
IMPLEMENTATION OVERVIEW: 1 EventId ranges; 2 gdpr export and erase; 3 Marten and property tests; 4 compliance ropa; 5 breach timeline; 6 aiact inventory; 7 documentation.
KEY PATTERNS: apply the maintainer's answers to the Dilemmas first; each command lives in its owning package and registers in its AddEncina* method; erase is Irreversible and dry-run by default; an export is a Sensitive document written only to --out; codes only in output, logs, tags and audit; fail closed; each PR at most 15 files and 1500 lines with its own tests; PublicAPI, manifests and changelog through mechanical-fixer, documentation through docs-writer.
REFERENCE FILES: docs/plans/cli-compliance-commands-implementation-plan-2612.md; docs/architecture/adr/058-encina-cli-command-architecture.md; src/Encina.Compliance.*; src/Encina.Marten.GDPR/.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | Compliance reads must be fresh. |
| 2 | OpenTelemetry | ✅ | The #2983 host owns the span `encina.cli.command` and the counter `encina.cli.command.executions` (meter `Encina.Cli.Hosting`); the commands add none. The tenant tag is set only when multi-tenancy is enabled (ADR-054 D4). |
| 3 | Structured Logging | ✅ | Phases 2 and 4 to 6: `[LoggerMessage]` in the four ranges of choice 10; no subject data, no `EncinaError.Message`; exceptions through `ForLogging()`. |
| 4 | Health Checks | ❌ N/A | No dependency owned; `doctor` is #2608. |
| 5 | Validation | ✅ | Subject id, request id and erasure reason validated (`cli.compliance.*` codes) on top of the host's parameter schema. |
| 6 | Resilience | ❌ N/A | Store calls run once under the host's cancellation token; a retry of an erasure is the operator's choice (idempotent). |
| 7 | Distributed Locks | ✅ | Per-subject lock when a provider is registered; without one see Dilemma D8. |
| 8 | Transactions | ❌ N/A | An erase spans several stores and cannot be atomic; a failed field makes the result `Partial` (no claim of atomicity). |
| 9 | Idempotency | ✅ | Erasing twice is a no-op (crypto-shred and hard delete are idempotent; property test of phase 3). |
| 10 | Multi-Tenancy | ✅ | `Tenant` for export, erase and timeline; `None` for the two application-wide registries (Dilemma D7); reserved tenant `default` refused by the host. |
| 11 | Module Isolation | ✅ | A command exists only when its module is registered (choice 9). |
| 12 | Audit Trail | ✅ | Host-written operation audit for erase (write-ahead) and read audit for export when enabled; the DSR service writes none today (#2407 and #2847 cover its own erasure recording). |

---

## Prerequisites & Dependencies

| Item | State | Effect |
|------|-------|--------|
| #2605 and ADR-058 | Closed, accepted | Architecture |
| #2983 (host, contract) | Open; plan pending | Blocks every phase from 2; phases 1 and 2 of #2983 unblock compiling, 7a and 7c unblock running |
| #2407 | Open | Adds the request id to `ErasureRequest`; until then Dilemma D2 option (a) links by sequence |
| #2847 | Open | Changes the `IDataErasureExecutor.EraseAsync` signature: phase 2 re-reads it at brief time |
| #3397 | Open | Decides how history is read back; extends `breach timeline` (choice 4) |
| #3112 plan | On `main` | Shares the in-app host; no code dependency |
| #845 (AI Act multi-tenancy) | Open | Would change choice 7 |

**Risks**: an application that registers a custom strategy after `AddEncinaMartenGdpr` (the routing strategy needs the inner strategy registered before it, `crypto.erasure_strategy_missing`); export of large subjects in one document; the signature change of #2847.

## Next Steps

1. The maintainer answers the Dilemmas (choices 1 to 8) when work starts.
2. Re-check the EventId claims before phase 1.
3. After the #2983 answers, update names and signatures here if a contract shape changes.
4. Open a follow-up for the optional breach id once #3397 lands.

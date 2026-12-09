# Implementation Plan: `Encina.Cli` introspection commands (`describe` and `doctor`)

> **Issue**: [#2608](https://github.com/dlrivada/Encina/issues/2608) (parent EPIC [#2614](https://github.com/dlrivada/Encina/issues/2614))
> **Type**: Feature
> **Complexity**: Medium (6 PRs, 1 new package)
> **Estimated Scope**: about 3,200 changed lines (about 1,100 production, 2,100 tests and docs)
> **Decided by**: [ADR-058](../architecture/adr/058-encina-cli-command-architecture.md) (D2, D6, D7, D8, D19, D22, D26, D32)
> **Depends on**: #2983 (command host and contract; its plan is pending, cited here as "the #2983 contract")
> **Related**: #1260, #1273, #1285, #1289 (registration completeness defects this tooling helps catch), #2972 (administration surface)
> **Code read**: `origin/main` at `87acef00d`

---

## Summary

Two read-only commands that run against the application's real container:

| Command | `CommandName` segments | Contract interface | Output |
|---|---|---|---|
| `encina describe` | `["describe"]` | `IEncinaQueryCommand` | Rows: handlers, the real pipeline behavior order per request, registered modules, active providers |
| `encina doctor` | `["doctor"]` | `IEncinaQueryCommand` | One row per check and finding; status `Failed` (exit 1) when any finding exists, so it runs in CI |

The issue body writes names as `("describe")`; the #2983 contract (`CommandName(IReadOnlyList<string> Segments)`) is used here. None of the contract types exist in `src/` today; `Encina.Cli` has only `new`, `generate` and `add`.

**Provider category**: none (read-only commands over the DI container; they touch no provider-specific code). **Affected packages**: a new package contributing the commands (Dilemma D1, written here as `Encina.Cli.Introspection`), `Encina` (EventId range, PublicAPI).

### What the code says today (verified on `origin/main`)

| Fact | Where | Consequence |
|---|---|---|
| A public inspector already resolves the real pipeline order per closed request type: `IEncinaPipelineInspector.DescribeAsync<TRequest,TResponse>` returns `PipelineStepDescription(StepType, Kind, Stage, Order, Source)`; registered with `TryAddSingleton` in core | `src/Encina/Pipeline/Ordering/IEncinaPipelineInspector.cs:24`, `PipelineStepDescription.cs:70`, `Core/ServiceCollectionExtensions.cs:69` | `describe` does not recompute the order; it calls the inspector per handler pair |
| The inspector is generic, so a command calls it through a cached `MakeGenericMethod` delegate per handler pair | same | Reflection is confined to one internal class |
| `PipelineRegistrationSnapshot` (handler discovery from descriptors) is `internal`; core's `InternalsVisibleTo` lists only test projects | `PipelineRegistrationSnapshot.cs:41`, `Encina.csproj:31-42` | `describe` scans the descriptors of `IApplicationServiceDescriptors` (the #2983 contract) for `IRequestHandler<,>`, `IStreamRequestHandler<,>` and `INotificationHandler<>` |
| `IModuleRegistry.Modules` returns `IModule` instances; `IModule` has `Name` and `ConfigureServices`, **no `ModuleId`** | `src/Encina/Modules/IModule.cs:31-56`, `IModuleRegistry.cs:37` | The module list shows `Name`; the issue's row 11 `ModuleId` has no source here |
| There is no provider-detection API; the closest signal is the implementation type of the `IOutboxStore`, `IInboxStore` and `ISagaStore` descriptors (`OutboxStoreADO`, `OutboxStoreDapper`, `OutboxStoreEF`, `OutboxStoreMongoDB`) and its declaring assembly (`Encina.ADO.SqlServer`...); `InstrumentedOutboxStore` decorators in `Encina.OpenTelemetry` may hide the real type | `MessagingServiceCollectionExtensions.cs:281`, `src/Encina.OpenTelemetry/MessagingStores/` | Dilemma D5 |
| `IEncinaHealthCheck` (`Name`, `Tags`, `CheckHealthAsync`) lives in `Encina.Messaging.Health`; about 35 implementers in 25 packages; some are registered scoped (`DeadLetterHealthCheck`); registration styles differ (`AddSingleton`, `TryAddEnumerable`, factories) | `src/Encina.Messaging/Health/IEncinaHealthCheck.cs:36`, `MessagingServiceCollectionExtensions.cs:528` | `doctor` resolves `GetServices<IEncinaHealthCheck>()` from a scope, and its package references `Encina.Messaging` |
| `ValidateOnBuild`, `ValidateScopes` and `IStartupValidator` are not used anywhere in `src/`; tests build providers with `new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }` inline | grep of `src/`, `tests/Encina.ContractTests/PipelineStageRegistrationContracts.cs:13` | `doctor` builds its own provider (Dilemma D2) |
| `PipelineOrderValidationHostedService` validates registrations in `StartAsync`; command mode never calls `StartAsync` | `PipelineOrderValidationHostedService.cs:25,48` | The #2983 contract marks it `IEncinaStartupRequirement`; its failure reaches `doctor` as a finding under `Collect` (Dilemma D4) |
| `Encina.Cli.Abstractions` references `Encina`, so core cannot reference it; the #2983 host ships no operator command | #2983 plan | Dilemma D1 |

### Rules already settled (not asked again)

| Rule | Source |
|---|---|
| In-app execution, in the application's real container, as a child process | ADR-058 D2 |
| Module contributes commands from its own registration method; only registered modules contribute | ADR-058 D7, D8 |
| Read-only commands need no confirmation and no dry-run | ADR-058 D22 |
| Only Encina's own registrations, contracts and configuration are judged, never the application's own code | ADR-058 D26 |
| Reads of personal data go to `IReadAuditStore` when enabled (neither command reads personal data) | ADR-058 D19 |
| Error rendering: code only; `AllowRemote` defaults to false | `AGENTS.md` section 3; decision D7 on #2972 |

### Error codes (all new, `ErrorCategory` per ADR-062)

| Code | Category | When |
|---|---|---|
| `cli.introspection.pipeline_unavailable` | `Internal` | The pipeline inspector is not registered (a host that was built without core registrations) |
| `cli.introspection.health_check_failed` | `Internal` | A health check threw while running (finding row; the exception type goes to the log through `ForLogging()`) |
| `cli.introspection.check_timeout` | `Timeout` | A health check exceeded its time limit |

Findings of `doctor` are rows with stable finding codes, not errors: `doctor.composition.invalid`, `doctor.pipeline.invalid`, `doctor.startup.requirement_failed`, `doctor.health.unhealthy`, `doctor.health.degraded`.

---

## Design Choices

Choices 1 to 4 are the issue's Dilemmas D1 to D4 (same numbers); 5 and 6 are Dilemmas raised by this plan; 7 to 9 are Settled or Trivial. The phases are written for the recommended options. Every Dilemma is answered by the maintainer when work starts.

<details>
<summary><strong>1. (D1) Which package contributes `describe` and `doctor`</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| A) `Encina.Cli.Hosting` ships them as built-in commands | Nothing extra to register; every command host has them | The host would reference `Encina.Messaging` for `IEncinaHealthCheck`, or find health checks by reflection over descriptors |
| **B) A separate opt-in package `Encina.Cli.Introspection`, registered with one line (`AddEncinaCliIntrospection()`)** | The host stays minimal; the `Encina.Messaging` reference is carried only by applications that want `doctor`; strict pay-for-what-you-use | One more package, README and manifest; one more registration line |

### Chosen Option: **B (recommended, pending the maintainer)**

### Rationale

- B wins because `IEncinaHealthCheck` is defined in `Encina.Messaging` and an application that uses commands need not use messaging. A wins when every command host should offer `doctor` without a second line and the health-check type can be moved or found by name.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. (D2) How `doctor` runs `ValidateOnBuild` and `ValidateScopes`</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `doctor` builds a second provider from `IApplicationServiceDescriptors` with `ValidateOnBuild = true` and `ValidateScopes = true`** | No change to the application; one-line opt-in | The second provider may differ from the real one (factories that read the first provider); the descriptors must be the captured collection of #2983 |
| B) The opt-in turns validation on for the real build in command mode and reports a build failure | Exact | Needs a hook before `Build()` the #2983 host does not have |
| C) `doctor` only resolves the Encina registrations from the built provider | Smallest | Not a full `ValidateOnBuild` |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins for a one-line opt-in and uses the contract that exists (`IApplicationServiceDescriptors`). B wins on fidelity if the host gains the hook; C wins when the D26 scope (Encina's own registrations) is enough. The second provider is disposed at the end of the command and never started.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. (D3) Tenancy of both commands</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `CommandTenancy.None`** | No `--tenant`; works in CI where only the composition is checked | The "missing tenant context fails closed" of the issue's row 10 applies to nothing; health checks that need a tenant run without one |
| B) `Tenant` | Health checks and providers that differ per tenant are checked per tenant | `--tenant` required even to list handlers |
| C) `Platform` | Fits output that discloses the whole installation | Platform permission and `--reason` to run a CI check |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins for CI; B wins when the data source differs per tenant; C wins when the output (module names, provider types) is treated as installation-wide information. The commands still pass the identity, permission and audit gates of the host.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. (D4) `doctor` when a start-up requirement check fails</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `doctor` declares `StartupRequirements = Collect`: every failed requirement arrives in `CommandInvocation.StartupFindings` and becomes a finding row** | A broken composition is what `doctor` is for; the contract already has the mode (accepted only on read-only commands) | The host runs every requirement, so one more exception to the "refuse the command" rule |
| B) The gate stays and the host refuses before `doctor` runs | One rule for all commands | Only the first failure is reported and `doctor` never runs on a broken application |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins because a start-up requirement failure is the most common thing `doctor` should explain; B wins when safety of "no command runs on a broken composition" outweighs diagnosis. `describe` keeps `Enforce`.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. (D5) How active providers are detected</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Descriptor heuristics: the implementation type and declaring assembly of `IOutboxStore`, `IInboxStore`, `ISagaStore`, `IScheduledMessageStore`; a known decorator falls back to the assemblies of registered `IEncinaHealthCheck` types; anything else prints `unknown`** | No change to eight provider packages; honest about what it cannot tell | A heuristic by type and assembly name |
| B) A marker interface `IProviderIdentity` implemented by every provider's registration | Exact | A change in 8 provider packages and their tests, outside this issue's size |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins now and never guesses; B wins if provider detection is needed by other features (a separate issue would own it).

**Class:** Dilemma

</details>

<details>
<summary><strong>6. (D6) How much of a composition failure `doctor` shows</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| A) Finding code and exception type only | Follows the exception rule (type and stack, never the message) | `ValidateOnBuild` failures say which service is missing only in the message; the finding is hard to act on |
| **B) The framework's validation text as a non-sensitive `CommandDocument`, only for exceptions whose type is from `Microsoft.Extensions.DependencyInjection`; any other exception type is shown by type only** | Names the service type that cannot be resolved; the text is generated by the DI framework from type names | A framework message reaches the terminal |

### Chosen Option: **B (recommended, pending the maintainer)**

### Rationale

- B wins because the purpose of `doctor` is to name the missing registration (#1260 and siblings). A wins when no exception message may reach any output. Encina's own `EncinaError.Message` never reaches output in either case.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. Option values never appear in `describe` output</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Type names and counts only; no option values, no connection strings** | An options class with a secret overrides `ToString()` and is `[JsonIgnore]`, but nothing here relies on it | Less detail |
| B) Print option values | More detail | Any option added later can put a secret on a terminal |

### Chosen Option: **A**

### Rationale

- Output holds type names, step kinds, stages and orders only.

**Class:** Trivial
**Settled by:** `AGENTS.md` section 3 (options class with a secret, #851); ADR-058 D26 (judge registrations, not values)

</details>

<details>
<summary><strong>8. Both commands are read-only and judge only Encina's registrations</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Read-only; scope is Encina's registrations, contracts and configuration** | No confirmation; no audit of a write | An application's own services are not analyzed |
| B) Also analyze the application's own code | More findings | Outside the maintainer's principle C1b |

### Chosen Option: **A**

### Rationale

- Only A is ADR-058 D22 and D26.

**Class:** Settled
**Settled by:** ADR-058 D22 and D26

</details>

<details>
<summary><strong>9. EventId placement</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) New range `CliIntrospection` 70150-70199 in the Testing and tooling area** | Next free packed slot after #2983 (70100-70149); the batch plans of #2609 to #2612 take 70200 onward | A new range to register |
| B) The `Encina.Messaging` range | No new range | The package is new and unrelated |

### Chosen Option: **A**

### Rationale

- Ids are packed from 70150 (70150 describe started, 70151 pipeline step skipped (inspector failed for a request type), 70152 doctor started, 70153 finding added (code), 70154 health check timed out). Re-check `docs/plans` and the open `docs/plan-*` heads before phase 1.

**Class:** Trivial
**Settled by:** `AGENTS.md` section 7

</details>

---

## Implementation Phases

Six pull requests, in order: 1, 2, 3, 4, 5, 6. Each builds and passes alone and needs #2983 phases 1 and 2 merged first; running the commands needs its phases 3 and 7a (queries) and, for `doctor`'s `Collect` mode, 6a. Commands are `internal sealed`; only the registration extension is public.

### Phase 1: EventId range (PR 1)

> **Size**: 5 files, about 100 lines.

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina/Diagnostics/EventIdRanges.cs` (`CliIntrospection = (70150, 70199)`), `src/Encina/PublicAPI.Unshipped.txt`, `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs` (`Encina.Cli.Introspection`), `docs/engineering/eventid-block-registry.md` (through `docs-writer`).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina, issue #2608, plan docs/plans/cli-introspection-commands-implementation-plan-2608.md, choice 9.
TASK: Register EventIdRanges.CliIntrospection 70150-70199 (AGENTS.md section 7 workflow).
KEY RULES: re-check claims in docs/plans and open docs/plan-* heads first; PublicAPI and registry through mechanical-fixer and docs-writer; run the allocation and registry-agreement tests.
REFERENCE FILES: src/Encina/Diagnostics/EventIdRanges.cs; docs/engineering/eventid-block-registry.md.
```

</details>

### Phase 2: Package and `describe` for handlers, modules and providers (PR 2)

> **Size**: 14 files, about 1,000 lines.

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.Cli.Introspection/Encina.Cli.Introspection.csproj` (references `Encina.Cli.Abstractions`, `Encina`, `Encina.Messaging`; `InternalsVisibleTo` the three test projects), `Encina.slnx`, `PublicAPI.Shipped.txt`, `PublicAPI.Unshipped.txt`, manifest `.github/coverage-manifest/Encina.Cli.Introspection.json`, project references in `Encina.UnitTests`, `Encina.GuardTests`, `Encina.ContractTests`.
2. `ServiceCollectionExtensions.cs` (public `AddEncinaCliIntrospection(this IServiceCollection)`: both `AddEncinaCommand<T>` calls with their descriptors (`Category = CommandCategories.ReadOnly`, `Tenancy = None`, `Permission` a closed per-command value decided with the #2983 answers); the `doctor` registration arrives in phase 4), `DescribeCommand.cs` (rows `section`, `name`, `detail`; sections `handler`, `module`, `provider`), `DescribeCollector.cs` (internal: scans the descriptors for handler service types (closed `IRequestHandler<,>`, `IStreamRequestHandler<,>`, `INotificationHandler<>`), lists `IModuleRegistry.Modules` names, applies the provider heuristic of choice 5 with `unknown` as the fallback), `IntrospectionErrors.cs` (internal factories), `Diagnostics/IntrospectionLogMessages.cs` (70150 to 70154).
3. Tests: `tests/Encina.UnitTests/Cli/Introspection/DescribeCollectorTests.cs` (handlers found, none, open generics ignored, modules, each provider assembly name, decorated store falls back, unknown), `DescribeCommandTests.cs`, `tests/Encina.GuardTests/Cli/Introspection/IntrospectionGuardTests.cs`, `tests/Encina.ContractTests/Cli/Introspection/IntrospectionRegistrationContractTests.cs` (registration under `EnableEncinaCommands` with `ValidateOnBuild` and `ValidateScopes`). Changelog fragment `changelog.d/2608-cli-describe.added.md`.

| File | unit | guard | contract | Justification |
|------|------|-------|----------|---------------|
| `ServiceCollectionExtensions.cs` | 90 | 40 | 40 | Registration cases; guard tests (`IntrospectionGuardTests`) pass a null collection. |
| `DescribeCommand.cs` | 90 | 25 | 40 | Row building and the failed-collection branch. |
| `DescribeCollector.cs` | 95 | 30 | 0 | Every branch is a descriptor case; guard tests pass null descriptors; no non-BCL interface. |
| `IntrospectionErrors.cs` | 90 | 30 | 0 | Internal factories. |
| `Diagnostics/IntrospectionLogMessages.cs` | 70 | 20 | 0 | Source-generated; EventIds asserted with a fake logger. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Encina, issue #2608, plan phase 2, choices 1, 3, 5, 7, 8; phase 1 merged; #2983 phases 1 and 2 merged.
TASK: Create Encina.Cli.Introspection with AddEncinaCliIntrospection and the describe command (handlers, modules, providers).
KEY RULES: read-only; output holds type names only, never option values; IModule has no ModuleId (list Name); never guess a provider (print unknown); error codes only; CRAP <= 10; at most 15 files and 1500 lines; PublicAPI and manifest through mechanical-fixer.
REFERENCE FILES: src/Encina/Modules/IModuleRegistry.cs; src/Encina/Pipeline/Ordering/PipelineRegistrationSnapshot.cs (what to mirror, it is internal); src/Encina.Messaging/MessagingServiceCollectionExtensions.cs:281; the #2983 plan section "The shared command contract".
```

</details>

### Phase 3: Pipeline order in `describe` (PR 3)

> **Size**: 7 files, about 450 lines.

<details>
<summary><strong>Tasks</strong></summary>

1. `PipelineDescriber.cs` (internal: for every handler pair calls `IEncinaPipelineInspector.DescribeAsync<TRequest,TResponse>` through a cached generic delegate, one scope for all calls; a failure for one request type adds a `pipeline` row with the code `cli.introspection.pipeline_unavailable` and the request type, and the run continues), `DescribeCommand.cs` edit (section `pipeline`: request type, step type, kind, stage, order, source), manifest edit, tests `PipelineDescriberTests.cs` (a fake inspector; one request fails), guard and contract tests extended. Changelog fragment.
2. The inspector is public API of core, so no core change.

| File | unit | guard | contract | Justification |
|------|------|-------|----------|---------------|
| `PipelineDescriber.cs` | 90 | 25 | 0 | Cached delegate creation and the per-request failure branch are unit cases; no non-BCL interface. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: Encina, issue #2608, plan phase 3; PR 2 merged.
TASK: Add the real pipeline order to describe through IEncinaPipelineInspector.
KEY RULES: do not recompute the order; do not make the inspector internal or add InternalsVisibleTo to core; never inject a scoped service into a singleton (use one scope per run); reflection only inside PipelineDescriber with cached delegates.
REFERENCE FILES: src/Encina/Pipeline/Ordering/IEncinaPipelineInspector.cs; EncinaPipelineInspector.cs; PipelineStepDescription.cs.
```

</details>

### Phase 4: `doctor` (PR 4)

> **Size**: 14 files, about 1,200 lines.

<details>
<summary><strong>Tasks</strong></summary>

1. `DoctorCommand.cs` (descriptor `StartupRequirements = Collect`; runs the checks below; every finding is a row with a finding code; `CommandOutputStatus.Failed` when any exists; the command succeeds with an empty finding list otherwise), `CompositionValidator.cs` (internal: builds the second provider from `IApplicationServiceDescriptors` with `ValidateOnBuild` and `ValidateScopes`, disposes it, never starts hosted services; produces the finding and the optional document of choice 6), `HealthCheckRunner.cs` (internal: `GetServices<IEncinaHealthCheck>()` from one scope; each check runs under a linked token with a time limit from `IntrospectionOptions.HealthCheckTimeout`, default 30 seconds; records name, status and the finding code; the check's description text is never printed), `IntrospectionOptions.cs` (public: `HealthCheckTimeout`).
2. `ServiceCollectionExtensions.cs` (register `doctor`), `IntrospectionErrors.cs` and `IntrospectionLogMessages.cs` edits, `PublicAPI.Unshipped.txt`, manifest, test project references.
3. Tests: `DoctorCommandTests.cs` (clean, composition failure, requirement finding from `StartupFindings`, unhealthy and degraded checks, a throwing check, a timed-out check with a fake clock), `CompositionValidatorTests.cs` (a registration that fails `ValidateOnBuild`; a scope violation), `HealthCheckRunnerTests.cs`, guard and contract tests extended. Changelog fragment.

| File | unit | guard | contract | Justification |
|------|------|-------|----------|---------------|
| `DoctorCommand.cs` | 90 | 25 | 40 | One case per finding kind and the clean run. |
| `CompositionValidator.cs` | 90 | 25 | 0 | Real `ServiceCollection` fixtures that fail validation; no non-BCL interface. |
| `HealthCheckRunner.cs` | 90 | 25 | 0 | Throwing, slow and scoped checks with `FakeTimeProvider`; guard tests pass null services. |
| `IntrospectionOptions.cs` | 90 | 0 | 0 | Plain property with a range check; no method takes a parameter, so guard is 0 (the constructor-free class is exercised by `DoctorCommandTests`). |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: Encina, issue #2608, plan phase 4, choices 2, 4, 6; PR 3 merged; #2983 phase 6a (the Collect mode) is needed to run.
TASK: Add doctor: composition validation, start-up findings, health checks, exit status through CommandOutputStatus.Failed.
KEY RULES: never print a HealthCheckResult description or an EncinaError.Message; exceptions go to the log through ForLogging(); a timer or timeout callback never throws; TimeProvider; CancellationToken; the second provider is disposed and never started; CRAP <= 10; at most 15 files.
REFERENCE FILES: src/Encina.Messaging/Health/IEncinaHealthCheck.cs; tests/Encina.ContractTests/PipelineStageRegistrationContracts.cs:13; the #2983 plan, choice 11 and the contract rules for Collect.
```

</details>

### Phase 5: Boot a sample application (PR 5)

> **Size**: 4 files, about 350 lines. Tests only.

<details>
<summary><strong>Tasks</strong></summary>

1. `tests/Encina.IntegrationTests/Cli/Introspection/IntrospectionHostIntegrationTests.cs` (the issue's "boot a sample application and run both commands": an in-process `IHost` built like the #2983 sample, with a registered handler, a module, an outbox store and a deliberately missing dependency; asserts the rows of `describe`, the exit status of `doctor` with and without the missing dependency), reusing the sample application of #2983 phase 8b where it exists, or a local `ServiceCollection` fixture otherwise. Manifest integration targets.

| File | integration | Justification |
|------|-------------|---------------|
| `DescribeCommand.cs`, `DoctorCommand.cs` | 70 | The in-process host test drives both through the real container; the host's own child-process lines are not measured (#2983 phase 8 note). |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
CONTEXT: Encina, issue #2608, plan phase 5; PR 4 merged.
TASK: Add the integration test that boots a sample application and runs describe and doctor.
KEY RULES: tests execute real command code; Encina.Testing.Shouldly assertions; no network or database is needed.
REFERENCE FILES: tests/Encina.IntegrationTests/Cli/; the #2983 plan, choice 9.
```

</details>

### Phase 6: Documentation (PR 6)

> **Size**: about 5 files, about 350 lines.

<details>
<summary><strong>Tasks</strong></summary>

1. Through `docs-writer`: `docs/features/cli-introspection-commands.md` (what each command shows, how to run `doctor` in CI, exit codes, the limits of choices 2 and 5), `src/Encina.Cli.Introspection/README.md`, `docs/INVENTORY.md`.
2. Load and benchmark justification `.md` files (one-shot read-only commands). Verify the build with zero warnings and every flag at its target.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 6</strong></summary>

```text
CONTEXT: Encina, issue #2608, plan phase 6; PRs 1 to 5 merged.
TASK: Document describe and doctor for operators and CI authors.
KEY RULES: one Diataxis quadrant per page; identifiers verified in src/; no hand-typed coverage figures.
REFERENCE FILES: this plan; ADR-058; .claude/skills/encina-docs/SKILL.md.
```

</details>

---

## Research

### Standards and specifications

| Standard | Relevance |
|----------|-----------|
| `Microsoft.Extensions.DependencyInjection` `ValidateOnBuild` and `ValidateScopes` | The composition check |
| Oakton `describe` and environment checks (Marten, Wolverine), `dotnet ef` | The behaviour users expect |
| ADR-058 D22, D26; ADR-054, ADR-062 | Read-only scope; telemetry tags; error categories |

### Existing infrastructure to leverage

| Component | Location | Use |
|-----------|----------|-----|
| `IEncinaPipelineInspector`, `PipelineStepDescription` | `src/Encina/Pipeline/Ordering/` | Real pipeline order |
| `IModuleRegistry`, `IModule` | `src/Encina/Modules/` | Module names |
| `IEncinaHealthCheck` | `src/Encina.Messaging/Health/` | Health checks |
| `PipelineOrderValidationHostedService` | `src/Encina/Pipeline/Ordering/` | A start-up requirement reported as a finding |
| Command contract, host, `IApplicationServiceDescriptors` | #2983 plan (pending) | Registration, `Collect` mode, descriptors |

### Event ID allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Cli.Introspection` (`CliIntrospection`, new) | 70150-70199 | Registered in phase 1; ids packed from 70150 |

### Estimated file count

| Category | Files |
|----------|-------|
| Production source, new | 10 |
| Production source, edited | 3 |
| Project, PublicAPI, solution, manifests | 12 |
| Tests | 14 |
| Documentation and changelog | 10 |

---

## Combined AI Agent Prompts

<details>
<summary><strong>All phases</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10, C# 14, nullable, pre-1.0, Either-based errors. Issue #2608 adds describe and doctor on the #2983 command contract (pending).
IMPLEMENTATION OVERVIEW: 1 EventId range 70150-70199; 2 package Encina.Cli.Introspection with describe (handlers, modules, providers); 3 pipeline order; 4 doctor; 5 integration test with a booted sample; 6 documentation.
KEY PATTERNS: apply the maintainer's answers first; read-only commands over the real container; no option values or message text in output; findings are rows with stable codes and CommandOutputStatus.Failed gives the CI exit code; each PR at most 15 files and 1500 lines with its own tests; PublicAPI, manifests and changelog through mechanical-fixer, documentation through docs-writer.
REFERENCE FILES: docs/plans/cli-introspection-commands-implementation-plan-2608.md; docs/architecture/adr/058-encina-cli-command-architecture.md; src/Encina/Pipeline/Ordering/; src/Encina.Messaging/Health/.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | Operator reads must be fresh. |
| 2 | OpenTelemetry | ✅ | The #2983 host owns span `encina.cli.command` and counter `encina.cli.command.executions` (meter `Encina.Cli.Hosting`, which replaces the issue's placeholders); the tenant tag only when multi-tenancy is enabled (ADR-054 D4). |
| 3 | Structured Logging | ✅ | `IntrospectionLogMessages`, EventIds 70150 onward; codes and type names only; exceptions through `ForLogging()`. |
| 4 | Health Checks | ✅ | `doctor` runs every `IEncinaHealthCheck`; the commands add none (they own no dependency). |
| 5 | Validation | ✅ | Arguments validated by the host; none of the two commands takes a free argument. |
| 6 | Resilience | ✅ | Each health check runs under a time limit and a linked cancellation token; no retry. |
| 7 | Distributed Locks | ❌ N/A | Read-only. |
| 8 | Transactions | ❌ N/A | No writes. |
| 9 | Idempotency | ❌ N/A | Read-only. |
| 10 | Multi-Tenancy | ✅ | Dilemma D3 (`None` recommended); reserved tenant `default` refused by the host when a tenant is given. |
| 11 | Module Isolation | ✅ | Lists modules by `Name`; `IModule` has no `ModuleId`, so the `ModuleId` of the issue's row has no source; the commands exist only when `AddEncinaCliIntrospection` is called. |
| 12 | Audit Trail | ✅ | The host audits the execution context of read commands as #2983 decides; neither command reads personal data, so no read audit entry is written (ADR-058 D19). |

---

## Prerequisites & Dependencies

| Item | State | Effect |
|------|-------|--------|
| #2605 and ADR-058 | Closed, accepted | Architecture |
| #2983 | Open; plan pending | Blocks phase 2 (compile) and running; `Collect` mode needs its phase 6a |
| #1260, #1273, #1285, #1289 | Closed | The defect class `doctor` helps catch |
| #3420 | Open | `FailedPrecondition` not used until it lands |

**Risks**: the second provider of Dilemma D2 differs from the real one; provider detection by heuristic prints `unknown` for decorated stores; `Encina.Cli.Introspection` carries a reference to `Encina.Messaging`.

## Next Steps

1. The maintainer answers the Dilemmas (choices 1 to 6) when work starts.
2. Re-check the EventId claim before phase 1.
3. After the #2983 answers, update names and signatures here if a contract shape changes.

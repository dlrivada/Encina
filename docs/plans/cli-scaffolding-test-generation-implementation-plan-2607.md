# Implementation Plan: `Encina.Cli` scaffolding, `generate test` skeletons and a verified `generate notification`

> **Issue**: [#2607](https://github.com/dlrivada/Encina/issues/2607) (parent EPIC [#2614](https://github.com/dlrivada/Encina/issues/2614))
> **Type**: Feature (developer experience, CLI)
> **Complexity**: Low-Medium (4 PRs, one package)
> **Estimated Scope**: about 450 lines of production code and 900 of tests and docs
> **Prerequisites**: #2305 (generated saga does not compile) before the saga skeleton; #2521, #2522, #2525 are related generator defects
> **Related**: [#201 plan](vsa-cli-templates-implementation-plan-201.md), [#365 plan](vertical-slice-implementation-plan-365.md), #2526, #2524, #2530, #2531, #2983 (command host; not needed here)
> **Code read**: `origin/main` at `0fd4471b2`

---

## Summary

`encina generate` has `handler`, `query`, `saga`, `notification` and `stryker` (`src/Encina.Cli/Commands/GenerateCommand.cs`); the code is written by `src/Encina.Cli/Services/CodeGenerator.cs` as string literals. Nothing generates tests.

What the code does today, which shapes this plan:

- `CodeGenerator` writes with `File.WriteAllText` without checking for an existing file (#2521) and never validates names (#2522). It detects a namespace from a project file in the output folder or its parent.
- Generated handlers have no argument checks. A command with a response and every query throw `NotImplementedException`; a `Unit` command and a notification handler return `Right`.
- The saga template imports `Encina.Messaging.Sagas`, while `SagaDefinition` lives in the `LowCeremony` folder (#2305).
- `encina new` templates call `AddEncina(typeof(Program).Assembly)`, which scans handlers, including notification handlers (`src/Encina/Dispatchers/MediatorAssemblyScanner.cs`). `encina add` only adds package references (#2526).
- The compile test of generated projects (`tests/Encina.IntegrationTests/Cli/Services/ProjectScaffolderCompilationTests.cs`) is the pattern to reuse.

**This plan delivers**:

1. `encina generate test <handler|query|saga|notification> <name>`: an xUnit unit-test skeleton and a guard-test skeleton, Arrange-Act-Assert, assertions through `Encina.Testing.Shouldly`.
2. A compile check of every skeleton against the generated type.
3. An end-to-end proof that `generate notification` output compiles, is registered and handles a published notification.

**Not delivered**: fixes of #2517 to #2539; test projects; `dotnet new` templates and `remove`/`list` commands (excluded by decision U1); any use of the #2983 command contract. ADR-058 keeps this child standalone. `generate` is a local verb that the #2983 forwarding never sends to an application.

**Provider category**: none (writes source files only). **Affected packages**: `Encina.Cli`. No `EncinaError` codes are added (generators return `GenerationResult`), so no ADR-062 category applies; no tenant data, telemetry or EventIds.

---

## Design Choices

Choices 1, 2 and 3 are Settled or Trivial. Choices 4 to 11 are Dilemmas left to the maintainer; the phases are written for the recommended options.

<details>
<summary><strong>1. Where the command runs</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A standalone subcommand of the global tool** | Needs no application; same as the other generators | Cannot read the application's registrations |
| B) A command of the #2983 in-app host | Sees the real container | Needs an application to run in order to write files; blocked by #2983 |

### Chosen Option: **A — standalone scaffolding**

### Rationale

- The architecture decision confirms this child as standalone scaffolding that does not need the host.

**Class:** Settled
**Settled by:** ADR-058, "The six EPIC children" (#2607: standalone scaffolding; it does not need the host)

</details>

<details>
<summary><strong>2. Test libraries of the skeletons</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) xUnit attributes and Shouldly through `Encina.Testing.Shouldly`** | The project rule; `ShouldBeSuccess` reads `Either` directly | The user's test project needs the package |
| B) Plain xUnit assertions | No extra package | Verbose `Either` checks; contradicts the rule |

### Chosen Option: **A — Shouldly wrappers**

### Rationale

- The wrapper package is the only allowed assertion path for Encina-style tests, and the issue asks for it.

**Class:** Settled
**Settled by:** `AGENTS.md` section 9 (Shouldly through `Encina.Testing.Shouldly`); issue #2607 Proposed Solution

</details>

<details>
<summary><strong>3. Name and namespace validation</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Validate every name and namespace as a C# identifier before any path is built** | No code that does not compile; no path outside the output folder | Rejects some inputs that work by accident |
| B) Accept any string, as the generators do today | No new code | Reproduces #2522 in a new command |

### Chosen Option: **A — validate**

### Rationale

- The issue requires invalid names to fail with a clear error. If the #2522 fix has landed, its validator is reused; otherwise this plan adds `IdentifierValidator` and #2522 reuses it for the older generators.

**Class:** Settled
**Settled by:** issue #2607 Cross-Cutting row 5 (invalid names fail with a clear error); #2522

</details>

<details>
<summary><strong>4. A separate command or tests emitted by each generator</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `generate test <kind> <name>`** | Works for code written earlier; one test layout in one place | The user runs two commands |
| B) A `--with-tests` flag on each generator | One command; shape of the type is known | Four generators change; no help for existing code |
| C) Both | Most convenient | Two paths to keep equal |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins when tests are added to existing code and the layout must live in one place. B wins when the generator knows the exact shape and test-first creation is the normal flow. C wins when both flows are common. The #201 plan puts `--with-tests` on `generate feature` for slices; that flag is not changed here.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. How the command learns the shape of the type under test</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Options of the generator plus two namespaces: `--type-namespace` (required: the namespace of the type under test, never guessed from the test folder) and `--namespace` (the namespace of the test files; default derived from `--output` by the rule `CodeGenerator` uses); `--response` required for `query`, accepted for `handler`, rejected for `notification` and `saga`; nothing read from source** | No parser dependency; the skeleton always imports the right namespace; predictable | The user repeats what they typed before; a wrong value gives code that does not compile |
| B) Parse the source file with Roslyn | Exact shape and constructor | A large dependency in the tool; partial and generic types complicate it |
| C) Minimal skeleton with `TODO` placeholders | Never wrong about the shape | The skeleton does not compile until edited, against the acceptance criterion |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins for types made by `generate`, which have parameterless constructors. B wins for hand-written handlers with dependencies. C wins when shapes vary too much to template. Under A a handler with constructor dependencies needs the user to edit the Arrange block; the skeleton says so in a comment.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Where the two skeleton files are written</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `--output <dir>` required (the unit test folder) and `--guard-output <dir>` optional, default `<output>/Guards`** | Never writes tests into the application project by default; supports separate test projects | One more option |
| B) Default to the current folder | Same as the other generators | A test file in the application project does not compile without a test framework |
| C) Discover test projects by name | No options | Guessing; wrong project risk |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins when unit and guard tests live in separate projects (the Encina layout). B wins for single-project samples. C wins in a repository with a strict naming convention.
- The command writes files only and prints the package and project references the test project needs; it edits no project file. Printed per kind: `handler`, `query` and `notification` need `xunit.v3`, `Encina.Testing.Shouldly` and a reference to the application project; `saga` also needs `Encina.Messaging`.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. What the guard-test skeleton asserts</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The generators add `ArgumentNullException.ThrowIfNull` to the generated handlers' `Handle`, and the skeleton asserts it** | Generated code and test agree and pass; matches the guard rule | Changes three templates (command, query and notification handlers); hand-written handlers without the check fail the test |
| B) The skeleton asserts the check and the generators stay as they are | Small change; the failing test asks the author to add the check | A freshly generated pair has a failing test |
| C) Guard skeleton only for types that already check (none today) | Never fails | The issue asks for a guard skeleton |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins when a generated project should be green out of the box. B wins when the skeleton is meant to drive the code. C wins if the dispatcher's non-null guarantee is considered enough. For a saga, whose generated factory takes no parameters, the guard skeleton under any option holds no test, so the command writes no guard file and says why.

**Class:** Dilemma

</details>

<details>
<summary><strong>8. What the unit test expects of an unimplemented handler</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The expected behaviour (`result.ShouldBeSuccess()`), failing until the handler is written** | Test first; nothing skipped | A new query or response command has a red test |
| B) A skipped test with a reason | Green build | A skip that is easy to forget |
| C) Assert `NotImplementedException` | Green and honest today | Tests the placeholder, and must be rewritten |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins where tests come first, the project rule. B wins when the build must stay green on generation. C wins for a demo repository. For `Unit` commands and notifications the test passes at once. A saga test asserts that `Create()` builds a definition whose `StepCount` is above zero.

**Class:** Dilemma

</details>

<details>
<summary><strong>9. Existing files</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Fail when a target exists; `--force` overwrites** | What the issue states; explicit | A forced run destroys edited tests |
| B) Fail when a target exists; no `--force` | Nothing can be lost; the rule of the #201 plan | The user deletes the file by hand |
| C) Write beside it with a suffix | Nothing lost | Duplicate classes that do not compile |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins when skeletons are regenerated after a rename. B wins when hand-written tests are precious and generators should agree. C wins for comparing versions. Both files are checked before either is written, and are created with `FileMode.CreateNew` unless forced.

**Class:** Dilemma

</details>

<details>
<summary><strong>10. How far "verify `generate notification`" goes</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Verify against the registration the `new` templates emit (`AddEncina(assembly)`); registration added by `encina add` stays in #2526** | Testable today; no overlap with #2526 | The issue's wording about `encina add` is only partly met until #2526 |
| B) Block until #2526 is decided and fixed | Verifies the issue's exact sentence | `generate test` waits on an unrelated choice |
| C) Include the #2526 fix here | One change | Large; outside "correctness fixes stay in the existing issues" |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins because a notification handler needs no per-package registration: the assembly scan registers it. B wins if `add` is expected to change how handlers are registered. C wins if the maintainer wants one delivery for the scaffolding experience.

**Class:** Dilemma

</details>

<details>
<summary><strong>11. Visibility of the new types</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `public`, like `CodeGenerator` and its option classes today** | Guard, contract and integration tests reach them as for the existing generators; the issue's Test Matrix asks for contract tests | A public surface to document and keep (XML docs, contract target) |
| B) `internal`, with `InternalsVisibleTo` | No public surface; follows ADR-058 D29 ("the existing scaffolding types stay `internal`", #2539) | No public contract, so the contract test row of the issue has no subject and its contract target is 0 |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins while the neighbouring generators are public and the issue asks for contract tests. B wins when the tool is meant to expose nothing but commands (the direction of #2539). Under B the contract test file of phase 2 is dropped and the contract target becomes 0.

**Class:** Dilemma

</details>

---

## Implementation Phases

Four pull requests, in order. Each builds and passes alone. Coverage of `Services/CodeGenerator.cs` keeps its current targets (unit 100, guard 95, integration 0).

### Phase 1: Argument checks in the generated handlers (PR 1, only under choice 7 option A)

> **Size**: 4 files, about 90 lines. `Refs #2607`.

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.Cli/Services/CodeGenerator.cs`: `GenerateCommandHandler`, `GenerateQueryHandler` and `GenerateNotificationHandler` emit `ArgumentNullException.ThrowIfNull(request);` (or `notification`) as the first statement, written as `System.ArgumentNullException` so that the template does not depend on implicit usings.
2. `tests/Encina.UnitTests/Cli/Services/CodeGeneratorTests.cs`: assert the line in each handler.
3. `tests/Encina.GuardTests/CLI/CodeGeneratorHappyPathGuardTests.cs`: the generation paths still pass.
4. Changelog fragment (`changed`).

| File | unit | guard | contract | property | integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `Services/CodeGenerator.cs` | 100 | 95 | - | - | 0 | Unchanged from the manifest (unit 100, guard 95, integration 0); the added template text is executed by the existing generation tests. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina, .NET 10, issue #2607, plan docs/plans/cli-scaffolding-test-generation-implementation-plan-2607.md, choice 7.
TASK: Make the generated command, query and notification handlers guard their request with ArgumentNullException.
KEY RULES: apply the maintainer's answer to choice 7 first (skip this phase under B or C); targets never go down; do not fix other generator bugs here.
REFERENCE FILES: src/Encina.Cli/Services/CodeGenerator.cs; tests/Encina.UnitTests/Cli/Services/CodeGeneratorTests.cs.
```

</details>

### Phase 2: Skeleton generator and name validation (PR 2)

> **Size**: 10 files, about 750 lines. `Refs #2607`.

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.Cli/Services/IdentifierValidator.cs` (`internal static`; skip if the #2522 fix provides one): identifier and dotted namespace checks, C# keywords rejected.
2. `src/Encina.Cli/Services/TestSkeletonGenerator.cs` (`public static class`, with `public enum TestSkeletonKind { Handler, Query, Notification, Saga }` and `public sealed class TestSkeletonOptions { Kind, Name, ResponseType = "Unit", TypeNamespace, Namespace, OutputDirectory, GuardOutputDirectory, Force }`): `public static Task<GenerationResult> GenerateAsync(TestSkeletonOptions options, CancellationToken cancellationToken = default)`. Names `<Name>HandlerTests.cs` and `<Name>HandlerGuardTests.cs` (`<Name>SagaTests.cs` for sagas). One small method per kind selected by a lookup. The `Saga` kind returns an error until phase 3.
3. `.github/coverage-manifest/Encina.Cli.json` (through `mechanical-fixer`).
4. `tests/Encina.ContractTests/Encina.ContractTests.csproj` (reference `Encina.Cli`); `tests/Encina.ContractTests/Cli/TestSkeletonGeneratorContractTests.cs` (every kind returns the same `GenerationResult` contract: success lists existing files, failure writes nothing).
5. `tests/Encina.UnitTests/Cli/Services/TestSkeletonGeneratorTests.cs` (temporary directory; content, existing file, force, invalid names).
6. `src/Encina.Cli/Encina.Cli.csproj` (`InternalsVisibleTo Encina.GuardTests`), `tests/Encina.GuardTests/CLI/TestSkeletonGeneratorGuardTests.cs` (null options, blank name and directory, `--response` rules) and `tests/Encina.GuardTests/CLI/IdentifierValidatorGuardTests.cs`.
7. `tests/Encina.IntegrationTests/Cli/Services/TestSkeletonCompilationTests.cs`: generate the type with `CodeGenerator` into one folder and namespace (for example `src/App/Orders`, `App.Orders`) and its skeletons into another (`tests/App.Tests`, `App.Tests`) with `--type-namespace App.Orders`, so the import is proven rather than shared by accident; compile all with Roslyn against `xunit.v3` and `Encina.Testing.Shouldly` (both already referenced by `Encina.IntegrationTests.csproj`).

| File | unit | guard | contract | property | integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `Services/TestSkeletonGenerator.cs` | 100 | 80 | 40 | 0 | 60 | Pure file generation: unit tests reach every branch; guard tests reach the checks and the generation path; contract tests call each kind; the compile test runs the template paths, not the error branches. |
| `Services/IdentifierValidator.cs` | 100 | 30 | 0 | 0 | 0 | An `internal static` method that takes strings counts for guard, so this PR adds `InternalsVisibleTo Encina.GuardTests` to `Encina.Cli.csproj` (the #2983 plan adds the same entry in its phase 8a; whichever lands first adds it) and `tests/Encina.GuardTests/CLI/IdentifierValidatorGuardTests.cs` passes null and blank values; unit tests cover every rule. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Encina, issue #2607, plan phase 2; choices 3, 5, 6, 8 and 9.
TASK: Add TestSkeletonGenerator and name validation with unit, guard, contract and compile tests.
KEY RULES: apply the maintainer's answers first; check both targets before writing either; CancellationToken and async file IO; tests execute the generator and compile its output; CRAP <= 10; at most 15 files and 1500 lines.
REFERENCE FILES: src/Encina.Cli/Services/CodeGenerator.cs; tests/Encina.IntegrationTests/Cli/Services/ProjectScaffolderCompilationTests.cs; src/Encina.Testing.Shouldly/EitherShouldlyExtensions.cs.
```

</details>

### Phase 3: `generate test` command and the saga kind (PR 3)

> **Size**: 10 files, about 450 lines. `Refs #2607`. Needs #2305 merged.

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.Cli/Commands/GenerateTestCommand.cs` (new, `internal static`, `Create()`): `test <kind> <name>` with `--response`/`-r` (required for `query`, rejected for `notification` and `saga`), `--type-namespace`/`-t` (required), `--namespace`/`-n`, `--output`/`-o` (required), `--guard-output`, `--force`; messages escape user text with `Markup.Escape` (#2524 must not be repeated); exit 0 or 1.
2. `src/Encina.Cli/Commands/GenerateCommand.cs`: add the subcommand in `Create()`.
3. `src/Encina.Cli/Services/TestSkeletonGenerator.cs`: the `Saga` kind (the definition's `StepCount`).
4. `.github/coverage-manifest/Encina.Cli.json` (through `mechanical-fixer`).
5. `tests/Encina.UnitTests/Cli/Commands/GenerateTestCommandTests.cs` (invoke the parser end to end on a temporary directory), `TestSkeletonGeneratorTests.cs` and `TestSkeletonGeneratorContractTests.cs` extended with the saga kind, `TestSkeletonGeneratorGuardTests.cs` extended, `TestSkeletonCompilationTests.cs` saga case.
6. Changelog fragment (`added`).

| File | unit | guard | contract | property | integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `Commands/GenerateTestCommand.cs` | 90 | 0 | 0 | 0 | 0 | Unit tests invoke the command through the parser; the only non-private member is `Create()`, which takes no parameter, so no guard target applies; file generation itself is compiled through the service. |
| `Commands/GenerateCommand.cs` | 60 | 0 | 0 | 0 | 0 | The package unit target as a floor until #2531 sets measured ones (use those if merged first); the only non-private member is `Create()` with no parameter, so no guard target applies; no integration test drives the command factories. |
| `Services/TestSkeletonGenerator.cs` | 100 | 80 | 40 | 0 | 60 | Unchanged from phase 2. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: Encina, issue #2607, plan phase 3; phase 2 and #2305 merged.
TASK: Add the generate test command and the saga skeleton.
KEY RULES: keep the new command in its own file; escape markup; if GenerateCommand.cs already has per-file targets, never lower them; no guard file for sagas.
REFERENCE FILES: src/Encina.Cli/Commands/GenerateCommand.cs; tests/Encina.UnitTests/Cli/Commands/GenerateCommandTests.cs; src/Encina.Messaging/Sagas/LowCeremony/SagaDefinition.cs.
```

</details>

### Phase 4: Notification end-to-end proof and documentation (PR 4)

> **Size**: 7 files, about 400 lines. `Fixes #2607`.

<details>
<summary><strong>Tasks</strong></summary>

1. `tests/Encina.IntegrationTests/Cli/Services/NotificationScaffoldingEndToEndTests.cs`: scaffold a console project with `ProjectScaffolder`, add a notification with `CodeGenerator.GenerateNotificationAsync`, compile with Roslyn, load the assembly, call `AddEncina(assembly)`, build with `ValidateOnBuild` and `ValidateScopes`, publish an instance and assert `Right` and that the generated handler is registered. A failure here is a generator or registration defect to fix in this PR if it is in the notification template, otherwise reported.
2. Through `docs-writer`: `docs/features/cli-scaffolding.md` (usage of `generate test`; if #2528 has created a CLI guide, extend it instead) `docs/INVENTORY.md` and the package README the issue ticks (`src/Encina.Cli/README.md`; #2528 creates it, so edit it if it exists, otherwise create it here with the scaffolding commands). `ROADMAP.md` is not edited: its CLI rows belong to #2529.
3. Justification files for load and benchmark (`.md` in the test projects): a one-shot file generator, not concurrent and not a hot path.

No `src/` file changes, so no coverage target changes.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: Encina, issue #2607, plan phase 4; choice 10.
TASK: Prove generate notification end to end and document generate test.
KEY RULES: execute real code; no sleeps; documentation through docs-writer; do not fix #2526 here.
REFERENCE FILES: tests/Encina.IntegrationTests/Cli/Services/ProjectScaffolderCompilationTests.cs; src/Encina/Core/ServiceCollectionExtensions.cs; src/Encina/Dispatchers/MediatorAssemblyScanner.cs.
```

</details>

---

## Research

### Standards and specifications

| Standard | Relevance |
|----------|-----------|
| `AGENTS.md` section 9 | Test types, Arrange-Act-Assert, Shouldly, one behavior per test |
| SPEC-000 REQ-030 | The CLI children are in 1.0 |
| Decision U1 (2026-10-21, on #2518 and #2520) | Scaffolding scope: `new`, `generate`, `add` |
| ADR-058 | This child is standalone |

### Existing infrastructure to leverage

| Component | Location | Use |
|-----------|----------|-----|
| `CodeGenerator`, `GenerationResult` | `src/Encina.Cli/Services/CodeGenerator.cs` | Result type and templates under test |
| `GenerateCommand` | `src/Encina.Cli/Commands/GenerateCommand.cs` | Parent command |
| `ProjectScaffolder` | `src/Encina.Cli/Services/ProjectScaffolder.cs` | Project for the end-to-end proof |
| `EitherShouldlyExtensions.ShouldBeSuccess` | `src/Encina.Testing.Shouldly/` | Assertions in skeletons |
| `BuiltSagaDefinition<TData>.StepCount` | `src/Encina.Messaging/Sagas/LowCeremony/SagaDefinition.cs` | Saga assertion |
| Roslyn compile test | `tests/Encina.IntegrationTests/Cli/Services/ProjectScaffolderCompilationTests.cs` | Compile check pattern |

### Event ID allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Cli` | none | Console file generator with no `[LoggerMessage]`; no range requested |

### Estimated file count

| Category | Files |
|----------|-------|
| Production source (new and edited) | 5 |
| Tests and project files | 12 |
| Coverage manifest and changelog | 4 |
| Documentation and justification files | 4 |

---

## Combined AI Agent Prompts

<details>
<summary><strong>All phases</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10, C# 14, nullable, pre-1.0. Issue #2607: test skeletons for the encina tool and a proven generate notification. Standalone scaffolding (ADR-058); no command host.
IMPLEMENTATION OVERVIEW: PR 1 argument checks in generated handlers (choice 7); PR 2 TestSkeletonGenerator and name validation; PR 3 the generate test command and the saga kind (after #2305); PR 4 notification end-to-end test and documentation.
KEY PATTERNS: apply the maintainer's answers to the Dilemmas first; validate names before building paths; check all targets before writing; escape markup; compile generated output in tests; each PR at most 15 files and 1500 lines with its own tests; manifests and changelog through mechanical-fixer.
REFERENCE FILES: docs/plans/cli-scaffolding-test-generation-implementation-plan-2607.md; src/Encina.Cli/; src/Encina.Testing.Shouldly/; tests/Encina.IntegrationTests/Cli/.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | Writes source files only. |
| 2 | OpenTelemetry | ❌ N/A | No runtime operation to trace. |
| 3 | Structured Logging | ❌ N/A | Console output only. |
| 4 | Health Checks | ❌ N/A | No dependency. |
| 5 | Validation | ✅ | Phase 2: names and namespaces validated before any write. |
| 6 | Resilience | ❌ N/A | No external system. |
| 7 | Distributed Locks | ❌ N/A | No shared state. |
| 8 | Transactions | ❌ N/A | File writes are not transactional; both targets are checked first. |
| 9 | Idempotency | ✅ | Phase 2: a second run fails unless forced (choice 9). |
| 10 | Multi-Tenancy | ❌ N/A | No tenant data. |
| 11 | Module Isolation | ❌ N/A | No module scoping. |
| 12 | Audit Trail | ❌ N/A | Scaffolding is not an audited operation. |

---

## Prerequisites & Dependencies

| Item | State | Effect |
|------|-------|--------|
| #2605, ADR-058 | Closed, accepted | The issue's blocker is cleared |
| #2305 | Open | Blocks the saga kind (phase 3): a skeleton cannot compile against a saga that does not |
| #2522 | Open | Its validator is shared with choice 3; whichever lands first provides it |
| #2521, #2525 | Open | Same behaviours in the older generators; not fixed here |
| #2526 | Open | Registration added by `encina add` (choice 10) |
| #2531 | Open | Per-file targets of the command files |
| #201 and #365 plans | Merged on `main` | Both edit `GenerateCommand.cs`; rebase, do not duplicate `--with-tests` for slices |
| #2983 plan | Not on `main` | Only the reserved local verb `generate`; no code dependency |

**Note**: the issue's "Code coverage >= 85%" criterion is replaced by the per-file targets above (`AGENTS.md` section 9).

## Next Steps

1. The maintainer answers the Dilemmas (choices 4 to 11) when work starts.
2. Fix #2305, then run phases 1 to 4 in order.
3. Update the issue's acceptance criteria for the per-flag targets and for the `encina add` wording if choice 10 is answered A.

# Implementation Plan: `Encina.Cli` command host, shared command contract and module command registration

> **Issue**: [#2983](https://github.com/dlrivada/Encina/issues/2983) (parent EPIC [#2614](https://github.com/dlrivada/Encina/issues/2614))
> **Type**: Feature
> **Complexity**: High (17 PRs, 2 new packages)
> **Estimated Scope**: about 10,000 changed lines (about 3,800 production, 6,200 tests and docs)
> **Decided by**: [ADR-058](../architecture/adr/058-encina-cli-command-architecture.md) (D2 = D + E, D7 = a, D14 = d, D21 = b)
> **Blocks**: #2608, #2609, #2610, #2611, #2612, #3025, #3341 phase 4
> **Related**: #2972 (administration surface), #2519 (startup project handling), #2526 (`add` registers nothing), #2607 (scaffolding, does not need the host)
> **Code read**: `origin/main` at `0fd4471b2`

---

## Summary

Today `src/Encina.Cli` is a `dotnet tool` (`ToolCommandName` `encina`) with three scaffolding command factories (`NewCommand`, `GenerateCommand`, `AddCommand`) registered in `Program.cs`. It never starts the user's application. None of the ADR-058 type names (`IEncinaCommand`, `AddEncinaCommand<T>()`) exists in `src/`.

This plan builds what the in-app commands presuppose:

1. A transport-neutral **command contract** that a module implements once, and that the console host and the administration surface (#2972) both read.
2. **Module registration** through the module's own `AddEncina*` method, inert unless commands are enabled.
3. The **in-app command host**: one opt-in line, startup checks without processors, operator identity, tenant and permission gates, dry-run and confirmation, audit.
4. **Forwarding** in the global tool: locate the startup project, launch it as a child process in command mode, relay the exit code.

It ships no operator command of its own beyond the catalogue help text, and no administration interface (`IOutboxAdministration` and the like): those belong to #2608 to #2612.

**Provider category**: none. The host has no store of its own; it uses `IOperationAuditStore` and `IReadAuditStore` abstractions, which the 10 database providers already implement. **Affected packages**: two new (`Encina.Cli.Abstractions`, `Encina.Cli.Hosting`, names per choice 1), `Encina.Cli`, `Encina` (two marker interfaces), `Encina.Messaging`, `Encina.Security.ABAC`, `Encina.Security.BreakTheGlass`, `Encina.Audit.Marten`, `Encina.Marten.GDPR`, `Encina.SignalR`, `Encina.Compliance.GDPR`, `Encina.Compliance.AIAct`, `Encina.Security.Audit`, `Encina.OpenTelemetry`.

### Rules already settled (not asked again)

| Rule | Source |
|------|--------|
| Commands that touch data run in the application's real container; the tool launches the startup project as a child process | ADR-058 D2 |
| A module contributes commands through its own `AddEncina*` method; only registered modules contribute | ADR-058 D7, D8 |
| Processors and hosted services do not run in command mode; the ADR-050 requirement validators still run | ADR-058 D6 |
| Mutating commands are dry-run by default and execute only on explicit confirmation | ADR-058 D10 |
| Fail closed when context is missing; the only opt-out is explicit and logged | ADR-058 D13, `AGENTS.md` section 3 |
| Operator logs in against the application's own OIDC provider (Device Authorization Grant preferred, password prompt last resort, client credentials for automation); no provider configured means denied | ADR-058 D14 |
| `--tenant` is explicit and the identity must have access to it; the OS user is audit context only | ADR-058 D14 |
| Mutating executions are recorded in `IOperationAuditStore`, written ahead and awaited; an audit failure fails the command; entries hold codes and types, never `EncinaError.Message` | ADR-058 D15 to D17 |
| Outside Development, no persistent audit store means startup failure, with an explicit logged opt-out | ADR-058 D18 |
| Reads of personal data go to `IReadAuditStore` when read audit is enabled | ADR-058 D19 |
| Each command declares in the contract whether it may be invoked remotely, default no | Maintainer decision D7 on #2972, 2026-11-04 |
| The surface gates each command on a closed per-command permission, so the contract carries it | Maintainer decision D13 on #2972, 2026-11-04 |
| Tenantless commands that touch no tenant data run without a tenant; a platform-operator permission with a mandatory reason may address all tenants; never an `AllTenants` boolean | Maintainer decision D22 on #2972, 2026-11-04 |

### The shared command contract (this plan owns it)

Later plans (#2608 to #2612, #3025, #3341, the surface) cite this section. Names and shapes follow the **recommended** options of choices 1, 2, 5, 6, 7, 11, 13 and 16; while those are pending, a later plan cites them as "the #2983 contract" and adopts the maintainer's answers.

Package `Encina.Cli.Abstractions`, namespace `Encina.Cli.Abstractions`. It references `Encina`, `Microsoft.Extensions.DependencyInjection.Abstractions` and nothing else: no `System.CommandLine`, no ASP.NET Core.

```csharp
public interface IEncinaCommand { }

public interface IEncinaQueryCommand : IEncinaCommand
{
    Task<Either<EncinaError, CommandOutput>> ExecuteAsync(
        CommandInvocation invocation, CancellationToken cancellationToken);
}

public interface IEncinaMutatingCommand : IEncinaCommand
{
    Task<Either<EncinaError, CommandPlan>> PlanAsync(
        CommandInvocation invocation, CancellationToken cancellationToken);

    Task<Either<EncinaError, CommandOutput>> ExecuteAsync(
        CommandInvocation invocation, CommandPlan plan, CancellationToken cancellationToken);
}

// One to three lowercase segments: new CommandName(["describe"]), new CommandName(["outbox", "list"]),
// new CommandName(["audit", "resolution", "show"]). Comparison is ordinal.
public sealed record CommandName(IReadOnlyList<string> Segments);

public enum CommandTenancy { None = 0, Tenant = 1, Platform = 2 }

public enum StartupRequirementMode { Enforce = 0, Collect = 1 }   // Collect: read-only commands only

public sealed record CommandDescriptor
{
    public required CommandName Name { get; init; }
    public required string Summary { get; init; }
    public required string Module { get; init; }        // owning package, e.g. "Encina.Messaging"
    public required string Category { get; init; }      // a CommandCategories constant or a module's own value
    public required string Permission { get; init; }    // closed, per-command; blank is rejected
    public required CommandTenancy Tenancy { get; init; }
    public bool Irreversible { get; init; }
    public bool ReadsPersonalData { get; init; }
    public bool AllowRemote { get; init; }              // default false
    public StartupRequirementMode StartupRequirements { get; init; } // default Enforce
    public IReadOnlyList<string> RequiredInitializers { get; init; } = [];  // keys of IEncinaCommandInitializer
    public IReadOnlyList<CommandParameter> Parameters { get; init; } = [];
}

public static class CommandCategories
{
    public const string ReadOnly = "read-only";
    public const string MessagingOperations = "messaging-operations";
    public const string Schema = "schema";
    public const string EventSourcing = "event-sourcing";
    public const string Compliance = "compliance";
}

public static class CommandPermissions
{
    public const string PlatformOperator = "encina.platform.operator";   // required by every Platform command
}

public enum CommandParameterType { Text, Integer, Boolean, Timestamp, Identifier }

public sealed record CommandParameter(
    string Name, CommandParameterType Type, string Description,
    bool Required = false, bool Positional = false, bool Repeatable = false);

public sealed record CommandInvocation(
    CommandName Name,
    IRequestContext Context,                              // actor and tenant, set by the host
    IReadOnlyDictionary<string, IReadOnlyList<string>> Arguments,   // validated; one value unless Repeatable
    string? Reason,
    IReadOnlyList<string> StartupFindings);               // codes of failed requirements; empty unless Collect

public sealed record CommandPlan(
    int AffectedCount, IReadOnlyList<string> AffectedIds,
    string? ConfirmationSubject = null);                  // the value an operator types for an irreversible command

public enum CommandOutputStatus { Ok = 0, Partial = 1, Failed = 2 }   // Failed: rows printed, exit code 1

public sealed record CommandDocument(string Name, string MediaType, string Content, bool Sensitive = false);

public sealed record CommandOutput(
    IReadOnlyList<string> Columns, IReadOnlyList<IReadOnlyList<string?>> Rows,
    CommandOutputStatus Status = CommandOutputStatus.Ok,
    IReadOnlyList<CommandDocument>? Documents = null);

public sealed record CommandRegistration(CommandDescriptor Descriptor, Type CommandType);

public interface ICommandCatalog
{
    IReadOnlyList<CommandRegistration> Commands { get; }
    Either<EncinaError, CommandRegistration> Find(CommandName name);
}

// Reads the application's service descriptors (the collection captured when commands are enabled);
// used by the persistent-audit gate and by commands such as describe and doctor:
public interface IApplicationServiceDescriptors
{
    IReadOnlyList<ServiceDescriptor> Descriptors { get; }
}

// Core package `Encina`: hosted services that command mode runs (never StartAsync of the others):
public interface IEncinaStartupRequirement : IHostedService { }            // always run; a failure refuses the command
public interface IEncinaCommandInitializer : IHostedService { string Key { get; } }   // run when a command lists its Key

// Module authors, inside their AddEncina* method. The factory runs when commands are enabled, so a
// permission can come from the module's options and a tenancy from what is registered:
public static IServiceCollection AddEncinaCommand<TCommand>(
    this IServiceCollection services, Func<IServiceProvider, CommandDescriptor> descriptor)
    where TCommand : class, IEncinaCommand;

public static IServiceCollection AddEncinaCommand<TCommand>(
    this IServiceCollection services, CommandDescriptor descriptor)
    where TCommand : class, IEncinaCommand;

// Registrations that exist only when commands are enabled (administration interfaces, ADR-058 D21):
public static IServiceCollection AddForEncinaCommands(
    this IServiceCollection services, Action<IServiceCollection> configure);

// Enables everything recorded above, in any order; used by command mode, the surface and DI tests:
public static IServiceCollection EnableEncinaCommands(this IServiceCollection services);
```

Rules a module author and a later plan can rely on:

- A command class is registered `Scoped` by its concrete type and resolved from one scope per execution.
- The command receives actor and tenant only through `CommandInvocation.Context`. It reads no tenant from arguments, environment or operating system, and it cannot tell which host invoked it.
- The host has already authenticated, authorized, validated arguments, confirmed and written the write-ahead audit record before `ExecuteAsync` of a mutating command runs. `PlanAsync` writes nothing.
- `AffectedIds`, `Columns` and `Rows` carry identifiers, types, statuses, timestamps and error codes; never a message body or `EncinaError.Message`. Control characters in a cell are escaped by the renderer.
- Free text (DDL of `db script`, a record of processing, an export) goes in `CommandDocument`, which the renderer prints verbatim. A document marked `Sensitive` is never printed to the terminal: the host writes it only to the file named by `--out`, created with `CreateNew` and owner-only permissions, and refuses the command when `--out` is missing. Whether an export marks its document `Sensitive` is the choice of #2612.
- `CommandOutputStatus.Failed` prints the rows and exits with code 1 (a `doctor` or `db verify` that found problems); `Partial` exits with 5; a `Left` exits per its category. This lets a command report every finding as rows and still fail.
- The descriptor factory is evaluated once, when commands are enabled; a null, blank or invalid result throws then. A command that needs a permission only when another module is registered (the platform permission when multi-tenancy is registered) decides it in the factory.
- `Tenancy = Platform` requires `CommandPermissions.PlatformOperator` and `--reason`, is refused for an identity that carries a tenant claim, and the context it runs in carries no tenant.
- A command whose descriptor lists an initializer key runs after the host has started that `IEncinaCommandInitializer` (for example the one that fills the in-memory processing-activity registry); an unknown key fails startup. Initializers are not run for commands that do not list them.
- `StartupRequirements = Collect` is accepted only on read-only commands; the host runs every requirement, passes each failed requirement's error code in `StartupFindings` and does not refuse the command. `Enforce` (the default) refuses the command on any failure.
- Every command, `Collect` or not, still passes the identity, tenant, permission and audit gates.
- A command returns `Either`; the host renders a `Left` as its code only.
- A command that cannot honour the plan it is given (rows changed) returns a `Conflict` error and changes nothing; row-level guards belong to the administration implementations (#2972 D32).
- Registration throws at startup when the descriptor lacks a permission, a name or a module, when a `Query` command declares `Irreversible`, or when two command types share a `CommandName`.

### What the dependent issues and plans ask of the contract

Checked on 2026-12-09 against the bodies of #2608 to #2612 and the merged #3025 and #3341 plans.

| Need | Source | Met by |
|------|--------|--------|
| Three-segment names (`audit resolution show`) | #3025 | `CommandName.Segments` |
| A repeatable argument (`--event <guid>...`) | #3025 | `CommandParameter.Repeatable`, `Arguments` values are lists |
| A permission read from the module's options, and the platform permission only when multi-tenancy is registered | #3025 choice 7, #3049 `ResolutionPermission` | Descriptor factory; `CommandPermissions.PlatformOperator` |
| Findings reported as rows with a non-zero exit (`doctor`, `db verify`) | #2608, #2609 | `CommandOutputStatus.Failed` |
| `doctor` runs although a start-up requirement fails (its Dilemma D4) | #2608 | `StartupRequirementMode.Collect` and `StartupFindings`; whether `doctor` uses it is #2608's choice |
| `doctor` rebuilds the provider from the registrations (its Dilemma D2) | #2608 | `IApplicationServiceDescriptors` |
| `describe` lists modules, handlers and pipeline order | #2608 | Reads the container through its own registration; no contract change |
| DDL as free text, a record of processing, an export | #2609, #2612 | `CommandDocument`, `--out` and `Sensitive` |
| Tenancy `None`, `Tenant` or `Platform` per command | #2608, #2609, #2612 | `CommandTenancy` |
| `compliance ropa` must not print an empty registry | #2612 | `RequiredInitializers` and `IEncinaCommandInitializer` |
| Categories the application can enable (read-only, messaging operations, compliance) | #2972 D7 (c) | `CommandDescriptor.Category`, `CommandCategories` |
| Typing the subject id for an irreversible command | choice 6 | `CommandPlan.ConfirmationSubject` |
| Administration interfaces absent from business code | ADR-058 D21, #2609, #2610 | `AddForEncinaCommands`, `EncinaAdministrationKey` |
| Stream output without bodies | #2611 D4 | Rows carry metadata only; a payload would be a `Sensitive` document |

Not covered, by design: a contract concept of "the command prompts the operator" (the host owns every prompt) and any command-line library type.

### Error codes (all new, `ErrorCategory` per ADR-062)

| Code | Category | When |
|------|----------|------|
| `cli.command.not_found` | `InvalidRequest` | Unknown command name typed by the operator |
| `cli.command.name_collision` | `Internal` | Two command types share a name |
| `cli.command.descriptor_invalid` | `Internal` | Descriptor lacks a required value |
| `cli.arguments.invalid` | `Validation` | Missing, unknown or ill-typed argument |
| `cli.tenant.required` | `InvalidRequest` | Tenant-scoped command without `--tenant` |
| `cli.tenant.reserved` | `Validation` | `--tenant default` (reserved segment) |
| `cli.tenant.access_denied` | `Forbidden` | Identity has no access to the tenant |
| `cli.auth.not_configured` | `Forbidden` | No OIDC provider configured |
| `cli.auth.login_failed` | `Unauthenticated` | Login refused, expired or token invalid |
| `cli.auth.provider_unavailable` | `Unavailable` | Identity provider unreachable or timed out |
| `cli.permission.denied` | `Forbidden` | Permission missing |
| `cli.confirmation.required` | `InvalidRequest` | Non-interactive execution without confirmation (ADR-062 R2: no `FailedPrecondition` before #3420) |
| `cli.confirmation.plan_changed` | `Conflict` | Confirmed digest differs from the current plan |
| `cli.audit.unavailable` | `Internal` | Audit write failed (ADR-062 R4: store failures are `Internal`) |
| `cli.tenant.platform_conflict` | `Forbidden` | A `Platform` command run by an identity that carries a tenant claim |
| `cli.document.sensitive_requires_file` | `InvalidRequest` | A `Sensitive` document with no `--out` |
| `cli.initializer.unknown` | `Internal` | A descriptor lists an initializer key nobody registered |
| `cli.audit.store_not_persistent` | `Internal` | Outside Development with the in-memory store |
| `cli.command.failed` | `Internal` | A command threw (logged through `ForLogging()`) |
| `cli.app.project_not_found` | `InvalidRequest` | Startup project cannot be located or is ambiguous |
| `cli.app.not_command_host` | `Internal` | The application never confirmed command mode (a configuration fault) |

Cancellation propagates as `OperationCanceledException` and is not turned into a success.

---

## Design Choices

Choices 3, 4 and 17 are Settled or Trivial. All others (1, 2, 5 to 16 and 18 to 21) are Dilemmas left to the maintainer, who decides them when work starts; the phases are written for the recommended options. The issue's dilemmas D9, D11, D12, D24, D25 and D28 are choices 1, 5, 6, 7, 8 and 9.

<details>
<summary><strong>1. Package shape and name (D9)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| A) One package `Encina.Cli.Hosting` holding host and contract | Smallest surface | Every module with a command references the host and its token libraries |
| B) Contract in core `Encina`, host in a new package | Modules find it without a new reference | Burdens every user with CLI concepts (pay-for-what-you-use) |
| **C) `Encina.Cli.Abstractions` (contract) plus `Encina.Cli.Hosting`** | Modules and `Encina.Admin` reference the contract without any command-line or token library | One more package, README, manifest |
| D) Each module package ships its own host pieces | Cohesion | A command-line dependency in every module |
| E) One `Encina.X.Cli` satellite per module over C | Strictest opt-in | Multiplies packages and manifests |

### Chosen Option: **C (recommended, pending the maintainer)**

### Rationale

- A wins when no remote surface will ever read the catalogue. B wins when nearly every application uses commands. C wins because `Encina.Admin` (#2972 D3 = b) must reference the contract without a command-line library. D wins for a module that is only ever used from the console. E wins when a module's commands need dependencies the module itself must not carry.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. When command registrations take effect</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| A) `AddEncinaCommand<T>` registers the command type at once | Simplest | A command that depends on an administration interface (registered only when commands are enabled, ADR-058 D21) fails `ValidateOnBuild` in a host that never uses commands |
| **B) The call records a contribution; command types and `AddForEncinaCommands` actions are materialized only when commands are enabled, in any registration order** | A normal run is untouched; administration interfaces never appear in it; order independent | One more indirection; the DI test must call `EnableEncinaCommands` |
| C) Commands resolve optional dependencies at run time | No hook | Missing registrations surface only when a command runs |

### Chosen Option: **B (recommended, pending the maintainer)**

### Rationale

- A wins when no command needs a conditionally registered dependency. B wins when D21 interfaces must be absent from business code and `ValidateOnBuild` must still prove completeness. C wins when a command must degrade rather than fail.
- Command mode is detected from the process arguments (the first application argument is the reserved verb `encina`), so no environment variable is needed and a published container can be operated with `dotnet App.dll encina ...`.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Error rendering on the terminal (D23)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Error code, a fixed generic title and a trace id** | No free text can leak; same shape as the surface needs | Less diagnostic detail on screen |
| B) Code plus `EncinaError.Message` | Easier diagnosis | Messages may carry personal data into terminals, CI logs and shell history |

### Chosen Option: **A — code only**

### Rationale

- The message rule forbids B for logs and plaintext output, and a terminal in CI is a log.

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (`EncinaError.Message` never reaches logs or plaintext storage); issue #2983 D23

</details>

<details>
<summary><strong>4. How the tool locates the startup project (D4)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `--project` and `--startup-project`, else the single project file in the current folder; anything ambiguous is an error** | Same convention as `dotnet ef`; never guesses | The operator types a path in a multi-project folder |
| B) Search ancestor folders and take the first project | No typing | Repeats the #2519 defect and could operate the wrong application |

### Chosen Option: **A — the `dotnet ef` convention**

### Rationale

- The issue records D4 as Trivial. The locator is new code and never walks ancestors; fixing `PackageManager` stays with #2519.

**Class:** Trivial
**Settled by:** issue #2983 D4 (Trivial: follow the `dotnet ef` convention); #2519

</details>

<details>
<summary><strong>5. How dry-run is expressed in the contract (D11)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Two phases: `PlanAsync` returns the changes, `ExecuteAsync` applies them; the host owns the flags** | Uniform dry-run; the plan can be hashed and bound to the confirmation; one audit record per plan | Module authors write two methods |
| B) Each command parses its own flags | Simple for one command | Drifts across many commands; a command can forget |
| C) An `IsMutating` marker, one `Run`, host enforces the flags | A command cannot skip confirmation | No plan to show or bind |
| D) Dry-run as a context flag every store call honours | Exact semantics | Every store on 10 providers must support it |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins when the confirmation must be bound to what will change (#2972 threat T-29) and the same contract serves a remote surface. B wins for a single command. C wins when commands cannot describe their effect cheaply. D wins when dry-run must exercise the real SQL.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Confirmation mechanism (D12)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| A) Interactive prompt; refuse when non-interactive | Human operators | No automation |
| B) `--yes` flag, no prompt | Scripts and CI | One stray flag executes |
| C) Prompt, `--yes` in CI | Both | A stray `--yes` in a script |
| D) Irreversible commands require typing the subject id, others a plain yes | Protects `gdpr erase` | More friction; no automation path |
| **E) D for interactive use; non-interactive execution requires `--confirm <digest>` printed by a previous dry-run** | Automation is bound to the exact plan; a stale script fails | Two calls in automation |

### Chosen Option: **E (recommended, pending the maintainer)**

### Rationale

- A wins when nothing is automated. B wins for throwaway environments. C wins for low-risk commands. D wins when irreversible commands are never automated. E wins when automation exists and the plan may change between preview and execution.
- The digest is SHA-256 over a length-prefixed, presence-flagged encoding of actor, tenant, command name, arguments, affected count and affected ids, so no two different inputs encode alike; a tenantless command sets the tenant flag to absent instead of using a string.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. Command naming and collisions (D24)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| A) Flat top-level names as in the EPIC | Short | Third-party modules collide silently without a rule |
| **B) One to three segments (`describe`, `outbox list`, `audit resolution show`); a duplicate full name is a startup error; the tool's exact local command paths are reserved** | Matches the EPIC examples and the merged #3025 plan; extensible | A module cannot add a command path the tool already owns |
| C) A mandatory prefix per module | No collisions | Longer to type |

### Chosen Option: **B (recommended, pending the maintainer)**

### Rationale

- A wins for a closed set of first-party commands. B wins when third parties add commands. C wins when many modules offer the same verbs.
- Local paths that never forward: `new`, `generate` (and its subcommands), `add` (and its subcommands), `--help`, `--version`, plus the exact command paths a later plan adds to `Encina.Cli`. A local group name alone reserves nothing; the `projections` overlap with #329 and #2611 is choice 21.

**Class:** Dilemma

</details>

<details>
<summary><strong>8. Output and exit codes (D25)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| A) Human text only | Smallest | Pipelines must scrape |
| B) Text plus `--format json` | CI friendly | Scripts cannot tell denial from failure |
| C) One exit-code table, text only | Scripts can branch | No structured output |
| **D) B and C together** | Both | A JSON shape to document and test |

### Chosen Option: **D (recommended, pending the maintainer)**

### Rationale

- A wins for human-only use. B wins when only data matters. C wins for shell scripts. D wins for `doctor` in a pipeline and for auditing automation.
- Proposed table: 0 success (including a dry-run); 1 command failed (including output with `Failed` status, whose rows are still printed); 2 usage or validation; 3 denied (identity, tenant, permission, configuration); 4 audit failure; 5 partial result; 6 confirmation required or plan changed.

**Class:** Dilemma

</details>

<details>
<summary><strong>9. Testing the tool-to-application handshake (D28)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| A) In-process: the host runs against a test `IHost` | Fast, deterministic | Misses launch, path and environment faults |
| B) A sample application launched as a real subprocess | Catches launch faults | Slow; child-process lines are not covered |
| **C) Both: A on every PR, B for a few cases** | Confidence | More CI time |

### Chosen Option: **C (recommended, pending the maintainer)**

### Rationale

- A wins for iteration speed, B for fidelity, C when the launch itself is the riskiest part, which it is here.

**Class:** Dilemma

</details>

<details>
<summary><strong>10. Shape of the opt-in and protection against an application that did not opt in</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| A) One line replaces `app.Run()`: `return await app.RunEncinaCommandsAsync(args, options => ...);`; in command mode `AddEncinaCommand` also adds a lifecycle guard that throws in `StartingAsync`, and the tool waits for a handshake file | One line (ADR-058 D2); a forgotten line fails before any hosted service starts; no output parsing | An application with no command module and no line runs `app.Run()`, with its processors, until the handshake timeout |
| **A+) A, and the tool refuses before launching any startup project whose `dotnet msbuild -getItem:PackageReference,ProjectReference` output lacks `Encina.Cli.Hosting` (directly or through a project reference)** | An application that cannot host commands is never started; the guard and handshake remain for a project that references the package but forgot the line | One msbuild call per command; a transitive reference is found only through the item list |
| B) A builder line that registers a service which runs the command during host start, `app.Run()` unchanged | No change to the run line | Runs inside the start sequence; ordering against other lifecycle services is fragile |
| C) Two lines, one registration and one run | Explicit registrations | Not the one line of ADR-058 D2 |

### Chosen Option: **A+ (recommended, pending the maintainer)**

### Rationale

- A wins when the hosting package is always referenced. A+ wins when a forgotten line or a missing package must never start processors against production data. B wins when `Program.cs` has code after `Build()` that cannot be skipped. C wins when options must be registered in DI before `Build()`, and needs an ADR-058 amendment.
- With A, code in `Program.cs` between `Build()` and the run line still executes in command mode; the guide says so.

**Class:** Dilemma

</details>

<details>
<summary><strong>11. Which start-up work runs in command mode (how D6 is done)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The host never calls `IHost.StartAsync`; it runs `IStartupValidator`, every hosted service marked `IEncinaStartupRequirement`, and only the `IEncinaCommandInitializer` services whose key a command lists; an architecture test fails for any `IHostedService` or `IHostedLifecycleService` in `src/` that is neither marked nor on an explicit not-a-requirement list** | Nothing else can start by accident; each requirement is explicit; a new unmarked check is caught | Each existing requirement check must be marked; metrics, telemetry export and seeding do not run |
| B) Remove all non-requirement `IHostedService` descriptors before build | No marker | Needs a hook before `Build()` and a list of types to keep |
| C) Start the host and have each processor check a command-mode flag | Normal start-up | Application and third-party hosted services still run, including the web server |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins when "nothing runs unless it must" is the safety property. B wins when requirement checks cannot be marked (third-party packages). C wins when initialisation work is required for commands to behave as production does.
- Requirements to mark (found by searching `IHostedService` and `IHostedLifecycleService` on `origin/main`, not by class-name suffix): `PipelineOrderValidationHostedService` (core), `RecoverabilityRegistrationCheck` and `DelayedRetryStartupCheck` (`Encina.Messaging`), `OperationAuditMaskingStartupValidator` (`Encina.Security.Audit`, which the host's own audit writes depend on), `ABACEnforcementModeStartupCheck`, `ABACDecisionAuditStartupCheck` (`Encina.Security.ABAC`), `BreakTheGlassStartupValidator`, `AuditProjectionErrorPolicyStartupGuard` (an `IHostedLifecycleService`, run through `StartingAsync`), `CryptoShreddingStartupValidationHostedService` (`Encina.Marten.GDPR`: stops the host when personal data would be stored in plaintext or kept out of erasure) and `SignalRAllowListStartupCheck` (`Encina.SignalR`). Each is read at brief time again; the architecture test is the list's guarantee.
- Initializers: `GDPRAutoRegistrationHostedService` (key `gdpr.processing-activities`, needed by `compliance ropa`) and `AIActAutoRegistrationHostedService` (key `aiact.systems`) are marked in this plan; the others of the same shape (retention, data residency, purpose, consent, DSR, anonymization, DPIA, lawful basis) are marked by the plan of the first command that needs them, so no command ever prints an empty registry as success.
- Telemetry providers started by a hosted service export nothing in command mode unless the host resolves them; phase 4 records this limit in the README.

**Class:** Dilemma

</details>

<details>
<summary><strong>12. Operator login configuration and token cache</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Explicit `CommandHostOptions` (authority, client id, scopes) and a token cache in the operating system's protected store (package `Microsoft.Identity.Client.Extensions.Msal`, which offers a cross-platform protected storage independent of MSAL's login flows)** | Nothing guessed; a session survives between commands | A platform-specific cache dependency |
| B) Explicit options and a cache file readable only by the user | Portable | Tokens at rest protected only by file permissions |
| C) Read authority and audience from the application's JWT bearer options | No duplicate configuration | Needs ASP.NET Core; the application's audience is not a CLI client |
| D) No cache: log in for every command | Nothing at rest | ADR-058 says the session lasts as long as the token |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins on operator workstations. B wins on headless Linux hosts without a secret service. C wins for a single web application that must not repeat settings. D wins for high-assurance deployments and needs the ADR wording relaxed.
- The access token is validated (signature, issuer, audience, expiry) before it becomes a `ClaimsPrincipal`, and runs through `IRequestContextScopeFactory.RunAsPrincipalAsync`. The client secret of automation comes from an environment variable, never an argument; options holding it are `[JsonIgnore]` and override `ToString()`.

**Class:** Dilemma

</details>

<details>
<summary><strong>13. What the console enforces for tenant and permission</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Require the descriptor permission; for `Tenant` commands require the identity's tenant claim to equal `--tenant` (a missing claim denies); a `Platform` command needs `CommandPermissions.PlatformOperator`, `--reason` and an identity with no tenant claim; no override, no core change** | Fail closed; same permissions as the surface; every context is opened with `RunAsPrincipalAsync` unchanged | An operator of several tenants needs a token per tenant or the platform permission |
| B) A plus an application-registered `IOperatorTenantAccess` that may allow a different `--tenant`, and a new member of `IRequestContextScopeFactory` (core interface, one implementation `RequestContextScopeFactory` and test doubles to list at brief time) that sets the tenant after the host's access decision | Operators of several tenants without the platform permission | A core interface change; the host decides tenant access, a new trust point |
| C) Authentication only; any tenant | Easy to adopt | Any logged-in user of the application can operate any tenant |
| D) Permission only; tenant taken on trust | Fewer parts | Cross-tenant access by any permitted operator |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins whenever the application issues tokens to ordinary users (patients, practitioners). B wins for a hosting provider whose staff operate selected tenants and must not hold the platform permission. C wins only for a single-tenant tool used by its author. D wins when every operator is a platform operator.
- Reason for the shape: `RunAsPrincipalAsync` refuses any `TenantId` option that differs from the principal's tenant claim (`RequestContextScopeFactory.cs:417-426`, ordinal) and fills the context with `principalTenant ?? options.TenantId`, so under A the claim and `--tenant` are equal by construction, and a `Platform` command is refused for an identity with a claim rather than silently carrying that tenant. `default` is a reserved tenant segment and is refused as `--tenant`, compared case-insensitively.

**Class:** Dilemma

</details>

<details>
<summary><strong>14. Audit shape: write-ahead, dry-runs and denials</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) An intent entry (new `AuditOutcome.Pending`) written and awaited before execution, then a completion entry; dry-runs and denials also recorded** | An interrupted command leaves evidence; same events as the surface (#2972 D18) | An enum value to add; more entries |
| B) Two entries using existing outcomes and a metadata phase | No enum change | Queries that count successes read intents as successes |
| C) One entry written before execution; no completion, dry-runs or denials | Least volume | The result is never recorded |
| D) The convention of `PersistentPolicyAdministrationPoint` (`src/Encina.Security.ABAC/Administration/PersistentPolicyAdministrationPoint.cs:720-760`): a `Success` entry first, then an `Error` entry referencing it if the work fails | An existing precedent; no enum change | A success entry is written for work that has not happened; a crash leaves a success with no result |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins for evidence of what ran. B wins if no store or report may change. C wins when volume matters more than evidence. D wins when following the code's existing convention matters more than an honest intent state.
- `Pending` is persisted by nine SQL store variants, MongoDB and the Marten projection, so phase 7b adds a real-store round-trip case to the existing operation-audit integration test of each.
- The entry carries `Action` = command name, `UserId`, `TenantId`, and metadata with the OS user, plan digest and affected count; `ErrorMessage` holds the error code only. If the completion write fails after execution, the command reports the audit failure exit code.

**Class:** Dilemma

</details>

<details>
<summary><strong>15. Environment of the child process</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `dotnet run --no-launch-profile`; environment variables as the operator has them; `--environment` to set it** | Missing environment means Production, so the audit gate stays strict | Developers pass `--environment Development` |
| B) Apply the launch profile, as `dotnet ef` does | Local convenience | A launch profile silently selects Development and relaxes gates |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins on shared and production machines. B wins for a purely local developer tool.

**Class:** Dilemma

</details>

<details>
<summary><strong>16. How a command declares and receives its arguments</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A declarative `CommandParameter` list; the host parses and validates; the command reads a validated dictionary** | No reflection; the console and the surface render the same schema | Typed access is manual |
| B) A typed request record bound by the host and validated through `ValidationOrchestrator` | Reuses validation providers | Binding by reflection; schema derived from the type |
| C) Raw arguments parsed by each command | Maximum freedom | No shared help; unusable for a remote surface |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins for small argument sets and two hosts. B wins when commands take rich structured input. C wins for a single console-only command.

**Class:** Dilemma

</details>

<details>
<summary><strong>17. EventId placement</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A new range `CliHosting` 70100-70149 in the Testing and tooling area** | Next free packed slot after the plans of #441 and #445 | A new range to register |
| B) The unused pre-zone block 7150-7199 reserved for `cli-1` | Already reserved | New blocks are born only in the 10000+ zone |

### Chosen Option: **A — 70100-70149**

### Rationale

- The field name follows the package name of choice 1; the block does not depend on it.
- 70000-70049 is #4007's, 70050-70059 is claimed by #441 and 70060-70089 by #445 (70090-70099 stays free); no plan on `origin/main` or on an open `docs/plan-*` head claims 70100-70149.

**Class:** Trivial
**Settled by:** `AGENTS.md` section 7; ADR-021 amendment (#4006)

</details>

<details>
<summary><strong>18. Whether a throwaway prototype is needed first (D36)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) No separate prototype; phase 8 starts with a day-1 experiment on `dotnet run` launch, exit code and handshake** | No discarded work | A wrong assumption surfaces after the host exists |
| B) A time-boxed prototype before phase 1 | Early evidence on launch behaviour | A step before any contract work |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins when the contract does not depend on the launch details. B wins if the child-process model itself is in doubt.

**Class:** Dilemma

</details>

<details>
<summary><strong>19. Keeping business code away from administration interfaces (ADR-058 D21)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Provider packages register them as keyed services under a public key constant, inside `AddForEncinaCommands`** | An unkeyed constructor parameter never resolves them, including when the surface enables them in a running application | A developer can still ask for the key on purpose |
| B) Plain registrations, conditional only | Simplest | When the surface is enabled, business code can inject purge and replay |
| C) A second container for commands | Hard boundary | Duplicate configuration; singletons diverge |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins when the surface runs inside the application. B wins for console-only use. C wins when isolation must be absolute. The key constant ships here; #2609 and #2610 register under it and test that an unkeyed resolve fails.

**Class:** Dilemma

</details>

<details>
<summary><strong>20. The password prompt of ADR-058 D14</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Not built: the Device Authorization Grant and client credentials only; an application whose provider offers neither cannot use commands** | Smaller; no password passes through the tool | ADR-058 keeps the prompt as a last resort, so an application with an older provider is denied |
| B) Built as a last-resort resource-owner-password login, off unless `CommandHostOptions.AllowPasswordLogin` is set and logged when used | Covers every provider | The terminal handles the password and the multi-factor step cannot happen in a browser |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins while every provider the reference application uses supports the device grant. B wins when an application's provider offers nothing else and operators must still log in. Under A the README states the limit; under B a phase 6d is added.

**Class:** Dilemma

</details>

<details>
<summary><strong>21. Who owns the `projections` command path (the #329 and #2611 overlap)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| A) The #329 plan renames its local `projections` group | #2611 keeps `projections rebuild`; in-app operations are primary | A change to a merged plan |
| B) #2611 uses another group name | #329 unchanged | Two groups for one subject |
| **C) Forwarding is decided per exact command path: a local group reserves only the paths it defines (`projections status`), and `projections rebuild` forwards to the application** | Both plans keep their names; no group is unreachable | The tool needs an exact local path list; one group name has local and in-app commands |
| D) `projections status` becomes in-app too, one group behind the application's gates | One audited path | Changes #329's design of reading the store directly |

### Chosen Option: **C (recommended, pending the maintainer)**

### Rationale

- A wins when in-app operations should be the only path. B wins when #329 must stay as merged. C wins when both commands are wanted and the maintainer accepts a group with two kinds of command. D wins when no direct store access is wanted at all. Open issue: #2611 (its own Dilemma D1 lists the same options); the answer is recorded in both plans.

**Class:** Dilemma

</details>

---

## Implementation Phases

Seventeen pull requests, in order: 1, 2, 3, 4, 5a, 5b, 5c, 6a, 6b, 6c, 7a, 7b, 7b2, 7c, 8a, 8b, 9. Each builds and passes alone. Per-file targets below are for the flags listed. A flag not shown is 0 only for a file the classifier of `--check-zeros --enforce` does not count for that flag: interfaces, enums and constants with no executable code, and top-level statements that a manifest entry does not name. Every `internal` member that takes a reference type counts for guard, and every class that implements a non-BCL interface counts for contract, so each such file carries a non-zero target and a named test in the same PR (`InternalsVisibleTo` for `Encina.UnitTests`, `Encina.GuardTests` and `Encina.ContractTests` is added to every new project). New package manifests set each package target to the lowest non-zero per-file value of that flag. Changelog fragment: one per PR with a user-visible change.

### Phase 1: Contract types (PR 1)

> **Size**: 15 files, about 800 lines.

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.Cli.Abstractions/Encina.Cli.Abstractions.csproj` (new; references `Encina`, DI abstractions, PublicApiAnalyzers; `InternalsVisibleTo` the test projects).
2. `IEncinaCommand.cs` (`IEncinaCommand`, `IEncinaQueryCommand`, `IEncinaMutatingCommand`), `CommandDescriptor.cs` (`CommandName`, `CommandTenancy`, `StartupRequirementMode`, `CommandDescriptor`, `CommandCategories`, `CommandPermissions`, `CommandParameterType`, `CommandParameter`), `CommandExecution.cs` (`CommandInvocation`, `CommandPlan`, `CommandOutputStatus`, `CommandDocument`, `CommandOutput`, `CommandRegistration`, `ICommandCatalog`, `IApplicationServiceDescriptors`). `CommandName` (one to three segments) and `CommandParameter` validate in their constructors (blank, whitespace, characters outside `a-z0-9-`). The two core interfaces `IEncinaStartupRequirement` and `IEncinaCommandInitializer` are in `Encina` (phase 5a).
3. `PublicAPI.Shipped.txt`, `PublicAPI.Unshipped.txt`, `Encina.slnx`, `.github/coverage-manifest/Encina.Cli.Abstractions.json`.
4. Project references in `Encina.UnitTests`, `Encina.GuardTests`, `Encina.ContractTests`.
5. Tests: `tests/Encina.UnitTests/Cli/Abstractions/CommandContractTypesTests.cs`, `tests/Encina.GuardTests/CLI/CommandContractGuardTests.cs`, `tests/Encina.ContractTests/Cli/CommandContractShapeTests.cs` (a sample query and mutating command compile and run against the interfaces). Changelog fragment.

| File | unit | guard | contract | Justification |
|------|------|-------|----------|---------------|
| `IEncinaCommand.cs` | 0 | 0 | 0 | Interfaces with no executable code. |
| `CommandDescriptor.cs` | 95 | 80 | 40 | Constructor validation is reachable by unit and guard tests; contract tests build descriptors. |
| `CommandExecution.cs` | 90 | 30 | 50 | Records; guard tests reach only the checked constructors; contract tests run sample commands. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina (.NET 10, C# 14, nullable, pre-1.0). Issue #2983, plan docs/plans/cli-command-host-implementation-plan-2983.md, section "The shared command contract". ADR-058.
TASK: Create package Encina.Cli.Abstractions with the contract types exactly as listed (apply the maintainer's answers to choices 1, 2, 5, 7 and 16 first), PublicAPI files, coverage manifest, slnx entry and unit, guard and contract tests.
KEY RULES: Either<EncinaError,T>; XML docs on every public member; no System.CommandLine or ASP.NET references; no [Obsolete]; CRAP <= 10; at most 15 files and 1500 lines; PublicAPI lines and manifest through mechanical-fixer.
REFERENCE FILES: docs/architecture/adr/058-encina-cli-command-architecture.md; src/Encina/Abstractions/IRequestContext.cs; .github/coverage-manifest/Encina.Cli.json.
```

</details>

### Phase 2: Registration and catalogue (PR 2)

> **Size**: 13 files, about 800 lines.

<details>
<summary><strong>Tasks</strong></summary>

1. `ServiceCollectionExtensions.cs`: both `AddEncinaCommand<TCommand>` overloads (descriptor value and descriptor factory), `AddForEncinaCommands`, `EnableEncinaCommands`, `EncinaAdministrationKey` constant. Idempotent; the same command type twice registers once. The factory is evaluated when commands are enabled.
2. `CommandContributions.cs` (internal: recorded contributions and the enabled marker), `CommandCatalog.cs` (internal sealed `ICommandCatalog`, singleton built from `CommandRegistration` instances without constructing commands), `ApplicationServiceDescriptors.cs` (internal sealed `IApplicationServiceDescriptors`, holding the collection captured when commands are enabled), `CommandContractErrors.cs` (codes of the registration errors, with categories). Command-mode detection from the process arguments sits in `CommandContributions.cs`, behind an internal seam for tests.
3. `PublicAPI.Unshipped.txt`, manifest, `README.md`.
4. Tests: `CommandRegistrationTests.cs` (any order, double call, collision, invalid descriptor, nothing registered when disabled, `ValidateOnBuild` and `ValidateScopes` when enabled, a keyed registration invisible to unkeyed resolve), `CommandCatalogTests.cs`, `tests/Encina.GuardTests/CLI/CommandRegistrationGuardTests.cs`, `tests/Encina.ContractTests/Cli/CommandRegistrationContractTests.cs` (module authors' view). Changelog fragment.

| File | unit | guard | contract | Justification |
|------|------|-------|----------|---------------|
| `ServiceCollectionExtensions.cs` | 95 | 40 | 40 | Every branch is a registration order or duplicate case; guard tests reach the null checks. |
| `CommandContributions.cs` | 95 | 20 | 0 | Guard tests (`CommandRegistrationGuardTests.cs`) pass null and blank values to the internal members. |
| `CommandCatalog.cs` | 95 | 20 | 40 | Guard tests reach `Find` argument checks through the interface. |
| `ApplicationServiceDescriptors.cs` | 90 | 20 | 40 | A thin holder; guard tests pass null; contract tests read it as a module author would. |
| `CommandContractErrors.cs` | 90 | 30 | 0 | Internal factories; guard tests pass blank codes. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Encina, issue #2983, plan phase 2; phase 1 merged.
TASK: Add registration, deferred contributions and the catalogue to Encina.Cli.Abstractions with their tests.
KEY RULES: registration order independent; ValidateOnBuild and ValidateScopes DI test (AGENTS.md section 3); errors through EncinaErrors.Create with the ADR-062 category of the plan table; never EncinaError.Message in logs; CRAP <= 10; at most 15 files.
REFERENCE FILES: src/Encina.Security.Audit/OperationAuditStoreRegistration.cs; src/Encina/Errors/ErrorCategory.cs; the plan.
```

</details>

### Phase 3: Host package, argument binding, rendering (PR 3)

> **Size**: 15 files, about 1,300 lines. No gates yet: the run method refuses every command until phase 7a (queries) and phase 7c (mutations), so nothing is operable early.

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.Cli.Hosting/Encina.Cli.Hosting.csproj` (references Abstractions, `Encina`, Hosting abstractions; `InternalsVisibleTo` tests).
2. `EncinaCommandHostExtensions.cs` (`Task<int> RunEncinaCommandsAsync(this IHost host, string[] args, Action<CommandHostOptions>? configure = null, CancellationToken cancellationToken = default)`; without the `encina` verb it calls `RunAsync` and returns 0; on entering command mode it writes the handshake file named by the tool's environment variable, when set), `CommandHostOptions.cs`, `CommandLineBinder.cs` (internal: name resolution, `--tenant`, `--confirm`, `--format`, `--reason`, `--out`, repeatable and typed arguments, reserved tenant), `CommandRenderer.cs` (internal: text and JSON, documents verbatim, cells escaped, error as code, title and trace id, and the exit-code table of choice 8), `CliHostingErrors.cs` (internal factories for `cli.arguments.invalid`, `cli.tenant.reserved`, `cli.document.sensitive_requires_file` and the later codes; the code constants are internal and documented in the guide, not public API).
3. PublicAPI x2, manifest, `Encina.slnx`, references in `Encina.UnitTests` and `Encina.GuardTests`.
4. Tests: `tests/Encina.UnitTests/Cli/Hosting/CommandLineBinderTests.cs` (also rendering, exit codes, handshake file), `tests/Encina.GuardTests/CLI/CommandHostGuardTests.cs` (run method, binder and renderer arguments). Changelog fragment.

| File | unit | guard | Justification |
|------|------|-------|---------------|
| `EncinaCommandHostExtensions.cs` | 90 | 30 | Guard tests reach the argument checks and the pass-through path. |
| `CommandHostOptions.cs` | 90 | 0 | Plain properties and `ToString`, no member takes a parameter; unit tests prove no secret is printed. |
| `CommandLineBinder.cs` | 95 | 25 | Parsing branches are unit-testable; guard tests reach the null checks. |
| `CommandRenderer.cs` | 95 | 20 | Pure formatting over in-memory writers; guard tests pass null writers and outputs. |
| `CliHostingErrors.cs` | 90 | 30 | Internal factories; `CommandHostGuardTests.cs` passes blank values. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: Encina, issue #2983, plan phase 3; phases 1 and 2 merged.
TASK: Create Encina.Cli.Hosting with the opt-in run method, argument binding, rendering and exit codes of choices 8, 10 and 16.
KEY RULES: render errors as code only; refuse every command until the gates exist; no reflection binding; TimeProvider; at most 15 files and 1500 lines; CRAP <= 10 (use lookup tables, not large switches).
REFERENCE FILES: src/Encina.Cli/Program.cs; src/Encina/Errors/ErrorCategoryHttp.cs (table style); the plan.
```

</details>

### Phase 4: EventIds, logging and telemetry (PR 4)

> **Size**: 13 files, about 560 lines.

<details>
<summary><strong>Tasks</strong></summary>

0. Add the `Microsoft.Extensions.Logging.Abstractions` reference to `Encina.Cli.Hosting.csproj`, and `tests/Encina.GuardTests/CLI/CliHostingDiagnosticsGuardTests.cs` (null loggers and blank values).
1. `src/Encina.Cli.Hosting/Diagnostics/CliHostingLogMessages.cs` (`[LoggerMessage]`, ids from 70100, packed in later phases: 70100 command mode entered, 70101 command refused (code), 70102 command completed (code), 70103 command threw (`ForLogging()`)).
2. `Diagnostics/CliHostingDiagnostics.cs`: `ActivitySource` and `Meter` named `Encina.Cli.Hosting`; span `encina.cli.command`; counter `encina.cli.command.executions` (tags `encina.cli.command`, `encina.cli.outcome`) and histogram `encina.cli.command.duration` (unit `s`). The tenant id is a span attribute and metric tag only when multi-tenancy is enabled (ADR-054 D4). `HasListeners()` guards.
3. `EventIdRanges.cs` (`CliHosting = (70100, 70149)`), `src/Encina/PublicAPI.Unshipped.txt`, `EncinaEventIdAllocationTests.cs` (`Encina.Cli.Hosting`), `docs/engineering/eventid-block-registry.md` (registered row and `registered` Blocks row, through `docs-writer`), `Encina.OpenTelemetry/ServiceCollectionExtensions.cs` (subscribe source and meter).
4. Manifests `Encina.Cli.Hosting.json`, `Encina.json`, `Encina.OpenTelemetry.json`; test `CliHostingDiagnosticsTests.cs`.

| File | unit | guard | Justification |
|------|------|-------|---------------|
| `Diagnostics/CliHostingLogMessages.cs` | 70 | 20 | Source-generated bodies; unit tests assert ids with a fake logger; guard tests pass null loggers. |
| `Diagnostics/CliHostingDiagnostics.cs` | 90 | 20 | Unit tests listen to the source and meter; guard tests pass null and blank tag values. |

Existing files touched keep their current per-file or package targets.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: Encina, issue #2983, plan phase 4.
TASK: Register EventIdRanges.CliHosting 70100-70149 and add logging, ActivitySource and Meter to Encina.Cli.Hosting, subscribed by Encina.OpenTelemetry.
KEY RULES: AGENTS.md section 7 workflow (re-check docs/plans for claims in 70100-70149 first); ADR-054; no EncinaError.Message in logs or tags; tenant tag only when multi-tenancy is on.
REFERENCE FILES: docs/engineering/eventid-block-registry.md; src/Encina/Diagnostics/EventIdRanges.cs; src/Encina.Security.Audit/Diagnostics/ReadAuditActivitySource.cs.
```

</details>

### Phase 5: Requirement and initializer markers (PR 5a, 5b and 5c)

> **Size**: 5a 12 files, about 300 lines; 5b 13 files, about 220 lines; 5c 7 files, about 260 lines.

<details>
<summary><strong>Tasks</strong></summary>

1. 5a: `src/Encina/Hosting/CommandStartupMarkers.cs` (`IEncinaStartupRequirement`, `IEncinaCommandInitializer`), implemented by `PipelineOrderValidationHostedService.cs` (core), `RecoverabilityRegistrationCheck.cs`, `DelayedRetryStartupCheck.cs` (`Encina.Messaging`) and `OperationAuditMaskingStartupValidator.cs` (`Encina.Security.Audit`); `Encina` `PublicAPI.Unshipped.txt`; manifests `Encina.json`, `Encina.Messaging.json`, `Encina.Security.Audit.json`; `tests/Encina.UnitTests/Hosting/StartupMarkerTests.cs`; `tests/Encina.ContractTests/Core/StartupMarkerContractTests.cs`; changelog fragment.
2. 5b: `ABACEnforcementModeStartupCheck.cs`, `ABACDecisionAuditStartupCheck.cs`, `BreakTheGlassStartupValidator.cs`, `AuditProjectionErrorPolicyStartupGuard.cs`, `CryptoShreddingStartupValidationHostedService.cs` (`Encina.Marten.GDPR`), `SignalRAllowListStartupCheck.cs` (`Encina.SignalR`); the five manifests of their packages; `StartupMarkerTests.cs` extended (each class is assignable to the marker: a base-list change has no executable line of its own); changelog fragment.
3. 5c: `GDPRAutoRegistrationHostedService.cs` (`Encina.Compliance.GDPR`, key `gdpr.processing-activities`) and `AIActAutoRegistrationHostedService.cs` (`Encina.Compliance.AIAct`, key `aiact.systems`) implement `IEncinaCommandInitializer`; their two manifests; `tests/Encina.UnitTests/Hosting/HostedServiceClassificationTests.cs`: every class in `src/` that implements `IHostedService` or `IHostedLifecycleService` is marked `IEncinaStartupRequirement` or `IEncinaCommandInitializer`, or named on an explicit not-a-requirement list in that test (processors, metrics initializers, seeding and pub/sub services), so a new unclassified check fails the build; changelog fragment.

| File | unit | guard | contract | Justification |
|------|------|-------|----------|---------------|
| `Hosting/CommandStartupMarkers.cs` | 0 | 0 | 0 | Two interfaces with no executable code. |
| The ten marked requirement classes | unchanged | unchanged | unchanged | A base-list change; existing targets stay and are not lowered (a missing per-file entry takes the package target). |
| The two initializer classes | unchanged | unchanged | unchanged | The added `Key` property is read by `HostedServiceClassificationTests.cs`; existing targets stay. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
CONTEXT: Encina, issue #2983, plan phase 5, choice 11.
TASK: Add IEncinaStartupRequirement and IEncinaCommandInitializer to core, mark every existing start-up requirement check and the two initializers, and add the classification test (5a, 5b, 5c).
KEY RULES: no behaviour change in a normal run; find hosted services by searching IHostedService and IHostedLifecycleService on origin/main, not by class-name suffix; do not mark processors or seeding services as requirements; targets never go down.
REFERENCE FILES: docs/architecture/adr/050-modules-may-require-modules.md; the files listed in choice 11.
```

</details>

### Phase 6: Start-up gate and operator identity (PR 6a, 6b and 6c)

> **Size**: 6a 15 files, about 950 lines; 6b 15 files, about 900 lines; 6c 8 files, about 500 lines.

<details>
<summary><strong>Tasks</strong></summary>

1. 6a: `CommandStartupGate.cs` (runs `IStartupValidator`, then each `IEncinaStartupRequirement` including `StartingAsync` of lifecycle ones; per `StartupRequirementMode` a failure refuses the command or is passed as a finding; the persistent-audit check reads `IApplicationServiceDescriptors` and calls `OperationAuditStoreRegistration.IsInMemoryDefault` on the descriptor chain, so a decorated in-memory store (`InstrumentedOperationAuditStore`, `src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs:153`) is still refused outside Development unless `AllowNonPersistentAudit`, logged), `CommandModeGuard.cs` (the lifecycle guard of choice 10, in Abstractions), options edit, `CliHostingErrors.cs` edit, log messages (70104 opt-out used, 70105 startup refused), csproj reference to `Encina.Security.Audit`, the guard registration and descriptor capture in `CommandContributions.cs`, the Hosting `PublicAPI.Unshipped.txt`, both manifests, `CommandStartupGateTests.cs` (cases: persistent store, in-memory, decorated in-memory, no store, opt-out, Development), `tests/Encina.GuardTests/CLI/CommandStartupGateGuardTests.cs`, `tests/Encina.ContractTests/Cli/CommandModeGuardContractTests.cs`, a Hosting reference in `Encina.ContractTests.csproj`, changelog.
2. 6b: `Identity/IOperatorAuthenticator.cs` (internal), `Identity/ClientCredentialsAuthenticator.cs`, `Identity/OperatorTokenValidator.cs`, `Identity/OperatorTokenCache.cs`; options edit and PublicAPI (new options); `Directory.Packages.props` (`Microsoft.IdentityModel.Protocols.OpenIdConnect` and `Microsoft.Identity.Client.Extensions.Msal`), csproj; log messages; manifest; unit tests `OperatorTokenValidatorTests.cs` and `OperatorTokenCacheTests.cs` (fake HTTP handler, signing key in memory, `FakeTimeProvider`), `tests/Encina.GuardTests/CLI/OperatorIdentityGuardTests.cs`, `tests/Encina.ContractTests/Cli/OperatorAuthenticatorContractTests.cs`; changelog.
3. 6c: `Identity/DeviceAuthorizationAuthenticator.cs` (RFC 8628, honours `interval` and `slow_down`; HTTP timeouts; no retry library), options edit, log messages, manifest, `DeviceAuthorizationAuthenticatorTests.cs`, the guard and contract tests extended, changelog. The password prompt (resource owner password) is choice 20.

| File | unit | guard | contract | Justification |
|------|------|-------|----------|---------------|
| `CommandStartupGate.cs` | 95 | 30 | 0 | Each refusal is a branch; guard tests reach the constructor. |
| `CommandModeGuard.cs` | 90 | 20 | 30 | One lifecycle method; guard tests pass null services; contract tests run it as an `IHostedLifecycleService`. |
| `Identity/ClientCredentialsAuthenticator.cs` | 90 | 25 | 30 | Fake handler for the token call; contract tests run both authenticators through the internal interface. |
| `Identity/OperatorTokenValidator.cs` | 95 | 25 | 0 | Signature, issuer, audience and expiry cases are unit tests. |
| `Identity/OperatorTokenCache.cs` | 80 | 25 | 0 | The platform store branches run only on their own operating system. |
| `Identity/DeviceAuthorizationAuthenticator.cs` | 90 | 25 | 30 | Polling branches need the fake handler; guard tests the constructor. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 6</strong></summary>

```text
CONTEXT: Encina, issue #2983, plan phase 6, choices 10 and 12; ADR-058 D14, D18.
TASK: Add the start-up gate (6a), the client-credentials authenticator, token validation and cache (6b) and the device-grant authenticator (6c).
KEY RULES: fail closed on every missing value; Either, never exceptions for refusals; tokens and secrets never logged; secrets [JsonIgnore] and ToString override; TimeProvider; CancellationToken.
REFERENCE FILES: src/Encina.Security.BreakTheGlass/Services/BreakTheGlassStartupValidator.cs; src/Encina/Identity/IRequestContextScopeFactory.cs.
```

</details>

### Phase 7: Dispatcher, tenant, permission, audit (PR 7a, 7b, 7b2 and 7c)

> **Size**: 7a 11 files, about 1,000 lines; 7b 5 files, about 60 lines; 7b2 11 files, about 330 lines; 7c 13 files, about 1,300 lines.

<details>
<summary><strong>Tasks</strong></summary>

1. 7a (queries): `Dispatch/CommandDispatcher.cs` (order: bind, authenticate, tenant, permission, initializers the descriptor lists, then run inside `RunAsPrincipalAsync` with the claim's tenant, or with no tenant for `None` and `Platform`; one DI scope), `Dispatch/OperatorAccessGate.cs` (choice 13 option A: claim equals `--tenant`, `Platform` needs the permission, `--reason` and no claim), `Dispatch/InitializerRunner.cs`, `Dispatch/ReadAuditWriter.cs` (when read audit is enabled and `ReadsPersonalData`, `LogReadAsync` is awaited and a failure fails the read; denials recorded per choice 14), log messages 70106 onwards, the run method edit that admits queries, manifest, two unit tests, `tests/Encina.GuardTests/CLI/CommandDispatchGuardTests.cs`, changelog. Under choice 13 option B, `IOperatorTenantAccess` and the scope-factory member are added here and the file count is re-checked. Mutating commands are still refused.
2. 7b (audit outcome, only under choice 14 option A): `src/Encina.Security.Audit/AuditOutcome.cs` (`Pending`), its `PublicAPI.Unshipped.txt` line and manifest, `tests/Encina.UnitTests/Security/Audit/AuditOutcomePendingTests.cs` (the in-memory store round-trips it; first grep every store and projection that maps the enum and report if one rejects it), changelog.
3. 7b2 (real stores, only under choice 14 option A): one `Pending` round-trip case appended to the existing operation-audit integration test class of each of the nine SQL store variants (ADO, Dapper, EF Core on SqlServer, PostgreSQL and MySQL), MongoDB and the Marten audit projection (locate each class with `git grep OperationAudit` in `tests/Encina.IntegrationTests` at brief time), through the shared `[Collection]` fixtures. Eleven test files, no source; a store that rejects the value is a defect to report, not to fix in this PR.
4. 7c (mutations): `Dispatch/MutationRunner.cs` (plan, digest, confirmation, intent entry, execute, completion entry; the remaining refusal is removed), `Dispatch/PlanDigest.cs`, `Dispatch/CommandAuditWriter.cs`, `Dispatch/ConfirmationPrompt.cs`; the dispatcher edit; log messages; manifest; two unit test files, `tests/Encina.PropertyTests/Cli/PlanDigestProperties.cs` (different inputs give different digests, including tenant absent against any tenant string), property project reference, `tests/Encina.GuardTests/CLI/CommandMutationGuardTests.cs`, changelog.

| File | unit | guard | contract | property | Justification |
|------|------|-------|----------|----------|---------------|
| `Dispatch/CommandDispatcher.cs` | 95 | 25 | 0 | 0 | Each gate order and refusal is a unit case; guard tests the constructor. |
| `Dispatch/OperatorAccessGate.cs` | 95 | 30 | 0 | 0 | Claim equal, claim different, no claim, platform with and without permission, reason and claim. |
| `Dispatch/InitializerRunner.cs` | 95 | 25 | 0 | 0 | Known, unknown and failing initializer keys. |
| `Dispatch/ReadAuditWriter.cs` | 95 | 25 | 0 | 0 | Enabled, disabled and failing store cases. |
| `Dispatch/MutationRunner.cs` | 95 | 25 | 0 | 0 | Dry-run, confirm, plan changed, audit failure before and after. |
| `Dispatch/PlanDigest.cs` | 95 | 40 | 0 | 90 | Pure function; the property test is its main proof. |
| `Dispatch/CommandAuditWriter.cs` | 95 | 25 | 0 | 0 | Entry content assertions, codes only. |
| `Dispatch/ConfirmationPrompt.cs` | 90 | 20 | 0 | 0 | In-memory console; interactive detection is a seam. |
| `AuditOutcome.cs` (7b) | 0 | 0 | 0 | 0 | An enum with no executable code; the integration targets of the stores come from 7b2. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 7</strong></summary>

```text
CONTEXT: Encina, issue #2983, plan phase 7, choices 5, 6, 13, 14.
TASK: Add the dispatcher with its gates (7a), the audit outcome (7b) and its real-store tests (7b2), then mutating execution with plan digest, confirmation and audit (7c).
KEY RULES: gates fail closed; audit written ahead and awaited, a failed write fails the command; entries and logs carry codes and ids only; reserved tenant "default" refused; length-prefixed digest encoding; CRAP <= 10; at most 15 files and 1500 lines each.
REFERENCE FILES: src/Encina.Security.Audit/Abstractions/IOperationAuditStore.cs; src/Encina.Security.Audit/OperationAuditEntry.cs; src/Encina.Security.Audit/Abstractions/IReadAuditStore.cs.
```

</details>

### Phase 8: Forwarding in the global tool and end-to-end test (PR 8a and 8b)

> **Size**: 8a 11 files, about 700 lines; 8b 7 files, about 400 lines.

<details>
<summary><strong>Tasks</strong></summary>

1. Day-1 experiment (choice 18): `dotnet run --no-launch-profile` exit code, inherited console, cancellation of the child tree. Record the result in the PR.
2. 8a: `src/Encina.Cli/Services/Hosting/StartupProjectLocator.cs` (project choice per choice 4, and the pre-launch check of choice 10 option A+: `dotnet msbuild -getItem:PackageReference,ProjectReference` must name `Encina.Cli.Hosting`, else `cli.app.not_command_host` before anything is started), `Services/Hosting/ApplicationLauncher.cs` (arguments passed as an argument list, never a command string; handshake file path in an environment variable, written by the host on entering command mode; timeout kills the process tree; Ctrl+C cancels the child), `Commands/ForwardCommand.cs` (forwards every path that is not an exact local command path, choices 7 and 21), `Program.cs` (one added registration line; the logic stays in `ForwardCommand`), `Encina.Cli.csproj` (`InternalsVisibleTo Encina.GuardTests`), `Encina.Cli.json` (unit and guard targets; the integration targets arrive with 8b), unit tests `StartupProjectLocatorTests.cs`, `ApplicationLauncherTests.cs` and `ForwardCommandTests.cs`, `tests/Encina.GuardTests/CLI/CommandForwardingGuardTests.cs`, changelog fragment.
3. 8b: `tests/Encina.Cli.SampleApp/` (`.csproj`, `Program.cs` with the one line and a sample query command), `Encina.slnx`, `Encina.IntegrationTests.csproj` (reference without output assembly), `tests/Encina.IntegrationTests/Cli/CommandForwardingIntegrationTests.cs` (real child process: exit code relayed, a project without the hosting package is refused before launch, a project with the package but no run line fails with `cli.app.not_command_host`, no hosted service started), `Encina.Cli.json` (integration targets), changelog fragment.

| File | unit | guard | integration | Justification |
|------|------|-------|-------------|---------------|
| `Services/Hosting/StartupProjectLocator.cs` | 95 | 40 | 75 | Folder cases on a temporary directory; the end-to-end test locates the sample (integration from 8b). |
| `Services/Hosting/ApplicationLauncher.cs` | 85 | 25 | 75 | Process start is covered by the end-to-end test; unit tests cover argument building and timeouts. |
| `Commands/ForwardCommand.cs` | 80 | 20 | 75 | `ForwardCommandTests.cs` covers parse and relay; the end-to-end test drives it in process. |

`Program.cs` gets no per-file entry: it keeps its existing manifest entry. The host's own lines running inside the child process are not collected by coverage, so `Encina.Cli.Hosting` has integration target 0 for that reason; its unit, guard and contract targets come from the in-process tests of phases 3 to 7.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 8</strong></summary>

```text
CONTEXT: Encina, issue #2983, plan phase 8, choices 4, 9, 10, 15, 18.
TASK: Make the encina tool forward non-local command paths to the application (8a) and prove it with a real subprocess (8b).
KEY RULES: never walk ancestor folders (#2519); argument list, not a command string; no secret on the command line; do not touch PackageManager.
REFERENCE FILES: src/Encina.Cli/Program.cs; src/Encina.Cli/Services/PackageManager.cs (what not to copy); tests/Encina.IntegrationTests/Cli/Services/ProjectScaffolderCompilationTests.cs.
```

</details>

### Phase 9: Documentation (PR 9)

> **Size**: about 9 files, about 800 lines.

<details>
<summary><strong>Tasks</strong></summary>

1. Through `docs-writer`: `docs/features/cli-command-host.md` (opt-in line, login configuration, safety model, exit codes, module-author guide, administration key), update `docs/engineering/cli-command-contract-spike-2605.md` section 9, `README.md` of `Encina.Cli`, `Encina.Cli.Abstractions`, `Encina.Cli.Hosting` (limits of choices 10 and 11), `docs/INVENTORY.md`, `ROADMAP.md`.
2. Load and benchmark justification files in the test projects (`.md`): one-shot operator commands.
3. Verify `dotnet build --configuration Release` with zero warnings and every flag at its target.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 9</strong></summary>

```text
CONTEXT: Encina, issue #2983, plan phase 9; phases 1 to 8 merged.
TASK: Document the command host and contract for operators and module authors; add the load and benchmark justification files.
KEY RULES: one Diataxis quadrant per page; real names verified in src/; no hand-typed coverage figures.
REFERENCE FILES: the plan; docs/architecture/adr/058-encina-cli-command-architecture.md; .claude/skills/encina-docs/SKILL.md.
```

</details>

---

## Research

### Standards and specifications

| Standard | Relevance |
|----------|-----------|
| RFC 8628 (OAuth 2.0 Device Authorization Grant) | Preferred operator login (ADR-058 D14) |
| RFC 6749 section 4.4 (client credentials) | Unattended automation identity |
| OpenID Connect Discovery 1.0 | Endpoints and keys of the application's provider |
| GDPR Art. 5(1)(f), 25, 32 | No message bodies in output; audit of access |
| JasperFx command-host model | The opt-in line (ADR-058 D2) |

### Existing infrastructure to leverage

| Component | Location | Use |
|-----------|----------|-----|
| `IRequestContextScopeFactory.RunAsPrincipalAsync` | `src/Encina/Identity/IRequestContextScopeFactory.cs` | Runs a command as the operator |
| `EncinaErrors.Create(code, category, ...)` | `src/Encina/Results/EncinaErrors.cs` | Categorized errors |
| `IOperationAuditStore`, `InMemoryOperationAuditStore` | `src/Encina.Security.Audit/` | Audit and the persistence gate |
| `IReadAuditStore` | `src/Encina.Security.Audit/Abstractions/IReadAuditStore.cs` | Read audit |
| Hosted services (`IHostedService`, `IHostedLifecycleService`) | `src/Encina*/` | Classified in phase 5 |
| `OperationAuditStoreRegistration.IsInMemoryDefault` | `src/Encina.Security.Audit/OperationAuditStoreRegistration.cs` | Descriptor-based persistent-audit check |
| `System.CommandLine` 2.0.7, `Spectre.Console` 0.57.2 | `Directory.Packages.props` | Used by the tool only; the contract uses neither |
| `EventIdRanges` and the block registry | `src/Encina/Diagnostics/`, `docs/engineering/` | New range |

### Event ID allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Cli.Hosting` (`EventIdRanges.CliHosting`, new) | 70100-70149 | Registered in phase 4, ids packed from 70100; 70050-70089 is claimed by #441 and #445 |
| `Encina.Cli.Abstractions` | none | No logging; errors are returned or thrown at registration |
| `Encina.Cli` | none | Console tool |

### Estimated file count

| Category | Files |
|----------|-------|
| Production source, new | about 28 |
| Production source, edited | about 14 |
| Project, PublicAPI, solution, package files | about 18 |
| Coverage manifests | 10 |
| Tests and sample application | about 30 |
| Documentation and changelog | about 18 |

---

## Combined AI Agent Prompts

<details>
<summary><strong>All phases</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10, C# 14, nullable, pre-1.0, Either-based errors. Issue #2983 builds the command contract, module registration and in-app command host of ADR-058.
IMPLEMENTATION OVERVIEW: 1 contract package Encina.Cli.Abstractions; 2 registration and catalogue; 3 host package Encina.Cli.Hosting with binding and rendering; 4 EventIds 70100-70149 and telemetry; 5 start-up requirement and initializer markers (three PRs); 6 start-up gate and operator identity (three PRs); 7 dispatcher, tenant, permission, audit (four PRs); 8 forwarding in the global tool, then a real subprocess test (two PRs); 9 documentation.
KEY PATTERNS: apply the maintainer's answers to the Dilemmas first; every gate fails closed; codes only in output, logs, tags and audit; audit written ahead and awaited; no query runs before phase 7a and no mutation before 7c; each PR at most 15 files and 1500 lines with its own tests; PublicAPI, manifests and changelog through mechanical-fixer, documentation through docs-writer.
REFERENCE FILES: docs/plans/cli-command-host-implementation-plan-2983.md; docs/architecture/adr/058-encina-cli-command-architecture.md; docs/engineering/cli-command-contract-spike-2605.md; docs/engineering/admin-surface-spike-2972.md; src/Encina.Cli/; src/Encina/Identity/.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | One-shot commands; operator reads must be fresh. |
| 2 | OpenTelemetry | ✅ | Phase 4: `Encina.Cli.Hosting` source and meter, tenant tag per ADR-054 D4. |
| 3 | Structured Logging | ✅ | Phase 4 onwards: `CliHostingLogMessages`, EventIds 70100-70149. |
| 4 | Health Checks | ❌ N/A | The host has no long-lived dependency; `doctor` is #2608. |
| 5 | Validation | ✅ | Phase 3: arguments validated against the parameter schema (choice 16). |
| 6 | Resilience | ✅ | Phase 6b: HTTP timeouts and RFC 8628 polling for the identity provider; retries of store calls belong to #2609 and #2610. |
| 7 | Distributed Locks | ⏭️ | #2609 and #2610 decide whether purge, apply and replay need a lock (ADR-058). |
| 8 | Transactions | ⏭️ | Atomicity belongs to the administration implementations (#2609, #2610). |
| 9 | Idempotency | ⏭️ | The plan digest binds a confirmation here; replay and apply semantics are #2609 and #2610. |
| 10 | Multi-Tenancy | ✅ | Phase 7a: explicit `--tenant`, access check, reserved `default` refused, platform scope with permission and reason. |
| 11 | Module Isolation | ❌ N/A | The catalogue follows registration, not `ModuleId` (ADR-058). |
| 12 | Audit Trail | ✅ | Phases 6a and 7: persistence gate, write-ahead operation audit, read audit. |

---

## Prerequisites & Dependencies

| Item | State | Effect |
|------|-------|--------|
| #2605 and ADR-058 | Closed, accepted | The architecture |
| #3545 (ADR-062 categories) | `ErrorCategory` and the categorized `EncinaErrors.Create` are on `main` | Used by every new code |
| #2972 decisions D7, D13, D22 | Recorded on the issue | The contract carries the remote flag, permission and platform scope |
| #2519 | Open | The new locator does not repeat it; no dependency |
| #2609, #2610 | Open | First users of the administration key and of mutating commands |
| #3025 plan | Merged on `main` | Needs `Platform` tenancy and a permission per command; both are in the contract. If choice 13 is answered otherwise, #3025 choice 7 must be revisited |
| #329 plan | Merged on `main` | Local `projections` group may collide with #2611 (choice 21) |
| Milestones | #2983 is v0.18.0, #3025 is v0.14.0 | The orchestrator aligns them |

**Risks**: the identity cache across operating systems (choice 12); an application whose `Program.cs` does work after `Build()`; telemetry not exported in command mode (choice 11); `AuditOutcome.Pending` must round-trip on all stores (phase 7b2), otherwise choice 14 is reopened.

## Next Steps

1. The maintainer answers the Dilemmas (choices 1, 2, 5 to 16 and 18 to 21) when work starts.
2. Re-check the claim of 70100-70149 before phase 4.
3. Phases 1 and 2 unblock the command-writing plans (#2608 to #2612, #3025) at compile level; phases 7c and 8 unblock running them.
4. Update the "shared command contract" section of this plan if an answer changes a signature, before any dependent plan is briefed.

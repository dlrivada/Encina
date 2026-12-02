# rop-migration: state generator for the ROP union migration

This guide is for whoever runs, debugs or wires the branch CI of the ROP union migration (epic #3667, tooling issue #4604, task T00a). It shows how to generate the build state, what the generator writes and what it cannot do yet.

The migration moves `EncinaError` and `Either` to a union type on the long-lived branch `feat/rop-union-migration`, while `main` keeps syncing in. Packages are converted one at a time, so at any moment only part of the repository compiles. The generator, `tools/ai/rop/rop-state.cs`, works out which part, and emits the solution filter and MSBuild properties that let CI build and test exactly that part.

## How it works

```mermaid
flowchart TD
    A["git diff --name-only BASE...HEAD<br/>(done set, never stored)"] --> B["Changed packages and their dependents<br/>= candidates the change can break"]
    B --> C["dotnet build candidates.slnf -c Release -warnaserror"]
    C -->|"NETSDK/NU/MSB error or unattributable failure"| X["exit 2, nothing emitted"]
    C --> D["M = packages that compile on their own<br/>and whose whole reference closure is in M"]
    D --> E["Classify every test file:<br/>package, using, carrier"]
    E --> F["Write artifacts/rop/*"]
    F --> G["dotnet restore Encina.rop.slnf"]
    G --> H{"--fixpoint n?"}
    H -->|no| Z["done"]
    H -->|yes| I["Build test projects, exclude files with errors, regenerate"]
    I --> I
```

1. **Done set.** The `.cs` files under `src/`, `tests/` and `tools/` listed by `git diff --name-only <base>...HEAD` (plus uncommitted and untracked files with `--worktree`). It is derived on every run and never written as input.
2. **Set M.** Packages that compile on their own. Only the candidates the change can break (a changed package, or one that references a changed package) are built; every other package is in M by construction. A package leaves M when it has its own errors or when anything in its `ProjectReference` closure is outside M. If the M build hits a `NETSDK`, `NU` or `MSB` error, or fails with no error attributable to a project, the run aborts with exit 2 instead of shrinking M.
3. **Test file rules, applied in this order.** A file is excluded by the first rule that matches:
   - `i-package`: the test file maps to a package outside M (the longest `Encina.<folders>` match for its folder, or `X` for a `X.Benchmarks` project).
   - `ii-using`: it has a `using` of a namespace that is declared only by packages outside M.
   - `iii-carrier`: it is not in the done set, some package is outside M, and its code matches the carrier regex (default `LanguageExt|\bEither<|\bOption<|\bRight\(|\bLeft\(|\.Bind\(|\.Match\(`). Comments and XML docs are stripped before matching; string literals are kept. Done files are exempt.
   - `fixpoint`: the file is in the compile-loop list (see `--fixpoint`).
4. **Properties.** Test projects link each other's files, so every `Compile Remove` is unconditional and applies to every test project. The props file also holds `ProjectReference Remove` for packages outside M and `Using Remove` for unavailable namespaces. An executable test project whose `Program.cs` (or `Main`) was excluded, and that has no xunit-generated entry point, gets the stub `RopEntryPoint.cs`, which holds an empty `Main`.
5. **Restore.** It runs after the generation, because the `ProjectReference` removals change `project.assets.json`. `--no-restore` skips it.

## Outputs

Everything goes to `artifacts/rop/` (git-ignored; never commit it).

| File | Content |
| --- | --- |
| `Encina.rop.slnf` | `Encina.slnx` minus the packages outside M. The solution filter CI builds. |
| `_tests.slnf` | Every test project of `Encina.slnx`. Used by the compile loop. |
| `RopMigration.props` | The `Remove` items described above. Without `Remove` items (only a generated-by comment) when nothing is excluded. |
| `RopEntryPoint.cs` | Stub entry point, copied from `tools/ai/rop/RopEntryPoint.cs.template`; written whenever any package, namespace or test file is excluded, and compiled only by the projects that need it. |
| `rop-state.json` | Base ref, done set, changed packages, M, outside, unavailable namespaces, per-rule counts and every excluded file with its rule. |
| `rop-state.log` | Human-readable summary of the run; written at the end, so it is missing after an exit 2 abort. |
| `_m-build.log` | Output of the M build. `_m-candidates.slnf` is its input. |
| `_restore.log`, `_tests-build-<n>.log` | Restore and compile-loop build output. |
| `_fixpoint-excluded.txt` | Test files excluded by the compile loop, repo-relative (`tests/...`). |
| `_fixpoint-usings.txt` | Namespaces the loop found missing from the generated global usings. |

The two `_fixpoint-*` lists are the only state that is carried between runs. The build job ships them to the test jobs as an artifact; paths are repo-relative, so they are re-rooted in the receiving checkout.

`tests/Directory.Build.targets` imports `artifacts/rop/RopMigration.props` only if the file exists. Set the `RopMigrationProps` property to override the path. A branch with no generated state therefore builds exactly as `main` does.

## Options

| Option | Default | Effect |
| --- | --- | --- |
| `--root <dir>` | `.` | Repository root. |
| `--base <ref>` | `origin/main` | Ref the done set is diffed against (`<ref>...HEAD`). |
| `--worktree` | off | Also count uncommitted and untracked files as done. |
| `--out <dir>` | `<root>/artifacts/rop` | Output directory. |
| `--no-restore` | off | Skip the restore after generation, and pass `--no-restore` to the builds. |
| `--fixpoint <n>` | `0` (off) | Compile loop: build the test projects, exclude the files whose errors are under `tests/` (and add missing global usings), regenerate, repeat at most `n` times. |
| `--force-out a,b` | none | Treat these packages as not compiling (testing aid). |
| `--carrier <regex>` | see above | Override the carrier pattern. |
| `--self-test` | off | Run the built-in tests and exit. |
| `--help` | | Print the usage. |

| Exit code | Meaning |
| --- | --- |
| `0` | Success (with `--fixpoint`: a clean test build was reached). |
| `2` | Infrastructure error: `NETSDK`/`NU`/`MSB` error, failed restore, failed `git` call, or an M build that failed with no attributable project. |
| `3` | The compile loop made no progress: the build fails but names no new test file or namespace. The first errors are in `rop-state.log`. |
| `4` | The compile loop did not converge within `n` iterations. |

`--self-test` returns `1` when a check fails.

## Typical commands

Run from the repository root.

```powershell
# Fresh checkout, build job: generate and run the compile loop (up to 8 iterations)
dotnet run --file tools/ai/rop/rop-state.cs -- --base origin/main --fixpoint 8

# Test job: download _fixpoint-excluded.txt and _fixpoint-usings.txt into artifacts/rop/ first, then regenerate without the loop
dotnet run --file tools/ai/rop/rop-state.cs -- --base origin/main

# Local work with uncommitted changes
dotnet run --file tools/ai/rop/rop-state.cs -- --base origin/main --worktree

# Build and test what the state allows
dotnet build artifacts/rop/Encina.rop.slnf -c Release
dotnet test artifacts/rop/_tests.slnf -c Release
```

`--base` must be a ref the checkout has (the CI job needs full history or an explicit fetch of the base).

## Self-test

```powershell
dotnet run --file tools/ai/rop/rop-state.cs -- --self-test
```

It needs no repository state: it builds a throw-away git repository in the temp folder and scripts the `dotnet` calls. It covers:

- the M rule (a failure propagates to dependents only);
- the namespace rule (longest declared prefix) and the carrier rule (comments and XML docs ignored, string literals kept);
- build-output parsing (infrastructure errors, missing global usings);
- an unchanged branch: the filter equals `Encina.slnx`, the props are empty and no `dotnet` call is made;
- a changed branch: M, the package, using and carrier rules, exemption of done files, and the filter dropping packages outside M;
- the compile loop: it excludes the failing file, converges on a clean build and restores once; a stalled loop exits `3`;
- an infrastructure error in the M build aborts with exit `2`.

## Known limits

- Whole-repository architecture tests, such as `EncinaEventIdAllocationTests.EveryPackageWithLoggerMessagesIsScanned` and `AssemblyRanges_HasNoStaleEntries`, fail while M is partial, because they expect every package to be present. They are handled by the CI integration issue I03.
- The partial-package gate (what CI requires of a package that is only partly migrated) is `tools/ai/rop/rop-gate.cs`, described in the next part of this guide (T00b, #4605).
- The CI workflow wiring (build job, artifact hand-over, test jobs) is I03. This tool only generates the state.
- The carrier rule is a text heuristic. A test file that uses the old API without matching the pattern is caught by the compile loop instead; a file that matches without needing it is excluded until its package is migrated or its code changes.
- A change to a shared build input (`Directory.Build.props`, `Directory.Packages.props`, `Directory.Build.targets`, `global.json`) touches no package, so the generator keeps every package in M and such breakage surfaces in the full CI build.
- `artifacts/rop/RopMigration.props` is git-ignored and survives a branch switch, so delete `artifacts/rop` before building another branch (for example main) in the same checkout, and for a fresh local run.
- Excluding test files lowers what the partial build proves. The generated files are a CI aid, not a measure of coverage.

## rop-gate: the partial-package gate

This part is for whoever wires the partial-package job of the branch CI (task T00b, issue #4605, integration in I03). It shows what the gate checks, why it compiles with Roslyn in-process and which diagnostics it tolerates.

A package that is only partly migrated does not build on its own: its not-yet-migrated files still use the old API. `rop-state.cs` leaves such a package in the build, and the gate checks that the part that **is** migrated is correct. The gate cuts the not-done carrier files out of the compile, compiles the rest, and fails on every diagnostic that the cut does not explain.

### Why Roslyn in-process

`csc` stops before it analyses method bodies when declaration errors exist. A gate over `dotnet build` output therefore passed a probe with a leftover `result.Bind(...)` in a migrated file, because the cut files had already caused declaration errors (SPIKE #4229). The gate asks MSBuild only for the `csc` command line and compiles in its own process:

```mermaid
flowchart TD
    A["git diff --name-only BASE...HEAD<br/>(done set)"] --> B["Not-done files that match the carrier regex<br/>= the cut"]
    B --> C["Declaration index of the cut files<br/>(types, namespaces, members, partial parts)"]
    B --> D["msbuild -t:Compile -p:SkipCompilerExecution=true<br/>-p:ProvideCommandLineArgs=true<br/>-getItem:CscCommandLineArgs"]
    D --> E["CSharpCommandLineParser, source generators,<br/>GetDiagnostics(), PublicApiAnalyzers"]
    E --> F{"Explained by the cut?"}
    C --> F
    F -->|yes| G["tolerated"]
    F -->|no| H["FAIL"]
```

PublicApiAnalyzers run with the de-duplicated list of `AdditionalFiles`: the raw list contains a file twice and gives a false RS0025. Messages are read in English: the process sets `DOTNET_CLI_UI_LANGUAGE=en` for the children and the UI culture of its own thread.

### What is tolerated

Every diagnostic is tolerated or fails. The rules:

| Class | Tolerated when |
| --- | --- |
| Any diagnostic in an unchanged (not-done) file | The file is in the package, was not changed and was not cut. It is a cascade of the cut. This covers unchanged files that are not carriers and stay in the compile. |
| CS0246, CS0103 | The missing name is a type declared in a cut file, or a member of a partial type that has a cut part. |
| CS0234 | The missing type or namespace segment is declared in a cut file. |
| CS1061, CS0117 | The receiver type is declared in a cut file and is not a partial type with a cut part, or the (receiver, member) pair is declared in a cut file, on the receiver, its partial parts or its base types. A partial type with a cut part gets no blanket tolerance: only keyed pairs are excused. |
| CS0535, CS0534 | The type is partial, has a cut part, and that part declares the member. |
| CS1574, CS1580, CS0118, CS1503, CS0029, CS0266 | The message names a type declared in a cut file (for the crefs, also a member of a cut file). |
| CS0165 | The unassigned local is an `out` argument on a line that carries a tolerated diagnostic. |
| RS0036, RS0041 | The signature of the declaration on that line names a type declared in a cut file. |
| RS0016 | The signature of the declaration on that line names a type declared in a cut file, or the (type, member) key of the symbol is declared in a cut file, or a type token of the symbol's signature is declared in a cut file (the signature-token rule). |
| RS0017 | The symbol, its declaring type (unless that is a partial type with a cut part) or a type in its signature is declared in a cut file (accessors `get`, `set`, `init`, `const` entries and positional-record members included). |

The CS1061 rule is **keyed**: it needs the (receiver, member) pair. A bare "this member name exists somewhere in a cut file" rule was measured and rejected: it excused a leftover `result.Send(...)` on the migrated union because the cut class `Encina` has a `Send`.

Anything else fails: a leftover old-API call in a migrated file (CS1061, CS0411, CS1929), a new public symbol without its PublicAPI line (RS0016) or without XML docs (CS1591), and every other compiler error or warning. The gate runs only the compiler diagnostics and the PublicApiAnalyzers: the CA, Sonar and Meziantou analyzers of the full build do not run, so a partial-package pass does not replace the full build.

### Running it

Run from the repository root, after `rop-state.cs` has run (its carrier regex and base ref must match):

```powershell
dotnet run --file tools/ai/rop/rop-gate.cs -- --package Encina --base origin/main
# also check whitespace of the done files (EnforceCodeStyleInBuild does not help a partial build)
dotnet run --file tools/ai/rop/rop-gate.cs -- --package Encina --base origin/main --format
```

| Option | Default | Effect |
| --- | --- | --- |
| `--package <name>` | required | Package under `src/` to check. |
| `--root`, `--base`, `--worktree`, `--carrier` | as in `rop-state.cs` | Repository root, merge base, count uncommitted files as done, carrier regex. |
| `--out <dir>` | `<root>/artifacts/rop/gate` | Where the props file and the logs go. |
| `--no-restore` | off | Do not restore the package before reading its `csc` command line. |
| `--format` | off | Also run `dotnet format whitespace --verify-no-changes` over the done files. |
| `--verbose` | off | List every tolerated diagnostic with its reason. |
| `--self-test` | off | Run the checks and the probes (`--no-e2e`: checks only; `--keep`: keep the probe worktree). |

| Exit code | Meaning |
| --- | --- |
| `0` | Pass: every diagnostic is tolerated. |
| `1` | Fail: at least one diagnostic is not explained by the cut, or `--format` found changes. |
| `2` | Infrastructure error: the package csproj is missing, `--root` is not the git top level, `git` or `dotnet` failed or is missing, `msbuild` exited non-zero or gave no `csc` command line, the command line does not parse, an analyzer or generator failed to load, a generator failed while running (CS8784, CS8785), the package has `PublicAPI.*` files but no PublicApiAnalyzers ran, or `--carrier` is not a valid regex. A failure to run the gate is never a pass. |

Outputs, under `artifacts/rop/gate/`: `RopPartial.<package>.props` (the cut), `_gate-<package>.log` (every diagnostic with its verdict), `_gate-<package>-msbuild.log`, `_gate-<package>-format.log`. Measured on `Encina` (this branch, Windows, warm restore, `--package Encina --base origin/main`): three runs took 4.7, 4.8 and 6.3 s inside the gate (5, 5 and 6.5 s wall clock including `dotnet run`).

The gate passes `-p:BuildProjectReferences=false`, so the `ProjectReference` outputs of the package must already exist; the build job produces them.

### Self-test

```powershell
dotnet run --file tools/ai/rop/rop-gate.cs -- --self-test
```

The first part needs no repository state: it feeds synthetic diagnostics to the rules. The second part is the acceptance probes of #4605. It creates a throw-away git worktree of `HEAD` under `artifacts/rop/gate-selftest/`, flips the handler contract of `Encina` (`IRequestHandler.Handle`) to a stand-in result union, and runs the gate:

| Probe | Edit | Expected |
| --- | --- | --- |
| baseline | none | PASS, every diagnostic tolerated |
| a | leftover `result.Bind(...)` on the new union | FAIL: CS1061, or CS0411 while LanguageExt extension methods named `Bind` are still referenced |
| a2 | leftover `result.IsRight` | FAIL: CS1061 |
| b | `result.Send(...)`, a member of a not-done file | FAIL under the keyed rule |
| c | a new public symbol with no PublicAPI line | FAIL: RS0016 and CS1591 |
| d | a partial `Encina` split across done and not-done files | PASS: its CS0535 is tolerated |
| e | a `[LoggerMessage]` whose message names a parameter the method lacks | FAIL: SYSLIB1014 or SYSLIB1015, reported by the generator itself |

The self-test is the test of the tool: `tools/` has no test project. It breaks when `IRequestHandler.Handle` or the PublicAPI line it flips changes, and says so.

### Known limits

- The `.editorconfig` and `.globalconfig` severities are not applied: only `NoWarn` and the compilation options of the `csc` command line are. A diagnostic that the repository configures as `none` through an editorconfig can show as a failure.
- Code style (IDE rules) is not checked: `EnforceCodeStyleInBuild` reports nothing in a partial build. `--format` covers whitespace only.
- The tolerance rules read compiler message text in English, with the quoted names; a new compiler message format needs a rule update and a probe.
- A file that is not migrated but is also not a carrier stays in the compile. Its diagnostics are tolerated, because it is not done.
- Type matching is by simple name: a cut type and a migrated type with the same name in different namespaces are not told apart, so a real error naming the migrated one can be excused.
- CS0165 is tolerated when any line of the file has an `out` argument of that name and a tolerated diagnostic: the match is by line text, not by flow analysis.
- CS1574 and CS1580 crefs are matched by the bare member name, without the declaring type.
- For a partial type the RS0016 (type, member) key is by name only: a new member whose name equals a member of a cut part is excused.
- The declaration index of cut files lists methods, properties, fields, events, nested types and delegates. Indexers, operators, positional-record parameters and source-generated members of a cut partial type are not indexed, so a migrated file that uses one fails under the keyed rule.
- When the repository `LangVersion` is newer than the Roslyn the tool references, the gate compiles with `/langversion:preview` and says so in its output.

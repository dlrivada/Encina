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
- The partial-package gate (what CI requires of a package that is only partly migrated) is T00b.
- The CI workflow wiring (build job, artifact hand-over, test jobs) is I03. This tool only generates the state.
- The carrier rule is a text heuristic. A test file that uses the old API without matching the pattern is caught by the compile loop instead; a file that matches without needing it is excluded until its package is migrated or its code changes.
- A change to a shared build input (`Directory.Build.props`, `Directory.Packages.props`, `Directory.Build.targets`, `global.json`) touches no package, so the generator keeps every package in M and such breakage surfaces in the full CI build.
- `artifacts/rop/RopMigration.props` is git-ignored and survives a branch switch, so delete `artifacts/rop` before building another branch (for example main) in the same checkout, and for a fresh local run.
- Excluding test files lowers what the partial build proves. The generated files are a CI aid, not a measure of coverage.

# Coverage Measurement Methodology

> **Status**: Living document — updated as the methodology evolves.
> **ADR**: [063 — An In-Repository Coverage Comment Replaces Codecov](../architecture/adr/063-in-repo-coverage-comment-replaces-codecov.md) (supersedes [023](../architecture/adr/023-coverage-strategy-codecov-sonarcloud.md))
> **Implementation**: `.github/scripts/coverage-report.cs`, `coverage-history.cs`, `coverage-recalculate.cs`, `generate-coverage-manifest.cs`

## Purpose

This document explains **how** Encina measures code coverage — the formulas, rules, and conventions the team adopted to produce honest, per-module, reproducible coverage data. It is written for two audiences:

1. **Users of Encina** who need to verify that the coverage numbers shown in the dashboard and referenced in documentation are trustworthy and understand what they actually mean.
2. **Contributors to Encina** who need to add or maintain tests, interpret coverage warnings, or change the formulas and be confident that historical data will remain consistent.

The content of this document is the contract between the coverage infrastructure and everyone who consumes its output. Changes to formulas require a `coverage-recalculate.cs` run against archived artifact data. The run rebuilds `coverage`, `obligations`, `met` and the per-flag figures of the history entries whose raw artifacts GitHub still retains (90 days by default); target attainment, older entries and the entries of runs that fail (for example on incomplete data) keep their published values, and so do the combined `coverage`, `obligations` and `met` of an entry whose run lacks a flag the entry had published (see [Recalculation](#recalculation-how-methodology-changes-propagate-to-history)).

## Why a methodology document exists

Off-the-shelf coverage tools (SonarCloud, and Codecov until November 2026) produce a single percentage per file or per project. Encina needed something different because its reality is different:

- **108 source packages** with very different testability profiles — core business logic that can realistically reach 85%, database provider stores that run SQL and are only exercised by integration tests, cloud adapters that depend on AWS/Azure/GCP SDKs, cryptographic primitives that need property-based tests, etc.
- **5 test types** that each carry distinct guarantees (unit, guard, contract, property, integration). A package "covered" only by unit tests is less covered than the same package with all 5 types, even if the line-hit percentage is identical.
- **Measurement should distinguish "not applicable" from "uncovered"**. An interface file has no implementation to cover; a logging source-generator file has no logic to cover. Tools that count these files drag the project percentage down artificially and push teams toward writing pointless tests.
- **Per-package targets are not optional**. Holding database provider packages to an 85% bar the way core logic is held is unrealistic; holding core logic to a 50% bar the way providers are held is a failure of rigor. A single project-wide threshold is wrong in both directions simultaneously.

[ADR-063](../architecture/adr/063-in-repo-coverage-comment-replaces-codecov.md) documents *what* we use now (per-flag coverage against per-file targets, reported on pull requests by the in-repository `Coverage Comment` workflow, `.github/workflows/coverage-comment.yml`, with `crap-gate` and `target-ratchet` as the blocking gates) and *why* Codecov was dropped; its predecessor ADR-023 recorded the Codecov-based setup. This document explains the **particular formulas** Encina applies, because public tools do not provide them out of the box. The formulas are implemented in `.github/scripts/coverage-report.cs` and live on the `gh-pages` dashboard at <https://dlrivada.github.io/Encina/coverage/>.

## The obligations model

The central formula is the **obligations model**. It replaces the standard "covered lines / total lines" definition with a more accurate one that respects the per-file, per-flag nature of Encina's testing.

### Definition

An **obligation** is a (flag, line) pair that the test suite is expected to cover.

For each source file:

1. The file manifest declares which test types (flags) apply to that file — e.g. an `*Store.cs` file might have `["unit", "guard", "integration"]` applicable.
2. For each applicable flag, every line of the file becomes one obligation.
3. If a line is covered by a test of that flag, the obligation is **met**. If not, it remains **unmet**.
4. The file's coverage is `met obligations / total obligations` across all its applicable flags.

**Example.** A file with 100 lines whose manifest declares `["unit", "guard", "integration"]`:

- Total obligations = 100 lines × 3 flags = **300 obligations**
- If unit tests cover 80 lines, guard tests cover 40 lines, integration tests cover 60 lines:
  - Met = 80 + 40 + 60 = **180 obligations**
  - File coverage = 180 / 300 = **60.0%**

Contrast with the naive model:

- Lines covered = set union of {80, 40, 60} = ~85 distinct lines (depending on overlap)
- Naive coverage = 85 / 100 = **85%**

The obligations model gives a lower but more honest number: it says "your tests cover the file, but not from every angle you said they should".

### Aggregation

**Package coverage:**

```text
package.coverage = Σ(file.met_obligations) / Σ(file.total_obligations) × 100
```

**Overall coverage:**

```text
overall.coverage = Σ(package.met_obligations) / Σ(package.total_obligations) × 100
```

Both are rounded to two decimal places. This is exactly what `coverage-report.cs` computes — the package calculation at the point where `perFlag` totals are summed, and the overall at the final aggregation across packages.

### What the obligations model catches that naive coverage misses

- A file nominally "covered" by unit tests alone, when it has a `Store.cs` suffix that implies it also needs integration tests, shows a **low obligations percentage** even if unit tests reach 100% of its lines. The naive model would report 100% and miss the gap.
- An entire package with unit tests but no contract tests, where the manifest declares contract tests applicable, is visibly under-covered. Naive tools give it full marks for the lines that unit tests hit.
- Files excluded from testing (interfaces, generated code, metadata files) have **zero obligations** and therefore **no effect on the percentage**. Naive tools either count them (dragging the number down) or require manual exclusion config (brittle, error-prone).

This is why the dashboard coverage percentage for Encina is lower than what a default SonarCloud report would produce: it is measuring something more demanding and more informative.

## The 5 test types (flags)

Encina distinguishes five categories of tests. Each category makes a different guarantee about the code it covers, and each one is counted as a separate flag in the obligations model. The enum definition in `coverage-report.cs` is authoritative:

```csharp
[Flags]
enum TestType
{
    None = 0,
    Unit = 1,
    Guard = 2,
    Contract = 4,
    Property = 8,
    Integration = 16,
    All = Unit | Guard | Contract | Property | Integration
}
```

| Flag | Purpose | Project location | Directory pattern in artifacts |
| --- | --- | --- | --- |
| **Unit** | Isolated behavior tests, mocked dependencies | `tests/Encina.UnitTests/` | `UnitTests-*` |
| **Guard** | Parameter validation (ArgumentNullException, ArgumentException on public methods) | `tests/Encina.GuardTests/` | `GuardTests-*` |
| **Contract** | API surface and interface contracts, inheritance rules, exported types | `tests/Encina.ContractTests/` | `ContractTests-*` |
| **Property** | Property-based tests via FsCheck, invariants over random inputs | `tests/Encina.PropertyTests/` | `PropertyTests-*` |
| **Integration** | Tests against real infrastructure (Testcontainers databases, brokers, etc.) | `tests/Encina.IntegrationTests/` | `IntegrationTests-*` or `EFCore-*` |

When CI uploads coverage, each test job tags its Cobertura XML output with the corresponding flag. `coverage-report.cs` classifies incoming artifact directories by matching these patterns (case-insensitive) and assigns the coverage data to the appropriate flag bucket.

A flag is **applicable to a file** only if the file's manifest entry lists it under `defaultTests` (or an explicit `override`). Non-applicable flags do not generate obligations for that file and do not affect its coverage.

## Per-file manifests and automatic classification

Every source file in `src/**/*.cs` is classified into the test types that should cover it. This classification is stored in per-package manifests under `.github/coverage-manifest/<Package>.json`.

### Automatic generation

`generate-coverage-manifest.cs` scans every `.cs` file in `src/` (excluding `obj/` and `bin/`) and applies the rules from `.github/coverage-manifest/defaults.json` in order. The **first matching rule wins**. If no rule matches, the file falls back to `["unit", "guard"]`.

The default mode is append-only: it adds an entry for every source file a manifest lacks, creates manifests for packages that have none, and never rewrites or removes an existing entry. Full regeneration (recompute every entry, remove entries whose source file is gone) runs only with the explicit `--full` option. `--dry-run` prints the plan and writes nothing; `--append-only` is accepted as an explicit spelling of the default; `-h` or `--help` prints the usage and exits 0. Any other argument is an error (exit code 2, usage printed), as is an option value that starts with `--` or `--self-test` combined with another option, or `--full` together with `--append-only`. The repository root is the git top-level of the script's own directory, so the script only modifies the checkout it belongs to; run from a different checkout it fails and names both paths, and when git is missing the error includes git's reason. `--src`, `--defaults` and `--output` must resolve inside the repository root (otherwise exit code 1), and a missing `--src` directory is an error. A manifest whose `files` is not an object of objects is reported and skipped, and fails the run like invalid JSON.

```bash
dotnet run --file .github/scripts/generate-coverage-manifest.cs [-- <options>]
```

Rule types supported:

| Match type | Semantics | Example |
| --- | --- | --- |
| `exact` | Exact filename match | `Log.cs` → no tests |
| `glob` | Glob pattern on filename | `*Store.cs` → unit+guard+integration |
| `regex` | Regex on filename | `^I[A-Z].*\.cs$` → no tests (if also an interface) |
| `path-glob` | Glob pattern on relative path | `Compliance/**/*.cs` → specific compliance rules |

A rule can carry a **condition** like `contains_interface`, which requires additional file inspection. For interface detection, `generate-coverage-manifest.cs` reads the first 40 lines of files whose name begins with `I<Upper>` and checks for the `interface` keyword. Only files that pass both the name pattern and the content check are treated as interfaces (and therefore excluded).

### Overrides

Manifests can contain per-file overrides that replace the automatically computed `defaultTests`. The generator owns only the package-level `package`, `generated`, `totalFiles` and `files` keys and each file's `defaultTests`, `defaultRule` and `reason`. When the output manifest already exists, every other key (`targets`, `reviewed`, a per-file `override`, a per-file `targets` and `justifications` (see [Per-file targets and justifications](#per-file-targets-and-justifications)) and any unknown key) is preserved unchanged in its original position, so regenerating does not destroy them. The generator never invents per-file `targets` or `justifications`; people write them. This allows targeted corrections when the automatic rules misclassify a file — for example, a store-like file that genuinely does not need integration tests because it holds only pure helpers.

### Per-file targets and justifications

A file entry under `files` may carry two extra keys:

- `targets`: `{ "<flag>": <whole number 0-100> }`, where the flag is one of `unit`, `guard`, `contract`, `property` or `integration`.
- `justifications`: `{ "<flag>": "<one sentence>" }`, the reason for each target.

Per-file targets are an additional obligation for that file on top of the package-level targets; they override nothing. Every target requires a justification. A target of `0` needs a justification that says why the flag cannot exercise the file; `--check-zeros` tests that claim for `unit`, `guard` and `contract` (see [Zero-target check](#zero-target-check---check-zeros)). The existing `reason` field is unchanged and still explains the `defaultTests` classification.

The entry for `DataAnnotationsValidationProvider.cs` in `.github/coverage-manifest/Encina.DataAnnotations.json` is a real example (the numbers are targets, not measurements):

```json
"DataAnnotationsValidationProvider.cs": {
  "defaultTests": [
    "unit",
    "guard"
  ],
  "defaultRule": "*Provider.cs",
  "reason": "Provider implementation with mockeable deps",
  "targets": { "unit": 90, "property": 90, "guard": 0 },
  "justifications": {
    "unit": "Validation and attribute-error mapping are pure logic that unit tests can drive to near-full coverage.",
    "property": "Property tests drive the provider with generated models, so near-full coverage is realistic.",
    "guard": "Guard tests for the null-argument checks are not written yet (tracked in #1825), so no guard test can exercise the file today."
  }
}
```

`coverage-report.cs` supports both halves. Validate the manifests (exit 1 when a rule is broken) and check the per-file logic without repository access:

```powershell
dotnet run --file .github/scripts/coverage-report.cs -- --check-justifications [--manifest <dir>]
dotnet run --file .github/scripts/coverage-report.cs -- --self-test
```

To measure, run each flag's tests with its own results folder, then build the report. `<Flag>Tests` is `UnitTests`, `GuardTests`, `ContractTests`, `PropertyTests` or `IntegrationTests`; these are the folder names `coverage-report.cs` classifies, and any other folder name is skipped. The report's "Per-file targets" table is the measurement. All commands run from the repository root; without the project argument every test project would write to one folder and be counted as one flag.

```powershell
dotnet test tests\Encina.<Flag>Tests --collect "XPlat Code Coverage" --results-directory artifacts\coverage\<Flag>Tests
dotnet run --file .github/scripts/coverage-report.cs -- --input artifacts/coverage --output artifacts/coverage-report
```

- `--check-justifications` lists every target without a justification, every justification without a target, every unknown flag, every value that is not an integer from 0 to 100 and every pair of flag keys that differ only by case (`unit` and `Unit`), and exits 1 if it finds any.
- `--check-justifications` also applies a closed-world check (#2876, `FindMissingPackageTargets` in `coverage-report.cs`): it fails when a package has at least one file that expects a flag and the package-level `targets` has no key for it. A file expects a flag when the flag is in its `override` (which wins) or else in its `defaultTests`, or is a key of its per-file `targets`; flag names compare case-insensitively. The message reads `<Package>: flag '<flag>' is expected by N file(s) and the package has no target for it`. A package key for a flag that no file expects is not an error. The check reads manifest data only, never measured data.
- The default report adds a "Per-file targets" table with the measured value against the target for each flag, and prints the rows below target on the console. Each value is measured straight from that flag's Cobertura data, whatever the file's `defaultTests` say; a flag with no data counts as below any target above 0. The Status column reads `met`, `below`, or `zero-target` for a target of 0. The report has no exit code for this; the judgement is the `--check-targets` mode (next subsection).
- The report compares the unrounded measured percentage with the target and rounds only for display (two decimals), so 89.96% does not meet 90.

Generator deviation: the generator preserves per-file targets and justifications and never invents them, because a justification is a judgement about a specific file that a generator cannot make; it keeps its generic `reason` for `defaultTests`.

Rule: `AGENTS.md` section 9 requires targets and justifications for every new file, and every file a PR touches, under `src/`, and PRs report measured coverage against them.

The per-file targets are summarised as target attainment (next subsection) and shown on the coverage dashboard; they are not part of the docref index.

#### Target check (`--check-targets`)

`--check-targets` (#1651) judges the per-file targets of the package manifests against the measured Cobertura data and tells you which targets a run does not meet. Two workflows call it, report-only: `ci-full.yml` runs `--check-targets --require-all-flags` after the weighted report on the full run (findings in the job summary, `check-targets.json` uploaded with the coverage-report artifact), and `ci.yml` runs a diff-aware `coverage-targets` job (`--check-targets --files-from <files the PR touches>`) on PRs that touch `src/`, and uploads its `touched.txt`, `check-targets.json` and `pr-coverage-comment.md` as the `coverage-targets` artifact. Neither uses `--enforce` yet and the job is not part of `ci-result`; flipping to `--enforce` and adding the job to `ci-result` is the planned follow-up tracked by #1651. Run it locally after the measurement commands above, from the repository root.

```powershell
dotnet run --file .github/scripts/coverage-report.cs -- --check-targets [--files-from <list>] [--enforce] [--require-all-flags] [--input <dir>] [--output <dir>] [--manifest <dir>]
```

| Argument | Effect |
| --- | --- |
| `--enforce` | Exit 1 when there is any finding. Without it the mode is report-only: it prints the findings and exits 0. |
| `--require-all-flags` | Every flag is required to have data for each target, as in the nightly run. Without it, only flags that have a Cobertura file in the run are required, so a pull request that ran only the unit tests is not failed for the guard targets. |
| `--files-from <list>` | A text file with one repository path per line (the files a pull request touches). Adds the touched-file checks (`no-targets`, `dropped-path`) and writes `<output>/pr-coverage-comment.md` with the "Per-file targets" rows of the touched `src/` files, only when the input directory exists and the list has at least one `src/` C# path the filter can read. Given without a value, or with a value that starts with `--`, the script prints an error and exits 1, so the touched-file check can never be switched off by accident. Once the arguments are accepted, a `pr-coverage-comment.md` left in the output folder by an earlier run is removed, so it is never read as current. |
| `--input <dir>`, `--output <dir>` | The Cobertura folder (default `artifacts/test-results`) and the output folder (default `artifacts/coverage`), as in the report mode. The next flag is never taken as the value: given without one, the script prints an error and exits 1. The same applies to `--manifest <dir>`. |

Rules of the mode:

- `--enforce` and `--require-all-flags` only apply to `--check-targets`; given alone, the script prints an error and exits 1, because a silent no-op `--enforce` would read as a passing gate.
- `--check-targets` cannot be combined with another `--check-*` mode; run it as its own step.
- It always writes `<output>/check-targets.json`, including when the input directory does not exist (then with a `no-coverage` finding), so a stale file of an earlier run is never read as current. The fields are `enforce`, `requireAllFlags`, `flagsInRun` (the flags that have a Cobertura file), `checkedTargets` (the pairs with a target above 0), `passed` and `findings` (each with `kind`, `subject` and `message`).
- Each pair of file and flag is compared on its unrounded measured percentage, as in the report.

Finding kinds:

| Kind | Meaning | Emitted when |
| --- | --- | --- |
| `below-target` | A file is below the target of a flag. | The measured value is lower than the target, whether or not the flag is in the run list. |
| `no-data` | A target has no coverage data. | The flag has a Cobertura file in the run but none for the file, or `--require-all-flags` is set and the flag has no data. A target of 0 never needs data. |
| `parse-error` | A Cobertura file could not be read. | The file failed to parse; recorded in every mode, because the flag it belongs to cannot be vouched for. |
| `no-targets` | A touched file has no per-file target. | With `--files-from`, a touched `src/` file that still exists has no entry in the `targets` of its package manifest. A deleted file is not reported. |
| `dropped-path` | A touched path could not be checked. | With `--files-from`, a line names a `src/` C# file in a form the filter cannot read: quoted, with a leading `./` or `/`, with an upper-case `.CS` or `SRC/`, containing `..`, or, in a path that starts with `src/` and ends in `.cs`, with characters other than ASCII letters, digits and `. / - _ +`. Surrounding spaces are trimmed and backslashes read as `/` first. The finding gives the 1-based line numbers in the touched-file list and never echoes the paths. |
| `no-manifest` | The manifests cannot vouch for anything. | No manifest was loaded, or at least one did not parse. A manifest whose `package` or `files` is missing or `null`, or that is the JSON literal `null`, counts as one that did not parse. |
| `no-coverage` | There is nothing to judge. | No Cobertura file of a known flag was found while targets exist, or the input directory is missing. A missing input directory gives this as the only finding. |
| `probable-dropout` | A unit or guard run recorded almost no hits. | The unit or guard flag has at least 10000 coverable src/ lines and under 0.5% of them covered (a lost-hit-data run; see the dropout subsection of Known limitations). It is listed first in `check-targets.json`. |

To verify the script's own logic without repository data, run `dotnet run --file .github/scripts/coverage-report.cs -- --self-test`; it asserts the finding rules and the exact fields of `check-targets.json`. To exercise the modes end to end against fixture manifests and Cobertura files (the finding kinds, the exit codes and the rewrite of a stale `check-targets.json`), run the fixture self-test (`ci.yml` runs it in the `coverage-citations` job):

```powershell
pwsh -NoProfile -File .github/scripts/coverage-report-selftest.ps1
```

#### Zero-target check (`--check-zeros`)

A per-file target of `0` is only legitimate when the flag has nothing to cover in the file. `--check-zeros` (#2890) tests that claim for every `0` on `unit`, `guard` or `contract`. It reads the manifests and the source files, runs a Roslyn syntax pass over each source file (no compilation, no coverage data) and reports the zeros whose file still has something executable or contractual. `integration` and `property` zeros are outside the rule.

A zero is exempt only when the file matches the closed list below. The list is extended only by a reviewed pull request (maintainer decision of 2026-10-26 on #2890); there is no marker in the source that waives it. A generated `*.g.cs` file is exempt for all three flags.

| Flag | The zero is exempt when the file has only |
| --- | --- |
| `unit` | Interfaces, enums, delegates, body-less records, constants, auto-properties, abstract members, field-like events, `[LoggerMessage]` partial methods and static `Meter` or `ActivitySource` holder fields with no lambda in them. Any method, constructor or accessor body, any other initializer and any class or struct primary constructor is executable code. |
| `guard` | No non-private method, constructor, indexer or primary constructor with a body that takes a reference-type parameter. Value types and `out` parameters do not count; a type name the syntax pass cannot resolve counts as a reference type. |
| `contract` | No public interface with a default-bodied member, no abstract type, and no class, struct or non-public interface that implements or extends a type outside a closed list of BCL and `Microsoft.Extensions` bases. A public interface without a default member (no method, accessor, event or operator with a body, no static member with a body or initializer) is exempt, because it has no executable line for the flag to reach (#4586); one with a default member (for example `ITenantStore` or `ICdcEventInterceptor`) still needs a target; the base list of a public interface does not matter. An unknown base might be an Encina-owned contract, so it is not exempt. |

```powershell
dotnet run .github/scripts/coverage-report.cs -- --check-zeros [--enforce] [--manifest <dir>] [--output <dir>]
dotnet run .github/scripts/coverage-report.cs -- --classify-zero <source-file> <unit|guard|contract>
```

- `--check-zeros` is report-only by default: it prints each finding with the construct it found and a count per package, writes `<output>/check-zeros.json` (fields `enforce`, `checkedZeros`, `rejectedZeros`, `passed`, `byPackage`, `findings`) and exits 0. With `--enforce` it exits 1 on any finding.
- Finding kinds: `rejected-zero` (the file is not exempt), `no-source` (the source file cannot be read from under `src/`) and `no-manifest` (no manifest was loaded, or one did not parse). It cannot be combined with another `--check-*` mode.
- `--classify-zero` classifies one file for one flag: it prints `exempt: <construct>` and exits 0, or prints `not exempt: <reason>` and exits 1; a bad argument exits 2. It is the code path the R-ZERO ratchet (#2898) shares with `--check-zeros`.

Rollout state: CI enforces the check on every PR (#4343): the `coverage-citations` job of `.github/workflows/ci.yml` runs `dotnet run .github/scripts/coverage-report.cs -- --check-zeros --enforce`, so a non-exempt zero fails the job. The mode is separate from `--check-justifications`. Run the command to see the current state; this page does not type it.

Limits of a syntax pass:

- It is conservative: an unknown type name counts as a reference type, so an enum-typed parameter makes a `guard` zero rejected.
- It reads one file at a time, so for an interface declared in several partial parts a default member in another part is not seen, and the `contract` zero is judged on the part in the file alone.
- It cannot judge whether a zero is reasonable for any other reason; that judgement belongs to a future agent (option D on #2890).

#### Target attainment

Target attainment answers one question: how close is each (file, flag) pair to its own per-file target, and how close is the whole repository? It is computed by `.github/scripts/coverage-report.cs` from the same measured values as the "Per-file targets" table (`GapPoints`, `Attainment`, `LinesToCover`, `LineWeight`, `SummariseAttainment`). A **pair** is one file with one flag that has a target; the aggregates below count only pairs whose target is above 0 (see the rules).

Definitions, for a pair with target `T` (percent), measured coverage `M` (percent), `covered` lines and `total` lines of that flag:

| Quantity | Definition |
| --- | --- |
| Gap | `max(0, T - M)`, in percentage points |
| Attainment | `min(M / T, 1)`; a pair with `T = 0` has attainment 1 |
| Lines to cover | `max(0, ceil(T × total / 100) - covered)`, the target is multiplied by the line count first, then divided; an unknown line count gives 0 |
| Targets met (pairs-met ratio) | pairs whose unrounded `M` reaches `T`, over all pairs with `T > 0` |
| Mean gap | the average gap over all pairs with `T > 0` |
| Line-weighted attainment | `Σ min(covered, T × total / 100)` over `Σ (T × total / 100)`; a surplus in one file never offsets a deficit in another |

Rules:

- **No data counts as 0% measured.** A pair whose flag produced no coverage data has `M = 0`, so its gap is the whole target. For line counts it borrows only the line count of the file's other flags, never their coverage.
- **A file with no line count under any flag** is still counted in the pair aggregates (ratio, mean gap) and is listed as **unweighted**, because it cannot take part in the line-weighted value.
- **Pairs with a target of 0 are left out of every aggregate.** They are counted as "of which zero-target" and remain in the per-file table with status `zero-target`, a declared waiver that is neither met nor below. The dashboard lists them per package.
- **Ratio and mean gap are absent (`null`) when there are no pairs**, because an empty average cannot be written as JSON. The line-weighted value is also `null` when no pair has a line count.
- **Comparisons use unrounded values.** The JSON rounds `measured` and `gap` to two decimals. It rounds `attainment` to four decimals for a pair that meets its target and truncates it to four decimals for a pair below it, so a below-target pair never reads 1. The report and the dashboard truncate the displayed gap and attainment for the same reason.
- **The figure is report-only.** There is no project-wide target and no colour cut-off for it; only a row's status compares that row with its own target.

Target attainment and the obligations figure measure different things and neither replaces the other:

| | Obligations coverage | Target attainment |
| --- | --- | --- |
| Question | What share of the applicable (flag, line) pairs is covered? | How close is each (file, flag) pair to its own target? |
| Unit | Lines | Pairs (and, for the line-weighted value, target lines) |
| Targets used | None (every applicable line counts) | The per-file `targets` of the manifests |

##### Fields in the published data

`latest.json` (the consolidated summary) carries:

- `overall.attainment`: `pairs`, `met`, `ratio`, `lineWeighted`, `meanGap`, `linesToCover`, `noData`, `unweighted`, `zeroTarget`.
- `overall.perFlag.<flag>`: `total` (coverable lines), `covered`, `coverage` and `attainment`. The `attainment` object has the same fields as `overall.attainment`, computed over that flag's per-file target pairs only; it is omitted when the flag has no per-file target.
- `packages[].attainment`: the same object computed over that package's pairs; absent for a package without pairs.
- `fileTargets`: one row per pair, furthest from target first, with `package`, `file`, `flag`, `target`, `measured`, `covered`, `total`, `gap`, `attainment`, `linesToCover` and `status` (`met`, `below` or `zero-target`). `measured` is absent when the flag has no data; `covered` and `total` are absent when no flag has a line count for the file (a pair without data but with a borrowed line count has `covered` 0). Absent means omitted from the JSON, which is also how a `null` ratio or mean gap appears.

Each entry of `history.json` also carries the `attainment` object, copied by `coverage-history.cs` (`BuildEntry`) from `overall.attainment`. Entries from before the metric existed do not have it and are not backfilled. A recalculated entry keeps the attainment object it was published with; attainment is not recomputed (no backfill, #2542 D8).

Since #3797, `perFlag.<flag>` in a history entry is an object `{ coverage, covered, total, attainment? }`, built by `coverage-history.cs` (`BuildPerFlag`) from `overall.perFlag`. A field the snapshot lacks is omitted, never written as 0. Entries written before that change keep `perFlag.<flag>` as a bare percentage number and publishing does not backfill them; the dashboard reads both shapes. In the entries it can reprocess, [Recalculation](#recalculation-how-methodology-changes-propagate-to-history) converts the flags that the regenerated summary measured to the object shape, without adding any attainment.

### Target ratchet

The target ratchet stops a pull request from lowering or removing a coverage target without anyone noticing. `.github/scripts/check-target-ratchet.cs` compares every `.github/coverage-manifest/*.json` file except `defaults.json` between the merge base of the pull request's base branch and `HEAD` (read with `git show`, renames followed). It checks the package-level `targets` and each file's `files[*].targets`. It only stops targets from falling; it does not raise any (targets rise gradually, see the obligations policy in [AGENTS.md section 9](../../AGENTS.md)).

| Rule | Violation |
| --- | --- |
| R-LOW | The head value of a target is lower than its base value. |
| R-DROP | The base has a target for a flag or file and the head has none, while the source still exists in the head tree (`src/<Package>/<file>` for a file target; a `src/**/<Package>.csproj` for a package target). |
| R-ZERO | A `unit`, `guard` or `contract` per-file target is `0` in the head and absent in the base (a new file entry, a new flag or a new manifest), and the source file has executable code for that flag. |

What is allowed:

- A value equal to its base is never a change, so a target that is already `0` is never flagged.
- A new manifest or a new file entry.
- Dropping the entry of a deleted or renamed source file, or of a retired package whose project is gone.
- A renamed manifest is compared old against new. A deleted manifest whose project still exists is an R-DROP for every target it held.

Only top-level `*.json` files under `.github/coverage-manifest/`, except `defaults.json`, count as manifests; this is the set `coverage-report.cs` loads. A manifest renamed to a name that is not a top-level `.json` (for example `Encina.Foo.json.disabled`) or moved into a subfolder is treated as a deleted manifest, so it is an R-DROP while the package's `src` project still exists. A rename to another top-level `.json` name is compared old against new.

R-ZERO (#2898) stops a new zero from entering a manifest:

- A base value above `0` lowered to `0` is already R-LOW, so it is reported once, not twice. A zero that is unchanged from the base is never touched by the ratchet; `--check-zeros` rejects any non-exempt zero outright, whether or not it changed.
- The zero is accepted automatically when the closed-list classifier of #2890 (see the zero classifier above) says the source file has no executable code for that flag, for example an interface, an enum, a constants-only file or a generated `*.g.cs` file. The script does not carry its own copy of that test: it writes the head revision of the source file to a temporary file and runs `dotnet run --file .github/scripts/coverage-report.cs -- --classify-zero <file> <flag>`.
- It fails closed: when the source file is not in the head tree, cannot be read, or the classifier gives no verdict (a build failure or a bad argument), the zero is a violation.
- Otherwise the pull request needs the maintainer label `target-change-approved`, with the same label lookup, job summary and fail-closed behaviour as R-LOW and R-DROP.
- `integration` and `property` zeros are outside the rule.

The script prints one line per violation, for example the real case from commit `1309055ef` (#2780):

```text
Encina.Cdc.PostgreSql  package  unit  50 -> 41
```

An R-ZERO violation prints the base side as `absent`, followed by the reason:

```text
Encina.X  Path/File.cs  guard  absent -> 0  (file has executable code)
```

A dropped target prints the head side as `(dropped)`, for example `50 -> (dropped)`. Exit codes: 0 when clean or approved by the label, 1 on a violation without the label or on any git, parse or `gh` failure, 2 for invalid arguments.

When nothing is wrong it prints `Target ratchet: N manifests changed, 0 violations`.

#### CI job and the label exception

The `target-ratchet` job in `.github/workflows/ci.yml` runs the script on every pull request (it is skipped on push to `main`). It checks out with `fetch-depth: 0`, runs `--self-test` first, passes `--head` the pull request head commit, and has job-level permissions `contents: read` and `pull-requests: read`, with `GH_TOKEN` taken from `github.token`. It is one of the `needs` of `ci-result`. Violations go to the job log and to the job summary.

A pull request can carry the label `target-change-approved` to acknowledge a deliberate lowering. The script reads the labels at run time with `gh pr view <n> --json labels`, not from the event payload, because `ci.yml` has no `labeled` trigger; so after the label is added, the job needs "Re-run failed jobs". With the label the script exits 0 and prints each line as `APPROVED by target-change-approved`; without it the script exits 1. If `gh` fails or `--pr` is missing, the script fails closed (exit 1).

The label is a tripwire against a silent change, not protection against an author who labels their own pull request; maintainers read the job summary of labelled pull requests.

#### Run it locally

From the repository root:

```powershell
dotnet run --file .github/scripts/check-target-ratchet.cs -- --base origin/main --head HEAD --no-label-lookup
dotnet run --file .github/scripts/check-target-ratchet.cs -- --self-test
```

`--self-test` runs the built-in cases. `--no-label-lookup` skips the `gh` call; `--assume-label` pretends the label is present. Both are test flags.

### Honesty audit

The honesty audit looks for places where the coverage numbers could look better than the tests deserve: targets set to zero, justification files where a test type is forbidden, contract tests that run no product code, and justification text that is copied instead of written. `.github/scripts/honesty-audit.cs` is a C# 14 file-based app that only reads files. It does not build and does not run tests. Figures are never copied into this page: the generated `report.json` holds the current counts and `.github/honesty-audit-baseline.json` holds the accepted ones.

#### What is counted

| Check | What it counts | Effect on the run |
| --- | --- | --- |
| H1 zero targets | Per-file flag targets equal to `0` in `.github/coverage-manifest/*.json`. | Informational only: the total is reported and never fails the run. A gating rule for zeros in files that have executable lines waits for the classifier of #2890. |
| H2 justification files | `.md` files under `tests/` with a `Status: Not Implemented` line, plus database-feature files under `tests/Encina.IntegrationTests` with a `Status: Deferred` line, per test project. The match is case-insensitive and the line is a heading, a plain line or a bold `**Status**:` line, always at the start of the line (a mention in the middle of a sentence does not count). "Forbidden" are those in `Encina.UnitTests`, `Encina.GuardTests` or `Encina.ContractTests`, where [AGENTS.md section 9](../../AGENTS.md) never allows a justification. Also forbidden ([#3485](https://github.com/dlrivada/Encina/issues/3485)) are database-feature files under `tests/Encina.IntegrationTests` with a `Status: Not Implemented` or `Status: Deferred` line: those below a folder named, at any depth and in any case, `Cdc`, `Sharding`, `ReferenceTables`, `MongoDB`, `ADO`, `Dapper`, `EFCore`, `EntityFrameworkCore`, `SqlServer`, `PostgreSQL`, `MySQL`, `Outbox`, `Inbox`, `Sagas`, `Scheduling`, `DeadLetter`, `Audit`, `BreakTheGlass`, `DecisionAudit`, `SchemaScripts`, `Concurrency`, `Recoverability`, `Marten` or `Compliance`. "Stale candidates" are benchmark or load-test files whose every named package already has that test type (a proxy: the package name appears in the project's `.cs` files). | Only the forbidden count gates. The total and the stale candidates are reported. |
| H3 contract tests without product code | Files of `tests/Encina.ContractTests` that contain `[Fact]` or `[Theory]` and none of the tokens that mean product code runs: `new`, `Create...(`, `await`, `Substitute.For`, `BuildServiceProvider`, `GetRequiredService`, `.Invoke(`, `.Compute(`, `.Validate...(`. Comments and quoted text are removed first; the code inside interpolation holes stays code. This is the heuristic of issue #1749. | Both the number of files and the number of attributes gate. |
| H4 justification strings | Total, distinct and most repeated justification strings in the manifests. | Reported only. Format validation belongs to #2844. |

H3 is a heuristic ratchet, not proof. Any `new`, `await` or `.Validate(` removes a file from the count, even a `where T : new()` constraint. Only `[Fact]` and `[Theory]` are counted, and only `tests/Encina.ContractTests` is scanned. A file that is not flagged may still run no product code, and a flagged file is not proven to run none.

A reflection-only contract test executes no package code, so it contributes no contract coverage (see the rule that tests execute real package code in [AGENTS.md section 9](../../AGENTS.md)).

#### The baseline is a strict ratchet

`.github/honesty-audit-baseline.json` holds the accepted ceiling of each gating count (H2 forbidden files, H3 files and H3 attributes) and the accepted items of the file counts. It also has an `h1` entry with a null ceiling, ready for when H1 gates.

The run exits 1 when any of these holds, and exits 0 only when the gating state equals the baseline:

- A gating count is above its ceiling. The summary lists the first 20 new items.
- An item is not in the baseline, even when the count is equal (a swap).
- A gating count is below its ceiling, or an accepted item no longer occurs. The summary reports `IMPROVED: lower the baseline in .github/honesty-audit-baseline.json`.

The pull request that fixes drift regenerates the file with `--print-baseline` and commits it in the same change. A run never raises a ceiling. A deliberate rise is meant to be accepted only through a pull request that raises the baseline and carries the maintainer's label, as the target ratchet does with `target-change-approved`; the script does not enforce that label rule yet, it is tracked by #3134 (not implemented yet). There is no dispatch input to silence a run.

#### Run it locally

From the repository root:

```powershell
dotnet run --file .github/scripts/honesty-audit.cs -- --output artifacts/honesty-audit/report.json --baseline .github/honesty-audit-baseline.json
dotnet run --file .github/scripts/honesty-audit.cs -- --self-test
dotnet run --file .github/scripts/honesty-audit.cs -- --print-baseline
```

Add `--summary <file>` to also write the Markdown summary. `--baseline <file>` is mandatory: without it the run exits 2, unless you pass `--print-baseline` or the explicit `--no-baseline` (report only, exit 0). Exit codes:

- 0: the state equals the baseline (or `--no-baseline`, or `--print-baseline`).
- 1: a gating count is above or below its ceiling, or an item is new or gone (see the strict ratchet above).
- 2: invalid arguments, a missing `--baseline` or a repository root that cannot be found; a baseline that is unreadable, invalid, lacks the ceiling of a gating check, or has a null section or a null items list; a missing `src/`, `tests/` or `tests/Encina.ContractTests` directory (missing evidence is an error, never an improvement); an unreadable or malformed manifest; an output file that cannot be written.

The weekly workflow [`honesty-audit.yml`](../../.github/workflows/honesty-audit.yml) (Monday 06:47 UTC and manual dispatch) runs the audit on `main` and uploads `report.json` as an artifact. It also publishes the report (`latest.json`) and a run history (`history.json`) to the `dashboard-data` branch under `honesty-audit/data/`.

#### Read a drift and fix it

Open the job summary or `report.json` and find the check that is above its ceiling.

- **H2 forbidden:** move the content to the right place, or delete the file when the test type is now implemented. Never justify a unit, guard or contract gap, or an integration gap of a database feature.
- **H3:** change the flagged contract test so that it instantiates and calls a real implementation, then regenerate the baseline with `--print-baseline` in the same pull request.

### Inventory gate

The inventory gate asks a closed-world question: does every package have the obligations it should, including the ones nothing else would notice are missing? `.github/scripts/check-inventory.cs` walks every `src/**/*.csproj` and checks each rule below ([#2896](https://github.com/dlrivada/Encina/issues/2896)). It does not measure line coverage: a package with no measured lines in the coverage report is a separate rule ([#2827](https://github.com/dlrivada/Encina/issues/2827)). Which packages are mutated is decided by [ADR-056](../architecture/adr/056-mutation-testing-scope.md); the gate only checks that every package has a recorded decision (INV-7).

| Rule | Finding |
| --- | --- |
| INV-1 | A project has no manifest in `.github/coverage-manifest/`. |
| INV-2 | A manifest has no project (`defaults.json` is exempt). |
| INV-3 | A folder `src/<dir>/` has tracked `.cs` files and no `.csproj` of its own. `check-src-projects.cs` ([#2838](https://github.com/dlrivada/Encina/issues/2838)) also guards against project-less folders, including untracked ones on disk. |
| INV-4 | A package has a benchmark gap: no benchmark and no justification, and no baseline entry. |
| INV-5 | A package has a load-test gap: no load test and no justification, and no baseline entry. |
| INV-6 | A baseline entry names an unknown package or rule, is a duplicate, records a gap that is already resolved, or has no issue number. With `--base-ref`, an entry added since that commit is also a finding. |
| INV-7 | A package has no recorded mutation-scope decision, or an entry of `.github/inventory/mutation-scope.json` is invalid: it names a missing package, is a duplicate, has an unknown decision, or lacks its reason or issue. With `--base-ref`, a `deferred` entry added since that commit is also a finding, and so is a package that was `required` in that commit and is no longer `required` while its project still exists under `src/`, unless the maintainer label `target-change-approved` approves a change to `excluded`. |

INV-4 and INV-5 also report a project that is missing from the scan output. The scan lists only folders with a `.csproj` directly under `src/<dir>/`, and names each one after its folder.

Whether a package has a benchmark or a load test, or is not applicable (N/A), comes from the output of `.github/scripts/perf-coverage-scan.cs`, including its hard-coded N/A patterns. The gate has no heuristics of its own for this.

#### Close a gap with a test

Adding a test class is not always enough, because the scan detects tests only in these ways:

| Gap | What the scan counts |
| --- | --- |
| Benchmark | A manifest in `.github/perf-manifest/` whose `project` value maps to the package, for example `Encina.Caching.Benchmarks` to `Encina.Caching`. Classes under `tests/Encina.BenchmarkTests` are not scanned. |
| Load test | A `*ScenarioFactory.cs` or `*ScenarioRunner.cs` file under `tests/Encina.NBomber`, in an area folder that the script's `areaToPackages` map assigns to the package. |
| Load test | A `*LoadTests.cs` file under `tests/Encina.LoadTests` whose name contains `GDPR` (every `Encina.Compliance.*` package), `Audit` (`Encina.Audit.Marten` and `Encina.Security.Audit`) or `Cdc` (every `Encina.Cdc*` package). |

If your test matches none of these, the gap stays open until `perf-coverage-scan.cs` learns to detect it.

#### Close a gap with a justification

Where [AGENTS.md section 9](../../AGENTS.md) allows skipping the test, a justification file closes the gap only if all of these hold:

- It is a `.md` file under `tests/Encina.BenchmarkTests` (for a benchmark gap) or `tests/Encina.LoadTests` (for a load-test gap).
- It has the heading `## Status: Not Implemented`.
- Its `## Related Files` section contains the literal path `src/<Package>/`. A wildcard closes nothing.
- The `Status` and `Related Files` headings count only outside fenced code blocks (` ``` ` or `~~~` fences). An example inside a fence closes nothing, and a path inside a fence is ignored.

#### The known-gaps baseline

`.github/inventory/known-gaps.json` lists the benchmark and load-test gaps that are accepted for now. Each entry has a `package`, a `rule` (`benchmark` or `load`) and the `issue` that will close it. The list can only shrink, and it must be empty to release 1.0 (the maintainer's decision on [#2896](https://github.com/dlrivada/Encina/issues/2896)). The script prints the current count as `Known gaps: <n> (<b> benchmark, <l> load)`.

#### The mutation-scope decisions

`.github/inventory/mutation-scope.json` holds one entry per `src/**/*.csproj` package: `{package, decision, reason, issue}`. The `decision` is one of:

- `required`: the package is in the mutation scope. It carries a `reason`.
- `excluded`: the package is deliberately out of the scope. It carries a `reason`.
- `deferred`: the decision is not made yet. It carries the `issue` that will make it. The file is seeded with `Encina` required and every other package deferred, all linked to [#5510](https://github.com/dlrivada/Encina/issues/5510).

INV-7 reports a package without an entry, an entry that names a missing package, a duplicate, an unknown decision, and an entry without its reason or issue. With `--base-ref`, adding a `deferred` entry is a finding too, so the deferred list can only shrink, and it must be empty to release 1.0 (the maintainer's decision on [#2896](https://github.com/dlrivada/Encina/issues/2896#issuecomment-6438477333)); a new package states its scope in its own pull request. The script prints the totals as `Mutation scope: <r> required, <e> excluded, <d> deferred`.

The rule checks that a decision exists, not that Stryker is wired to mutate the package ([#2829](https://github.com/dlrivada/Encina/issues/2829)).

With `--base-ref`, INV-7 also fails a package that was `required` in the base and is no longer `required` (its decision changed or its entry was removed) while its project still exists under `src/`. The finding names the package and says that removing it needs the maintainer's reviewed approval, per [ADR-056](../architecture/adr/056-mutation-testing-scope.md). A project deleted from `src/` may leave the list. The maintainer label `target-change-approved`, the same one the target ratchet uses, approves the removal, but only a change to `excluded`: a change to `deferred` (the deferred list can only shrink) or deleting the entry while the project exists still fails with the label. The script reads it at run time with `gh pr view` through its `--pr <number>` option (a positive integer, exit code 2 otherwise), and only when a removal was found, so an unavailable `gh` cannot fail a pull request that removes nothing. The inventory step of `ci.yml` passes `--pr` (the step has `pull-requests: read` and `GH_TOKEN`); without `--pr` a removal is never approved. Each approved removal is printed on the console and in the step summary as `APPROVED by target-change-approved  INV-7 <package>: removed from the required mutation scope`. When a removal exists and the label cannot be read, the check fails closed and the removal stays a finding. After the maintainer sets the label, the job needs "Re-run failed jobs" to pick it up.

#### CI step

A step of the `coverage-citations` job in `.github/workflows/ci.yml` runs the gate. It passes `--base-ref` with the base commit of the pull request, so a pull request cannot add a baseline entry or a `deferred` mutation-scope entry. A base commit without the baseline file is the first landing, and additions are not compared.

#### Run it locally

From the repository root, produce the scan first, then run the gate:

```powershell
dotnet run --file .github/scripts/perf-coverage-scan.cs -- --output artifacts/inventory/benchmark-coverage.json
dotnet run --file .github/scripts/check-inventory.cs -- --scan artifacts/inventory/benchmark-coverage.json --known-gaps .github/inventory/known-gaps.json
dotnet run --file .github/scripts/check-inventory.cs -- --self-test
```

Exit codes: 0 when clean, 1 on a finding or an input that cannot be read, 2 for invalid arguments.

### Per-package targets

Each manifest declares per-flag coverage targets in its `targets` section:

```json
{
  "package": "Encina.Caching",
  "targets": {
    "unit": 60,
    "guard": 20,
    "contract": 10
  },
  "files": { ... }
}
```

These targets are **not** used as the overall percentage threshold. They are per-flag floors used by the dashboard to color individual cells (see §Dashboard coloring). The overall package percentage is still computed by the obligations formula across all applicable flags.

Categories are **not** defined in `coverage-weights.json` anymore. That file contains 12 legacy categories (Full, Logic, Provider, Transport, Cloud, CDC, Validation, DistributedLock, Caching, TestingLibrary, Tooling, Excluded) with aggregate targets (ranging from 0% for Excluded to 85% for Full), but it is no longer referenced by the report generator. It is kept in the repo as historical documentation of the original category thinking; targets are now per-package in the manifests.

## Exclusions

Some files have **zero obligations** regardless of how many lines they contain. These are files whose inclusion in coverage metrics would be misleading. The exclusion rules are declared in `defaults.json` with `"tests": []`:

| Pattern | Match type | Reason |
| --- | --- | --- |
| `Log.cs` | exact | Source-generated `[LoggerMessage]` delegates — no logic |
| `GlobalSuppressions.cs` | exact | Only `[SuppressMessage]` attributes |
| `AssemblyInfo.cs` | exact | Assembly metadata |
| `*.g.cs` | glob | Auto-generated code (MSBuild, protobuf, analyzers) |
| `PublicAPI.Shipped.txt` | exact | Public API tracking file |
| `PublicAPI.Unshipped.txt` | exact | Public API tracking file |
| `*LogMessages.cs` | glob | Source-generated logging delegates |
| `^I[A-Z].*\.cs$` + contains interface | regex | Interface declarations — no implementation to test |

A file matched by these rules contributes **nothing** to obligations. It is not "uncovered"; it is "not applicable". The distinction matters because an uncovered file hurts the percentage while a not-applicable file leaves it untouched — which is what honesty requires.

## Dashboard coloring

The dashboard at <https://dlrivada.github.io/Encina/coverage/> renders per-package and per-flag coverage with a three-state coloring. The thresholds are computed in the client-side JavaScript (`docs/coverage/app.js`) against the targets supplied by the manifests.

### Per-flag cells and per-package headline

For a measured percentage `pct` against a target `target`:

- **🟢 PASS** — `pct >= target`
- **🟡 WARN** — `target × 0.8 ≤ pct < target`
- **🔴 FAIL** — `pct < target × 0.8`

This means a package falling between 80% and 100% of its target is visibly at risk (amber) but not yet failing (red). The 80% threshold is deliberately generous: a single test PR regression should not immediately turn the dashboard red, but it should warn before the situation is critical.

### Overall project percentage (no explicit target)

The headline overall number on the dashboard has no manifest target, so a fixed scale is used (defined in `coverage-report.cs`):

- **🟢 Green** — `overall ≥ 70%`
- **🟡 Amber** — `50% ≤ overall < 70%`
- **🔴 Red** — `overall < 50%`

This is a historical choice, calibrated to where Encina's obligations-based coverage was expected to land. It is not a target in the sense that packages have targets; it is a visual cue. The real enforcement happens at the per-package level where manifests carry explicit numbers.

## Data flow and the publishing pipeline

The coverage pipeline is three workflows, only the last of which touches GitHub Pages:

1. **CI Full** runs the test suites, generates Cobertura XML outputs per test type, and uploads them as artifacts (`coverage-report` consolidated plus per-type `test-results-*` artifacts).
2. **Publish Coverage** (`publish-coverage.yml`) is triggered by `workflow_run` when CI Full completes on `main`, or manually via `workflow_dispatch` with an optional `run_id` input. Its `publish-data` job computes the fresh coverage data and commits it to the orphan `dashboard-data` branch with `pages-dashboard-data.ps1 -Mode Persist` (see [`pages-dashboard-data.ps1`](../../.github/scripts/pages-dashboard-data.ps1)); it does not deploy anything itself.
3. **`docs.yml`** is the only workflow that deploys GitHub Pages. Because Pages uses the `workflow` build type, every deploy replaces the whole site, so a raw `cp -r docs _site` copy from a publisher would wipe the Jekyll site and the DocFX API reference (#1381 — this happened before this pipeline existed). Publish Coverage's `deploy` job instead calls `docs.yml` through `workflow_call` with no inputs; the fresh data already sits on the `dashboard-data` branch, and `docs.yml`'s `deploy` job lays that branch over the built site, inside the `pages` concurrency lock, before deploying. The deploy never reads the live Pages site (#3746).

### Publish Coverage steps (from `.github/workflows/publish-coverage.yml`)

`publish-data` job:

1. **Fail loud on a broken source run.** If the triggering `workflow_run` did not conclude `success`, the first step prints `::error title=Source run did not succeed::...` and exits 1 — the workflow fails visibly instead of silently concluding `skipped` as it used to (#1361). `workflow_dispatch` skips this check.
2. **Resolve the source run ID.** Uses the manual input if provided, the triggering workflow_run ID if automatic, or falls back to the latest successful CI Full run via `gh run list`.
3. **Download the `coverage-report` artifact** from that run with `actions/download-artifact@v8` + `run-id:`.
4. **Stage the fresh data under `overlay/coverage/data/`**: `latest.json` from the artifact's summary, `badge.svg`/`badge.json`, and `docref-index.json` — but only when the candidate index has at least one entry with data; an empty or missing candidate leaves the index out of the overlay, so persisting keeps the `dashboard-data` branch's previous committed copy (see [DocRef convention](#docref-convention)).
5. **Inject the `runId`** into `latest.json` using `jq` so that future recalculations know which GitHub Actions run produced this snapshot, then **archive the snapshot** with a timestamped filename `{YYYY-MM-DDTHHMMSSZ}.json` alongside it.
6. **Build the history file from the branch copy.** First run `pages-dashboard-data.ps1 -Mode Read -Domain coverage -OutDir base/coverage`, then build the base `history.json` from the `dashboard-data` branch copy. The publisher uses the branch copy when it is present and non-empty; otherwise it runs `pages-dashboard-data.ps1 -Mode Live -Domain coverage -OutDir live/coverage` (skipped when the branch already carries the files) and uses the larger, by entry count, of the live Pages copy and the copy committed at `docs/coverage/data/history.json`. In `-Mode Live` a 404 writes nothing; any other failure (HTTP error, timeout, empty or invalid JSON) fails the job, so an outage is never mistaken for an empty history. `coverage-history.cs` then appends the new entry.
7. **Persist the staged files** to the orphan `dashboard-data` branch with `pages-dashboard-data.ps1 -Mode Persist -Domain coverage -OverlayRoot overlay`, only the files this workflow owns. This is committed before the deploy is requested, so a deploy the `pages` concurrency group cancels, or one that fails, loses no dashboard data: the next deploy of any kind reads the branch inside the lock. The docs content of a cancelled docs deploy is not on that branch; the next docs run republishes it.

`deploy` job: calls `./.github/workflows/docs.yml` via `workflow_call`, with no inputs — the fresh data is already on the `dashboard-data` branch.

### `docs.yml`: the single deployer

`docs.yml` builds and deploys the whole Pages site, whether triggered directly (a push to `docs/**` or `src/**`) or through one of the four publishers' `workflow_call`. On the deploy path (`main`, not a pull request):

1. **`build-docs` stages the `dashboard-data` branch** of all four dashboards (coverage, mutations, benchmarks, load-tests — `latest.json`, `history.json`, `docref-index.json` and siblings, plus badges) into `_dashboards/`, in the step "Stage persisted dashboard data for the renderers". It does not fetch the live Pages site (#3746). The staging only feeds the citation renderers below (`continue-on-error: true`, per INV-002); the dashboard data itself is not copied into the site here. If a renderer skips, the `cited-by.json` that Jekyll copied from `docs/` (if any) stays.
2. **Render the `covref`/`mutref`/`perf` citation markers** in `docs/` (and `src/` for cov/mut) against the staged `docref-index.json` files, with `cov-docs-render.cs`, `mut-docs-render.cs` and `perf-docs-render.cs`.
3. **Build Jekyll and DocFX**, merge the DocFX output into `_site/api/`, copy the rendered `cited-by.json` files into `_site/*/data/`, and upload the result as the `docs-site` artifact (a tar).
4. **`deploy` downloads `docs-site` and runs `pages-dashboard-data.ps1 -Mode Assemble -SiteRoot _site`**, inside the `pages` concurrency lock: it removes the committed `docs/<domain>/data` copies and badges from the site (except `cited-by.json`), then lays only the `dashboard-data` branch over it. The live Pages site is never read (#3746). The deploy fails when the branch does not exist, on any git failure, when an assembled JSON file is empty or does not parse, or when any of the four dashboards lacks `latest.json` or `history.json` on the branch. Because the deploy fails closed in that way, after recreating the branch or adding a new dashboard each publisher must persist once before a docs push can deploy.
5. **Upload and deploy** the Pages artifact. Pull requests only run `build-docs` (steps 1-3, scoped to build correctness) and never deploy.
6. **Smoke-check the deploy**: after `deploy-pages`, the `deploy` job requests the site root (must be HTTP 200 with `text/html`, so an unrendered raw-copy deploy fails), `/api/`, each dashboard's landing page and its `data/latest.json`, retrying up to 6 times 20 seconds apart to absorb Pages propagation delay. Any non-200 fails the deploy with one `::error` line per URL.

The `pages` concurrency group lives only on `docs.yml`'s `deploy` job, so a publisher calling it through `workflow_call` never waits on a group it already holds. Reading the dashboard data from the `dashboard-data` branch inside that lock, rather than at the start of the ~15-minute `build-docs`, closes a lost-update race (2026-09-27: docs runs 36324402010/36324661640 reverted the mutation data that Publish Mutations Data run 36323680322 had deployed) and means a pending deploy the `pages` group cancels loses no dashboard data, since that data is already committed to the `dashboard-data` branch and the deploy that superseded it reads that branch. The docs content of a cancelled docs deploy is not on the branch; the next docs run republishes it.

### Freshness check

`.github/scripts/dashboard-freshness.cs` reads each dashboard's live `data/latest.json` and compares its top-level `timestamp` against `--max-age-days` (default 8). `.github/workflows/dashboard-freshness.yml` runs it daily and on `workflow_dispatch`, printing one OK/STALE/ERROR line per dashboard to the job summary and failing the workflow if any dashboard is stale, unreachable or missing a usable timestamp. Run it locally with `dotnet run --file .github/scripts/dashboard-freshness.cs`.

### The history file

The source of each dashboard's `history.json` is the copy on the `dashboard-data` branch, maintained entirely by the `publish-data` job above (each publisher reads it with `pages-dashboard-data.ps1 -Mode Read -Domain <domain> -OutDir base/<domain>` before it appends). It is served live on Pages (`https://dlrivada.github.io/Encina/coverage/data/history.json`) after the next deploy. A publisher uses the branch copy when it is present and non-empty; otherwise it reads the live copy with `pages-dashboard-data.ps1 -Mode Live` (a 404 writes nothing; any other failure fails the job) and uses the larger, by entry count, of the live Pages copy and the copy tracked at `docs/coverage/data/history.json`; nothing commits the live data back to that tracked copy, so **the tracked copy is not current** — do not read it as a source of today's numbers.

It contains at most **100 entries**. When the 101st entry is appended, the oldest entry is removed. Each entry is intentionally lightweight (the full snapshot is kept separately in the archived `{timestamp}.json` file) and contains:

| Field | Description |
| --- | --- |
| `timestamp` | ISO 8601 UTC |
| `file` | Name of the archived full snapshot |
| `coverage` | Overall percentage, integer |
| `obligations` | Total obligations in this snapshot |
| `met` | Met obligations in this snapshot |
| `runId` *(optional)* | GitHub Actions run ID — enables retroactive recalculation |
| `perFlag` *(optional)* | Per flag (unit, guard, contract, property, integration), for the trend chart: `{ coverage, covered, total, attainment? }`; a bare percentage number in entries published before #3797, for the flags no recalculation has rewritten (see [Fields in the published data](#fields-in-the-published-data)) |
| `attainment` *(optional)* | The [target attainment](#target-attainment) object of the snapshot; absent in entries published before the metric existed |

The 100-entry cap is historically motivated — at one snapshot per successful CI Full run on `main`, it covers several months of history. The archived snapshot files are not retained on Pages beyond the latest one (`pages-dashboard-data.ps1 -Mode Persist` prunes earlier timestamped snapshots on every persist, #1386); for full historical detail beyond `history.json`'s 100 entries, the raw CI artifacts of each run are the source of truth. The lightweight `history.json` exists for fast dashboard loading, not as the primary data store.

## DocRef convention

Documentation cites coverage through stable identifiers instead of hand-typed percentages, which drift (#1090). The convention mirrors the mutation and performance dashboards ([SPEC-001](../specifications/SPEC-001-coverage-docref-citations.md)):

```text
cov:<Package>/<path-in-package>.cs
```

Examples: `cov:Encina.Marten/MartenAggregateRepository.cs`, `cov:Encina/Pipeline/Behaviors/CommandActivityPipelineBehavior.cs`.

The unit of citation is the **file**, with a per-flag breakdown: line-level citations would go stale on every commit.

### The index

`coverage-report.cs` writes `docref-index.json` next to the summary on every CI Full run, and Publish Coverage serves it at `coverage/data/docref-index.json`. The set of IDs comes from the **manifests**, not from which files produced Cobertura data in the run: every manifest entry with at least one applicable flag and an existing source file has an ID, so citations stay stable across partial runs. Each entry contains:

| Field | Meaning |
| --- | --- |
| `package` | Package name (e.g. `Encina.Marten`) |
| `path` | Source path from the repository root |
| `coverage` | File-level obligations coverage (`metObligations / obligations`), over the flags that have data; `null` when no flag has data |
| `obligations`, `metObligations` | Obligations counted for the file in this run |
| `flags` | Applicable flags from the manifest, in the order unit, guard, contract, property, integration |
| `noData` | `true` only when **no** applicable flag produced data for the file in this run |
| `perFlag` | Per flag: `total`, `covered`, `coverage` (all `null` when that flag has no data), `target` (the package target from the manifest, or `null`) and `noData` |
| `lastRun` | ISO timestamp of the report |
| `dashboardUrl` | Deep link to the package row on the dashboard (`#pkg-<Package>`) |

A flag has `noData: true` when the run produced no Cobertura data for the file under that flag (no report for the flag, or the file absent from it). Such a flag is left out of the file-level obligations, exactly as the package aggregation leaves it out.

### Citation markers in documentation

**Tables**, expanded by `cov-docs-render.cs`. The pattern is a glob over DocRef IDs:

```html
<!-- covref-table: cov:Encina.Marten/Projections/* -->
(generated table — do not edit)
<!-- /covref-table -->
```

**Inline values**, as `<id>:<field>`:

```html
Unit coverage of the aggregate repository:
<!-- covref: cov:Encina.Marten/MartenAggregateRepository.cs:unit -->0/0 (target 38%)<!-- /covref -->.
```

Inline fields: the scalar fields of the table above (`package`, `path`, `coverage`, `obligations` rendered as `met/total`, `metObligations`, `flags`, `noData`, `lastRun`, `dashboardUrl`) and one per flag (`unit`, `guard`, `contract`, `property`, `integration`) rendered as `covered/total (target N%)`, or `no data`. `perFlag` itself is not an inline field: cite the flag by name.

Markers inside fenced code blocks (a fence closes only on the same character, at least as long as it opened, so a four-backtick fence can quote a three-backtick example) and inside inline code spans are literal text: they are not expanded, cited or validated. Content outside marker blocks is never modified. A marker block cannot contain another marker, so an opener without its closer is left untouched with a warning instead of swallowing the text up to a later closer. A glob with no match or an unknown ID renders as a `⚠` line instead of breaking the Pages deploy. Markers are scanned in `docs/`, `src/` and the `.md` files at the repository root.

### Live example

The inline projection pipeline fixed in #1095:

<!-- covref-table: cov:Encina.Marten/Projections/* -->
(generated on the next Publish Coverage run)
<!-- /covref-table -->

File-level coverage of `MartenAggregateRepository.cs` on the last CI Full run: <!-- covref: cov:Encina.Marten/MartenAggregateRepository.cs:coverage -->(generated on the next Publish Coverage run)<!-- /covref -->.

### Cited-by index and the dangling-citation gate

`cov-docs-render.cs` also writes `coverage/data/cited-by.json`, mapping each DocRef to the `file:line` locations that cite it (markers and prose mentions that exist in the index). The dashboard shows it in the **Cited In** column of the package table.

A **dangling citation** (an ID that no longer exists, or a field outside the schema above) fails the `coverage-citations` job of `ci.yml` on every pull request, docs-only ones included. The gate runs `cov-docs-render.cs --check-dangling`, which validates IDs against the pull request's own manifests and `src/` tree and fields against the fixed schema; it needs neither coverage data nor GitHub Pages, so citing a file the same pull request adds passes and citing a file it deletes fails. Anything that looks like a covref marker but is not a well-formed block (a field outside the schema, a missing field, an opener split over two lines, an opener without its closer) is also an error, and so is a dangling prose mention on the same line as a marker.

## Recalculation: how methodology changes propagate to history

`coverage-recalculate.cs` is the mechanism that brings historical data up to the **current** formulas. When the obligations model changes, when a new flag is added or when exclusion rules are refined, it rebuilds the coverage figures from the raw CI artifacts of the historical runs that still have them. Not every value in a history entry is rebuilt (see step 5 below). Target attainment in particular is never recomputed, so a change to per-file targets does not reach history.

### Process

1. Read the history file: `--history <path>`, by default `docs/coverage/data/history.json` (that tracked copy [is not current](#the-history-file)). A `--history` path that does not exist is an error; the repository's own file is not used instead.
2. For each entry that has a `runId` (`--runs <N>` limits the run to the last N of them), attempt to download the raw artifacts from that GitHub Actions run via `gh run download`, then check that the download is complete:
   - First try the consolidated `coverage-raw-{runId}` artifact.
   - If that fails, empty the download folder and fall back to downloading the individual `test-results-*` artifacts with `--pattern`.
   - List the run's artifacts with `gh api`. Every `test-results-*` artifact the run lists, expired ones included, must have Cobertura data in the download.
   - Missing data, a failed listing or a run that lists no `test-results-*` artifact makes that run **fail**: its entry is left as published.
   - **Limitation** ([#4847](https://github.com/dlrivada/Encina/issues/4847)): the artifact list is the only record of the run's shards. A test job that never uploaded its artifact is not detected as a partial download (the published figures came from the same artifacts). A flag wholly absent from the regenerated summary is handled by the keep-published rules of step 5. [`publish-coverage.yml`](../../.github/workflows/publish-coverage.yml) publishes automatically only from successful CI Full runs; a manual dispatch does not check the conclusion of a `run_id` it is given, and a successful test job with no result files uploads nothing (`if-no-files-found: ignore`).
3. Re-execute `coverage-report.cs` against the freshly downloaded Cobertura XMLs. If it prints that it could not parse a Cobertura file, the run **fails**, even though `coverage-report.cs` exits with 0. A coverage manifest that cannot be parsed only produces a warning and does not fail the run ([#4846](https://github.com/dlrivada/Encina/issues/4846)).
4. Read the regenerated `encina-coverage-summary.json`.
5. Update the corresponding entry. If the regenerated summary has `obligations` = 0 (the run measured nothing), the entry is skipped and left as published. Otherwise:
   - The combined `coverage` (an integer, truncated as `coverage-history.cs` does), `obligations` and `met` are rewritten only when the summary has every flag the entry had published. A value the summary lacks keeps the published one; it is never written as 0.
   - For each flag in the summary, `perFlag.<flag>` is written as `{ coverage, covered, total }`, plus the per-flag `attainment` the entry was published with, if any (never recomputed). This also applies to a flag that held a bare percentage.
   - A published flag that the summary lacks keeps its value as it is (object or bare number). The entry then also keeps its published combined `coverage`, `obligations` and `met`, which include that flag's data, and the script prints a `WARNING` naming the missing flags. The combined figures of such an entry therefore do not follow from its rewritten flags.
   - An entry published without `perFlag` (or with an empty one) does not say which flags its combined figures include. It is left untouched unless the regenerated summary has all five flags; the console then reports `SKIP`, not an update.
   - **Retired flag:** if a flag is ever retired, the combined `coverage`, `obligations` and `met` of the entries that published it can never be recalculated again, while their other flags are still rewritten; an entry without `perFlag` is then never rewritten at all. Only a `WARNING` on the console reports such a mixed entry; nothing in the history file records it.
   - The entry-level `attainment`, `runId`, `timestamp` and `file` are not touched.
   - `lines`, `covered` and `categories` are not written. A key already in an entry stays as published, so the `lines` that older entries carry may be stale; it is not one of the [history fields](#the-history-file).
6. Write the whole history back to the same file. The script publishes nothing.

### Exit code

| Exit code | When |
| --- | --- |
| `1` | An unknown argument, an argument without its value, or a `--runs` value that is not `all`, a number or `last-<number>`. Nothing is rewritten. |
| `1` | The history file is missing, empty or not a JSON array, or `coverage-report.cs` is not found. A file that is not valid JSON stops the script with an unhandled error (non-zero). |
| `1` | Any run failed: download, artifact listing, incomplete data, report failure, an unparseable Cobertura file, missing summary or `overall` section, or an exception. The failed entries are left as published; the others are still recalculated and written. |
| `0` | Otherwise. A skipped entry (no `runId`, a run that measured nothing, or an entry without `perFlag` whose run lacks a flag) is not a failure. |

`dotnet run .github/scripts/coverage-recalculate.cs -- --self-test` checks the entry update rules of step 5 and the whole flow (partial downloads, the skip, warning and failure branches, and exit codes), with fake `gh` and `dotnet` calls.

### Limitation — the 90-day artifact retention

GitHub Actions retains workflow artifacts for **90 days by default**. Once the artifacts for a given run expire, `gh run download` fails, the recalculation script prints `FAILED: Could not download artifacts for run {runId}` and that run counts as failed. The history entry remains in place with its old values, untouched, and the script ends with [exit code](#exit-code) 1. By default the script processes every run in the history, so a history with runs older than the retention window always ends with 1; use `--runs <N>` to stay inside the window.

The tracked `docs/coverage/data/history.json` (the default of `--history`) is not current and its entries are all older than the window, so no N of 1 or more works with it: take the history from the `dashboard-data` branch. `--runs <N>` takes the last N entries that have a `runId`, and N is the number of such entries published within the last 90 days.

```powershell
New-Item -ItemType Directory -Force artifacts | Out-Null
git fetch origin dashboard-data
git show origin/dashboard-data:coverage/data/history.json | Set-Content artifacts/coverage-history.json
$history = Get-Content artifacts/coverage-history.json -Raw | ConvertFrom-Json
$n = @($history | Where-Object { $_.runId -and [datetime]$_.timestamp -gt (Get-Date).AddDays(-90) }).Count
dotnet run .github/scripts/coverage-recalculate.cs -- --history artifacts/coverage-history.json --runs $n
```

The timestamp is the publication time, so an entry published by hand long after its run can still fail to download; lower N if the oldest one does.

This is a hard constraint of the platform on the free tier. The performance measurement infrastructure (see ADR-025) addresses this for benchmarks and load tests by archiving raw data in an orphan git branch (`perf-raw`), which has no retention limit. For coverage, the equivalent solution would be to commit the Cobertura XMLs to a `coverage-raw` branch. This is a possible future improvement; it is not currently implemented because the coverage methodology has been stable enough that 90 days of recalculation window has sufficed.

**What this means in practice:** if you change an obligations-related formula today and run `coverage-recalculate.cs`, you will update the values step 5 lists as rewritten, in history entries for runs up to ~90 days old. Older entries keep their pre-change values, as do the entries of runs that failed and the combined figures of an entry whose run lacks a published flag. The dashboard reads the history on the `dashboard-data` branch, so it changes only if the recalculated file is persisted there, which nothing does automatically. Once persisted, its historical trend graph shows a discontinuity at the 90-day boundary whenever a formula changes — and that discontinuity is visible precisely because the methodology is honest about what could and could not be reprocessed.

## Known limitations and honest disclosures

The methodology is deliberate and imperfect. These are the trade-offs we know about.

1. **Obligations double-count identical lines across flags.** A line covered by both unit and integration tests contributes two met obligations. This is intentional — being covered from two angles is better than being covered from one — but it means the absolute numbers (e.g., "224,430 total obligations") are larger than the NCLOC of the project. Readers should interpret the **percentage**, not the raw obligation counts, when comparing to NCLOC.

2. **Per-file manifests drift from source code.** New files added to `src/` do not automatically appear in the manifest until `generate-coverage-manifest.cs` runs. Until then, their coverage is not counted. This is mitigated by running the generator on every coverage update. The default run (`dotnet run --file .github/scripts/generate-coverage-manifest.cs`) is append-only: it adds entries for source files that have none, creates missing manifests, never modifies or removes an existing entry, leaves a manifest with nothing to add byte-untouched, and prints the added files per package. A manifest that gains entries is rewritten in the generator's canonical formatting (2-space indent, LF, final newline). Add `-- --dry-run` to preview the plan first. Only `-- --full` recomputes `defaultTests` of existing entries and removes (and prints) entries whose source file is gone.

3. **Manifest-source drift is not enforced in CI.** Nothing currently fails the build if a file exists in `src/` but not in any manifest, or vice versa. A warning is logged but the workflow continues. Tightening this is a possible improvement.

4. **Automatic test-type classification is heuristic.** Rules in `defaults.json` match on filenames. A file named `FooStore.cs` is assumed to need integration tests, but if it is actually a pure in-memory helper with no SQL, the classification is wrong and the obligations percentage is artificially low. The override mechanism exists for exactly this case, but using it requires a human to notice.

5. **The 100-entry history cap discards old trend data.** The trend chart on the dashboard shows at most the last 100 snapshots. Longer-term analysis requires reading the archived `{timestamp}.json` files or going to the raw CI artifacts.

6. **Recalculation cannot reach beyond 90 days.** Described above. The dashboard's historical trend is most accurate for recent data.

7. **There is no source-code deep linking.** The dashboard knows which files belong to which package but does not generate links back to the GitHub source. The data to do so is present; the UI is not wired for it. This is a future improvement.

8. **The overall thresholds 70/50 for green/amber/red are historical, not computed.** Unlike per-package targets (which come from manifests), the overall dashboard headline uses fixed cutoffs. They reflect where Encina was when the dashboard was built and may need revision as the project matures.

### A local run that records almost no hits (dropout)

This section is for a contributor whose local coverage run passed every test but reports next to nothing covered.

**Symptom.** A local unit run with `--filter "FullyQualifiedName~Dapper|FullyQualifiedName~DeadLetter"` passed its tests, but its Cobertura file reported almost nothing covered, and 0 covered lines in the three Dapper assemblies (`Encina.Dapper.SqlServer`, `Encina.Dapper.PostgreSQL`, `Encina.Dapper.MySQL`). It was observed once and its Cobertura file was not retained. A rerun with the Include setting `[Encina.Dapper.*]*` reported the expected per-file numbers ([#4917](https://github.com/dlrivada/Encina/issues/4917)). These observations come from worker local runs (December 2026) that left no retained artifact, not from dashboard data, so this page types no figure for them.

**Cause (not confirmed).** The hypothesis of [#4917](https://github.com/dlrivada/Encina/issues/4917) is that the hit data is lost when the test host exits with many assemblies instrumented. Six controlled worker runs (one at a time, `-maxcpucount:4`, Release, filter `FullyQualifiedName~Encina.UnitTests.Messaging`) did not reproduce it: the three runs without the Include setting gave nearly identical results from run to run, and the three with it gave identical results. Those runs also left no retained artifact.

**What to do.**

- Run one coverage run at a time: no parallel build or test run on the same worktree or machine.
- To measure the package you changed, restrict instrumentation to its assembly with the coverlet Include setting, passed after `--`:

  ```powershell
  dotnet test tests\Encina.UnitTests -c Release --filter "FullyQualifiedName~Encina.UnitTests.Messaging" --collect "XPlat Code Coverage" -- DataCollectionRunSettings.DataCollectors.DataCollector.Configuration.Include="[Encina.Messaging]*"
  ```

  The guard flag takes the same form (same form, not measured here):

  ```powershell
  dotnet test tests\Encina.GuardTests -c Release --filter "FullyQualifiedName~Encina.GuardTests.Messaging" --collect "XPlat Code Coverage" -- DataCollectionRunSettings.DataCollectors.DataCollector.Configuration.Include="[Encina.Messaging]*"
  ```

  Include makes the instrumented set much smaller. The lines of the other assemblies are then absent, so never use it for a run whose output feeds the full per-flag targets. An Include run may or may not fall below the 10000-line floor of the check below (a small package does, a bigger one such as Dapper may not), so a dropout inside an Include run is detected only when it stays above the floor; otherwise compare it with the expected per-file numbers of that package.
- Rerun when in doubt.

**The check ([#4917](https://github.com/dlrivada/Encina/issues/4917)).** In every mode that reads coverage data, `.github/scripts/coverage-report.cs` prints `WARNING: probable coverage dropout in the <flag> flag` when the unit or guard flag has at least 10000 coverable `src/` lines and fewer than 0.5% of them covered. The contract, property and integration flags are narrow and are never judged. `--check-targets` also records a `probable-dropout` finding, which fails under `--enforce`; CI runs `--check-targets` report-only today, so there it is a warning in the job summary. A heavily filtered local run can legitimately sit under the threshold; the warning then tells you to confirm with the Include setting. Self-tests: `dotnet run --file .github/scripts/coverage-report.cs -- --self-test` and scenario 24 of `.github/scripts/coverage-report-selftest.ps1`.

**Margin.** The published per-flag coverage history (`docs/coverage/data/history.json`) has the unit and guard flags well above the 0.5% threshold, but it predates this check, so read the first full CI report after the check merges for the warning.

**Limit.** The check judges only the flag total. A partial dropout is not detected: some assemblies at 0, or a lost unit shard hidden by the per-line maximum merge, while the flag stays at 0.5% or more. A per-package rule is tracked in [#5514](https://github.com/dlrivada/Encina/issues/5514).

## How to read the dashboard

Visit <https://dlrivada.github.io/Encina/coverage/>. Key elements:

- **Headline percentage** at the top with its obligations breakdown and link to the triggering CI run.
- **Coverage Over Time** chart with toggle between combined and per-flag views, plus a **Targets met** toggle that plots the pairs-met ratio from the `attainment` object of the history entries (entries without it are skipped, so the series starts with the first run after the metric was added).
  - **Guard** plots guard attainment (the guard flag's `attainment.lineWeighted`, as a percentage), not the raw guard percentage. The raw figure counts every line of each file, while guard tests only execute argument checks, so it stays flat ([#3797](https://github.com/dlrivada/Encina/issues/3797)). Entries without that value are skipped, and the 85% target line is hidden while this series is shown.
  - The other flag series plot the coverage percentage. Entries without data for the flag are skipped, not plotted as 0.
  - **Show lines** plots the covered and coverable line counts of each selected flag; for **Combined** it plots obligations met and obligations. Entries without counts are skipped. It has no effect on **Targets met**.
  - The text under the chart gives the change and the latest value. In every view except the Combined percentage, it also names the series; with several series it describes the first one drawn.
  - Guard attainment and the per-flag line counts therefore start with the first run published after #3797 (recalculation can add line counts to older entries, but not attainment).
- **Target Attainment** card (see [Target attainment](#target-attainment)). The large headline is the pairs-met ratio, uncoloured because it has no target. Small text below shows line-weighted attainment, mean gap and lines to cover, and the counts of pairs with no data, without a line count (unweighted) and of which zero-target. Under it, a table of `fileTargets` rows can be filtered by package, flag, status and a text search, and sorted by any column; it opens sorted by gap, descending, and shows 50 rows per page with a button for more. A row's status uses the three-state rule under [Dashboard coloring](#dashboard-coloring) against the row's own target (MET is green; BELOW is amber from 80% of the target, red under it). A target of 0 shows a grey ZERO badge, can be filtered as Zero target, and is listed per package under the counts. A snapshot from before the metric shows "n/a" and a note instead.
- **Coverage Distribution** (sunburst) showing which packages contribute which portions.
- **By Package table** with sortable columns for each flag's coverage and target. Package names can be filtered by search or by prefix. A "Show Lines" toggle switches from percentages to raw line counts.
- **File Detail** expansions under each package row.
- **Copy to Excel** button exports the current table as TSV.

Every cell is colored by the pass/warn/fail rules above. Cells with no data (flag not applicable, or no test artifact arrived) are shown as grey with an explanatory label.

**Packages that are "not measured".** The package list is seeded from the manifest files in `.github/coverage-manifest/` (every file except `defaults.json`), and the measured file results are joined onto it. A package that has a manifest but no Cobertura data for any of its files under any applicable flag is reported with `measured: false` in `encina-coverage-summary.json` and `latest.json`, and is listed in the top-level `unmeasuredPackages` array (omitted when empty). The dashboard shows it as "not measured" in one cell and lists it in the "Packages Not Measured" warning block; it is never shown as 0% and never counted as met, and it adds no obligations, so the overall ratios do not change. A measured 0% and a missing measurement are different facts: the first means the tests ran and covered nothing, the second means no coverage data arrived. The report also prints a warning naming each such package, and `dotnet run --file .github/scripts/coverage-report.cs -- --check-unmeasured [--input <dir>]` writes the normal outputs and then exits 1 listing them (it also exits 1 when the input directory is missing or no manifest loads). The maintainer decided on 2026-10-26 that a package without coverage data must fail CI ([#2827](https://github.com/dlrivada/Encina/issues/2827)); the check is not wired into CI yet, which is tracked in [#2896](https://github.com/dlrivada/Encina/issues/2896).

## Flag assignment check (--check-flag-assignment)

This section is for maintainers who see a flag's package row read 0 or low although that flag's tests run. It explains why that happens and how to find and fix the cause.

### Why a flag can run tests and still read 0

The default report computes a flag's package row only over the files whose manifest entry lists that flag: the file's `override`, or `defaultTests` when it has no override. A file missing from the manifest gets unit and guard. A test project can therefore execute real package code in files that are not assigned to its flag. Those lines count nowhere, so the flag's package row can stay at 0 or low while the tests pass.

The check finds these gaps. For every package and flag it lists each source file whose lines that flag executes (hits above 0) but that the manifest does not assign to the flag, with the executed and total instrumented lines.

A file counts as assigned to a flag only when the flag is in the file's `override`, or in `defaultTests` when there is no override; a file missing from the manifest gets unit and guard. This is the same resolution the package row uses.

A per-file target does not assign a flag. It adds an obligation in the "Per-file targets" table, but it does not widen the package row, so the lines stay outside it. A file that has a per-file target for the flag but lacks the flag in `override` or `defaultTests` is still reported, marked `(has a per-file target, not in the package row)`.

The check skips a package without a manifest, a generated file (path under `/obj/` or ending in `.g.cs`), a file with no executed line, and a file the manifest excludes on purpose (an empty `override`, whatever its targets say).

### Run it

Run the tests of each flag first, as in [Per-file targets and justifications](#per-file-targets-and-justifications), so that the top folder of every Cobertura report names its flag (`UnitTests`, `GuardTests`, `ContractTests`, `PropertyTests`, `IntegrationTests`). Then, from the repository root:

```powershell
dotnet run --file .github/scripts/coverage-report.cs -- --check-flag-assignment [--min-lines <n>] [--input <dir>] [--output <dir>]
```

| Option | Default | Meaning |
| --- | --- | --- |
| `--input` | `artifacts/test-results` | Folder with the per-flag Cobertura files |
| `--output` | `artifacts/coverage` | Folder where `flag-assignment.json` is written |
| `--min-lines` | `5` | Whole number of 1 or more. The limit is inclusive: a file with exactly `n` executed lines fails |

### Read the output

The output is plain text: a header line, a table ordered by executed lines (largest first), the path of the JSON file and, on failure, a `Fix:` line. A pair whose file has a per-file target for the flag is marked `(has a per-file target, not in the package row)`; a pair under the threshold is marked `(below --min-lines)`, after the target suffix when both apply. The JSON file has the fields `minLines`, `pairs`, `failing` and `files[]`; each entry of `files` has `package`, `flag`, `file`, `executedLines`, `totalLines`, `hasFileTarget` (a boolean) and `failing`.

This is illustrative output from contract, guard and unit runs filtered to the caching packages. The real run printed more rows; they are trimmed here, and the target suffix on the second row is added to show its form. The numbers in angle brackets are placeholders, not measured figures; the real figures come from the run.

```text
FLAG ASSIGNMENT: <pairs> file/flag pair(s) execute lines under a flag the manifest does not assign; <at-or-above> at or above --min-lines 5
  Package                              Flag         Executed  Total  File
  Encina.Security.ABAC                 contract        <executed> <total>  Persistence/CachingPolicyStoreDecorator.cs
  Encina.Caching                       guard           <executed> <total>  Configuration/CachingOptions.cs  (has a per-file target, not in the package row)
  Encina.Caching                       contract        <executed> <total>  Abstractions/IQueryCacheKeyGenerator.cs  (below --min-lines)
  JSON:     artifacts\flag-assign\flag-assignment.json
  Fix: add the flag to the file's override or defaultTests in the manifest when the tests are real (keep or add the per-file target and justification), or replace reflection-only tests.
```

| Exit code | When |
| --- | --- |
| 0 | No file reaches `--min-lines`, including when nothing is unassigned |
| 1 | At least one file reaches `--min-lines` |
| 1 | The check cannot run: no manifest loaded, a manifest or a Cobertura report failed to parse, no Cobertura data or no executable source lines found, input folder missing, invalid `--min-lines` (including no value), or combined with another `--check-*` mode (it runs as its own step) |

### Fix a gap

```mermaid
flowchart TD
    A[Row in the output] --> B{Do the tests exercise the file on purpose?}
    B -->|Yes, real tests| C[Add the flag to override or defaultTests; keep or add the target and justification]
    B -->|Only reflection-only or incidental| D{Is the execution an obligation?}
    D -->|Yes| E[Replace them with tests of the file behaviour]
    D -->|No| F[Leave the file unassigned]
    C --> G[Re-run the check]
    E --> G
    F --> G
```

1. If the tests are real, add the flag to the file's `override` (or to `defaultTests` when the file has no override); that is what changes the package row. Keep or add the per-file target with a one-sentence justification so the obligation is explicit; the target alone does not silence the check or change the package row.
2. If the executed lines come only from reflection-only or incidental tests, replace them with tests that exercise the file's behaviour, or leave the file unassigned when the incidental execution is not an obligation.
3. Re-run the check.

Worked example: [#2920](https://github.com/dlrivada/Encina/issues/2920) and [PR #2924](https://github.com/dlrivada/Encina/pull/2924). In `Encina.Compliance.Consent` the contract, guard and property rows read 0 or low because the tests executed files the manifest did not assign to those flags. The fix was real tests for the assigned files, overrides that add the flags (these changed the package rows), and per-file targets with justifications (these added per-file obligations).

The check is not wired into CI yet ([#2935](https://github.com/dlrivada/Encina/issues/2935)). Running it over all candidate pairs and fixing them is [#2936](https://github.com/dlrivada/Encina/issues/2936).

## CRAP (Change Risk Anti-Patterns)

CRAP is a per-method risk score computed alongside the obligations model, from the same Cobertura data. It answers a different question than the rest of this document: not "is this file covered to its target?" but "is this specific method both complex and undertested?" — the combination that produces bugs no one notices until production.

### Formula

```text
CRAP(m) = comp(m)^2 * (1 - cov(m))^3 + comp(m)
```

- `comp(m)` — the method's cyclomatic complexity, read directly from Cobertura's `<method complexity="">` attribute. Cobertura computes this per method when the collector runs; Encina does not recompute it.
- `cov(m)` — the method's own line coverage, as a fraction in `[0, 1]` (`covered lines / coverable lines` for that method, from the `<lines>` Cobertura nests under the method).

A simple method (`comp = 1`) scores near 1 regardless of coverage. A complex, fully-covered method's CRAP collapses toward `comp` (the `(1 - cov)^3` term vanishes). A complex, uncovered method's score grows with the cube of the coverage gap — CRAP punishes complexity left untested far more than complexity alone.

### Why CRAP uses combined coverage, not the per-flag obligations model

Every other figure in this document — the obligations percentage, the per-package targets, the dashboard cells — is scoped to the flags a file's manifest entry declares applicable (see [the obligations model](#the-obligations-model) and [per-file manifests](#per-file-manifests-and-automatic-classification) above). A method's CRAP score does not use that scoping: `cov(m)` is the **union of covered lines across every Cobertura report available** — unit, guard, contract, property and integration alike — regardless of which flags the file's manifest lists.

This is a deliberate, narrow departure, not an inconsistency: the obligations model measures whether the test suite delivers the *kind* of assurance the team decided a file needs (a store needs an integration test even if its unit test already hits every line). CRAP measures something else — the risk of shipping a specific complex method with no test exercising it at all. That risk is real whether the method ends up covered by a unit test, an integration test, or a property test the manifest never asked for. A method proven safe by an integration test the manifest does not require is not risky merely because integration tests are not its assigned obligation; scoping CRAP to per-flag applicability would hide genuinely-tested complexity behind a manifest technicality. So CRAP intentionally answers "has anything exercised this method" rather than "has the assigned kind of test exercised this method".

### Where it is computed

`.github/scripts/coverage-report.cs` builds the CRAP data from the same `<method>` elements it already reads for line coverage — no second pass over the Cobertura files. Two places carry the result:

- The markdown report (`artifacts/coverage/encina-coverage-report.md`) adds a **Max CRAP** column to the per-file detail table under each package: the highest CRAP score among the file's methods.
- The JSON summary (`artifacts/coverage/encina-coverage-summary.json`) adds a `methods` array per package: the top 25 methods by CRAP, each with `file`, `className`, `method`, `signature`, `complexity`, `coverage` and `crap`. The cap keeps the summary file a usable size; it is a leaderboard of the riskiest methods in the package, not an exhaustive per-method export.

Build-generated sources under `obj/` (regex source generators, `JsonSerializerContext` partials, and similar) are excluded from CRAP entirely, the same way they are excluded from other coverage bookkeeping — nobody edits generated code, so its complexity is not a signal about hand-written risk.

### The gate: `crap-gate.cs`

CRAP as a report is informative; CRAP as a **gate** is what makes it actionable on a pull request. `.github/scripts/crap-gate.cs` is a standalone script, separate from `coverage-report.cs`, that answers one question: among the methods *this diff touches*, which ones are both complex and undertested?

It takes one or more Cobertura files (`--cobertura <path>`, or bare `*.xml` positional arguments — the script merges method data across all of them, exactly like the combined-coverage rule above) and a unified diff (`--diff <path>`, or stdin), which is expected to be the output of `git diff -U0 <base>...HEAD` with repository-root-relative paths. For each method whose Cobertura line range overlaps a line the diff added or changed, it recomputes CRAP and compares it to `--threshold` (default **10**). Encina has no ADR recording this choice as its own design decision; the value is adopted as-is from [unclebob/swarm-forge](https://github.com/unclebob/swarm-forge)'s engineering constitution, which sets CRAP ≤ 10 as the bar for changed code. If the threshold is ever revisited for Encina-specific reasons, that decision should get its own ADR rather than staying an inline attribution to an external project.

Two modes control what happens with a violation:

- `--report` always exits `0`. It prints every touched method above the threshold, tagged `[VIOLATION]` or `[EXEMPT]`, plus a one-line count of methods above the threshold that the diff does **not** touch (`Backlog: N method(s) with CRAP > threshold outside this diff (not gated).`) — pre-existing risk the gate does not hold this PR responsible for.
- `--enforce` exits `1` when at least one touched, non-exempt method is above the threshold.

#### The exemption comment

A method is exempt from the gate when the source line immediately above its declaration reads exactly:

```csharp
// crap-exempt: single-question switch — <reason>
```

This is the one exception swarm-forge's constitution allows: a single `switch` or pattern match that answers one question (a classifier, a mapper from one enum to another) is inherently branchy — high cyclomatic complexity by construction — without being a design smell the way an equivalent amount of nested conditional logic would be. `<reason>` is free text explaining why *this* switch qualifies. `crap-gate.cs` never applies the exemption silently: an exempt method still appears in the `--report` output, tagged `[EXEMPT]` with its reason, so the exemption is visible in the same place a violation would be, not hidden by disappearing from the report.

Compiler-generated members (async state machines, lambdas, property accessors reported under a synthesized name) cannot be reliably matched back to a source declaration and are therefore never eligible for the exemption — only a hand-written method with a findable declaration line can carry the comment.

### Wired into CI

`.github/scripts/crap-gate-selftest.ps1` is an automated self-test that runs `crap-gate.cs` against the fixtures under `.github/scripts/testdata/crap-gate/` and asserts diff parsing, the exemption comment, and the `--report`/`--enforce` exit codes (closes #1354). The `crap-gate` job in `ci.yml` runs this self-test first, then downloads the flag jobs' Cobertura artifacts and runs `dotnet run --file .github/scripts/crap-gate.cs -- --enforce --threshold 10` against the pull request's diff. The job is in `ci-result`'s `needs:` list, so it blocks a merge on a violation from day one — the rollout went straight to `--enforce`, with no intermediate `--report`-only period. See [`docs/engineering/crap-gate-design.md`](../engineering/crap-gate-design.md) for the CI-wiring detail (maintainer decision 2026-09-25).

### Citation status

CRAP fields are **not** part of the `covref` DocRef index described above. The [DocRef convention](#docref-convention) cites data from `docref-index.json`, which is built from the per-file **manifests** so that citations stay stable across partial runs; CRAP is a per-method figure with no manifest entry of its own; and unlike the fields in that index, a CRAP score is not something a narrative page would cite as a stable fact — it is meant to be read live off the markdown report or the gate output on the PR that touched the method, not repeated in prose. A future change could add a `crap:<package>/<path>:<method>` DocRef family if a documented use case for citing it emerges; until then, do not hand-type a CRAP number in a document — link to the dashboard's per-package detail or the gate's own output instead.

## Relationship to other measurements

- **Code coverage** (this document) measures *which lines are tested*.
- **Mutation testing** (see [`mutation-measurement-methodology.md`](mutation-measurement-methodology.md)) measures *whether the tests that cover those lines actually verify their behavior* — by injecting small defects and checking that some test fails. Coverage and mutation are complementary: 100% coverage with 0% mutation score means the tests touch the code without verifying it.
- **Performance measurement** (see [`performance-measurement-methodology.md`](performance-measurement-methodology.md)) measures *how fast* those lines run and *how much memory* they use.

The three systems share an architectural lineage — same scripts layout, same dashboard pattern, same history + recalculation model, same DocRef citation infrastructure — but are independent. A code change can improve one without affecting the others, and a methodology change in one does not propagate.

## Working with this document

Changes to the formulas in this document require:

1. A corresponding change in `.github/scripts/coverage-report.cs` (or the relevant script).
2. A `coverage-recalculate.cs` run to propagate the change across recent history, within the limits described under [Recalculation](#recalculation-how-methodology-changes-propagate-to-history).
3. An update to this document explaining what changed and why.

The document is living because the methodology is living. Honesty about what we measure — and what we cannot — is more important than hiding imperfection behind a clean percentage.

## Related

- [ADR-063 — An In-Repository Coverage Comment Replaces Codecov](../architecture/adr/063-in-repo-coverage-comment-replaces-codecov.md)
- [ADR-023 — Coverage Strategy (Codecov + SonarCloud)](../architecture/adr/023-coverage-strategy-codecov-sonarcloud.md), superseded
- [ADR-025 — Performance Measurement Infrastructure](../architecture/adr/025-performance-measurement-infrastructure.md) (architectural sibling)
- [`performance-measurement-methodology.md`](performance-measurement-methodology.md) (sibling methodology)
- [`mutation-measurement-methodology.md`](mutation-measurement-methodology.md) (sibling methodology — mutation testing)
- Scripts: `.github/scripts/coverage-report.cs`, `.github/scripts/coverage-history.cs`, `.github/scripts/coverage-recalculate.cs`, `.github/scripts/generate-coverage-manifest.cs`, `.github/scripts/crap-gate.cs`
- Dashboard: <https://dlrivada.github.io/Encina/coverage/>
- [`docs/engineering/crap-gate-design.md`](../engineering/crap-gate-design.md) — how `crap-gate.cs` wires into CI (design note; the `crap-gate` job in `ci.yml` implements it and gates `ci-result`)

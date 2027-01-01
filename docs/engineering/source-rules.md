---
title: "Source rules: syntax checks over src/"
layout: default
nav_exclude: true
---

# Source rules: syntax checks over `src/`

This page is for contributors who changed `src/` and hit a source-rule failure, who want to burn the baseline down, or who want to add a rule. It lists the rules, how the baseline works and what to do in each case.

The rules are an architecture test, not an analyzer: each one is a pure syntax check (Roslyn syntax trees, no compilation and no semantic model) over every `src/**/*.cs`. Nothing is shipped to users. The maintainer chose this shape on 2026-12-15 (decision D1, option B on #5166): a Roslyn-based architecture test with a baseline that only shrinks (enforced by a per-rule ceiling), not an analyzer project, and not part of `Encina.Analyzers` (#438).

## Where the code is

Everything is under `tests/Encina.UnitTests/Testing/Architecture/SourceRules/`.

| File | Contents |
| --- | --- |
| `SourceRuleEngine.cs` | `ISourceRule`, `SourceViolation`, `SourceRuleEngine`, `SourceRuleBaseline` |
| `CatchMustNotSwallowCancellationRule.cs` | Rule R1 |
| `SourceRulesArchitectureTests.cs` | The tests over `src/`, the list of active rules (`Rules`) and the per-rule ceilings (`Ceilings`) |
| `SourceRuleEngineTests.cs` | Unit tests of the engine and of each rule |
| `source-rules-baseline.json` | Known violations, to be burned down |

Run them (feedback appears only when the tests run, not in the IDE):

```powershell
dotnet test tests\Encina.UnitTests\Encina.UnitTests.csproj --filter "FullyQualifiedName~SourceRules"
```

## Rules

### R1: a `catch (Exception)` must not swallow cancellation

Text enforced:

- [ADR-052](../architecture/adr/052-distributed-lock-failure-contract.md): "`OperationCanceledException` still propagates, the same rule as `EitherHelpers.TryAsync`. Cancellation is not an error."
- `EitherHelpers.TryAsync` (`src/Encina/Results/EitherHelpers.cs`), which re-throws `OperationCanceledException`.
- `AGENTS.md` section 3, background loops: "an `OperationCanceledException` from the stopping token still ends the loop, cancellation is not an error and propagates, as in ADR-052".

`AGENTS.md` literally covers only the background-loop case. Outside loops the general rule rests on ADR-052 and `EitherHelpers.TryAsync`. [ADR-006](../architecture/adr/006-pure-rop-exception-handling.md) keeps the cancellation catch, but its example returns a `Left` for cancellation, so it does not support propagation and is not a source of this rule.

A `catch` clause is a violation when all of these hold:

1. It catches `Exception` (or `System.Exception`).
2. A `return` in its body, outside nested lambdas and local functions, returns an expression that names a failure value: `Left`, `EncinaError`, or an identifier ending in `Errors`. A failure name elsewhere in the body (a log call, a condition) does not count.
3. It has no cancellation exclusion. Any one of these counts as one:
   - a `when` filter naming `OperationCanceledException`, `TaskCanceledException` or `IsCancellationRequested`;
   - an earlier `catch` of one of those types in the same `try`;
   - an `if` on one of those that throws;
   - a `ThrowIfCancellationRequested` call in the body.

Violating:

```csharp
try
{
    return await store.GetAsync(id, cancellationToken);
}
catch (Exception ex)
{
    return Left<EncinaError, Item>(EncinaErrors.FromException(EncinaErrorCodes.BehaviorException, ErrorCategory.Internal, ex, "Lookup failed."));
}
```

Compliant (either form):

```csharp
catch (OperationCanceledException) { throw; }
catch (Exception ex)
{
    return Left<EncinaError, Item>(EncinaErrors.FromException(EncinaErrorCodes.BehaviorException, ErrorCategory.Internal, ex, "Lookup failed."));
}

// or
catch (Exception ex) when (ex is not OperationCanceledException)
{
    return Left<EncinaError, Item>(EncinaErrors.FromException(EncinaErrorCodes.BehaviorException, ErrorCategory.Internal, ex, "Lookup failed."));
}
```

Known limits, because there is no semantic model:

- a failure returned through a variable or through a helper whose name does not match is missed;
- a bare `catch { }` is not seen;
- an earlier cancellation catch or an `if` that throws is accepted whatever else it does;
- a catch whose exclusion takes a form not listed above is reported.

## The baseline

`source-rules-baseline.json` lists the violations that already existed when the rule landed:

```json
{ "R1": { "src/File.cs": ["Type.Method#fingerprint", "Type.Other#fingerprint"] } }
```

- One sorted line per file, in the form `SourceRuleBaseline.Serialize` writes. `Parse` rejects an entry listed twice.
- The key is `Type.Method#fingerprint`. The fingerprint is the first 4 bytes of the SHA-256 of the catch clause's tokens, so it does not depend on line numbers, whitespace, comments or line endings. When one method holds identical text twice, the second gets a `~2` suffix (then `~3`).
- Member names read `Type.Method`, `Type..ctor`, `Type.Prop.get`, `Type.Method.Local` (local function) and `Type.Method.<lambda>`.
- To count the debt, count the entries of the rule in the file. This page never states the number.
- Files under a `bin` or `obj` folder are skipped; the filter reads the path relative to the repository root, so the checkout's own location never matters.

The ceiling is a number per rule, in the `Ceilings` dictionary of `SourceRulesArchitectureTests`. It equals the number of baseline entries of that rule, and it is only ever lowered.

Five tests guard the baseline and the scan:

| Failure | Test | Meaning |
| --- | --- | --- |
| A violation that is not in the baseline (reported as `file:line [rule] key`) | `Src_HasNoViolationOutsideTheBaseline` | New code breaks a rule. Fix it. |
| A baseline entry with no violation (stale) | `Baseline_HasNoStaleEntry` | The violation was fixed or its catch changed. Remove the entry. |
| The file is not sorted, has more than one line per file, or differs from what `Serialize` writes | `Baseline_FileIsInCanonicalForm` | Hand-edited baseline. Keep it in canonical form, or regenerate it with the helper below. |
| The baseline count of a rule differs from its ceiling | `Baseline_CountEqualsTheCeiling` | An entry was added (fix the violation instead), or entries were removed and the ceiling was not lowered: set the ceiling in `Ceilings` to the new count in the same change. |
| A scanned file has syntax errors (reported as `file:line id`) | `Src_HasNoSyntaxError` | The parser cannot read the file, so its violations would be silently hidden. Fix the syntax error. |

The baseline only shrinks, and the ceiling enforces it mechanically: adding an entry makes `Baseline_CountEqualsTheCeiling` fail, and removing entries makes the author lower the ceiling in the same pull request. Review no longer carries this alone. Never add an entry to hide a violation, and never raise a ceiling.

## How to burn the baseline down

1. Pick a file from the baseline and fix its catch: add `catch (OperationCanceledException) { throw; }` before it, or `when (ex is not OperationCanceledException)` to it.
2. Regenerate the file with the helper:

   ```powershell
   $env:ENCINA_SOURCE_RULES_UPDATE_BASELINE = "1"
   dotnet test tests\Encina.UnitTests\Encina.UnitTests.csproj --filter "FullyQualifiedName~SourceRules"
   Remove-Item Env:\ENCINA_SOURCE_RULES_UPDATE_BASELINE
   ```

3. Review `git diff` on the JSON file: it must only remove lines or entries.
4. Lower the rule's number in `Ceilings` (`SourceRulesArchitectureTests`) to the new count of its entries in the file, in the same change.

A catch that you edited but that is still a violation gets a new fingerprint, so it shows up as one stale entry plus one new violation. Fix the catch; do not regenerate to absorb it.

## How to add a rule

1. Implement `ISourceRule` in a new file: an `Id` such as `R2` and `FindViolations` over the syntax root. Write the source text the rule enforces (AGENTS.md section, ADR) in the XML remarks.
2. Add the rule to the `Rules` array of `SourceRulesArchitectureTests`.
3. Add cases to `SourceRuleEngineTests`: a violating case, a compliant case for each exclusion form, and the known limits.
4. Regenerate the baseline with the environment variable above and review the diff.
5. Add the rule to `Ceilings` with its ceiling set to the measured count of its baseline entries.
6. Add a section to this page under "Rules".

One rule per pull request, within the size limits of `AGENTS.md` section 11. Planned as follow-up issues: R2 (ignored `Either` and `Task` results, [#5186](https://github.com/dlrivada/Encina/issues/5186)) and R3 (a fault mapped to `NotFound` or `AlreadyExists`, [#5187](https://github.com/dlrivada/Encina/issues/5187)).

## Related

- [AGENTS.md](https://github.com/dlrivada/Encina/blob/main/AGENTS.md) section 3 (code rules) and section 9 (testing obligations).
- [ADR-006](../architecture/adr/006-pure-rop-exception-handling.md) and [ADR-052](../architecture/adr/052-distributed-lock-failure-contract.md): ADR-052 is the reason behind R1; ADR-006 is context only (see R1).
- [CI gates against honesty gaps](ci-gates.md): the further gates chosen in SPIKE #3407; of those, only the package description rule (gate F, #3484) and the extension of check H2 (gate G, #3485) are implemented so far.

---
title: "Source rules: syntax checks over src/"
layout: default
nav_exclude: true
---

# Source rules: syntax checks over `src/`

This page is for contributors who changed `src/` and hit a source-rule failure, who want to burn the baseline down, or who want to add a rule. It lists the rules, how the baseline works and what to do in each case.

The rules are an architecture test, not an analyzer: each one is a pure syntax check (Roslyn syntax trees, no compilation and no semantic model) over every `src/**/*.cs`. Nothing is shipped to users. The maintainer chose this shape on 2026-12-15 (decision D1, option B on #5166): a Roslyn-based architecture test with a baseline that only shrinks, not an analyzer project, and not part of `Encina.Analyzers` (#438).

## Where the code is

Everything is under `tests/Encina.UnitTests/Testing/Architecture/SourceRules/`.

| File | Contents |
|---|---|
| `SourceRuleEngine.cs` | `ISourceRule`, `SourceViolation`, `SourceRuleEngine`, `SourceRuleBaseline` |
| `CatchMustNotSwallowCancellationRule.cs` | Rule R1 |
| `SourceRulesArchitectureTests.cs` | The tests over `src/` and the list of active rules (`Rules`) |
| `SourceRuleEngineTests.cs` | Unit tests of the engine and of each rule |
| `source-rules-baseline.json` | Known violations, to be burned down |

Run them (feedback appears only when the tests run, not in the IDE):

```powershell
dotnet test tests\Encina.UnitTests\Encina.UnitTests.csproj --filter "FullyQualifiedName~SourceRules"
```

## Rules

### R1: a `catch (Exception)` must not swallow cancellation

Text enforced:

- [ADR-006](../architecture/adr/006-pure-rop-exception-handling.md): pure ROP with fail-fast for every exception except `OperationCanceledException`, because cancellation is expected cooperative behavior, not a bug (the ADR is written in Spanish).
- [ADR-052](../architecture/adr/052-distributed-lock-failure-contract.md): "`OperationCanceledException` still propagates, the same rule as `EitherHelpers.TryAsync`. Cancellation is not an error."
- `EitherHelpers.TryAsync` (`src/Encina/Results/EitherHelpers.cs`), which re-throws `OperationCanceledException`.
- `AGENTS.md` section 3, background loops: "an `OperationCanceledException` from the stopping token still ends the loop, cancellation is not an error and propagates, as in ADR-052".

`AGENTS.md` literally covers only the `PeriodicTimer` loop case. Outside loops the general rule rests on ADR-006 and ADR-052.

A `catch` clause is a violation when all of these hold:

1. It catches `Exception` (or `System.Exception`).
2. Its body, outside nested lambdas and local functions, has a `return` and names a failure value: `Left`, `EncinaError`, or an identifier ending in `Errors`.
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

Known limits, because there is no semantic model: a failure returned through a variable or through a helper whose name does not match is missed, and a catch whose exclusion takes a form not listed above is reported.

## The baseline

`source-rules-baseline.json` lists the violations that already existed when the rule landed:

```json
{ "R1": { "src/File.cs": ["Type.Method#fingerprint", "Type.Other#fingerprint"] } }
```

- One sorted line per file. A test fails if the file is not in the form `SourceRuleBaseline.Serialize` writes.
- The key is `Type.Method#fingerprint`. The fingerprint is the first 4 bytes of the SHA-256 of the catch clause's tokens, so it does not depend on line numbers, whitespace or comments. When one method holds identical text twice, the second gets a `~2` suffix (then `~3`).
- Member names read `Type.Method`, `Type..ctor`, `Type.Prop.get`, `Type.Method.Local` (local function) and `Type.Method.<lambda>`.
- To count the debt, count the entries of the rule in the file. This page never states the number.

Two tests fail on a mismatch:

| Failure | Test | Meaning |
|---|---|---|
| A violation that is not in the baseline (reported as `file:line [rule] key`) | `Src_HasNoViolationOutsideTheBaseline` | New code breaks a rule. Fix it. |
| A baseline entry with no violation (stale) | `Baseline_HasNoStaleEntry` | The violation was fixed or its catch changed. Remove the entry. |

The baseline only shrinks. Never add an entry to hide a violation; a baseline diff that adds a line is rejected in review.

## How to burn the baseline down

1. Pick a file from the baseline and fix its catch: add `catch (OperationCanceledException) { throw; }` before it, or `when (ex is not OperationCanceledException)` to it.
2. Regenerate the file with the helper:

   ```powershell
   $env:ENCINA_SOURCE_RULES_UPDATE_BASELINE = "1"
   dotnet test tests\Encina.UnitTests\Encina.UnitTests.csproj --filter "FullyQualifiedName~SourceRules"
   Remove-Item Env:\ENCINA_SOURCE_RULES_UPDATE_BASELINE
   ```

3. Review `git diff` on the JSON file: it must only remove lines or entries.

A catch that you edited but that is still a violation gets a new fingerprint, so it shows up as one stale entry plus one new violation. Fix the catch; do not regenerate to absorb it.

## How to add a rule

1. Implement `ISourceRule` in a new file: an `Id` such as `R2` and `FindViolations` over the syntax root. Write the source text the rule enforces (AGENTS.md section, ADR) in the XML remarks.
2. Add the rule to the `Rules` array of `SourceRulesArchitectureTests`.
3. Add cases to `SourceRuleEngineTests`: a violating case, a compliant case for each exclusion form, and the known limits.
4. Regenerate the baseline with the environment variable above and review the diff.
5. Add a section to this page under "Rules".

One rule per pull request, within the size limits of `AGENTS.md` section 11. Planned as follow-up issues: R2 (ignored `Either` and `Task` results) and R3 (a fault mapped to `NotFound` or `AlreadyExists`).

## Related

- [AGENTS.md](https://github.com/dlrivada/Encina/blob/main/AGENTS.md) section 3 (code rules) and section 9 (testing obligations).
- [ADR-006](../architecture/adr/006-pure-rop-exception-handling.md) and [ADR-052](../architecture/adr/052-distributed-lock-failure-contract.md): the reasons behind R1.

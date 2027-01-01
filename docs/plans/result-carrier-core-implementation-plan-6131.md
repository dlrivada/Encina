# Implementation Plan: `Result<T>` — the ROP carrier core as a C# 15 union

> **Issue**: [#6131](https://github.com/dlrivada/Encina/issues/6131)
> **Type**: Feature
> **Complexity**: Medium (6 phases, provider-independent, 12 files)
> **Estimated Scope**: about 200 lines of production code and about 490 lines of tests, about 760 lines in total
> **Parent**: EPIC [#3667](https://github.com/dlrivada/Encina/issues/3667), piece R02a
> **Code does not start until Design Choice 1 (D1) is answered by the maintainer.** D2 decides whether `Unit` is in R02a; this plan assumes its recommended option A.

---

## Summary

Encina replaces LanguageExt `Either<EncinaError, T>` with its own C# 15 union ([ADR-064](../architecture/adr/064-rop-result-union.md), D1). R02a adds that type, `Result<T>`, in `src/Encina/Results/Result.cs`, namespace `Encina`, together with the error of its uninitialized state. Every later slice of the migration depends on the shape of this type, so a mistake here is copied everywhere.

R02a only adds: no existing signature changes, LanguageExt stays referenced, and no package is converted. The pull request goes into the integration branch `feat/rop-union-migration`, not into `main` ([branch rules](../engineering/rop-migration-branch-rules.md), section 1).

- **Included**: `Result<T>`, `EncinaErrors.Uninitialized`, its code in `EncinaErrorCodes`, the public API lines, the per-file coverage targets and unit, guard, contract and property tests.
- **Not included** (decided elsewhere): combinators, async forms and the JSON converter (R02b); `Unit` (only under the recommended option of D2, which is pending); factories such as `Result.Success` and an Encina `Option<T>` (decisions of [#4228](https://github.com/dlrivada/Encina/issues/4228)); any change to `EitherHelpers` (it converts with its own slice).
- **Standards**: the C# 15 union specification and language reference, and ADR-064.
- **Affected packages**: `Encina` only.
- **Provider category**: none. The type is provider-independent, so no store, cache, transport, lock or validation provider changes.

The plan rests on the design-architect document of 2027-01-01 (a local artifact, not versioned). Its section numbers are cited as "design 4.3" and so on.

---

## Design Choices

Choices 1 to 3 are Dilemmas; choices 4 to 8 are settled by existing rules and records. Only the maintainer answers a Dilemma.

<details>
<summary><strong>1. (D1) What pattern matching sees on a success whose value is <code>null</code></strong></summary>

A lock provider returns `Result<ILockHandle?>`, where contention is a success with `null` ([#4228](https://github.com/dlrivada/Encina/issues/4228), D8). A caller writes a switch with a `ILockHandle handle` arm, a `null` arm and an `EncinaError error` arm. `IsSuccess` is `true` in every option. The question is only what `HasValue` and `TryGetValue(out T)` answer, because the compiler uses them for the `null` arm and the type arm. [#4228](https://github.com/dlrivada/Encina/issues/4228) asks R02a to fix this behavior with a test but does not say which one.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) By state (the prototype)**: `HasValue` is always `true`; `TryGetValue(out T)` is `true` for every success | Two arms are enough in generic code over an unconstrained `T`, and every success, `null` included, reaches the type arm | The compiler demands a `null` arm (CS8655) that can never run, and treats the matched value as not null. Fail-open in a gate: with `Result<Consent?>`, a switch that allows on `Consent` and denies on `null` allows when there is no consent. It departs from the union specification |
| **B) By value**: `HasValue` is `false` and `TryGetValue(out T)` is `false` when a success holds `null` | Three arms for "found", "absent" and "failed": locks, lookups, consent checks. Follows the specification, and absence cannot enter an "allowed" arm | `TryGetValue(out T)` is no longer a success test (`IsSuccess` is); generic code needs a third arm; a switch without a `null` arm throws a switch-expression exception on a `null` success, which is loud |
| **C) By state plus a rule**: keep A and forbid typed success arms on a nullable `T`, in the recipe or with an analyzer | Keeps the prototype's behavior | An analyzer to write, or a rule nobody enforces; applications are not covered |

Winning scenario of each: **A** when generic code must handle every success in one arm; **B** when "found", "absent" and "failed" need separate arms; **C** when the prototype's behavior must stay and call sites use `Match` or an error arm first.

### Chosen Option: **B — by value** (recommended, pending the maintainer)

### Rationale

- It follows the language contract: `TryGetValue` returns `true` only for a non-null value of the case type.
- The `null` arm the compiler asks for does run, and absence cannot enter an "allowed" arm, which keeps gates fail-closed.
- It was not executed by the design run, so the first test of R02a is this switch.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. (D2) When the Encina <code>Unit</code> type lands</strong></summary>

The records put `Unit` inside R02a: the R02a row of the #3667 decomposition (line 303 of the v3 register) and line 11 of [the recipe](../engineering/rop-conversion-recipe.md). The same row also requires R02a to build with LanguageExt still referenced, because it only adds files. C# looks in the enclosing namespaces before the `using` directives, and every namespace in `src/` and `tests/` starts with `Encina`. A public `Encina.Unit` therefore changes the meaning of `Unit` at once in hundreds of files that still use LanguageExt, while the Prelude value `unit` and the existing `PublicAPI` lines stay `LanguageExt.Unit`. The two requirements cannot both hold as written.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) With the first conversion**, in its own small slice right before `S-Core-01` | R02a only adds files, and R02b and R03 keep the full CI; `Result<T>` does not need `Unit` to be tested | Recipe line 11 and the slice register change; the slice opens the half-converted period, so its tests run only when Core is complete |
| **B) In R02a, accepting the break** | `Result<Unit>` exists from day one | Core stops compiling at R02a, and R03 cannot run its test projects |
| **C) Prepare `main` first** with `using Unit = LanguageExt.Unit;` inside the namespace of each affected file | `Unit` is tested before any conversion | About 834 files, some 56 pull requests, all deleted later; these are compatibility aliases, which AGENTS.md section 3 rules out |
| **D) In R02a with every use rewritten** to `Encina.Unit`, in one pull request with the label `size-exception-approved` | `Result<Unit>` exists from the start and R02a keeps its recorded scope; no alias | A mechanical change across hundreds of files (405 `src/` and 429 `tests/` files by a text scan, and 241 `PublicAPI` lines), far over 15 files and 1500 lines; it changes existing signatures, so R02a no longer only adds files |

Winning scenario of each: **A** when R02a must stay add-only; **B** when having `Result<Unit>` from day one matters more than CI on the next slices; **C** when `Unit` must be fully tested before any conversion and throwaway edits are acceptable; **D** when the maintainer accepts one size-exception mechanical change so that `Result<Unit>` exists from the start.

### Chosen Option: **A — with the first conversion** (recommended, pending the maintainer)

### Rationale

- Option A is a small slice of its own right before `S-Core-01`. It keeps R02a add-only, building with LanguageExt referenced.
- Option B stops Core compiling at R02a; option C adds compatibility aliases; option D is a large change that mixes a mechanical sweep with the new type.
- If A is chosen, line 11 of the recipe must be corrected. It is a task of the recipe docs pull request (design 10.2); this plan does not edit the recipe. If B, C or D is chosen, this plan is revised before any code.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. (D3) The new name of <code>EitherHelpers</code></strong></summary>

[The recipe](../engineering/rop-conversion-recipe.md), section 2.4, leaves this rename to R02a. The same section already states that the helper does not move to a static `Result` class, because #4228 D6 rules out the `Result` factory class in v1, and says that this is derived from D6, not decided separately. Option B would therefore reopen that statement. The rename does not block R02a's code: the file converts in its own slice (`S-Core-05`), and 48 `src/` files call it today.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `ResultHelpers`** | A plain rename; no second public type called `Result` | A generic name |
| **B) A static class `Result`** | Callers find `Result.TryAsync(...)` by typing the carrier's name | A second public `Result`, which invites the factories that [#4228](https://github.com/dlrivada/Encina/issues/4228) (D6) left out; recipe section 2.4 says the helper does not move there |

Keeping the name is not an option: `Either` leaves Encina, and AGENTS.md section 3 keeps no legacy.

### Chosen Option: **A — `ResultHelpers`** (recommended, pending the maintainer)

### Rationale

- The conversion is then a plain rename, and the name `Result` stays with the carrier.
- It is applied when the file converts, not in R02a.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Namespace and folder: <code>Encina</code>, <code>src/Encina/Results/</code></strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Namespace `Encina`, folder `src/Encina/Results/`** | The recorded replacement of the recipe; the type is found with no extra `using`; the folder already holds `EncinaErrors` | A public type in `Encina` wins over an imported one of the same name (no clash today: no type is called `Result`) |
| **B) Namespace `Encina.Results`** | Smaller root namespace | Every file that returns a result needs one more `using`; contradicts the recipe |

### Chosen Option: **A — namespace `Encina`, folder `src/Encina/Results/`**

### Rationale

- The recipe fixes both for every later slice, and no bare `Result<` exists in `src/` or `tests/`.

**Class:** Settled

**Settled by:** `rop-conversion-recipe.md` section 2, symbol table row `Either<EncinaError, T>` (decision of #4228, register D4).

**Verified:** pending (no adversarial review yet)

</details>

<details>
<summary><strong>5. <code>default(Result&lt;T&gt;)</code> is a failure on every access path</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `default` is a failure with `EncinaErrors.Uninitialized`** (code `encina.result.uninitialized`, category `Internal`) | An unset result fails closed; HTTP maps it to 500; the error is preallocated, so no allocation | Callers see a failure where today an unset `Either` is Bottom, neither side |
| **B) `default` is a third state with no case** (the prototype) | Matches zeroed memory | A switch over both cases throws; a third state must be remembered by every member |

### Chosen Option: **A — `default` is a failure on every path**

### Rationale

- A result that was never set must never read as a success, on any path: properties, `TryGetValue`, patterns, `Value` through `IUnion`.

**Class:** Settled

**Settled by:** ADR-064 D1 (`default` is a defined, fail-closed state); `rop-conversion-recipe.md` section 3 (#4228, D20); ADR-062 (`Internal`); AGENTS.md section 3 (gates fail closed).

**Verified:** pending (no adversarial review yet)

</details>

<details>
<summary><strong>6. A null error is rejected</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `ArgumentNullException`** from the error constructor and the implicit operator | A null error never becomes a success or a silent uninitialized result | One guard on a path that should never receive null |
| **B) Accept null and read it as uninitialized** | No exception | Hides a caller bug behind a different error code |

### Chosen Option: **A — `ArgumentNullException`**

### Rationale

- `EncinaError` is a reference type after #4567, so a null can be passed and must be rejected at the boundary; a guard test proves it.

**Class:** Settled

**Settled by:** `rop-conversion-recipe.md` section 6.1 (conditions of #4227, register D28).

**Verified:** pending (no adversarial review yet)

</details>

<details>
<summary><strong>7. A two-state field instead of the three-state byte</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One `bool _isSuccess`** (false in zeroed memory) and the error read as `_error ?? EncinaErrors.Uninitialized` | `default` fails closed by construction; no member can forget a state; the size does not grow (a `bool` replaces a `byte`) | Uninitialized and an explicit uninitialized error are told apart only by the reference |
| **B) Three-state byte** (0 default, 1 success, 2 error), as the prototype | Mirrors the spike code | Every member must handle state 0 |

### Chosen Option: **A — a two-state field**

### Rationale

- The layout is an internal detail with no public effect, and it makes the two invariants (success only after the value constructor ran; anything else is a failure with a non-null error) true by construction.

**Class:** Settled

**Settled by:** ADR-064 D1b (`T` inline plus a nullable error reference, fail-closed `default`); design 3.3.

**Verified:** pending (no adversarial review yet)

</details>

<details>
<summary><strong>8. The text form prints neither the value nor the message</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) No `ToString` override and no `DebuggerDisplay`**: the text is the type name | Satisfies the rules with no code; no personal data in logs | A debugger or an assertion failure does not say which case it is |
| **B) Override that prints only the case and, for a failure, the error code**, never the value or the message | Logs and assertion failures say which case it is, without personal data | Code with no caller today; one more member to test |
| **C) Override that prints the value or the message** | Easier debugging | Can leak personal data; printing the message breaks AGENTS.md section 3 |

### Chosen Option: **A — no override**

### Rationale

- The Message rule of AGENTS.md section 3 reads: "`EncinaError.Message` NEVER reaches logs, activity tags, health-check results or plaintext storage; record only the error code or the exception type." It excludes printing the message (option C). It does not cover the value, which may carry personal data of its own.
- Option B complies with that rule. It is left out because no current caller needs it (AGENTS.md section 3: every line serves a current purpose), and adding an override later breaks nothing.

**Class:** Settled

**Settled by:** AGENTS.md section 3 (the `EncinaError.Message` rule rules out option C; "every line serves a current purpose" rules out option B, which has no current caller); design 3.2, invariant 6, and 4.2.

**Verified:** pending (no adversarial review yet)

</details>

---

## Implementation Phases

### Phase 1: Preflight and probe tests

> **Goal**: Prove the compiler behavior the design could not execute, before the rest is written.

<details>
<summary><strong>Tasks</strong></summary>

1. **Gate** (do not start code until all hold):
   - D1 is answered by the maintainer and recorded in `## Maintainer Decisions`.
   - D2 is answered too. This plan assumes option A; with another answer the plan is revised first.
   - `main` is synced into `feat/rop-union-migration` (done by the lane). Today the branch is 492 commits behind `main` and `EncinaError` on it is still a `readonly record struct`, so `EncinaError?` would be `Nullable<EncinaError>` and the null guard would never fire.
2. **Modify** `src/Encina/Errors/EncinaErrorCodes.cs` (`public const string ResultUninitialized = "encina.result.uninitialized";`) and `src/Encina/Results/EncinaErrors.cs` (`public static EncinaError Uninitialized { get; }`, preallocated, that code, category `Internal`, no exception and no details), because the type of the next step uses them.
3. **Create** `src/Encina/Results/Result.cs` with the target shape of Phase 2, then **create** `tests/Encina.UnitTests/Results/ResultTests.cs` with the probe tests, before any other test (design 9.3 could not run them):
   - the three-arm switch (`T value`, `null`, `EncinaError`) over a `null` success, for a reference `T` and for `int?`, with the behavior D1 chose;
   - `T = object` with a `string` or an `Exception` source: `return text;`, `ValueTask.FromResult<Result<object?>>(text)` and `new Result<object>((object)text)` must be successes; observe what a plain `new Result<object>("text")` builds, because both constructors apply and C# may pick `EncinaError`;
   - `return null;` for a nullable `T`: record whether it compiles; if it is a compile error, write `(T?)null` and document it;
   - every row of the `default` table below.
4. If a probe contradicts the design, stop and report before writing more code.

**Behavior of `default(Result<T>)`** (design 4.3), one theory per row for `int`, `string`, `string?`, `int?`, `object` and an interface:

| Access path | Expected |
|---|---|
| `default`, `new Result<T>()`, array element, unset field, `FirstOrDefault()` on an empty sequence, `default(ValueTask<Result<T>>)`, an unconfigured NSubstitute call | the same zeroed struct, so every row below applies |
| `IsSuccess` / `IsFailure` | `false` / `true` |
| `TryGetValue(out T)` | `false`, out value `default(T)` |
| `TryGetValue(out EncinaError)` | `true`, `EncinaErrors.Uninitialized` |
| `HasValue` | `true`: the case is an error, not "nothing" |
| `Value`, `((IUnion)r).Value` | `EncinaErrors.Uninitialized`, never `null` |
| `r is EncinaError e` / `r is not EncinaError` | `true` / `false` |
| `r is T v` | `false`, also for `object` and interfaces |
| `r is null` | `false` |
| switch with `T` and `EncinaError` arms, or with a discard arm | the error arm, or the discard arm |
| `r is { }`, `r is var x` | `true`, also for a failure: they test the struct itself and never mean "success" |
| `Nullable<Result<T>>` set to `null` | "no result at all"; `GetValueOrDefault()` is the failure above |
| HTTP or gRPC mapping of the error | category `Internal` |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina (.NET 11, C# 15), EPIC #3667, issue #6131, plan docs/plans/result-carrier-core-implementation-plan-6131.md. Base branch feat/rop-union-migration, after main has been synced into it. Do not start before Design Choice 1 is answered in "## Maintainer Decisions".
TASK: Add EncinaErrorCodes.ResultUninitialized and EncinaErrors.Uninitialized; create src/Encina/Results/Result.cs with the target shape of Phase 2; then write the probe tests in tests/Encina.UnitTests/Results/ResultTests.cs before any other test (three-arm switch over a null success for a reference T and int?; T = object with string or Exception sources; return null;; every default(Result<T>) row of Phase 1).
KEY RULES: Follow the D1 answer exactly. If a probe contradicts the plan, stop and report. Never change a design choice yourself. No LanguageExt in the new files.
REFERENCE FILES: src/Encina/Errors/EncinaError.cs, src/Encina/Results/EncinaErrors.cs, docs/engineering/rop-conversion-recipe.md, docs/architecture/adr/064-rop-result-union.md, artifacts/spikes/3662/Types.cs.
```

</details>

### Phase 2: The carrier type

> **Goal**: `Result<T>` with the complete public surface.

<details>
<summary><strong>Tasks</strong></summary>

1. **Finish** `src/Encina/Results/Result.cs` (namespace `Encina`, `[Union] public readonly struct Result<T> : IUnion`), with XML documentation and an example. Target shape. `HasValue` and `TryGetValue(out T)`, including its `[NotNullWhen(true)] out T?` signature, depend on D1 and show the recommended option B; if A or C is chosen, this plan is revised before any code:

```csharp
[Union]
public readonly struct Result<T> : IUnion
{
    private readonly T _value;
    private readonly EncinaError? _error;
    private readonly bool _isSuccess;          // false in zeroed memory: default fails closed

    public Result(T value) { _value = value; _error = null; _isSuccess = true; }

    public Result(EncinaError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        _value = default!; _error = error; _isSuccess = false;
    }

    public bool IsSuccess => _isSuccess;
    public bool IsFailure => !_isSuccess;

    public object? Value => _isSuccess ? _value : ErrorOrUninitialized;
    public bool HasValue => !_isSuccess || _value is not null;                          // depends on D1

    public bool TryGetValue([NotNullWhen(true)] out T? value)                           // depends on D1
    { value = _value; return _isSuccess && _value is not null; }                        // depends on D1

    public bool TryGetValue([NotNullWhen(true)] out EncinaError? error)
    { error = _isSuccess ? null : ErrorOrUninitialized; return !_isSuccess; }

    public static implicit operator Result<T>(T value) => new(value);
    public static implicit operator Result<T>(EncinaError error) => new(error);

    private EncinaError ErrorOrUninitialized => _error ?? EncinaErrors.Uninitialized;
}
```

2. **Documentation comments** must say: `r is { }` and `r is var x` never mean "success"; `return default;` is the uninitialized failure, not "success with null"; `Value` and a cast to `IUnion` box a value type; with `T = object`, the static type of the source decides the case.
3. **Do not add**: factories, a non-generic `Result`, `Option<T>`, `Error`/`GetOrThrow`/`ValueOrDefault`, `IEquatable<Result<T>>` or operators, a `ToString` override, combinators, `Unit`.
4. **Implicit operators** stay (recipe, decision D5 of #4228; they pin the value constructor for `T = object`). If the tests show identical binding without them, report it: AGENTS.md section 3 asks to drop them and amend the decision.

**Edge cases to pin in tests** (design 4.4):

| Case | Expected |
|---|---|
| `T` is an interface, `return value;` | success |
| `T = object`, source typed `EncinaError` | failure |
| `T = object`, source typed `object` holding an `EncinaError` | success holding an error (the static type decides) |
| `T = object`, error state, `r is object o` | `false` |
| `T = EncinaError` | `return e;` does not compile (CS0457); no runtime check |
| `T = int?` | the case type is `int` |
| Exhaustiveness | two arms when `T` cannot be null; CS8655 asks for a `null` arm when it can |
| Allocation | none on success or with a preallocated error; `Value` and a cast to `IUnion` box |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Issue #6131, plan docs/plans/result-carrier-core-implementation-plan-6131.md. The probe tests of Phase 1 exist and pass or have been reported.
TASK: Complete src/Encina/Results/Result.cs with the public surface of Phase 2, XML documentation and an example.
KEY RULES: HasValue and TryGetValue(out T), with its [NotNullWhen(true)] out T? signature, depend on D1; follow the recorded answer, and if it is A or C stop: the plan is revised before any code. Nullable enabled, zero warnings; fix or suppress (with justification) any analyzer finding. Each member keeps a complexity of 3 or less (CRAP gate). No value or message in any text form. No member the plan excludes.
REFERENCE FILES: src/Encina/Errors/EncinaError.cs, docs/engineering/rop-conversion-recipe.md (sections 2 to 6), docs/architecture/adr/062-error-category-contract.md.
```

</details>

### Phase 3: Public API and coverage manifest

> **Goal**: The tracked surface and the per-file targets.

<details>
<summary><strong>Tasks</strong></summary>

1. **Modify** `src/Encina/PublicAPI.Unshipped.txt`. The analyzer (RS0016, RS0017) gives the final text; predicted lines: `Encina.Result<T>` with its constructors, implicit operators, `IsSuccess`, `IsFailure`, `HasValue`, the two `TryGetValue`, `Value`, `EncinaErrors.Uninitialized` and `EncinaErrorCodes.ResultUninitialized`.
2. **Modify** `.github/coverage-manifest/Encina.json` for the new file.

Proposed targets for `Encina/Results/Result.cs`: unit 100, guard 25, contract 80, property 80. The worker sets the final value from the measurement and never lowers it afterwards.

| Flag | Justification |
|---|---|
| unit | Small type with no I/O; every member runs on success, failure, default and null success |
| guard | Only the error constructor and its operator take a reference that can be rejected; the rest is unit-tested |
| contract | The `IUnion` contract and the agreement between `Value`, `HasValue` and `TryGetValue` run over several `T` |
| property | For any value or error, exactly one case holds, and construction followed by `TryGetValue` returns the input |

Current targets `cov:Encina/Results/EncinaErrors.cs`: unit 90, guard 80

Current targets `cov:Encina/Errors/EncinaErrorCodes.cs`: unit 0, guard 0, contract 0

These two keep their targets: one static property is added to `EncinaErrors`, and `EncinaErrorCodes` holds constants only.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: Issue #6131, plan docs/plans/result-carrier-core-implementation-plan-6131.md. src/Encina/Results/Result.cs is complete; EncinaErrors.Uninitialized and its code exist since Phase 1.
TASK: Update PublicAPI.Unshipped.txt and the coverage manifest .github/coverage-manifest/Encina.json with the per-file targets and one-sentence justifications of Phase 3.
KEY RULES: The analyzer gives the final API text. Never lower an existing target.
REFERENCE FILES: src/Encina/Results/EncinaErrors.cs, src/Encina/Errors/EncinaErrorCodes.cs, tests/Encina.UnitTests/Core/EncinaErrorCodesTests.cs, .github/coverage-manifest/Encina.json.
```

</details>

### Phase 4: Testing

> **Goal**: Every applicable flag reaches its target.

<details>
<summary><strong>Tasks</strong></summary>

1. **Complete** `tests/Encina.UnitTests/Results/ResultTests.cs`: every member on success, failure, default and null success; the compile tests for an interface `T` and for `T = object` (recipe section 3).
2. **Modify** `tests/Encina.UnitTests/Core/EncinaErrorCodesTests.cs` for the new code.
3. **Create** `tests/Encina.GuardTests/Results/ResultGuardTests.cs`: a null error through the constructor and through the operator.
4. **Create** `tests/Encina.ContractTests/Results/ResultContractTests.cs`: the `IUnion` contract and the agreement of `Value`, `HasValue` and `TryGetValue` over several `T`, on real instances.
5. **Create** `tests/Encina.PropertyTests/Results/ResultPropertyTests.cs`: for any value or error exactly one case holds, and construction then `TryGetValue` returns the input.
6. Tests assert the error code, not equality of results: `default` and `new Result<T>(EncinaErrors.Uninitialized)` are not equal by fields.
7. Integration, load and benchmark: none in R02a. The type touches no database or hot path of its own, and R03 ([#6005](https://github.com/dlrivada/Encina/issues/6005)) owns the benchmark and the justification files. R03 extends these test files and does not create them.

No regression test rule applies: this is not a bug fix.

Acceptance, by command, on the synced branch:

- `dotnet build Encina.slnx -c Release -maxcpucount:4` with 0 warnings and LanguageExt still referenced.
- The three-arm switch over a null success, for a reference `T` and for `int?`, behaves as decided in D1 and is pinned by a test in `ResultTests.cs`.
- `tests\Encina.UnitTests`, `GuardTests`, `ContractTests` and `PropertyTests` each pass with `-maxcpucount:4`.
- The "Per-file targets" table of `coverage-report.cs` meets the targets of Phase 3, and `--check-justifications` passes.
- The diff changes no existing signature in `src/`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: Issue #6131, plan docs/plans/result-carrier-core-implementation-plan-6131.md. Type, error and code are in place.
TASK: Finish the unit tests and add the guard, contract and property tests of Phase 4; run the acceptance commands and report the per-flag table.
KEY RULES: AAA, deterministic, Shouldly through Encina.Testing.Shouldly, FsCheck through Encina.Testing.FsCheck. Execute real code. Every dotnet test or build command carries -maxcpucount:N with N from 1 to 4. Outputs go under artifacts/.
REFERENCE FILES: tests/Encina.UnitTests/Core/EncinaErrorCodesTests.cs, .github/coverage-manifest/Encina.json, docs/testing/coverage-measurement-methodology.md.
```

</details>

### Phase 5: Cross-cutting integration and observability

> **Goal**: Record that none of the 12 functions applies, and check the text form.

<details>
<summary><strong>Tasks</strong></summary>

1. No `ActivitySource`, no `Meter`, no `[LoggerMessage]` and no EventId: the type logs and traces nothing.
2. No health check, no options class and no DI registration: there is nothing to register.
3. Confirm by a test that `ToString()` of a success and of a failure contains neither the value nor the error message.
4. The 12-function matrix below is copied into the pull request.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
CONTEXT: Issue #6131, plan docs/plans/result-carrier-core-implementation-plan-6131.md. The cross-cutting matrix marks all 12 functions not applicable.
TASK: Add the text-form test and verify that no logging, tracing, DI or health code was introduced.
KEY RULES: Do not add observability code to a value type. The text form never contains the value or EncinaError.Message.
REFERENCE FILES: src/Encina/Results/Result.cs, src/Encina/Errors/EncinaError.cs, AGENTS.md (sections 3 and 6).
```

</details>

### Phase 6: Documentation and finalization

> **Goal**: XML docs, changelog, knowledge record and a clean build.

<details>
<summary><strong>Tasks</strong></summary>

1. XML documentation on every public member of `Result<T>`, with an example.
2. **Create** `changelog.d/6131-result-carrier-core.added.md`.
3. **Create** `docs/knowledge/issues/6131.md`.
4. Not changed in this pull request, with the reason: the guide page and the ROADMAP row are [#5028](https://github.com/dlrivada/Encina/issues/5028); the documentation review is [#6006](https://github.com/dlrivada/Encina/issues/6006); the package README and `docs/features/` describe no conversion yet; `docs/INVENTORY.md` lists no files of `Results/`; no new ADR, because ADR-064 sends its open points to the recipe and the sub-issues; no release notes.
5. Recipe corrections go to `main` in a separate docs pull request, not here: line 11 and section 2.1 (where `Unit` goes, after D2), section 3 (`{ }`, `return default;`, `T = object`) and section 2.4 (after D3). Avoid a clash with [PR #6044](https://github.com/dlrivada/Encina/pull/6044).
6. Final build and tests with the Phase 4 commands.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 6</strong></summary>

```text
CONTEXT: Issue #6131, plan docs/plans/result-carrier-core-implementation-plan-6131.md. Code and tests are complete.
TASK: Check XML docs, write the changelog fragment and the knowledge record, run the acceptance commands and list the recipe corrections for the separate docs pull request.
KEY RULES: English only; never edit CHANGELOG.md's Unreleased section; do not edit the recipe in this pull request; no AI attribution.
REFERENCE FILES: changelog.d/README.md, docs/knowledge/issues/1174.md (format), docs/engineering/rop-conversion-recipe.md.
```

</details>

---

## Research

### Standards and Specifications

| Standard | Relevance |
|---|---|
| [C# 15 union reference](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/union) | Custom unions need a public `Value` of type `object?`; `null` and type patterns call `HasValue` and `TryGetValue` |
| [C# 15 union specification](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/proposals/csharp-15.0/unions) | `TryGetValue` is true only for a non-null value of the case type (a design document, so it may differ from the shipped compiler) |
| [C# name lookup rules](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/language-specification/basic-concepts) | Enclosing namespaces are searched before `using` directives (D2) |
| [ADR-064](../architecture/adr/064-rop-result-union.md) | Carrier, layout and `default` state |
| [ADR-062](../architecture/adr/062-error-category-contract.md) | Category `Internal` of the uninitialized error |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|---|---|---|
| `EncinaError` (sealed record on `main`) | `src/Encina/Errors/EncinaError.cs` | The error case. It has implicit conversions from `string` and `Exception`, which drive the `T = object` risk |
| `EncinaErrors` | `src/Encina/Results/EncinaErrors.cs` | Holds the preallocated `Unknown` today; gets `Uninitialized` |
| `EncinaErrorCodes` | `src/Encina/Errors/EncinaErrorCodes.cs` | Gets the new code; a test checks the prefix of all |
| Conversion recipe | `docs/engineering/rop-conversion-recipe.md` | The contract every later slice relies on |
| Branch rules | `docs/engineering/rop-migration-branch-rules.md` | Base branch, sync and no shim in either direction |
| Spike prototype | `artifacts/spikes/3662/Types.cs` | `RefResult<T>`, the layout of ADR-064 D1b |

### Event ID Allocation

| Package | Range | Notes |
|---|---|---|
| `Encina` | none | R02a logs nothing and registers no EventId |

### File Count Estimate

| Category | Files | Lines |
|---|---|---|
| Production code (`Result.cs`, errors, codes) | 3 | about 180 |
| Public API and coverage manifest | 2 | about 30 |
| Tests | 5 | about 500 |
| Changelog fragment and knowledge record | 2 | about 55 |
| **Total** | **12** | **about 760** |

New types: `Result`

New files: `src/Encina/Results/Result.cs`, `tests/Encina.UnitTests/Results/ResultTests.cs`, `tests/Encina.GuardTests/Results/ResultGuardTests.cs`, `tests/Encina.ContractTests/Results/ResultContractTests.cs`, `tests/Encina.PropertyTests/Results/ResultPropertyTests.cs`, `changelog.d/6131-result-carrier-core.added.md`, `docs/knowledge/issues/6131.md`

### Pull Request Split

| PR | Files | Lines |
|---|---|---|
| R02a into `feat/rop-union-migration` | `src/Encina/Results/Result.cs`, `src/Encina/Results/EncinaErrors.cs`, `src/Encina/Errors/EncinaErrorCodes.cs`, `src/Encina/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.json`, `tests/Encina.UnitTests/Results/ResultTests.cs`, `tests/Encina.UnitTests/Core/EncinaErrorCodesTests.cs`, `tests/Encina.GuardTests/Results/ResultGuardTests.cs`, `tests/Encina.ContractTests/Results/ResultContractTests.cs`, `tests/Encina.PropertyTests/Results/ResultPropertyTests.cs`, `changelog.d/6131-result-carrier-core.added.md`, `docs/knowledge/issues/6131.md` | 760 |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT:
Encina is a .NET 11 / C# 15 library, pre-1.0, Railway Oriented Programming. It replaces LanguageExt Either<EncinaError, T> with its own union Result<T> (ADR-064). Issue #6131 is piece R02a of EPIC #3667. Base branch: feat/rop-union-migration, after main has been synced into it. Do not start before Design Choices 1 and 2 are answered in "## Maintainer Decisions" of docs/plans/result-carrier-core-implementation-plan-6131.md.
HasValue and TryGetValue(out T), with its [NotNullWhen(true)] out T? signature, depend on D1 (shown: recommended B). If D1 is answered A or C, or D2 is not A, the plan is revised before any code.

IMPLEMENTATION OVERVIEW:
Phase 1: EncinaErrors.Uninitialized and code encina.result.uninitialized; the type; then the probe tests (null success with a reference T and int?; T = object with string/Exception sources; return null;; every default row).
Phase 2: complete src/Encina/Results/Result.cs.
Phase 3: PublicAPI lines and coverage manifest.
Phase 4: unit, guard, contract and property tests; acceptance commands.
Phase 5: no cross-cutting or observability code; text-form test.
Phase 6: XML docs, changelog fragment, knowledge record.

KEY PATTERNS:
- [Union] readonly struct with IUnion; bool _isSuccess (false = fail closed); error read as _error ?? EncinaErrors.Uninitialized.
- A null error throws ArgumentNullException. No ToString override. No factories, Option, Unit or combinators.
- No LanguageExt in new files and no conversion between Either and Result<T>.
- 12 files, about 760 lines, one pull request; every dotnet build/test command carries -maxcpucount:1..4.

REFERENCE FILES:
src/Encina/Errors/EncinaError.cs, src/Encina/Results/EncinaErrors.cs, src/Encina/Errors/EncinaErrorCodes.cs, docs/engineering/rop-conversion-recipe.md, docs/engineering/rop-migration-branch-rules.md, docs/architecture/adr/064-rop-result-union.md, artifacts/spikes/3662/Types.cs
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | The type reads no data; cached results are a serialization question of R02b and the caching slices |
| 2 | OpenTelemetry | ❌ N/A | No operation to trace; callers tag the error code |
| 3 | Structured Logging | ❌ N/A | The type logs nothing and needs no EventId |
| 4 | Health Checks | ❌ N/A | No dependency |
| 5 | Validation | ❌ N/A | It carries validation errors and validates no request; the null-error check is a guard clause |
| 6 | Resilience | ❌ N/A | No external call |
| 7 | Distributed Locks | ❌ N/A | Immutable value with no shared state; the lock contract that uses it is [#4601](https://github.com/dlrivada/Encina/issues/4601) |
| 8 | Transactions | ❌ N/A | No write; the commit or rollback behavior reads the result in its own slice |
| 9 | Idempotency | ❌ N/A | It receives no message |
| 10 | Multi-Tenancy | ❌ N/A | It stores no tenant data |
| 11 | Module Isolation | ❌ N/A | No module scope |
| 12 | Audit Trail | ❌ N/A | No auditable action; the text form prints no value and no message, which protects audit and log output |

---

## Prerequisites & Dependencies

| Item | State | Effect |
|---|---|---|
| Recipe, [#4228](https://github.com/dlrivada/Encina/issues/4228) | closed | Contract of the type |
| `EncinaError` sealed record, [#4567](https://github.com/dlrivada/Encina/issues/4567) | merged on `main`, not on the branch | Arrives with the sync |
| Sync `main` into `feat/rop-union-migration` | **missing** (done by the lane) | Blocks the code. The textual merge has no conflict and no carrier hunk to convert. A pull request from `sync/<date>` into the branch is only for CI; the branch advances by a fast-forward, normal push once build and tests are green ([branch rules](../engineering/rop-migration-branch-rules.md), section 2) |
| Design Choices 1 and 2 (D1, D2) | **open** | Block the code |
| Mutation shard 7 | it already holds `**/Results/*.cs` and is annotated with 38 mutants (`.github/workflows/mutation-tests.yml`, line 142) | Risk: `Result.cs` grows it past its size. The orchestrator gives the file its own shard when the migration reaches `main` |
| [#6004](https://github.com/dlrivada/Encina/issues/6004) (I03), #4604 and #4605 | open | Do not block R02a; they block `S-Core-01` and R03 |

Blocked by: the sync, D1 and D2. Blocks: R02b (combinators), which opens with this issue as its blocker.

---

## Next Steps

1. The maintainer answers D1 and D2 (and D3, which does not block the code).
2. The lane syncs `main` into `feat/rop-union-migration`: a `sync/<date>` branch, a pull request for CI, then a fast-forward of the branch.
3. The recipe docs pull request corrects line 11 and sections 2.1, 2.4 and 3.
4. The worker implements this plan in one pull request into `feat/rop-union-migration`, starting with the probe tests.
5. R03 ([#6005](https://github.com/dlrivada/Encina/issues/6005)) extends the test files created here.

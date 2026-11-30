---
nav_exclude: true
---

# C# 15 unions for the ROP core spike (#3662)

This page is for the maintainer and for contributors who have to decide what type carries every Encina result: it records what was measured about C# 15 unions against `Either<EncinaError, T>` from LanguageExt, what each option would look like at real call sites, and what migrating would cost. It is an explanation of a decision under evaluation; the decision itself (D1) belongs to the maintainer.

**Status:** measured spike, 2026-11-11. **Issue:** [#3662](https://github.com/dlrivada/Encina/issues/3662). **Related:** [ADR-001](../architecture/adr/001-railway-oriented-programming.md), [ADR-004](../architecture/adr/004-reject-mediator-result.md), [ADR-051](../architecture/adr/051-languageext-version-for-1-0.md), [LanguageExt v5 spike (#1899)](languageext-v5-spike-1899.md).

## 1. Context

[ADR-001](../architecture/adr/001-railway-oriented-programming.md) makes `Either<EncinaError, T>` the return type of every Encina operation. C# 15 (shipping with .NET 11) adds unions, so the question is whether Encina should own its result type instead of depending on LanguageExt for it. [ADR-004](../architecture/adr/004-reject-mediator-result.md) (Rejected) declined an `EncinaResult<T>` wrapper over `Either`, an abstraction on top of LanguageExt; options (b), (c) and (d) are different, because they replace the carrier instead of wrapping it. Choosing one of them would still need a new ADR that supersedes or amends ADR-004. No ADR records the carrier choice yet; it is Dilemma D1.

| Option | What it is |
| --- | --- |
| (a) Keep `Either` | `Either<EncinaError, T>` from LanguageExt 4.4.9, as today |
| (b) Standard union | `public union StdResult<T>(EncinaError, T);`, compiler-generated; the case value is boxed |
| (c) Custom non-boxing union | `[Union] readonly struct Result<T> : IUnion` with typed fields, `HasValue` and two `TryGetValue` overloads; Encina writes the combinators |
| (d) Closed hierarchy | `abstract record HResult<T>` with sealed `Ok` and `Fail` cases and a private constructor |
| (c') Custom union with a reference error | Option (c) holding `T` inline and the error by reference. Designed in #3662, measured in #3672 in [section 11](#11-error-by-reference-3672) as options B1, B2 and C |

## 2. Method and caveat

A prototype under [`artifacts/spikes/3662/`](../../artifacts/spikes/3662/) (`Types.cs`, `SendPathBenchmarks.cs`, `Probe.cs`) mirrors the 40-byte `EncinaError` layout and implements (b), (c) and (d). A non-inlined handler returns a success or an error; the caller pattern-matches (Either uses `Match`). Scenarios: success with `int`, success with a reference type (a sealed record), failure, Bind-Map-Bind success and short-circuit failure, and an `async ValueTask` wrapper over a synchronously completed handler.

Toolchain: .NET SDK 11.0.100, `net11.0`, `LangVersion` 15, LanguageExt.Core 4.4.9, BenchmarkDotNet 0.15.8.

**Caveat.** BenchmarkDotNet 0.15.8 throws `NotImplementedException: GetRuntimeVersion not implemented for NotRecognized` on `net11.0`, so the run uses `InProcessEmitToolchain` with `Job.ShortRun` (3 warmups, 3 iterations, 1 launch). Times are indicative, with wide error intervals on some rows; allocated bytes are exact. These are measured spike figures, not coverage figures.

Reproduce from `artifacts/spikes/3662`:

```powershell
dotnet run -c Release -- --filter "*SendPathBenchmarks*"
dotnet run -c Release -- --probe
```

## 3. Benchmark results

Mean time in ns and allocated bytes per operation. Full output: [`RopUnions.Spike.SendPathBenchmarks-report-github.md`](../../artifacts/performance/spike-3662/results/RopUnions.Spike.SendPathBenchmarks-report-github.md).

| Scenario | (a) Either | (b) std union | (c) custom union | (d) hierarchy |
| --- | --- | --- | --- | --- |
| Success, int | 6.48 ns / 0 B | 3.86 ns / 24 B | 7.19 ns / 0 B | 2.95 ns / 24 B |
| Success, reference T | 7.26 ns / 0 B | 0.73 ns / 0 B | 6.10 ns / 0 B | 4.57 ns / 24 B |
| Failure | 9.49 ns / 0 B | 7.11 ns / 56 B | 6.63 ns / 0 B | 6.06 ns / 56 B |
| Bind-Map-Bind, success | 32.05 ns / 24 B | 12.77 ns / 96 B | 29.55 ns / 0 B | 12.47 ns / 96 B |
| Bind-Map-Bind, failure at step 1 | 45.89 ns / 24 B | 44.79 ns / 224 B | 48.55 ns / 0 B | 21.57 ns / 112 B |
| async ValueTask, success | 62.20 ns / 0 B | 13.15 ns / 24 B | 61.11 ns / 0 B | 12.67 ns / 24 B |
| async ValueTask, failure | 66.03 ns / 0 B | 19.41 ns / 56 B | 64.18 ns / 0 B | 16.69 ns / 56 B |

Reading (an interpretation; the short-run error intervals are wide): speed seems to follow struct size, allocation follows boxing. Either and the custom union are 48 to 56 byte structs copied through every return, Bind step and async state machine, which is why their async rows cost about 61 to 66 ns against 13 to 19 ns for the 8-byte options. The standard union and the hierarchy are 8-byte references, faster per call, but they allocate on every value-type success and every error. Gen0 collections stayed between 0.0013 and 0.0119 per 1000 operations. Either's 24 B in the chain rows comes from LanguageExt's Bind/Map path (closure or delegate), not from the struct.

## 4. Probe facts

| Fact | Result |
| --- | --- |
| `EncinaError` size | 40 B (a string and two `Option<Exception>`) |
| `Either<EncinaError, int>` / `<string>` | 48 B / 56 B |
| `StdResult<T>` | 8 B (one object reference) |
| Custom `Result<int>` / `<string>` | 48 B / 56 B |
| `HResult<T>` | 8 B (reference) |
| Allocation of one `StdResult<int>` | success 24 B (boxed int), failure 56 B (boxed `EncinaError`) |
| `StdResult<string>` success | 0 B |
| Custom union and Either | 0 B on both paths |
| `HResult<T>` | 24 B |
| `switch` with type patterns on the custom union | 0 B: the compiler calls `TryGetValue`, never the boxing `Value` property |
| Same `switch` on a failed `StdResult<int>` | 56 B |

Defaults and nullability:

- `default(StdResult<T>)` and `default(Result<T>)` have no case; a `switch` over them throws `SwitchExpressionException`. The compiler warns CS8655 on switches over the generic `StdResult<T>` with an unconstrained `T`, so code needs a `null` or `_` arm. The custom union can define `default` as an explicit state, for example an "uninitialized" `EncinaError`, which fails closed. Either's `default` is the Bottom state and `Match` throws `BottomException`, a comparable trap.
- With an unconstrained `T`, the standard union cannot tell `T = EncinaError` from the error case; the custom union has the same ambiguity in `TryGetValue` for that instantiation, which is never used in practice.

## 5. System.Text.Json behaviour

| Type | Serialized form |
| --- | --- |
| `Either<EncinaError, int>` | `[{}]` for both Right and Left (it is seen as an `IEnumerable`) |
| Standard union and custom `[Union]` struct | the case value, untagged: success `42`, failure `{"Message":"not found","Exception":[]}` |
| Closed hierarchy without attributes | `{}` |
| Closed hierarchy with `[JsonPolymorphic]` / `[JsonDerivedType]` | tagged with a `$type` discriminator, the best wire shape of the four |

There is no Either or Option `JsonConverter` in `src/` (0 occurrences), so Encina does not serialize `Either` directly today. The union round trip works for a primitive success; the `EncinaError` case deserializes with an empty `Message` (get-only properties, private constructor) and `Option<Exception>` serializes as `[]`. Whichever option is chosen, a wire contract needs a tagged representation: an explicit converter or a DTO such as ProblemDetails.

## 6. API shape per option

| Option | Shape |
| --- | --- |
| (a) Either | `r.Match(Right: v => ..., Left: e => ...)`, `Bind`, `Map`, `MapLeft`, and `BindAsync`/`MapAsync`/`MatchAsync` from LanguageExt. Constructed with `Right<EncinaError,T>(x)` / `Left<EncinaError,T>(e)` or implicit conversions. No compiler exhaustiveness. |
| (b) Standard union | `public union Result<T>(EncinaError, T);` The body is compiler-generated, so combinators live in C# 14 extension members (`extension<T>(Result<T> r) { ... }`). Call sites read `r switch { T v => ..., EncinaError e => ... }`, checked for exhaustiveness. |
| (c) Custom union | `[Union] public readonly struct Result<T> : IUnion` with `HasValue`, `TryGetValue(out T)`, `TryGetValue(out EncinaError)`, implicit conversions, instance `Match/Map/Bind/MapError` and async extensions over `ValueTask<Result<T>>`. Same `switch` syntax and exhaustiveness as (b), without boxing. Encina writes and maintains about 15 to 25 combinators. |
| (d) Hierarchy | `r switch { Result<T>.Ok(var v) => ..., Result<T>.Fail(var e) => ... }`. Exhaustiveness needs the closed-hierarchy feature, outside this spike; without it a discard arm is required. |

Three real call sites rewritten with (c); (b) reads the same.

**1. `src/Encina/Core/Encina.cs` (`ExtractOutcome`)**

```csharp
// today
private static (bool IsSuccess, EncinaError? Error) ExtractOutcome<TResponse>(Either<EncinaError, TResponse> outcome)
    => outcome.Match(
        Left: err => (IsSuccess: false, Error: (EncinaError?)err),
        Right: _ => (IsSuccess: true, Error: null));

// union
private static (bool IsSuccess, EncinaError? Error) ExtractOutcome<TResponse>(Result<TResponse> outcome)
    => outcome switch
    {
        EncinaError err => (false, err),
        _ => (true, null),
    };
```

**2. `src/Encina/Sharding/EntityShardRouter.cs`, lines 80 to 87 (`GetShardId`)**: `CompoundShardKeyExtractor.Extract(entity).Bind(key => ...)` keeps the same shape with an owned `Bind`; only the return type changes to `Result<string>`. Sites 1 and 3 are at `src/Encina/Core/Encina.cs` lines 146 to 149 and `ParallelWhenAllDispatchStrategy.cs` lines 67 to 80.

**3. `src/Encina/Dispatchers/Strategies/ParallelWhenAllDispatchStrategy.cs`**

```csharp
// today
if (result.IsLeft)
{
    var error = result.Match(Left: err => err, Right: _ => EncinaErrors.Unknown);
    errors.Add((handler, error));
}
...
return Right<EncinaError, Unit>(Unit.Default);

// union
if (result is EncinaError error)
{
    errors.Add((handler, error));
}
...
return Result.Success; // a non-generic Result, or Result<Unit> with an Encina-owned Unit
```

## 7. Migration counts

Measured on `origin/main` at `68d08ddae`, `src/` only (3041 `.cs` files), by regular-expression counts over the file text. Occurrences are counted per match, not per line, so a line-based `Select-String` count differs slightly (it gives 5065 lines for `Either<EncinaError`); the file counts reproduce. `.Match(` and `.Map(` include `Option` and some non-LanguageExt calls, so they are upper bounds. Tests and samples are not counted and add to the total.

| Pattern | Occurrences | Files |
| --- | --- | --- |
| `Either<EncinaError` | 5071 | 813 |
| Public member lines with `Either<EncinaError` | 2568 | 577 |
| `.Match(` | 627 | 313 |
| `.Map(` | 272 | 101 |
| `.Bind(` | 40 | 23 |
| `.MapLeft(` | 14 | 12 |
| Async combinators (`BindAsync`, `MapAsync`, `MatchAsync`, `MapLeftAsync`) | 310 | 53 |
| `.IsLeft` / `.IsRight` | 535 | 201 |
| `Left(` / `Right(` constructors | 2583 | 304 |
| `Option<` | 557 | 138 |
| `Some(` / `None` | 575 | 228 |
| `Unit` | 2770 | 438 |
| `RepositoryError` | 217 | 10 |
| `using LanguageExt;` | 856 | 853 |
| `using static LanguageExt.Prelude` | 315 | 312 |
| Other LanguageExt types (Seq, Arr, Lst, HashMap, Atom, Validation, Fin, Try, Aff, Eff, EitherAsync, TryAsync, OptionAsync) | 17 | 13 |
| `JsonConverter` for Either or Option | 0 | 0 |
| `.csproj` files referencing LanguageExt | 30 of 107 | |

Dropping LanguageExt entirely, beyond the result type, requires replacing:

- `Option<T>` (557 uses). `EncinaError` itself holds two `Option<Exception>` fields and `GetCode()` returns `Option<string>`; the replacement is a nullable `T?` or an Encina `Option`.
- `Unit` (2770 uses): an Encina `Unit` struct or a non-generic `Result`.
- The Prelude helpers (`Right`, `Left`, `Some`, `None`, `Optional`, `unit`).
- The 17 uses of other LanguageExt types and the async combinators.
- The LanguageExt-based assertions in the `Encina.Testing.*` packages.

If (b) or (c) is chosen, a Roslyn-based codemod (a C# file-based app) can do the type renames, `Right<EncinaError,T>(x)` to `x`, `Left<...>(e)` to `e`, `.IsLeft` to `is EncinaError`, and `Match(Right:, Left:)` to an owned `Match(success, failure)` with the arguments swapped; `Option` and `Unit` are a second pass. Package by package from `src/Encina`, within the [AGENTS.md](../../AGENTS.md) worker limits (15 files, 1500 lines), this is well over 50 pull requests, and the `PublicAPI` files change in every package.

## 8. Interaction with #3419 and #3661

| Issue | Interaction |
| --- | --- |
| [#3419](https://github.com/dlrivada/Encina/issues/3419) (PR [#3599](https://github.com/dlrivada/Encina/pull/3599), open) | The PR adds `ErrorCategory`, `EncinaErrorMetadataKeys`, `LegacyErrorCategoryInference` and categorized `EncinaErrors.Create` overloads. The category lives in the error's metadata, not in a new field, so the 40-byte layout and every figure above are unchanged. It is orthogonal to the carrier: an owned `Result` can expose `result.Category` or a category-preserving `MapError` and make the category part of a tagged JSON shape; with Either this needs extension methods only. Land #3599 first: a carrier migration touches every call site and would otherwise conflict with the category migration. |
| [#3661](https://github.com/dlrivada/Encina/issues/3661) (verify Encina on .NET 11 / C# 15) | Options (b) and (c) need the platform move first, because union syntax, `IUnion` and `UnionAttribute` ship only in the .NET 11 runtime; (a) and (d) do not. Finding for #3661: BenchmarkDotNet 0.15.8 does not run out of process on `net11.0`, so `Encina.BenchmarkTests` needs a BenchmarkDotNet release that knows `net11.0`, or the in-process toolchain. |

## 9. Where each option wins

| Option | Wins when | Costs |
| --- | --- | --- |
| (a) Keep Either | No change is wanted now. Mature combinators; 0 B on single operations, but 24 B on both Bind-Map-Bind rows (section 3). | The slowest in async and chains (48 to 56 byte struct), no compiler exhaustiveness, 2568 public signatures stay on a library whose v5 is beta (see [ADR-051](../architecture/adr/051-languageext-version-for-1-0.md)), `[{}]` JSON. |
| (b) Standard union | Results are mostly reference types and errors are rare: fastest success for a reference `T` (0.73 ns, 0 B) and 3 to 5 times faster async. | Every value-type success allocates 24 B, every error 56 B, chains 96 to 224 B. Needs .NET 11. |
| (c) Custom union | Zero allocation on every path is the rule (hot path, error-heavy flows such as validation): 0 B everywhere, fastest failure among the structs, compiler exhaustiveness through `TryGetValue`. | Within about 3 ns of Either per call because of the struct size. Encina owns the combinators. Needs .NET 11. |
| (d) Hierarchy | The wire shape matters (tagged JSON with `[JsonDerivedType]`) and chains short-circuit. | Always allocates 24 to 112 B; no language exhaustiveness until closed hierarchies ship. |
| (c') Reference-error custom union | Likely the best of both: a small struct (8 B plus `T` plus a tag), 0 B on success, one allocation on error. | Unmeasured when this section was written; now measured in [section 11](#11-error-by-reference-3672). |

## 10. Recommendation (recommended, pending the maintainer)

Note: the statements in sections 9 and 10 such as "the only measured option with 0 B on every path" and "fastest failure among the structs" describe the #3662 options (a) to (d) only. [Section 11](#11-error-by-reference-3672) later measured (B2) and (C), which also show 0 B on every path (B2 when the error instance is reused) and faster failure rows; the recommendation below was not revised against them.

Option (c), a custom non-boxing `[Union]` struct, preceded by a follow-up benchmark of the (c') layout before the ADR is written (that benchmark is now measured in [section 11](#11-error-by-reference-3672)). The reason is the hot-path rule of Encina: (c) is the only measured option with 0 B on every path, it gives compiler exhaustiveness, and it removes LanguageExt from the public surface.

Option (c) is not meaningfully faster than Either: it is 1 to 3 ns faster on five of the seven measured rows (failure 6.63 vs 9.49 ns, reference success 6.10 vs 7.26 ns, chain success 29.55 vs 32.05 ns, async success 61.11 vs 62.20 ns, async failure 64.18 vs 66.03 ns) and slower on two (int success 7.19 vs 6.48 ns, chain failure 48.55 vs 45.89 ns). It saves 24 B only in the two chain rows. The case for (c) rests on exhaustiveness and on dropping the LanguageExt dependency, not on speed.

Option (d), closed hierarchies, was measured for completeness although the issue scoped it out.

**D1 is the maintainer's decision.** The migration is large (2568 public signatures, about 5000 type uses, plus the `Option` and `Unit` replacements) and, if D1 goes this way, must be decomposed into per-package issues after the decision. No ADR records D1 yet; the decision would be recorded as one.

## 11. Error by reference (#3672)

This section records what was measured for the (c') layout of section 1, which section 9 listed as unmeasured. It states facts and a per-criterion reading; it decides nothing, and D1 stays with the maintainer. **Issue:** [#3672](https://github.com/dlrivada/Encina/issues/3672).

### Options evaluated

Three layouts were measured beside the #3662 options (the sources are `Types.cs` and `SendPathBenchmarks.cs` in [`artifacts/spikes/3662/`](../../artifacts/spikes/3662/)).

| Option | Layout |
| --- | --- |
| (B1) `BoxResult<T>` | `T` inline plus a reference to a non-generic sealed class `ErrorBox` that holds the 40-byte `EncinaError`. The box is allocated only on failure and is reused when the failure crosses Bind or Map. Call sites still match on `EncinaError`. |
| (B2) `RefResult<T>` | `EncinaError` becomes a sealed class (`EncinaErrorRef`, same fields); the union holds `T` plus a class reference. |
| (C) `SlimResult<T>` | An inline `SlimError`: a string plus one nullable object reference (16 B), instead of a string plus two `Option<Exception>`. |

### Method

Same toolchain as section 2: SDK 11.0.100 builds the project, run from outside the repository directory because its `global.json` pins 10.0.100 (the BenchmarkDotNet report header prints `.NET SDK 10.0.404`, the host default it detects, with the .NET 11 runtime), BenchmarkDotNet 0.15.8, `InProcessEmitToolchain`, `Job.ShortRun`, 50 benchmarks, about 8 minutes, on a 13th Gen Intel Core i9-13900KS. This was a fresh run of the whole class, so the #3662 columns here differ from section 3 (machine noise; for example Either async success is 73.19 ns here and 62.20 ns there). Read ratios between options inside one run, never across runs; the table below therefore gives this run's numbers for every column. Short-run error intervals are wide, so treat times as indicative; allocated bytes are exact. Full output: [report](../../artifacts/spikes/3662/results-3672/RopUnions.Spike.SendPathBenchmarks-report-github.md) and [CSV](../../artifacts/spikes/3662/results-3672/RopUnions.Spike.SendPathBenchmarks-report.csv).

### Struct sizes and construction cost

Measured with `Unsafe.SizeOf` and an allocation probe.

| Type | Size |
| --- | --- |
| `EncinaError` | 40 B |
| `SlimError` | 16 B |
| `BoxResult<int>` / `<string>` | 16 B / 24 B |
| `RefResult<int>` / `<string>` | 16 B / 24 B |
| `SlimResult<int>` / `<string>` | 24 B / 32 B |
| For comparison (section 4): custom inline `Result<int>` / `<string>`, Either | 48 B / 56 B |
| For comparison (section 4): `StdResult<T>`, `HResult<T>` | 8 B |

Allocation of one construction: `BoxResult` failure 56 B (the box: 16 B object header plus the 40-byte error), success 0 B; `RefResult` with a freshly created `EncinaErrorRef` 56 B (the error object itself); `SlimResult` failure 0 B.

### Results

Mean time in ns and allocated bytes per operation, from this run only.

| Scenario | (a) Either | (b) std union | (c) custom inline | (d) hierarchy | (B1) box | (B2) class | (C) slim |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Success, int | 9.14 / 0 B | 5.38 / 24 B | 8.81 / 0 B | 4.81 / 24 B | 2.57 / 0 B | 2.80 / 0 B | 7.83 / 0 B |
| Success, reference T | 8.45 / 0 B | 0.88 / 0 B | 5.54 / 0 B | 4.23 / 24 B | 0.77 / 0 B | 0.54 / 0 B | 5.97 / 0 B |
| Failure | 10.87 / 0 B | 9.97 / 56 B | 9.31 / 0 B | 13.90 / 56 B | 9.74 / 56 B | 1.18 / 0 B (preallocated error instance); 6.29 / 56 B (fresh error instance per failure) | 1.78 / 0 B |
| Bind-Map-Bind, success | 34.17 / 24 B | 17.62 / 96 B | 30.34 / 0 B | 18.50 / 96 B | 10.81 / 0 B | 7.57 / 0 B | 26.07 / 0 B |
| Bind-Map-Bind, failure at step 1 | 48.68 / 24 B | 50.06 / 224 B | 59.43 / 0 B | 32.09 / 168 B | 19.41 / 56 B | 18.00 / 0 B | 36.67 / 0 B |
| async ValueTask, success | 73.19 / 0 B | 20.67 / 24 B | 65.98 / 0 B | 16.07 / 24 B | 28.59 / 0 B | 31.76 / 0 B | 50.79 / 0 B |
| async ValueTask, failure | 77.55 / 0 B | 30.88 / 56 B | 71.13 / 0 B | 28.87 / 56 B | 39.71 / 56 B | 29.29 / 0 B | 51.64 / 0 B |

Notes on the allocation columns:

- The 0 B failure rows of (B2) reuse one preallocated error instance, as the other options reuse a static `EncinaError` struct. The carrier does not allocate, but creating the error instance does (56 B); that is the extra "fresh error instance" figure in the Failure row.
- In the Bind-Map-Bind failure row, (B2) allocates nothing further. (B1) allocates nothing beyond the single 56 B box made at the handler, because the box is reused across the chain.
- `default(BoxResult<T>)`, `default(RefResult<T>)` and `default(SlimResult<T>)` behave like the custom union of section 4: state 0, no case.

### Reading per criterion

An interpretation of the numbers above, not a decision.

| Criterion | Favours | Evidence |
| --- | --- | --- |
| Speed on success, chains and async | Among the zero-allocation-on-success options (custom inline, (B1), (B2), (C)), (B1) and (B2), the 16 B structs; (C) falls between custom inline and B | Success int 2.57 and 2.80 ns against 8.81 ns (custom inline) and 7.83 ns (C); chain success 10.81 and 7.57 ns against 30.34 and 26.07 ns; async success 28.59 and 31.76 ns against 65.98 and 50.79 ns. In async success, the standard union (20.67 ns) and the hierarchy (16.07 ns) are faster than (B1) and (B2), but they allocate 24 B per result. In async failure, the standard union (30.88 ns) and the hierarchy (28.87 ns) allocate 56 B per result and are within a few ns of (B2) at 29.29 ns (B2 reuses a preallocated error; creating it costs about 5 ns and 56 B, see the fresh-error row); (B1) is 39.71 ns. |
| Allocation on success | (B1), (B2), (C) and custom inline, all 0 B | The standard union and the hierarchy allocate on value-type success (24 B). |
| Allocation per failure | (C) and custom inline, 0 B | (B2) is 0 B only when the error instance is reused and 56 B when it is created per failure; (B1) is 56 B per failure, made once per chain. |
| Struct size | (B1) and (B2), 16 B for `int` | (C) is 24 B; custom inline is 48 B. |
| Breaking-change impact | (B1) | (B1) keeps `EncinaError` a struct and its call-site pattern. (B2) changes `EncinaError` from struct to class, so every `EncinaError` pattern, record equality and default value changes. (C) changes the error shape: it drops the two `Option<Exception>` fields, so the `Exception` and metadata-exception accessors must move into the single reference. |
| Complexity | (C), the plain layout | (B1) needs a box type and a factory instead of a public constructor: a public single-argument constructor over the box would become a union case type, and the compiler reported CS8509 until the constructor was made private. |
| Interaction with #3419 error category | Not settled by the data | The category lives in the error metadata (section 8). With (B1) and (B2) the metadata is read through the reference: one more indirection, no layout change in the union. With (C) the metadata must fit in the single nullable reference together with the exception, so the #3419 metadata representation constrains the shrink; this spike cannot decide it. |
| Error-heavy flows such as validation (many failures per request) | (C) and custom inline | Neither allocates per failure; (B1) allocates 56 B per failure. |

### Reproduce

Run from a directory outside the repository, so `global.json` does not select SDK 10:

```powershell
dotnet run -c Release --project <repo>\artifacts\spikes\3662 -- --filter "*SendPathBenchmarks*"
```

BenchmarkDotNet overwrites the tracked files under `artifacts/performance/spike-3662/results`; restore them with `git checkout`. The #3672 copies of this run are in `artifacts/spikes/3662/results-3672/`.

## 12. Open points settled (#4228)

[ADR-064](../architecture/adr/064-rop-result-union.md) leaves three open points to the conversion-recipe issue ([#4228](https://github.com/dlrivada/Encina/issues/4228)): the public names, the combinator set with its async forms, and the preallocated errors. This section records how each was settled and what the validation-failure profile of the first open point measured. The full rules, with a replacement for every LanguageExt symbol, are in the [conversion recipe](rop-conversion-recipe.md). The decisions are the maintainer's, in the comment [Maintainer Decisions (2026-11-27)](https://github.com/dlrivada/Encina/issues/4228#issuecomment-7216812394).

### Public names

- The union is `Result<T>`, namespace `Encina`.
- There are no `Result.Success` or `Result.Failure` factories in v1. Code builds a result by implicit conversion (`return value;`, `return error;`) or by `new Result<T>(x)`.
- An operation with no value returns `Result<Unit>`, with an Encina `Unit`.
- `T?` replaces `Option<T>` by default. The 14 `Option<string?>` sites and the 38 unconstrained-generic sites are reviewed one by one, and an Encina `Option<T>` is written only if that review justifies one ([recipe, section 2.1](rop-conversion-recipe.md#21-option)).

### Combinator set and async forms

- Synchronous: `Match`, `Map`, `Bind`, `MapError`, `Switch`, `IsSuccess`, `IsFailure`.
- Async: `MapAsync`, `BindAsync`, `MatchAsync` and `MapErrorAsync` over `ValueTask` only. Receivers are `ValueTask<Result<T>>` and `Result<T>`; every await inside them uses `ConfigureAwait(false)`.
- Contracts keep `Task`. Whether they move to `ValueTask` is the spike [#4600](https://github.com/dlrivada/Encina/issues/4600) ([recipe, section 2.3](rop-conversion-recipe.md#23-async-combinators)).

### Preallocated errors

An error with a constant code, category and message, and with no exception and no details, is a static get-only property. The closed list is `EncinaErrors.Uninitialized` (target shape: it lands in the carrier-types slice, R02a), `EncinaErrors.Unknown` and the data-free cancellation in `RequestContextScopeFactory`. Cancellations that carry the caught exception or request data stay fresh, and validation errors are always fresh ([recipe, section 6.3](rop-conversion-recipe.md#63-preallocation-rule-d21-d22-d23)).

### Validation-failure profile

The first open point asked for a realistic validation-failure profile. Method: [`ValidationFailureProfile.cs`](../../artifacts/spikes/3662/ValidationFailureProfile.cs) in the spike project, BenchmarkDotNet `ShortRun`, `InProcessEmitToolchain`, .NET 11, B1 = `BoxResult<T>` and B2 = `RefResult<T>` of `Types.cs`; the raw output is [`validation-failure-profile.csv`](../../artifacts/spikes/3662/validation-failure-profile.csv). The table gives the ratio B2 over B1 (the CSV's own `Ratio` and `Alloc Ratio` columns) for 1, 5 and 10 checks per request.

| Scenario | Time ratio (1 / 5 / 10) | Allocation ratio (1 / 5 / 10) | Allocated B2 against B1 (1 / 5 / 10) |
| --- | --- | --- | --- |
| Fresh errors | 0.74 / 0.73 / 0.93 | 0.91 / 0.84 / 0.82 | 328 / 840 / 1496 B against 360 / 1000 / 1816 B |
| Preallocated errors | 0.41 / 0.26 / 0.17 | 0.31 / 0.16 / 0.13 | 64 / 96 / 136 B against 208 / 592 / 1072 B |
| Success | 0.96 / 0.96 / 1.30 | not applicable | 0 B both |

Thresholds, fixed before the run: B2 costs more than 20 % above B1 per fresh error, or allocates more than twice B1 on the 10-error request. Neither is crossed: the fresh-error time ratios are at most 0.93 and the allocation ratios at most 0.91, so D1b is not reopened.

The success row at 10 checks (B2 36.133 ns, error 64.869 ns, against B1 27.717 ns) has an error larger than its mean. It is informational only and has no threshold. Short-run intervals are wide, as in section 11; allocated bytes are exact.

The time thresholds are judged on the BenchmarkDotNet `ShortRun` means, as fixed in advance (D30), and the intervals are wide: at 10 fresh errors B1 is 292.102 ns with an error of 678.580 ns. The time verdict is therefore not statistically conclusive. The allocation threshold is exact (B2 allocates 0.82 of B1 on the 10-error request, against a limit of 2) and decides on its own.

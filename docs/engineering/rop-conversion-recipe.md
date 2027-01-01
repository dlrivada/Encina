---
title: "ROP conversion recipe: Either to Result"
layout: default
nav_exclude: true
---

# ROP conversion recipe: from `Either<EncinaError, T>` to `Result<T>`

This page is for the contributor who converts one package, or one slice of [#3667](https://github.com/dlrivada/Encina/issues/3667), from the LanguageExt `Either<EncinaError, T>` to the Encina-owned C# 15 union `Result<T>` of [ADR-064](../architecture/adr/064-rop-result-union.md). It is a reference: for every LanguageExt symbol the repository uses it gives the one replacement every slice applies, so that no slice invents its own. The reasons are in ADR-064 and in [section 12 of the unions spike](rop-unions-spike-3662.md#12-open-points-settled-4228); this page links them and does not restate them.

**Status:** pre-1.0, written for [#4228](https://github.com/dlrivada/Encina/issues/4228). `Result<T>` is not in `src/` yet: it lands in the carrier-types slice (R02a). Every code block below marked "target shape" shows the contract that slice implements and that every later slice relies on, not an existing API. The same holds for `EncinaErrors.Uninitialized` and the code `encina.result.uninitialized`, which R02a adds, and for the Encina `readonly struct Unit` with `Unit.Default`, which does not exist in `src/` yet and also lands in R02a. Names that already exist in `src/` (`EncinaError`, `EncinaErrors`, `EncinaErrorCodes`, `EitherHelpers`) are spelled as they are today.

Related: [ADR-062](../architecture/adr/062-error-category-contract.md) (error categories), [ADR-052](../architecture/adr/052-distributed-lock-failure-contract.md) (lock contention), [the unions spike](rop-unions-spike-3662.md), [the migration branch rules](rop-migration-branch-rules.md).

## 1. Scope

ADR-064 D1 replaces `Either<EncinaError, T>` everywhere in `src/` and `tests/`, and LanguageExt leaves Encina entirely (register row D1, #4228).

The census behind the figures below counts `src/` `.cs` files only. Reproduce any row, from the repository root, with:

```powershell
git grep -l -E -e '<pattern>' -- 'src/*.cs' | Measure-Object
```

LanguageExt is also mentioned outside `src/`, measured with `git grep -l LanguageExt -- <dir>` on `origin/main` at `c226e3fa3`: `tests/` 968 files, `docs/` 91 files and `.github/` 3 files (`src/` has 955). Those files are converted by the same rules as this page. Counts are file counts unless a row says occurrences.

## 2. Symbol table

One replacement per inventory row. "Files" is the number of `src/` files that match the pattern on `c226e3fa3`; the member-access occurrences follow in the second table.

| Symbol (pattern) | Files | Replacement |
| --- | --- | --- |
| `Either<EncinaError, T>` (`Either<`) | 836 | `Result<T>`, namespace `Encina`, folder `src/Encina/Results/` (register D4). Streams: `IAsyncEnumerable<Either<EncinaError, TItem>>` becomes `IAsyncEnumerable<Result<TItem>>` (D18). |
| `Option<T>` (`Option<`) | 138 | `T?`. The site review found no case for an Encina `Option<T>`. See [section 2.1](#21-option). |
| `Unit`, `unit` (`\bUnit\b`, `\bunit\b`) | 438, 207 | `Result<Unit>` with an Encina `readonly struct Unit` and `Unit.Default` (D7). `unit` becomes `Unit.Default`. |
| `Prelude`, `using static LanguageExt.Prelude`, `using LanguageExt;` (`Prelude`, `using static LanguageExt`, `using LanguageExt;`) | 320, 312, 854 | Removed. There is no Encina Prelude-style helper class (D9). `Right(x)` becomes `return x;`; `Left(e)` becomes `return e;`. |
| `Left(` / `Right(` | 406 | The same two rules: `return error;` and `return value;`. Named `Match` arguments `Left:` and `Right:` are handled in the next row. |
| `.Match(` (`\.Match\(`) | 314 | `Match(success, failure)`: success first, parameters named `success` and `failure` (D10). A `Match` used only for side effects becomes `Switch`. `Option.Match` becomes a null check or a `switch` expression. |
| `.MatchUnsafe(` and `GetOrThrow` | see census | They do not exist on `Result<T>`. A caller of `MatchUnsafe` uses `Match<T?>` (D12). |
| `.Map(` (`\.Map\(`) | 102 (upper bound) | `Map` on `Result<T>`. The count includes `Map` calls that are not LanguageExt. |
| `.Bind(` (`\.Bind\(`) | 25 | `Bind`. |
| `.MapLeft(` | 12 | `MapError`. |
| `.IsLeft`, `.IsRight` | 203 | `IsFailure`, `IsSuccess`, or a type pattern: `result is EncinaError error`. |
| `.IfLeft(`, `.IfRight(`, `.IfNone(`, `.IfSome(` | 207 | `IfLeft` and `IfRight`, and a side-effect-only `Match`, become `Switch(Action<T>, Action<EncinaError>)` (D11: there is no `Tap` and no `TapError`). `IfNone` and `IfSome` follow the Option rules below. |
| async combinators `BindAsync`, `MapAsync`, `MatchAsync`, `MapLeftAsync` | 53 | `BindAsync`, `MapAsync`, `MatchAsync`, `MapErrorAsync`. See [section 2.3](#23-async-combinators). |
| `Try<`, `TryAsync` (`\bTry<\|\bTryAsync\b`) | 49 | Every hit is the Encina-owned `EitherHelpers.TryAsync` (`src/Encina/Results/EitherHelpers.cs`); no LanguageExt `Try<` type exists. See [section 2.4](#24-eitherhelperstryasync). |
| `EitherAsync` | 2 | Method names only (`PactExtensions.ReadAsEitherAsync`, `GrpcMediatorService.AwaitEitherAsync`); no LanguageExt type. Rename to the Result vocabulary when the package converts; nothing else (D2). |
| `Seq<`, `Lst<`, `Arr<`, `Map<` (`\b(Seq\|Lst\|Arr\|Map)<`) | 8 | No replacement needed: every hit is a `.Map<T>(` call or an Encina `Map<TSource,TTarget>` method (D2). |
| `Validation<` (`\bValidation<`) | 2 | No replacement needed: both hits are XML doc text (D2). |
| `Optional(` | 2 | `Optional(x)` becomes `x`. |
| `Some(`, `None` (`\bSome\(\|\bNone\b`) | 227 | `Some(x)` becomes `x`; `None` becomes `null`. |
| `.Filter`, `.Exists`, `.Sequence`, `.Partition`, `.Case`, `.ForAll`, `.ToEither`, `.Rights`, `.Select`, `.Where`, `.SelectMany` | see census | See [section 2.5](#25-other-member-accesses). |

Member-access occurrence census (all hits, `git grep -h -o -E "\.(names)\b"` over `src/*.cs`; the same patterns as above, counted by occurrence, not by file): `.Match` 791, `.IsLeft` 407, `.Map` 286, `.IfNone` 274, `.MapAsync` 209, `.Filter` 171, `.MatchAsync` 141, `.IsRight` 133, `.BindAsync` 70, `.IfLeft` 44, `.MatchUnsafe` 44, `.Bind` 43, `.IfRight` 43, `.IsSome` 25, `.Exists` 19, `.MapLeft` 14, `.Sequence` 14, `.IfSome` 12, `.Partition` 12, `.Case` 12, `.IsNone` 11, `.IfNoneUnsafe` 9, `.ForAll` 2, `.ToEither` 2, `.Rights` 1. `.Select`, `.Where`, `.SelectMany`, `.ToList` and `.ToArray` are mostly LINQ.

### 2.1 Option

The default replacement is the nullable type (D8, [maintainer decision](https://github.com/dlrivada/Encina/issues/4228#issuecomment-7216812394)): `Option<string>` becomes `string?`, and a value type becomes `Nullable<T>`. An Encina `Option<T>` exists only if a review justifies one at a named site.

The site-by-site review ([#6003](https://github.com/dlrivada/Encina/issues/6003)) justifies no Encina `Option<T>`. 33 generic occurrences become `T?` and 11 are in helpers that are deleted ([section 2.6](#26-encinadomainmodeling-eitherextensions) and [Deleted helpers](#deleted-helpers)). D8 is complete.

The figures and line numbers in this section were measured on `origin/main` at `0d7af039b` (the rest of the page uses `c226e3fa3`). The pattern `Option<` has 566 occurrences in 139 `src/` `.cs` files.

#### How the sites were found

The search goes by the shape of the type argument, not by its name. This command lists every non-nested type argument of `Option<...>`:

```powershell
git grep -h -o -E '\bOption<[^<>]+>' 0d7af039b -- 'src/*.cs' | Group-Object -NoElement
```

Each argument that is a type parameter (`T`, `TDto`, `TEntity`, `TIntegration`, `TSelf`) was checked against the `where` clauses of its containing type or method, and each concrete type against its declaration. The nested arguments that the pattern skips, `Snapshot<TAggregate>` and `SagaStateSnapshot<TSagaData>`, are classes. Reproduce the generic count (44) with:

```powershell
git grep -h -o -E '\bOption<(T|TDto|TEntity|TIntegration|TSelf)>' 0d7af039b -- 'src/*.cs' | Measure-Object
```

#### Concrete value types

A `T?` over a value type is `Nullable<T>`, so absence stays distinct from every value. The concrete LanguageExt value types (the `bool` and `int?` arguments are `System.CommandLine`, below) are:

| Argument | Where | Becomes |
| --- | --- | --- |
| `DateTime` | private members of `DeadLetterOrchestrator.cs` | `DateTime?` |
| `DateRange` (a `readonly struct`) | `DateRange.Intersect` in `DomainDsl.cs`:660, 663, 667 | `DateRange?` (`Nullable<DateRange>`) |
| `(PolicySet Parent, Policy Policy)` (a tuple) | `PersistentPolicyAdministrationPoint.cs`:355, 505, 587, 601, 617 | `(PolicySet Parent, Policy Policy)?` (`Nullable<(PolicySet, Policy)>`) |

#### Sites that are not LanguageExt

Every `Option<` in `src/Encina.Cli/` (23 occurrences) is the `Option<T>` of `System.CommandLine` (`using System.CommandLine;`), not of LanguageExt. The conversion does not touch them and they are not part of the exception list.

| File in `src/Encina.Cli/Commands/` | Type | Lines | Occurrences |
| --- | --- | --- | --- |
| `GenerateCommand.cs` | `Option<string?>` | 42, 47, 52, 94, 99, 140, 145, 178, 183, 384 | 10 |
| `GenerateCommand.cs` | `Option<int?>` | 389, 394, 399 | 3 |
| `GenerateCommand.cs` | `Option<bool>` | 404 | 1 |
| `GenerateCommand.cs` | `Option<string>` | 88, 134, 372 | 3 |
| `GenerateCommand.cs` | `Option<string[]?>` | 378 | 1 |
| `NewCommand.cs` | `Option<string?>` | 24, 29, 34, 39 | 4 |
| `NewCommand.cs` | `Option<bool>` | 44 | 1 |

#### Generic LanguageExt sites

"Constraint" is the constraint on the type parameter of the containing type or method. A class constraint makes `T?` a nullable reference, so `null` can only mean "absent". File paths are under `src/`.

| Site (file:lines) | Type parameter | Constraint | Occurrences | Verdict and reason |
| --- | --- | --- | --- | --- |
| `Encina.ADO.PostgreSQL/Temporal/TemporalRepositoryADO.cs`:128, 188 | `TEntity` | `class` | 2 | `T?`: a missing row is the only absence. |
| `Encina.ADO.SqlServer/Temporal/TemporalRepositoryADO.cs`:118, 178 | `TEntity` | `class` | 2 | `T?`: a missing row is the only absence. |
| `Encina.Dapper.PostgreSQL/Temporal/TemporalRepositoryDapper.cs`:121, 151 | `TEntity` | `class` | 2 | `T?`: a missing row is the only absence. |
| `Encina.Dapper.SqlServer/Temporal/TemporalRepositoryDapper.cs`:110, 140 | `TEntity` | `class` | 2 | `T?`: a missing row is the only absence. |
| `Encina.EntityFrameworkCore/Temporal/TemporalRepositoryEF.cs`:94, 121 | `TEntity` | `class` | 2 | `T?`: a missing row is the only absence. |
| `Encina.EntityFrameworkCore/Temporal/TemporalRepositoryPostgreSqlEF.cs`:125, 152 | `TEntity` | `class` | 2 | `T?`: a missing row is the only absence. |
| `Encina.EntityFrameworkCore/SoftDelete/SoftDeleteRepositoryEF.cs`:73, 100 | `TEntity` | `class` | 2 | `T?`: a missing row is the only absence. |
| `Encina.DomainModeling/Repository.cs`:31, 56 (`IReadOnlyRepository`) | `TEntity` | `class` | 2 | `T?`: the contract has one meaning, "no such entity". |
| `Encina.Security.Audit/AuditedReadOnlyRepository.cs`:86, 127 | `TEntity` | `class` | 2 | `T?`: a decorator that passes the inner repository's absence through. |
| `Encina.Security.Audit/AuditedRepository.cs`:90, 131 | `TEntity` | `class` | 2 | `T?`: a decorator that passes the inner repository's absence through. |
| `Encina.DomainModeling/StronglyTypedId.cs`:243, 250, 290, 297, 331, 338 (`TryParse`) | `TSelf` | `class` (a CRTP class bound) | 6 | `T?`: `null` means the string did not parse, and a parsed ID is never `null`. |
| `Encina.Security.ABAC/Evaluation/XACMLPolicyDecisionPoint.cs`:238, 242 (`FindById`) | `T` | `class` | 3 | `T?`: a private helper that already holds the `T?` returned by `FirstOrDefault`. |
| `Encina.Security.ABAC/Persistence/CachingPolicyStoreDecorator.cs`:302, 304, 354, 357 | `T` | `class` | 4 | `T?`: absence is never cached (see below). |
| `Encina.DomainModeling/EitherExtensions.cs`:354 (`ToOption`), 370 (`ToEither`) | `T` | none | 2 | Deleted with the method (D11, [section 2.6](#26-encinadomainmodeling-eitherextensions)). |
| `Encina.DomainModeling/DomainDsl.cs`:86, 89, 90 (`TryBuild`) | `T` | none | 3 | [Deleted](#deleted-helpers) (S-DomainModeling-01). |
| `Encina.DomainModeling/ResultMapper.cs`:314, 320, 327, 328, 332 (`TryMap`) | `TDto` | none | 5 | [Deleted](#deleted-helpers) (S-DomainModeling-02). |
| `Encina.DomainModeling/IntegrationEventExtensions.cs`:229 (`TryMapTo`) | `TIntegration` | `IIntegrationEvent` only, so a struct fits | 1 | [Deleted](#deleted-helpers) (S-DomainModeling-01). |

Two sites need a note:

- `CachingPolicyStoreDecorator`: a cached "absent" could differ from a missing cache entry, but this decorator never stores one. `CacheSomeResultAsync` writes only a `Some` value, and `TryReadCachedAsync` already returns `T?`, where `null` means a miss or a logged cache failure; both go to the inner store. The `T?` form keeps that behavior.
- `ToOption` and `ToEither`: a `Select-String` for their calls over the `src/` and `tests/` `.cs` files finds no caller of `ToOption`, and one caller of the `Option` overload of `ToEither`, a guard test (`EitherExtensionsGuardTests.cs`:146). The other `ToEither` hits are unrelated methods (`ActivityResult<T>`, the FsCheck generator). Neither is the extension with a caller in `src/` that section 2.6 keeps.

#### Deleted helpers

`TryBuild`, `TryMap` and `TryMapTo` are deleted. Their type argument is not constrained to `class`, so with a value type an unconstrained `T?` is plain `T` and a failure would return `default(T)`. None has a use in `src/`, so the D11 precedent applies (a helper with no use in `src/` is deleted and returns only if a real use appears), together with [AGENTS.md](../../AGENTS.md) section 3, "every line serves a current purpose". This is settled by that rule and stays open to the maintainer's veto.

Callers, from `git grep -n -w <name> 0d7af039b -- 'src/*.cs' 'tests/*.cs'`:

| Method | Callers in `src/` | Callers in `tests/` | Deleted in |
| --- | --- | --- | --- |
| `DomainBuilder<T, TBuilder>.TryBuild` | none | none | S-DomainModeling-01 |
| `TryMapTo<TDomain, TIntegration>` | none | `IntegrationEventMappingGuardTests.cs`:87, 92 | S-DomainModeling-01 |
| `TryMap<TDomain, TDto>` | none | `ResultMapperGuardTests.cs`:78, 85 | S-DomainModeling-02, with a `removed` changelog fragment |

The slices belong to [#3667](https://github.com/dlrivada/Encina/issues/3667). S-DomainModeling-04 deletes the guard tests.

#### Lock contention

Lock contention ([ADR-052](../architecture/adr/052-distributed-lock-failure-contract.md)) becomes a success whose value is `null`; the ADR amendment is issue [#4601](https://github.com/dlrivada/Encina/issues/4601). The lock does not justify an own type: a lock handle is a reference type and "not acquired" is its only absence. R02a fixes "success with `null`" with a test.

#### Other `Option` replacements

`EncinaErrorExtensions` (`src/Encina/Results/EncinaErrors.cs`): `GetCode()` now returns `Option<string>` and becomes `string?`; `GetCause()` now returns `Option<Exception>` and becomes `Exception?`. They are called in 193 files (measured on `c226e3fa3`).

| Option member | Replacement |
| --- | --- |
| `IsSome` | `is not null` |
| `IsNone` | `is null` |
| `IfNone(x)` | `?? x` |
| `IfNoneUnsafe(x)` | `?? x` |
| `IfSome(f)` | `if (v is not null) f(v)` |
| `Some(x)` | `x` |
| `None` | `null` |
| `Optional(x)` | `x` |
| `Map(f)` on an `Option` | `v is null ? null : f(v)` |
| `Match` on an `Option` | a null check or a `switch` expression |

### 2.2 Combinators and predicates

The synchronous set is minimal and closed (D11): `Match`, `Map`, `Bind`, `MapError`, `Switch`, `IsSuccess`, `IsFailure`. No `Tap`, `TapError`, `Ensure`, `GetOrElse`, `Combine` or `Partition` is added. Apart from the one DomainModeling extension that has a caller in `src/` (section 2.6), they have no caller in `src/`; test callers exist and are deleted or converted with their slice.

### 2.3 Async combinators

- The forms are `MapAsync`, `BindAsync`, `MatchAsync` and `MapErrorAsync`, written as C# 14 extension members over `ValueTask<Result<T>>` and over `Result<T>`. Their lambdas return `ValueTask` (D13, D14).
- There are no `Task` overloads: same-receiver lambda overloads give CS0121, and `Task` receivers can be added later.
- Every await inside these combinators uses `ConfigureAwait(false)` (D16).
- Code that holds a `Task<Result<T>>` awaits first, then chains: `var result = await task.ConfigureAwait(false);`.
- Contracts keep `Task`. The conversion is carrier-only (D15): `Task<Either<EncinaError, T>>` becomes `Task<Result<T>>`, and `ValueTask<Either<EncinaError, T>>` becomes `ValueTask<Result<T>>`. Whether `IRequestHandler`, `INotificationHandler` and the store contracts move from `Task` to `ValueTask` is the [SPIKE] [#4600](https://github.com/dlrivada/Encina/issues/4600), opened before the first S-Core slice that touches `IRequestHandler`.

### 2.4 `EitherHelpers.TryAsync`

`EitherHelpers.TryAsync` (`src/Encina/Results/EitherHelpers.cs`) is reimplemented over `Result<T>` and keeps its behavior (D17): a null `operation` throws `ArgumentNullException`, an `OperationCanceledException` propagates, and every other exception raised inside the operation, guard-clause exceptions included, becomes a `Left` through `EncinaErrors.FromException(...)` ([#5564](https://github.com/dlrivada/Encina/issues/5564)). The helper keeps its owning class and its return type follows D14 and D15. It does not move to a static `Result` class, because D6 rules out the `Result` factory class in v1 (section 3). That is derived from D6, not decided separately; renaming the owning class, whose name still says `Either`, is for the carrier-types slice (R02a) to settle.

### 2.5 Other member accesses

Each member is classified from the hits on `c226e3fa3`, measured from the repository root with `git grep -n -E "\.<member>\(" -- 'src/*.cs'` (and `"\.Case\b"` for `Case`, a property). The rule for all of them (D11): a call on a LanguageExt type is rewritten with the core combinators or plain C#, for example an explicit `if` that returns the call site's error; there is no Bottom state, so no default branch is needed; no new combinator is added. A hit that is not a LanguageExt call needs no change.

| Member | Measured hits | LanguageExt call becomes | Other hits |
| --- | --- | --- | --- |
| `.Filter` | 2 calls: `DeadLetterManager.cs:514` and `EncinaErrors.cs:249`, both on an `Option` | A null check plus the predicate on the `T?` (plain C#, since `Option<T>` becomes `T?`, section 2.1). | The other `.Filter` hits are properties, mostly `Builders<T>.Filter` of the MongoDB driver: no change. |
| `.Exists` | 1 call on an `Option`: `IErrorClassifier.cs:298` (`encinaError.Exception.Exists(...)`) | A null check plus the predicate (plain C#). | 3 calls on a `List`, a collection and `IConfigurationSection` (`BulkOperationsDapper.cs:309`, `ABACRequirementCombiner.cs:138`, `ConfigurationSecretProvider.cs:106`); `Array.Exists`, `File.Exists` and `Directory.Exists` also match the member name: no change. |
| `.Sequence` | 0 calls (`\.Sequence\(` has no hit) | Not applicable. | All hits are `Sequence` properties (event or ID sequence numbers): no change. |
| `.Partition` | 0 calls (`\.Partition\(` has no hit) | Not applicable. | All hits are the Kafka `Partition` property: no change. |
| `.Case` | 12 property reads, all on an `Either` or an `Option` (`Encina.cs`, `Encina.Stream.cs`, `ReferenceTableReplicator.cs`, `DefaultAnonymizer.cs`, `SagaOrchestrator.cs`, `ScatterGatherFailureCategory.cs`) | A type pattern: `result is EncinaError error` for the failure branch, as for `.IsLeft` (section 2). An `Option.Case` becomes a null check. | None. |
| `.ForAll` | 0 calls | Not applicable. | The 2 hits are `Prop.ForAll` of FsCheck in XML doc examples (`EncinaArbitraries.cs`): no change. |
| `.ToEither` | 2 calls: `OrchestrationContextExtensions.cs:119` and `:189` | The receiver is the Encina type `ActivityResult<T>`, not LanguageExt; its method `ToEither()` (`ActivityResult.cs:113`) returns `Either<EncinaError, T>` and converts with its package to return `Result<T>`. The call sites need no other change. | None. |
| `.Rights` | 0 calls | Not applicable. | The 1 hit is an XML doc example in `FanOutFanInExtensions.cs:52`; the example is rewritten when its package converts. |

`.Select`, `.Where` and `.SelectMany` are LINQ in almost every hit; a hit whose receiver is a LanguageExt `Either` or `Option` is rewritten by the same rule, and the rest need no change.

### 2.6 Encina.DomainModeling `EitherExtensions`

`src/Encina.DomainModeling/EitherExtensions.cs` holds `Combine` (2, 3 and 4-tuples and a list), `When`, `Ensure`, `OrElse`, `GetOrDefault`, `GetOrElse`, `Tap`, `TapError`, `BindAsync`/`MapAsync`/`TapAsync` over `Task<Either>`, `ToOption`, `ToEither` and `GetOrThrow`. The file declares 19 public static methods. The 18 with no callers in `src/` are deleted and re-added only if a real use appears (D11). Deleting them also deletes what exercises or documents them: their guard tests (`tests/Encina.GuardTests/DomainModeling/EitherExtensionsGuardTests.cs` calls `Ensure`, `OrElse`, `GetOrElse`, `Tap`, `TapError`, `GetOrThrow`, `TapAsync` and the `Option` overload of `ToEither`), the README sections that document `.Ensure(` (`src/Encina.GuardClauses/README.md`, around lines 237-303, 367 and 633-640; it documents the `Encina.DomainModeling` extension, `EitherExtensions.Ensure()`, not a GuardClauses method) and their `PublicAPI` lines. The decision does not name the 19th: the DomainModeling slice finds its caller with `git grep` before it deletes anything, and converts that one extension over `Result<T>` only if the caller is real code. The register's earlier "41 and 40 test files" figure matched `Path.Combine` and the aggregate `When`, not these extensions.

## 3. Construction idiom

`Result<T>` has implicit conversions from `T` and from `EncinaError`. C# 15 union conversion also covers interface-typed expressions (probe on SDK 11.0.100); the only failing case is `T = EncinaError`, which has 0 uses (D5, D6).

- Write `return value;` for success and `return error;` for failure.
- Where an explicit form is needed, write `new Result<T>(value)`.
- There are no `Result.Success` or `Result.Failure` factories in v1 (D6).
- R02a carries a compile test for an interface `T` and for `T = object`.
- `default(Result<T>)` is the uninitialized error `EncinaErrors.Uninitialized`, code `encina.result.uninitialized`, category `Internal` (D20, [ADR-062](../architecture/adr/062-error-category-contract.md)), so an unset result fails closed.

## 4. Idioms

All blocks are target shape (the type lands in R02a). The error code in the example is illustrative.

A synchronous chain:

```csharp
// Target shape: Result<T> does not exist in src/ yet.
Result<Order> loaded = LoadOrder(id);

Result<string> label = loaded
    .Map(order => order.Number)
    .Bind(number => Format(number))
    .MapError(error => EncinaErrors.Create("encina.orders.label_failed", "The order label could not be built."));

string text = label.Match(
    success: value => value,
    failure: error => error.GetCode() ?? "unknown");
```

An async chain over `ValueTask`; lambdas return `ValueTask`:

```csharp
// Target shape.
Result<Receipt> receipt = await LoadOrderAsync(id, cancellationToken)   // ValueTask<Result<Order>>
    .BindAsync(order => ChargeAsync(order, cancellationToken))          // ValueTask<Result<Charge>>
    .MapAsync(charge => ValueTask.FromResult(Receipt.From(charge)));
```

A side effect, with `Switch` instead of `Match` or `IfRight`/`IfLeft`:

```csharp
// Target shape.
result.Switch(
    success => logger.Processed(success.Id),
    failure => logger.Failed(failure.GetCode()));
```

A contract that keeps `Task`: await first, then chain (D14, D15):

```csharp
// Target shape: IRequestHandler keeps Task (#4600 decides later).
public async Task<Result<Receipt>> Handle(Charge request, CancellationToken cancellationToken)
{
    var order = await _orders.FindAsync(request.OrderId, cancellationToken).ConfigureAwait(false);   // Task<Result<Order>>
    return await order
        .BindAsync(o => ChargeAsync(o, cancellationToken))              // ValueTask<Result<Charge>>
        .MapAsync(charge => ValueTask.FromResult(Receipt.From(charge)))
        .ConfigureAwait(false);
}
```

A `T?` lookup that replaces `Option<T>`:

```csharp
// Before: Option<Customer> found = store.Find(id);  found.IfNone(fallback)
Customer? found = store.Find(id);
Customer customer = found ?? fallback;
```

## 5. Name and alias

The type is `Result<T>` (D3). An application that imports both `Encina` and another library that defines `Result<T>` gets CS0104 on the bare name. Two spellings avoid it, and both are legal C#:

- Qualify the name: `Encina.Result<Order>`.
- Alias one closed type per directive: `using EncinaResult = Encina.Result<MyType>;`. An alias cannot name an open generic, so `using Result = Encina.Result<>;` is not legal and there is no single alias for all `T`.

Recommended: the closed-type alias `using EncinaResult = Encina.Result<MyType>;`, one per type the file uses. Where a file uses many closed types, fall back to writing `Encina.Result<T>` fully qualified.

The reword of SPEC-000 lines 180 and 250 is issue [#4599](https://github.com/dlrivada/Encina/issues/4599).

## 6. Error model

### 6.1 `EncinaError` after E0

Conditions of E0 ([#4227](https://github.com/dlrivada/Encina/issues/4227), register D27 and D28):

- `public sealed record EncinaError`, with value equality and `with`.
- An explicit `sealed override ToString()` that prints only the code and the exception type, never `Message` (AGENTS.md section 3).
- Every `default(EncinaError)` used as a value becomes an explicit `EncinaError.New(...)`, or the variable is `EncinaError?`.
- Public non-nullable `EncinaError` parameters, including the `Result<T>` constructor and its implicit conversion, call `ArgumentNullException.ThrowIfNull`. An argument test in `tests/Encina.GuardTests` proves it. A null error never becomes a success or an uninitialized result silently.

### 6.2 Other left types (D19)

Fold each other left type into `EncinaError`, in this order:

1. List the type in the package: `RepositoryError`, `BusinessRuleError`, `AggregateBusinessRuleError`, `MappingError`, `DomainBuilderError`, `ApplicationServiceError`, `TranslationError`, `AdapterError`, `BoundedContextError`, `DurableSagaError`, the generic `TLeft` and `TError` helpers, or `Either<string, ...>`.
2. Add a `*Errors` factory in the same package that returns `EncinaError`. Name it after the package, as `EncinaErrors` is for core.
3. Give each factory method a code `encina.<area>.<name>` in lower case.
4. Give it an ADR-062 category ([ADR-062](../architecture/adr/062-error-category-contract.md)).
5. Move any typed payload into the error's `Details`.
6. Convert the signatures to the one carrier, `Result<T>`. There is no second carrier `Result<T, TError>` and no Encina `Either<L, R>`.
7. Check that no personal data reaches a message. The DomainModeling slice checks it ([#2130](https://github.com/dlrivada/Encina/issues/2130)).

Temporal repositories exist in the ADO, Dapper and EF Core providers, so the fold is applied coherently across the three (AGENTS.md section 5).

### 6.3 Preallocation rule (D21, D22, D23)

An error with a constant code, a constant category and a constant message, and with no exception and no details, becomes a static get-only property of the package's `*Errors` class. The closed list of preallocated errors is:

- `EncinaErrors.Uninitialized`;
- `EncinaErrors.Unknown`. Its code today is `Encina.unknown` (capital E, `src/Encina/Results/EncinaErrors.cs` line 20), unlike the lower-case `encina.<area>.<name>` codes of `EncinaErrorCodes.cs`. Normalizing it is outside this recipe;
- the data-free cancellation created in `src/Encina/Identity/RequestContextScopeFactory.cs` (line 394, `EncinaErrorCodes.RequestCancelled`).

Everything else:

- Cancellation errors that carry the caught exception or request data stay fresh.
- Validation errors are always fresh.
- Another error is preallocated only when a profile shows a need.

The profile of the B2 layout is in [section 12 of the spike](rop-unions-spike-3662.md#12-open-points-settled-4228).

## 7. Assertions (D24, D25, D26)

- One canonical assertion surface, the one settled in [#2364](https://github.com/dlrivada/Encina/issues/2364#issuecomment-6233154696): it equals the union of the framework-neutral assertions and is implemented in every package. The only allow-listed exceptions are forms a framework cannot express, for example TUnit awaitable receivers, recorded where the contract test of [#2375](https://github.com/dlrivada/Encina/issues/2375) reads them.
- `ShouldBeRight`, `ShouldBeLeft` and `ShouldBeBottom` are removed in favour of `ShouldBeSuccess` and `ShouldBeError`. There is no Bottom state: an unset result is asserted with `ShouldBeErrorWithCode` on the uninitialized code `encina.result.uninitialized`.
- Async chaining forms end in `...AndAsync` (`ShouldBeSuccessAndAsync`, `ShouldContainSuccessAndAsync`), never `...AsyncAnd`.

## 8. Decisions

Sources: "M" is the maintainer comment [Maintainer Decisions (2026-11-27)](https://github.com/dlrivada/Encina/issues/4228#issuecomment-7216812394). "Register Dn" is the #4228 decision register row, cited as "register row Dn (#4228)"; the register is a local working file and is not published. Its six Dilemmas are summarised in the issue body section "Decision register (2026-11-27)" of #4228, and their answers are the maintainer comment "M". The Trivial and Settled rows rest on the ADR or AGENTS.md citation shown in the same table row, which is public.

| Id | Rule | Source |
| --- | --- | --- |
| D1 | The recipe covers every location where LanguageExt appears, not `src/` only. | [ADR-064](../architecture/adr/064-rop-result-union.md) D1; register row D1 (#4228) |
| D2 | `EitherAsync`, `Seq`/`Lst`/`Arr`/`Map` and `Validation<` need no replacement: only method names, Encina `Map` methods and doc text. | register row D2 (#4228), measured |
| D3 | The type is `Result<T>`; the alias note is section 5. | M |
| D4 | Namespace `Encina`, folder `src/Encina/Results/`. | register row D4 (#4228): `EncinaErrors.cs` and `EitherHelpers.cs` |
| D5 | Construction by implicit conversions and constructors; `IsSuccess` and `TryGetValue`. | ADR-064 D1 and D1b; register row D5 (#4228) |
| D6 | No `Result.Success`/`Result.Failure` factories in v1; `return value;`, `return error;`, `new Result<T>(x)`. | M (settled by rule); AGENTS.md section 3 |
| D7 | `Result<Unit>` with an Encina `Unit`. | M (settled by rule); register row D7 (#4228) |
| D8 | `T?` by default, reviewed exception list, no Encina `Option<T>` unless a reviewed site needs one. | M |
| D9 | No Prelude-style helper class. | AGENTS.md section 3; register row D9 (#4228) |
| D10 | `Match(success, failure)`, `Map`, `Bind`, `MapError`. | ADR-064 D1; spike section 6; register row D10 (#4228) |
| D11 | Minimal core plus mandatory `Switch`; the 18 DomainModeling extensions with no callers are deleted. | M |
| D12 | `GetOrThrow` and `MatchUnsafe` do not exist; use `Match<T?>`. | AGENTS.md section 3; register row D12 (#4228) |
| D13 | Async forms are extension members named `...Async`. | ADR-064 open points; spike section 6; register row D13 (#4228) |
| D14 | `ValueTask` only, no `Task` overloads. | M |
| D15 | Carrier-only: contracts keep `Task`; the Task-or-ValueTask question is [#4600](https://github.com/dlrivada/Encina/issues/4600). | M (settled by rule) |
| D16 | `ConfigureAwait(false)` on every await inside the combinators. | M (settled by rule) |
| D17 | `EitherHelpers.TryAsync` keeps its behavior over `Result<T>`. | `src/Encina/Results/EitherHelpers.cs` remarks; register row D17 (#4228) |
| D18 | Streams become `IAsyncEnumerable<Result<TItem>>`. | ADR-064 D1; register row D18 (#4228) |
| D19 | Fold every other left type into `EncinaError`. | M |
| D20 | `EncinaErrors.Uninitialized`, code `encina.result.uninitialized`, category `Internal`. | ADR-064 D1 and D1b; [ADR-062](../architecture/adr/062-error-category-contract.md); register row D20 (#4228) |
| D21 | Data-carrying cancellations stay fresh errors. | M (settled by rule) |
| D22 | A written preallocation rule plus a closed list. | M (settled by rule) |
| D23 | Validation errors are always fresh. | ADR-064 D1b; register row D23 (#4228) |
| D24 | One canonical assertion surface. | [#2364 comment](https://github.com/dlrivada/Encina/issues/2364#issuecomment-6233154696); register row D24 (#4228) |
| D25 | `ShouldBeRight`/`ShouldBeLeft`/`ShouldBeBottom` removed. | AGENTS.md sections 1 and 3; ADR-064 D1; register row D25 (#4228) |
| D26 | Async chaining forms end in `...AndAsync`. | `.editorconfig` rule `async_methods_end_in_async`; register row D26 (#4228) |
| D27 | `EncinaError` is a sealed record with a safe `ToString()`. | [#4227 comment](https://github.com/dlrivada/Encina/issues/4227#issuecomment-7196367198) and [addendum](https://github.com/dlrivada/Encina/issues/4227#issuecomment-7196409974); AGENTS.md section 3 |
| D28 | Null `EncinaError` arguments throw `ArgumentNullException`. | #4227 addendum condition 4; AGENTS.md section 9 |
| D29 | Validation-failure profile method. | [spike section 11](rop-unions-spike-3662.md#11-error-by-reference-3672); register row D29 (#4228) |
| D30 | Thresholds fixed in advance; judged on the committed `ShortRun` means; not crossed. | M (settled by rule); [spike section 12](rop-unions-spike-3662.md#12-open-points-settled-4228) |
| D31 | A threshold breach reopens D1b with the CSV; none occurred, so D1b stands. | ADR-064 open points; register row D31 (#4228) |
| D32 | The settled points are recorded in this page and in the spike's section 12; ADR-064 is not edited. | ADR-064 open points; register row D32 (#4228) |

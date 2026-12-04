# Compound Keysets and Backward Paging for Specification Keyset Pagination — Implementation Plan

> **Issue**: [#3200](https://github.com/dlrivada/Encina/issues/3200)
> **Type**: Feature (`needs-decision`)
> **Milestone**: v0.14.0 — Hardening
> **Priority**: P1 (`p1-recommended`)
> **Provider category**: Database (all 10 providers, through 8 query implementations)
> **Parent**: [#3148](https://github.com/dlrivada/Encina/issues/3148) (EPIC: semantic parity of `IFunctionalRepository`)

---

## Summary

Specification keyset pagination (`ApplyKeysetPagination`) accepts one key selector and one last value, and pages forward only. This plan adds compound keysets (several ordered key columns with mixed directions) and backward paging to the specification API on every database provider, using the existing `CursorDirection` enum (`Encina.DomainModeling.Pagination`).

- **Today**: `QuerySpecification<T>` exposes `KeysetProperty` and `LastKeyValue`. The six `SpecificationSqlBuilder` classes, the EF Core `SpecificationEvaluator` and the MongoDB `SpecificationFilterBuilder` all call the shared `IsKeysetDescending` extension (#3154) and compare one column.
- **After**: every provider reads one normalized keyset (ordered columns, per-column direction, cursor values, paging direction) from a shared resolver and builds the same compound predicate.
- **Related work that already exists**: `CursorPaginationHelper` (6 ADO.NET and Dapper packages) and the EF Core and MongoDB cursor extensions page compound keys over raw table or `IQueryable` calls, not over specifications. MongoDB already has `BuildCompoundKeysetFilter`.
- **Estimated scope**: about 150 file changes and 10,000 lines (mostly tests) across 14 pull requests, each within 15 files and 1,500 lines.
- **Affected packages**: `Encina.DomainModeling`, `Encina.ADO.{SqlServer,PostgreSQL,MySQL}`, `Encina.Dapper.{SqlServer,PostgreSQL,MySQL}`, `Encina.EntityFrameworkCore`, `Encina.MongoDB`.
- **Event IDs**: none (no new logging).

### Provider matrix

| Providers | Implementation that changes | Backward page restore |
|---|---|---|
| ADO.NET SqlServer, Dapper SqlServer | `SpecificationSqlBuilder`, tenant and soft-delete builders (`OFFSET 0 ROWS FETCH NEXT n`) | Derived table |
| ADO.NET PostgreSQL, Dapper PostgreSQL | same three builders (`LIMIT n`) | Derived table |
| ADO.NET MySQL, Dapper MySQL | same three builders (`LIMIT n`) | Derived table |
| EF Core SqlServer, PostgreSQL, MySQL | `SpecificationEvaluator`, `KeysetComparison` | Subquery composed in LINQ |
| MongoDB | `SpecificationFilterBuilder`, `SpecificationEvaluatorMongoDB`, repositories that materialize | Reversal after materialization |

The "Backward page restore" column is the recommendation of Design Choice 2.

---

## Design Choices

<details>
<summary><strong>1. API shape: where the compound key columns are declared</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|---|---|---|
| **A) The specification's ordering is the keyset**: `ApplyOrderByDescending`, `ApplyThenBy`, then `ApplyKeysetPagination(lastKeyValues, take, direction)` | One declaration of order; filter and `ORDER BY` cannot disagree; no primary-ordering check to maintain | Cursor values are positional; every ordering column is a key column; existing single-key call sites change; limited by what the ordering API can express (see Prerequisites) |
| **B) A keyset value object** carrying columns, directions and values (the issue's `KeysetCursor`) | Self-contained and immutable; one object to pass around; can express any mix of directions | Order is declared in a second place; the specification's `OrderBy` must be derived from it or checked against it |
| **C) An overload taking an ordered list of key selectors with values**, which must match the ordering | Smallest change to existing call sites; keeps the one-column method | The order is written twice and a mismatch is a run-time rejection; two signatures to document |

### Chosen Option: **A — The ordering is the keyset** (recommended, pending the maintainer)

### Rationale

We recommend A: the one rule keyset paging needs is that the filter follows the sort order, and A makes that true by construction instead of by a check. B wins when specifications are built from external input (a cursor token decoded into one object) or when the key order must differ from what `ApplyThenBy` can express. C wins when most specifications keep one key and the smallest diff matters.

**This answer is needed before Phase 1.** The input that Phase 1 adds to `IQuerySpecification<T>` depends on it: positional values read against the ordering (A), a keyset value object (B), or a list of columns checked against the ordering (C). Only the output of the resolver (`SpecificationKeyset<T>`) is the same in the three, so Phases 2 to 6, which read nothing else, do not change. The phases below are written for the recommendation.

</details>

<details>
<summary><strong>2. Row order of a backward page</strong></summary>

**Class:** Dilemma

A backward page must be selected with the inverted order, otherwise `LIMIT` returns the rows farthest from the cursor. The choice is the order in which the caller receives them.

### Options Considered

| Option | Pros | Cons |
|---|---|---|
| **A) Specification order, restored next to the query**: SQL derived table, EF Core subquery, MongoDB reversal in the evaluator | Every caller of the builders and evaluators gets rows in the declared order; one change per builder covers the repository and unit-of-work paths and each shard's query | An extra sort of one page in the database; MongoDB `GetFindFluent` still returns inverted rows and must say so; it does not solve the merge across shards (Design Choice 10) |
| **B) Specification order, reversed in memory at each materialization site** | Simplest SQL; matches `CursorPaginationHelper` | Many sites to change; callers of the builders and of `SpecificationEvaluator.GetQuery` receive inverted rows |
| **C) Inverted order, documented** | No extra work or cost | The same specification returns rows in an order different from its `OrderBy`; every caller must reverse |

### Chosen Option: **A — Specification order restored next to the query** (recommended, pending the maintainer)

### Rationale

We recommend A because `SpecificationSqlBuilder.BuildSelectStatement` and `SpecificationEvaluator` are the points the repository paths use (after the prerequisites #4842, #4830 and #4843, which today bypass ordering). B wins if the derived table proves to defeat an index plan or EF Core cannot translate the composed query on one of the three databases. C wins for a streaming consumer that wants the nearest rows first.

</details>

<details>
<summary><strong>3. SQL form of the compound predicate</strong></summary>

**Class:** Dilemma

Measured on 2026-12-03 with throwaway containers: `(1,2) > (1,1)` is accepted by PostgreSQL 17 and MySQL 9.1 and rejected by SQL Server 2022 (`Msg 4145`). A row-value comparison also has one operator for all columns, so it cannot express mixed directions.

### Options Considered

| Option | Pros | Cons |
|---|---|---|
| **A) Expanded form everywhere**: `(a > @a) OR (a = @a AND b > @b)` | One logic for all engines and mixed directions; same shape in SQL, LINQ and MongoDB | The planner may not turn the `OR` into one index range on a deep page |
| **B) Row values on PostgreSQL when all directions match, expanded form otherwise** | PostgreSQL can seek a composite index directly | Two code paths and two sets of tests; behaviour differs by engine and by direction mix |
| **C) Expanded form plus a redundant leading bound** `a >= @a AND (...)` | Gives every engine a range on the first column; still one logic | Slightly longer SQL; one more condition to test |

### Chosen Option: **A — Expanded form everywhere** (recommended, pending the maintainer)

### Rationale

We recommend A for the first delivery: correctness is the same in all three, and no benchmark of specification keyset paging exists yet. B wins if a benchmark shows deep-page cost on PostgreSQL composite indexes. C wins if it shows the same on SQL Server or MySQL (MySQL's optimizer documentation recommends the expanded form over row constructors for index use).

</details>

<details>
<summary><strong>4. One normalized keyset and one resolver in Encina.DomainModeling</strong></summary>

**Class:** Settled

**Settled by:** `AGENTS.md` section 3, "Provider coherence" (abstractions live in the shared package; providers differ only in implementation)

### Options Considered

| Option | Pros | Cons |
|---|---|---|
| **A) `SpecificationKeyset<T>` and `ResolveKeyset()` in `Encina.DomainModeling`**, reusing `CursorDirection` | One place for ordering rules, direction logic and rejections; 8 implementations only translate | New public types |
| **B) Each implementation reads the specification members itself** | No new types | The same rules written eight times; they already diverged once (#3154) |

### Chosen Option: **A — Shared model and resolver**

### Rationale

`IsKeysetDescending` is already the shared rule; the resolver replaces it with the compound form. B breaks provider coherence.

</details>

<details>
<summary><strong>5. Provider scope</strong></summary>

**Class:** Settled

**Settled by:** `AGENTS.md` section 5 (every provider-dependent feature MUST be implemented for all 10 providers)

### Options Considered

| Option | Pros | Cons |
|---|---|---|
| **A) All 10 providers** | The same specification returns the same rows everywhere | Eight provider pull requests |
| **B) EF Core first, others later** | Faster first delivery | Breaks section 5; a specification would be silently wrong or rejected elsewhere |

### Chosen Option: **A — All 10 providers**

### Rationale

The rule leaves no other option. Oracle and SQLite are out of the matrix (ADR-009, ADR-024).

</details>

<details>
<summary><strong>6. Requests that cannot be paged correctly are rejected</strong></summary>

**Class:** Settled

**Settled by:** #3256 (maintainer decision of 2026-11-05: "a query never silently returns wrong rows"); `AGENTS.md` section 3 (operations return `Either<EncinaError, T>`)

### Options Considered

| Option | Pros | Cons |
|---|---|---|
| **A) Reject**: `NotSupportedException` from the resolver, mapped by repositories to `Left` (`RepositoryErrors.InvalidOperation`) | Wrong pages are impossible; same mapping as #3154 | The error appears on the first request, not at compile time |
| **B) Fall back** (ignore extra columns, default an ordering) | No error | Skipped or repeated rows without any signal |

### Chosen Option: **A — Reject**

### Rationale

Rejected shapes, under every answer to Design Choice 1: a keyset without an explicitly declared order, cursor values that do not match the key columns, and a computed key selector. Option-specific mismatches (for C, columns that differ from the ordering) are rejected the same way. Argument errors (`take <= 0`, an empty value list) stay `ArgumentException` at construction, as `ApplyKeysetPagination` already does.

</details>

<details>
<summary><strong>7. A NULL element in a compound cursor</strong></summary>

**Class:** Dilemma

`col > NULL` is never true, and engines sort `NULL` differently. The open spike #3288 and bug #3253 cover nullable key members for one column.

### Options Considered

| Option | Pros | Cons |
|---|---|---|
| **A) Reject a `null` element** until #3288 decides null-aware predicates | No silent loss; no new NULL semantics invented here | A nullable column cannot be a key member |
| **B) Implement null-aware predicates in this issue** | Nullable columns work | Pre-empts #3288; per-engine NULL ordering to reproduce on 10 providers |

### Chosen Option: **A — Reject** (recommended, pending the maintainer)

### Rationale

We recommend A: it keeps this issue's scope and #3288 can later relax it. B wins if the maintainer decides #3288 first and wants nullable members in the compound API from day one.

</details>

<details>
<summary><strong>8. Backward paging without a cursor returns the last page</strong></summary>

**Class:** Trivial

**Settled by:** the behaviour of `CursorPaginationHelper` in the ADO.NET and Dapper packages (direction `Backward` with a null cursor flips the order and takes the last rows), #3200 ("backward paging on all providers")

### Options Considered

| Option | Pros | Cons |
|---|---|---|
| **A) Last page** | Same as the existing cursor helpers | None known |
| **B) Reject** | Forces a cursor | Two paging APIs with different behaviour; no way to ask for the last page |

### Chosen Option: **A — Last page**

### Rationale

Follows the existing convention.

</details>

<details>
<summary><strong>9. Delivery sequence</strong></summary>

**Class:** Settled

**Settled by:** `AGENTS.md` section 11 (one pull request per package, at most 15 files and 1,500 lines) and section 3 (no compatibility layer remains)

### Options Considered

| Option | Pros | Cons |
|---|---|---|
| **A) Add the model with no public way to use it, migrate providers, then add the public method and remove the old members** | Every pull request builds alone; no window in which a request is silently ignored | Old and new members coexist inside the feature's pull requests |
| **B) One pull request that changes the interface and all 8 implementations** | No coexistence | Far above the size limit |

### Chosen Option: **A — Add, migrate, expose, remove**

### Rationale

In Phases 1 to 6 `QuerySpecification` returns `null` and `Forward` for the new members and offers no method to set them. Provider tests set them by re-implementing the interface members in a test specification (`class Spec : QuerySpecification<T>, IQuerySpecification<T>` with explicit implementations). Phase 9 removes whatever Design Choice 1 replaces, so nothing legacy stays.

</details>

<details>
<summary><strong>10. A keyset page over several shards</strong></summary>

**Class:** Dilemma

The sharded repositories (8) run the specification on each shard and pass the results to `ScatterGatherResultMerger.MergeAndOrder`, which concatenates and re-sorts but never applies the keyset `Take`. A page can hold up to `take` times the number of shards. Going forward the page is the head of that list; going backward, the rows nearest the cursor are its tail.

### Options Considered

| Option | Pros | Cons |
|---|---|---|
| **A) The merger trims a keyset page**: first `take` rows when forward, last `take` when backward, ordering each key type as its database does and rejecting the types it cannot | The caller gets one correct page, the same size as without sharding | The merger sorts in .NET, whose order differs from the database for some types (strings under a collation, `Guid` against SQL Server `uniqueidentifier`); a wrong order trims rows that the next cursor then skips. Needs a comparer from the provider and rejects key types that return rows today |
| **B) Reject keyset specifications on sharded queries** with a `Left` | Nothing can be silently wrong; no order to reconcile | Removes keyset paging that returns rows today |
| **C) Keep the untrimmed list and document how to cut it** | No row is dropped by the library | Every caller must cut head or tail by direction, and the cut is only right if the list is in database order, so the same reconciliation by key type is still needed |

### Cross-shard order by key type

The next cursor is read from the page and compared by each database, so the merged order must be the database order. It applies to every key column, not only the last one. The merger decides which key types it rejects from the declared column types (`ResolveKeyset()`), before it looks at any result, so a query is accepted or rejected the same way whatever the shards return. Only the ordering step is skipped when a single shard returns rows: that list keeps the database order.

| Key type | A | B | C |
|---|---|---|---|
| Integer types, `decimal`, `bool`, `DateTime`, `DateOnly`, `TimeOnly`, `TimeSpan`, `DateTimeOffset` | .NET default comparison, each provider proving it with its real-database test; a provider whose stored form orders differently rejects the type | Rejected with the whole query | Same rule as A |
| `Guid` | No default: the sharded repository passes the comparer of its database. SQL Server `uniqueidentifier` uses `System.Data.SqlTypes.SqlGuid` order, which is not `Guid.CompareTo`. `Guid.CompareTo` compares the value's groups as numbers, the order of its text form (not of the mixed-endian `ToByteArray` layout). PostgreSQL `uuid` returned the same order for 200 random values on 2026-12-04. MySQL `CHAR(36)` and MongoDB standard binary store that same text or big-endian byte order, not yet measured. Each repository passes `Guid.CompareTo` only with its real-database test; mixed-endian binary or unknown storage passes none and is rejected | Rejected with the whole query | Same rule as A |
| `string`, `char` | Rejected on a sharded keyset query: .NET cannot reproduce the column collation | Rejected with the whole query | The list cannot be cut safely: rejected, as in A |
| `float`, `double`, enums, `byte[]`, any other type | Rejected: `NaN` order, text-stored enums or no comparison can differ | Rejected with the whole query | Rejected, as in A |
| A key column declared nullable (`Nullable<T>`) | Rejected from the declared type: engines sort `NULL` at different ends | Rejected with the whole query | Rejected, as in A |

A value converter that stores a key as another type is invisible to the merger; the XML docs state that sharded keyset paging does not support it.

### Chosen Option: **A — The merger trims a keyset page** (recommended, pending the maintainer)

### Rationale

We recommend A: each shard returns its `take` rows nearest the cursor, so the global page is inside the union. B wins if the order of the common key types (`string`, and `Guid` per database) cannot be matched to the databases. C wins for callers that want to keep per-shard surplus for their next page.

</details>

---

## Implementation Phases

Before Phase 1 starts: the maintainer has answered Design Choices 1, 7 and 10 (and 2 and 3 before Phase 2), and the prerequisites #4831, #4830, #4842 and #4843 are merged (see Prerequisites).

Common rules for every phase: .NET 10, nullable enabled, zero warnings, CRAP of changed methods at most 10, public API tracked in `PublicAPI.Unshipped.txt`, per-flag targets in `.github/coverage-manifest/{Package}.json` (never lowered), at most 15 files and 1,500 lines per pull request. Merge order with the plan of #3150 (it edits the same six builders): rebase on whichever lands first.

### Phase 1: Normalized keyset and resolver (1 pull request)

<details>
<summary>Tasks</summary>

1. New `src/Encina.DomainModeling/SpecificationKeyset.cs` (namespace `Encina.DomainModeling`), sealed records with explicit validating constructors (`ArgumentNullException` for a null selector or column list, `ArgumentException` for an empty list):
   - `SpecificationKeysetColumn<T>`: `Expression<Func<T, object>> Selector`, `bool Descending`, `object? LastValue`
   - `SpecificationKeyset<T>`: `IReadOnlyList<SpecificationKeysetColumn<T>> Columns`, `CursorDirection Direction`, `bool HasCursor`, with `bool UsesGreaterThan(int index)` (`Descending == (Direction == Backward)`) and `bool SortsDescending(int index)` (`Descending != (Direction == Backward)`), both rejecting an index out of range.
2. `ISpecification.cs`: add the input of the answer to Design Choice 1 to `IQuerySpecification<T>`. For A: `IReadOnlyList<object>? LastKeyValues { get; }` and `CursorDirection KeysetDirection { get; }`. For B: a keyset value object member. For C: a list of columns. `Specification.cs`: implement it with no public way to set it in this phase.
3. `QuerySpecificationKeysetExtensions.cs`: add `SpecificationKeyset<T>? ResolveKeyset()`. `null` when keyset paging is off. With `KeysetProperty` set: one column with today's rules (#3154), `Forward`; today's acceptance of an unordered specification stays for this shape until #3256 fixes it. Otherwise (for A): columns from `OrderBy`/`OrderByDescending`, then `ThenByExpressions`/`ThenByDescendingExpressions` in the order #4831 gives them, zipped with `LastKeyValues`; an unordered specification is rejected. Apply the rejections of Design Choices 6 and 7. Split into small methods.
4. `Sharding/ScatterGatherResultMerger.cs`: apply the answer to Design Choice 10 using `ResolveKeyset()` (for A: head of the merged list when forward, tail when backward; `MergeAndOrder` gains an optional `IComparer<Guid>? guidOrder` with no default order, and applies the table of Design Choice 10; the type and nullability rejections run in the merger, from the column types of `ResolveKeyset()`, before any result is read, throwing `NotSupportedException`, which the XML docs of this public method state). Also fix `ApplyOrdering` here: it applies every `ThenBy` before every `ThenByDescending` and #4831 does not name the merger, so this phase makes it follow the declared sequence that #4831 introduces. Until a provider phase passes its comparer, a sharded keyset query with a `Guid` key is rejected.
5. `PublicAPI.Unshipped.txt`, manifest entries, unit tests `tests/Encina.UnitTests/DomainModeling/SpecificationKeysetTests.cs` and `.../Sharding/ScatterGatherResultMergerTests.cs`, guard tests `tests/Encina.GuardTests/DomainModeling/SpecificationKeysetGuardTests.cs`, property cases in `tests/Encina.PropertyTests/Database/Specification/SpecificationPropertyTests.cs` (column order and operator invariants for all direction mixes), contract tests `tests/Encina.ContractTests/DomainModeling/SpecificationKeysetContractTests.cs` that run `ResolveKeyset()` on every shape, so the contract targets hold in this pull request.
6. Cases of `ScatterGatherResultMergerTests.cs`: head and tail trimming; `A` ascending, `B` descending, `C` ascending (fails on today's `ApplyOrdering`); rejection of `string`, `char`, `float`, `double`, enum, `byte[]`, a custom type and a `Nullable<T>` key column, and of a `Guid` key without a comparer, each with one shard and with two; a supplied `Guid` comparer deciding the order; a single shard keeping its order.

Size: 12 files, about 900 lines.
</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina issue #3200, plan docs/plans/keyset-compound-pagination-implementation-plan-3200.md. Single-column specification keyset paging exists (QuerySpecificationKeysetExtensions.IsKeysetDescending, #3154). This pull request adds the normalized model only.
TASK: Check that #4831, #4830, #4842 and #4843 are merged and that Design Choices 1, 7 and 10 are answered. Add SpecificationKeyset<T>, SpecificationKeysetColumn<T>, the interface input of Design Choice 1, ResolveKeyset() and the merger change of Design Choice 10, as listed in Phase 1 Tasks, with unit, guard, property and contract tests, PublicAPI lines and manifest entries. Do not add a public method that sets the new input and do not change any provider.
KEY RULES: .NET 10, nullable, CRAP <= 10, rejections are NotSupportedException; no [Obsolete]; Shouldly through Encina.Testing.Shouldly; follow the maintainer's answers in ## Maintainer Decisions, not the recommendation text.
REFERENCE FILES: src/Encina.DomainModeling/QuerySpecificationKeysetExtensions.cs, ISpecification.cs, Specification.cs, Pagination/CursorPaginationOptions.cs, tests/Encina.UnitTests/DomainModeling/QuerySpecificationKeysetExtensionsTests.cs.
```
</details>

### Phase 2: SQL Server, ADO.NET and Dapper (2 pull requests)

<details>
<summary>Tasks</summary>

Per package (`Encina.ADO.SqlServer`, then `Encina.Dapper.SqlServer`):

1. `Repository/SpecificationSqlBuilder.cs`: `AppendKeysetFilter` uses `ResolveKeyset()` and emits the predicate of Design Choice 3 in parentheses, one parameter per column (`[a] > @p0 OR ([a] = @p0 AND [b] < @p1)`); `BuildOrderByClause` follows `SortsDescending`; a backward page wraps the select: `SELECT cols FROM (SELECT cols ... ORDER BY inverted OFFSET 0 ROWS FETCH NEXT n ROWS ONLY) AS [page] ORDER BY declared`.
2. `Tenancy/TenantAwareSpecificationSqlBuilder.cs` and `SoftDelete/SoftDeleteSpecificationSqlBuilder.cs`: they assemble their own `SELECT`, so they call one internal helper of the base builder for ordering, paging and the derived table. The keyset `OR` group stays inside the tenant and soft-delete conditions.
3. Unit tests: `SpecificationSqlBuilderKeysetTests.cs` (mixed directions, first page, backward with and without cursor, rejections), a new soft-delete builder unit test, tenant builder cases (the tenant condition is not escaped by the `OR`).
4. Real-database tests (collections `ADO-SqlServer` / `Dapper-SqlServer`): cases in the package's `FunctionalRepository*IntegrationTests`; tenant repository cases (extending the tests that #4842 adds) with two tenants and tied values, asserting that a compound and a backward page never return another tenant's row and never exceed `take`; soft-delete builder cases that execute the generated SQL and assert deleted rows stay out; sharded pages across two shards (shared sharding collection), walking every page forward and backward with a `Guid` tie-breaker whose values order differently under `Guid.CompareTo` and SQL Server `uniqueidentifier`, and asserting each row appears exactly once.
5. `Sharding/FunctionalShardedRepository{ADO,Dapper}.cs`: pass the `SqlGuid` comparer to the merger.
6. Manifest entries.

Files per pull request: the 3 builders and the sharded repository (4 under `src/`); 3 unit test files; 4 integration test files (repository, tenant, soft delete, sharded); 1 guard test file for the sharded repository's constructor where none exists; the package manifest. 13 files (the first pull request also raises the merger's integration target in the `Encina.DomainModeling` manifest: 14), about 900 lines.
</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Encina issue #3200, plan docs/plans/keyset-compound-pagination-implementation-plan-3200.md. Phase 1 is merged: specification.ResolveKeyset() returns the ordered columns, directions and cursor values.
TASK: In ONE package (Encina.ADO.SqlServer, then Encina.Dapper.SqlServer in its own pull request) implement compound and backward keyset SQL in SpecificationSqlBuilder, TenantAwareSpecificationSqlBuilder and SoftDeleteSpecificationSqlBuilder, with unit and integration tests and manifest entries.
KEY RULES: parameters only, never concatenated values; the keyset group is parenthesized; SQL Server has no row-value comparison; OFFSET 0 ROWS before FETCH NEXT; integration tests only through [Collection] fixtures with ClearAllDataAsync in InitializeAsync, with tied values in the first column; follow ## Maintainer Decisions.
REFERENCE FILES: src/Encina.ADO.SqlServer/Repository/SpecificationSqlBuilder.cs, Tenancy/TenantAwareSpecificationSqlBuilder.cs, SoftDelete/SoftDeleteSpecificationSqlBuilder.cs, tests/Encina.UnitTests/ADO/SqlServer/Repository/SpecificationSqlBuilderKeysetTests.cs, tests/Encina.IntegrationTests/ADO/Collections.cs.
```
</details>

### Phase 3: PostgreSQL, ADO.NET and Dapper (2 pull requests)

<details>
<summary>Tasks</summary>

Same six tasks as Phase 2, tenant, soft-delete and sharded real-database tests included (the sharded test proves the `uuid` order against `Guid.CompareTo` before the repository passes it), for `Encina.ADO.PostgreSQL` then `Encina.Dapper.PostgreSQL`: double-quoted identifiers, `LIMIT n`, derived table `AS "page"`, collections `ADO-PostgreSQL` / `Dapper-PostgreSQL`. If the maintainer chooses option B of Design Choice 3, the row-value form is added here, only when all `SortsDescending` values match.

Size per pull request: the same file kinds as Phase 2, 13 files, about 900 lines.
</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Encina issue #3200, plan docs/plans/keyset-compound-pagination-implementation-plan-3200.md. Phase 2 (SQL Server) shows the shape.
TASK: In ONE package (Encina.ADO.PostgreSQL, then Encina.Dapper.PostgreSQL) implement compound and backward keyset SQL in the three specification builders, with unit and integration tests and manifest entries.
KEY RULES: quoted identifiers; LIMIT; no NULL-ordering assumptions (null cursor elements are rejected by the resolver); [Collection] fixtures only; follow ## Maintainer Decisions.
REFERENCE FILES: src/Encina.ADO.PostgreSQL/Repository/SpecificationSqlBuilder.cs and its Tenancy and SoftDelete builders, tests/Encina.UnitTests/ADO/PostgreSQL/Repository/SpecificationSqlBuilderKeysetTests.cs, the merged SQL Server pull requests.
```
</details>

### Phase 4: MySQL, ADO.NET and Dapper (2 pull requests)

<details>
<summary>Tasks</summary>

Same six tasks as Phase 2, tenant, soft-delete and sharded real-database tests included (the repository passes a `Guid` comparer only for the storage format its sharded test proves; otherwise `Guid` keys stay rejected), for `Encina.ADO.MySQL` then `Encina.Dapper.MySQL`: backtick identifiers, `LIMIT n`, derived table `` AS `page` ``, collections `ADO-MySQL` / `Dapper-MySQL`. Integration cases include a `bool` key column (`0/1`).

Size per pull request: the same file kinds as Phase 2, at most 13 files (the Dapper sharded guard test already exists: 12), about 900 lines.
</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: Encina issue #3200, plan docs/plans/keyset-compound-pagination-implementation-plan-3200.md. Phases 2 and 3 show the shape.
TASK: In ONE package (Encina.ADO.MySQL, then Encina.Dapper.MySQL) implement compound and backward keyset SQL in the three specification builders, with unit and integration tests and manifest entries.
KEY RULES: backtick identifiers; LIMIT; [Collection] fixtures only; follow ## Maintainer Decisions.
REFERENCE FILES: src/Encina.ADO.MySQL/Repository/SpecificationSqlBuilder.cs and its Tenancy and SoftDelete builders, tests/Encina.UnitTests/ADO/MySQL/Repository/SpecificationSqlBuilderKeysetTests.cs, the merged SQL Server pull requests.
```
</details>

### Phase 5: EF Core, SqlServer, PostgreSQL and MySQL (1 pull request)

<details>
<summary>Tasks</summary>

1. `Repository/SpecificationEvaluator.cs`: build the predicate from `ResolveKeyset()` with `KeysetComparison.After` and `KeysetComparison.Equal` (string and `Guid` keys, #3201), converting each value to its member type; apply ordering from `SortsDescending`; for a backward page compose `OrderBy(inverted).Take(n)` then re-apply the declared order (Design Choice 2). Extract a small internal `KeysetPredicateBuilder` if the evaluator grows past CRAP 10.
2. Tests: `SpecificationEvaluatorTests.cs`, guard cases, `FunctionalRepositoryEFIntegrationTests.cs` for SqlServer, PostgreSQL and MySQL (collections `EFCore-SqlServer`, `EFCore-PostgreSQL`, `EFCore-MySQL`; MySQL follows the existing skip of #2086). One integration case asserts the generated SQL translates for the composed backward query; one asserts, with two tenants, that the tenant query filter stays applied inside the composed backward query; sharded cases walk pages across two shards on each database with a `Guid` tie-breaker.
3. `Sharding/FunctionalShardedRepositoryEF.cs`: pass the `Guid` comparer of the database in use (`SqlGuid` order for SQL Server; the others as proved in Phases 3 and 4; unknown provider passes none).
4. A guard test file for the sharded repository's constructor, and manifest entries.

Size: about 12 files, 1,000 lines.
</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: Encina issue #3200, plan docs/plans/keyset-compound-pagination-implementation-plan-3200.md. The EF evaluator filters one keyset member today.
TASK: Implement compound and backward keyset paging in SpecificationEvaluator with unit, guard and integration tests and manifest entries.
KEY RULES: expression trees only (no raw SQL); reuse KeysetComparison; verify the composed backward query translates on each database, and if it does not, stop and report (that is the scenario of option B of Design Choice 2); follow ## Maintainer Decisions.
REFERENCE FILES: src/Encina.EntityFrameworkCore/Repository/SpecificationEvaluator.cs, Extensions/KeysetComparison.cs, Extensions/QueryableCursorExtensions.cs, tests/Encina.UnitTests/EntityFrameworkCore/Repository/SpecificationEvaluatorTests.cs.
```
</details>

### Phase 6: MongoDB (1 pull request)

<details>
<summary>Tasks</summary>

1. `Repository/SpecificationFilterBuilder.cs`: `AddKeysetFilter` uses `ResolveKeyset()` and `BuildCompoundKeysetFilter` (field names from the selectors, values converted to member types); `BuildSortDefinition` follows `SortsDescending`.
2. `Repository/SpecificationEvaluatorMongoDB.cs`: `ToListAsync` reverses a backward page after materialization; `FirstOrDefaultAsync` and `SingleOrDefaultAsync` apply the same rule; the `GetFindFluent` XML docs state that its rows arrive inverted for a backward page.
3. `Repository/FunctionalRepositoryMongoDB.cs` materializes specifications through the evaluator. `Sharding/FunctionalShardedRepositoryMongoDB.cs` already does (`EvaluateSpecificationAsync`); it changes only to pass the merger a `Guid` comparer for the representation its sharded test proves.
4. `Tenancy/TenantAwareFunctionalRepositoryMongoDB.cs`, `SoftDelete/SoftDeletableFunctionalRepositoryMongoDB.cs` and `UnitOfWork/UnitOfWorkRepositoryMongoDB.cs`: after #4830 and #4843 they apply filter (keyset included), sort, skip and limit; reverse a backward page there too, with the tenant or soft-delete condition kept.
5. Tests (no public signature changes, so the existing guard tests stay as they are):
   - `tests/Encina.UnitTests/MongoDB/Repository/SpecificationFilterBuilderTests.cs`
   - `tests/Encina.UnitTests/MongoDB/Repository/SpecificationEvaluatorMongoDBTests.cs` (new, reversal with a mocked collection)
   - `tests/Encina.IntegrationTests/Infrastructure/MongoDB/Repository/FunctionalRepositoryMongoDBIntegrationTests.cs` (repository and unit-of-work cases)
   - `tests/Encina.IntegrationTests/Infrastructure/MongoDB/Tenancy/TenantAwareRepositoryMongoDBIntegrationTests.cs` (two tenants, compound and backward)
   - `tests/Encina.IntegrationTests/Infrastructure/MongoDB/SoftDelete/SoftDeleteRepositoryMongoDBIntegrationTests.cs`
   - `tests/Encina.IntegrationTests/Sharding/MongoDB/ShardedRepositoryScatterGatherTests.cs` (`Guid` tie-breaker, walked both ways)
6. `.github/coverage-manifest/Encina.MongoDB.json`.

The 7 `src/Encina.MongoDB` files of tasks 1 to 4, these 6 test files and the manifest are 14 files, about 1,100 lines.
</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT: Encina issue #3200, plan docs/plans/keyset-compound-pagination-implementation-plan-3200.md. SpecificationFilterBuilder already has BuildCompoundKeysetFilter, unused by specifications.
TASK: Implement compound and backward keyset paging for specifications in Encina.MongoDB, with unit, guard and integration tests and manifest entries.
KEY RULES: reverse backward pages where rows are materialized; check that #4830 and #4843 are merged first; the tenant condition stays in every query and is tested on a real MongoDB; async only with CancellationToken; shared MongoDB collection fixture; follow ## Maintainer Decisions.
REFERENCE FILES: src/Encina.MongoDB/Repository/SpecificationFilterBuilder.cs, SpecificationEvaluatorMongoDB.cs, FunctionalRepositoryMongoDB.cs, Tenancy/TenantAwareFunctionalRepositoryMongoDB.cs, SoftDelete/SoftDeletableFunctionalRepositoryMongoDB.cs, UnitOfWork/UnitOfWorkRepositoryMongoDB.cs.
```
</details>

### Phase 7: Public method and cross-provider contract (1 pull request)

<details>
<summary>Tasks</summary>

1. `Specification.cs`: add the public builder method of the chosen option of Design Choice 1. For the recommendation: `protected void ApplyKeysetPagination(IReadOnlyList<object>? lastKeyValues, int take, CursorDirection direction = CursorDirection.Forward)`; `take <= 0` and an empty list throw at construction. For option B it takes the value object; for option C the selector list.
2. `PublicAPI.Unshipped.txt`, guard and unit tests.
3. `tests/Encina.ContractTests/Database/Repository/KeysetPaginationContractTests.cs`: all 8 implementations apply the same operators, ordering and rejections for compound and backward keysets.
4. Property test: walking forward then backward over generated rows with ties yields the same partition, each row exactly once (EF Core in-memory provider).
5. If the conformance suite of #3149 exists, add the cases there.
6. Changelog fragment `changelog.d/3200-compound-keyset.added.md`.

Size: about 9 files, 500 lines.
</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT: Encina issue #3200, plan docs/plans/keyset-compound-pagination-implementation-plan-3200.md. All 8 implementations already honour ResolveKeyset().
TASK: Expose the public method chosen in ## Maintainer Decisions entry 1, with guard, unit, contract and property tests, PublicAPI lines and the changelog fragment.
KEY RULES: never edit CHANGELOG.md; tests execute real implementations; XML docs say the last key column must be unique.
REFERENCE FILES: src/Encina.DomainModeling/Specification.cs, tests/Encina.ContractTests/Database/Repository/KeysetPaginationContractTests.cs.
```
</details>

### Phase 8: Migrate existing call sites (2 pull requests)

<details>
<summary>Tasks</summary>

Applies only to what Design Choice 1 replaces (options A and B). A declared identical sweep, no new logic.

1. Pull request 8a: unit, guard, property and contract test files that call the single-selector `ApplyKeysetPagination` (about 13 files).
2. Pull request 8b: integration tests, `RepositoryEntityKeysetSpec.cs`, `TenantTestEntitySpecifications.cs` and the EF evaluator benchmark (about 11 files).
3. Both list their files from `Grep` of `ApplyKeysetPagination\(|KeysetProperty|LastKeyValue` run on the day.
</details>

<details>
<summary>Prompt for AI Agents — Phase 8</summary>

```text
CONTEXT: Encina issue #3200, plan docs/plans/keyset-compound-pagination-implementation-plan-3200.md. The new public method exists next to the old one.
TASK: Move every caller to the new method in two sweep pull requests of at most 15 files each; declare each as a sweep with its file list.
KEY RULES: no behaviour change, no weakened assertion; if Design Choice 1 was answered C, this phase is empty.
REFERENCE FILES: the files found by searching for ApplyKeysetPagination, KeysetProperty and LastKeyValue.
```
</details>

### Phase 9: Remove the replaced members (1 pull request)

<details>
<summary>Tasks</summary>

1. Remove `KeysetProperty`, `LastKeyValue`, the single-selector method, `IsKeysetDescending` and the old branch of `ResolveKeyset()` (`ISpecification.cs`, `Specification.cs`, `QuerySpecificationKeysetExtensions.cs`, `PublicAPI.Unshipped.txt`).
2. Delete or rewrite the tests of the removed members; update the manifest.
3. Changelog fragment `changelog.d/3200-compound-keyset.changed.md`.

Size: about 8 files, 400 lines (mostly deletions).
</details>

<details>
<summary>Prompt for AI Agents — Phase 9</summary>

```text
CONTEXT: Encina issue #3200, plan docs/plans/keyset-compound-pagination-implementation-plan-3200.md. No caller uses the old members.
TASK: Delete them completely, with their PublicAPI lines and tests.
KEY RULES: no [Obsolete], no alias; targets never go down; the build must be warning free.
REFERENCE FILES: src/Encina.DomainModeling/ISpecification.cs, Specification.cs, QuerySpecificationKeysetExtensions.cs.
```
</details>

### Phase 10: Testing record, cross-cutting, observability and documentation (1 pull request)

<details>
<summary>Tasks</summary>

1. Cross-cutting: Validation and Multi-tenancy are covered in Phases 1 to 7 (see the matrix). Observability: no new span, metric, log or EventId; query execution is already traced by the repositories.
2. Justification files for load and benchmark tests (`tests/Encina.LoadTests/DomainModeling/KeysetPagination.md`, `tests/Encina.BenchmarkTests/DomainModeling/KeysetPagination.md`), with the PostgreSQL deep-page case named as the trigger to revisit Design Choice 3.
3. Documentation (through `docs-writer`): `docs/features/cursor-pagination.md` (specification keyset section), `src/Encina.DomainModeling/README.md`, a new ADR (next free number) recording the answers to Design Choices 1 to 3, `docs/INVENTORY.md` for the new file, `ROADMAP.md` if the milestone text mentions keyset paging.
4. Verification: `dotnet build Encina.slnx --configuration Release` with 0 warnings; the five coverage flags against the targets below.

Per-file targets (existing values are kept, never lowered):

| File | unit | guard | contract | property | integration | Justification |
|---|---|---|---|---|---|---|
| `DomainModeling/SpecificationKeyset.cs` (new) | 90 | 20 | 60 | 70 | 0 | Pure logic; guard reaches the constructor and index checks; contract tests land with the file in Phase 1; no database code |
| `DomainModeling/Sharding/ScatterGatherResultMerger.cs` | 85 | 20 | 0 | 0 | 40 | Unit drives ordering and trimming; guard the argument checks; the integration value is set by Phase 2, when the sharded database cases exist (Phase 1 sets only unit and guard) |
| `DomainModeling/QuerySpecificationKeysetExtensions.cs` | 90 | 3 | 88 | 84 | 0 | Existing targets kept |
| `DomainModeling/Specification.cs` | 83 | 14 | 0 | 74 | 0 | Existing targets kept |
| ADO SqlServer `SpecificationSqlBuilder.cs` | 69 | 17 | 0 | 0 | 68 | Existing targets kept |
| ADO PostgreSQL / MySQL builders | 62 / 63 | 18 / 18 | 0 | 0 | 66 / 67 | Existing targets kept |
| Dapper SqlServer / PostgreSQL / MySQL builders | 78 / 72 / 72 | 4 / 4 / 4 | 0 | 0 | 45 / 43 / 43 | Existing targets kept |
| Six `TenantAwareSpecificationSqlBuilder.cs` | 85 (Dapper SqlServer: 95) | 15 (Dapper SqlServer: 25) | 0 | 0 | 40 | Unit tests drive every overload; guard covers argument checks; the tenant repository database tests run the specification and plain statements |
| Six `SoftDeleteSpecificationSqlBuilder.cs` | 70 | 15 | 0 | 0 | 30 | The new unit test drives the overloads; guard tests already exist; no repository uses this builder, so database cases execute its SQL directly |
| `EF/SpecificationEvaluator.cs` | 70 | 7 | 0 | 0 | 49 | Existing targets kept |
| `EF/KeysetComparison.cs` | 93 | 95 | 0 | 0 | 75 | Existing targets kept |
| `MongoDB/SpecificationFilterBuilder.cs` | 75 | 20 | 0 | 0 | 31 | Existing targets kept |
| `MongoDB/SpecificationEvaluatorMongoDB.cs` | 40 | 20 | 0 | 0 | 55 | Reversal logic is reached by unit tests with a mocked collection and by the repository integration tests |
| `MongoDB/FunctionalRepositoryMongoDB.cs` | 60 | 8 | 0 | 0 | 37 | Existing targets kept |
| `ADO.SqlServer/Sharding/FunctionalShardedRepositoryADO.cs` | 0 | 5 | 0 | 0 | 30 | No manifest value today. The changed path opens a connection per shard, so the SQL Server sharded cases run it; guard reaches the constructor checks |
| `ADO.PostgreSQL/Sharding/FunctionalShardedRepositoryADO.cs` | 0 | 5 | 0 | 0 | 30 | No manifest value today. Same path, run by the PostgreSQL sharded cases; guard reaches the constructor checks |
| `ADO.MySQL/Sharding/FunctionalShardedRepositoryADO.cs` | 0 | 5 | 0 | 0 | 30 | No manifest value today. Same path, run by the MySQL sharded cases; guard reaches the constructor checks |
| `Dapper.SqlServer/Sharding/FunctionalShardedRepositoryDapper.cs` | 0 | 5 | 0 | 0 | 30 | No manifest value today. Run by the SQL Server sharded cases; guard reaches the constructor checks |
| `Dapper.PostgreSQL/Sharding/FunctionalShardedRepositoryDapper.cs` | 0 | 5 | 0 | 0 | 30 | No manifest value today. Run by the PostgreSQL sharded cases; guard reaches the constructor checks |
| `Dapper.MySQL/Sharding/FunctionalShardedRepositoryDapper.cs` | 0 | 5 | 0 | 0 | 30 | No manifest value today. Run by the MySQL sharded cases; its guard tests already exist |
| `EF/Sharding/FunctionalShardedRepositoryEF.cs` | 0 | 5 | 0 | 0 | 30 | No manifest value today. Run by the EF Core sharded cases; guard reaches the constructor checks |
| `MongoDB/Sharding/FunctionalShardedRepositoryMongoDB.cs` | 0 | 5 | 0 | 0 | 30 | No manifest value today. Run by the MongoDB scatter-gather cases; `ShardedRepositoryGuardTests` already constructs it |
| `MongoDB/TenantAwareFunctionalRepositoryMongoDB.cs` | 58 | 3 | 0 | 0 | 70 | Existing targets kept |
| `MongoDB/SoftDeletableFunctionalRepositoryMongoDB.cs` and `UnitOfWorkRepositoryMongoDB.cs` | 40 | 8 | 0 | 0 | 40 | Unit reaches the argument and error paths; the database cases run the specification paths |

A flag shown as 0 has no code reachable by that test kind in this change. Where a manifest already holds a higher value than this table, the manifest wins. These are per-file, per-flag targets (`AGENTS.md` section 9); they replace the single 85% figure of the issue's acceptance criteria.
</details>

<details>
<summary>Prompt for AI Agents — Phase 10</summary>

```text
CONTEXT: Encina issue #3200, plan docs/plans/keyset-compound-pagination-implementation-plan-3200.md. The feature is merged.
TASK: Write the justification files, the documentation and the ADR listed in Phase 10, and check the per-file targets against a coverage run.
KEY RULES: documentation goes through docs-writer; no hand-typed coverage figures; English only.
REFERENCE FILES: docs/features/cursor-pagination.md, src/Encina.DomainModeling/README.md, docs/architecture/adr/index.md.
```
</details>

---

## Research

### Relevant Standards & Specifications

| Source | Applies to | Notes |
|---|---|---|
| Row-value comparison, measured 2026-12-03 | Design Choice 3 | Accepted by PostgreSQL 17 and MySQL 9.1; rejected by SQL Server 2022 (`Msg 4145`) |
| #3154 / pull request #3181 | Direction of the keyset | Operator = greater when `Descending == Backward` |
| #3256 maintainer decision, 2026-11-05 | Rejections | Keyset needs an explicit ordering on its first key |
| ADR-001, ADR-006 | Errors | Repositories map `NotSupportedException` to `Left` |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|---|---|---|
| `QuerySpecificationKeysetExtensions` | `src/Encina.DomainModeling` | Becomes the compound resolver |
| `CursorDirection` | `src/Encina.DomainModeling/Pagination/CursorPaginationOptions.cs` | Paging direction |
| `SpecificationSqlBuilder<TEntity>` (6) | `src/Encina.{ADO,Dapper}.{SqlServer,PostgreSQL,MySQL}/Repository` | Predicate, ordering, derived table |
| `CursorPaginationHelper` (6) | `src/Encina.{ADO,Dapper}.*/Pagination` | Reference for the compound predicate and direction flip |
| `KeysetComparison` | `src/Encina.EntityFrameworkCore/Extensions` | String and `Guid` comparisons |
| `BuildCompoundKeysetFilter` | `src/Encina.MongoDB/Repository/SpecificationFilterBuilder.cs` | Compound filter |
| `KeysetPaginationContractTests` | `tests/Encina.ContractTests/Database/Repository` | Cross-provider contract |

### Event ID Allocation

| Package | Range | Notes |
|---|---|---|
| All affected packages | none | No log message is added, so no EventId range is registered |

### Estimated File Count

| Category | Files | Notes |
|---|---|---|
| Production code | about 33 | 18 SQL builder files, 2 EF Core, 6 MongoDB, 5 DomainModeling, plus the new model file |
| Tests | about 100 | Includes the call-site sweep and the tenant, soft-delete and sharded database tests |
| Manifests and PublicAPI | about 12 | One manifest per touched package |
| Documentation and changelog | about 8 | |

---

## Combined AI Agent Prompts

<details>
<summary>Combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina is a pre-1.0 .NET 10 / C# 14 library; breaking changes are expected. Specification keyset paging (issue #3200) supports one column, forward only. All 10 database providers share the specification abstractions in Encina.DomainModeling.
IMPLEMENTATION OVERVIEW: first, #4831, #4830, #4842 and #4843 merged and Design Choices 1, 7 and 10 answered; (1) normalized SpecificationKeyset<T>, ResolveKeyset() and the sharded merger; (2-4) SQL Server, PostgreSQL, MySQL builders for ADO.NET and Dapper, one pull request per package; (5) EF Core; (6) MongoDB; (7) public method and contract tests; (8) call-site sweep; (9) remove the replaced members; (10) documentation, ADR, justification files.
KEY PATTERNS: operator is greater-than when Descending == Backward; compound predicate (a op @a) OR (a = @a AND b op @b), parenthesized; a backward page is selected with the inverted order; unsupported shapes throw NotSupportedException that repositories return as Left; integration tests only through shared [Collection] fixtures; per-flag targets never go down. The maintainer's answers in ## Maintainer Decisions override every recommendation.
REFERENCE FILES: src/Encina.DomainModeling/{Specification.cs,ISpecification.cs,QuerySpecificationKeysetExtensions.cs}, src/Encina.ADO.SqlServer/Repository/SpecificationSqlBuilder.cs, src/Encina.EntityFrameworkCore/Repository/SpecificationEvaluator.cs, src/Encina.MongoDB/Repository/SpecificationFilterBuilder.cs, tests/Encina.ContractTests/Database/Repository/KeysetPaginationContractTests.cs, AGENTS.md sections 3, 5, 6, 9, 11.
```
</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|---|---|---|
| 1 | Caching | ❌ | Query shaping only; caching of results is unchanged |
| 2 | OpenTelemetry | ❌ | No new operation; repository and database instrumentation already covers the query |
| 3 | Structured Logging | ❌ | Rejections reach the caller as `Left`; nothing to log in the builders |
| 4 | Health Checks | ❌ | No new dependency |
| 5 | Validation | ✅ | Construction guards and the resolver's rejections (Phases 1 and 7) |
| 6 | Resilience | ❌ | No new external call |
| 7 | Distributed Locks | ❌ | Read-only, no shared state |
| 8 | Transactions | ❌ | One read query; transaction participation is unchanged |
| 9 | Idempotency | ❌ | Reads are idempotent |
| 10 | Multi-Tenancy | ✅ | The compound `OR` group must stay inside the tenant condition; real-database tenant tests on every provider (Phases 2 to 6), after #4842 and #4830 make tenant repositories apply ordering and paging |
| 11 | Module Isolation | ❌ | Specifications carry no module state; existing module filters are unchanged |
| 12 | Audit Trail | ❌ | No state change |

---

## Prerequisites & Dependencies

| Item | State | Relation |
|---|---|---|
| #3154 / #3201 / #3151 | closed | Direction rule, string and `Guid` keys, `ListAsync` applying specifications |
| #3256 (keyset without ordering) | open | The resolver enforces the same rule for the compound shape |
| #3255 (nested selectors map to the last member name) | open | A nested key column inherits the defect in SQL providers; fix first or document |
| #3253, #3288 (nullable keys) | open | Design Choice 7 |
| #3283 (`FirstOrDefaultAsync` ignores ordering) | open | Until fixed, a backward `FirstOrDefaultAsync` is not meaningful on those providers |
| #3150 (string semantics plan) | open | Edits the same builders; rebase |
| #3149 (conformance suite) | open | Receives the cases when it exists; not blocking |
| **#4831** (`ThenBy` and `ThenByDescending` interleaving is lost) | open | **Hard prerequisite of Phase 1**: for declared order A, B descending, C the columns would resolve as A, C, B and each cursor value would be compared with the wrong column, with no error when types match. Its issue covers the 8 query implementations only; `ScatterGatherResultMerger.ApplyOrdering` has the same defect and is fixed by Phase 1 task 4 of this plan, with its regression case in task 6; the merger is to be added to the scope of #4831 (Next Steps) |
| **#4842** (tenant-aware ADO.NET and Dapper repositories drop ordering, keyset and limit) | open | **Hard prerequisite**: they bind the `Specification<T>` overload, so every tenant row comes back. The fix adds real-database tenant tests on the six providers |
| **#4830** (MongoDB tenant-aware and soft-delete repositories) | open | **Hard prerequisite**: they build only `BuildFilter(Specification<T>)`, which also drops the keyset filter; the fix must apply keyset filter, sort, skip and limit (the issue text names ordering and paging) with real-database tenant tests |
| **#4843** (MongoDB unit-of-work repository) | open | **Hard prerequisite**: same defect and same condition as #4830 |
| #4829 (EF Core composite cursor pagination, backward) | open | A separate API; not a prerequisite |

## Next Steps

1. Adversarial review of the Settled and Trivial choices (4, 5, 6, 8, 9).
2. The maintainer answers Design Choices 1, 2, 3, 7 and 10 when work on #3200 starts.
3. Add `ScatterGatherResultMerger.ApplyOrdering` to the scope of #4831; fix #4831, #4842, #4830 and #4843.
4. Create one sub-issue per pull request of Phases 1 to 10 (`AGENTS.md` section 11) and brief Phase 1.

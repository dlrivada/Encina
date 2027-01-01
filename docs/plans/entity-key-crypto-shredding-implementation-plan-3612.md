# Implementation Plan: per-entity encryption keys and crypto-shredding for relational and document entities

> **Issue**: [#3612](https://github.com/dlrivada/Encina/issues/3612) - [FEATURE] Per-entity encryption keys and crypto-shredding for relational and document entities
> **Type**: Feature
> **Complexity**: Very high (database feature on 10 providers, key lifecycle, 14 pull requests)
> **Estimated Scope**: ~1,800-2,400 lines of production code, ~3,500-4,500 lines of tests

---

## Summary

Give relational and document applications a key per erasable scope. Data protected under that key becomes unreadable when the key is destroyed, which is what `Encina.Marten.GDPR` already does for event data.

Facts checked on `origin/main` (`736681995`):

- Crypto-shredding exists only in `Encina.Marten.GDPR` (`ISubjectKeyProvider`, `[CryptoShredded]`, `PostgreSqlSubjectKeyProvider` with a forgotten marker). There is no `IEntityKeyStore`.
- Column encryption (`IKeyWrapper`, wrapped data keys on 10 providers) is planned, not built: [the #1250 plan](column-encryption-implementation-plan-1250.md). Its wrapped keys are per tenant and are never deleted by its service.
- No database provider package references `Encina.Security.Encryption`.
- `ILegalHoldService.HasActiveHoldsAsync` takes an entity id only.
- EF Core MySQL integration tests are skipped because Pomelo does not support EF Core 10 (#2086).

**Standards**: SPEC-002 REQ-006, REQ-061, REQ-062 (AC-006, AC-043, AC-044); GDPR Art. 17 and Art. 32; NIST SP 800-88 (cryptographic erase).

**Affected packages**: `Encina.Security.Encryption` (contracts, service, protector), the 8 database provider packages (ADO.NET 3, Dapper 3, EF Core, MongoDB), `Encina.Compliance.Retention` (hold guard), `Encina` (EventId range).

**Provider category**: Database, all 10 providers.

---

## Design Choices

<details>
<summary><strong>1. What one key covers (Dilemma D1)</strong></summary>

A key per data subject **without** category is not an option: SPEC-002 REQ-006 requires scoping per subject and category.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One key per entity row** | Erases exactly one record | Very many keys; erasing a subject means finding all their rows |
| **B) One key per data subject and data category** | Few keys; one destruction erases a category of a subject | One row of the category cannot be shredded alone |
| **C) A neutral scope `(tenant, type, id, category)`; the application chooses what type and id mean** | Serves both uses with one store and schema | Two usage styles to document and test; category is mandatory even for row keys |

### Chosen Option: **C - neutral scope** (recommended, pending the maintainer)

### Rationale

A wins when erasure is per record; B wins for Art. 17 requests; C wins when one application needs both. The signatures below assume C.

- Class: Dilemma

</details>

<details>
<summary><strong>2. Where wrapped keys live, given backups (Dilemma D2)</strong></summary>

The issue asks for destruction in the same transaction as the retention record. Retention records are event-sourced on Marten (PostgreSQL), so no option gives that transaction for the other databases; this changes the issue's row, whatever is chosen.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A table in the application database** | Simple; one connection | A restored backup contains the data and the wrapped key, and the KMS still unwraps it: shredding does not reach backups |
| **B) The store takes its own connection, normally a separate database with short backup retention; sharing the application connection works, and the guide states what that costs** | The issue's motivation (backups, replicas) can be met | A second database to run; no shared transaction |
| **C) One key per scope inside the KMS or secrets manager** | Destruction is outside any database backup | Cost and quotas per key; no database provider code, so a different feature |

### Chosen Option: **B - own connection** (recommended, pending the maintainer)

### Rationale

A wins for deployments whose backups expire quickly. B wins when backups are kept longer than the erasure deadline. C wins for a few high-value scopes. Under every option the guide states what a restore brings back.

- Class: Dilemma

</details>

<details>
<summary><strong>3. Package placement (Dilemma D3)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Encina.Security.Encryption`, folder `EntityKeys/`** | Reuses the wrapper and cipher of #1250 | Provider packages reference a security package (also #1250's pending choice 10) |
| **B) New `Encina.Security.CryptoShredding`** | Opt-in dependency | A further package and further provider satellites or references |
| **C) `Encina.Compliance.GDPR`** | Next to erasure | Pulls the compliance stack into every provider that stores keys |

### Chosen Option: **A - `Encina.Security.Encryption`** (recommended, pending the maintainer)

### Rationale

A wins while the key work shares `IKeyWrapper`. B wins if encryption without shredding must stay small.

- Class: Dilemma

</details>

<details>
<summary><strong>4. Own store contract or an extension of the #1250 store (Dilemma D4)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `IEntityKeyStore` with its own `EntityKeys` table** | Destroy is part of the contract; column keys keep their never-delete rule | Ten more stores |
| **B) Add a scope and a delete to #1250's `IWrappedKeyStore`** | One table and store per provider | Two lifecycles in one contract; a wrong delete destroys a tenant's column key |

### Chosen Option: **A - own contract** (recommended, pending the maintainer)

### Rationale

A wins on safety. B wins if the number of provider stores matters more.

- Class: Dilemma

</details>

<details>
<summary><strong>5. A new key for a scope already destroyed (Dilemma D5)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Refused for ever: the destroyed row stays as a tombstone** | An erased scope cannot silently come back; same as Marten's forgotten marker | A returning data subject needs a new scope id |
| **B) A later request creates a new key** | Re-registration works | Data written after erasure under the same id looks like a failed erasure |
| **C) As A, and erasing all categories of a scope id also refuses any new category for it** | A fully erased subject cannot reappear through a new category | A second kind of tombstone to store and check |

### Chosen Option: **A - tombstone** (recommended, pending the maintainer)

### Rationale

A wins for erasure evidence per category. B wins when ids are natural keys that must be reused. C wins when erasing a subject must be final; under A a new category of an erased id can still be created.

- Class: Dilemma

</details>

<details>
<summary><strong>6. Rotation (Dilemma D6)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Re-wrap only (new key-encryption key, same data key; the store lists the keys of a KEK and the service re-wraps them in batches); one row per scope** | No data re-encryption; the unique key makes create and destroy race-free | A leaked data key cannot be replaced |
| **B) Versioned data keys per scope** | A scope key can be replaced | A rotation racing a destruction can leave a live version; needs locking |

### Chosen Option: **A - re-wrap only** (recommended, pending the maintainer)

### Rationale

A wins while the exposure to manage is the wrapping key. B wins where policy requires data-key rotation.

- Class: Dilemma

</details>

<details>
<summary><strong>7. How the hold and retention-floor check is plugged in (Dilemma D7)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A port `IKeyShredGuard` in `Encina.Security.Encryption`: each guard names the question it answers (legal hold, retention floor, blocking) and returns allow, refuse or unknown; every question needs a guard and every guard of it must allow; `Encina.Compliance.Retention` ships the legal-hold guard, which answers unknown unless the application maps the scope to entity ids; a refusal is `entitykeys.destroy_blocked` (`Conflict`)** | Relational apps need Marten only if they use that guard; application guards compose; a partial guard cannot satisfy the gate | The application must supply the floor and blocking answers until #1187 and #1189 offer them, and the scope mapping |
| **B) `Encina.Security.Encryption` calls the Retention module directly** | No port | Every user takes Retention and Marten |
| **C) As A, but the refusal is `Forbidden`** | Reads as a denial (ADR-062 R6) | Clients cannot tell it from a permission problem |

### Chosen Option: **A - guard port, `Conflict`** (recommended, pending the maintainer)

### Rationale

A wins for pay-for-what-you-use; the state of the data, not the caller, blocks the operation. C wins if the maintainer treats a hold as a denial.

- Class: Dilemma

</details>

<details>
<summary><strong>8. How entity data gets encrypted under its key (Dilemma D8)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) An explicit `IEntityDataProtector` the application calls (protect and unprotect bytes for a scope and field)** | Works identically on 10 providers; the row's scope is explicit | The application writes the calls |
| **B) Transparent per provider through an attribute, extending #1250's hooks** | No application code | #1250's converters see a value, not its row, so each provider needs a second entity-level hook; far larger |

### Chosen Option: **A - explicit protector** (recommended, pending the maintainer)

### Rationale

A wins for a first delivery. B wins if the maintainer requires parity of experience with `[EncryptedField]`; the issue asks for integration with those converters, so B (or a later phase of this plan) is a real choice. B changes the phases: re-plan.

- Class: Dilemma

</details>

<details>
<summary><strong>9. What reading shredded data returns (Dilemma D9)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Left(entitykeys.destroyed)` (`Conflict`)** | The caller cannot mistake erasure for a value | Callers must handle it per field |
| **B) A configured placeholder, as Marten's `AnonymizedPlaceholder`** | Screens keep working | A placeholder can be written back as data |
| **C) `None` or null** | Simple | Indistinguishable from "never set" |

### Chosen Option: **A - `Left`** (recommended, pending the maintainer)

### Rationale

A wins with an explicit protector (D8 A). B wins for transparent reads.

- Class: Dilemma

</details>

<details>
<summary><strong>10. Auditing a destruction (Dilemma D10)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Write the intent to `IOperationAuditStore` first and refuse if that write fails or no store is registered; then destroy; then write the outcome** | No irreversible act without evidence | Two entries; `Security.Encryption` references `Security.Audit` |
| **B) Destroy, then audit; a failed audit write returns `Left` and a retry writes it; no registered store fails at startup** | One entry | A window with a destroyed key and no evidence |
| **C) Only a notification the application audits** | No dependency | Nothing is recorded by default |

### Chosen Option: **A - intent first** (recommended, pending the maintainer)

### Rationale

A wins because destruction cannot be undone. B wins if the audit store must never block erasure deadlines.

- Class: Dilemma

</details>

<details>
<summary><strong>11. Relationship with Marten subject keys (Dilemma D11)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Separate hierarchies; an erasure calls both** | No change to `ISubjectKeyProvider`; #1191 proceeds alone | Two destructions that can partly fail |
| **B) One subject key for events and rows (an adapter between the two ports)** | One destruction | Couples relational apps to Marten's key format, tenancy and version model |

### Chosen Option: **A - separate** (recommended, pending the maintainer)

### Rationale

A wins while the two data sets are erased by different strategies. B wins when one act must erase both. The #1250 plan also states subject keys are a separate hierarchy.

- Class: Dilemma

</details>

<details>
<summary><strong>12. Enforcing that immutable records share no key with erasable data (Dilemma D12)</strong></summary>

REQ-006 requires the enforcement; the choice is the mechanism.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The key row records `IsImmutable` at creation; a use with the other kind is `entitykeys.immutable_conflict` (`Conflict`, ADR-062 R2) and destroying an immutable key is refused** | Checked at run time with one column | The caller must pass the flag |
| **B) Categories are declared in options as immutable or erasable** | Central and visible at startup | Categories must be known at startup |

### Chosen Option: **A - recorded on the key** (recommended, pending the maintainer)

### Rationale

A wins with free-form categories. B wins when categories are a fixed list.

- Class: Dilemma

</details>

<details>
<summary><strong>13. Key-encryption key and ciphertext format (Dilemma D13)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The tenant's KEK of #1250 (`KekIdTemplate`); random 96-bit nonce per value; header with format version** | One KMS key per tenant; simple format | Bounded number of encryptions per data key |
| **B) As A with an HKDF subkey per value, as #1250 recommends for column keys** | No practical usage limit | More bytes and work per value |
| **C) A dedicated KEK for entity keys** | Separate access policy | A second KMS key per tenant |

### Chosen Option: **A - tenant KEK, random nonce** (recommended, pending the maintainer)

### Rationale

A wins because one scope encrypts few values. B wins for scopes with very many writes. C wins when different operators manage the two.

- Class: Dilemma

</details>

<details>
<summary><strong>14. Keys at rest, wrapped</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Stored keys are always wrapped through a pluggable key wrapper; AES-256-GCM from the .NET BCL protects data** | Meets REQ-006; matches column encryption | A wrapper is required to run |
| **B) Plain keys in the table** | No KMS | Fails AC-006 |

### Chosen Option: **A**

### Rationale

AC-006 states stored keys unwrap only through the wrapper; the algorithm follows the decision already recorded on #1250.

- Class: Settled
- Settled by: SPEC-002 REQ-006 and AC-006; #1250 (settled by elimination, 2026-10-17: AES-GCM, KMS-wrapped keys)

</details>

<details>
<summary><strong>15. Durable store outside development</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Outside Development, a host with only the in-memory store never runs silently: startup fails (choice 20 decides whether a logged opt-out exists); a database store replaces the in-memory default in any registration order without replacing the application's own** | Meets AC-006 | A check this feature carries until #2382 offers a shared one |
| **B) Wait for #2382** | One shared mechanism | AC-006 unmet when this ships |

### Chosen Option: **A**

### Rationale

An in-memory key store loses every key on restart, which silently destroys data.

- Class: Settled
- Settled by: SPEC-002 REQ-006 and AC-006; AGENTS.md section 3 (registration completeness)

</details>

<details>
<summary><strong>16. Tenant isolation</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The tenant is part of a key's identity; with tenancy on, the service and the protector refuse a missing tenant (`entitykeys.tenant_required`, `InvalidRequest`) and a scope whose tenant differs from the request tenant (`entitykeys.tenant_mismatch`, `Forbidden`, ADR-062 R6); with tenancy off a fixed default tenant applies; two distinct scopes never resolve to one key** | One tenant cannot read, use or destroy another's key | Cross-tenant operator tasks need that tenant's context |
| **B) Trust the tenant id the caller puts in the scope, or share keys across tenants** | Simpler | A request of tenant A can destroy tenant B's key |

### Chosen Option: **A**

### Rationale

One tenant's key must never decrypt or destroy another's. The value of the default tenant (choice 22) and the way identity stays injective in each database (choice 23) are separate choices.

- Class: Settled
- Settled by: SPEC-002 REQ-061 and AC-043; AGENTS.md section 3 (gates fail closed); ADR-062 R6

</details>

<details>
<summary><strong>17. Refusal, failure and caching rules of destruction</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Destroy proceeds only when three questions are each answered positively: no legal hold covers the data, no retention floor covers it, and blocking has run (or is stated not to apply). An unknown answer, a refusal or a failed lookup refuses, and a question nobody answers never silently allows (choice 21 decides only whether an explicit, logged opt-out exists for it); one positive answer never stands for another question. A `Left` is never reported as success; destroying twice succeeds; unwrapped keys are not kept beyond the request** | Fails closed; no instance keeps a destroyed key alive | Destruction needs three answers; a KMS call per request that uses a key |
| **B) Allow when some question has no answer, or cache keys** | Less setup, fewer calls | Shreds held, protected or unblocked data, or reads shredded data |

### Chosen Option: **A**

### Rationale

REQ-006 refuses shredding under a floor or a hold and makes shredding the final step after blocking; destruction cannot be undone, so an unknown answer is a refusal. The issue forbids caching keys beyond a request and asks for idempotent destruction.

- Class: Settled
- Settled by: SPEC-002 REQ-006 and AC-006; AGENTS.md section 3 (fail closed, errors never swallowed); #3612 (cross-cutting rows 1 and 9)

</details>

<details>
<summary><strong>18. How a scope appears in telemetry (Dilemma D18)</strong></summary>

Under every option: no key material and no direct identifier of a data subject (SPEC-002 REQ-062, AC-044); the tenant is an attribute and a tag only when tenancy is on (ADR-054). The issue's logging row asks for the entity id, which REQ-062 allows only pseudonymized or omitted.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Omit the scope id: scope type, category, outcome and error code** | Nothing to protect or rotate | One destruction cannot be found in logs (the audit trail does that) |
| **B) A keyed pseudonym of the scope id** | Meets the intent of the issue's row; one destruction can be traced | A pseudonym key to manage; still personal data under GDPR |

### Chosen Option: **A - omit** (recommended, pending the maintainer)

### Rationale

A wins while the audit trail answers "which one". B wins when operators must correlate logs without audit access.

- Class: Dilemma

</details>

<details>
<summary><strong>19. Providers and store names</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Whatever persists scope keys in a database covers all 10 providers and is named `{Pattern}Store{Provider}`** | Complies | Eight packages change |
| **B) A subset first** | Smaller | Breaks provider coherence |

### Chosen Option: **A**

### Rationale

Database features cover the 10 providers with the naming rule.

- Class: Settled
- Settled by: AGENTS.md sections 4 and 5

</details>

<details>
<summary><strong>20. An opt-out for the in-memory store outside Development (Dilemma D20)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) An explicit option `AllowInMemoryStore`, logged at every start** | AC-006 names this form; usable in disposable environments | A production host can lose every key by configuration |
| **B) No opt-out: only Development runs the in-memory store** | Cannot be misconfigured | Test and staging hosts need a database |

### Chosen Option: **A - logged opt-out** (recommended, pending the maintainer)

### Rationale

A wins for throwaway environments that are not named Development. B wins when losing keys is never acceptable.

- Class: Dilemma

</details>

<details>
<summary><strong>21. An opt-out for unanswered destruction questions (Dilemma D21)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) None: an application with no holds, floors or blocking registers its own guard that answers each question** | The statement "nothing applies" is code that can be reviewed and tested | More setup before the first destruction |
| **B) An explicit option `AllowDestroyWithoutGuard`, logged at every use, that covers only questions with no registered guard** | One line for applications with no such obligations | A configuration slip destroys held data for good |

### Chosen Option: **A - no opt-out** (recommended, pending the maintainer)

### Rationale

A wins because destruction is irreversible. B wins for small applications outside any retention duty. Under either, a refusal or an unknown answer from a registered guard still refuses.

- Class: Dilemma

</details>

<details>
<summary><strong>22. The default tenant when tenancy is off (Dilemma D22)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The reserved id `default`, rejected as a real tenant id** | No null in a unique key; matches the recommendation of #1257's plan and #1250's `DefaultTenantId` | `default` stays in existing keys if tenancy is turned on later |
| **B) An empty or null sentinel, as the #1189 plan uses** | No reserved name | Null handling in unique keys differs per database |

### Chosen Option: **A - `default`** (recommended, pending the maintainer)

### Rationale

A wins for keyed tables. B wins if the maintainer aligns every compliance store on null.

- Class: Dilemma

</details>

<details>
<summary><strong>23. Keeping scope identity injective in each database (Dilemma D23)</strong></summary>

SQL Server and MySQL compare case-insensitively by default, and SQL Server ignores trailing spaces.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Separate columns with a binary collation; values with leading or trailing white space are rejected** | Readable rows | Per-database collation in the scripts |
| **B) Store each part encoded (base64 of its UTF-8 bytes in a binary-comparable column)** | No collation or trimming rules | Unreadable rows; longer index keys |

### Chosen Option: **A - collation and validation** (recommended, pending the maintainer)

### Rationale

A wins for operability. B wins if values must be accepted exactly as given, spaces included. Under both, the ciphertext's AAD is the length-prefixed scope and field.

- Class: Dilemma

</details>

<details>
<summary><strong>24. Destructions undone by restoring the key database (Dilemma D24)</strong></summary>

A restore brings back destroyed keys and removes their tombstones.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A reconciliation operation that re-applies every destruction recorded in the audit trail since the backup, run before the application serves requests** | Uses the evidence that already exists; testable | The audit store must be backed up separately and keep destruction entries longer than any key backup |
| **B) A separate append-only destruction ledger outside the key database** | Independent of audit retention | Another store to provide and back up |
| **C) Document the risk only** | No code | Erased data silently becomes readable after a restore |

### Chosen Option: **B - a separate append-only erasure ledger outside the key database** (decided by the maintainer, 2026-12-24, on #5534 and #1191)

### Rationale

B does not depend on how long the audit trail is kept. The ledger holds only the identity of each destroyed key (purpose, tenant, key id, time), never data. After a restore the application compares it with the stored keys and destroys again those that must not exist. Re-applying a destruction restores a state that was already approved.

The ledger is shared with the subject keys of `Encina.Marten.GDPR` (#1191) and is tracked in #5809 (sub-issue of #3612). Where it is stored and when reconciliation runs are still open there (#5809, choice 5).

- Class: Dilemma (decided)

</details>

<details>
<summary><strong>25. What identifies the scope in a destruction audit entry (Dilemma D25)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Tenant, scope type, scope id and category (`EntityType`, `EntityId`, metadata), actor, time and outcome** | Reconciliation and accountability read it directly | The trail holds the identifier of an erased subject |
| **B) The same with a keyed pseudonym of the scope id** | No identifier retained | Reconciliation must compute the pseudonym of every key; the pseudonym key must outlive the trail |

### Chosen Option: **A - the scope itself** (recommended, pending the maintainer)

### Rationale

A wins where the controller must show which erasure happened. B wins where the trail must not name erased subjects.

- Class: Dilemma

</details>

---

## Implementation Phases

Written for the recommended options. One pull request per numbered PR, each building and testing alone, at most 15 files and 1,500 lines. A different answer to D1, D3, D4, D8 or D21 changes the file lists: re-plan. D24 was decided as B on 2026-12-24, so re-check the Phase 4 file list against #5809.

Core contract (assumes D1 C, D4 A, D6 A):

```csharp
public sealed record EntityKeyScope(string TenantId, string ScopeType, string ScopeId, string Category);

public interface IEntityKeyStore
{
    // Returns the stored row: the new one, or the existing one when the unique key is already taken.
    ValueTask<Either<EncinaError, EntityKeyRecord>> TryAddAsync(EntityKeyRecord record, CancellationToken cancellationToken = default);
    ValueTask<Either<EncinaError, Option<EntityKeyRecord>>> FindAsync(EntityKeyScope scope, CancellationToken cancellationToken = default);
    // Sets the wrapped key to null and DestroyedAtUtc; inserts a tombstone when no row exists.
    ValueTask<Either<EncinaError, EntityKeyDestruction>> DestroyAsync(EntityKeyScope scope, DateTimeOffset destroyedAtUtc, CancellationToken cancellationToken = default);
    // Updates only a row that is not destroyed; false otherwise.
    ValueTask<Either<EncinaError, bool>> ReplaceWrapAsync(EntityKeyScope scope, WrappedKey wrapped, CancellationToken cancellationToken = default);
    // Every category of one scope id, destroyed rows included.
    ValueTask<Either<EncinaError, IReadOnlyList<EntityKeyRecord>>> ListByScopeIdAsync(string tenantId, string scopeType, string scopeId, CancellationToken cancellationToken = default);
    // Live rows of one tenant still wrapped under a key-encryption key, for re-wrapping in batches.
    ValueTask<Either<EncinaError, IReadOnlyList<EntityKeyRecord>>> ListByKekAsync(string tenantId, string kekId, int maxCount, CancellationToken cancellationToken = default);
}

public enum ShredConcern { LegalHold, RetentionFloor, Blocking }

public enum ShredVerdict { Unknown = 0, Allow = 1, Refuse = 2 }

public interface IKeyShredGuard
{
    ShredConcern Concern { get; }
    ValueTask<Either<EncinaError, ShredVerdict>> EvaluateAsync(EntityKeyScope scope, CancellationToken cancellationToken = default);
}
```

Gate rule: for each of the three concerns at least one guard is registered and every guard of that concern returns `Allow`. Anything else, a `Left` included, refuses before any destruction.

`WrappedKey` is the type of #1250 (its pull request 1). Its wrap and unwrap calls pass the bound `KeyWrapContext` (purpose, tenant, key id) of the #1250 plan, decided on 2026-12-24.

Error codes (ADR-062, category set where the error is created):

| Code | Category | Rule |
|------|----------|------|
| `entitykeys.destroyed` | `Conflict` | Same as `CryptoShreddingErrors.SubjectForgotten` |
| `entitykeys.not_found` | `Internal` | R1: a key entry |
| `entitykeys.tenant_required` | `InvalidRequest` | R3 |
| `entitykeys.tenant_mismatch` | `Forbidden` | R6 |
| `entitykeys.scope_invalid` | `Validation` | R3 |
| `entitykeys.destroy_blocked` | `Conflict` | D7 |
| `entitykeys.immutable_conflict` | `Conflict` | R2, D12 |
| `entitykeys.store_failed`, `entitykeys.unwrap_failed`, `entitykeys.decrypt_failed` | `Internal` | R4 |

### Phase 1: Contracts and in-memory store (PR 1, 14 files)

<details>
<summary><strong>Tasks</strong></summary>

1. In `src/Encina.Security.Encryption/EntityKeys/`: `EntityKeyScope.cs` (with validation: non-empty, maximum lengths 128/128/256/128, no leading or trailing white space), `EntityKeyRecord.cs` and `EntityKeyDestruction`, `IEntityKeyStore.cs`, `EntityKeyErrors.cs`, `InMemoryEntityKeyStore.cs`.
2. `PublicAPI.Unshipped.txt`, manifest.
3. `tests/Encina.TestInfrastructure`: `EntityKeys/EntityKeyStoreScenarios.cs` (one set of scenarios for every store: concurrent first create returns one key, destroy twice, destroy before create, create after destroy refused, two tenants, ids differing only in case, time round-trip at millisecond precision) and its project reference.
4. Tests: `EntityKeyScopeTests.cs`, `InMemoryEntityKeyStoreTests.cs` (unit), `EntityKeyScopePropertyTests.cs` (property: accepted values round-trip, rejected shapes are always rejected, two different scopes are never equal), `EntityKeyGuardTests.cs` (guard), `EntityKeyStoreContractTests.cs` (contract, runs the scenarios).

The scenarios also include two categories of one scope id (destroying one leaves the other readable, AC-006), listing by scope id and listing by KEK. The scenario for a time round-trip allows each store's precision (MongoDB keeps milliseconds).

The issue asks for the store contract on the 10 providers. The contract flag runs without databases, so it covers the in-memory store; the same scenario class runs on the 10 providers in the integration tests (Phases 5 to 8), which is the substitution.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Issue #3612. Dilemmas D1-D13, D18, D20-D23 and D25 must be answered first (D24 is decided: B); #1250 pull request 1 (IKeyWrapper, WrappedKey) must be on main.
TASK: Execute the Phase 1 "Tasks" list with the contract shown above.
KEY RULES: Either everywhere; separate scope fields, never a joined string; TimeProvider; guard tests in Encina.GuardTests; CRAP <= 10.
REFERENCE FILES: docs/plans/column-encryption-implementation-plan-1250.md, src/Encina.Marten.GDPR/Abstractions/ISubjectKeyProvider.cs
```

</details>

### Phase 2: Key service, destruction gate, telemetry and EventIds (PR 2, 14 files)

<details>
<summary><strong>Tasks</strong></summary>

1. `IEntityKeyService.cs`, `EntityKeyService.cs`: `GetOrCreateAsync(scope, isImmutable)`, `GetAsync(scope)`, `DestroyAsync(scope)`, `DestroyScopeIdAsync(tenantId, scopeType, scopeId)` (every category, each through the gate; a partial result is a `Left`), `RewrapAsync(tenantId, oldKekId, newKekId, batchSize)` over `ListByKekAsync` and `ReplaceWrapAsync`; generates 256-bit keys, wraps with `IKeyWrapper`, returns key bytes the caller zeroes. Every method first applies choice 16: tenant from `IRequestContextAccessor` and `MultiTenancyMarker`, missing or different tenant refused.
2. `IKeyShredGuard.cs` with `ShredConcern` and `ShredVerdict` as above; the service applies the gate rule before any destruction.
3. `Diagnostics/EntityKeyLog.cs`: 53200 created, 53201 destroyed, 53202 destroy refused by a guard, 53203 destroy unanswered (missing guard or unknown), 53204 destroy failed, 53205 destroyed key used, 53206 unwrap failed, 53207 immutable conflict, 53208 tenant mismatch, 53209 re-wrap batch completed.
4. `Diagnostics/EntityKeyDiagnostics.cs`: activity `encina.keys.destroy`, counters `encina.keys.destroyed` and `encina.keys.refused`, emitted by the service; tags per D18.
5. `src/Encina/Diagnostics/EventIdRanges.cs`: `SecurityEntityKeys = (53200, 53249)`; core `PublicAPI.Unshipped.txt`; `docs/engineering/eventid-block-registry.md` (new row, and check the "Current block of each area" table, which `EventIdRegistryAgreementTests` parses); `EncinaEventIdAllocationTests.cs`.
6. Package `PublicAPI.Unshipped.txt`, manifest.
7. Tests: `EntityKeyServiceTests.cs` (unit: gate rule with each concern missing, unknown, refusing and failing; tenant mismatch for every method; re-wrap), `EntityKeyTelemetryTests.cs` (AC-044: an in-memory exporter shows the activity and counters with the tenant attribute and no scope id or key material), additions to the guard tests.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Contracts exist (PR 1). A local key wrapper from #1250 pull request 4 is needed for development use.
TASK: Execute the Phase 2 "Tasks" list.
KEY RULES: register the range before using an id; fail closed on a missing or different tenant and on any concern without an Allow; never log scope ids or key bytes; no key cache.
REFERENCE FILES: src/Encina.Marten.GDPR/CryptoShreddingErrors.cs, src/Encina/Diagnostics/EventIdRanges.cs, tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs
```

</details>

### Phase 3: Data protector (PR 3, 8 files)

<details>
<summary><strong>Tasks</strong></summary>

1. `IEntityDataProtector.cs`, `EntityDataProtector.cs`: `ProtectAsync(ReadOnlyMemory<byte> plaintext, EntityKeyScope scope, string field)` and `UnprotectAsync`; format of D13; AAD = length-prefixed scope and field (D23). The protector goes through the key service, so a scope of another tenant is refused before any byte is read or written.
2. `PublicAPI.Unshipped.txt`, manifest.
3. Tests: unit (including the tenant mismatch refusal), guard, property (round-trip; after destroy no ciphertext of the scope decrypts; a changed scope or field fails), `tests/Encina.BenchmarkTests/.../EntityDataProtectorBenchmarks.cs`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: The key service exists.
TASK: Execute the Phase 3 "Tasks" list.
KEY RULES: AesGcm from the BCL; zero key buffers after use; Left, never exceptions, for expected failures; BenchmarkSwitcher.
REFERENCE FILES: src/Encina.Security.Encryption/Algorithms/AesGcmFieldEncryptor.cs
```

</details>

### Phase 4: Registration, startup checks, health, audit and reconciliation (PR 4, 15 files)

<details>
<summary><strong>Tasks</strong></summary>

1. `ServiceCollectionExtensions.cs`: `AddEncinaEntityKeys(Action<EntityKeyOptions>?)`; `EntityKeyOptions.cs` (`AllowInMemoryStore`, D20; false by default, logged when used).
2. `EntityKeyStoreRegistration.cs`: public `IsInMemoryDefault` and `RemoveInMemoryDefault`, as `OperationAuditStoreRegistration`, so a provider replaces the in-memory default in any order and never the application's own store.
3. `EntityKeyStartupValidator.cs` (choice 15): also fails when no `IKeyWrapper` is registered, or no `IOperationAuditStore` (D10). `Health/EntityKeyStoreHealthCheck.cs` (a `FindAsync` of a reserved probe scope).
4. `IEntityKeyService.cs`, `EntityKeyService.cs`: audit as D10 with the entry content of D25; `ReconcileDestructionsAsync(DateTimeOffset since)` (D24) reads the erasure ledger of #5809, not the audit entries, and destroys again, idempotently. The ledger's storage location and the reconciliation trigger are open in #5809 (choice 5). Reference `Encina.Security.Audit`. `EntityKeyLog.cs`: 53210 in-memory opt-out, 53211 destruction re-applied.
5. `PublicAPI.Unshipped.txt`, manifest.
6. Tests: DI test with `ValidateOnBuild` and `ValidateScopes` (both registration orders with a stand-in database store; missing wrapper and missing audit store fail), `EntityKeyStartupAndHealthTests.cs`, `EntityKeyAuditAndReconciliationTests.cs` (audit failure refuses destruction; a restored key is destroyed again), guard additions.

If a sixteenth file appears, reconciliation and its test move to their own pull request.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: Service and protector exist.
TASK: Execute the Phase 4 "Tasks" list.
KEY RULES: a database store wins over the in-memory default in any order without replacing the application's own; audit before destroy; resolve scoped stores in a scope.
REFERENCE FILES: src/Encina.Security.Audit/OperationAuditStoreRegistration.cs, src/Encina.Security.Audit/AuditPipelineBehavior.cs
```

</details>

### Phase 5: ADO.NET stores (PRs 5, 6, 7: SqlServer, PostgreSQL, MySQL; about 11 files each)

<details>
<summary><strong>Tasks</strong></summary>

1. `EntityKeys/EntityKeyStoreADO.cs`; script `Scripts/0NN_CreateEntityKeysTable.sql` (next free number) and `000_CreateAllTables.sql`; unique key on the four scope columns.
2. Registration `AddEncinaEntityKeyStoreADO...` with its own connection factory (D2): calls `EntityKeyStoreRegistration.RemoveInMemoryDefault`, then `TryAdd`; the package references `Encina.Security.Encryption`.
3. `PublicAPI.Unshipped.txt`, manifest.
4. Integration test in the `ADO-<Database>` collection running `EntityKeyStoreScenarios`, with `ClearAllDataAsync` in `InitializeAsync`; the test-infrastructure schema helper runs the script; guard test.
5. DI test of the new `AddEncina...` method with `ValidateOnBuild` and `ValidateScopes`, in both orders with `AddEncinaEntityKeys`, keeping an application's own store.

Destroy is one upsert per database: `ON CONFLICT ... DO UPDATE` (PostgreSQL), `ON DUPLICATE KEY UPDATE` (MySQL), update then insert with a retry on duplicate key (SQL Server, non-clustered primary key). Collation: `Latin1_General_100_BIN2` (SQL Server), `utf8mb4_0900_bin` (MySQL). Reads go to the primary, never a read replica.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
CONTEXT: Core is complete. One database per pull request.
TASK: Execute the Phase 5 "Tasks" list for the briefed database.
KEY RULES: async calls with CancellationToken; read columns by the names of the script; shared collection fixture, never a new fixture; time from the caller.
REFERENCE FILES: src/Encina.ADO.SqlServer/Auditing/OperationAuditStoreADO.cs, tests/Encina.IntegrationTests/ADO/Collections.cs
```

</details>

### Phase 6: Dapper stores (PRs 8, 9, 10; about 10 files each)

<details>
<summary><strong>Tasks</strong></summary>

1. `EntityKeys/EntityKeyStoreDapper.cs`, script, registration, project reference, `PublicAPI.Unshipped.txt`, manifest.
2. Integration test in the `Dapper-<Database>` collection with the shared scenarios; guard test.
3. DI test of the new `AddEncina...` method, as in Phase 5.

Same SQL and registration rules as Phase 5.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 6</strong></summary>

```text
CONTEXT: ADO.NET stores exist and define the schema per database.
TASK: Execute the Phase 6 "Tasks" list for the briefed database.
KEY RULES: CommandDefinition with CancellationToken; same table and collation as the ADO.NET script.
REFERENCE FILES: src/Encina.Dapper.SqlServer/Auditing/OperationAuditStoreDapper.cs, tests/Encina.IntegrationTests/Dapper/Collections.cs
```

</details>

### Phase 7: EF Core store (PR 11, about 12 files)

<details>
<summary><strong>Tasks</strong></summary>

1. `EntityKeys/EntityKeyStoreEF.cs`, entity and `IEntityTypeConfiguration` (collation per provider), registration for a dedicated `DbContext` (D2), project reference, `PublicAPI.Unshipped.txt`, manifest.
2. Integration tests in `EFCore-SqlServer`, `EFCore-PostgreSQL` and `EFCore-MySQL`; the MySQL class is skipped with a reference to #2086 and is not reported as covered; guard test.
3. DI test of the new `AddEncina...` method, as in Phase 5.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 7</strong></summary>

```text
CONTEXT: Scenarios and schema exist.
TASK: Execute the Phase 7 "Tasks" list.
KEY RULES: no change-tracker caching of key rows across calls; ExecuteUpdate for destroy and re-wrap; handle the unique violation as "already exists".
REFERENCE FILES: src/Encina.EntityFrameworkCore/Auditing/OperationAuditStoreEF.cs, tests/Encina.IntegrationTests/Infrastructure/EntityFrameworkCore/Collections.cs
```

</details>

### Phase 8: MongoDB store (PR 12, about 10 files)

<details>
<summary><strong>Tasks</strong></summary>

1. `EntityKeys/EntityKeyStoreMongoDB.cs`, document, unique compound index (simple collation), primary read preference and majority write concern, registration with its own database, project reference, `PublicAPI.Unshipped.txt`, manifest.
2. Integration test in the `MongoDB` collection with the shared scenarios; guard test.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 8</strong></summary>

```text
CONTEXT: Scenarios exist.
TASK: Execute the Phase 8 "Tasks" list.
KEY RULES: upsert for destroy; a duplicate key error means "already exists".
REFERENCE FILES: src/Encina.MongoDB/Auditing/OperationAuditStoreMongoDB.cs
```

</details>

### Phase 9: Legal-hold guard (PR 13, about 9 files)

<details>
<summary><strong>Tasks</strong></summary>

1. `Encina.Compliance.Retention`: `IKeyScopeEntityMapper` (application-supplied: `ValueTask<Either<EncinaError, Option<IReadOnlyList<string>>>> MapAsync(EntityKeyScope scope, CancellationToken)`, every entity id whose data the scope's key protects) and `RetentionHoldKeyShredGuard : IKeyShredGuard` with `Concern = LegalHold`.
   - No mapper registered, `None`, or an empty list: `Unknown` (the gate refuses). The scope id is never assumed to be an entity id.
   - Any mapped id with an active hold: `Refuse`. A `Left` from the mapper or `ILegalHoldService.HasActiveHoldsAsync` is returned as `Left`.
   - Only when every mapped id has no hold: `Allow`.
2. Registration; project reference; `PublicAPI.Unshipped.txt`; manifest.
3. Tests: unit (each row above), DI test with `ValidateOnBuild` and `ValidateScopes` (it may share the unit test file), guard, integration against Marten.
4. This guard answers legal holds only. Retention floors (#1187) and blocking (#1189) have no shipped answerer yet, so until the application registers one for each, every destruction is refused. The guide says so.

The soft delete retention eraser of #635 calls `IEntityKeyService.DestroyAsync` when its bridge package exists; the destruction and the retention record are in different stores and are **not** atomic, so the eraser returns the `Left` and a retry succeeds (idempotent destroy).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 9</strong></summary>

```text
CONTEXT: Core and stores exist.
TASK: Execute the Phase 9 "Tasks" list.
KEY RULES: unknown, unmapped, empty or failed lookups never allow; no claim of atomicity.
REFERENCE FILES: src/Encina.Compliance.Retention/Abstractions/ILegalHoldService.cs, src/Encina.Compliance.Retention/RetentionEnforcementService.cs
```

</details>

### Phase 10: Documentation (PR 14, about 8 files)

<details>
<summary><strong>Tasks</strong></summary>

1. Package README, `docs/features/entity-key-crypto-shredding.md` (what a backup restore brings back and when to run reconciliation, scope design, the three guard questions), ADR for D1 and D2 (ADR number assigned when the ADR pull request opens) (`docs-writer`).
2. `docs/INVENTORY.md`, `ROADMAP.md`, changelog fragment `3612-entity-keys.added.md`.
3. `tests/Encina.LoadTests/Security/EntityKeys.md` justification.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 10</strong></summary>

```text
CONTEXT: The feature works on the providers.
TASK: Execute the Phase 10 "Tasks" list.
KEY RULES: English, no hand-typed figures, state the EF Core MySQL gap (#2086).
REFERENCE FILES: docs/features, changelog.d/README.md
```

</details>

### Per-file coverage targets

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|:----:|:-----:|:--------:|:--------:|:-----------:|---------------|
| `EntityKeys/EntityKeyScope.cs` | 100 | 90 | - | 90 | - | Validation is pure; `EntityKeyGuardTests` covers every rejected value |
| `EntityKeys/EntityKeyRecord.cs` | 90 | 0 | - | - | - | Records without argument checks |
| `EntityKeys/IEntityKeyStore.cs`, `IKeyShredGuard.cs`, `IKeyScopeEntityMapper.cs`, service and protector interfaces | 0 | 0 | 0 | - | - | No executable code |
| `EntityKeys/EntityKeyErrors.cs` | 90 | 0 | - | - | - | Internal factories reached through behavior tests |
| `EntityKeys/InMemoryEntityKeyStore.cs` | 95 | 50 | 85 | - | - | `EntityKeyGuardTests` covers arguments; the contract run drives every method |
| `EntityKeys/EntityKeyService.cs` | 95 | 40 | - | - | - | Every refusal branch is a unit case; guard covers arguments |
| `EntityKeys/EntityDataProtector.cs` | 95 | 50 | - | 90 | - | Round-trip and tamper invariants |
| Registration, validator, health check | 90 | 40 | - | - | - | DI and unit tests reach every branch; guard covers arguments |
| `EntityKeyStoreADO.cs`, `EntityKeyStoreDapper.cs` (6 packages) | - | 10 | - | - | 85 | Real database runs every statement; guard reaches only argument checks |
| `EntityKeyStoreEF.cs` | - | 10 | - | - | 80 | SQL Server and PostgreSQL only until #2086 |
| `EntityKeyStoreMongoDB.cs` | - | 10 | - | - | 85 | As the relational stores |
| `RetentionHoldKeyShredGuard.cs` | 100 | 30 | - | - | 70 | Every verdict is a unit case; guard covers arguments only |
| Each provider's `ServiceCollectionExtensions.cs` (modified, 8 packages) | keeps | keeps | keeps | keeps | keeps | The manifest targets of the file stand; the new method is covered by its DI test and the integration test |

Log and diagnostics files are source-generated or reached through the service tests and carry unit targets only (90). Modified files keep the targets of their manifests. Each non-zero guard target is met by the guard test added in the same pull request, and the integration targets land with the integration test of their package.

---

## Research

### Relevant Standards & Specifications

| Standard | Reference | Relevance |
|----------|-----------|-----------|
| SPEC-002 REQ-006, AC-006 | Crypto-shredding scope, holds, floors, blocking first, durable and wrapped keys | Choices 1, 7, 12, 14, 15, 17 |
| SPEC-002 REQ-061, AC-043 | Tenant isolation of keys | Choices 16, 22, 23 |
| SPEC-002 REQ-062, AC-044 | Telemetry without identifiers | Choice 18 |
| GDPR Art. 17, 32 | Erasure, security of processing | Purpose |
| NIST SP 800-88 | Cryptographic erase | Technique and its precondition that no copy of the key survives |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `ISubjectKeyProvider`, forgotten marker | `src/Encina.Marten.GDPR` | Model for tombstones (D5, D11) |
| `IKeyWrapper`, `WrappedKey`, local and KMS wrappers | Planned, #1250 | Wrapping |
| `IRequestContextAccessor`, `MultiTenancyMarker` | `src/Encina/Abstractions` | Tenant, fail closed |
| `ILegalHoldService` | `src/Encina.Compliance.Retention` | Legal-hold guard |
| `IOperationAuditStore` | `src/Encina.Security.Audit` | Destruction evidence |
| Operation audit stores per provider | provider packages | Store and test patterns |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Security.Encryption` | `SecurityEntityKeys` 53200-53249 (new) | Security and compliance area. Plans on `main` and open plan branches claim up to 53199 (53150-53199 is `ChainedLogTimeStamping` of the #3622 plan), so this is the first unclaimed 50-id slot. 53200-53211 used. Registry row and assembly mapping land in PR 2. Provider packages log nothing and return `Left` |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Production, core | ~16 | Contracts, service, protector, DI, health, diagnostics |
| Production, providers | ~40 | Store, script, registration and project file per package |
| Tests | ~30 | Shared scenarios, 10 provider classes, unit, guard, contract, property, benchmark, justification |
| PublicAPI, manifest, registry, changelog, docs | ~30 | |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10 / C# 14, pre-1.0, Either<EncinaError,T>, 10 database providers, rules in AGENTS.md.
IMPLEMENTATION OVERVIEW: contracts and in-memory store; key service with the destruction gate and telemetry; protector; DI, startup, health, audit and reconciliation; ADO.NET, Dapper, EF Core, MongoDB stores; legal-hold guard; documentation.
KEY PATTERNS: Dilemmas D1-D13, D18, D20-D23 and D25 pending the maintainer; D24 decided (erasure ledger, #5809); keys only wrapped; tombstones; fail closed on tenant mismatch and on any of hold, floor or blocking without an Allow; no key cache; EventIds 53200-53249; shared [Collection] fixtures; guard tests in Encina.GuardTests.
REFERENCE FILES: docs/plans/column-encryption-implementation-plan-1250.md, src/Encina.Marten.GDPR, src/Encina.Compliance.Retention
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Keys are not kept beyond a request (choice 17) |
| 2 | OpenTelemetry | ✅ | Activity and counters emitted by the service, with the AC-044 exporter test (Phase 2) |
| 3 | Structured Logging | ✅ | 53200-53211 (Phases 2 and 4) |
| 4 | Health Checks | ✅ | `EntityKeyStoreHealthCheck` (Phase 4) |
| 5 | Validation | ✅ | Scope validation and startup checks (Phases 1 and 4) |
| 6 | Resilience | ✅ | External wrapper calls use #1250's resilient wrapper decorator when it is registered; stores do not retry |
| 7 | Distributed Locks | ❌ | The unique key makes create and destroy race-free (D6 A) |
| 8 | Transactions | ❌ | Differs from the issue's row: retention records live in Marten and keys in the application's database, so no transaction spans them (choice 2); destruction is idempotent and retried |
| 9 | Idempotency | ✅ | Destroying twice succeeds |
| 10 | Multi-Tenancy | ✅ | Tenant in the key identity, fail closed (choice 16) |
| 11 | Module Isolation | ❌ | A data subject's key spans modules |
| 12 | Audit Trail | ✅ | Destruction evidence (D10) |

---

## Prerequisites & Dependencies

| Prerequisite | State | Effect |
|--------------|-------|--------|
| #1250 pull requests 1 and 4 (`IKeyWrapper`, local wrapper) | Planned, with its own pending Dilemmas | Hard prerequisite of PR 1 and PR 2 |
| #1191, #1144 | Open | Marten side of REQ-006; not blocking under D11 A |
| #1257 | Planned | Default tenant value (D22) |
| #1187 | Planned | Retention floor; until it exposes a query the application answers that question |
| #1189 | Planned | Blocking (REQ-005); shredding is the final step after it (REQ-006). Until it exposes a query the application answers that question. Its `DestructionMethod.CryptoShred` is a consumer of this feature |
| #2086 | Open | EF Core MySQL cannot be verified |
| #2382 | Planned | May later replace the check of choice 15 |
| #635 | Planned | Consumer of `DestroyAsync` |

---

## Next Steps

1. The maintainer answers D1-D13, D18, D20-D23 and D25 when work starts (D24 is decided); record them in `## Maintainer Decisions`.
2. Update the issue where this plan differs from it: no shared transaction with the retention record (cross-cutting row 8), no entity id in logs unless D18 B (row 3), contract coverage of the 10 providers through integration scenarios.
3. Open sub-issues per pull request after #1250's first pull requests merge.

# Implementation Plan: Column-Level Encryption at Rest — `[EncryptedField]` on the 10 Database Providers

> **Issue**: [#1250](https://github.com/dlrivada/Encina/issues/1250) (SPEC-002 REQ-055 and REQ-020, AC-039 and AC-020, tracking id P-46, priority P0; part of #1186; closes the orphan attribute #857)
> **Type**: Feature
> **Complexity**: Very high (key management with KMS wrapping, 10 providers, a key table, 3 new wrapper packages and a secret-store wrapper; 20 pull requests)
> **Estimated Scope**: ~3,000-3,800 lines of production code + ~5,000-6,500 lines of tests
> **Shared with**: #1239 (blob envelope encryption uses `ITenantDataKeyService` and `IKeyWrapper` from this plan)

---

## Summary

Make `[EncryptedField]` do what its name says: a marked property is ciphertext in the table and plaintext through the application. Encryption is AES-GCM from the .NET BCL. The data keys are generated locally, wrapped by a KMS key per tenant, stored wrapped, and kept unwrapped only in a bounded in-process cache. Rotation re-wraps data keys without re-encrypting data. Queries on an encrypted column are equality-only through an optional HMAC blind index, or not supported (documented). The mechanism is delivered for all 10 database providers: EF Core (3) with value converters, Dapper (3) and ADO.NET (3) through the entity mapping layer, and MongoDB with a member serializer.

### What the code does today (2026-11-11, `main` at `7a0049c07`)

1. **The marker is an orphan.** `EncryptedFieldAttribute` is defined in `src/Encina.Messaging.Encryption/Attributes/EncryptedFieldAttribute.cs` for message fields, and no code reads it (`Select-String` over `src/` finds the definition only). #857 tracks it as an orphan attribute (open).
2. **The existing encryption is payload-level.** `EncryptionPipelineBehavior` encrypts request and response properties marked `[Encrypt]` (`src/Encina.Security.Encryption/EncryptionPipelineBehavior.cs`), and `AesGcmFieldEncryptor` (`Algorithms/AesGcmFieldEncryptor.cs`, internal, 12-byte nonce, `ValueTask<Either<...>>` API over `IFieldEncryptor`) encrypts values. Nothing touches a table column.
3. **The existing KMS key providers cannot serve stored data.** `AwsKmsKeyProvider.GetKeyAsync` calls `GenerateDataKey` and returns the plaintext of a fresh data key on every call, discarding the encrypted copy (`src/Encina.Messaging.Encryption.AwsKms/AwsKmsKeyProvider.cs`); the Azure Key Vault provider wraps a fresh local key on each call in the same way. Anything encrypted with such a key cannot be decrypted later. That is the open bug #2386 for message encryption; for columns it would be silent data loss, so this plan does not reuse `IKeyProvider` and adds `IKeyWrapper` (wrap and unwrap of a given key), which the fix of #2386 can also use.
4. **Encryption APIs are asynchronous, ORM hooks are synchronous.** `IFieldEncryptor`, `IKeyProvider` and the KMS clients return `ValueTask`. EF Core `ValueConverter`, Dapper `SqlMapper.TypeHandler` and the MongoDB `IBsonSerializer` are synchronous. Design Choice 1 resolves it.
5. **Tenant context exists, in two places.** `ITenantProvider.GetCurrentTenantId()` returns null when no context is available (`src/Encina.Tenancy/Abstractions/ITenantProvider.cs`), and `ITenantStore` (the tenant list) is in the same package; `IRequestContextAccessor` (`src/Encina/Abstractions/IRequestContextAccessor.cs`, whose `IRequestContext` carries `TenantId`) and `MultiTenancyMarker` (`src/Encina/Abstractions/MultiTenancyMarker.cs`) are in the core package, and `DeadLetterManager` fails closed with exactly those two. `Encina.Security.Encryption.csproj` references only `Encina`, so `ITenantProvider` and `ITenantStore` are not reachable from it today (choice 9). `ITenantKeyResolver` (`src/Encina.Messaging.Encryption/Abstractions/ITenantKeyResolver.cs`) maps a tenant to a KMS key id.
6. **Per-provider mapping hooks exist.** EF Core has value converters (`src/Encina.EntityFrameworkCore/Converters/`), Dapper has type handlers (`src/Encina.Dapper.*/TypeHandlers/`) and an entity mapping layer (`Repository/EntityMappingBuilder.cs`, `IEntityMapping.cs`, `FunctionalRepositoryDapper.cs`), MongoDB has serialization conventions. Dapper and ADO.NET type handlers select by CLR type, not by property, which shapes Design Choice 5.
7. **No range exists for column encryption.** `Encina.Security.Encryption` registers no EventIds today; a new range is needed (Event ID table).
8. **The provider packages reference security and compliance packages directly.** `Encina.ADO.SqlServer`, `Encina.Dapper.SqlServer`, `Encina.EntityFrameworkCore` and `Encina.MongoDB` already reference `Encina.Security.Audit`, `Encina.Security.ABAC`, `Encina.Tenancy` and the `Encina.Compliance.*` packages in their `.csproj` files; none references `Encina.Security.Encryption` (choice 10). The three ADO.NET packages have their own `Repository/EntityMappingBuilder.cs`, like Dapper.
9. **AES Key Wrap is in the .NET 10 BCL.** `Aes.EncryptKeyWrapPadded` and `Aes.DecryptKeyWrapPadded` (RFC 5649) and `Aes.EncryptKeyWrap`/`DecryptKeyWrap` (RFC 3394) are in the `net10.0` reference pack; checked on 2026-11-12 with SDK 10.0.404, where a file-based app targeting `net10.0` reproduced the RFC 5649 section 6 test vector. Spike #3661 lists AES Key Wrap among its .NET 11 follow-ups; this plan uses it on .NET 10 (`LocalKeyWrapper`, choice 3) without waiting for the platform move. `HKDF` (`System.Security.Cryptography.HKDF`) and `AesGcm` are also in the BCL.

### Scope

- **Affected packages**: `Encina.Security.Encryption` (core), new `Encina.Security.Encryption.AwsKms` and `Encina.Security.Encryption.AzureKeyVault` (Design Choice 3), `Encina.Messaging.Encryption` (the attribute leaves it), `Encina.EntityFrameworkCore`, `Encina.Dapper.{SqlServer,PostgreSQL,MySQL}`, `Encina.ADO.{SqlServer,PostgreSQL,MySQL}`, `Encina.MongoDB`, `Encina.Testing.*` fakes where needed.
- **Provider category**: Database, all 10 providers (AGENTS.md §5). SQLite is out of the matrix (ADR-024).
- **Out of scope**: encryption of existing plaintext data (a migration helper is forbidden pre-1.0 by AGENTS.md §3; the guide documents re-save); searchable encryption beyond equality; the fix of #2386 (its own issue, but it should use `IKeyWrapper`); key management UI.
- **Estimated files**: ~55 production files, ~70 test files, ~20 documentation, script and manifest files. 20 pull requests (see "Pull request cut" under Implementation Phases).

---

## Design Choices

<details>
<summary><strong>1. Synchronous ORM hooks over asynchronous KMS — a warmed synchronous key cache, blocking, or asynchronous interceptors</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Converters and serializers call a synchronous `IColumnCipher` that reads unwrapped data keys from a bounded in-process cache; asynchronous hooks fill the cache before use (`ColumnKeyWarmupService` at start-up for known tenants, and an `EnsureKeysAsync` call from the EF `SaveChangesAsync`/query interceptor and the Encina repositories' async paths)** | No blocking on the KMS in the hot path; one code path for all providers; the KMS is called once per key version per host, not per row | A cache miss in a purely synchronous path (a hand-written Dapper query for a tenant never warmed) cannot fetch the key: it returns a typed failure (an exception at the ORM boundary, where `Either` cannot be returned), never plaintext |
| **B) Blocking on the KMS call (`GetAwaiter().GetResult()`) at a cache miss** | Always works | Sync-over-async on the thread pool (starvation under load); the same class of defect as the synchronous database calls AGENTS.md §3 forbids |
| **C) No converters: EF `SaveChangesInterceptor` and materialization hooks doing asynchronous crypto, and entity-level protectors elsewhere** | Fully asynchronous | EF materialization has no asynchronous hook, so reads would need a second pass over tracked entities; queries that project columns directly would bypass it; three implementations of the crypto call sites |

### Chosen Option: **A — warmed synchronous cache plus asynchronous ensure hooks** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. Option A wins in services that run in request scopes with a known tenant set and need predictable latency. Option B wins only for a rarely used batch tool that cannot be warmed and where a few blocked threads are acceptable. Option C wins if a team forbids any ambient cache of key material.

- We recommend A because the KMS is the slow, rate-limited dependency; unwrapping per row is not viable, and blocking violates the async rule.
- The cache holds unwrapped keys for `KeyCacheDuration` (default 15 minutes, absolute; choice 11) and is in-process only: key material is never put in `ICacheProvider` or a distributed cache. Buffers are zeroed on eviction (`CryptographicOperations.ZeroMemory`).
- Refresh ahead: `ColumnKeyWarmupService` is a `BackgroundService` over a `PeriodicTimer` with `KeyRefreshInterval` (default 10 minutes, shorter than `KeyCacheDuration`; validated at start-up). Each tick re-reads and re-unwraps every key in the cache and the current key of every warm-up tenant, so a purely synchronous path (a hand-written Dapper query, a MongoDB call outside the repository) keeps finding the key as long as the KMS answers. The loop catches per iteration and logs by error code (AGENTS.md §3, background loops); a failed refresh leaves the entry until its expiry.
- A miss throws `ColumnEncryptionKeyUnavailableException` at the ORM boundary (the only place in this feature where an exception is unavoidable, because converters return values); the exception carries the error code and tenant id only, and the pipeline above converts it to `Left` where it can. Plaintext is never written as a fallback (fail closed, AGENTS.md §3).
- Synchronous EF Core calls (`SaveChanges()`, `ToList()`) run the synchronous interceptor hooks (`SavingChanges`, `ReaderExecuting`), which do not fetch a key: they read the cache only, and a miss throws the same typed exception. Encina code uses the asynchronous calls (AGENTS.md §3, database calls); the feature guide states the behavior for application code that does not.

</details>

<details>
<summary><strong>2. Where wrapped data keys are stored — database tables on the 10 providers, or the secrets store</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A key table in the application database (`IWrappedKeyStore` with a store per provider: ADO.NET 3, Dapper 3, EF Core 3, MongoDB 1), unique on (tenant, purpose, version)** | First-key creation is atomic through the unique constraint, so two hosts starting together cannot create two current keys; keys move with backups; no extra service | Ten stores and four DDL variants; the table lives next to the data it protects (the wrapped key is useless without the KMS, so this is acceptable) |
| **B) The secrets store (`ISecretWriter` of `Encina.Security.Secrets`: Azure Key Vault, AWS Secrets Manager, Vault, Google)** | No new tables; keys are in a separate trust domain | No portable create-if-absent, so first-key creation needs a distributed lock (function 7) and still races across regions; applications with no secrets manager cannot use the feature; no cross-provider transaction with the data |
| **C) The wrapped key travels inside every ciphertext (no store)** | No store at all | Rotation would have to rewrite every row, which contradicts "rotation re-wraps without re-encrypting data" |

### Chosen Option: **A — `IWrappedKeyStore` with a database store per provider** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. Option A wins when atomic key creation and offline-consistent backups matter, which is the default for the reference application on PostgreSQL. Option B wins when the organization requires all key material in a dedicated secrets manager and accepts a lock for first-key creation.

- We recommend A because the correctness property (one current key per tenant and purpose) is guaranteed by a database constraint instead of by a lock, and the database stores must exist for the 10 providers anyway for the converters' integration tests.
- Table `EncinaDataKeys` (`TenantId`, `Purpose`, `Version`, `KekId`, `WrappedKey`, `Algorithm`, `State` (`Current`, `Retired`), `CreatedAtUtc`, `RetiredAtUtc`). Store names follow AGENTS.md §4: `WrappedKeyStoreADO`, `WrappedKeyStoreDapper`, `WrappedKeyStoreEF`, `WrappedKeyStoreMongoDB`, in a `ColumnEncryption/` folder of each provider package (named after the feature, AGENTS.md §4).
- `IWrappedKeyStore` is an abstraction, so a secrets-store implementation can be added later without changing the service.
- "One current key per tenant and purpose" is a database constraint on all 10 providers, with no application-level fallback: SQL Server a filtered unique index (`WHERE State = 'Current'`), PostgreSQL a partial unique index, MySQL a stored generated column `CurrentMarker` (`CASE WHEN State = 'Current' THEN 1 END`, NULL otherwise) with a unique index on (`TenantId`, `Purpose`, `CurrentMarker`) (MySQL unique indexes accept several NULLs), MongoDB a unique index with `partialFilterExpression: { State: "Current" }`. Rotation retires the old current row and inserts the new one in one transaction, so the constraint never sees two current rows.

</details>

<details>
<summary><strong>3. Home of the KMS wrappers — the existing message-encryption satellites, or new packages</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Add `AwsKmsKeyWrapper` and `AzureKeyVaultKeyWrapper` to `Encina.Messaging.Encryption.AwsKms` and `.AzureKeyVault`** | Reuses the existing KMS client wiring, options and README | Column encryption users would reference messaging encryption packages (and through them the messaging stack); the names mislead |
| **B) New packages `Encina.Security.Encryption.AwsKms` and `Encina.Security.Encryption.AzureKeyVault`** | Pay-for-what-you-use at package level; names match the feature; the message packages can later depend on the same wrapper to fix #2386 | Two more packages (csproj, README, manifest, options, validators) |

### Chosen Option: **B — new `Encina.Security.Encryption.AwsKms` and `.AzureKeyVault`** (decided by the maintainer, 2026-12-24)

### Rationale

**Class:** Dilemma (decided). Option B wins when column encryption is adopted without messaging. Option A wins when a team already runs the message encryption satellites and wants the smallest change.

- B was chosen; it was recommended because a provider package must not drag an unrelated pattern into its dependency graph (AGENTS.md §1, pay-for-what-you-use).
- Cloud triangle (AGENTS.md §5): AWS and Azure are covered; Google Cloud KMS is post-1.0 (SPEC-000 §6.1) and is noted as the gap. A `LocalKeyWrapper` (a configured 256-bit master key, for Development only and refused elsewhere, with no switch) serves tests and local runs; it wraps with AES Key Wrap with padding (RFC 5649) through `Aes.EncryptKeyWrapPadded`/`DecryptKeyWrapPadded` of the .NET 10 BCL (fact 9), `WrappedKey.Algorithm = "AES-KWP"`, and its unit tests use the RFC 5649 section 6 vectors. No hand-written key wrap and no third-party library.
- Integration tests: AWS KMS against LocalStack (`LocalStackFixture`, collection `Cloud-LocalStack`); Azure Key Vault keys through a fake `CryptographyClient`, because no emulator for Key Vault keys exists.

</details>

<details>
<summary><strong>4. Home of the marker — <code>Encina.Security.Encryption</code></strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Move `EncryptedFieldAttribute` to `Encina.Security.Encryption`** | Every provider package already may reference it without taking the messaging stack; one marker for messages and columns (`Encina.Messaging.Encryption` already depends on `Encina.Security.Encryption`) | Breaking move of a public type; pre-1.0 allows it |
| **B) Keep it in `Encina.Messaging.Encryption`** | No move | Provider packages would reference the messaging encryption package |

### Chosen Option: **A — move to `Encina.Security.Encryption`**

### Rationale

**Class:** Trivial. **Settled by:** AGENTS.md §3 (abstractions live in the lowest package that all consumers reference; provider packages never reference unrelated patterns) and AGENTS.md §1 (pre-1.0: change it completely, no aliases); acceptance criterion AC-020 of #1250 (the attribute is consumed as the marker).

- New members: `bool BlindIndex` (default false) and `string? Purpose`. The XML docs of the old message wording are rewritten; the message-level meaning stays valid because the same attribute still marks message fields.
- #857 closes with the pull request that adds the first consumer (Phase 6).

</details>

<details>
<summary><strong>5. Dapper and ADO.NET — the entity mapping layer applies the cipher; type handlers cannot select a property</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A protector in the entity mapping layer: `EntityMappingBuilder` records `[EncryptedField]` columns, and `FunctionalRepositoryDapper` (and the ADO.NET repositories) call `IColumnCipher` on those columns when binding parameters and mapping rows; a public `ColumnProtector<T>` serves hand-written queries** | The marker stays the single declaration; works for string and byte properties; no wrapper types in the domain model | Hand-written Dapper or ADO.NET code outside the repositories calls the protector itself |
| **B) A wrapper type `EncryptedString` with a Dapper `TypeHandler<EncryptedString>` and ADO.NET parameter helpers** | Fits Dapper's type-based handler model; works in any query | The marker is unused outside EF Core and MongoDB; entities change shape (`EncryptedString` instead of `string`), which the issue and AC-020 do not ask for |

### Chosen Option: **A — protector in the entity mapping layer, with a public helper for custom queries** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. Option A wins when the entities keep plain properties and queries go through Encina repositories. Option B wins in a codebase that hand-writes most Dapper SQL and prefers explicit encrypted types.

- We recommend A because Dapper's `SqlMapper.AddTypeHandler` is keyed by CLR type, so a `string` handler would encrypt every string; the property-level marker needs the mapping layer.
- The EF Core and MongoDB paths are property-level natively (converter by property, member serializer by member).

</details>

<details>
<summary><strong>6. Algorithm, key ownership, query scope and tenancy rule</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) AES-GCM from the .NET BCL; data keys per tenant, wrapped by a KMS key; equality-only queries through an optional HMAC-SHA256 blind index under a separate `BlindIndex` key, everything else unsupported and documented; fail closed under `MultiTenancyMarker`, a fixed default tenant when tenancy is off** | What the issue and the maintainer settled | Queries beyond equality are not possible on encrypted columns |
| **B) Anything else (provider-native encryption, searchable encryption beyond equality)** | Richer queries | Rejected by the maintainer's comment ("settled by elimination") and by provider coherence |

### Chosen Option: **A**

### Rationale

**Class:** Settled. **Settled by:** the body and the maintainer's comment of 2026-10-17 on #1250 (AES-GCM from the .NET BCL, KMS-wrapped per-tenant keys, equality-only queries through an optional blind index otherwise unsupported and documented, "settled by elimination"); SPEC-002 REQ-055 and REQ-061 / AC-043 (a key of tenant A cannot decrypt tenant B's data; "with tenancy off, a fixed default tenant applies"); AGENTS.md §3 (security gates fail closed; `MultiTenancyMarker` is the repository's signal).

- Blind index scope: equality on the exact value, `Where(x => x.Field == value)` rewritten by an EF extension (`WhereEncryptedEquals`) and a documented helper for Dapper, ADO.NET and MongoDB. Range, `LIKE` and ordering are unsupported and the guide says so.
- The guide also states the limit of the blind index: an HMAC of a low-entropy value (a postcode, a yes/no field) can be guessed by anyone who can read the table and obtain the HMAC of candidate values, so the blind index is for high-entropy identifiers.
- The format, the column type and the AAD shape are not settled by the comment; they are choice 7. The per-key usage limit is choice 8.

</details>

<details>
<summary><strong>7. Stored format — binary column, or base64 text in the original column</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Binary value `0x01 | keyVersion(4, big endian) | salt(16) | nonce(12) | tag(16) | ciphertext` (salt per choice 8); AAD = UTF-8 of tenant, table and column separated by NUL; blind index in a shadow column `<Name>_bidx`** | Key version in the value makes rotation and decrypt-by-version possible; AAD stops swapping ciphertext between columns or tenants; no encoding overhead; a plaintext row cannot be mistaken for ciphertext (different column type) | Every encrypted property needs a binary column on the 10 providers (`varbinary(max)`, `bytea`, `LONGBLOB`, BSON binary), so adopting the feature changes the schema of each marked column |
| **B) The same value base64-encoded in the original string column** | No column type change; existing schemas and tools keep working | About 33% larger; the column's length limit (`NVARCHAR(n)`) must fit the encoding; a plaintext row and a ciphertext row look alike, so a version prefix must be parsed to tell them apart |

### Chosen Option: **A — binary column** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. Option A wins for new schemas and when the column type itself should prevent plaintext from being stored. Option B wins when the schema of existing tables cannot change, at the price of size and ambiguity.

- The 12-byte nonce and the tag layout follow `AesGcmFieldEncryptor`.
- With option B, the converters encode and decode base64 and the prefix `CE1:` marks ciphertext; everything else is identical.

</details>

<details>
<summary><strong>8. Usage limit of one data key — per-value subkeys, or automatic rotation by volume and age</strong></summary>

NIST SP 800-38D section 8.3 limits the number of AES-GCM encryptions with random 96-bit nonces to 2^32 per key. One data key per tenant and purpose encrypts every row of that tenant, so a busy tenant can exceed the limit, and a nonce collision under one key breaks confidentiality and authenticity of the two values.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A subkey per value**: `subkey = HKDF-SHA256(ikm = data key, salt = 16 random bytes stored in the value, info = "encina-column-v1")`, then AES-GCM with a random nonce under the subkey | Each AES-GCM key encrypts one value, so the 2^32 limit does not apply; no counter shared across hosts; rotation stays a key-management choice, not a safety need; `HKDF` is in the BCL | 16 bytes more per value; one HKDF (two HMAC-SHA256) per encrypt and decrypt |
| **B) Automatic rotation**: each host counts its encryptions per key version and the service rotates at `MaxEncryptionsPerKey` (for example 2^30 split over the expected number of hosts) or `MaxKeyAge` | Format unchanged | The count is per host, so the bound relies on a configured host count; a rotation storm when several hosts reach the bound together; old versions stay readable but the safety bound depends on configuration |

### Chosen Option: **A — HKDF subkey per value** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. Option A wins when write volume is unknown or several hosts write, which is the general case. Option B wins when the stored size must stay minimal and the deployment's write volume is known and bounded.

- With option A, `RotateAsync` remains for policy rotation (a new current version for new writes, old versions kept for reads); an optional `MaxKeyAge` can trigger it (choice 11).
- The blob encryption of #1239 uses a fresh key per blob and is not affected.

</details>

<details>
<summary><strong>9. How the core package gets the tenant and the tenant list</strong></summary>

`TenantDataKeyService` needs the current tenant, and `ColumnKeyWarmupService` needs the list of tenants, but `Encina.Security.Encryption` references only `Encina` (fact 5).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Core abstractions only**: the current tenant from `IRequestContextAccessor` (`IRequestContext.TenantId`) and fail closed under `MultiTenancyMarker`, as `DeadLetterManager` does; the warm-up list from a small `IColumnEncryptionTenantSource` defined in `Encina.Security.Encryption` (default: the default tenant plus every tenant whose key the hooks have ensured), with a documented adapter over `ITenantStore` registered by the application or by the provider package that already references `Encina.Tenancy` | No new package edge from `Encina.Security.Encryption`; same tenant source as the rest of the messaging and audit code | A warm-up of tenants that never had a request since start needs the adapter |
| **B) `Encina.Security.Encryption` references `Encina.Tenancy`** and uses `ITenantProvider` and `ITenantStore` directly | Direct; the warm-up knows every tenant | Every user of `Encina.Security.Encryption` (including message encryption) takes the tenancy package, whether or not it is multi-tenant |

### Chosen Option: **A — core abstractions with an adapter for the tenant list** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. Option A wins for a lean dependency graph and for single-tenant users. Option B wins when every deployment of the feature is multi-tenant and the simpler code matters more than the package edge.

</details>

<details>
<summary><strong>10. How the 10 provider packages reach the cipher — direct references, or encryption satellites per provider</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Each provider package (`Encina.ADO.*`, `Encina.Dapper.*`, `Encina.EntityFrameworkCore`, `Encina.MongoDB`) references `Encina.Security.Encryption`**; the stores and protectors live in a `ColumnEncryption/` folder of the provider package | Same layout as the other compliance and security features of these packages (fact 8); `Encina.Security.Encryption` has no cloud SDK and only `Microsoft.Extensions.*` dependencies; registration stays `AddEncinaColumnEncryption{Provider}()` on the provider package | Users of a provider package who never encrypt take one more small package |
| **B) Satellites per provider family** (`Encina.ADO.SqlServer.ColumnEncryption`, ...) | Strict pay-for-what-you-use at package level | 8 more packages (csproj, README, PublicAPI, manifest each) and a pattern no other feature of these packages follows |

### Chosen Option: **A — direct references** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. Option A wins for consistency with how these packages already host compliance and security features. Option B wins if the maintainer wants to start splitting optional features out of the provider packages.

</details>

<details>
<summary><strong>11. Defaults</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The values below** | Each has a stated reason; all are options | They are proposals, not derived from a rule |
| **B) Other values chosen by the maintainer** | Fits a deployment the maintainer knows | Needs a reason recorded per value |

### Chosen Option: **A — the values below** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma (values that no rule fixes).

| Default | Value | Reason |
|---|---|---|
| `KeyCacheDuration` | 15 minutes, absolute | Bounds how long unwrapped key material stays after a KMS key is disabled |
| `KeyRefreshInterval` | 10 minutes | Shorter than the cache duration, so a warm key never expires while the KMS answers |
| Data key size | 256 bits | AES-256-GCM; the largest AES key size |
| Azure Key Vault wrap algorithm | `RsaOaep256` | Standard and Premium vaults hold RSA keys; AES key wrap (`A256KW`) needs a Managed HSM, which can be an option later |
| `FailStartupOnWarmupError` | `false` | A KMS outage at start-up should not stop hosts that do not touch encrypted columns; the refresh loop keeps trying and a miss fails closed |
| `LocalKeyWrapper` | no option: Development only | Settled on 2026-12-24 (see Maintainer Decisions); the local master key is not a KMS |
| Retired key versions | kept and readable, never deleted by the service | Rows written under them must stay readable; deleting a key is crypto-shredding, outside this plan |
| `MaxKeyAge` (optional rotation trigger, choice 8) | not set | Rotation by age is a policy the application chooses |
| `DefaultTenantId` | `default` | The fixed default tenant of REQ-061 |

</details>

---

## Implementation Phases

**Pull request cut.** Phases 5, 11 and 12 are not pull requests of their own: each item lands with the code it concerns. Counts include tests, scripts, PublicAPI files and coverage manifests; every pull request stays within 15 files and 1,500 changed lines.

Milestones (2026-12-24): v0.14.0 takes PR 1, 3, 5, 6, 7, 19 and the `LocalKeyWrapper` part of PR 4 (it needs PR 1 only). Every other row, including the rest of PR 4, is v0.17.0.

| PR | Content | Files | Est. lines |
|----|---------|-------|-----------|
| 1 | Phase 1a: attribute move (old file removed, new file), `IKeyWrapper`, `WrappedKey`, `ColumnEncryptionErrors`, `ColumnEncryptionOptions`, PublicAPI of `Encina.Security.Encryption` and `Encina.Messaging.Encryption`; unit and guard tests; 2 manifests | 12 | ~700 |
| 2 | Phase 1b: `IColumnCipher`, `ColumnCipher` (format of choice 7, subkey of choice 8), `ColumnContext`, `BlindIndex`, `IColumnKeyCache`, the two exceptions, PublicAPI; unit tests (cipher, blind index), guard test, property test; manifest | 13 | ~1,200 |
| 3 | Phase 2a: `IWrappedKeyStore`, `WrappedKeyRecord`, `InMemoryWrappedKeyStore`, `ITenantDataKeyService`, `TenantDataKeyService`, `DataKey`, `DataKeyPurpose`, PublicAPI; unit tests (key service, in-memory store), guard test, `IWrappedKeyStore` contract base with the in-memory subclass; manifest | 13 | ~1,300 |
| 4 | Phase 2b and Phase 3 (local): `ColumnKeyCache`, `ColumnKeyWarmupService` (refresh loop), `ColumnKeyEnsurer`, `IColumnEncryptionTenantSource` (choice 9), `LocalKeyWrapper` (RFC 5649), `ColumnProtector<T>` (public helper), PublicAPI; unit tests (cache and refresh with `FakeTimeProvider`, local wrapper with the RFC vectors, protector); manifest | 12 | ~1,200 |
| 5 | Phase 4 and the core part of Phase 11: `ServiceCollectionExtensions`, `ColumnEncryptionHealthCheck`, start-up validation, `ColumnEncryptionLog` (6200-6224), `EventIdRanges.cs` (`SecurityColumnEncryption`), `EncinaEventIdAllocationTests.cs`, PublicAPI; DI test, health check unit test; manifest | 10 | ~800 |
| 6 | Phase 3 AWS: `Encina.Security.Encryption.AwsKms` csproj, `AwsKmsKeyWrapper`, options (with `Validate`), registration, log (6225-6236), README, 2 PublicAPI files, `Encina.slnx`, `EncinaEventIdAllocationTests.cs`; unit, guard and contract tests, LocalStack integration test; manifest | 15 | ~1,100 |
| 7 | Phase 3 Azure: `Encina.Security.Encryption.AzureKeyVault`, same shape with a fake `CryptographyClient` instead of the integration test (log 6237-6249) | 14 | ~1,000 |
| 8 | Phase 5, ADO.NET SqlServer and PostgreSQL: per provider `WrappedKeyStoreADO`, DDL script, registration, PublicAPI, integration test (concurrent first key), manifest | 12 | ~1,200 |
| 9 | Phase 5, ADO.NET MySQL (store, script with the generated column, registration, PublicAPI, integration test, manifest) and Dapper MySQL (store, registration, PublicAPI, integration test, manifest) | 11 | ~1,100 |
| 10 | Phase 5, Dapper SqlServer and PostgreSQL (store, registration, PublicAPI, integration test, manifest each) | 10 | ~900 |
| 11 | Phase 5, EF Core: `WrappedKeyStoreEF`, `WrappedKeyRecordConfiguration` (filtered, partial and generated-column unique index per provider), registration, PublicAPI; unit test, integration tests on the 3 EF Core collections; manifest | 9 | ~1,000 |
| 12 | Phase 5 and Phase 9, MongoDB: `WrappedKeyStoreMongoDB`, index creation, `EncryptedFieldSerializer`, `EncryptedFieldConventionPack`, ensure hook in the repository, registration, PublicAPI; unit test, integration tests (key store, S20); manifest | 11 | ~1,300 |
| 13 | Phase 6, EF Core converters: `EncryptedFieldConvention`, `EncryptedStringConverter`, `EncryptedBytesConverter`, `ColumnEncryptionInterceptor` (sync and async hooks), `WhereEncryptedEquals`, registration, PublicAPI; unit tests (convention, interceptor), S20 integration tests on the 3 EF Core collections; manifest | 14 | ~1,400 |
| 14 | Phase 7, Dapper SqlServer and PostgreSQL: per provider `ColumnProtectorDapper`, `EntityMappingBuilder` and `FunctionalRepositoryDapper` (modified), PublicAPI, S20 integration test, manifest; one unit test | 13 | ~1,200 |
| 15 | Phase 7 and Phase 8 for MySQL: Dapper and ADO.NET protectors, mapping and repository changes, PublicAPI, integration test and manifest each | 12 | ~1,100 |
| 16 | Phase 8, ADO.NET SqlServer and PostgreSQL: per provider `ColumnProtectorADO`, `EntityMappingBuilder` and repository (modified), PublicAPI, S20 integration test, manifest; one unit test | 13 | ~1,200 |
| 17 | Phase 10, the rest of Phase 11 and Phase 12: `ResilientKeyWrapper`, audit recording in `TenantDataKeyService`, counters and spans in `EncryptionDiagnostics`, PublicAPI; unit tests (decorator, audit, AC-044 exporter test); benchmark of the converter path; load justification; manifest | 10 | ~1,000 |
| 18 | Phase 13: ADR 066, `docs/features/column-encryption.md`, core README update, `docs/INVENTORY.md`, `ROADMAP.md`, 2 changelog fragments | 7 | ~700 |
| 19 | Phase 3 secret store (v0.14.0, depends on PR 1): wrapper whose master key is read through `ISecretReader` of `Encina.Security.Secrets`; its package and type name are fixed in that pull request | ~11 | ~700 |
| 20 | Phase 3 Vault transit (v0.17.0, #5808, after PR 1, 4, 6 and 7): new package `Encina.Security.Encryption.HashiCorpVaultTransit` | ~14 | not estimated |

### Phase 1: Core cipher, contracts and models

> **Goal**: The synchronous crypto core and the contracts, with no I/O.

<details>
<summary><strong>Tasks</strong></summary>

1. **Move `EncryptedFieldAttribute`** to `src/Encina.Security.Encryption/Attributes/` (namespace `Encina.Security.Encryption`), add `BlindIndex` and `Purpose`; update `Encina.Messaging.Encryption` references.
2. **`IKeyWrapper.cs`**: `ValueTask<Either<EncinaError, WrappedKey>> WrapAsync(ReadOnlyMemory<byte> dataKey, string kekId, KeyWrapContext context, CancellationToken)` and `ValueTask<Either<EncinaError, byte[]>> UnwrapAsync(WrappedKey wrapped, KeyWrapContext context, CancellationToken)`; `KeyWrapContext(string Purpose, string TenantId, string KeyId)`; `WrappedKey(string KekId, ImmutableArray<byte> Bytes, string Algorithm, int FormatVersion)`. The store persists `KekId` and `FormatVersion` with the bytes. Every adapter binds the context, and a different context fails to unwrap: AWS KMS through its encryption context; `LocalKeyWrapper` through AES-GCM associated data or an HKDF-derived wrapping key (`AES-KWP` has no associated data, so keeping it means the HKDF route); Azure Key Vault `RSA-OAEP` has no context parameter, so the adapter wraps the key together with a hash of the context and compares the hash on unwrap.
3. **`IColumnCipher.cs`, `ColumnCipher.cs`**: `byte[] Encrypt(ReadOnlySpan<byte> plaintext, in ColumnContext context)` and `byte[]? Decrypt(ReadOnlySpan<byte> value, in ColumnContext context)`; `ColumnContext(string TenantId, string Table, string Column)`; uses `HKDF` (per-value subkey, choice 8) and `AesGcm` with the format of Design Choice 7; reads keys from `IColumnKeyCache`; throws `ColumnEncryptionKeyUnavailableException` (code `encryption.column_key_unavailable`) on a miss and `ColumnEncryptionException` (code `encryption.column_decrypt_failed`) on a tag mismatch.
4. **`BlindIndex.cs`**: `byte[] Compute(ReadOnlySpan<byte> value, in ColumnContext context)` (HMAC-SHA256, key purpose `BlindIndex`).
5. **`ColumnEncryptionErrors.cs`, `ColumnEncryptionOptions.cs`** (`DefaultTenantId`, `KeyCacheDuration`, `KeyRefreshInterval`, `KekIdTemplate` (configurable per purpose), `FailStartupOnWarmupError`, `MaxKeyAge`; defaults of choice 11).
6. `PublicAPI.Unshipped.txt`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```
You are implementing Phase 1 of issue #1250 in Encina: the synchronous column cipher and contracts.

CONTEXT:
- Package Encina.Security.Encryption (src/Encina.Security.Encryption/). AesGcmFieldEncryptor (Algorithms/AesGcmFieldEncryptor.cs) is the
  reference for AES-GCM usage and the 12-byte nonce; it is internal and asynchronous, so do not reuse it.
- EncryptedFieldAttribute currently lives in src/Encina.Messaging.Encryption/Attributes/EncryptedFieldAttribute.cs and is unused.
- Value format (choices 7 and 8): 0x01 | keyVersion(4 BE) | salt(16) | nonce(12) | tag(16) | ciphertext;
  subkey = HKDF-SHA256(ikm = data key, salt, info = "encina-column-v1"); AAD = UTF-8(tenant NUL table NUL column).
  Each AES-GCM subkey encrypts one value, so the NIST SP 800-38D 2^32 random-nonce limit per key does not apply.

TASK:
Move the attribute, create IKeyWrapper/WrappedKey/KeyWrapContext (purpose, tenant, key id; format version in WrappedKey), IColumnCipher/ColumnCipher/ColumnContext, BlindIndex, the options and the errors,
with unit, guard and property tests (round trip, nonce uniqueness per write, tampered tag, wrong tenant/table/column AAD, wrong key version).

KEY RULES:
- The cipher is synchronous and allocation-conscious; key buffers are zeroed with CryptographicOperations.ZeroMemory when evicted.
- Never fall back to plaintext on any failure; throw typed exceptions that carry the error code and tenant only.
- No EncinaError.Message or plaintext in logs, exceptions or activity tags.
- XML docs on all public APIs; PublicAPI.Unshipped.txt; zero warnings.

REFERENCE FILES:
- src/Encina.Security.Encryption/Algorithms/AesGcmFieldEncryptor.cs
- src/Encina.Messaging.Encryption/Attributes/EncryptedFieldAttribute.cs
- the plan of #1250 (Design Choices 1, 4, 6, 7 and 8)
```

</details>

---

### Phase 2: Key management and cache

> **Goal**: Tenant data keys are created, wrapped, stored, cached and rotated.

<details>
<summary><strong>Tasks</strong></summary>

1. **`IWrappedKeyStore.cs`**: `GetAsync(tenantId, purpose, version)`, `GetCurrentAsync(tenantId, purpose)`, `TryAddCurrentAsync(WrappedKeyRecord)` (returns the existing current record when the unique constraint is hit), `RetireAsync(tenantId, purpose, version)`, `ListAsync(tenantId, purpose)`; all `ValueTask<Either<EncinaError, ...>>`.
2. **`InMemoryWrappedKeyStore.cs`** (tests and development; the event-sourced no-InMemory rule of AGENTS.md §3 does not apply to this package).
3. **`TenantDataKeyService.cs : ITenantDataKeyService`**: `GetCurrentKeyAsync` reads the current record, or generates a 256-bit key with `RandomNumberGenerator`, wraps it through `IKeyWrapper` with `KekIdTemplate`, `TryAddCurrentAsync`, and unwraps; `GetKeyAsync(version)`; `RotateAsync` creates a new current version and retires the old one. `RewrapAsync(tenantId, newKekId)`, which re-wraps every record under a new master key without touching data, is a later slice (2026-12-24), not part of PR 3.
4. **`ColumnKeyCache.cs : IColumnKeyCache`** (`TryGet(tenantId, purpose, version, out DataKey)`, `Set`, absolute expiry from `TimeProvider`) and **`ColumnKeyWarmupService.cs`** (`BackgroundService` over a `PeriodicTimer` with `KeyRefreshInterval`: at start and on every tick it loads the current key of every tenant returned by `IColumnEncryptionTenantSource` (choice 9) plus the default tenant, and re-unwraps every key already in the cache; it catches per iteration and logs by code, a failure is retried at the next tick, never fatal for the host unless `FailStartupOnWarmupError` is set).
4a. **`IColumnEncryptionTenantSource.cs`** and its default implementation (default tenant plus tenants ensured at runtime); the guide shows the adapter over `ITenantStore` for applications using `Encina.Tenancy`.
5. **`ColumnKeyEnsurer.cs`**: `ValueTask EnsureAsync(string tenantId, CancellationToken)` used by the provider hooks (Phase 6-9).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```
You are implementing Phase 2 of issue #1250 in Encina: tenant data key management.

CONTEXT:
- Phase 1 created IKeyWrapper, IColumnCipher, ColumnContext and the options in src/Encina.Security.Encryption/.
- Encina.Security.Encryption references only Encina (choice 9): the current tenant comes from IRequestContextAccessor
  (IRequestContext.TenantId) with MultiTenancyMarker for fail closed, as DeadLetterManager does; the warm-up tenant list comes from
  IColumnEncryptionTenantSource. Do not add a reference to Encina.Tenancy.
- The first current key of a tenant must be created atomically: the store's unique constraint decides the winner, the loser reads it.

TASK:
Create IWrappedKeyStore, InMemoryWrappedKeyStore, TenantDataKeyService (current/get/rotate), ColumnKeyCache,
ColumnKeyWarmupService and ColumnKeyEnsurer, with unit tests using FakeTimeProvider and a fake IKeyWrapper (concurrent first-key
creation yields one current key; rotation keeps old versions readable).

KEY RULES:
- Time from TimeProvider; all I/O async with CancellationToken; Either results.
- Key material only in the in-process cache, never in ICacheProvider; zero buffers on eviction.
- The warm-up service is a PeriodicTimer loop with KeyRefreshInterval < KeyCacheDuration; it never lets an exception escape its loop
  or startup; failures are logged by error code.
- RotateAsync retires the old current record and inserts the new one in one store transaction.
- Tenancy off: use ColumnEncryptionOptions.DefaultTenantId; tenancy on and no tenant: Left(encryption.tenant_required).

REFERENCE FILES:
- src/Encina/Abstractions/IRequestContextAccessor.cs, src/Encina/Abstractions/MultiTenancyMarker.cs
- src/Encina.Messaging/DeadLetter/DeadLetterManager.cs (fail-closed tenant pattern)
- src/Encina.Security.Encryption/InMemoryKeyProvider.cs
- src/Encina.Security.Secrets/Rotation/SecretRotationCoordinator.cs
```

</details>

---

### Phase 3: KMS wrappers (AWS KMS and Azure Key Vault)

> **Goal**: Real KMS wrapping on the cloud triangle.

<details>
<summary><strong>Tasks</strong></summary>

1. **`src/Encina.Security.Encryption.AwsKms/`**: `AwsKmsKeyWrapper : IKeyWrapper` using `Encrypt` and `Decrypt` of the KMS client (data key sizes are well under the 4096-byte limit), `AwsKmsWrapperOptions` (region, endpoint override for LocalStack; no secrets in options, credentials come from the SDK chain), validator, `AddEncinaColumnEncryptionAwsKms()`, log messages, README, PublicAPI.
2. **`src/Encina.Security.Encryption.AzureKeyVault/`**: `AzureKeyVaultKeyWrapper` using `CryptographyClient.WrapKeyAsync` / `UnwrapKeyAsync` (`RsaOaep256`, choice 11), options, validator, DI, README.
3. **`LocalKeyWrapper`** in the core package for development and tests (PR 4): RFC 5649 through `Aes.EncryptKeyWrapPadded` / `Aes.DecryptKeyWrapPadded` (.NET 10 BCL, fact 9), `Algorithm = "AES-KWP"`; refuses to start outside the Development environment (the environment alone decides); unit tests with the RFC 5649 section 6 vectors and a tampered wrapped key that fails to unwrap.
4. Dependencies: `AWSSDK.KeyManagementService` and `Azure.Security.KeyVault.Keys` are already in `Directory.Packages.props`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```
You are implementing Phase 3 of issue #1250 in Encina: the AWS KMS and Azure Key Vault key wrappers.

CONTEXT:
- IKeyWrapper (Phase 1) wraps a given data key; the existing providers in src/Encina.Messaging.Encryption.AwsKms and .AzureKeyVault
  generate a fresh key on every call (bug #2386) and must NOT be reused.
- Fixtures: LocalStackFixture (collection Cloud-LocalStack). Key Vault keys have no emulator: fake CryptographyClient.

TASK:
Create the two packages (LocalKeyWrapper already exists from PR 4) with options validators, DI (TryAdd), log messages, READMEs, contract tests that wrap then
unwrap through each wrapper, and the LocalStack integration test for AWS KMS.

KEY RULES:
- Wrap and unwrap the SAME key bytes; a test proves unwrap(wrap(k)) == k and that two wraps of one key differ only in the wrapped bytes.
- Bind the KeyWrapContext; a test proves that unwrap with another purpose, tenant or key id fails.
- Options hold no secret; if one is added it is [JsonIgnore] with a ToString() override.
- Provider failures return Left with encryption.* codes; log exception type via ForLogging(), never the message.
- Register the assemblies in EncinaEventIdAllocationTests if they log (SecurityColumnEncryption range).

REFERENCE FILES:
- src/Encina.Messaging.Encryption.AwsKms/AwsKmsKeyProvider.cs (client wiring only)
- src/Encina.Security.Secrets.AzureKeyVault/ (package layout, options validator)
- tests/Encina.TestInfrastructure/Fixtures/LocalStackFixture.cs
```

</details>

---

### Phase 4: Configuration, DI and health

> **Goal**: `AddEncinaColumnEncryption` registers everything it resolves.

<details>
<summary><strong>Tasks</strong></summary>

1. **`ServiceCollectionExtensions.AddEncinaColumnEncryption(Action<ColumnEncryptionOptions>)`** in `Encina.Security.Encryption`: registers options (validated at start-up), `IColumnCipher`, `IColumnKeyCache`, `ITenantDataKeyService`, `ColumnKeyEnsurer`, `ColumnKeyWarmupService`, `InMemoryWrappedKeyStore` as a `TryAdd` default that **a provider store registered in any order replaces** (AGENTS.md §3), and the health check.
2. **`ColumnEncryptionHealthCheck`** (model: `EncryptionHealthCheck`, `DefaultName = "encina-column-encryption"`, tags `["encina", "encryption", "ready"]`): wraps and unwraps a probe key; unhealthy returns the error code only.
3. DI test with `ValidateOnBuild` and `ValidateScopes`, store registered before and after.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```
You are implementing Phase 4 of issue #1250 in Encina: registration and the health check for column encryption.

CONTEXT:
- Existing registration: src/Encina.Security.Encryption/ServiceCollectionExtensions.cs; health check: Health/EncryptionHealthCheck.cs.
- AGENTS.md §3: an AddEncina* method registers every option type and dependency it resolves; a database store wins over the in-memory
  default in any registration order without overriding the application's own registration.

TASK:
Add AddEncinaColumnEncryption, the options validation, the health check and the DI tests.

KEY RULES:
- TryAdd for defaults; the in-memory key store is replaced by a provider store regardless of order.
- Outside Development, start-up fails when no wrapper is registered, or only the in-memory store or LocalKeyWrapper is; there is no switch.
- Health results carry codes only.

REFERENCE FILES:
- src/Encina.Security.Encryption/ServiceCollectionExtensions.cs
- src/Encina.Security.Encryption/Health/EncryptionHealthCheck.cs
- src/Encina.Security.Secrets/Health/SecretsHealthCheck.cs
```

</details>

---

### Phase 5: Wrapped key stores and scripts (10 providers)

> **Goal**: `IWrappedKeyStore` on every database provider, with a unique constraint.

<details>
<summary><strong>Tasks</strong></summary>

1. **ADO.NET** (`Encina.ADO.SqlServer`, `.PostgreSQL`, `.MySQL`): `ColumnEncryption/WrappedKeyStoreADO.cs`; scripts add table `EncinaDataKeys` with `UNIQUE (TenantId, Purpose, Version)` and the one-current-row constraint of choice 2: a filtered unique index on SQL Server, a partial unique index on PostgreSQL, and on MySQL the stored generated column `CurrentMarker` (`CASE WHEN State = 'Current' THEN 1 END`) with a unique index on (`TenantId`, `Purpose`, `CurrentMarker`). There is no application-level fallback.
2. **Dapper** (3): `ColumnEncryption/WrappedKeyStoreDapper.cs`, same SQL as ADO.NET adapted to Dapper.
3. **EF Core** (`Encina.EntityFrameworkCore`): `ColumnEncryption/WrappedKeyStoreEF.cs` and `WrappedKeyRecordConfiguration` (SqlServer, PostgreSQL, MySQL share the model).
4. **MongoDB**: `ColumnEncryption/WrappedKeyStoreMongoDB.cs` with a unique compound index on (`TenantId`, `Purpose`, `Version`) and a unique index on (`TenantId`, `Purpose`) with `partialFilterExpression: { State: "Current" }`, created by `MongoDbIndexCreator`.
5. SQL differences follow AGENTS.md §5: SQL Server `@param`, `bit`, native GUID; PostgreSQL case-sensitive identifiers, `true/false`; MySQL backticks, `0/1`. First-key creation uses `INSERT` and treats a duplicate-key error as "someone else won", then reads.
6. All calls async with a `CancellationToken` (`OpenAsync`, `ExecuteNonQueryAsync`).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```
You are implementing Phase 5 of issue #1250 in Encina: IWrappedKeyStore for one provider family (the pull request you were given).

CONTEXT:
- IWrappedKeyStore and WrappedKeyRecord are in src/Encina.Security.Encryption/ (Phase 2).
- Store naming (AGENTS.md §4): WrappedKeyStoreADO / WrappedKeyStoreDapper / WrappedKeyStoreEF / WrappedKeyStoreMongoDB, in a
  ColumnEncryption/ folder of the provider package. The satellite DI AddEncinaColumnEncryption{Provider}() uses TryAdd.
- Provider schema scripts live in each package's Scripts/ folder (see the outbox scripts as a model).

TASK:
Implement the store, the DDL and the DI for each provider of your family, with unit tests and integration tests on the shared
database collection fixtures (concurrent first-key creation from two tasks yields exactly one current key).

KEY RULES:
- Async with CancellationToken; never IDbConnection.Open(); Either results; duplicate key is not an error but a lost race.
- Use the family's shared [Collection("<Family>-<Database>")] fixture, ClearAllDataAsync in InitializeAsync; never a per-class fixture.
- Keep all 3 relational dialects consistent; the wrapped key bytes are binary columns (varbinary/bytea/LONGBLOB).
- One current row per tenant and purpose is a database constraint on every provider (MySQL: stored generated column plus unique
  index); never an application-level check. Rotation runs retire and insert in one transaction.

REFERENCE FILES:
- src/Encina.ADO.SqlServer/Outbox/OutboxStoreADO.cs and Scripts/
- src/Encina.EntityFrameworkCore/Outbox/OutboxStoreEF.cs
- src/Encina.MongoDB/Outbox/OutboxStoreMongoDB.cs and MongoDbIndexCreator.cs
```

</details>

---

### Phase 6: EF Core converters (3 providers)

> **Goal**: `[EncryptedField]` properties are ciphertext in SqlServer, PostgreSQL and MySQL through EF Core.

<details>
<summary><strong>Tasks</strong></summary>

1. **`Encina.EntityFrameworkCore/ColumnEncryption/EncryptedFieldConvention.cs`**: `modelBuilder.UseColumnEncryption(serviceProvider)` scans entity properties for `[EncryptedField]` and applies `EncryptedStringConverter` (string to `byte[]`), `EncryptedBytesConverter` and, for `BlindIndex = true`, a shadow property `<Name>_bidx` kept in sync by the interceptor.
2. **Converters** call `IColumnCipher` with `ColumnContext(tenant, table, column)`; the tenant is read from `IRequestContextAccessor` at conversion time (choice 9); the converter instance holds the cipher through the model's service provider, not a static.
3. **`ColumnEncryptionInterceptor`** (`SaveChangesInterceptor` and `DbCommandInterceptor`): `SavingChangesAsync` and `ReaderExecutingAsync` await `ColumnKeyEnsurer.EnsureAsync(tenant)` before any conversion runs; the synchronous `SavingChanges` and `ReaderExecuting` do not fetch (no blocking, choice 1): they check the cache and throw `ColumnEncryptionKeyUnavailableException` on a miss, which the refresh loop makes rare.
4. **`WhereEncryptedEquals`** extension for blind-index equality queries.
5. #857 is closed by this pull request.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 6</strong></summary>

```
You are implementing Phase 6 of issue #1250 in Encina: EF Core value converters for [EncryptedField].

CONTEXT:
- Converter pattern: src/Encina.EntityFrameworkCore/Converters/UuidV7IdConverter.cs. Converters are synchronous (Design Choice 1):
  the interceptor ensures keys asynchronously before conversion; IColumnCipher reads the warmed cache.
- Tenant: IRequestContextAccessor (IRequestContext.TenantId); MultiTenancyMarker means fail closed; tenancy off uses
  ColumnEncryptionOptions.DefaultTenantId.
- Synchronous SaveChanges/ToList hooks never block on the KMS: cache only, typed exception on a miss.
- Integration fixtures: EFCoreSqlServerFixture, EFCorePostgreSqlFixture, EFCoreMySqlFixture ([Collection("EFCore-...")]).

TASK:
Implement the convention, the converters, the interceptor and WhereEncryptedEquals, plus tests: ciphertext in the table and plaintext
through the application on the three EF Core providers (scenario S20), tenant A key cannot decrypt tenant B's row, ciphertext differs
per write, blind-index equality query, and a missing key fails closed (no plaintext written).

KEY RULES:
- Never write plaintext when a key is unavailable; throw the typed exception; the interceptor converts nothing silently.
- Columns map to binary types (varbinary(max), bytea, longblob); the model snapshot/migrations are the application's concern.
- EF Core only: no provider-specific SQL in the converter; per-provider differences stay in column type mapping.

REFERENCE FILES:
- src/Encina.EntityFrameworkCore/Converters/
- src/Encina.EntityFrameworkCore/Caching/QueryCacheInterceptor.cs (interceptor registration style)
- tests/Encina.IntegrationTests/EFCore/ (collections and fixtures)
```

</details>

---

### Phase 7: Dapper (3 providers)

> **Goal**: The Dapper repositories encrypt and decrypt marked columns; custom queries have a helper.

<details>
<summary><strong>Tasks</strong></summary>

1. **`Encina.Dapper.{SqlServer,PostgreSQL,MySQL}/ColumnEncryption/ColumnProtectorDapper.cs`**: reads `[EncryptedField]` properties once per entity type (compiled accessors), exposes `Protect(entity)`/`Unprotect(entity)` and parameter helpers.
2. **`EntityMappingBuilder` / `IEntityMapping`** record the encrypted columns; **`FunctionalRepositoryDapper`** applies the protector when it binds insert and update parameters and after it maps rows, after awaiting `ColumnKeyEnsurer`.
3. Public `ColumnProtector<T>` for hand-written queries; XML docs with an example.
4. Blind index: parameter helper `BlindIndexParameter(value)`; shadow column `<Name>_bidx` written by `Protect`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 7</strong></summary>

```
You are implementing Phase 7 of issue #1250 in Encina: column encryption in the Dapper providers (SqlServer, PostgreSQL, MySQL).

CONTEXT:
- Dapper type handlers are keyed by CLR type, so they cannot select a property (Design Choice 5); the entity mapping layer
  (src/Encina.Dapper.SqlServer/Repository/EntityMappingBuilder.cs, IEntityMapping.cs, FunctionalRepositoryDapper.cs) is the hook.
- Fixtures: [Collection("Dapper-SqlServer")], "Dapper-PostgreSQL", "Dapper-MySQL" with SqlServerFixture, PostgreSqlFixture, MySqlFixture.

TASK:
Implement ColumnProtectorDapper per provider and the repository integration; tests per provider: ciphertext in the table, plaintext
through the repository, tenant isolation, missing key fails closed, blind-index equality parameter.

KEY RULES:
- The three provider packages stay consistent (same public API, same behavior; only SQL dialect differs).
- Async only; await ColumnKeyEnsurer before the synchronous protect/unprotect.
- No reflection on the hot path after the first call per type.

REFERENCE FILES:
- src/Encina.Dapper.SqlServer/Repository/FunctionalRepositoryDapper.cs
- src/Encina.Dapper.SqlServer/TypeHandlers/ (handler registration pattern)
- tests/Encina.IntegrationTests/Dapper/
```

</details>

---

### Phase 8: ADO.NET (3 providers)

> **Goal**: The ADO.NET repositories and helpers encrypt marked columns.

<details>
<summary><strong>Tasks</strong></summary>

1. **`Encina.ADO.{SqlServer,PostgreSQL,MySQL}/ColumnEncryption/ColumnProtectorADO.cs`**: the same protector as Phase 7, with `DbParameter` and `DbDataReader` helpers (`AddEncrypted`, `GetEncryptedString(reader, ordinal)`).
2. The ADO.NET packages have their own `Repository/EntityMappingBuilder.cs` (for example `src/Encina.ADO.SqlServer/Repository/EntityMappingBuilder.cs`): the builder records the encrypted columns, and the ADO.NET repositories apply the protector when they bind parameters and map rows, after awaiting `ColumnKeyEnsurer`, as in Phase 7.
3. Tests per provider as in Phase 7.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 8</strong></summary>

```
You are implementing Phase 8 of issue #1250 in Encina: column encryption in the ADO.NET providers (SqlServer, PostgreSQL, MySQL).

CONTEXT:
- Phase 7 created the protector shape for Dapper; ADO.NET has no ORM, so the protector offers DbParameter and DbDataReader helpers,
  and the ADO repositories use their own Repository/EntityMappingBuilder.cs to know the encrypted columns.
- Fixtures: [Collection("ADO-SqlServer")], "ADO-PostgreSQL", "ADO-MySQL".

TASK:
Implement ColumnProtectorADO per provider, apply it in the ADO repositories where they bind and read entity columns, and add
unit, guard, contract and integration tests mirroring Phase 7.

KEY RULES:
- Async DB calls with CancellationToken (OpenAsync, ExecuteReaderAsync); never IDbConnection.Open().
- Same public API and behavior across the three providers; dialect differences only in SQL.
- Fail closed; no plaintext fallback.

REFERENCE FILES:
- src/Encina.ADO.SqlServer/Repository/EntityMappingBuilder.cs and the repository classes; Outbox/OutboxStoreADO.cs for the ADO style
- the Phase 7 section of this plan
```

</details>

---

### Phase 9: MongoDB

> **Goal**: Marked members are BSON binary in the collection and plaintext in the application.

<details>
<summary><strong>Tasks</strong></summary>

1. **`Encina.MongoDB/ColumnEncryption/EncryptedFieldSerializer.cs`** (`IBsonSerializer<string>` and bytes variant) calling `IColumnCipher`; tenant and table (collection) names from the serialization context.
2. **`EncryptedFieldConventionPack`** registered by `AddEncinaColumnEncryptionMongoDB()`: member serializer for `[EncryptedField]` members; blind index stored in `<name>_bidx`.
3. **Ensure hook**: the Encina MongoDB repository awaits `ColumnKeyEnsurer` before operations; `MongoDbIndexCreator` creates the index on `<name>_bidx`.
4. Tests: S20 on MongoDB (ciphertext as BinData in the document), tenant isolation, fail closed.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 9</strong></summary>

```
You are implementing Phase 9 of issue #1250 in Encina: column encryption for MongoDB.

CONTEXT:
- Package Encina.MongoDB (src/Encina.MongoDB/); index creation: MongoDbIndexCreator.cs; fixture: MongoDbFixture (shared collection).
- BSON serializers are synchronous (Design Choice 1); keys are ensured asynchronously beforehand.

TASK:
Implement the serializer, the convention pack, DI, the ensure hook and the tests described.

KEY RULES:
- Register the convention pack once and idempotently; no global mutable state beyond that.
- Fail closed; no plaintext fallback; typed exceptions with code and tenant only.
- Shared [Collection] fixture; ClearAllDataAsync in InitializeAsync.

REFERENCE FILES:
- src/Encina.MongoDB/MongoDbIndexCreator.cs
- src/Encina.MongoDB/Outbox/OutboxStoreMongoDB.cs
```

</details>

---

### Phase 10: Cross-cutting integration

> **Goal**: The matrix items marked included.

<details>
<summary><strong>Tasks</strong></summary>

1. **Caching**: the bounded in-process key cache (done in Phase 2); no `ICacheProvider` use for key material.
2. **Resilience**: `ResilientKeyWrapper` decorator (retry and circuit breaker on transient KMS errors, pattern `ResilientSecretReaderDecorator`), registered when `Encina.Resilience` is present (ADR-055).
3. **Validation**: options validated at start-up (Phase 4); the attribute is validated by the convention (a non-string, non-byte property is a model error naming the property).
4. **Tenancy**: Phases 1-2.
5. **Audit trail**: key creation, rotation, rewrap and unwrap failures are audited through `IOperationAuditStore` (`src/Encina.Security.Audit/Abstractions/IOperationAuditStore.cs`) as events with tenant, purpose, key version and outcome; never key material.
6. **Deferred**: distributed locks (not needed, Design Choice 2), idempotency, module isolation, transactions (matrix).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 10</strong></summary>

```
You are implementing Phase 10 of issue #1250 in Encina: resilience and audit for the key wrapper and key service.

CONTEXT:
- Resilience decorator model: src/Encina.Security.Secrets/Resilience/ResilientSecretReaderDecorator.cs; audit: IOperationAuditStore.
- Audit events never carry key material or plaintext; they carry tenant id, purpose, version and outcome.

TASK:
Add ResilientKeyWrapper and the audit recording in TenantDataKeyService, with tests for transient failures and for audit content.

KEY RULES:
- A Left is never swallowed; exhausted retries return the last Left; audit failures are logged by code and do not hide the operation outcome.
- Log exception types via ForLogging(); never EncinaError.Message.

REFERENCE FILES:
- src/Encina.Security.Secrets/Auditing/SecretAuditRecorder.cs
- docs/architecture/adr/055-resilience-family.md
```

</details>

---

### Phase 11: Observability

> **Goal**: Spans, metrics and logs with the tenant as an attribute and nothing sensitive.

<details>
<summary><strong>Tasks</strong></summary>

1. **EventIds**: register `public static readonly (int Min, int Max) SecurityColumnEncryption = (6200, 6249);` in `EventIdRanges.cs` and add the assemblies (`Encina.Security.Encryption`, `.AwsKms`, `.AzureKeyVault`) to `EncinaEventIdAllocationTests`; `Diagnostics/ColumnEncryptionLogMessages.cs` packed from 6200.
2. **Meter/ActivitySource** (existing source `Encina.Security.Encryption` in `EncryptionDiagnostics.cs`): counters `encina.encryption.operations` (tags: provider family, operation), `encina.encryption.unwrap_failures`; span `encina.encryption.unwrap_key` with `encina.tenant_id`; no key ids that reveal secrets, no plaintext.
3. **Test**: an in-memory exporter test asserting the tenant attribute and the absence of plaintext, key material and data subject identifiers in tags, metrics and logs (AC-044).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 11</strong></summary>

```
You are implementing Phase 11 of issue #1250 in Encina: observability for column encryption.

CONTEXT:
- ADR-021 / AGENTS.md §7: register the range first; add the assemblies to EncinaEventIdAllocationTests; pack IDs sequentially.
- Existing diagnostics: src/Encina.Security.Encryption/Diagnostics/EncryptionDiagnostics.cs.

TASK:
Register SecurityColumnEncryption 6200-6249, write the log messages, counters and spans, wire them in the key service and the cipher
(cache hit/miss counters only, never per-row spans), and add the exporter test.

KEY RULES:
- No per-row activities (hot path); counters only for rows, spans only for KMS calls.
- Bounded tag values; no plaintext, key material, key ids of secrets or subject identifiers.

REFERENCE FILES:
- src/Encina/Diagnostics/EventIdRanges.cs
- tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs
```

</details>

---

### Phase 12: Testing

> **Goal**: Every flag at its target on each package, 10 providers covered.

<details>
<summary><strong>Tasks</strong></summary>

| Flag | Scope | Per-file target and justification |
|------|-------|-----------------------------------|
| Unit | cipher, key service, cache, warm-up, wrappers, protectors, converters, serializers | 90 for `ColumnCipher`, `TenantDataKeyService`, `ColumnKeyCache`: pure logic with fakes and `FakeTimeProvider`; 80 for provider glue |
| Guard | every public method with parameters in all new types | 90 |
| Contract | `IWrappedKeyStore` across the 10 stores; `IKeyWrapper` across AWS, Azure, local; same round-trip contract on every provider | 85: real implementations |
| Property | encrypt-decrypt round trip, ciphertext differs per write, AAD mismatch always fails, blind index deterministic per key | 75: invariants of the crypto core |
| Integration | 10 providers: ciphertext in the table, plaintext through the application (S20), tenant isolation, concurrent first-key creation, rotation then read of old rows; AWS KMS on LocalStack | real databases, shared `[Collection]` fixtures, never a `.md` justification |
| Benchmark | converter overhead per field (hot path on every read and write) | implemented with `BenchmarkSwitcher.FromAssembly`, results in `artifacts/performance/` |
| Load | `.md` justification: no concurrent state beyond the cache, covered by the concurrency integration test | |

- Update the manifests of `Encina.Security.Encryption`, the two new packages and the nine provider packages plus `Encina.MongoDB`; run the coverage report and the CRAP gate on changed methods (AGENTS.md §9).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 12</strong></summary>

```
You are implementing Phase 12 of issue #1250 in Encina: the complete test suite across 10 providers.

CONTEXT:
- Per-flag coverage is measured independently from .github/coverage-manifest/{Package}.json; tests must execute real package code.
- Scenario S20 of SPEC-002: ciphertext in the table and plaintext through the application.

TASK:
Complete the tests described in the table, the benchmark and the load justification, update the manifests and report measured
per-flag coverage and CRAP for the changed methods.

KEY RULES:
- All 10 providers have integration tests on shared [Collection] fixtures; never IClassFixture for database fixtures.
- No Thread.Sleep; no reflection-only tests; builders for test data; Shouldly through Encina.Testing.Shouldly.
- Benchmarks use BenchmarkSwitcher.FromAssembly and materialize results.

REFERENCE FILES:
- tests/Encina.IntegrationTests/**/Collections.cs
- docs/testing/coverage-measurement-methodology.md
```

</details>

---

### Phase 13: Documentation and finalization

> **Goal**: Everything the prompt lists, including the ADR.

<details>
<summary><strong>Tasks</strong></summary>

1. XML docs on all new public APIs; `PublicAPI.Unshipped.txt` for every touched package.
2. `changelog.d/1250-column-encryption.added.md` and a `changed` fragment for the moved attribute.
3. ADR (next free number; 066 on 2026-11-11 per the ADR registry of the plan batch; reserved in the ADR index when work starts): the synchronous-cache model, key table, wrapper packages, format.
4. Package READMEs (core update, two new); `docs/features/column-encryption.md` (usage, query limits of the blind index, rotation, re-saving existing plaintext, KMS setup, and that a key service which never releases the key is stronger than a master key read through `Encina.Security.Secrets`); `docs/INVENTORY.md`; `ROADMAP.md`.
5. Close #857 with the Phase 6 pull request; open a follow-up for #2386 to use `IKeyWrapper`.
6. `dotnet build --configuration Release` with 0 warnings, `dotnet test`, every flag at target.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 13</strong></summary>

```
You are implementing Phase 13 of issue #1250 in Encina: documentation and finalization.

CONTEXT:
- Documentation is written by docs-writer; changelog fragments and PublicAPI lines by mechanical-fixer.

TASK:
Produce the documentation list, verify every identifier against src/, and run the build and the tests.

KEY RULES:
- Never edit CHANGELOG.md; coverage figures only through covref markers; English only; no emojis; no private client names.

REFERENCE FILES:
- .claude/skills/encina-docs/SKILL.md
- docs/architecture/adr/index.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Reference | Relevance |
|--------|-----------|-----------|
| GDPR | Art. 32 (security of processing: encryption of personal data) | Therapist notes and OAuth refresh tokens must be ciphertext at rest |
| SPEC-002 | REQ-055, REQ-020, AC-039, AC-020, scenario S20, DEC-011 (e) | Scope and acceptance |
| SPEC-002 | REQ-061 / AC-043 | Keys scoped per tenant; a key of tenant A cannot decrypt tenant B |
| SPEC-002 | REQ-062 / AC-044 | Instrumentation without plaintext or identifiers |
| NIST SP 800-38D | AES-GCM: 96-bit nonce, 128-bit tag, associated data; section 8.3: at most 2^32 invocations per key with random nonces | Format and AAD; the per-value subkey of choice 8 |
| RFC 5869 | HKDF | Per-value subkey derivation (choice 8) |
| RFC 5649, RFC 3394 (NIST SP 800-38F) | AES Key Wrap with and without padding; in the .NET 10 BCL | `LocalKeyWrapper` and its test vectors |
| NIST SP 800-57 | Key management: key hierarchy, rotation, wrapping | DEK and KEK model |
| Comparable products | SQL Server Always Encrypted, PostgreSQL pgcrypto, AWS Encryption SDK, Azure Key Vault wrap | Provider-specific alternatives rejected for provider coherence (AGENTS.md §3) |
| AGENTS.md §3, §5 | Fail closed, async DB calls, registration completeness, 10 database providers | Rules applied |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| IFieldEncryptor and AesGcmFieldEncryptor | src/Encina.Security.Encryption/Abstractions/IFieldEncryptor.cs, src/Encina.Security.Encryption/Algorithms/AesGcmFieldEncryptor.cs | AES-GCM primitive (12-byte nonce) to mirror |
| IKeyProvider | src/Encina.Security.Encryption/Abstractions/IKeyProvider.cs | key lookup contract; not enough for wrapped keys |
| AwsKmsKeyProvider and AzureKeyVaultKeyProvider | src/Encina.Messaging.Encryption.AwsKms/AwsKmsKeyProvider.cs, src/Encina.Messaging.Encryption.AzureKeyVault/AzureKeyVaultKeyProvider.cs | KMS client wiring only; they return a fresh data key on every call (#2386) |
| ITenantKeyResolver | src/Encina.Messaging.Encryption/Abstractions/ITenantKeyResolver.cs | tenant to KMS key id convention |
| EncryptedFieldAttribute (orphan, #857) | src/Encina.Messaging.Encryption/Attributes/EncryptedFieldAttribute.cs | the marker; moves to Encina.Security.Encryption |
| EncryptionHealthCheck | src/Encina.Security.Encryption/Health/EncryptionHealthCheck.cs | model for the KMS reachability check |
| Converters | src/Encina.EntityFrameworkCore/Converters/ | EF Core value converter pattern |
| TypeHandlers, EntityMappingBuilder, FunctionalRepositoryDapper | src/Encina.Dapper.SqlServer/TypeHandlers/, src/Encina.Dapper.SqlServer/Repository/ (also PostgreSQL and MySQL) | Dapper mapping hook |
| IRequestContextAccessor and MultiTenancyMarker | src/Encina/Abstractions/ | current tenant and fail closed (choice 9) |
| ITenantStore | src/Encina.Tenancy/Abstractions/ITenantStore.cs | source of the documented warm-up adapter (choice 9); not referenced by the core package |
| Aes.EncryptKeyWrapPadded, HKDF, AesGcm | .NET 10 BCL, System.Security.Cryptography | LocalKeyWrapper (RFC 5649), per-value subkey, cipher |
| MongoDbIndexCreator | src/Encina.MongoDB/MongoDbIndexCreator.cs | unique index for the key collection and the blind index |
| ResilientSecretReaderDecorator and SecretAuditRecorder | src/Encina.Security.Secrets/Resilience/, src/Encina.Security.Secrets/Auditing/ | models for the wrapper decorator and audit recording |
| IOperationAuditStore | src/Encina.Security.Audit/Abstractions/IOperationAuditStore.cs | audit of key lifecycle events |
| LocalStackFixture and shared database fixtures | tests/Encina.TestInfrastructure/Fixtures/, tests/Encina.IntegrationTests/**/Collections.cs | AWS KMS test; ciphertext-in-table tests on 10 providers |
| EventIdRanges | src/Encina/Diagnostics/EventIdRanges.cs | register SecurityColumnEncryption 6200-6249 first |
| Security.Encryption coverage manifest | .github/coverage-manifest/Encina.Security.Encryption.json | per-file targets |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Security.Encryption` and its two KMS packages | `SecurityColumnEncryption` 6200-6249 (new) | Core 6200-6224, AWS KMS 6225-6236, Azure Key Vault 6237-6249 |
| Provider packages (ADO, Dapper, EF Core, MongoDB) | existing ranges (3000-3499) | Key stores log nothing new; failures return `Left` |
| Family of plans | 6000-6049 claim check (#599, #122), 6050-6149 storage (#1239), 6150-6199 claim check providers (#122) | Disjoint, in the family block 6000-6249 of the batch registry |

### Open Questions to Verify During Implementation

| Question | How to verify |
|----------|---------------|
| Does the MySQL EF Core provider in use express the stored generated column and its unique index of choice 2 in `WrappedKeyRecordConfiguration`? | Build the model on the `EFCore-MySQL` collection; if the provider cannot, the EF Core MySQL table is created by the same DDL script as ADO.NET MySQL |
| Does EF Core's model cache keep one converter instance per model (so the cipher must come from the service provider)? | Test two contexts with different tenants in one process |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| New production files in Encina.Security.Encryption (column cipher, key service, key wrapper, wrapped key store abstraction and in-memory store, blind index, options, errors, key cache, warm-up service) | 12 | |
| KMS wrapper implementations (AWS KMS, Azure Key Vault) | 2 | plus package scaffolding counted in documentation |
| Wrapped key store implementations: ADO.NET 3, Dapper 3, EF Core 3, MongoDB 1 | 10 | |
| Converters and handlers: EF Core 1 package-level converter plus convention, Dapper 3 protectors, ADO.NET 3 protectors, MongoDB 1 serializer and convention | 9 | |
| SQL scripts for the key table (SqlServer, PostgreSQL, MySQL, ADO and Dapper share) | 6 | |
| Diagnostics (log messages, activity source, metrics, health check) | 4 | |
| Modified existing files (EncryptedFieldAttribute move, EventIdRanges, EncinaEventIdAllocationTests, ServiceCollectionExtensions, PublicAPI.Unshipped.txt) | 8 | |
| Unit tests | 20 | |
| Guard tests | 6 | |
| Contract tests | 4 | |
| Property tests | 3 | |
| Integration tests | 10 | one per provider |
| Benchmark tests | 1 | |
| Load justification file | 1 | |
| Documentation | 7 | |
| Coverage manifest edits | 12 | |
| Total | 115 | Distinct files; the per-PR table under Implementation Phases counts 211 file changes over pull requests 1-18 (about 25 more in 19 and 20), because PublicAPI files, manifests, registrations and `EncinaEventIdAllocationTests.cs` change in several |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```
PROJECT CONTEXT:
You are implementing issue #1250 in Encina (.NET 10, C# 14, nullable enabled, pre-1.0, no backward compatibility): column-level
encryption at rest for [EncryptedField] properties on the 10 database providers (SPEC-002 REQ-055, REQ-020). Rules: AGENTS.md.
The blob envelope encryption of issue #1239 consumes ITenantDataKeyService and IKeyWrapper from this plan.

IMPLEMENTATION OVERVIEW:
1. Move EncryptedFieldAttribute to Encina.Security.Encryption; IKeyWrapper, IColumnCipher (synchronous AES-GCM with AAD), BlindIndex.
2. Key management: IWrappedKeyStore, TenantDataKeyService (create, rotate, rewrap), in-process ColumnKeyCache, warm-up and
   refresh-ahead loop, tenant from IRequestContextAccessor (no Encina.Tenancy reference).
3. KMS wrappers: Encina.Security.Encryption.AwsKms and .AzureKeyVault; LocalKeyWrapper for development with RFC 5649
   (Aes.EncryptKeyWrapPadded, .NET 10 BCL).
4. AddEncinaColumnEncryption, options validation, health check.
5. Wrapped key stores on the 10 providers (table EncinaDataKeys with a unique constraint).
6. EF Core convention, converters, interceptor; Dapper and ADO.NET protectors through the mapping layer; MongoDB serializer and convention.
7. Resilience decorator, audit of key lifecycle, observability (SecurityColumnEncryption 6200-6249), tests per flag and provider, docs and ADR.

KEY PATTERNS:
- Synchronous ORM hooks read a warmed in-process key cache; asynchronous ensure hooks fill it; a miss throws a typed exception, never plaintext.
- Value format 0x01 | keyVersion | salt(16) | nonce(12) | tag(16) | ciphertext, HKDF subkey per value, AAD = tenant, table, column.
- One current key per tenant and purpose is a database constraint on all 10 providers (MySQL: stored generated column + unique index).
- Either<EncinaError, T> everywhere except the ORM boundary; no EncinaError.Message or key material in logs, tags or exceptions.
- Fail closed under MultiTenancyMarker; fixed default tenant when tenancy is off; TimeProvider; CancellationToken; no sync DB calls.
- Provider coherence: same public API and behavior on the 10 providers; shared [Collection] fixtures; per-flag coverage; CRAP <= 10.

REFERENCE FILES:
- src/Encina.Security.Encryption/Algorithms/AesGcmFieldEncryptor.cs
- src/Encina.EntityFrameworkCore/Converters/, src/Encina.Dapper.SqlServer/Repository/, src/Encina.MongoDB/MongoDbIndexCreator.cs
- src/Encina.Messaging.Encryption.AwsKms/AwsKmsKeyProvider.cs (what not to reuse)
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ✅ | Phase 2: unwrapped data keys in a bounded in-process cache with absolute expiry; deliberately not `ICacheProvider` (key material must not reach a distributed cache) |
| 2 | OpenTelemetry | ✅ | Phase 11: counters for operations and unwrap failures, span for KMS unwrap with the tenant id; no per-row spans |
| 3 | Structured Logging | ✅ | Phase 11: EventIds 6200-6249 in the new `SecurityColumnEncryption` range, registered first (ADR-021) |
| 4 | Health Checks | ✅ | Phase 4: KMS reachability by wrapping and unwrapping a probe key |
| 5 | Validation | ✅ | Options validated at start-up; the convention rejects a marked property of an unsupported type |
| 6 | Resilience | ✅ | Phase 10: `ResilientKeyWrapper` retries transient KMS errors (ADR-055) |
| 7 | Distributed Locks | ❌ | First-key creation is atomic through the database unique constraint (Design Choice 2), so no lock |
| 8 | Transactions | ❌ | Each key record is a single-statement write; the data rows use the application's own transaction |
| 9 | Idempotency | ❌ | Not a message or request entry point |
| 10 | Multi-Tenancy | ✅ | Phases 1-2: keys per tenant, AAD binds tenant, fail closed, default tenant when tenancy is off (two-tenant tests, AC-043) |
| 11 | Module Isolation | ❌ | SPEC-002 requires no module scoping; `ModuleId` in messaging stays with #747 |
| 12 | Audit Trail | ✅ | Phase 10: key creation, rotation, rewrap and unwrap failures audited through `IOperationAuditStore` without key material |

---

## Prerequisites & Dependencies

### Advisable before or with this work

- #2386 (the KMS key providers return a fresh key on every call): independent of this plan, but its fix should use `IKeyWrapper`; do not build column encryption on those providers.
- #857 (orphan attributes): closed by Phase 6.
- #1257 (multi-tenancy of the SPEC-002 capabilities): the tenant-scoped keys of this plan are part of the same requirement (REQ-061); if it ships a tenant enumeration first, it can provide the `IColumnEncryptionTenantSource` adapter of choice 9.

### Parallel and follow-up work

- #1239: consumes `ITenantDataKeyService` and `IKeyWrapper` (blob envelope encryption); PR 1-5 of this plan come first.
- Crypto-shredding subject keys (REQ-006, #1191) and temporal audit keys (#5534) consume `IKeyWrapper` and the key service of this plan. The Marten `IWrappedKeyStore` used by `Encina.Marten.GDPR` and `Encina.Audit.Marten` is delivered by the #5534/#1191 work, not by this plan's 10 provider stores.
- Google Cloud KMS: post-1.0 (SPEC-000 §6.1), recorded as the cloud triangle gap.

---

## Next Steps

1. Choice 3 is answered (2026-12-24). The maintainer still answers choices 1, 2, 5, 7, 8, 9, 10 and 11; the answers go into the Maintainer Decisions section.
2. Open the follow-up issue for #2386 to use `IKeyWrapper` (or comment on it) when work starts.
3. Link this plan from #1250; reserve the ADR number in `docs/architecture/adr/index.md`.
4. Implement the v0.14.0 pull requests first, then the others in the order of the cut above; PR 1-5 unblock the #1239 blob encryption.

---

## Maintainer Decisions (2026-12-24, on #5534 and #1191)

- **One key service.** The crypto-shredding keys (#5534 temporal audit keys, #1191 subject keys) use this plan's `IKeyWrapper` and key service. The master key wraps one intermediate key, kept through `IWrappedKeyStore`. The intermediate key wraps those keys in process. It stays in memory for a bounded time.
- **Milestones.** The wrapper pull requests move from v0.17.0 to v0.14.0: PR 1, PR 3, PR 5, the `LocalKeyWrapper` part of PR 4, PR 6, PR 7 and the new PR 19. The rest of the plan stays in v0.17.0.
- **Production wrappers.** AWS KMS, Azure Key Vault, and a master key read through `Encina.Security.Secrets` (`ISecretReader`). The documentation states that a key service which never releases the key (AWS KMS, Azure Key Vault) is the stronger choice.
- **Packages (Design Choice 3, option B).** New `Encina.Security.Encryption.AwsKms` and `Encina.Security.Encryption.AzureKeyVault`.
- **Bound context.** A wrapped key is bound to its purpose, tenant and key id, with a version for that format. A row copied to another subject does not unwrap.
- **Master key id.** It is stored with each wrapped key and is configurable per purpose. Re-wrapping under a new master key is a later slice.
- **No switch.** Outside Development the application does not start without a wrapper. `LocalKeyWrapper` is for Development only and is refused elsewhere.
- **Vault transit.** A wrapper for the Vault transit engine comes later (PR 20, #5808, sub-issue of #1250).
- **Open sequencing point.** PR 5 (registration, start-up check that refuses to start without a wrapper outside Development, and the `SecurityColumnEncryption` EventId range) also moves to v0.14.0, because PR 6 and PR 7 log in that range and #5534 needs the start-up check.

### Shared names (this plan owns them; #1239 consumes the first two)

| Type | Package | Role |
|------|---------|------|
| `IKeyWrapper`, `WrappedKey`, `KeyWrapContext` | `Encina.Security.Encryption` | Wrap and unwrap a data key under a KMS key, bound to purpose, tenant and key id (used by columns here, by blobs in #1239, by crypto-shredding keys in #5534 and #1191) |
| `ITenantDataKeyService`, `DataKey`, `DataKeyPurpose` (`Column`, `BlindIndex`) | `Encina.Security.Encryption` | Current and historical data keys per tenant and purpose; rotation |
| `IWrappedKeyStore`, `WrappedKeyRecord` | `Encina.Security.Encryption` (contract), 10 provider stores | Persistence of wrapped keys with atomic first-key creation |
| `IColumnCipher`, `ColumnContext`, `IColumnKeyCache`, `ColumnKeyWarmupService` | `Encina.Security.Encryption` | Synchronous encrypt and decrypt for converters and serializers |
| `EncryptedFieldAttribute` (moved) | `Encina.Security.Encryption` | The marker (Design Choice 4) |

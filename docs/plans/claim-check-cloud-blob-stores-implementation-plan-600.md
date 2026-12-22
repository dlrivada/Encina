# Implementation Plan: Claim Check Cloud Blob Stores (Azure Blob Storage, AWS S3)

> **Issue**: [#600](https://github.com/dlrivada/Encina/issues/600) (`[FEATURE] IClaimCheckStore: Cloud Blob Storage Implementations (Azure Blob, S3, GCS)`)
> **Type**: Feature
> **Complexity**: Medium-High (two new packages, six code pull requests, one documentation pull request)
> **Estimated Scope**: ~1,300 lines of production code, ~2,600 lines of tests
> **Sibling plans**: #599 (contract), #122 (attribute, cleanup, adapter over `IBlobStore`, ADR), #1239 (`IBlobStore`), #601 (database stores)
>
> **Amended 2026-12-16** ([#5145](https://github.com/dlrivada/Encina/issues/5145)): claim id contract aligned with choice 11 (`ClaimCheckMetadata.IdPrefix`) and the ADR-062 categories of the #599 plan.

---

## Summary

Cloud blob implementations of the `IClaimCheckStore` contract of #599: `Encina.ClaimCheck.AzureBlob` and `Encina.ClaimCheck.S3`, tested against Azurite and LocalStack. **The phases below apply only if Dilemma D1 is answered with option A.** With the recommended option B, this issue is closed by the adapter pull request of #122 and only the residue listed in D1 remains for the maintainer to drop or keep.

Nothing named `ClaimCheck` and no `Encina.Storage` package exists in `src/` on `main` at `cd2fb315f` (checked 2026-12-14). `Azure.Storage.Blobs` 12.30.1 is in `Directory.Packages.props`; `AWSSDK.S3` is not.

### Boundary: what this plan does not own

| Piece | Owner | This plan |
|-------|-------|-----------|
| `IClaimCheckStore`, `ClaimCheckReference`, `ClaimCheckMetadata`, `ClaimCheckErrors`, claim id and tenant segment, `InMemoryClaimCheckStore`, `ClaimCheckStoreContract` | #599 | consumes them; adds no error code |
| `IClaimCheckService`, `ClaimCheckService`, `ClaimCheckOptions`, `UseClaimCheck`, start-up check, default-store health check, `ClaimCheckLog`, spans and metrics | #599 | consumes them |
| `IExpiringClaimCheckStore`, `ClaimCheckCleanupProcessor`, payload deletion points, keyed stores and the tenant mismatch check, the ADR | #122 | implements `IExpiringClaimCheckStore` only |
| `Encina.ClaimCheck.Redis`, `Encina.ClaimCheck.Storage` (adapter) | #122 | none |
| File system dedicated package of #122 choice 3 option A | #122 | none |
| `IBlobStore` and its file system, S3 and Azure Blob providers | #1239 | none |
| Database stores | #601 (open plan) | none |

Under D1 option A the Azure Blob and S3 packages that #122 lists in its choice 3 option A are delivered here, not twice.

### What each owner covers of this issue (the evidence for D1)

| Requirement or acceptance criterion of #600 | Covered by #122 adapter plus #1239 | Residue if D1 is B |
|---------------------------------------------|------------------------------------|--------------------|
| AC1 `ClaimCheckStoreAzureBlob`, container creation option, lifecycle | #122 Phase 5 (`BlobClaimCheckStore`) over #1239 Phase 5 (`AzureBlobStore`); expiry by the sweeper of #122 choice 6 | A class of another name; no container creation option in either plan (D4) |
| AC2 `ClaimCheckStoreS3`, multipart upload, lifecycle rules | Same adapter over #1239 Phase 4 (`S3BlobStore`, `PutObject`) | No multipart upload in #1239 Phase 4; no bucket creation option |
| AC3 `ClaimCheckStoreGCS` or the gap stated | #1239 excludes GCS | D2 |
| AC4 unit and integration tests | #122 Phase 5 task 3, #1239 Phases 4, 5 and 8 | none |
| AC5 `ServiceCollection` extensions and DI test | `AddEncinaClaimCheckStorage` (#122 Phase 6), `AddEncinaStorageS3`, `AddEncinaStorageAzureBlob` | none |
| AC6 options (bucket or container name, auto-create) | container `claimchecks` (#122 choice 10); bucket in `S3StorageOptions` | auto-create (D4) |
| AC7 store failure is a `Left`; cancellation propagates | #122 and #1239 follow ROP and ADR-052 | none |
| AC8 to AC11 test types, OpenTelemetry, zero warnings, coverage | each owner's Test Matrix, telemetry and manifests | none |
| Payload size up to `MaxPayloadBytes` (100 MiB, #599 choice 8) | `StorageOptions.MaxBlobBytes` defaults to 64 MiB (#1239 choice 7) | The two defaults disagree; an application must raise `MaxBlobBytes` |
| README, configuration guide, ADR, changelog | #122 Phase 10, #1239 Phase 11 | Guidance naming #600 in the feature guide |

### Prerequisites (merge order, D1 option A)

1. #599 pull requests 1, 2 and 5 (value types, contract and `ClaimCheckStoreContract`, registration and start-up check).
2. The #122 pull request that adds `IExpiringClaimCheckStore` (its PR 2) and its PR 7 (tenant mismatch check).
3. **Claim id contract**: per the answer to choice 11 of the #599 plan (a Dilemma, pending the maintainer). Object names and D5 depend on it. Under its recommended option A, `StoreAsync` names the object by the whole claim id, which is `ClaimCheckMetadata.IdPrefix` (when set) followed by a unique part the store generates that contains neither `.` nor `:`.
4. #599's `ClaimCheckErrors` factories carry the ADR-062 categories of the #599 plan (Phase 1 task 3; the category of `claimcheck.payload_too_large` is its choice 12, a Dilemma).

---

## Design Choices

D1 to D5 are the Dilemmas of the issue and keep its numbers. D6 to D8 were found while planning.

<details>
<summary><strong>D1. Dedicated claim check packages, or the adapter over <code>IBlobStore</code> of #122</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Dedicated packages `Encina.ClaimCheck.AzureBlob` and `.S3` (and `.GCS`, per D2)** | Ships without `Encina.Storage`; small dependency set; multipart and container creation are designed for claim check | Two more integrations of the Azure and S3 SDKs; tenant partitioning, retention and encryption written twice |
| **B) Close as covered by `Encina.ClaimCheck.Storage` (#122) over `IBlobStore` (#1239)** | One integration per SDK; payloads follow the tenant, encryption and retention rules of other files | Waits for #1239 (no code yet); the residue in the Summary table (multipart, creation option, size default, GCS) |

### Chosen Option: **B — close as covered by the adapter** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins when claim check must ship before `Encina.Storage`, or the application wants no storage abstraction. B wins when the application also uses `Encina.Storage`. B matches the recommendation of #122 choice 3 and of #601 (the answer is recorded once). If B is chosen, the residue rows either become issues of #1239 (multipart upload, container and bucket creation, the size default) or are dropped by the maintainer; none is dropped by this plan. The rest of the plan describes A so that it is ready if chosen.

</details>

<details>
<summary><strong>D2. Is Google Cloud Storage part of this issue for 1.0</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Include `ClaimCheckStoreGCS`, tested with a local emulator such as `fake-gcs-server`** | Keeps the AWS, Azure and GCP triangle; SPEC-000 §6.1 lists #600 among the cloud-backed stores kept in 1.0 and does not list GCS as excluded | A third-party emulator and a new fixture and SDK; no GCS provider in `IBlobStore` if D1 is B |
| **B) Split GCS into an issue outside 1.0, record it in SPEC-000 §6.1 and state the gap on #600** | Consistent with the Cloud row of AGENTS.md §5 (AWS and Azure in 1.0, GCP post-1.0, note the gap) and with the out-of-scope list of #1239 | GCP users have no store in 1.0; SPEC-000 §6.1 needs an entry |

### Chosen Option: **B — split GCS out and state the gap** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins when `fake-gcs-server` counts as a free local emulator under SPEC-000 §6.1. B wins when only a vendor-provided emulator is accepted. The AGENTS.md §5 row was written for cloud functions, so it does not settle storage.

- If A: a third package `Encina.ClaimCheck.GCS` follows the shape of Phases 1 to 3 with `Google.Cloud.Storage.V1`, `ClaimCheckStoreGCS`, a `FakeGcsServerFixture` and log ids in the range of this plan.
- If B: AC3 is met by stating the gap; the orchestrator opens the follow-up issue and links it on #600.

</details>

<details>
<summary><strong>D3. How payload expiry is enforced</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `IExpiringClaimCheckStore` and the hosted cleanup processor of #122; the expiry is kept as object metadata** | Same behaviour on every backend; testable with `FakeTimeProvider` | A loop to run; S3 listing returns no metadata, so a pass costs one `HeadObject` per object |
| **B) Native lifecycle rules (Azure Blob lifecycle management, S3 lifecycle)** | No loop | Rules live outside Encina and can be forgotten; per-object TTL is not expressible |

### Chosen Option: **A — the processor of #122** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins when expiry must hold under tenancy and per message. B wins when the operations team already manages lifecycle rules. The issue's "lifecycle management integration" is met under A by the sweeper plus a README section on an optional lifecycle rule as a second safety net; under B the README documents the rules and the stores do not implement `IExpiringClaimCheckStore`.

</details>

<details>
<summary><strong>D4. Does the store create a missing container or bucket</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `CreateIfNotExists` on by default** | Works out of the box in development and tests | Needs create permission at runtime; hides a wrong name |
| **B) Off by default, opt-in; a missing container or bucket is `Left(claimcheck.store_failed)` and the health check is unhealthy** | Least privilege; a wrong name is visible | Infrastructure must be provisioned first |

### Chosen Option: **B — opt-in creation** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins in development and tests. B wins in production under least privilege. The option is `CreateContainerIfNotExists` (Azure) and `CreateBucketIfNotExists` (S3).

</details>

<details>
<summary><strong>D5. How tenants are partitioned</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One container or bucket; the tenant segment of the claim id is the object name prefix** | Any number of tenants; one sweep lists everything; no tenant list needed | Access control by prefix only |
| **B) One container or bucket per tenant** (first draft of the issue) | Own permissions and deletion per tenant | Provisioning and provider limits (Azure container names are 3 to 63 lower-case characters); the sweeper needs a tenant source, as #122 choice 11 does |

### Chosen Option: **A — tenant prefix** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins with many tenants. B wins with few strongly isolated tenants.

- Under A the store adds and parses no tenant logic: it names the object by the claim id, and #122 refuses a mismatched tenant in `ClaimCheckService` (`claimcheck.tenant_mismatch`). A direct `IClaimCheckStore` call is not checked, the same position as the Redis store of #122.
- Under B the container is `{base}-{lower-case hex of the UTF-8 tenant id}` (injective, and no tenant maps to the unsuffixed base container used when tenancy is off); a name over the provider limit is `Left(claimcheck.store_failed)`, never truncated.

</details>

<details>
<summary><strong>D6. Who owns retries: the SDK, or a resilient decorator</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The retry policy of the SDK client, exposed as `MaxRetries` in the options** | One retry layer; no extra types; honors `Retry-After` as the SDK does | No Encina retry telemetry |
| **B) A `ResilientClaimCheckStore` decorator per package (the issue's matrix; #122 adds one for Redis)** | Same shape as `ResilientSecretReaderDecorator` | Stacks on SDK retries unless they are turned off; `Encina.Resilience` of ADR-055 does not exist yet, so it would use Polly directly |

### Chosen Option: **A — SDK retries** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins when one retry layer is enough. B wins when retries must be visible in Encina telemetry and shared with Redis. Under B the decorator sets the SDK retries to zero and adds one pull request per package (decorator, registration, log, PublicAPI, unit test, manifest: 6 files).

</details>

<details>
<summary><strong>D7. Package name of the AWS store</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Encina.ClaimCheck.S3`** (this issue) | Matches `Encina.Storage.S3` of #1239 and the class name `ClaimCheckStoreS3` | Differs from the #122 text |
| **B) `Encina.ClaimCheck.AmazonS3`** (#122 choice 3) | Matches `Encina.AmazonSQS` | Longer; differs from the storage package |

### Chosen Option: **A — `Encina.ClaimCheck.S3`** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins for consistency with the storage satellites. B wins for consistency with the transport packages.

</details>

<details>
<summary><strong>D8. Where <code>ClaimCheckMetadata.Tags</code> go, and what an invalid or reserved key does</strong></summary>

The issue sketch writes S3 object tags (`TagSet`). The expiry of D3 A also needs a key of its own, `encinaexpiresatutc`, which a caller's tag could overwrite.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Object metadata; a key that is not a valid provider metadata key, or that equals `encinaexpiresatutc` ignoring case, is refused with `Left(claimcheck.store_failed)` before anything is uploaded** | One shape on both providers; written with the object; nothing is dropped or overwritten | Lifecycle rules cannot filter on metadata; the code does not say that the input was at fault |
| **B) Provider object tags (S3 object tags, Azure blob index tags), as the issue sketch** | Lifecycle rules and queries can filter on them | Lower count and character limits; extra permissions; Azurite and LocalStack support must be verified |
| **C) Object metadata with a reversible encoding of keys** | No caller key is refused | Stored keys are unreadable outside Encina; an encoding to specify and test |

### Chosen Option: **A — metadata, refuse invalid and reserved keys** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins when tags are only carried with the object. B wins when operations filters or expires objects by tag (with D3 B). C wins when callers cannot control their key names. Under A, a distinct input code would be a new `claimcheck.*` code owned by #599; this plan adds none.

</details>

Taken from the cited rules, with no further choice: `Either` results, a missing object is `Left(claimcheck.not_found)` and deleting a missing id is `Right` (AGENTS.md §3); names `ClaimCheckStoreAzureBlob` and `ClaimCheckStoreS3` in a `ClaimCheck/` folder (AGENTS.md §4); `TimeProvider`; secrets `[JsonIgnore]` with `ToString()` redaction (AGENTS.md §3); registration complete and winning over the in-memory default (AGENTS.md §3).

---

## Implementation Phases

Each phase is one pull request that compiles and passes alone, at most 15 files and 1,500 changed lines. `ROOT` is `src/Encina.ClaimCheck.AzureBlob/` or `src/Encina.ClaimCheck.S3/`.

| PR | Content | Files | Est. lines |
|----|---------|-------|-----------|
| 1 | Azure: package skeleton, options, EventId range | 14 | ~550 |
| 2 | Azure: store and log | 13 | ~1,200 |
| 3 | Azure: registration, health check, integration | 11 | ~900 |
| 4 | S3: package skeleton and options | 11 | ~550 |
| 5 | S3: store and log | 12 | ~1,300 |
| 6 | S3: registration, health check, integration | 12 | ~950 |
| 7 | Documentation and justifications | 7 | ~400 |

### Phase 1: Azure Blob package, options and EventIds (PR 1)

<details>
<summary><strong>Tasks</strong></summary>

Files (14):

1. `ROOT/Encina.ClaimCheck.AzureBlob.csproj` (references `Encina.Messaging`, `Azure.Storage.Blobs`, `Azure.Identity`; `InternalsVisibleTo` for UnitTests, GuardTests, ContractTests, IntegrationTests)
2. `ROOT/ClaimCheck/AzureBlobClaimCheckOptions.cs`: `ContainerName` (default `claimchecks`), `ConnectionString` (`[JsonIgnore]`), `AccountUri`, `TokenCredential?`, `CreateContainerIfNotExists` (D4), `MaxRetries` (D6); `ToString()` redacts; `internal Validate()`
3. `ROOT/README.md`
4. `ROOT/PublicAPI.Shipped.txt`
5. `ROOT/PublicAPI.Unshipped.txt`
6. `Encina.slnx`
7. `src/Encina/Diagnostics/EventIdRanges.cs`: `ClaimCheckCloudStores = (80700, 80749)`
8. `src/Encina/PublicAPI.Unshipped.txt`
9. `docs/engineering/eventid-block-registry.md`: block row and registered-range row for 80700-80749 (Cloud and integration, `#600`); move "Free from" of that area as `EventIdRegistryAgreementTests` requires
10. `tests/Encina.UnitTests/Encina.UnitTests.csproj`
11. `tests/Encina.UnitTests/ClaimCheck/AzureBlob/AzureBlobClaimCheckOptionsTests.cs` (validation, redaction, serialization omits the connection string)
12. `.github/coverage-manifest/Encina.ClaimCheck.AzureBlob.json`
13. `.github/coverage-manifest/Encina.json` (entry for the touched `EventIdRanges.cs`)
14. `changelog.d/600-claim-check-blob-stores.added.md`

| File | unit | guard | Justification |
|------|:----:|:-----:|---------------|
| `AzureBlobClaimCheckOptions.cs` | 90 | 0 | Validation and redaction are pure; no public method takes a parameter |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```
CONTEXT: Encina issue #600, plan docs/plans/claim-check-cloud-blob-stores-implementation-plan-600.md. Start only if Dilemma D1
is answered A and the #599 contract is merged. No Encina.ClaimCheck.* package exists yet.
TASK: Create the Encina.ClaimCheck.AzureBlob package skeleton with AzureBlobClaimCheckOptions and register the EventId range
ClaimCheckCloudStores (80700-80749) as AGENTS.md section 7 describes. Before claiming it, search docs/plans and
docs/engineering/eventid-block-registry.md for 807 ids and stop if taken.
KEY RULES: secrets are [JsonIgnore] with a ToString() override; no DateTime.UtcNow; zero warnings; PublicAPI files complete.
REFERENCE FILES: src/Encina.Security.Secrets.AzureKeyVault/ (satellite layout), src/Encina/Diagnostics/EventIdRanges.cs,
docs/engineering/eventid-block-registry.md, tests/Encina.UnitTests/Testing/Architecture/EventIdRegistryAgreementTests.cs.
```

</details>

---

### Phase 2: Azure Blob store (PR 2)

<details>
<summary><strong>Tasks</strong></summary>

Files (13):

1. `ROOT/ClaimCheck/ClaimCheckStoreAzureBlob.cs`: `public sealed class ClaimCheckStoreAzureBlob : IClaimCheckStore, IExpiringClaimCheckStore`, constructor `(BlobContainerClient container, IOptions<ClaimCheckOptions> claimCheckOptions, IOptions<AzureBlobClaimCheckOptions> options, TimeProvider timeProvider, ILogger<ClaimCheckStoreAzureBlob> logger)`. `StoreAsync` (bytes and stream) names the blob by the claim id, per the answer to choice 11 of the #599 plan (under its option A, `IdPrefix` + unique part), and streams through a counting SHA-256 wrapper that stops above `MaxPayloadBytes` (`claimcheck.payload_too_large`, partial object deleted); content type and tags become blob headers and metadata (D8: an invalid or reserved key is `Left(claimcheck.store_failed)`, with a unit test for each); expiry is the reserved metadata entry `encinaexpiresatutc`. `RetrieveAsync` and `RetrieveStreamAsync` map a 404 to `claimcheck.not_found`; `DeleteAsync` uses `DeleteIfExistsAsync`; `ExistsAsync`; `PurgeExpiredAsync` pages `GetBlobsAsync` with metadata and deletes expired blobs up to `batchSize` (D3)
2. `ROOT/Diagnostics/ClaimCheckAzureBlobLog.cs` (from 80700: store failed, retrieve failed, delete failed, purge failed; codes and exception type only)
3. `ROOT/PublicAPI.Unshipped.txt`
4. `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs`
5. `tests/Encina.UnitTests/ClaimCheck/AzureBlob/ClaimCheckStoreAzureBlobTests.cs` (NSubstitute `BlobContainerClient` and `BlobClient`)
6. `tests/Encina.UnitTests/ClaimCheck/AzureBlob/FakeBlobContainer.cs` (dictionary-backed fake, also linked by the contract test)
7. `tests/Encina.GuardTests/Encina.GuardTests.csproj`
8. `tests/Encina.GuardTests/ClaimCheck/AzureBlob/ClaimCheckStoreAzureBlobGuardTests.cs`
9. `tests/Encina.ContractTests/Encina.ContractTests.csproj` (project reference and `Compile Include` of the fake)
10. `tests/Encina.ContractTests/ClaimCheck/ClaimCheckStoreAzureBlobContractTests.cs` (subclasses `ClaimCheckStoreContract`)
11. `.github/coverage-manifest/Encina.ClaimCheck.AzureBlob.json`
12. `changelog.d/600-claim-check-blob-stores.added.md`
13. `ROOT/README.md`

| File | unit | guard | contract | Justification |
|------|:----:|:-----:|:--------:|---------------|
| `ClaimCheckStoreAzureBlob.cs` | 90 | 30 | 65 | SDK types are virtual, so every branch is reachable; guard tests reach the constructor and argument checks; the contract reaches the six interface methods, not the purge |
| `ClaimCheckAzureBlobLog.cs` | 0 | 0 | 0 | Source-generated `[LoggerMessage]`, no logic and no public parameters |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```
CONTEXT: Encina issue #600, PR 2. PR 1 of the plan is merged; IClaimCheckStore, ClaimCheckStoreContract (#599) and
IExpiringClaimCheckStore (#122) exist. The claim id and tenant segment follow the #599 contract; do not invent them.
TASK: Implement ClaimCheckStoreAzureBlob with its log class and the unit, guard and contract tests in the plan.
KEY RULES: Either results; OperationCanceledException propagates (ADR-052); never log EncinaError.Message or payloads;
no full buffering of stream payloads; TimeProvider; EventIds packed from 80700.
REFERENCE FILES: src/Encina.Messaging/ClaimCheck/ (contract and InMemoryClaimCheckStore),
tests/Encina.TestInfrastructure/Fixtures/AzuriteFixture.cs.
```

</details>

---

### Phase 3: Azure Blob registration, health check and integration (PR 3)

<details>
<summary><strong>Tasks</strong></summary>

Files (11):

1. `ROOT/ServiceCollectionExtensions.cs`: `AddEncinaClaimCheckAzureBlob(this IServiceCollection, Action<AzureBlobClaimCheckOptions>, string key = "default")`; registers options with start-up validation, the container client, the keyed store and `IExpiringClaimCheckStore`; removes only an `InMemoryClaimCheckStore` descriptor of that key before `TryAdd`, so the order of registration does not matter and an application's own store is kept
2. `ROOT/Health/AzureBlobClaimCheckHealthCheck.cs` (`IEncinaHealthCheck`; `ContainerClient.ExistsAsync`; missing container or SDK failure is unhealthy, with the error code or exception type only)
3. `ROOT/PublicAPI.Unshipped.txt`
4. `ROOT/README.md`
5. `tests/Encina.UnitTests/ClaimCheck/AzureBlob/ClaimCheckAzureBlobRegistrationTests.cs` (`ValidateOnBuild` and `ValidateScopes`, both orders)
6. `tests/Encina.UnitTests/ClaimCheck/AzureBlob/AzureBlobClaimCheckHealthCheckTests.cs`
7. `tests/Encina.GuardTests/ClaimCheck/AzureBlob/ClaimCheckAzureBlobRegistrationGuardTests.cs` (registration and health check constructor)
8. `tests/Encina.IntegrationTests/Encina.IntegrationTests.csproj` (project reference; `Compile Include` of `ClaimCheckStoreContract.cs` if #601 has not added it)
9. `tests/Encina.IntegrationTests/ClaimCheck/ClaimCheckStoreAzureBlobIntegrationTests.cs` (`[Collection("Cloud-Azurite")]`: contract, large payload, expiry purge, two-tenant ids)
10. `.github/coverage-manifest/Encina.ClaimCheck.AzureBlob.json`
11. `changelog.d/600-claim-check-blob-stores.added.md`

| File | unit | guard | integration | Justification |
|------|:----:|:-----:|:-----------:|---------------|
| `ServiceCollectionExtensions.cs` | 90 | 40 | 50 | Registration branches are unit-testable; guard reaches the argument checks |
| `AzureBlobClaimCheckHealthCheck.cs` | 90 | 30 | 60 | Small probe; Azurite covers the healthy path |
| `ClaimCheckStoreAzureBlob.cs` | 90 | 30 | 70 | Integration raises the store against a real service |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```
CONTEXT: Encina issue #600, PR 3. The Azure store exists. #122 defines keyed stores and IExpiringClaimCheckStore.
TASK: Add registration, health check and Azurite integration tests as the plan lists.
KEY RULES: registration completes every dependency (DI test with ValidateOnBuild and ValidateScopes); shared Cloud-Azurite
collection fixture, never a per-class fixture; health results carry no EncinaError.Message.
REFERENCE FILES: src/Encina.Messaging/Health/IEncinaHealthCheck.cs, src/Encina.Security.Secrets.AzureKeyVault/,
tests/Encina.TestInfrastructure/Fixtures/AzuriteFixture.cs.
```

</details>

---

### Phase 4: S3 package and options (PR 4)

<details>
<summary><strong>Tasks</strong></summary>

Files (11): the csproj (`Encina.Messaging`, `AWSSDK.S3`), `ROOT/ClaimCheck/S3ClaimCheckOptions.cs` (`BucketName`, `Region`, `ServiceUrl`, `ForcePathStyle`, `AccessKey` and `SecretKey` `[JsonIgnore]`, `CreateBucketIfNotExists` (D4), `MaxRetries` (D6)), `README.md`, `PublicAPI.Shipped.txt`, `PublicAPI.Unshipped.txt`, `Encina.slnx`, `Directory.Packages.props` (`AWSSDK.S3`, skipped if #1239 added it), `tests/Encina.UnitTests/Encina.UnitTests.csproj`, `tests/Encina.UnitTests/ClaimCheck/S3/S3ClaimCheckOptionsTests.cs`, `.github/coverage-manifest/Encina.ClaimCheck.S3.json`, `changelog.d/600-claim-check-blob-stores.added.md`.

| File | unit | guard | Justification |
|------|:----:|:-----:|---------------|
| `S3ClaimCheckOptions.cs` | 90 | 0 | Pure validation and redaction; no public method takes a parameter |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```
CONTEXT: Encina issue #600, PR 4. The Azure packages of PRs 1-3 are the model.
TASK: Create Encina.ClaimCheck.S3 with S3ClaimCheckOptions and its tests.
KEY RULES: AWSSDK.S3 at a version compatible with the other AWSSDK packages; secrets [JsonIgnore] and redacted; zero warnings.
REFERENCE FILES: src/Encina.ClaimCheck.AzureBlob/, src/Encina.Security.Secrets.AwsSecretsManager/, Directory.Packages.props.
```

</details>

---

### Phase 5: S3 store (PR 5)

<details>
<summary><strong>Tasks</strong></summary>

Files (12): `ROOT/ClaimCheck/ClaimCheckStoreS3.cs` (`IClaimCheckStore, IExpiringClaimCheckStore`, constructor `(IAmazonS3, IOptions<ClaimCheckOptions>, IOptions<S3ClaimCheckOptions>, TimeProvider, ILogger<ClaimCheckStoreS3>)`; `StoreAsync` names the object by the claim id, per the answer to choice 11 of the #599 plan (under its option A, `IdPrefix` + unique part); bytes and streams go through `TransferUtility`, which switches to multipart upload for large and unseekable payloads and aborts a failed multipart upload; the same counting SHA-256 wrapper and cap as Azure; tags and expiry in object metadata, with the D8 refusal of invalid and reserved keys; `NoSuchKey` to `claimcheck.not_found`; purge pages `ListObjectsV2` and reads each expiry with `GetObjectMetadata`), `ROOT/Diagnostics/ClaimCheckS3Log.cs` (ids continue after the Azure ones, packed), `PublicAPI.Unshipped.txt`, `EncinaEventIdAllocationTests.cs`, unit test, `FakeAmazonS3.cs`, `Encina.GuardTests.csproj`, guard test, `Encina.ContractTests.csproj`, contract test, the manifest, `README.md`.

| File | unit | guard | contract | Justification |
|------|:----:|:-----:|:--------:|---------------|
| `ClaimCheckStoreS3.cs` | 90 | 30 | 65 | `IAmazonS3` is an interface, so every branch is reachable; guard tests reach argument checks |
| `ClaimCheckS3Log.cs` | 0 | 0 | 0 | Source-generated, no logic |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```
CONTEXT: Encina issue #600, PR 5. ClaimCheckStoreAzureBlob is the model; the contract is #599's.
TASK: Implement ClaimCheckStoreS3 with its log class and unit, guard and contract tests.
KEY RULES: multipart through TransferUtility; a failed multipart upload is aborted and returns a Left; cancellation propagates;
no EncinaError.Message or payload in logs; EventIds inside ClaimCheckCloudStores with no gaps.
REFERENCE FILES: src/Encina.ClaimCheck.AzureBlob/, src/Encina.AmazonSQS/, tests/Encina.TestInfrastructure/Fixtures/LocalStackFixture.cs.
```

</details>

---

### Phase 6: S3 registration, health check and integration (PR 6)

<details>
<summary><strong>Tasks</strong></summary>

Files (12): `ServiceCollectionExtensions.cs` (`AddEncinaClaimCheckS3(..., string key = "default")`, same rules as PR 3), `Health/S3ClaimCheckHealthCheck.cs` (bucket probe, verify the SDK call at implementation), `PublicAPI.Unshipped.txt`, `README.md`, registration and health unit tests (2), `ClaimCheckS3RegistrationGuardTests.cs` (registration and health check constructor), `tests/Encina.TestInfrastructure/Fixtures/LocalStackFixture.cs` (add an S3 client, skipped if #1239 added it), `Encina.IntegrationTests.csproj`, `tests/Encina.IntegrationTests/ClaimCheck/ClaimCheckStoreS3IntegrationTests.cs` (`[Collection("Cloud-LocalStack")]`: contract, multipart payload above 16 MiB, purge, two-tenant ids), the manifest, the changelog fragment.

| File | unit | guard | integration | Justification |
|------|:----:|:-----:|:-----------:|---------------|
| `ServiceCollectionExtensions.cs` | 90 | 40 | 50 | Unit covers the branches; guard the argument checks |
| `S3ClaimCheckHealthCheck.cs` | 90 | 30 | 60 | LocalStack covers the healthy path |
| `ClaimCheckStoreS3.cs` | 90 | 30 | 70 | Real service covers multipart and listing |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 6</strong></summary>

```
CONTEXT: Encina issue #600, PR 6. The S3 store exists.
TASK: Add registration, health check, the LocalStack S3 client and the integration tests.
KEY RULES: shared Cloud-LocalStack collection fixture; never dispose the fixture's clients; DI test with ValidateOnBuild and
ValidateScopes.
REFERENCE FILES: src/Encina.ClaimCheck.AzureBlob/ServiceCollectionExtensions.cs, tests/Encina.TestInfrastructure/Fixtures/LocalStackFixture.cs.
```

</details>

---

### Phase 7: Documentation and justifications (PR 7)

<details>
<summary><strong>Tasks</strong></summary>

Files (7): the ADR that #122 writes, under `docs/architecture/adr/` (add the dedicated packages: D1, D3 and the tenant layout of D5, which the content list of #122 does not include; this pull request waits for that ADR), `docs/features/claim-check.md` (cloud section: options, permissions, expiry, tenant layout, optional lifecycle rule; thresholds), `docs/INVENTORY.md`, `ROADMAP.md`, and the justification files `tests/Encina.PropertyTests/ClaimCheck/CloudBlobStores.md`, `tests/Encina.LoadTests/ClaimCheck/CloudBlobStores.md`, `tests/Encina.BenchmarkTests/ClaimCheck/CloudBlobStores.md` (AGENTS.md §9).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 7</strong></summary>

```
CONTEXT: Encina issue #600, PR 7. The two packages are merged. docs/features/claim-check.md is shared with #599 and #122.
TASK: Document the cloud stores and write the property, load and benchmark justification files.
KEY RULES: documentation is written by the docs-writer specialist; English; no hand-typed coverage figures.
REFERENCE FILES: .claude/skills/encina-docs/SKILL.md, docs/features/claim-check.md.
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Reference | Relevance |
|--------|-----------|-----------|
| Enterprise Integration Patterns | Claim Check | Payload outside the message, reference inside |
| SPEC-000 | §6.1 | Cloud-backed stores with a free local emulator are in 1.0; #600 is named |
| ADR-052 | Cancellation | `OperationCanceledException` propagates |
| ADR-055 | Resilience family | One retry owner (D6) |
| ADR-062 | Error categories | This plan adds no error code |
| ADR-054 | Telemetry | Spans and metrics come from #599; tenant tags only with multi-tenancy |
| AGENTS.md §3, §5, §7, §9 | Rules | Secrets, cloud category, EventIds, per-flag targets |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `AzuriteFixture` | `tests/Encina.TestInfrastructure/Fixtures/AzuriteFixture.cs` | `BlobServiceClient`, collection `Cloud-Azurite` |
| `LocalStackFixture` | `tests/Encina.TestInfrastructure/Fixtures/LocalStackFixture.cs` | Collection `Cloud-LocalStack`; exposes SQS and SNS, needs an S3 client |
| `Azure.Storage.Blobs` | `Directory.Packages.props` | 12.30.1, present |
| `AWSSDK.S3` | `Directory.Packages.props` | Not present, added in PR 4 |
| `Encina.Security.Secrets.AzureKeyVault` | `src/Encina.Security.Secrets.AzureKeyVault/` | Satellite layout, options validator, `InternalsVisibleTo` |
| `IEncinaHealthCheck` | `src/Encina.Messaging/Health/IEncinaHealthCheck.cs` | Backend health checks |
| `MultiTenancyMarker` | `src/Encina/Abstractions/MultiTenancyMarker.cs` | Tenancy signal (D5 B only) |
| `EventIdRanges` | `src/Encina/Diagnostics/EventIdRanges.cs` | Register the range first |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.ClaimCheck.AzureBlob`, `.S3`, `.GCS` | `ClaimCheckCloudStores` 80700-80749 (new) | Cloud and integration area; packed in PR order. Checked free on 2026-12-14: no id at or above 80700 in `docs/plans` (claims there reach 80699) or in the block registry |

The claim check family block 6000-6249 is not used: new blocks are born only in the 10000+ zone (AGENTS.md §7).

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Production files (two packages) | 12 | csproj, options, store, log, registration, health check, per package |
| Package metadata | 6 | README and two PublicAPI files each |
| Unit, guard, contract, integration tests | ~20 | Including two fakes |
| Shared files | 8 | Solution, package versions, EventId ranges, registry, project references, fixture |
| Coverage manifests | 3 | Two packages and `Encina.json` |
| Documentation and justifications | 8 | ADR edit, feature guide, inventory, roadmap, three justifications, changelog fragment |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```
PROJECT CONTEXT:
Encina (.NET 10, C# 14, nullable, pre-1.0). Issue #600: cloud blob implementations of IClaimCheckStore (#599).
Build only if Dilemma D1 is answered "dedicated packages"; otherwise #122's adapter over IBlobStore closes the issue.

IMPLEMENTATION OVERVIEW:
Seven pull requests: Azure Blob (skeleton and options; store; registration, health, integration), S3 (the same three),
then documentation and justification files.

KEY PATTERNS:
Either results, missing object is Left(claimcheck.not_found), delete is idempotent; ADR-052 cancellation; TimeProvider;
secrets [JsonIgnore] and redacted; no EncinaError.Message or payload in logs; streaming with a size cap and SHA-256;
keyed registration that wins over the in-memory default in any order; EventIds in ClaimCheckCloudStores (80700-80749).

REFERENCE FILES:
docs/plans/claim-check-implementation-plan-599.md, docs/plans/claim-check-implementation-plan-122.md,
src/Encina.Security.Secrets.AzureKeyVault/, tests/Encina.TestInfrastructure/Fixtures/.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ⏭️ | Deferred to the follow-up the #599 plan asks for: issue file `claim-check-payload-caching`, handed to the orchestrator; no open issue covers it (searched 2026-12-14) |
| 2 | OpenTelemetry | ✅ | Inherited: `ClaimCheckService` (#599) emits the spans and counters around every store call; direct store use is not traced |
| 3 | Structured Logging | ✅ | `ClaimCheckAzureBlobLog`, `ClaimCheckS3Log` in `ClaimCheckCloudStores` |
| 4 | Health Checks | ✅ | One backend check per package (Phases 3 and 6) |
| 5 | Validation | ✅ | Options validated at start-up; size cap and metadata key validation in the stores |
| 6 | Resilience | ✅ | SDK retry policy configured through the options; the decorator alternative is D6 |
| 7 | Distributed Locks | ❌ | A claim id is written once and purge is an idempotent delete |
| 8 | Transactions | ❌ | A blob write and the outbox row are two systems; no atomicity is offered, orphans are reclaimed by expiry (#122) |
| 9 | Idempotency | ✅ | Re-upload under the same id overwrites; deleting a missing id is `Right` |
| 10 | Multi-Tenancy | ✅ | Tenant segment in the claim id (#599), mismatch refused by #122; layout per D5 |
| 11 | Module Isolation | ❌ | Claim check is cross-cutting; module scoping stays with #747 |
| 12 | Audit Trail | ⏭️ | Payloads may hold personal data. Deferred to the follow-up the #599 plan asks for: issue file `claim-check-payload-access-audit`, handed to the orchestrator; no open issue covers it (searched 2026-12-14) |

---

## Prerequisites & Dependencies

- #599 (contract, open), #122 (cleanup and tenant check, open), and D1.
- #1239 is needed only under D1 option B.
- #601 shares `ClaimCheckStoreContract` linking into the integration test project.

## Next Steps

1. The maintainer answers D1 (with #122 choice 3 and #601 D1), then D2 to D8.
2. The orchestrator opens the two issue files of the matrix (rows 1 and 12) and writes their numbers there.
3. Under D1 option B: decide each residue row (issue on #1239, or dropped), link the adapter pull request and close #600 with it.
4. Under D1 option A: implement PR 1 to PR 7 in order, following the answer to choice 11 of the #599 plan for the claim id.

# Implementation Plan: Hot reload — clear the remaining static caches of Messaging, Security, Compliance, SignalR and the rest

> **Issue**: [#4595](https://github.com/dlrivada/Encina/issues/4595)
> **Type**: Feature
> **Complexity**: Medium (9 phases, 13 pull requests of 4 to 14 files each)
> **Estimated Scope**: ~700 lines of production code + ~1,600 lines of tests
> **Family**: Aspire (aspire-2) follow-up of #425 (hot reload: the four dispatcher caches of `Encina` and the four authorization caches of `Encina.AspNetCore`). Siblings by number: #424, #382, #387, #391. **This plan owns the per-assembly handlers of every package other than `Encina` and `Encina.AspNetCore`, the non-generic cache holders and the decision on the per-closed-generic static fields.**

---

## Summary

#425 clears nine static caches (the four dispatcher caches, the four authorization caches and, by exemption, `MediatorAssemblyScanner.Cache`). `git grep -E "static readonly.*(ConcurrentDictionary|ConditionalWeakTable)" src` on `origin/main` (`9bfcaedf5`) finds 59 declarations in 28 assemblies. This plan covers the other 50, verified file by file:

| Family | Declarations | Assemblies | Where | Shape of the host |
|--------|-------------:|-----------:|-------|-------------------|
| Messaging | 4 | 2 | `Encina.Messaging` (`RuntimeTypeRequestDispatcher.cs:26`, `CompiledExpressionScheduledMessageDispatcher.cs:50`, `MessageSerializerRuntimeType.cs:22`), `Encina.Messaging.Encryption` (`EncryptedMessageAttributeCache.cs:24`) | 4 non-generic hosts; 2 already have `ClearCache()` (`CompiledExpressionScheduledMessageDispatcher.cs:83`, `EncryptedMessageAttributeCache.cs:53`) |
| Security | 11 | 8 | `Encina.Security` 1, `.AntiTampering` 1, `.Audit` 2, `.BreakTheGlass` 1, `.Encryption` 1, `.PII` 2, `.Sanitization` 2, `.Secrets` 1 | 3 generic hosts (`HMACValidationPipelineBehavior`, `AuditPipelineBehavior`, `PIIMaskingPipelineBehavior`); 7 hosts already have `ClearCache()` (`AuditPipelineBehavior.cs:355`, `RequestMetadataExtractor.cs:141`, `EncryptedPropertyCache.cs:128`, `PIIPropertyScanner.cs:237`, `EncodingPropertyCache.cs:160`, `SanitizationPropertyCache.cs:160`, `SecretPropertyCache.cs:126`) |
| Compliance | 21 | 11 | AIAct 2, Anonymization 3, Attestation 1, BreachNotification 1, Consent 3, CrossBorderTransfer 2, DPIA 1, DataSubjectRights 2, GDPR 1, PrivacyByDesign 4, ProcessorAgreements 1 | 8 generic hosts (the pipeline behaviors) |
| SignalR | 2 | 1 | `SignalRNotificationBroadcaster.cs:49-50` | 1 non-generic host |
| Rest | 12 | 5 | core sharding 3 (`CompoundShardKeyExtractor.cs:31`, `EntityMetadataCache.cs:29`, `ShardKeyExtractor.cs:25`), `Encina.Marten.GDPR` 6, `Encina.Polly` 1, `Encina.Testing.Pact` 1, `Encina.Testing.Testcontainers` 1 | 1 generic host (`ConfiguredContainerFixture<TContainer>`) |

Of the 50, **48 are cleared** by 25 new handlers (one per assembly: Messaging 2, Security 8, Compliance 11, SignalR 1, and `Encina.Marten.GDPR`, `Encina.Testing.Pact` and `Encina.Testing.Testcontainers`) and by the three core sharding clearers, which join the handler of #425 and **2 are justified and left alone**: `CryptoShredRoutingErasureStrategy.MartenLocations` (instance markers, not a type cache: Design Choice 6) and `DatabaseCircuitBreakerPipelineBehavior._circuitBreakerCache` (circuit state, Design Choice 5). 16 of the 50 declarations live in 13 generic classes (`<TRequest, TResponse>` or `<TContainer>`); their statics exist once per closed type and cannot be cleared from outside, so they move to a non-generic holder (Design Choice 3).

The `git grep` above misses two shapes, both searched by hand for this plan (`git grep -n "_circuitBreakerCache"` and a multiline grep of `static readonly ... typeof(TRequest)` in `src`): `CircuitBreakerPipelineBehavior._circuitBreakerCache` (`src/Encina.Polly/Behaviors/CircuitBreakerPipelineBehavior.cs:20`, a static `Dictionary<Type, object>` holding circuit state, covered by Design Choice 5) and **eight static fields of generic classes that cache what the closed type's metadata says** (`QueryCachingPipelineBehavior.CacheAttribute`, `CacheInvalidationPipelineBehavior.InvalidationAttributes`, `TransactionPipelineBehavior.s_attribute` and `s_requiresTransaction` of `Encina.EntityFrameworkCore`, `NIS2CompliancePipelineBehavior.CachedAttributeInfo`, `TransactionalOutboxPipelineBehavior.CanHaveNotifications`, and the two `RequestName` strings of `Encina.Messaging`); Design Choice 4 decides them.

**Delivered**: per assembly an internal `*HotReloadHandler` (`[assembly: MetadataUpdateHandler]`, `ClearCache(Type[]?)`) that calls the cache clearers of the assembly; one internal non-generic holder for each of the 12 generic hosts (the 13th generic class, the Polly breaker, is left alone); the nine already existing `ClearCache()` methods (`git grep "void ClearCache" src`; those whose summary says "Intended for test isolation only" are reworded) reused, and `CryptoShreddedPropertyClassifier.ResetForTests()` renamed; a "covered packages" section in the hot reload guide of #425.

**Acceptance mapping**: the issue criterion "every static type cache in `src/` is cleared or justified safe" is met only if the maintainer picks Design Choice 3 option B; under the recommended option A the eight per-closed-generic fields (one of them a NIS2 gate attribute) stay stale until restart, which is documentation and not a justification of safety. Pull requests 11 and 13 depend on code of #425 that is not on `main` (pull requests 1 and 5 of #425), so pull request 11 builds alone only after #425 pull request 1.

**Not in scope**: the nine caches of #425; any change of what the caches store; a central registry (Design Choice 1); telemetry; the per-closed-generic static fields (Design Choice 4, recommended: documented as restart-required).

**Affected packages**: `Encina` (sharding clearers only), `Encina.Messaging`, `Encina.Messaging.Encryption`, eight `Encina.Security.*`, eleven `Encina.Compliance.*`, `Encina.SignalR`, `Encina.Marten.GDPR`, `Encina.Testing.Pact`, `Encina.Testing.Testcontainers`.

**Provider category**: none (no store, transport or lock; no provider-dependent code).

**Scope check (SPEC-000 section 2, DEC-009)**: hot reload is in 1.0 scope and the issue is the follow-up of #425.

---

## Design Choices

<details>
<summary><strong>1. One registry or one handler per assembly (Dilemma D1, issue D1 and D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A handler per assembly (the plan): each of the 25 handlers calls the clearers of its own assembly** | No shared type, no coupling between packages; a package that is not referenced is not touched; each pull request is independent | 25 small handler files |
| **B) A registry in core `Encina`: every cache registers a clear delegate (from its type initializer), core's single handler calls them all** | One handler; a future cache registers itself | Every cache site changes, the registry holds strong references, a cache whose class was never touched is not registered (harmless: it is empty), core owns a type that every package must call; the generic hosts need a non-generic holder anyway |

### Chosen Option: **A — a handler per assembly** (recommended, pending the maintainer)

### Rationale

A wins because the work is mechanical, each package keeps its caches private, and the pull requests stay independent; B wins if the maintainer expects many more caches to appear and prefers one place to forget. Under B Phases 1 to 5 change to "register in the registry" and the handler files disappear, the holders (Design Choice 3) stay.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Mechanism: the runtime's metadata update contract</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `[assembly: MetadataUpdateHandler(typeof(X))]` with a static `ClearCache(Type[]?)`** | The documented extension point; the runtime calls it after each applied update; no polling | Called only when a hot reload agent applies an update |
| **B) A file watcher or a timer that clears the caches** | None needed | A loaded assembly is not replaced by a file change, and a timer clears for no reason |

### Chosen Option: **A — the metadata update handler**

### Rationale

A is the .NET contract named by issue #425 and the issue of this plan; B cannot observe an in-place update, so there is no second valid option. The statement holds under every option of Design Choices 1, 3, 4 and 5, which change where the clearers live or which caches exist, not the trigger.

**Class:** Settled
**Settled by:** .NET `System.Reflection.Metadata.MetadataUpdateHandlerAttribute` documentation (the `ClearCache` and `UpdateApplication` contract), referenced by issue #425 and by issue #4595 ("an assembly-level `MetadataUpdateHandler` that clears the caches")

</details>

<details>
<summary><strong>3. Statics of generic classes: a non-generic holder or a registration per closed type (Dilemma D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Move each dictionary of a generic host to an internal non-generic static holder in the same assembly (for example `AuditAttributeCaches`); the behavior reads through the holder; the holder has `ClearCache()`** | One dictionary per cache instead of one per closed type; clearing is one call; the keys are already `Type`, so the lookup cost is unchanged | The host file and one new file change per generic host (13 hosts) |
| **B) Keep the static in the generic class; each closed type adds its `ClearCache` delegate to an assembly-local list in its static constructor** | No change to where the data lives | A static constructor per behavior, a list that grows with every closed type, and a delegate per closed type kept alive |
| **C) Clear by reflection over the loaded closed types** | No host change | Fragile and not trimming-safe; reflection over a security gate |

### Chosen Option: **A — a non-generic holder** (recommended, pending the maintainer)

### Rationale

A wins because the dictionaries are already keyed by `Type`, so a single shared dictionary is behavior-neutral and clearing needs no bookkeeping; B wins only if a cache must stay a per-closed-type field for speed, which is true of the fields of Design Choice 4 and not of these dictionaries. The 12 generic hosts here: `AIActCompliancePipelineBehavior`, `AttestationPipelineBehavior`, `ConsentRequiredPipelineBehavior`, `TransferBlockingPipelineBehavior`, `DPIARequiredPipelineBehavior`, `GDPRCompliancePipelineBehavior`, `DataMinimizationPipelineBehavior`, `ProcessorValidationPipelineBehavior`, `HMACValidationPipelineBehavior`, `AuditPipelineBehavior`, `PIIMaskingPipelineBehavior` and `ConfiguredContainerFixture<TContainer>`; `AuthorizationPipelineBehavior` is #425's and `DatabaseCircuitBreakerPipelineBehavior` is excluded (Design Choice 5).

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Static fields of generic classes that cache a closed type's metadata (Dilemma D3)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Document them as restart-required: the guide lists the eight fields and says an attribute or interface change on a request type read by these behaviors needs a restart** | No hot-path change: a `static readonly` field of a closed generic is read without a lookup | A hot reload edit that adds `[Cache]`, `[Transaction]` or an NIS2 attribute to a request type is not seen until restart |
| **B) Convert them to holder lookups like Design Choice 3** | Every static type cache is cleared; the acceptance criterion of the issue is met without exception | A dictionary lookup per request on the hot path of three behaviors (caching, transaction, outbox) and a change to 4 packages outside the issue's named families (`Encina.Caching`, `Encina.EntityFrameworkCore`, `Encina.Compliance.NIS2`, `Encina.Messaging`) |

### Chosen Option: **A — documented as restart-required** (recommended, pending the maintainer)

### Rationale

A wins while the edits that matter in a hot reload session are method bodies (the premise of #425); B wins if the maintainer wants the issue's acceptance criterion "every static type cache" read literally including these fields, in which case a follow-up plan adds pull requests for those four packages. The two `RequestName` strings (`typeof(TRequest).Name`) never go stale and are not part of the choice. NIS2 is a gate: under A its stale attribute can keep an old decision until restart, which the guide states in the same sentence.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Circuit breaker state of Encina.Polly (Dilemma D4)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Not cleared: `DatabaseCircuitBreakerPipelineBehavior._circuitBreakerCache` (`src/Encina.Polly/Behaviors/DatabaseCircuitBreakerPipelineBehavior.cs:55`) and `CircuitBreakerPipelineBehavior._circuitBreakerCache` (`CircuitBreakerPipelineBehavior.cs:20`) keep the breaker's open or closed state** | Clearing would reset an open breaker to closed, which fails open against a failing dependency; `Encina.Polly` needs no handler and no `InternalsVisibleTo` (the csproj has none for the unit tests) | A change to circuit breaker options needs a restart |
| **B) Cleared, with the handler and an `InternalsVisibleTo` for the unit tests** | New options apply without restart | An open breaker closes on every edit, hiding the failure the breaker protects against |

### Chosen Option: **A — not cleared** (recommended, pending the maintainer)

### Rationale

A wins because the entries are state, not metadata derived from the type; B wins if developers change breaker thresholds during a session and accept the reset. Under B one more pull request edits the two hosts and adds `Encina.Polly` handler, manifest and test.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Entries that are state, not a cache: the Marten location markers</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `CryptoShredRoutingErasureStrategy.MartenLocations` is not cleared** | The markers are written by the locator for each produced location (`MartenEventPersonalDataLocator.cs:152`) and read when routing the erasure (`CryptoShredRoutingErasureStrategy.cs:81`); they are keyed by the location instance (a `ConditionalWeakTable`, `:35`), so a metadata update never makes one stale | None |
| **B) Cleared with the other caches** | Uniform | A marker removed between locate and erase sends a Marten location to the inner strategy instead of crypto-shredding (`:81`): a wrong erasure route, with no benefit because the key is the instance and not a type |

### Chosen Option: **A — not cleared**

### Rationale

The entries cannot be recomputed from type metadata, so clearing them loses information; there is no scenario where clearing wins, which is why this is not a Dilemma. The other five Marten declarations (`Shapes`, `Reaches`, `FrameworkAssemblies`, `Stores`, `StagingNeeded`) are type caches and are cleared.

**Class:** Settled
**Settled by:** `src/Encina.Marten.GDPR/Erasure/CryptoShredRoutingErasureStrategy.cs:35,50,53,81` and `src/Encina.Marten.GDPR/Locator/MartenEventPersonalDataLocator.cs:152` (the markers are written once per produced location and read to route it)

</details>

<details>
<summary><strong>7. Handlers contain no catch, and none can throw (Dilemma D5)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) No `catch`: each handler is a sequence of `ConcurrentDictionary.Clear()` and `ConditionalWeakTable.Clear()` calls, which do not throw; the acceptance criterion "No handler throws" is proven by tests that call every handler with `null` and with types** | Nothing is swallowed: if a future clearer could throw it reaches the runtime instead of leaving a stale security entry unnoticed; no logging, so no EventIds | The guarantee rests on the clearers staying simple |
| **B) A `try`/`catch` per clearer that logs by error code through `ForLogging()` and continues with the next** | One failing clearer cannot stop the others | Needs a logger in a static handler (none exists), a new EventId range per assembly or one shared range, and a failure that is logged but leaves a stale gate entry |

### Chosen Option: **A — no catch** (recommended, pending the maintainer)

### Rationale

A wins because the calls cannot throw today and a swallowed failure on an attribute cache of a security or compliance gate is the worse outcome (fail closed, AGENTS.md section 3); B wins if a clearer with side effects appears. Under B the plan assigns no EventIds itself: the range is "to be assigned by the orchestrator" from the registry block of the area.

**Class:** Dilemma

</details>

<details>
<summary><strong>8. Name and shape of the clearers</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `internal static void ClearCache()` on each host, the name nine hosts already use** | One convention; the nine existing methods (`CompiledExpressionScheduledMessageDispatcher.cs:83`, `EncryptedMessageAttributeCache.cs:53`, `AuditPipelineBehavior.cs:355`, `RequestMetadataExtractor.cs:141`, `EncryptedPropertyCache.cs:128`, `PIIPropertyScanner.cs:237`, `EncodingPropertyCache.cs:160`, `SanitizationPropertyCache.cs:160`, `SecretPropertyCache.cs:126`) keep their callers (tests and benchmarks, among them `AuditPipelineBehaviorContractTests.cs:25,60,97,149` and `AuditMaskingFailClosedTests.cs:350,377`) unchanged | The summaries that say "Intended for test isolation only" are reworded |
| **B) A new name such as `ClearHotReloadCaches` next to the old one** | Leaves the old summaries untouched | Two methods that do the same, which is dead duplication |

### Chosen Option: **A — `ClearCache()`**

### Rationale

The convention exists in the code; `CryptoShreddedPropertyClassifier.ResetForTests()` (`src/Encina.Marten.GDPR/Metadata/CryptoShreddedPropertyClassifier.cs:68`, no caller in `src` or `tests` on `origin/main`) is renamed to `ClearCache()` in the same way.

**Class:** Trivial
**Settled by:** the existing `ClearCache()` convention of six hosts (`src/Encina.Messaging.Encryption/EncryptedMessageAttributeCache.cs`, `src/Encina.Security.Encryption/EncryptedPropertyCache.cs`, `src/Encina.Security.PII/Internal/PIIPropertyScanner.cs`, `src/Encina.Security.Sanitization/EncodingPropertyCache.cs`, `src/Encina.Security.Sanitization/SanitizationPropertyCache.cs`, `src/Encina.Security.Secrets/Injection/SecretPropertyCache.cs`); AGENTS.md section 3 ("every line serves a current purpose")

</details>

---

## Implementation Phases

### Phase 1: Messaging (pull request 1)

> **Goal**: A metadata update clears the four Messaging caches.

<details>
<summary>Tasks</summary>

1. `src/Encina.Messaging/RuntimeTypeRequestDispatcher.cs` and `Serialization/MessageSerializerRuntimeType.cs` (edited): `internal static void ClearCache()` and `internal static int CachedEntryCount` next to each dictionary; `Scheduling/CompiledExpressionScheduledMessageDispatcher.cs` (edited): its `ClearCache()` already exists (`:83`), only `CachedEntryCount` is added (the count lets the tests observe emptiness; internal, no behavior).
2. `src/Encina.Messaging/HotReload/MessagingHotReloadHandler.cs` (new, internal static): `[assembly: MetadataUpdateHandler(typeof(MessagingHotReloadHandler))]`, `ClearCache(Type[]? updatedTypes)` calling the three clearers; `UpdateApplication` is not declared.
3. `src/Encina.Messaging.Encryption/EncryptedMessageAttributeCache.cs` (edited): reword the summary of `ClearCache()` and add `CachedEntryCount`; `HotReload/MessagingEncryptionHotReloadHandler.cs` (new).
4. Tests: `tests/Encina.UnitTests/Messaging/HotReload/MessagingHotReloadHandlerTests.cs` fills each cache through the real code (a dispatch of a runtime-typed request, a scheduled message dispatch, a serialization of a runtime type, an encrypted attribute lookup), calls both handlers with `null` and with a type array, and asserts the counts are zero and that a second use works. The encryption test sits in the same file only if the unit project references both packages (it does: both have `Encina.UnitTests` in `InternalsVisibleTo`); otherwise it is a second file in this pull request.
5. Manifests `Encina.Messaging.json` and `Encina.Messaging.Encryption.json` through `mechanical-fixer` (new rows and targets of the table of Phase 8).

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT:
- Issue #4595, plan docs/plans/hot-reload-static-caches-implementation-plan-4595.md. D1 to D5 of the plan are recommended, pending the maintainer: follow its Maintainer Decisions section if it exists.
- #425 owns the core handler; this pull request is independent of it.

TASK:
Add ClearCache() and CachedEntryCount to the four Messaging cache hosts, the two internal handlers and their unit tests.

KEY RULES:
- Handlers are internal static classes with [assembly: MetadataUpdateHandler(typeof(...))]; no catch, no logging, no new public API.
- Clearing is toward re-reading: an empty cache means the next call recomputes.
- Tests call the handler methods directly; never rely on a hot reload agent.

REFERENCE FILES:
- src/Encina.Messaging/RuntimeTypeRequestDispatcher.cs
- src/Encina.Messaging/Scheduling/CompiledExpressionScheduledMessageDispatcher.cs
- src/Encina.Messaging/Serialization/MessageSerializerRuntimeType.cs
- src/Encina.Messaging.Encryption/EncryptedMessageAttributeCache.cs
```

</details>

---

### Phase 2: Security (pull requests 2, 3 and 4)

> **Goal**: A metadata update clears the eleven Security caches.

<details>
<summary>Tasks</summary>

1. **Pull request 2 — `Encina.Security`, `Encina.Security.Audit`**: `DefaultResourceOwnershipEvaluator.cs` (edited: `ClearCache()`, `CachedEntryCount`); `Encina.Security/HotReload/SecurityHotReloadHandler.cs` (new). In `Encina.Security.Audit`: `AuditAttributeCaches.cs` (new internal static non-generic holder of `ShouldAuditCache`, moved from `AuditPipelineBehavior<TRequest,TResponse>`, `AuditPipelineBehavior.cs:49`), `AuditPipelineBehavior.cs` (edited: reads the holder, logic unchanged; its existing generic `ClearCache()` (`:355`) stays and delegates to the holder, so the callers in `AuditPipelineBehaviorContractTests.cs:25,60,97,149` and `AuditMaskingFailClosedTests.cs:350,377,588` are not edited and PR 2 keeps its file count), `RequestMetadataExtractor.cs` (edited: its `ClearCache()` already exists, `:141`, only `CachedEntryCount` is added for `EntityIdPropertyCache`, `:13`), `HotReload/AuditHotReloadHandler.cs` (new). Two unit test files, two manifests.
2. **Pull request 3 — `Encina.Security.PII`, `Encina.Security.AntiTampering`**: `PIIPropertyScanner.cs` (edited: reword `ClearCache()`), `PIIMaskingPipelineBehavior.cs` (edited: `MaskObjectMethods`, `:68`, moves to the new `PIIMaskingMethodCache.cs`), `HotReload/PIIHotReloadHandler.cs` (new); `HMACValidationPipelineBehavior.cs` (edited: `AttributeCache`, `:74`, moves to the new `HMACSignatureAttributeCache.cs`), `HotReload/AntiTamperingHotReloadHandler.cs` (new). Two unit test files, two manifests.
3. **Pull request 4 — `Encina.Security.BreakTheGlass`, `Encina.Security.Encryption`, `Encina.Security.Secrets`**: `BreakTheGlassSubjectIdConversion.cs` (edited: `ClearCache()` for `ValuePropertyCache`, `:45`; the `IntegerTypes` set at `:31` is a constant set and stays), `EncryptedPropertyCache.cs` and `SecretPropertyCache.cs` (edited: reword the existing `ClearCache()`), three handlers (new), three unit test files, three manifests.
4. `Encina.Security.Sanitization` (two cache hosts) goes with SignalR in Phase 3 because pull request 4 is already at 12 files.
5. Every handler is a copy of the shape of Phase 1 item 2; the Audit and PII handlers also call the holders.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT:
- Issue #4595, Phase 2 (pull requests 2, 3, 4). The Messaging pull request set the handler shape; each pull request here is independent.

TASK:
Add the clearers, the three non-generic holders (Audit, PII masking methods, HMAC attribute cache) and one internal handler per assembly, with unit tests.

KEY RULES:
- Generic hosts read through the holder and keep their logic unchanged: run their existing tests.
- A cleared security cache means attributes are read again, never that a request is allowed.
- No catch, no logging, no public API; one test file per assembly handler.

REFERENCE FILES:
- src/Encina.Security.Audit/AuditPipelineBehavior.cs (:49)
- src/Encina.Security.PII/PIIMaskingPipelineBehavior.cs (:68)
- src/Encina.Security.AntiTampering/Pipeline/HMACValidationPipelineBehavior.cs (:74)
- src/Encina.Security.Encryption/EncryptedPropertyCache.cs
```

</details>

---

### Phase 3: Sanitization and SignalR (pull request 5)

> **Goal**: The two Sanitization caches and the two SignalR caches are cleared.

<details>
<summary>Tasks</summary>

1. `Encina.Security.Sanitization`: `EncodingPropertyCache.cs`, `SanitizationPropertyCache.cs` (edited: reword the existing `ClearCache()`, add `CachedEntryCount`), `HotReload/SanitizationHotReloadHandler.cs` (new), unit test, manifest.
2. `Encina.SignalR`: `SignalRNotificationBroadcaster.cs` (edited: `ClearCache()` clearing `AttributeCache` and `ConditionalPropertyCache`, `:49-50`; both are `private static` of a public sealed class, the clearer is internal and the assembly has `InternalsVisibleTo` for `Encina.UnitTests`), `HotReload/SignalRHotReloadHandler.cs` (new), unit test, manifest.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT:
- Issue #4595, Phase 3 (pull request 5).

TASK:
Reword the two Sanitization clearers, add the SignalR clearer, the two handlers and their unit tests.

KEY RULES:
- SignalRNotificationBroadcaster stays public API-compatible: the new members are internal, PublicAPI files unchanged.
- Handlers: internal, no catch, no logging.

REFERENCE FILES:
- src/Encina.Security.Sanitization/EncodingPropertyCache.cs
- src/Encina.SignalR/SignalRNotificationBroadcaster.cs
```

</details>

---

### Phase 4: Compliance (pull requests 6 to 10)

> **Goal**: A metadata update clears the 21 Compliance caches.

<details>
<summary>Tasks</summary>

1. **Pull request 6 — AIAct, Attestation**: `DefaultHumanOversightEnforcer.cs` (edited, `:32`), `AIActCompliancePipelineBehavior.cs` (edited, `:61`) and new `AIActAttributeCache.cs`; `AttestationPipelineBehavior.cs` (edited, `:52`) and new `AttestationAttributeCache.cs`; two handlers, two tests, two manifests.
2. **Pull request 7 — Anonymization, BreachNotification**: `DefaultAnonymizer.cs`, `DefaultPseudonymizer.cs`, `DefaultRiskAssessor.cs` (edited, `PropertyCache` each), `SecurityEventFactory.cs` (edited, `PropertyCache`, `:31`); two handlers, two tests, two manifests.
3. **Pull request 8 — Consent, CrossBorderTransfer**: `ConsentRequiredPipelineBehavior.cs` (edited, `:57-58`) and new `ConsentAttributeCaches.cs`, `SubjectIdConversion.cs` (edited, `:62`); `TransferBlockingPipelineBehavior.cs` (edited, `:69-70`) and new `TransferBlockingCaches.cs`; two handlers, two tests, two manifests.
4. **Pull request 9 — DPIA, DataSubjectRights**: `DPIARequiredPipelineBehavior.cs` (edited, `:71`) and new `DPIAAttributeCache.cs`; `DefaultDataSubjectIdExtractor.cs` (edited, `:45`), `SubjectIdConversion.cs` (edited, `:64`); two handlers, two tests, two manifests.
5. **Pull request 10 — GDPR, PrivacyByDesign**: `GDPRCompliancePipelineBehavior.cs` (edited, `:63`) and new `GDPRAttributeCache.cs`; `DataMinimizationPipelineBehavior.cs` (edited, `:95-96`) and new `DataMinimizationCaches.cs`, `DefaultDataMinimizationAnalyzer.cs` (edited, `internal` `MetadataCache`, `:41`), `DefaultPrivacyByDesignValidator.cs` (edited, `:41`); two handlers, two tests, two manifests.
6. `Encina.Compliance.ProcessorAgreements` is Phase 5 (pull request 12); `Encina.Compliance.NIS2` is not touched (Design Choice 4).
7. A cache whose value type is an internal type (for example `AIActAttributeInfo`) stays internal in the holder: a public constructor never takes it.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT:
- Issue #4595, Phase 4 (pull requests 6 to 10). Each pull request is independent of the others.

TASK:
Move the dictionaries of the generic compliance behaviors to non-generic holders, add ClearCache() to the non-generic hosts, one handler per assembly and the unit tests.

KEY RULES:
- Compliance gates fail closed: a cleared attribute cache is read again; the behavior's logic does not change.
- Run each behavior's existing unit, guard and contract tests unchanged.
- Handlers: internal, no catch, no logging.

REFERENCE FILES:
- src/Encina.Compliance.GDPR/GDPRCompliancePipelineBehavior.cs (:63)
- src/Encina.Compliance.Consent/ConsentRequiredPipelineBehavior.cs (:57-58)
- src/Encina.Compliance.PrivacyByDesign/DataMinimizationPipelineBehavior.cs (:95-96)
```

</details>

---

### Phase 5: Core sharding, Marten.GDPR, ProcessorAgreements and the testing packages (pull requests 11 and 12)

> **Goal**: The remaining 14 declarations are cleared or justified.

<details>
<summary>Tasks</summary>

1. **Pull request 11 — core sharding and Marten.GDPR**: `CompoundShardKeyExtractor.cs` (`:31`), `ReferenceTables/EntityMetadataCache.cs` (`:29`) and `ShardKeyExtractor.cs` (`:25`) (edited: public static classes, so `ClearCache()` is `internal`); the call joins `CoreHotReloadCaches.Clear()` of #425 pull request 1 (edited), so core keeps one handler; `Encina.Marten.GDPR`: `CryptoShreddedPropertyClassifier.cs` (rename `ResetForTests()` to `ClearCache()` and add `FrameworkAssemblies`), `RecordConstructorInspector.cs` (`Stores`, `:34`), `CryptoShredderSerializer.cs` (`StagingNeeded`, `:62`), `HotReload/MartenGdprHotReloadHandler.cs` (new); `MartenLocations` is not cleared (Design Choice 6). **Needs #425 pull request 1 merged.**
2. **Pull request 12 — ProcessorAgreements, Pact, Testcontainers**: `ProcessorValidationPipelineBehavior.cs` (edited, `:77`) and new `ProcessorAttributeCache.cs`; `EncinaPactProviderVerifier.cs` (edited, `s_requestTypeCache`, `:48`); `ConfiguredContainerFixture.cs` (edited, `GetConnectionStringMethodCache`, `:38`) and new `ContainerFixtureMethodCache.cs`; three handlers, three tests, three manifests.
3. `Encina.Polly` is not touched (Design Choice 5).

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT:
- Issue #4595, Phase 5 (pull requests 11 and 12). Pull request 11 starts only after #425 pull request 1 (CoreHotReloadCaches) is on main.

TASK:
Add the sharding, Marten.GDPR, ProcessorAgreements, Pact and Testcontainers clearers and handlers with unit tests.

KEY RULES:
- Never clear CryptoShredRoutingErasureStrategy.MartenLocations (markers, not a cache).
- Rename ResetForTests to ClearCache in one step; it has no caller.
- Handlers: internal, no catch, no logging.

REFERENCE FILES:
- src/Encina/Sharding/ShardKeyExtractor.cs
- src/Encina.Marten.GDPR/Metadata/CryptoShreddedPropertyClassifier.cs
- src/Encina.Testing.Testcontainers/ConfiguredContainerFixture.cs
```

</details>

---

### Phase 6: Cross-Cutting Integration

> **Goal**: Every function of the matrix is evaluated and the integrated ones are done.

<details>
<summary>Tasks</summary>

1. Fail closed is the only cross-cutting function integrated: every cleared gate cache is read again after the clear (Phases 2, 4).
2. No tenant, module or user identifier exists in any handler (ADR-054 D4: no per-request telemetry is emitted).
3. No new error code, so no ADR-062 `ErrorCategory` is declared by this plan.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT:
- Issue #4595; the handlers of Phases 1-5 exist.

TASK:
Verify the matrix against the code and fix any gap; add no feature.

KEY RULES:
- No handler gains logging or telemetry in this phase.

REFERENCE FILES:
- AGENTS.md section 6
```

</details>

---

### Phase 7: Observability

> **Goal**: None added; stated so that the allocation tests are not expected to change.

<details>
<summary>Tasks</summary>

1. No `ActivitySource`, `Meter` or `[LoggerMessage]`: no EventId range is claimed, `EventIdRanges.cs` and `docs/engineering/eventid-block-registry.md` are not edited by this plan (the coordinator of #425 reports hot reload updates; these handlers log nothing, as the handlers of #425 do).
2. Under Design Choice 7 option B the range would be "to be assigned by the orchestrator".

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT:
- Issue #4595, Phase 7.

TASK:
Confirm no [LoggerMessage] was added and the EventId architecture tests are unchanged.

KEY RULES:
- Never invent an EventId range.

REFERENCE FILES:
- tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs
```

</details>

---

### Phase 8: Testing

> **Goal**: Every flag reaches its target in the pull request that sets it.

<details>
<summary>Tasks</summary>

1. **Unit** for every handler and clearer (pull request of the assembly). **Guard**: no public constructor or method is added (every handler, holder and clearer is internal), so no guard test exists; a nullable `Type[]?` parameter that accepts null is covered by a unit test of the valid result, not an exception test. **Contract, Property, Integration, Load, Benchmark**: not applicable (no public interface, no complex logic, no provider, a development-time path), stated in each pull request.
2. **Per-file targets.** Existing rows quote the real manifest numbers of `origin/main` and are not lowered; rows with no targets today get a first unit target that is a floor derived from the number of unit test files that name the host on `origin/main` (2 or more: 60; 1: 40; none: 15), which the existing behavior tests plus the handler test of the same pull request reach; no coverage run was taken for this plan, so the worker measures with the command of AGENTS.md section 9 and sets the target to the measured value when it is higher than the floor.

   | File (pull request) | Unit | Guard | Contract | Justification |
   |------|-----:|------:|---------:|---------------|
   | Every `*HotReloadHandler.cs`, 25 files (1 to 12) | 100 | 0 | 0 | One static method of straight-line `Clear` calls, run directly with `null` and with types; internal, no checked parameter, so guard tests cannot reach it |
   | Every new holder (`AuditAttributeCaches`, `PIIMaskingMethodCache`, `HMACSignatureAttributeCache`, `AIActAttributeCache`, `AttestationAttributeCache`, `ConsentAttributeCaches`, `TransferBlockingCaches`, `DPIAAttributeCache`, `GDPRAttributeCache`, `DataMinimizationCaches`, `ProcessorAttributeCache`, `ContainerFixtureMethodCache`) (2 to 12) | 100 | 0 | 0 | One dictionary and `ClearCache()`, exercised by the behavior tests and the handler test |
   | `DefaultResourceOwnershipEvaluator.cs` (2) | 60 (no unit target today; 2 unit test files name it) | 85 (current guard, unchanged) | 95 (current, unchanged) | Only internal members are added, run by the handler test; the existing targets are not lowered |
   | `DefaultHumanOversightEnforcer.cs` (6) | 60 (no unit target today; 2 unit test files) | 95 (current, unchanged) | 0 | One internal clearer, run by the handler test |
   | `CompiledExpressionScheduledMessageDispatcher.cs` (1) | 95 (current) | 5 (current) | 0 | One internal clearer, run by the handler test |
   | `AuditPipelineBehavior.cs` (2) | 98 (current) | 21 (current) | 73 (current) | Reads the holder; logic unchanged; the existing tests run unchanged; integration 55 unchanged |
   | `BreakTheGlassSubjectIdConversion.cs` (4) | 100 (current) | 65 (current) | 0 (current) | An internal clearer is added, run by the handler test; property 15 unchanged |
   | `EncryptedPropertyCache.cs` (4) | 85 (current) | 85 (current) | 80 (current) | Existing `ClearCache()` reworded and a count added |
   | `PIIPropertyScanner.cs` (3) | 95 (current) | 0 | 0 | Same; property 70 unchanged |
   | `EncryptedMessageAttributeCache.cs` (1) | 100 (current) | 0 (current) | 0 | Same |
   | `RequestMetadataExtractor.cs` (2) | 40 (no target today; 1 unit test file) | 0 | 0 | Its `ClearCache()` already exists (`:141`); a count is added and run by the handler test |
   | `SecretPropertyCache.cs` (4) | 60 (no target today; 3 unit test files) | 0 | 0 | Existing `ClearCache()` reworded and a count added |
   | `AIActCompliancePipelineBehavior.cs` (6), `AttestationPipelineBehavior.cs` (6) | 97, 98 (current) | 8, 20 (current) | 95, 98 (current) | Dictionary moves to the holder; existing tests unchanged |
   | `ConsentRequiredPipelineBehavior.cs` (8) | 40 (no unit target today) | 12 (current) | 90 (current) | Reads the holder; existing tests unchanged; the new unit target is reached by the existing behavior tests |
   | `SignalRNotificationBroadcaster.cs` (5) | 95 (current) | 0 | 0 | Adds one internal clearer run by the handler test |
   | `ShardKeyExtractor.cs`, `CompoundShardKeyExtractor.cs` (11) | 100, 100 (current) | 5, 1 (current) | 0 | One internal clearer each, run by the handler test |
   | `EncinaPactProviderVerifier.cs` (12) | 90 (current) | 10 (current) | 0 | One internal clearer, run by the handler test |
   | Hosts with 2 or more unit test files naming them on `origin/main` (`git grep -l "<Host>" -- tests/Encina.UnitTests`): `DefaultRiskAssessor` (2), `TransferBlockingPipelineBehavior` (3), `DefaultDataSubjectIdExtractor` (4), `DPIARequiredPipelineBehavior` (2), `DefaultDataMinimizationAnalyzer` (2), `ProcessorValidationPipelineBehavior` (2), `CryptoShreddedPropertyClassifier` (2), `CryptoShredderSerializer` (4), `PIIMaskingPipelineBehavior` (4), `HMACValidationPipelineBehavior` (2) | 60 | 0 (no guard-reachable member is added) | 0 | A first unit target set as a floor from the count of existing unit test files, plus the handler test of the pull request; a floor cannot be lowered later, and the pull request raises it to the measured value (AGENTS.md section 9 command) when the measurement is higher |
   | Hosts with exactly 1 unit test file: `DefaultAnonymizer`, `GDPRCompliancePipelineBehavior`, `DataMinimizationPipelineBehavior`, `DefaultPrivacyByDesignValidator`, `RecordConstructorInspector`, `ConfiguredContainerFixture`, `RuntimeTypeRequestDispatcher`, `MessageSerializerRuntimeType`, `EntityMetadataCache`, `SubjectIdConversion` of DataSubjectRights | 40 | 0 | 0 | The same floor for hosts with one unit test file, several driven mostly by integration or fixture paths |
   | `EncodingPropertyCache.cs` (5, 2 unit test files), `SanitizationPropertyCache.cs` (5, 4 unit test files) | 60 | 0 | 0 | Existing `ClearCache()` reworded and a count added; the same floor |
   | `SecurityEventFactory.cs` (7) | 15 | 0 | 0 | No unit test names it today; the handler test and the existing detection tests reach only the clearer and the property read path |

3. Run `crap-gate` for every touched method (a clearer is one call, a moved lookup does not change complexity) and `coverage-report.cs --check-justifications`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 8</summary>

```text
CONTEXT:
- Issue #4595, Phase 8. Each pull request carries the tests that reach its own targets.

TASK:
Measure per-flag coverage of the touched files from the repository root, close the gaps and run crap-gate and the justification check.

KEY RULES:
- Tests execute real code; never lower a manifest target; never swallow an exception thrown by the code under test.
- A test of a handler fills the real cache first, then calls the handler, then asserts the cache is empty and a second use works.

REFERENCE FILES:
- .github/coverage-manifest/Encina.Messaging.json
- docs/testing/coverage-measurement-methodology.md
```

</details>

---

### Phase 9: Documentation & Finalization (pull request 13)

> **Goal**: A developer knows which packages are covered and what still needs a restart.

<details>
<summary>Tasks</summary>

1. The hot reload guide of #425 gains a "Covered packages" section (through `docs-writer`): the 25 assemblies plus core sharding, the two justified exceptions (Polly breaker state, Marten markers) and the eight per-closed-generic fields that need a restart (Design Choice 4); needs #425 pull request 5 merged.
2. `changelog.d/4595-hot-reload-static-caches.added.md` (through `mechanical-fixer`).
3. No ADR (the choices are recorded here); no `PublicAPI` change (everything is internal).

</details>

<details>
<summary>Prompt for AI Agents — Phase 9</summary>

```text
CONTEXT:
- Issue #4595, Phase 9 (pull request 13). Code merged.

TASK:
Write the guide section and the changelog fragment.

KEY RULES:
- No hand-typed coverage figures; English only; no private application names.

REFERENCE FILES:
- .claude/skills/encina-docs/SKILL.md
- changelog.d/README.md
```

</details>

---

### Proposed split into pull requests (limit 15 files and 1500 lines each)

| PR | Content | Files | Approx. lines |
|----|---------|------:|--------------:|
| 1 | Messaging: 3 hosts, 1 encryption host, 2 handlers, 2 manifests, 2 test files | 10 | 520 |
| 2 | Security, Audit: 3 hosts, 1 holder, 2 handlers, 2 manifests, 2 tests | 10 | 460 |
| 3 | PII, AntiTampering: 3 hosts, 2 holders, 2 handlers, 2 manifests, 2 tests | 11 | 500 |
| 4 | BreakTheGlass, Encryption, Secrets: 3 hosts, 3 handlers, 3 manifests, 3 tests | 12 | 540 |
| 5 | Sanitization, SignalR: 3 hosts, 2 handlers, 2 manifests, 2 tests | 9 | 400 |
| 6 | AIAct, Attestation: 3 hosts, 2 holders, 2 handlers, 2 manifests, 2 tests | 11 | 520 |
| 7 | Anonymization, BreachNotification: 4 hosts, 2 handlers, 2 manifests, 2 tests | 10 | 440 |
| 8 | Consent, CrossBorderTransfer: 3 hosts, 2 holders, 2 handlers, 2 manifests, 2 tests | 11 | 520 |
| 9 | DPIA, DataSubjectRights: 3 hosts, 1 holder, 2 handlers, 2 manifests, 2 tests | 10 | 440 |
| 10 | GDPR, PrivacyByDesign: 4 hosts, 2 holders, 2 handlers, 2 manifests, 2 tests | 12 | 560 |
| 11 | Core sharding (3 hosts, `CoreHotReloadCaches.cs`, `Encina.json`, 1 test), Marten.GDPR (3 hosts, handler, manifest, test) | 12 | 520 |
| 12 | ProcessorAgreements (host, holder), Pact (host), Testcontainers (host, holder), 3 handlers, 3 manifests, 3 tests | 14 | 640 |
| 13 | Guide section, changelog fragment | 2 | 90 |

Pull requests 1 to 10 and 12 are independent of each other and of #425; pull request 11 needs #425 pull request 1 (it edits `CoreHotReloadCaches.cs`); pull request 13 needs #425 pull request 5 and the code pull requests. No interface is changed, so no implementer or test double is touched; no public constructor is added, so no guard or DI test is needed; `PublicAPI` files are untouched. The file counts include every file (hosts, holders, handlers, manifests, test files); a pull request that measures over 15 files or 1,500 lines when briefed is split again.

---

## Research

### Relevant Standards & Specifications

| Reference | What it defines | Use in this feature |
|-----------|-----------------|---------------------|
| .NET `MetadataUpdateHandlerAttribute` | `ClearCache` and `UpdateApplication` contract | Design Choice 2 |
| AGENTS.md sections 1, 3 and 6 | Opt-in, fail closed, 12 functions | Design Choices 5 and 7, Phase 6 |
| SPEC-000 section 2 and DEC-009 | Hot reload is in 1.0 | Scope |
| ADR-054 (D4) | Tenant tags only where multi-tenancy is on | No tenant data in handlers |
| ADR-062 | Error category contract | No new error code |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `ClearCache()` of nine hosts | The nine files listed in Design Choice 8 | Reused; summaries that say "test isolation only" reworded |
| `ResetForTests()` | `src/Encina.Marten.GDPR/Metadata/CryptoShreddedPropertyClassifier.cs:68` | Renamed to `ClearCache()` |
| `CoreHotReloadCaches.Clear()`, handler shape | #425 pull request 1 | Sharding clearers join it |
| Hot reload guide | #425 pull request 5 | "Covered packages" section |
| `InternalsVisibleTo` for `Encina.UnitTests` | the csproj of every touched assembly except `Encina.Polly` | Unit tests of the internal handlers |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| none | none | Handlers log nothing (Design Choice 7); under option B the range is to be assigned by the orchestrator from the area block of the registry |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Production code (new) | 37 | 25 handlers, 12 holders |
| Production code (edited) | 43 | The cache hosts of the 25 assemblies, the three core sharding hosts and `CoreHotReloadCaches.cs` |
| Manifests | 26 | One per assembly, plus `Encina.json` |
| Tests | 26 | One unit test file per handler, plus one for the core sharding clearers |
| Documentation | 2 | Guide section, changelog fragment |
| **Total** | **134 file touches over 13 pull requests (37 + 43 + 26 + 26 + 2), equal to the sum of the split table: 10 + 10 + 11 + 12 + 9 + 11 + 10 + 11 + 10 + 12 + 12 + 14 + 2** | The split table is the authority |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT:
- Encina is a pre-1.0 .NET 10 / C# 14 library; Either<EncinaError, T>; no [Obsolete], no compatibility layers.
- Issue #4595: clear the remaining static caches on a metadata update. Plan: docs/plans/hot-reload-static-caches-implementation-plan-4595.md; the Dilemmas D1 to D5 are recommended, pending the maintainer.

IMPLEMENTATION OVERVIEW (13 pull requests, each builds alone):
1. Messaging (Phase 1). 2-4. Security (Phase 2). 5. Sanitization and SignalR (Phase 3).
6-10. Compliance (Phase 4). 11-12. Core sharding, Marten.GDPR, ProcessorAgreements, Pact, Testcontainers (Phase 5).
13. Documentation (Phase 9).

KEY PATTERNS:
- One internal handler per assembly: [assembly: MetadataUpdateHandler], ClearCache(Type[]?), no catch, no logging.
- Statics of a generic class move to a non-generic holder; non-generic hosts get an internal ClearCache() and CachedEntryCount.
- Never clear CryptoShredRoutingErasureStrategy.MartenLocations or the Polly circuit breaker caches.
- A cleared gate cache is read again; clearing never allows a request.

REFERENCE FILES:
- docs/plans/aspire-hot-reload-implementation-plan-425.md
- src/Encina.Security.PII/Internal/PIIPropertyScanner.cs
- src/Encina.Compliance.GDPR/GDPRCompliancePipelineBehavior.cs
- src/Encina.Marten.GDPR/Metadata/CryptoShreddedPropertyClassifier.cs
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Not applicable: the feature clears caches; it adds none |
| 2 | OpenTelemetry | ❌ | Not applicable, as in the issue: no spans or meters |
| 3 | Structured Logging | ❌ | Not applicable: handlers log nothing (Design Choice 7 option B would add it); #425's coordinator reports updates |
| 4 | Health Checks | ❌ | Not applicable: a development-time path with no checkable dependency |
| 5 | Validation | ❌ | Not applicable: the handlers take no input that is used |
| 6 | Resilience | ❌ | Not applicable: no external call; the circuit breaker caches are deliberately left alone (Design Choice 5) |
| 7 | Distributed Locks | ❌ | Not applicable: per-process state |
| 8 | Transactions | ❌ | Not applicable: no store is touched; the transaction behavior's static fields are Design Choice 4 |
| 9 | Idempotency | ❌ | Not applicable: clearing a cache twice is harmless by nature |
| 10 | Multi-Tenancy | ❌ | Not applicable: no tenant data; no tenant-qualified key or tag is created |
| 11 | Module Isolation | ❌ | Not applicable: the handlers clear process-wide caches that no module owns |
| 12 | Audit Trail | ❌ | Not applicable: a development-only event, not a change of user data |

---

## Prerequisites & Dependencies

- #425 pull request 1 (`CoreHotReloadCaches`) before pull request 11; #425 pull request 5 (the guide) before pull request 13. The other pull requests need nothing.
- #425 itself: its code is not on `main` yet (no `HotReload` folder in `src/Encina`); only its plan is.
- No package is added; no `InternalsVisibleTo` is added (every touched assembly has it for `Encina.UnitTests`; `Encina.Polly`, which has none, is not touched).

---

## Next Steps

1. The maintainer answers D1 to D5 when work on #4595 starts; the answers go into `## Maintainer Decisions` and the markers are removed.
2. Pull requests 1 to 10 and 12 in any order; 11 after #425 pull request 1; 13 last.

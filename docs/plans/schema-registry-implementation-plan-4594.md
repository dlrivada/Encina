# Implementation Plan: Message schema registry integration for message contracts

> **Issue**: [#4594](https://github.com/dlrivada/Encina/issues/4594)
> **Type**: Feature
> **Complexity**: High (8 phases, 7 pull requests of 5 to 15 files)
> **Estimated Scope**: ~1,300 lines of production code + ~2,400 lines of tests
> **Family**: Aspire (aspire-2) follow-up of #424 (its Design Choice 7 recorded the omission). Related open issues by number: **#602** (`ISchemaRegistryProvider`: abstraction, Confluent and Apicurio) and **#259** (Confluent Schema Registry integration with serializers), **#2696** (Azure Schema Registry, post-1.0, written against the #602 interface), #4545 (the EventBridge schema registry integration, a separate transport feature). **This plan owns the abstraction, the in-memory implementation, one Confluent-compatible REST backend and the binding to message contracts** (Design Choice 1 says how that relates to #602 and #259).

---

## Summary

The issue asks for an optional schema registry abstraction so that services in different repositories can verify they agree on a message contract before exchanging messages. State of `origin/main` (`9bfcaedf5`), verified by reading and grep:

| Item | Today | Owner of what remains |
|------|-------|-----------------------|
| A schema registry abstraction | None in `src/` (a grep for `SchemaRegistry` finds only the database module registry, `IModuleSchemaRegistry`). Three open issues describe one: #602 (`ISchemaRegistryProvider`, `Task`-returning, nullable results), #259 (`ISchemaRegistry` and `ISchemaSerializer<T>`), this issue (`ISchemaRegistry` with `Either`) | **This plan**, as one abstraction with `Either` results (Design Choice 1) |
| Serialization seam | `IMessageSerializer` (`src/Encina.Messaging/Serialization/IMessageSerializer.cs:33,41`) is synchronous and returns `string`; `Serialize<T>` has no error channel. `EncryptingMessageSerializer` (`src/Encina.Messaging.Encryption/Serialization/EncryptingMessageSerializer.cs:51`) is the decorator precedent. `IOutboxMessage` has `Content` and `NotificationType` strings and no headers (`src/Encina.Messaging/Outbox/IOutboxMessage.cs:31,36`) | Design Choice 3 |
| Schema derivation | `JsonMessageSerializer` (`src/Encina.Messaging/Serialization/JsonMessageSerializer.cs`) is the default serializer, so the wire shape of a message is the `System.Text.Json` shape of its type; `System.Text.Json.Schema.JsonSchemaExporter` derives a JSON Schema from the same options, with no new package | Design Choice 2 |
| Registry client | `Directory.Packages.props` has `Confluent.Kafka` and no schema client package; `Microsoft.Extensions.Http.Resilience` is available | Design Choice 4 |
| Azure Schema Registry | Out of 1.0: SPEC-000 section 6.1 lists #2696 among the cloud services without a free local emulator | #2696 |
| Health, resilience, telemetry | Patterns exist: `IEncinaHealthCheck` (`src/Encina.Messaging/Health/IEncinaHealthCheck.cs`), the resilience handler plan of #1233 | **This plan** |

Differences from the issue text: (1) the issue names `Encina.Messaging.SchemaRegistry` and `ISchemaRegistry`; the open issues #602 and #2696 (and the plan of #611) already name `Encina.SchemaRegistry` and `ISchemaRegistryProvider`, so Design Choice 1 asks which names win. (2) "How the registry integrates with `Encina.Messaging.Serialization`" cannot be a decorator that calls the registry per message while the serializer is synchronous and returns `string` (Design Choice 3).

**Delivered**: a new package with the abstraction (`register`, `get by subject and version`, `get by id`, `check compatibility`, `list`), an in-memory implementation for tests, a Confluent-compatible REST backend (Confluent Schema Registry and Apicurio Registry through its Confluent-compatible endpoint), a type-to-subject map, JSON Schema derivation from message types, a startup contract verifier (opt-in), a health check, options, telemetry and logs; the integration test runs against a registry container.

**Not in scope**: Avro and Protobuf serialization and schema ids embedded in Kafka messages (#259, which needs an asynchronous serializer contract); Azure Schema Registry (#2696); a decorator that calls the registry for every message (Design Choice 3 option B); schema evolution policy management beyond the registry's own compatibility mode.

**Affected packages**: `Encina.SchemaRegistry` (new), `Encina` (EventId range, to be assigned by the orchestrator).

**Provider category**: none of the AGENTS.md section 5 categories; the backends are this feature's own set (in-memory, Confluent-compatible REST), and one contract suite runs against both.

**Scope check (SPEC-000 section 6, DEC-009)**: the REST backend runs against a local Apicurio Registry container, so it is in 1.0; Azure Schema Registry is not (#2696).

**Error contract (ADR-062)** — categories read from the rule text of `docs/architecture/adr/062-error-category-contract.md`; every code is created with `EncinaErrors.Create(code, category, message)` with a constant message that never carries a schema body, credential or URL:

| Code | `ErrorCategory` | Rule | Meaning |
|------|-----------------|------|---------|
| `encina.schemaregistry.subject_not_mapped` | `Internal` | R1 (a configuration or topology entry) | A message type has no subject in the map |
| `encina.schemaregistry.subject_not_found` | `NotFound` | R1 (a runtime entity addressed by an id the caller supplies) | The registry has no such subject or version |
| `encina.schemaregistry.schema_not_found` | `NotFound` | R1 | No schema has the given global id |
| `encina.schemaregistry.incompatible` | `Conflict` | R2 (a version mismatch is `Conflict`) | The schema is not compatible with the subject's mode |
| `encina.schemaregistry.provider_not_registered` | `Internal` | R1 (a configuration entry) and R4 (a missing handler is `Internal`) | The verifier or health check runs and no `ISchemaRegistryProvider` is registered |
| `encina.schemaregistry.serialization_failed` | `Internal` | R4 | A schema or registry answer could not be written or read |
| `encina.schemaregistry.unavailable` | `Unavailable` | R7 (`network_error`, `rate_limited`) | The registry is unreachable or answered 429; a 5xx, 503 included, is `upstream_failed` (`server_error`) |
| `encina.schemaregistry.timeout` | `Timeout` | R7 (`timeout`) | The call exceeded `SchemaRegistryOptions.RequestTimeout` |
| `encina.schemaregistry.upstream_failed` | `UpstreamFailure` | R7 (`client_error`, `server_error`, `unexpected_response`; the upstream status is never passed through) | Any other non-success answer, a 5xx and a 4xx such as the registry's 422 included (`client_error`, `server_error`; the Refit precedent maps other 4xx to `encina.outbound.client_error`) |

`FailedPrecondition` is not used (forbidden before #3420). Cancellation is never a `Left`: an `OperationCanceledException` of the caller's token propagates (AGENTS.md section 3, ADR-052).

---

## Design Choices

<details>
<summary><strong>1. Relation to #602 and #259: one abstraction, which names (Dilemma D1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One abstraction under the names the open issues already use: package `Encina.SchemaRegistry`, interface `ISchemaRegistryProvider`, with `Either` results; this plan's backend serves the Confluent and Apicurio backend scope of #602 (not its Avro, Protobuf and serializer criteria); #259's Kafka serializers and #2696 build on the same interface** | #2696 and the plan of #611 need no rename; one abstraction for four issues | The package name differs from the issue text; the maintainer reconciles #602, #259 and #4594 (duplicates or slices) |
| **B) The issue's names: `Encina.Messaging.SchemaRegistry` and `ISchemaRegistry`** | Matches this issue and its #424 citation | Two parallel abstractions (`ISchemaRegistry` here, `ISchemaRegistryProvider` in #602 and #2696) unless those issues are rewritten |

### Chosen Option: **A — `Encina.SchemaRegistry` and `ISchemaRegistryProvider`** (recommended, pending the maintainer)

### Rationale

A wins because #602 and #2696 already name `ISchemaRegistryProvider` (the plan of #611 mentions it once, in its related-issues list), and a second abstraction would have to be bridged; **#602 stays open for the criteria this plan drops** (Avro and Protobuf in `SchemaFormat`, serializer integration) and #259 for the Kafka serializers; B wins if the maintainer wants the registry to be a part of the messaging namespace and rewrites #602 and #2696. The phases do not change except for names and namespaces. The result type is not part of this Dilemma: every option returns `Either<EncinaError, T>` (Design Choice 9). #259's `ISchemaSerializer<T>` and Avro or Protobuf formats are not part of this plan (see Design Choice 2).

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Schema format and where the schema comes from (Dilemma D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) JSON Schema only, derived from the message type by `JsonSchemaExporter` with the application's `JsonSerializerOptions`; `SchemaFormat` has the member `Json`** | Matches what `JsonMessageSerializer` writes; no new dependency; the schema cannot drift from the serializer | Consumers that read Avro or Protobuf (Kafka ecosystems outside .NET) are not served |
| **B) Avro and Protobuf too (as #602 and #259 list), through the vendor serializers** | The Kafka ecosystem standard | Needs Avro and Protobuf libraries, an asynchronous serializer contract (Design Choice 3) and the #259 wire format; far over one worker pull request |
| **C) Schemas supplied as files by the application** | Contract-first | The application maintains the schema by hand and it drifts from the type |

### Chosen Option: **A — JSON Schema from the type** (recommended, pending the maintainer)

### Rationale

A wins because the serializer of today is JSON and the schema is then exactly its shape; B wins when Kafka consumers outside .NET read Avro, in which case #259 adds `Avro` and `Protobuf` to `SchemaFormat` and its serializers on this abstraction; C wins for teams that treat the schema file as the contract and the type as generated. `SchemaDefinition` carries the format, so B and C add members, not interfaces.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. How the registry binds to message serialization (Dilemma D3, issue D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A startup contract verifier (opt-in `VerifyOnStartup`): a hosted service maps each configured message type to its subject, derives the schema and calls `CheckCompatibilityAsync` (and `RegisterSchemaAsync` only when `AutoRegister` is on); the serializer is not touched** | No registry call per message; no sync-over-async; the failure is visible at deployment, which is where a contract break should surface; the serializer contract stays as it is | No per-message schema id on the wire |
| **B) A decorator `SchemaRegistryMessageSerializer` over `IMessageSerializer`, like `EncryptingMessageSerializer`, that frames each message with a schema id and checks the schema** | Per-message guarantee, the Confluent wire format | `IMessageSerializer.Serialize<T>` is synchronous and returns `string` with no error channel (`IMessageSerializer.cs:33,41`): a registry call per message would block a thread (the registry is a network call), a failure could only be an exception, and `Content` has no place for a schema id (`IOutboxMessage.cs:31,36`) |

### Chosen Option: **A — a startup verifier, no decorator** (recommended, pending the maintainer)

### Rationale

A wins because it delivers the issue's purpose (detect an incompatible change before a consumer fails) without changing a contract that every outbox, inbox, saga and scheduling component uses; B wins when the per-message wire id is required, which needs an asynchronous serializer contract first and is #259's concern. Under B the plan gains a phase and a breaking change to `IMessageSerializer` implementers (`JsonMessageSerializer`, `EncryptingMessageSerializer`, and the test doubles that `git grep "IMessageSerializer"` lists) before any decorator exists.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. The backend: how the REST registry is called (Dilemma D4, issue D1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One REST backend over `HttpClient` and `System.Text.Json` speaking the Confluent Schema Registry API, which Apicurio Registry also serves through its Confluent-compatible endpoint (`/apis/ccompat/...`)** | One implementation covers two registries (the Confluent and Apicurio scope of #602); no schema client package; the integration test needs one Apicurio container | The Confluent-compatible endpoint of Apicurio may lag the native API |
| **B) The Confluent SDK (`Confluent.SchemaRegistry`)** | Maintained client, caching included | A new package version to keep (only `Confluent.Kafka` is referenced today), and the SDK returns exceptions, not `Either`, so it is wrapped anyway |
| **C) Apicurio's native API plus a Confluent client** | Full Apicurio features | Two clients to maintain |

### Chosen Option: **A — the Confluent REST API over `HttpClient`** (recommended, pending the maintainer)

### Rationale

A wins on size and on covering both registries; B wins if the maintainer wants the vendor's client and its caching; C if native Apicurio features are needed. The integration test uses a local Apicurio Registry container in its in-memory mode, with the image pinned in one place by the LTS-or-stable rule of the repository (the Confluent registry needs a Kafka broker, so it is not the default test target). The options hold the registry URL and optional credentials; a password or token property is `[JsonIgnore]` and `ToString()` is overridden so logs never print it (AGENTS.md section 3).

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Which subject a message type uses (Dilemma D5)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) An explicit map: `options.Map<OrderCreated>("orders.created-value")`; an unmapped type is `encina.schemaregistry.subject_not_mapped`** | A rename of a CLR type does not change the contract's subject; an unknown type is never guessed (fail closed) | One line per message type |
| **B) A convention: the type's full name (the "record name" strategy of Confluent)** | Zero configuration | A namespace move silently registers a new subject and drops the compatibility history |
| **C) The transport topic or queue name (the "topic name" strategy)** | Matches Kafka habits | Encina messages are not tied to one transport topic, and several types can share one |

### Chosen Option: **A — an explicit map** (recommended, pending the maintainer)

### Rationale

A wins because the subject is the identity of the contract and should not change with refactoring; B wins when the number of types makes the map a burden and the team accepts the rename risk, in which case the map is filled by a naming function (`Func<Type, string>`) registered once; C wins for pure Kafka applications. Subjects are configuration, never tenant data: no tenant-qualified key is created and the reserved `default` tenant segment does not appear.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. The verifier fails closed, and what that does to startup (Dilemma D6)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `StartAsync` of the verifier returns a failed start (the host does not start) when the registry is unreachable, a subject is unmapped, or a schema is incompatible** | A contract break or a missing registry never reaches production traffic; matches the acceptance criterion "fails closed when the registry is unreachable" | A registry outage blocks a deployment |
| **B) Log the failure, keep running, and report `Unhealthy` through the health check** | The service starts without the registry | A service with a broken contract runs |

### Chosen Option: **A — fail the start** (recommended, pending the maintainer)

### Rationale

A wins because the verifier is opt-in (`VerifyOnStartup`, default `false`) and whoever turns it on asked for the guarantee; B wins in development where the registry container may not be up yet, which the `VerifyOnStartup = false` default and an environment condition in the application already cover. `CheckCompatibilityAsync` itself never answers "compatible" when it could not ask: it returns `Left` (`unavailable`, `timeout` or `upstream_failed`), never `Right(true)`. An unreachable registry during the startup check is the `Left` of that call, reported as the host start failure with the error code only (never the message).

**Class:** Dilemma

</details>

<details>
<summary><strong>7. Caching lookups that cannot change</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Cache only lookups by global id and by subject plus an explicit version in an in-process dictionary with no expiry; "latest" lookups and compatibility checks are never cached; each dictionary is capped at `SchemaRegistryOptions.MaxCachedSchemas` (default 1,000) and stops adding when full** | A registry assigns ids and versions once and does not change their content while the registry is running, so the entry does not go stale in normal operation; no `TimeProvider` is needed; bounded by the cap, not by the mapped subjects | The first lookup of each pair pays one call; after a hard delete and re-register of a subject in the registry the process must restart (documented) |
| **B) Cache everything with a TTL** | Fewer calls | "Latest" and compatibility answers can be stale, and a cached "compatible" would be a fail-open answer |

### Chosen Option: **A — immutable lookups only**

### Rationale

Only A is safe for every backend: caching a compatibility answer or "latest" would hide an outage or a new version (fail open), and caching by id and explicit version is what the Confluent clients do because ids and versions are not reassigned in normal operation. A hard delete in the registry is an operator action outside this plan's guarantee, documented. The statement holds under every option of Design Choices 1 to 6, which change names, format, binding and backend, not the immutability of an id.

**Class:** Settled
**Settled by:** AGENTS.md section 3 (security and compliance gates fail closed: a cached "compatible" answer or a cached "latest" would fail open); named comparable product: `CachedSchemaRegistryClient` of the Confluent .NET client, which caches by id and by subject plus version only

</details>

<details>
<summary><strong>8. Defaults and mechanisms (Dilemma D7)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `RequestTimeout` 10 seconds; `SchemaRegistryOptions.JsonSerializerOptions` (nullable, default the web defaults of `JsonSerializerDefaults.Web`), which the application sets to the options it gives `JsonMessageSerializer` (a parity test compares the generated property names with the serializer output for a sample type); the health check registered through `AddSingleton<IEncinaHealthCheck, ...>` when `HealthCheck` is true (default); an existing, compatible subject is never re-registered** | Explicit, testable, no hidden reach into the serializer (its options are private, `JsonMessageSerializer.cs:25`) | The application passes the same options twice |
| **B) 100 seconds (the `HttpClient` default), options read from a new public accessor of `JsonMessageSerializer`** | No second setting | A 100-second hang blocks a start; a public accessor added to the serializer for one consumer |

### Chosen Option: **A — the explicit settings** (recommended, pending the maintainer)

### Rationale

A wins because a startup verifier should fail fast and the serializer contract stays untouched; B wins if one shared options source matters more than the second setting. A drifting `JsonSerializerOptions` is caught by the parity test, not by production.

**Class:** Dilemma

</details>

<details>
<summary><strong>9. Result type of the provider operations</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `ValueTask<Either<EncinaError, T>>` for every operation, a missing subject or schema is a `Left` with a not-found code** | Follows the Railway Oriented Programming rule; the error code and `ErrorCategory` travel with the result; no exception for a business outcome | The sketches of #602 (`Task<T?>`) are rewritten |
| **B) `Task<T?>` with null for "not found" and exceptions for failures** | Matches the first draft of #602 | Breaks the rule below: business outcomes by null and exceptions, no error code, and a failure to ask could be mistaken for "not found" |

### Chosen Option: **A — `Either<EncinaError, T>`**

### Rationale

`AGENTS.md` section 3 requires operations to return `Either<EncinaError, T>` and forbids exceptions for business logic, so B does not comply and only A is a valid option. The names of Design Choice 1 are unaffected: option A and option B of that choice both return `Either`.

**Class:** Settled
**Settled by:** AGENTS.md section 3 (Railway Oriented Programming: operations return `Either<EncinaError, T>`, never exceptions for business logic; ADR-001, ADR-006)

</details>

---

## Implementation Phases

### Phase 1: Package, abstraction, models and errors (pull request 1)

> **Goal**: The contract exists.

<details>
<summary>Tasks</summary>

1. `src/Encina.SchemaRegistry/Encina.SchemaRegistry.csproj` (net10.0; references `Encina`), `PublicAPI.Shipped.txt`, `PublicAPI.Unshipped.txt`, the project in `Encina.slnx`.
2. `ISchemaRegistryProvider.cs`: `RegisterSchemaAsync(string subject, SchemaDefinition schema, CancellationToken)` returning `ValueTask<Either<EncinaError, RegisteredSchema>>`, `GetSchemaAsync(string subject, SchemaVersion version, CancellationToken)` (a version number or "latest"), `GetSchemaByIdAsync(int id, CancellationToken)`, `CheckCompatibilityAsync(string subject, SchemaDefinition schema, CancellationToken)` returning `Either<EncinaError, CompatibilityResult>`, `GetSubjectsAsync` and `GetVersionsAsync` returning `Either<EncinaError, IReadOnlyList<...>>`.
3. `SchemaDefinition.cs` (a record: `Content`, `Format`; content validated non-empty), `SchemaVersion.cs` (a version number or `Latest`; a number below 1 is refused), `RegisteredSchema.cs` (`Id`, `Subject`, `Version`, `Definition`), `SchemaFormat.cs` (`Json`), `CompatibilityResult.cs` (`IsCompatible`, `Reasons` read-only list of codes, never of schema text).
4. `.github/coverage-manifest/Encina.SchemaRegistry.json`; project references in `tests/Encina.UnitTests/Encina.UnitTests.csproj` and `tests/Encina.GuardTests/Encina.GuardTests.csproj`; unit tests (`SchemaDefinition` and `SchemaVersion` validation, models) and `SchemaDefinition` guard tests (the guard target of its row is reached here). The error codes arrive with their first user in pull request 2.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT:
- Issue #4594, plan docs/plans/schema-registry-implementation-plan-4594.md. The Dilemmas D1 to D7 are recommended, pending the maintainer: follow the Maintainer Decisions section if it exists.

TASK:
Create the package with the provider interface, the models and the error codes, with unit tests.

KEY RULES:
- Every operation returns ValueTask<Either<EncinaError, T>> with a CancellationToken; cancellation is never a Left.
- Create every error with EncinaErrors.Create(code, category: ErrorCategory.<X>, message: <constant text>); categories as in the plan's table; no schema text, URL or credential in a message.
- No Avro or Protobuf members: SchemaFormat has Json only.

REFERENCE FILES:
- src/Encina.Messaging/Health/IEncinaHealthCheck.cs
- src/Encina/Results/EncinaErrors.cs
- docs/architecture/adr/062-error-category-contract.md
```

</details>

---

### Phase 2: In-memory implementation, options and DI (pull request 2)

> **Goal**: The error codes, an explicit in-memory registry for tests and `AddEncinaSchemaRegistry` exist.

<details>
<summary>Tasks</summary>

1. `SchemaRegistryErrors.cs`: the nine codes of the Summary, each created with `EncinaErrors.Create(code, category, message)`.
2. `InMemory/InMemorySchemaRegistryProvider.cs` (public sealed): subjects, versions and ids in dictionaries guarded by a lock; registering identical content returns the existing version; its compatibility check is **exact**: a schema is compatible only when its content equals the latest version of the subject, an unknown subject is `subject_not_found`, so it never answers "compatible" for everything (no fail-open verification); thread-safe; no `DateTime.UtcNow`. It is a test double and is registered only by the explicit `AddEncinaSchemaRegistryInMemory()`.
3. `SchemaRegistryOptions.cs` (`VerifyOnStartup` default `false`, `AutoRegister` default `false`, `RequestTimeout` default 10 seconds validated positive, `MaxCachedSchemas` default 1,000, `JsonSerializerOptions` (Design Choice 8), the type-to-subject map with `Map<T>(string subject)` and a duplicate or invalid subject throwing `ArgumentException`), `ServiceCollectionExtensions.cs`: `AddEncinaSchemaRegistry(this IServiceCollection, Action<SchemaRegistryOptions>? = null)` registers the options (validated on start) and **no provider**; `AddEncinaSchemaRegistryInMemory()` registers the in-memory provider with `TryAddSingleton`; the REST registration of pull request 3 first removes a descriptor whose implementation type is the in-memory provider and then uses `TryAddSingleton`, so the real backend wins in any registration order and an application's own `ISchemaRegistryProvider` registration is never overridden. A verifier or health check that finds no registered provider fails closed with `encina.schemaregistry.provider_not_registered`.
4. `tests/Encina.ContractTests/SchemaRegistry/SchemaRegistryProviderContractTests.cs` (an abstract suite every provider runs: register then get, get by id, unknown subject is `subject_not_found`, versions increment, registration is idempotent for identical content, an altered schema is not compatible), run for the in-memory provider here; `tests/Encina.ContractTests/Encina.ContractTests.csproj` (edited: the project reference to `Encina.SchemaRegistry`).
5. PublicAPI, manifest, unit tests, guard tests, DI tests (`ValidateOnBuild` and `ValidateScopes`) for the registration orders: in-memory only, none (the provider-less case builds with `ValidateOnBuild` because the verifier and health check resolve the provider lazily), and (from pull request 3) in-memory before and after the REST backend, and the application's own provider registered before and after the REST backend (the earlier own registration is kept by `TryAdd`, a later one wins as the last registration).

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT:
- Issue #4594, Phase 2 (pull request 2). Pull request 1 is merged.

TASK:
Write the in-memory provider, the options, AddEncinaSchemaRegistry, the provider contract suite and their tests.

KEY RULES:
- AddEncinaSchemaRegistry uses TryAdd*, registers every option type it resolves, IOptions<T> not T; a real backend wins in any registration order.
- Options: ValidateOnStart; no secret property here (credentials are the REST backend's options).
- The contract suite is abstract so pull request 3 runs it against the REST provider.

REFERENCE FILES:
- src/Encina.Compliance.Consent/ServiceCollectionExtensions.cs
- tests/Encina.ContractTests (an existing provider contract suite)
```

</details>

---

### Phase 3: The Confluent-compatible REST backend (pull request 3)

> **Goal**: `ISchemaRegistryProvider` over Confluent Schema Registry and Apicurio Registry.

<details>
<summary>Tasks</summary>

1. `Rest/ConfluentCompatibleOptions.cs` (`BaseAddress`, `Username`, `Password` and `BearerToken` marked `[JsonIgnore]` with a `ToString()` override that prints none of them; validated on start), `Rest/ConfluentCompatibleSchemaRegistryProvider.cs` (`POST /subjects/{subject}/versions`, `GET /subjects/{subject}/versions/{version}`, `GET /schemas/ids/{id}`, `POST /compatibility/subjects/{subject}/versions/latest`, `GET /subjects`, `GET /subjects/{subject}/versions`; content type `application/vnd.schemaregistry.v1+json`; the immutable lookups of Design Choice 7 cached), `Rest/RegistryWire.cs` (internal DTOs).
2. Failure mapping, one private method: 404 with the registry's subject-not-found code is `subject_not_found`; 404 for an id is `schema_not_found`; 409 on register or a `false` compatibility answer is `incompatible`; 429 and connection failures are `unavailable`; a call timeout (told apart from the caller's token) is `timeout`; any other non-success status, every 5xx (503 included) and every other 4xx (the registry's 422 included, which for a generated schema is not an input of the caller) is `upstream_failed` (R7 `server_error` and `client_error`); an unreadable body is `serialization_failed`. The registry's own error text is never copied into an error or a log.
3. `AddEncinaSchemaRegistryConfluent(this IServiceCollection, Action<ConfluentCompatibleOptions>)` in the same `ServiceCollectionExtensions.cs` or its own file: a named `HttpClient` with the standard resilience handler (`Microsoft.Extensions.Http.Resilience`, already in `Directory.Packages.props`), the provider registered as `ISchemaRegistryProvider` by the in-memory-aware rule of Phase 2 item 3 (remove the in-memory descriptor, then `TryAddSingleton`).
4. `Encina.SchemaRegistry.csproj` (edited: `Microsoft.Extensions.Http`, `Microsoft.Extensions.Http.Resilience`), PublicAPI, manifest, unit tests with a fake `HttpMessageHandler` for every status row of item 2, the contract suite run against the provider through that handler, guard tests, DI test.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT:
- Issue #4594, Phase 3 (pull request 3). Pull request 2 is merged.

TASK:
Write the Confluent-compatible REST provider, its options, the registration and the tests.

KEY RULES:
- Credentials: [JsonIgnore] and a ToString() override on the options; never in logs, errors or tags.
- Database-style rule applied to a network call: every call is asynchronous with the caller's CancellationToken; cancellation propagates, a timeout is encina.schemaregistry.timeout.
- A failure to ask never becomes "compatible": CheckCompatibilityAsync returns Left.
- Cache only lookups by id and by subject plus explicit version; never "latest" or compatibility.

REFERENCE FILES:
- src/Encina.Refit/RestApiRequestHandler.cs (outbound mapping precedent)
- docs/plans/http-implementation-plan-1233.md (resilience handler)
```

</details>

---

### Phase 4: Message contract binding, verifier and health check (pull request 4)

> **Goal**: An application maps its message types to subjects and can verify them at startup.

<details>
<summary>Tasks</summary>

1. `Contracts/MessageSchemaGenerator.cs` (internal static): `Generate(Type, JsonSerializerOptions)` returning `Either<EncinaError, SchemaDefinition>` over `JsonSchemaExporter.GetJsonSchemaAsNode`; a type the exporter cannot describe is `serialization_failed`.
2. `Contracts/SchemaRegistryContractVerifier.cs` (internal sealed `IHostedService`): on `StartAsync`, when `VerifyOnStartup` is true, for each mapped type: derive the schema, check compatibility, and register only when `AutoRegister` is true and the subject does not exist (a `subject_not_found` with `AutoRegister` off is a failure); any `Left` fails the start with the error code only; it takes `IOptions<SchemaRegistryOptions>` and `IServiceProvider` and resolves the provider with `GetService<ISchemaRegistryProvider>()` **only when `VerifyOnStartup` is true**: a missing provider is then the failed start with `encina.schemaregistry.provider_not_registered` (fail closed), and with `VerifyOnStartup` false the verifier never touches the provider, so a host that calls `AddEncinaSchemaRegistry` without a backend starts normally; it takes no scoped service and no logger (the logger arrives with the log class in pull request 5; until then the failure is the start exception carrying the error code). A subject that exists and is compatible is never re-registered, even with `AutoRegister` on.
3. `Health/SchemaRegistryHealthCheck.cs` (`IEncinaHealthCheck`, `DefaultName` const, `Tags` static array): it takes `IServiceProvider` and resolves the provider with `GetService` on each check (a missing provider is `Unhealthy` with `provider_not_registered`, never a DI failure); a `GetSubjectsAsync` call; `Unhealthy` carries the error code only; registered with `services.AddSingleton<IEncinaHealthCheck, SchemaRegistryHealthCheck>()` (the pattern of `src/Encina.ADO.MySQL/ServiceCollectionExtensions.cs:118`) by `AddEncinaSchemaRegistry` when `SchemaRegistryOptions.HealthCheck` is true (default `true`).
4. `SchemaRegistryOptions.cs` and `ServiceCollectionExtensions.cs` (edited): the verifier registered with `TryAddEnumerable` and a distinct service type, the health check registration, `SchemaRegistryOptions.JsonSerializerOptions` (Design Choice 8).
5. PublicAPI, manifest, unit tests (derivation, every verifier branch with the in-memory provider and a failing fake, the health check), guard tests, DI test.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT:
- Issue #4594, Phase 4 (pull request 4). Pull requests 1 to 3 are merged.

TASK:
Write the schema generator, the startup verifier, the health check and their tests.

KEY RULES:
- The verifier is opt-in (VerifyOnStartup false by default) and fails closed: any Left stops the start; log and expose error codes only, never EncinaError.Message or schema text.
- The hosted service is a singleton: it injects no scoped service.
- The subject map is the allow-list: an unmapped type is subject_not_mapped, never guessed.

REFERENCE FILES:
- src/Encina.Messaging/Serialization/JsonMessageSerializer.cs
- src/Encina.Messaging/Health/EncinaHealthCheck.cs
```

</details>

---

### Phase 5: Cross-Cutting Integration

> **Goal**: Every function of the matrix is evaluated and the integrated ones are done.

<details>
<summary>Tasks</summary>

1. Caching (Design Choice 7), health check, validation, resilience and fail-closed behavior are integrated in Phases 3 and 4; telemetry and logging in Phase 6.
2. Multi-tenancy, module isolation, transactions, locks and idempotency are justified in the matrix.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT:
- Issue #4594; the code of Phases 1-4 exists.

TASK:
Verify the matrix against the code and fix any gap; add no feature.

KEY RULES:
- A gap in a gate fails closed; no new public API in this phase.

REFERENCE FILES:
- AGENTS.md section 6
```

</details>

---

### Phase 6: Observability (pull request 5)

> **Goal**: Registry calls are traced, counted and logged.

<details>
<summary>Tasks</summary>

1. `Diagnostics/SchemaRegistryDiagnostics.cs`: `ActivitySource` and `Meter` `Encina.SchemaRegistry` (ADR-054 D3); counter `encina.schemaregistry.requests` (tags `operation`, `outcome`) and span `encina.schemaregistry.request` (tags `operation`, `outcome`); no schema text, no URL, no credential; no tenant tag, because schemas are not tenant data (ADR-054 D4).
2. `Diagnostics/SchemaRegistryLog.cs` (`[LoggerMessage]`): EventIds from a range **to be assigned by the orchestrator** (a new range in `EventIdRanges.cs`, the registry tables and the `AssemblyRanges` map of `EncinaEventIdAllocationTests`, registered in this pull request, ids packed from the first one): request failed (error code), verifier started, subject verified, verification failed (error code), health check failed (error code). Exceptions go through `ForLogging()`.
3. The call sites in the REST provider and the verifier; PublicAPI lines for the new field of `EventIdRanges` in `Encina`; manifests of `Encina` and `Encina.SchemaRegistry`; unit tests with a listener and a fake logger.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT:
- Issue #4594, Phase 6 (pull request 5). The range is assigned by the orchestrator before this pull request.

TASK:
Add diagnostics and log messages with the assigned EventId range and their tests.

KEY RULES:
- Register the range first in src/Encina/Diagnostics/EventIdRanges.cs, the registry tables and EncinaEventIdAllocationTests; ids packed, none outside the range; never invent a range.
- Log error codes and operation names only; never EncinaError.Message, schema text, URLs or credentials.

REFERENCE FILES:
- src/Encina/Diagnostics/EventIdRanges.cs
- tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs
```

</details>

---

### Phase 7: Testing (pull request 6 and the targets of every pull request)

> **Goal**: Every flag reaches its target in the pull request that sets it; the REST backend runs against a real registry.

<details>
<summary>Tasks</summary>

1. **Unit, Guard, DI** in pull requests 1 to 5; **Contract**: the provider suite of Phase 2 against both providers; **Property**: not applicable (no complex domain logic; justified in the pull request); **Integration** (pull request 6): `tests/Encina.IntegrationTests/SchemaRegistry/ConfluentCompatibleProviderIntegrationTests.cs` with a `[Collection("SchemaRegistry-Apicurio")]` fixture that starts an Apicurio Registry container through `Encina.Testing.Testcontainers`, `[Trait("Category", "Integration")]`, the provider contract suite, the startup verifier against a type with an incompatible change, and the unreachable-registry case (the container stopped): no hard-coded ports or versions in the tests. **Load, Benchmark**: not applicable (a startup and tooling path; justified in the pull request).
2. Per-file targets (each reached by the tests of the pull request named; new files have no baseline):

   | File (pull request) | Unit | Guard | Contract | Integration | Justification |
   |------|-----:|------:|---------:|------------:|---------------|
   | `SchemaRegistryErrors.cs` (2) | 90 | 0 | 0 | 0 | Constants and factories read by every error test; no parameters to guard |
   | `SchemaDefinition.cs`, `SchemaVersion.cs` (1) | 95 | 30 | 0 | 0 | Content and version validation; the guard tests of pull request 1 reach the constructor checks |
   | `RegisteredSchema.cs`, `CompatibilityResult.cs`, `SchemaFormat.cs` (1) | 0 | 0 | 0 | 0 | Data holders and an enum with no executable logic; read by the provider tests |
   | `ISchemaRegistryProvider.cs` (1) | 0 | 0 | 0 | 0 | An interface with no executable code |
   | `InMemorySchemaRegistryProvider.cs` (2) | 95 | 30 | 90 | 0 | Every branch tested; the contract suite runs here; guard reaches the argument checks |
   | `SchemaRegistryOptions.cs` (2, 4) | 95 | 30 | 0 | 0 | Defaults, the subject map and validation |
   | `ServiceCollectionExtensions.cs` (2, 3, 4) | 90 | 30 | 0 | 0 | Registration order cases and the DI tests; guard reaches the null arguments |
   | `ConfluentCompatibleSchemaRegistryProvider.cs` (3; integration in 6) | 92 | 25 | 90 | 75 (written in the manifest edit of pull request 6, which carries the container test) | Every status row with a fake handler; the contract suite runs here; the container run is the integration flag |
   | `ConfluentCompatibleOptions.cs` (3) | 95 | 0 | 0 | 0 | Defaults, validation and `ToString()` redaction; no checked method parameter |
   | `RegistryWire.cs` (3) | 0 | 0 | 0 | 0 | Internal DTOs with no executable logic, read through the provider tests |
   | `MessageSchemaGenerator.cs` (4) | 95 | 0 | 0 | 0 | One method with a few branches; internal, no guard-reachable parameter |
   | `SchemaRegistryContractVerifier.cs` (4; integration in 6) | 92 | 0 | 0 | 70 (written in pull request 6) | Every branch with fakes; internal constructor, no guard flag; the container run adds the integration flag |
   | `SchemaRegistryHealthCheck.cs` (4) | 90 | 20 | 0 | 0 | Healthy and unhealthy paths; guard reaches the constructor checks |
   | `SchemaRegistryDiagnostics.cs`, `SchemaRegistryLog.cs` (5) | 85 | 0 | 0 | 0 | Counters and spans asserted with a listener; generated log methods |
   | `EventIdRanges.cs` (5, edit) | 95 (current, unchanged) | 0 | 0 | 0 | One new field read by the allocation test; the existing target is not lowered |

3. Run `crap-gate` for every touched method (the status mapping of the REST provider is one `switch` expression marked `// crap-exempt: single-question switch — maps one registry answer to one error`; the rest stays under CRAP 10) and `coverage-report.cs --check-justifications`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT:
- Issue #4594, Phase 7. Each pull request carries the tests that reach its own targets.

TASK:
Measure per-flag coverage from the repository root, close the gaps, add the container integration test and run crap-gate and the justification check.

KEY RULES:
- Tests execute real code; guard tests live in tests/Encina.GuardTests; never lower a manifest target.
- Integration tests use a shared [Collection] fixture, never a per-class container; no Thread.Sleep.

REFERENCE FILES:
- .github/coverage-manifest/Encina.Messaging.json
- docs/testing/integration-tests.md
- src/Encina.Testing.Testcontainers
```

</details>

---

### Phase 8: Documentation & Finalization (pull request 7)

> **Goal**: A developer can map message types to subjects and verify contracts.

<details>
<summary>Tasks</summary>

1. XML docs with `<example>` on `AddEncinaSchemaRegistry`, `AddEncinaSchemaRegistryConfluent`, the options and the provider interface.
2. A guide page and the package README (through `docs-writer`): the subject map, the startup verifier and its fail-closed behavior, Apicurio and Confluent setup, what is not covered (per-message schema ids, Avro, Protobuf).
3. An ADR for the choices the maintainer answers (ADR number assigned when the ADR pull request opens), `changelog.d/4594-schema-registry.added.md` (through `mechanical-fixer`), `docs/INVENTORY.md`, `ROADMAP.md` only if a milestone line changes.

</details>

<details>
<summary>Prompt for AI Agents — Phase 8</summary>

```text
CONTEXT:
- Issue #4594, Phase 8 (pull request 7). Code merged.

TASK:
Write the guide, the README, the ADR, the changelog fragment and the inventory line.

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
| 1 | Project, 2 PublicAPI files, `Encina.slnx`, interface, `SchemaFormat`, `SchemaDefinition`, `SchemaVersion`, `RegisteredSchema`, `CompatibilityResult`, manifest, 2 test project references, unit test file, guard test file | 15 | 650 |
| 2 | `SchemaRegistryErrors`, in-memory provider, options, `ServiceCollectionExtensions`, PublicAPI, manifest, unit (2), guard and DI tests, provider contract suite, `Encina.ContractTests.csproj` reference | 12 | 1,000 |
| 3 | REST options, provider, wire DTOs, `ServiceCollectionExtensions` edit, `Encina.SchemaRegistry.csproj` edit, PublicAPI, manifest, unit (2), guard, DI and contract-run tests | 12 | 1,200 |
| 4 | Schema generator, verifier, health check, options and registration edits, PublicAPI, manifest, unit (3), guard and DI tests | 12 | 1,100 |
| 5 | Diagnostics, log, REST provider and verifier edits (logger added), `EventIdRanges.cs`, allocation test map, registry doc, `Encina` and `Encina.SchemaRegistry` PublicAPI, 2 manifests, unit test, guard test edit | 13 | 700 |
| 6 | Integration fixture, collection definition, integration test, `Encina.SchemaRegistry.json` manifest (integration targets), integration project reference | 5 | 450 |
| 7 | Guide page, package README, ADR, changelog fragment, `docs/INVENTORY.md` | 5 | 420 |

PR 1 needs nothing; PR 2 needs PR 1; PR 3 needs PR 2; PR 4 needs PR 3; PR 5 needs PR 4 and the EventId range assigned by the orchestrator; PR 6 needs PR 3 and PR 4; PR 7 is last. No existing interface changes, so no implementer or test double is touched. A pull request that measures over 15 files or 1,500 lines when briefed is split again.

---

## Research

### Relevant Standards & Specifications

| Reference | What it defines | Use in this feature |
|-----------|-----------------|---------------------|
| Confluent Schema Registry API | Subjects, versions, ids, compatibility endpoint and error codes | Phase 3 |
| Apicurio Registry, Confluent-compatible endpoint | A second registry behind the same API | Design Choice 4, integration test |
| JSON Schema (via `JsonSchemaExporter`) | The schema derived from message types | Design Choice 2 |
| ADR-062 | Error category contract (R1, R2, R3, R4, R7) | The code table of the Summary |
| ADR-054 (D3, D4) | Telemetry names; tenant tags only where multi-tenancy is on | Phase 6 |
| ADR-052 | Cancellation propagates, is not an error | Summary |
| AGENTS.md sections 1, 3 and 6; SPEC-000 section 6 and DEC-009 | Opt-in, fail closed, secrets in options, 12 functions; 1.0 scope | Design Choices 4 to 7 |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `IMessageSerializer`, `JsonMessageSerializer` | `src/Encina.Messaging/Serialization/` | The JSON shape the schema describes |
| `EncryptingMessageSerializer` | `src/Encina.Messaging.Encryption/Serialization/EncryptingMessageSerializer.cs:51` | Decorator precedent for the not-chosen option B |
| `IEncinaHealthCheck`, `EncinaHealthCheck` | `src/Encina.Messaging/Health/` | The health check |
| `EncinaErrors.Create` | `src/Encina/Results/EncinaErrors.cs` | Every error |
| `Microsoft.Extensions.Http.Resilience` | `Directory.Packages.props` | The registry `HttpClient` |
| `Encina.Testing.Testcontainers` | `src/Encina.Testing.Testcontainers` | The Apicurio container fixture |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.SchemaRegistry` (new) | to be assigned by the orchestrator | Claimed in `EventIdRanges.cs`, the registry tables and the allocation test map in pull request 5, packed from its first id |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Production code (new) | 21 | Interface, models (4), errors, in-memory, options (2), registration, REST (3), generator, verifier, health check, diagnostics, log |
| Public API and manifests | 10 | PublicAPI and manifests of two packages, `Encina.slnx`, csproj edits |
| Tests | 14 | Unit, guard, DI, contract suite, integration fixture and tests |
| Documentation | 5 | Guide, README, ADR, changelog fragment, inventory line |
| **Total** | **by the split table: 15 + 12 + 12 + 12 + 13 + 5 + 5 = 74 file touches over 7 pull requests** | The split table is the authority |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT:
- Encina is a pre-1.0 .NET 10 / C# 14 library; Either<EncinaError, T>; no [Obsolete], no compatibility layers.
- Issue #4594: message schema registry integration. Plan: docs/plans/schema-registry-implementation-plan-4594.md; the Dilemmas D1 to D7 are recommended, pending the maintainer. Related open issues: #602, #259, #2696.

IMPLEMENTATION OVERVIEW (7 pull requests, each builds alone):
1. Package, interface, models, errors. 2. In-memory provider, options, DI, contract suite. 3. Confluent-compatible REST backend.
4. Schema generator, startup verifier, health check. 5. Diagnostics and EventIds. 6. Container integration test. 7. Documentation.

KEY PATTERNS:
- One abstraction with Either results; the REST backend covers Confluent and Apicurio.
- The serializer is not touched: the contract is verified at startup, opt-in and fail closed; a failure to ask is Left, never "compatible".
- The subject map is an allow-list; credentials are [JsonIgnore] with a ToString() override.
- Cache only immutable lookups (id, subject plus explicit version).
- Never log or tag EncinaError.Message, schema text, URLs or credentials; EventIds only from the range the orchestrator assigns.

REFERENCE FILES:
- src/Encina.Messaging/Serialization/IMessageSerializer.cs
- src/Encina.Messaging.Encryption/Serialization/EncryptingMessageSerializer.cs
- src/Encina.Messaging/Health/IEncinaHealthCheck.cs
- docs/plans/http-implementation-plan-1233.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ✅ | Phase 3: only immutable lookups are cached (Design Choice 7) |
| 2 | OpenTelemetry | ✅ | Phase 6: `Encina.SchemaRegistry` `ActivitySource` and `Meter`; no tenant tag (schemas are not tenant data) |
| 3 | Structured Logging | ✅ | Phase 6: range to be assigned by the orchestrator |
| 4 | Health Checks | ✅ | Phase 4: `SchemaRegistryHealthCheck` over `GetSubjectsAsync` |
| 5 | Validation | ✅ | Options validated on start; the subject map rejects invalid names; a registry 4xx is `upstream_failed` |
| 6 | Resilience | ✅ | Phase 3: the standard resilience handler on the registry `HttpClient` |
| 7 | Distributed Locks | ❌ | Not applicable: the registry owns concurrency; the in-memory provider uses a process lock |
| 8 | Transactions | ❌ | Not applicable: schema operations are independent of any unit of work |
| 9 | Idempotency | ✅ | Registration of identical content returns the existing version (in memory and, by the registry, over REST) |
| 10 | Multi-Tenancy | ❌ | Not applicable: schemas describe types, not tenant data; no tenant-qualified key or tag is created (the reserved `default` segment does not appear) |
| 11 | Module Isolation | ❌ | Not applicable: subjects are application-wide configuration, not module data |
| 12 | Audit Trail | ⏭️ | Schema registration is a change of the contract store; auditing it belongs to the registry itself (both backends keep their own history); an Encina audit event is not created here |

---

## Prerequisites & Dependencies

- #602, #259 and #2696 describe overlapping or dependent scope (Design Choice 1); the maintainer reconciles them when work on #4594 starts. None of them has code or a plan on `main`.
- #1233 (the resilience handler pattern) is a model, not a dependency: this package adds `Microsoft.Extensions.Http.Resilience` itself.
- An EventId range for `Encina.SchemaRegistry` assigned by the orchestrator before pull request 5.
- Docker for the integration test only; the Apicurio Registry image is pinned in one place by the repository's LTS-or-stable rule.

---

## Next Steps

1. The maintainer answers D1 to D7 when work on #4594 starts; the answers go into `## Maintainer Decisions` and the markers are removed.
2. Pull requests 1 to 4 in order, 5 after the range is assigned, 6 after 4, 7 last.

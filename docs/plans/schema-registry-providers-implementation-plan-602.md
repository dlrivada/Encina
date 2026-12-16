# Implementation Plan: ISchemaRegistryProvider - formats, schema references and the native Apicurio backend

> **Amended 2026-12-07**: Design Choice 8 added (who derives the references of Protobuf imports, a gap found while planning #259), with its row in the ownership table.

> **Issue**: [#602](https://github.com/dlrivada/Encina/issues/602)
> **Type**: Feature
> **Complexity**: Medium (8 phases: 4 base pull requests and a conditional chain of 4, each 2 to 13 files)
> **Estimated Scope**: ~700 lines of production code + ~1,300 lines of tests
> **Family**: schema registry (plan batch #3387): #4594 (merged plan, owns the abstraction), **#602** (this plan), #259 (serializers and Kafka wire format) and #309 (umbrella: event upcasting link and CI check). Related: #2696 (Azure Schema Registry, post-1.0), #4545 (Amazon EventBridge registry, a separate transport feature).

---

## Summary

The merged plan of #4594 (`docs/plans/schema-registry-implementation-plan-4594.md`) already delivers the `Encina.SchemaRegistry` package, `ISchemaRegistryProvider` with `Either` results, the in-memory provider, one Confluent-compatible REST backend (Confluent and Apicurio through its Confluent-compatible endpoint), options, the startup verifier, the health check, telemetry and its error codes. This plan covers only what the maintainer's inventory on #4594 lists as NOT covered for #602 (issue comment 7342185018): **Avro and Protobuf in `SchemaFormat` at the registry level**, and the **native Apicurio REST client**. It restates none of the #4594 decisions; it cites them by the number of their Design Choice.

State of `origin/main` (`c95c29853`), verified by reading and grep: `src/Encina.SchemaRegistry` does not exist yet (the #4594 plan is merged, no code); `Directory.Packages.props` holds `Confluent.Kafka` 2.14.0 and `Google.Protobuf` 3.36.1 and no Avro, Apicurio or schema-client package; no file under `src/` is named `SchemaRegistry` except `IModuleSchemaRegistry` of the database modules, which is unrelated.

**Piece ownership inside the family (one owner each):**

| Piece | Owner plan | Others |
|-------|-----------|--------|
| `Encina.SchemaRegistry` package, `ISchemaRegistryProvider`, in-memory and REST backends, verifier, health check, `Json` format | #4594 | all cite it |
| `SchemaFormat.Avro` and `SchemaFormat.Protobuf` members, the REST `schemaType` mapping, `SchemaReference`, `SchemaDefinition.References`, the code `encina.schemaregistry.invalid_schema` | **this plan (#602)** | #259 builds serializers on them; #309 Dilemma D2 (references) is answered here |
| Deriving the references of a Protobuf schema from its `import` lines | **this plan (#602)** poses it (Design Choice 8); under the recommended option the code lands in #259 pull request 9 | #259 states the limit that holds until then |
| Native Apicurio package `Encina.SchemaRegistry.Apicurio` | **this plan (#602)**, only if Design Choices 2 and 4 pick it | none |
| `ISchemaSerializer<T>`, wire framing, Avro, Protobuf and JSON serializers, Kafka publisher integration, compatibility-level options | #259 | #309 and #602 do not touch them |
| Event upcasting link, CI compatibility step | #309 | none |

**Delivered under the recommended answers**: Avro and Protobuf as registry formats (text only: the registry validates the schema, this package adds no parser and no new package reference), typed schema references, one new error code, contract-suite cases per format. The native Apicurio package is delivered only when the maintainer answers Design Choice 2 with option C and Design Choice 4 with option B.

**Not in scope**: the serializers and anything that parses an Avro or Protobuf file (#259); Azure Schema Registry (#2696); a decorator or per-message schema id (#259, Design Choice 3 of #4594).

**Affected packages**: `Encina.SchemaRegistry` (edited, owned by #4594), `Encina.SchemaRegistry.Apicurio` (new, conditional), `Encina` (one EventId range, conditional).

**Provider category**: none of the section 5 categories of AGENTS.md; the backends are this feature's own set and the contract suite of #4594 runs against each.

**Scope check (SPEC-000 section 6, DEC-009)**: the Apicurio container is a free local emulator, so both registries are in 1.0; Azure is not (#2696).

**Error contract (ADR-062)**: one new code, `encina.schemaregistry.invalid_schema`, category `Validation` (R3, field rules are `Validation`), created with `EncinaErrors.Create(code, category, message)` and a constant message that never carries schema text, a URL or a credential. No code here uses `FailedPrecondition` (ADR-062 R2 bars it until #3420). The existing codes of #4594 keep their categories (`NotFound` by R1, `Conflict` by R2, `Internal` by R4, `Unavailable`, `Timeout` and `UpstreamFailure` by R7). A caller-supplied Avro or Protobuf text that the registry rejects (HTTP 422) is `invalid_schema` when Design Choice 5 picks option A.

---

## Design Choices

<details>
<summary><strong>1. Names and owner of the abstraction (Dilemma D1 of #602)</strong></summary>

### Options Considered

This is Dilemma D1 of #4594 (its Design Choice 1). The options, their trade-offs and the recommendation live there and are not posed again here.

| Option (as in #4594 D1) | Pros | Cons |
|--------|------|------|
| **A) #4594 D1 option A** | See #4594 D1 | See #4594 D1 |
| **B) #4594 D1 option B** | See #4594 D1 | See #4594 D1 |

### Chosen Option: **the answer to #4594 D1** (its option A is recommended there, pending the maintainer)

### Rationale

One answer serves the family. This plan's own delta: if the answer is option B, only names and namespaces change, no phase.

**Class:** Dilemma (the same one as #4594 D1)

</details>

<details>
<summary><strong>2. How the registries are called (Dilemma D2 of #602)</strong></summary>

### Options Considered

How the registry is called is Dilemma D4 of #4594 (its Design Choice 4); its options are cited, not posed again. The delta of this plan is option C: whether a native Apicurio client is added on top of that answer.

| Option | Pros | Cons |
|--------|------|------|
| **A) #4594 D4 option A, nothing added** | See #4594 D4; this plan adds only format and reference mapping to that backend | See #4594 D4 |
| **B) #4594 D4 option B (the vendor SDK)** | See #4594 D4 | See #4594 D4 |
| **C) The REST backend of #4594 plus a native Apicurio client** | Native features (artifact groups, rules, the v3 API) | Two clients to maintain and document |

### Chosen Option: **A - nothing added** (recommended, pending the maintainer)

### Rationale

A wins when size and zero new dependencies matter and the ccompat endpoint covers the formats (the integration test of Phase 3 proves it for Avro and Protobuf against a real Apicurio container); C wins when artifact groups or rules are required; B follows the answer to #4594 D4. Only C adds Phases 6 to 8 (a conditional chain); the other options leave this plan at Phases 1 to 5.

**Class:** Dilemma (A and B are the answer to #4594 D4)

</details>

<details>
<summary><strong>3. Which formats the registry layer carries (Dilemma D3 of #602)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Json` only here; #259 adds Avro and Protobuf together with its serializers** | Smallest; nothing changes in this plan beyond the references | The registry layer cannot store or check Avro or Protobuf until #259 merges; #259 gains the enum members, the REST `schemaType` mapping and the format contract cases (the format parts of pull requests 1 and 2 here) before its Avro codec, and its plan, which has no phase for them today, is amended |
| **B) Avro, Json and Protobuf with serializer integration in this issue, as its acceptance list reads** | One issue delivers the whole feature | Needs an Avro library and an asynchronous serializer contract; far over one pull request; duplicates #259 |
| **C) The registry layer carries the three formats as text (members, REST `schemaType`, references, contract-suite cases) here; serializers stay with #259** | #259 starts on a complete registry layer; no new dependency here because the registry validates the text; each pull request stays small | Two issues to coordinate |

### Chosen Option: **C - formats as text here, serializers in #259** (recommended, pending the maintainer)

### Rationale

C wins when non-.NET consumers read the topics (they need Avro or Protobuf stored in the registry) and the maintainer wants slices of one worker-sized pull request each; A wins for .NET-only systems that keep `Json` and want the smallest change; B wins only when one issue must own everything and the size limit is waived. The members are appended to the `SchemaFormat` enum of #4594 (after `Json`), so no value of #4594 changes.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Package layout (Dilemma D4 of #602)</strong></summary>

### Options Considered

The #4594 plan puts the REST backend in `Encina.SchemaRegistry` (its Design Choice 4 and Phase 3). The delta of this plan is the package layout the issue states for a native client.

| Option | Pros | Cons |
|--------|------|------|
| **A) The layout of the #4594 plan: one package** | Fewer packages, one backend serves both registries | Every user carries the HTTP backend |
| **B) Satellites for vendor clients, as the issue states (`Encina.SchemaRegistry.Apicurio` for the native client)** | Pay-for-what-you-use at package level, vendor code isolated | More packages to version |

### Chosen Option: **A - one package** (recommended, pending the maintainer)

### Rationale

A wins when the REST backend is the only backend; B wins when Design Choice 2 picks the native client, which is a second client and then lives in its own package. The conditional chain needs Design Choice 2 option C and this choice's option B.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Which category a registry rejection of a supplied schema gets (Dilemma D5)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A new code `encina.schemaregistry.invalid_schema`, category `Validation`, for HTTP 422 when the schema text was supplied by the caller (Avro, Protobuf, references)** | The caller learns that its own schema is wrong (ADR-062 R3, field rules are `Validation`); no retry is attempted | One more code than #4594; a mapping branch that depends on who supplied the text |
| **B) Keep `upstream_failed` (`UpstreamFailure`) for every non-success status, as the status mapping of #4594** | One rule, no new code | A wrong Avro file reads as a registry fault; a caller cannot tell its own error from an outage |

### Chosen Option: **A - `invalid_schema`** (recommended, pending the maintainer)

### Rationale

A wins when schema text comes from the caller (Avro and Protobuf files, references), which is what this plan adds; B wins when the application only registers schemas derived from types (the `Json` path of #4594, where a 422 is not the caller's input). The mapping stays one `switch` expression, so the CRAP exemption of #4594 applies unchanged.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Typed schema references (Dilemma D2 of #309, answered here)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `References` as `IReadOnlyDictionary<string, string>` (name to subject), as #309 drafted** | Simple | Confluent and Apicurio references carry name, subject and version; a dictionary cannot pin a version |
| **B) `IReadOnlyList<SchemaReference>` where `SchemaReference(string Name, string Subject, int Version)` validates a non-empty name and subject and a version of at least 1** | Maps exactly to both registries; Avro and Protobuf imports keep their pinned version | Larger model, one more public type |

### Chosen Option: **B - the typed list** (recommended, pending the maintainer)

### Rationale

B wins when Avro or Protobuf schemas import one another (a Protobuf file with an `import` cannot be registered without its pinned references); A wins for flat schemas. Whichever the maintainer picks, this plan is the single owner: #309 and #259 consume `SchemaDefinition.References` and add nothing to that model (how #259 fills it for Protobuf imports is Design Choice 8). The parameter is appended to `SchemaDefinition` as an optional last argument, so the type #4594 creates keeps its shape for every caller that passes none.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. A schema reference never resolves outside the subject map</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A reference names a subject and version the registry must already hold; the provider sends it as is and the registry answers; an unknown reference is the registry's answer (`subject_not_found` or `invalid_schema`)** | The provider holds no state about references; no write the caller did not ask for; the in-memory provider answers the same way | The caller registers dependencies first |
| **B) An opt-in option makes the provider register the referenced subjects from the subject map** | One call registers a graph | The provider needs the referenced schema content and writes subjects the call did not name |

### Chosen Option: **A - the registry answers** (recommended, pending the maintainer)

### Rationale

A wins when registry writes are owned by review and CI; B wins when an application owns a throwaway or development registry and registers many interdependent files. Under A the in-memory provider returns `subject_not_found` for a reference to a missing subject or version, which keeps the contract suite identical for every provider. Under B pull requests 1 and 2 gain the option and its registration branch.

**Class:** Dilemma

</details>

<details>
<summary><strong>8. Who derives the references of a Protobuf schema from its imports</strong></summary>

### Options Considered

Design Choices 6 and 7 say how a reference is modelled and who registers the referenced subject. Neither says who builds the `References` list of a generated Protobuf message. The plan of #259 (Phase 5) therefore states a limit: a message whose `.proto` file imports other `.proto` files, apart from `google/protobuf/*`, fails with `serialization_failed`. The registry layer of this plan treats schemas as text and references no Protobuf library, so any derivation lives in `Encina.SchemaRegistry.Protobuf` (#259), which holds the descriptor. Options B and C, and the file list below, assume Design Choice 6 option B (the typed list). Under its option A no version can be pinned: option B would declare only a subject per import path, and its signature and its pinned-version advantage would change.

| Option | Pros | Cons |
|--------|------|------|
| **A) Nobody for now: the limit of #259 stays and is documented** | No code, no new public parameter | A message with its own imports cannot be published through the serializer, although the registry layer accepts its references |
| **B) The Protobuf codec reads the direct imports from the message's file descriptor; the caller declares one `SchemaReference(Name = import path, Subject, Version)` per import at registration** | No registry write the caller did not ask for (Design Choice 7 option A); the version is pinned and reviewed; no new type or package | One declaration per import, updated when the imported subject gets a new version |
| **C) The codec derives the whole list and registers each imported file under a subject named after its import path, taking the version the registry returns** | No declaration | Departs from both options of Design Choice 7: a new write path in the codec, outside the subject map, for subjects the call did not name; the content of every imported file must be rebuilt from its descriptor; its naming rule becomes public behavior |

### Chosen Option: **B - imports from the descriptor, subject and version declared** (recommended, pending the maintainer)

### Rationale

B wins when registry writes are owned by review and CI, as in Design Choice 7 option A; A wins when messages are self-contained; C wins for a development registry that the application owns and that changes often. Under B and C an import with no reference never publishes: it stays `serialization_failed`, with `AutoRegister` on or off (AGENTS.md section 3, gates fail closed).

**Files, phase and tests under B** (no pull request of this plan changes). The code goes into Phase 5 of #259, pull request 9, in files its split already lists:

- `ProtobufPayloadCodec.cs`: `GetWriterSchema` matches every direct import, except `google/protobuf/*`, to a declared reference and returns them in `SchemaDefinition.References` in import order.
- `ServiceCollectionExtensions.cs` of the Protobuf package: `AddEncinaProtobufSchemaSerializer<T>()` takes an optional `IReadOnlyList<SchemaReference>? references = null`; a null entry, a duplicate name or a name that matches no import throws `ArgumentException`.
- `PublicAPI.Unshipped.txt` and the coverage manifest of the package; the per-file targets of #259 for both files stay as they are, none is lowered.
- Unit tests: all imports declared (references in import order), one import undeclared (`serialization_failed`, replacing the limit test of #259 with the same intent), only well-known imports (no reference needed).
- Guard tests in the guard file of pull request 9: a null entry, a duplicate name and an unknown name are refused; a null list is accepted and gives a codec with no references.
- Integration: one case with an imported file in the Kafka test of #259 pull request 11.

**Size, not proven.** The tests need sample message types: at least an imported message and one that imports it. `tests/` holds no `.proto` file, `Directory.Packages.props` has no protobuf compiler package, and the 13 files #259 counts for pull request 9 list no sample type. With the two samples committed as generated C# files, pull request 9 is at 15 files, the limit; committing their `.proto` sources too makes 17, and adding a compiler package also touches `Directory.Packages.props`. Pull request 11 needs the samples in `Encina.IntegrationTests` as well, so about 8 files instead of 6 if they are not shared. The estimates of about 1,050 lines for pull request 9 and 520 for pull request 11 leave out the generated code, which was not measured. The brief of pull request 9 settles how the samples are produced and measures them; if it exceeds 15 files or 1,500 lines, the import derivation and its samples become a separate pull request after pull request 9. The plan of #259 needs the matching amendment once the maintainer answers B or C.

**Class:** Dilemma

</details>

---

## Implementation Phases

### Phase 1: Formats, references and the new code (pull request 1)

> **Goal**: The registry model carries Avro, Protobuf and typed references; the in-memory provider and the contract suite know them.

<details>
<summary>Tasks</summary>

1. `src/Encina.SchemaRegistry/SchemaFormat.cs` (edited, created by #4594 PR 1): append `Avro` and `Protobuf` after `Json`.
2. `SchemaReference.cs` (new, public sealed record): `SchemaReference(string Name, string Subject, int Version)`; the constructor refuses a null, empty or whitespace `Name` or `Subject` (`ArgumentException`) and a `Version` below 1 (`ArgumentOutOfRangeException`), the way `SchemaVersion` of #4594 refuses a number below 1.
3. `SchemaDefinition.cs` (edited): add `IReadOnlyList<SchemaReference>? References = null` as the last parameter; a null list is normalized to an empty read-only list.
4. `SchemaRegistryErrors.cs` (edited): add `InvalidSchema` (`encina.schemaregistry.invalid_schema`, `ErrorCategory.Validation`, constant message).
5. `InMemory/InMemorySchemaRegistryProvider.cs` (edited): a reference to a subject or version the provider does not hold is `subject_not_found`; the exact compatibility check compares content, format and the ordered references; two schemas that differ only in format are different.
6. `tests/Encina.ContractTests/SchemaRegistry/SchemaRegistryProviderContractTests.cs` (edited): new cases for every format member, run for the in-memory provider only (declared on its derived test class, because the REST backend learns `schemaType` and `references` in pull request 2): register then get returns the format, an identical registration is idempotent per format, a reference to a missing subject is not found. Pull request 2 moves them into the abstract suite.
7. `src/Encina.SchemaRegistry/PublicAPI.Unshipped.txt` (the lines of the new members, through `mechanical-fixer`), `.github/coverage-manifest/Encina.SchemaRegistry.json` (targets below), unit tests `SchemaReferenceTests.cs` (new) and edits to the existing `SchemaDefinition` and in-memory unit test files, guard test `tests/Encina.GuardTests/SchemaRegistry/SchemaReferenceGuardTests.cs` (null, empty and whitespace `Name` and `Subject`, version 0 and negative).

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT:
- Issue #602, plan docs/plans/schema-registry-providers-implementation-plan-602.md. #4594 pull requests 1 to 5 and #309 pull request 1 (when built) are merged: Encina.SchemaRegistry, SchemaFormat (Json), SchemaDefinition, SchemaRegistryErrors and the in-memory provider exist. The Dilemmas of the plan are recommended, pending the maintainer: follow the Maintainer Decisions section if it exists.

TASK:
Add SchemaFormat.Avro and SchemaFormat.Protobuf, the SchemaReference record, SchemaDefinition.References, the invalid_schema code, the in-memory handling and the contract-suite cases, with tests.

KEY RULES:
- No new package reference: the registry layer treats schema content as text; nothing parses Avro or Protobuf here.
- Every error is EncinaErrors.Create(code, ErrorCategory.<X>, constant message); no schema text, URL or credential in a message.
- Append enum members after Json; never renumber. References is an optional last record parameter.
- Guard tests live in tests/Encina.GuardTests; a non-zero guard target needs a named guard test in the same pull request.

REFERENCE FILES:
- docs/plans/schema-registry-implementation-plan-4594.md
- docs/architecture/adr/062-error-category-contract.md
- src/Encina/Results/EncinaErrors.cs
```

</details>

---

### Phase 2: Format and reference mapping in the REST backend (pull request 2)

> **Goal**: The Confluent-compatible backend of #4594 stores and checks Avro, Protobuf and Json with references.

<details>
<summary>Tasks</summary>

1. `Rest/RegistryWire.cs` (edited, internal): the register and compatibility request bodies gain `schemaType` (`AVRO`, `PROTOBUF` or `JSON`, written from `SchemaFormat` by one internal switch expression) and `references` (`name`, `subject`, `version`); the read side maps `schemaType` back (an absent `schemaType` means Avro, the registry's own default; an unknown value is `serialization_failed`).
2. `Rest/ConfluentCompatibleSchemaRegistryProvider.cs` (edited): the request and response mapping above; the status mapping gains the HTTP 422 row, which is `invalid_schema` (Design Choice 5 A) and stays `upstream_failed` for a schema the provider derived itself (the `Json` path called by the verifier of #4594); the cache keys of the immutable lookups include nothing new (id and subject plus version stay unique).
3. Unit tests with the fake `HttpMessageHandler` of #4594 for every new row (Avro, Protobuf and Json round trip bodies, references in the body, 422 for a supplied schema, 422 for a derived schema, unknown `schemaType`); the contract-suite run of the provider through that handler (existing test class edited); the format cases of pull request 1 move into the abstract suite `SchemaRegistryProviderContractTests.cs`, so every provider runs them.
4. `Diagnostics/SchemaRegistryDiagnostics.cs` (edited, created by #4594 pull request 5): the `format` tag of Phase 5.
5. Manifest edit; no new public member, so no PublicAPI line.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT:
- Issue #602, Phase 2 (pull request 2). Pull request 1 and #4594 pull request 5 (diagnostics) are merged.

TASK:
Teach the REST backend of #4594 the schemaType and references fields and the 422 mapping, with fake-handler unit tests.

KEY RULES:
- One status-mapping switch expression, marked crap-exempt as in #4594; the registry's own error text is never copied into an error or a log.
- Cancellation propagates; a failure to ask never becomes "compatible".
- Cache only lookups by id and by subject plus explicit version.

REFERENCE FILES:
- src/Encina.SchemaRegistry/Rest/ConfluentCompatibleSchemaRegistryProvider.cs
- tests/Encina.ContractTests/SchemaRegistry/SchemaRegistryProviderContractTests.cs
```

</details>

---

### Phase 3: Integration against a real registry (pull request 3)

> **Goal**: Avro, Protobuf and references are proven against the Apicurio container of #4594.

<details>
<summary>Tasks</summary>

1. `tests/Encina.IntegrationTests/SchemaRegistry/SchemaFormatsIntegrationTests.cs` (new, in the `SchemaRegistry-Apicurio` collection and fixture of #4594 PR 6): Avro and Protobuf register, get by id and by version, an incompatible Avro change is `incompatible`, a Protobuf with an `import` registers with its typed reference, a malformed Avro text is `invalid_schema`; no fixed port or image in the test.
2. `.github/coverage-manifest/Encina.SchemaRegistry.json` (edited): integration targets of the files below.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT:
- Issue #602, Phase 3 (pull request 3). Pull requests 1 and 2 of this plan and #4594 pull request 6 (the container fixture) are merged.

TASK:
Add the format and reference integration tests to the existing SchemaRegistry-Apicurio collection.

KEY RULES:
- Shared [Collection] fixture only, [Trait("Category", "Integration")], no Thread.Sleep, no hard-coded ports or image tags.

REFERENCE FILES:
- tests/Encina.IntegrationTests/SchemaRegistry/ConfluentCompatibleProviderIntegrationTests.cs
- docs/testing/integration-tests.md
```

</details>

---

### Phase 4: Documentation (pull request 4)

> **Goal**: A developer knows which formats the registry layer carries and how references are declared.

<details>
<summary>Tasks</summary>

1. XML docs with `<example>` on `SchemaReference`, `SchemaDefinition.References` and the new enum members (written with the code in pull request 1; this phase adds the guide).
2. Through `docs-writer`: a section in the schema registry guide and the package README of `Encina.SchemaRegistry` (formats, references, the 422 mapping), the ADR for the answers to Design Choices 1 to 8 (ADR number assigned when the ADR pull request opens), `changelog.d/602-schema-registry-formats.added.md` (through `mechanical-fixer`), the `ROADMAP.md` line only if a milestone line changes.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT:
- Issue #602, Phase 4 (pull request 4). Code merged.

TASK:
Write the guide section, README update, ADR, changelog fragment.

KEY RULES:
- No hand-typed coverage figures; English only; no private application names.

REFERENCE FILES:
- .claude/skills/encina-docs/SKILL.md
- changelog.d/README.md
```

</details>

---

### Phase 5: Cross-Cutting Integration

> **Goal**: Every function of the matrix is evaluated for the added code.

<details>
<summary>Tasks</summary>

1. The telemetry of #4594 gains the bounded `format` tag value set (`avro`, `protobuf`, `json`) on `encina.schemaregistry.requests` and `encina.schemaregistry.request` in pull request 2 (lowercase, dot-separated names unchanged, ADR-054 D3 and decision 4); no schema text, URL or credential, and no tenant tag (schemas are not tenant data, as in #4594).
2. The other functions are justified in the matrix.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT:
- Issue #602; the code of Phases 1 and 2 exists.

TASK:
Verify the matrix against the code and fix any gap; add no feature.

KEY RULES:
- A gap in a gate fails closed; the format tag has three fixed values.

REFERENCE FILES:
- AGENTS.md section 6
- docs/plans/schema-registry-implementation-plan-4594.md
```

</details>

---

### Phase 6: EventId range for the native Apicurio package (conditional pull request 5)

> **Goal**: Only when Design Choices 2 (C) and 4 (B) are answered that way: the range exists before any log uses it.

<details>
<summary>Tasks</summary>

1. Register `SchemaRegistryApicurio = (12900, 12949)` in `src/Encina/Diagnostics/EventIdRanges.cs` (claimed for this plan, 50 ids, packed from 12900), the row in `docs/engineering/eventid-block-registry.md`, the `AssemblyRanges` entry of `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs`, and the PublicAPI line of the new field in `src/Encina/PublicAPI.Unshipped.txt` (through `mechanical-fixer`). That is 4 files (the registry document, `EventIdRanges.cs`, the allocation test, the PublicAPI file); the `Encina` manifest target for `EventIdRanges.cs` is unchanged and not lowered.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT:
- Issue #602, Phase 6 (conditional pull request 5). AGENTS.md section 7.

TASK:
Register the EventId range 12900-12949 for Encina.SchemaRegistry.Apicurio in the four places.

KEY RULES:
- Register the range first; never an id outside it; ids packed from 12900; run the architecture tests.

REFERENCE FILES:
- src/Encina/Diagnostics/EventIdRanges.cs
- docs/engineering/eventid-block-registry.md
- tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs
```

</details>

---

### Phase 7: The native Apicurio package (conditional pull requests 6 and 7)

> **Goal**: Only for Design Choices 2 (C) and 4 (B): `ISchemaRegistryProvider` over the native Apicurio API.

<details>
<summary>Tasks</summary>

1. Pull request 6, package and options: `src/Encina.SchemaRegistry.Apicurio/Encina.SchemaRegistry.Apicurio.csproj` (references `Encina.SchemaRegistry`, `Microsoft.Extensions.Http`, `Microsoft.Extensions.Http.Resilience`), `Encina.slnx`, `ApicurioOptions.cs` (`BaseAddress`, `GroupId`, `Username`, `Password`, `BearerToken` with the last three `[JsonIgnore]` and a `ToString()` that prints none), `Wire/ApicurioWire.cs` (internal DTOs), `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt`, the coverage manifest, the project references in `tests/Encina.UnitTests`, `tests/Encina.GuardTests` and `tests/Encina.ContractTests`, a unit test of the options (defaults, validation, redaction).
2. Pull request 7, provider, registration and logs: `ApicurioSchemaRegistryProvider.cs` (over the native API, every operation `ISchemaRegistryProvider` has when this pull request starts: the six of #4594, `FindSchemaAsync` and `GetCompatibilityLevelAsync` of #259 pull request 2, and the against-version `CheckCompatibilityAsync` overload of #309 pull request 4 when that conditional pull request is built; their DTOs in an edit of `Wire/ApicurioWire.cs`; the same code mapping as #4594 with the same categories; immutable lookups cached by id and by subject plus version; `latest` and compatibility never cached), `ServiceCollectionExtensions.cs` (`AddEncinaSchemaRegistryApicurio`, a named `HttpClient` with the standard resilience handler; it removes the in-memory descriptor and uses `TryAddSingleton`, as the REST registration of #4594), `Diagnostics/ApicurioLog.cs` (`[LoggerMessage]`, EventIds from 12900, error codes only), the telemetry source of #4594 reused, unit tests with a fake handler, the contract-suite run, guard tests (`ApicurioSchemaRegistryProviderGuardTests`, `ApicurioRegistrationGuardTests`), a DI test with `ValidateOnBuild` and `ValidateScopes` for the registration orders, manifest and PublicAPI edits.

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT:
- Issue #602, Phase 7 (conditional pull requests 6 and 7). The EventId range of Phase 6 is merged.

TASK:
Create Encina.SchemaRegistry.Apicurio: options, registration, then the native provider and its log class.

KEY RULES:
- Credentials: [JsonIgnore] and a ToString() override; never in logs, errors or tags.
- Every call asynchronous with the caller's CancellationToken; cancellation propagates, a timeout is encina.schemaregistry.timeout.
- A failure to ask never becomes "compatible": CheckCompatibilityAsync returns Left.
- The provider is registered so that a real backend wins over the in-memory default in any order and an application's own registration is never overridden.

REFERENCE FILES:
- docs/plans/schema-registry-implementation-plan-4594.md
- src/Encina.Refit/RestApiRequestHandler.cs
```

</details>

---

### Phase 8: Native Apicurio integration and documentation (conditional pull request 8)

> **Goal**: The native provider runs the contract suite against the container; the guide names it.

<details>
<summary>Tasks</summary>

1. `tests/Encina.IntegrationTests/SchemaRegistry/ApicurioNativeProviderIntegrationTests.cs` (new, the same collection) running the provider contract suite and the format cases, the `ProjectReference` to `Encina.SchemaRegistry.Apicurio` in `tests/Encina.IntegrationTests/Encina.IntegrationTests.csproj`, the manifest integration targets, the README of the package, and the guide edit through `docs-writer` and `changelog.d/602-schema-registry-apicurio.added.md` through `mechanical-fixer`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 8</summary>

```text
CONTEXT:
- Issue #602, Phase 8 (conditional pull request 8). Pull requests 5 to 7 are merged.

TASK:
Add the native provider integration test, the package README, the guide edit and the changelog fragment.

KEY RULES:
- Shared [Collection] fixture only; English only; no hand-typed coverage figures.

REFERENCE FILES:
- tests/Encina.IntegrationTests/SchemaRegistry/ConfluentCompatibleProviderIntegrationTests.cs
- .claude/skills/encina-docs/SKILL.md
```

</details>

---

### Proposed split into pull requests (limit 15 files and 1500 lines each)

| PR | Content | Files | Approx. lines |
|----|---------|------:|--------------:|
| 1 | `SchemaFormat`, `SchemaReference`, `SchemaDefinition`, `SchemaRegistryErrors`, in-memory provider, contract suite edit, PublicAPI, manifest, 3 unit test files, 2 guard test files (`SchemaReferenceGuardTests` new, the `SchemaDefinition` guard file of #4594 edited) | 13 | 720 |
| 2 | `RegistryWire`, REST provider, `SchemaRegistryDiagnostics`, manifest, unit test file, contract suite edit, contract-run test edit | 7 | 600 |
| 3 | Integration test file, manifest | 2 | 280 |
| 4 | Guide section, README, ADR, changelog fragment | 4 | 260 |
| 5 (conditional) | `EventIdRanges.cs`, registry document, allocation test, `Encina` PublicAPI | 4 | 60 |
| 6 (conditional) | Apicurio csproj, `Encina.slnx`, options, wire, 2 PublicAPI, manifest, 3 test project references, options unit test | 11 | 450 |
| 7 (conditional) | Apicurio provider, wire DTO edit, registration extension, log class, PublicAPI edit, manifest edit, provider unit test, contract-run test, 2 guard test files, DI test | 12 | 1,150 |
| 8 (conditional) | Integration test, `Encina.IntegrationTests.csproj` reference, manifest, package README, guide edit, changelog fragment | 6 | 430 |

**Family merge order** for the shared files (`ISchemaRegistryProvider`, the in-memory and REST providers, `RegistryWire`, `SchemaRegistryContractVerifier`), stated the same way in the plans of #259, #602 and #309: #4594 pull requests 1 to 5, then #309 pull request 1 (not built under #309 Design Choice 6 option B), then #602 pull requests 1 and 2, then #259 pull request 2, then #259 pull request 7, then #309 pull request 4 (conditional), then #602 pull request 7 (conditional). Each one starts after the earlier ones that are built have merged; a conditional one that is not built is skipped.

PR 1 needs #4594 pull requests 1 to 5 and #309 pull request 1 (when built); PR 2 needs PR 1 (its `format` tag edits the diagnostics of #4594 pull request 5); PR 3 needs PR 2 and #4594 pull request 6; PR 4 is last of the base chain. PRs 5 to 8 run in order and each builds alone: PR 6 adds the package with its options only (nothing registers or resolves a missing type), and PR 7 adds the provider with its registration extension, so each PR compiles and is tested alone. This plan changes no existing interface, so its base chain touches no test double; #259 pull request 2 and #309 pull request 4 do extend `ISchemaRegistryProvider`, and PR 7 implements what has merged by then; `SchemaDefinition` gains an optional last parameter, and a grep for `new SchemaDefinition(` on `origin/main` finds none today (the package is not implemented yet), which must be re-run when PR 1 is briefed.

Per-file targets (new files have no baseline; for files created by #4594 the numbers below are never lower than the row of its plan):

| File (pull request) | Unit | Guard | Contract | Integration | Justification |
|------|-----:|------:|---------:|------------:|---------------|
| `SchemaReference.cs` (1) | 95 | 40 | 0 | 0 | Validation of name, subject and version; guard test `SchemaReferenceGuardTests` reaches the constructor checks |
| `SchemaDefinition.cs` (1) | 95 | 30 | 0 | 0 | Row of #4594 kept; references normalization tested |
| `SchemaRegistryErrors.cs` (1) | 90 | 0 | 0 | 0 | Row of #4594 kept; one more constant factory |
| `InMemorySchemaRegistryProvider.cs` (1) | 95 | 30 | 90 | 0 | Row of #4594 kept; the new reference and format branches are tested |
| `ConfluentCompatibleSchemaRegistryProvider.cs` (2, 3) | 92 | 25 | 90 | 75 | Row of #4594 kept; fake-handler tests per row and the container run |
| `RegistryWire.cs`, `SchemaFormat.cs` (2, 1) | 0 | 0 | 0 | 0 | Data holders and an enum with no executable logic, read through the provider tests |
| `SchemaRegistryDiagnostics.cs` (2, edit) | 85 | 0 | 0 | 0 | Row of #4594 kept; the `format` tag asserted with a listener |
| `ApicurioWire.cs` (6, 7, conditional) | 0 | 0 | 0 | 0 | Internal DTOs with no executable logic, read through the provider tests |
| `ApicurioOptions.cs` (6, conditional) | 95 | 0 | 0 | 0 | Defaults, validation and `ToString()` redaction; no checked parameter |
| `ServiceCollectionExtensions.cs` of Apicurio (7, conditional) | 90 | 30 | 0 | 0 | Registration orders by DI test; guard test `ApicurioRegistrationGuardTests` (same pull request) reaches the null arguments |
| `ApicurioSchemaRegistryProvider.cs` (7, 8, conditional) | 92 | 25 | 90 | 75 | Every status row with a fake handler; the contract suite runs here and against the container; guard test `ApicurioSchemaRegistryProviderGuardTests` reaches the constructor checks |
| `ApicurioLog.cs` (7, conditional) | 85 | 0 | 0 | 0 | Source-generated log methods asserted with a fake logger |
| `EventIdRanges.cs` (5, conditional) | 95 (current, unchanged) | 0 | 0 | 0 | One new field read by the allocation test; the existing target is not lowered |

CRAP: the status mapping stays one `switch` expression marked `// crap-exempt: single-question switch — maps one registry answer to one error`; every other changed method stays under 10 and is checked with `coverage-report.cs --check-justifications` and the crap-gate table.

---

## Research

### Relevant Standards & Specifications

| Reference | What it defines | Use in this feature |
|-----------|-----------------|---------------------|
| Confluent Schema Registry API (`schemaType`, `references`) | Format and reference fields on register and compatibility calls | Phase 2 |
| Apicurio Registry (ccompat endpoint and native v3 API) | Two ways to reach the same registry | Design Choice 2, Phases 7 and 8 |
| ADR-062 (R1, R2, R3, R4, R7) | Error category contract | Error contract of the Summary |
| ADR-054 (D3, D4, decision 4) | Telemetry names; tenant tags only where multi-tenancy is on | Phase 5 |
| AGENTS.md sections 1, 3, 6 and 7; SPEC-000 section 6 and DEC-009 | Opt-in, fail closed, secrets, 12 functions, EventIds; 1.0 scope | All |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `Encina.SchemaRegistry` types of #4594 | `docs/plans/schema-registry-implementation-plan-4594.md` (no code on `main` yet) | Edited by Phases 1 and 2 |
| `EncinaErrors.Create`, `ErrorCategory` | `src/Encina/Results/EncinaErrors.cs`, `src/Encina/Errors/ErrorCategory.cs` | The new code |
| Resilience handler of the registry `HttpClient` | `Directory.Packages.props` (`Microsoft.Extensions.Http.Resilience`) | The native Apicurio client |
| `Encina.Testing.Testcontainers` | `src/Encina.Testing.Testcontainers` | The container fixture of #4594 PR 6, reused |
| EventId registry | `src/Encina/Diagnostics/EventIdRanges.cs`, `docs/engineering/eventid-block-registry.md` | Phase 6 |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.SchemaRegistry` (#4594) | to be assigned by the orchestrator | This plan adds no log and uses none of it |
| `Encina.SchemaRegistry.Apicurio` (conditional) | 12900-12949 (claimed, Core and messaging, 50 ids, packed from 12900) | Registered in Phase 6 only if Design Choices 2 (C) and 4 (B) are answered that way; 12800-12849 is claimed by #259 and 12850-12899 by #309 |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Production code | 1 new, 7 edited (+ 6 new in the conditional chain) | `SchemaReference`, edits of format, definition, errors, in-memory, wire, REST provider and diagnostics; Apicurio package |
| Public API and manifests | 2 (+ 5) | PublicAPI and manifest of `Encina.SchemaRegistry`; conditional ones of the new package and `Encina` |
| Tests | 7 (+ 8) | Unit, guard, contract, integration |
| Documentation | 4 (+ 3) | Guide, README, ADR, changelog fragment |
| **Total** | **by the split table: 13 + 7 + 2 + 4 = 26 file touches in the base chain; 4 + 11 + 12 + 6 = 33 more in the conditional chain** | The split table is the authority |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT:
- Encina is a pre-1.0 .NET 10 / C# 14 library; Either<EncinaError, T>; no [Obsolete], no compatibility layers.
- Issue #602: the registry layer carries Avro, Protobuf and typed references; the native Apicurio package is conditional. Plan: docs/plans/schema-registry-providers-implementation-plan-602.md. The abstraction itself is #4594.

IMPLEMENTATION OVERVIEW (4 base pull requests plus 4 conditional, each builds alone):
1. Format members, references, invalid_schema, in-memory handling, contract cases. 2. REST schemaType and references mapping. 3. Container integration tests. 4. Documentation.
5-8 (only for Design Choices 2 C and 4 B). EventId range, native Apicurio package and registration, provider and logs, integration and docs.

KEY PATTERNS:
- The registry layer treats schemas as text and adds no package reference; serializers are #259.
- Pull request 1 waits for #4594 pull requests 1 to 5 and #309 pull request 1 when built (family merge order).
- A failure to ask never becomes "compatible"; cancellation propagates; credentials are [JsonIgnore] with a ToString() override.
- Never log or tag EncinaError.Message, schema text, URLs or credentials; no tenant tag.

REFERENCE FILES:
- docs/plans/schema-registry-implementation-plan-4594.md
- docs/architecture/adr/062-error-category-contract.md
- src/Encina/Diagnostics/EventIdRanges.cs
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ✅ | Only the immutable lookups of #4594 (by id, by subject plus version) are cached, also in the native client; "latest" and compatibility never |
| 2 | OpenTelemetry | ✅ | Phase 5: bounded `format` tag on the existing counter and span; no tenant tag, schemas are not tenant data (#4594) |
| 3 | Structured Logging | ✅ | Only the conditional native client logs, range 12900-12949 claimed, error codes only |
| 4 | Health Checks | ✅ | The check of #4594 runs over any provider, so the native client is covered by it |
| 5 | Validation | ✅ | `SchemaReference` validates name, subject and version; a registry 422 for supplied text is `invalid_schema` |
| 6 | Resilience | ✅ | The native client uses the standard resilience handler (ADR-055); the REST backend keeps its own |
| 7 | Distributed Locks | ❌ | Not applicable: the registry owns concurrency |
| 8 | Transactions | ❌ | Not applicable: schema operations are independent of any unit of work |
| 9 | Idempotency | ✅ | Registering identical content (and references) returns the existing version, in memory and over REST |
| 10 | Multi-Tenancy | ❌ | Not applicable: schemas and subjects are contract identity, not tenant data (#4594); no tenant-qualified subject, no tenant tag, and the reserved `default` segment does not appear |
| 11 | Module Isolation | ❌ | Not applicable: subjects are application-wide configuration, a module prefix is a naming convention of the subject map |
| 12 | Audit Trail | ❌ | Not applicable: both registries keep their own version history; no Encina audit event is created (as in #4594) |

---

## Prerequisites & Dependencies

- #4594 pull requests 1 to 5 (and 6 for the integration phase) and #309 pull request 1 (when built) merged; this plan edits files they create. This plan changes no interface; pull request 7 implements the interface as #259 pull request 2 and #309 pull request 4 have extended it (family merge order under the split table).
- Design Choices 2 and 4 answered before the conditional chain (Phases 6 to 8) is briefed.
- Docker for the integration tests only; the Apicurio image is pinned in one place by the repository's LTS-or-stable rule (#4594).
- The serializers, wire framing and Kafka integration are #259; the event upcasting link and the CI step are #309.

---

## Next Steps

1. The maintainer answers Design Choices 1 to 8 when work on #602 starts (1 through #4594 D1, the client part of 2 through #4594 D4); the answers go into `## Maintainer Decisions` and the markers are removed.
2. Pull requests 1 to 4 in order after the #4594 pull requests they need; the conditional chain only for the answers that require it.

# Implementation Plan: Record That a Consent Was Explicit and Check It for the Explicit-Consent Grounds

> **Issue**: [#1952](https://github.com/dlrivada/Encina/issues/1952)
> **Type**: Feature
> **Complexity**: Medium (6 pull requests, each at most 15 files and 1500 changed lines)
> **Estimated Scope**: ~500-650 lines of production code + ~1,100-1,400 lines of tests
> **Milestone**: v0.17.0 — Compliance Lifecycle
> **Specification**: [SPEC-002](../specifications/SPEC-002-eu-regulatory-readiness.md) REQ-014, DEC-011 (a)
> **Depends on**: [#1920](https://github.com/dlrivada/Encina/issues/1920) (consent bridge), [#1196](https://github.com/dlrivada/Encina/issues/1196) (Art. 9(2) conditions), [#4953](https://github.com/dlrivada/Encina/issues/4953) (consent cache invalidation, before Phase 4)
> **State of the code**: verified on `origin/main` `0fd4471b2`

---

## Summary

GDPR asks for **explicit** consent when processing special categories (Art. 9(2)(a)), for solely automated decisions (Art. 22(2)(c)) and for a third-country transfer under a derogation (Art. 49(1)(a)). Encina records consent per subject and purpose with no statement of how it was expressed, so the three grounds cannot be distinguished from an ordinary consent.

This plan adds `ConsentExpression` (`Standard`, `Explicit`) with the method the application states, records it on the consent events, aggregate and read model, reports the explicit purposes through `IConsentStatusProvider`, and makes the lawful-basis check refuse a request on one of the three grounds unless every purpose has an explicit consent. Encina records what the application states and never decides whether a form qualifies as explicit.

**State of the code (verified on `0fd4471b2`).**

| Fact | Where |
|---|---|
| Four events carry the details of a grant act: `ConsentGranted`, `ConsentReconsentProvided`, `ConsentRenewedByGrant`, `ConsentRegranted`; `ConsentRenewed` carries only version, expiry and source | `src/Encina.Compliance.Consent/Events/ConsentEvents.cs` |
| `ApplyGrantAct` overwrites the act details and ignores a late act, in the aggregate and the projection | `Aggregates/ConsentAggregate.cs`, `ReadModels/ConsentProjection.cs` |
| `ConsentOptions.RequireExplicitConsent` (default `true`) is declared, documented and never read by production code | `ConsentOptions.cs:89` |
| `IConsentStatusProvider` returns `ConsentCheckResult(bool HasValidConsent, IReadOnlyList<string> MissingPurposes)`; no class in `src/` implements it (#1920) | `src/Encina.Compliance.GDPR/Abstractions/IConsentStatusProvider.cs` |
| The lawful-basis behavior checks consent only for the Art. 6 basis `Consent`, with purposes that can be an empty list | `src/Encina.Compliance.LawfulBasis/Pipeline/LawfulBasisValidationPipelineBehavior.cs:145-157`, `:229-287`, `:383-440` |
| No declaration exists for Art. 22(2)(c); Art. 49(1)(a) appears only as `TransferLegalBasis.ExplicitConsent` (stored, never checked against a consent); `SpecialCategoryCondition` is not implemented yet (#1196) | `src/Encina.Compliance.DataResidency/Model/TransferLegalBasis.cs:60` |
| `Encina.Compliance.Consent` does not reference `Encina.Compliance.GDPR` | both csproj files |

**Affected packages**: `Encina.Compliance.Consent`, `Encina.Compliance.GDPR`, `Encina.Compliance.LawfulBasis`.

**Provider category**: none of the 10 database providers. Consent is event-sourced on Marten/PostgreSQL (ADR-019); integration tests run there. Cached read models go through `ICacheProvider` with no provider code.

---

## Design Choices

Twelve choices: five are Settled or Trivial (1, 7, 8, 9, 10) and seven are Dilemmas pending the maintainer (2, 3, 4, 5, 6, 11, 12).

<details>
<summary><strong>1. A Marker on the Consent Record</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `ConsentExpression` (`Standard = 0`, `Explicit = 1`) on the grant events, aggregate and read model, with how it was given as the application states it** | A model, not a convention; a missing value reads as `Standard` | Changes persisted event shapes (acceptable before 1.0) |
| **B) A separate purpose key per explicit consent** | No shape change | A naming convention that is easy to get wrong |
| **C) Treat every consent as explicit for these grounds** | No work | Claims a legal quality Encina cannot know |

### Chosen Option: **A — Marker on the record**

### Rationale

- Settled on the issue: GDPR requires explicit consent for those grounds, and the persisted shape must be right before 1.0.
- `Standard` is the enum's zero, so an event or cached model written without the field never reads as explicit.

**Class:** Settled
**Settled by:** [#1952 comment of 2026-10-17](https://github.com/dlrivada/Encina/issues/1952) ("Settled by elimination"); GDPR Art. 9(2)(a), 22(2)(c), 49(1)(a); SPEC-002 REQ-014, DEC-011

</details>

<details>
<summary><strong>2. Type of the Expression Method, and Whether Explicit Requires One</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A record `ConsentExpressionStatement` with get-only `Expression` and `Method`, a private constructor and the factories `Standard` and `Explicit(method)`, which rejects a blank method; well-known values as constants (`signed_statement`, `explicit_opt_in`, `two_step_verification`)** | Open to any mechanism; an explicit consent can always be demonstrated | Strings can be misspelled |
| **B) A closed enum of methods plus `Other`** | Typed and countable | Every new mechanism is a public API change; `Other` says nothing |
| **C) Method optional free text** | Least friction | An explicit consent with no account of how it was given cannot be demonstrated (Art. 7(1)) |

### Chosen Option: **A — Record with a required method for `Explicit`** (recommended, pending the maintainer)

### Rationale

- A wins when applications use their own mechanisms and an auditor must see which. B wins when reports must group by method across applications. C wins when the application keeps the evidence elsewhere (`ProofOfConsent`).
- Under A, the private constructor and get-only properties (so no `with` expression can change them) keep `Explicit` with a blank method from ever reaching the service or the aggregate, so no error code is needed for it.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. What a Renewal Does to the Expression</strong></summary>

`RenewConsentAsync` extends a consent and may name a new consent version; it records no grant details.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Keep the expression when the version is unchanged; reset to `Standard` when the renewal names a different version** | An explicit statement never silently covers new text | A re-explicit step needs a new grant |
| **B) Always keep it** | Simplest | Explicit consent to version 1 is claimed for version 2 |
| **C) Renewal takes an optional statement; `null` keeps the current one only when the version is unchanged** | One call renews and re-states | A wider renewal API |

### Chosen Option: **A — Keep only for the same version** (recommended, pending the maintainer)

### Rationale

- A wins when renewals are automatic expiry extensions. B wins when versions change only for typography. C wins when the renewal screen asks for the explicit statement again.
- The same rule applies to `ConsentVersionChanged` with `RequiresReconsent = false`.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. How the Status Provider Reports Explicit Consent</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `ConsentCheckResult` gains `IReadOnlyList<string> ExplicitPurposes { get; init; }`, empty by default** | An existing implementation reports nothing as explicit, so the gate denies; no enum shared between GDPR and Consent | The method is not visible to the gate |
| **B) A second interface `IExplicitConsentStatusProvider`** | Old contract untouched | A second registration to forget; the gate must handle its absence |
| **C) `CheckConsentAsync` gains a `requireExplicit` parameter** | One call states the need | An implementation that ignores the parameter approves a standard consent |

### Chosen Option: **A — Positive list on the result** (recommended, pending the maintainer)

### Rationale

- A wins when third parties implement the interface. B wins when most applications never need explicit grounds. C wins when the provider must skip loading detail it does not need.
- Whatever is chosen, the report must be positive: a list of non-explicit purposes would be empty by default and would fail open (AGENTS.md §3).

**Class:** Dilemma

</details>

<details>
<summary><strong>5. How a Request Declares an Art. 22(2)(c) or 49(1)(a) Ground</strong></summary>

Art. 9(2)(a) is declared by #1196 (`SpecialCategoryCondition.ExplicitConsent`). Art. 22(2)(c) and 49(1)(a) have no declaration and do not replace the Art. 6 basis.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A new attribute in `Encina.Compliance.GDPR`, `[ExplicitConsentGround(ExplicitConsentGround.AutomatedDecision, Purpose = "...")]`, repeatable** | Independent of the Art. 6 basis; one request can rest on two grounds | One more attribute |
| **B) A property on `[LawfulBasis]`** | One attribute per request | Mixes the Art. 6 basis with other articles; one value only; no `[ProcessingActivity]` path |
| **C) Derive Art. 49(1)(a) from the transfer metadata of `Encina.Compliance.CrossBorderTransfer`/`DataResidency`; attribute only for Art. 22** | No double declaration | LawfulBasis would depend on the transfer packages; the check moves out of the lawful-basis behavior |

### Chosen Option: **A — Dedicated attribute** (recommended, pending the maintainer)

### Rationale

- A wins when the ground is a property of the request. B wins when every request has at most one such ground. C wins when transfers are already declared as data policies and must not be declared twice.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Explicit Checks and the Existing <code>ValidateConsentForConsentBasis</code> Switch</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The explicit check always runs for a declared explicit ground; the switch governs only the Art. 6(1)(a) check** | A switch meant for Art. 6 cannot disable an Art. 9, 22 or 49 gate | An application cannot turn it off except by removing the declaration |
| **B) The switch governs every consent check, logged when it skips an explicit ground** | One switch | Disabling an Art. 6 check also drops the stricter ground |

### Chosen Option: **A — Always check** (recommended, pending the maintainer)

### Rationale

- A wins when the application verifies Art. 6 consent elsewhere (`[RequireConsent]`) but wants Encina to enforce the explicit grounds. B wins when all consent verification lives outside Encina.
- The behavior's `EnforcementMode` (`Block`, `Warn`, `Disabled`) is unchanged by this plan; the modes are the subject of #3089.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. Missing Information Denies</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Deny when: no provider, no subject id, no purpose declared, the lookup fails, there is no valid consent, or explicitness is not positively reported for every purpose** | The check never succeeds on a gap | A request that declares a ground without a purpose is refused until fixed |
| **B) Treat an empty purpose list as satisfied** | No configuration errors | An explicit ground with no purpose passes with no consent at all |

### Chosen Option: **A — Fail closed**

### Rationale

- Purposes can be empty today (`[LawfulBasis(LawfulBasis.Consent)]` without `Purpose`), so the empty case must be refused explicitly. Purpose keys are compared ordinally.
- This holds for the `Block` enforcement mode. `Warn` lets the request continue after a warning, and `Disabled` returns before any check with no log (`LawfulBasisValidationPipelineBehavior.Handle`, step 1). That unlogged opt-out is existing behaviour of every basis, not changed here; it belongs to #3089.

**Class:** Settled
**Settled by:** AGENTS.md §3 (compliance gates fail closed on missing context or a failed lookup); SPEC-002 DEC-006

</details>

<details>
<summary><strong>8. Error Category of the Refusal</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `ErrorCategory.FailedPrecondition` (409 once the #3420 slice lands)** | Same family as the other missing-consent prerequisites | The HTTP row is provisional until that slice |
| **B) `Forbidden` (403)** | Final status today | Says the caller may never do it, although recording the explicit consent fixes it |

### Chosen Option: **A — `FailedPrecondition`**

### Rationale

- A missing explicit consent is a missing prerequisite. The same decision covers `consent.missing` and `gdpr.consent_not_found`.
- ADR-062 R2 forbids `FailedPrecondition` before #3420 is executed: if the slice has not merged when the code is added, the factory uses `Internal` with the marker `// #3420 owns`, as the existing GDPR consent codes do (`GDPRErrors.cs:151`).
- A configuration gap (no provider, no purpose declared) is `Internal` (ADR-062 R4).
- The #3420 decision lists specific codes and the new code of this plan is not among them. The #3420 list needs it added, so that the slice deletes the marker (Next Steps).

**Class:** Settled
**Settled by:** [#3420 D4 (c), maintainer, 2026-11-30](https://github.com/dlrivada/Encina/issues/3420) and its 2026-12-02 addition; ADR-062 R2, R4

</details>

<details>
<summary><strong>9. A Later Grant Act States Its Own Expression</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Reconsent, regrant and repeated grant overwrite the expression with the act's own statement (default `Standard`); a late act changes nothing** | Same rule as `Source` and `ProofOfConsent`; never inherits explicitness | A repeated standard grant downgrades an explicit consent until restated |
| **B) A later act never lowers the expression** | No accidental downgrade | The record would claim explicitness for an act that did not state it |

### Chosen Option: **A — The act's statement wins**

### Rationale

- `ApplyGrantAct` already replaces every act detail and drops late acts. The history keeps the earlier statement.

**Class:** Trivial
**Settled by:** AGENTS.md §3 (fail closed) and the act rule of #3771 (`ConsentAggregate.ApplyGrantAct`, `ConsentProjection.ApplyGrantAct`)

</details>

<details>
<summary><strong>10. Where the Types Live</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) No type is shared: the consent types stay in `Encina.Compliance.Consent`, what the gate declares and receives stays in `Encina.Compliance.GDPR`** | No new project reference; each type sits with its owner | The bridge (#1920) maps between them |
| **B) Move the enum to core `Encina`** | Shared | Core gains a consent type nothing in core uses |

### Chosen Option: **A — No shared type**

### Rationale

- The gate needs to know only whether explicitness was reported for a purpose, which needs no consent type. The shape of that report and of the ground declaration are Design Choices 4 and 5.

**Class:** Trivial
**Settled by:** AGENTS.md §1 (pay-for-what-you-use) and §3 (provider-agnostic abstractions); current csproj references

</details>

<details>
<summary><strong>11. The Unused <code>ConsentOptions.RequireExplicitConsent</code></strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Delete it** | No option that promises something it does not do; no confusion with the new marker | Applications that set it must remove the line |
| **B) Give it a meaning: when `true`, `GrantConsentAsync` refuses a `Standard` grant** | The name becomes true | Its default `true` would refuse every ordinary grant; the default would have to flip |

### Chosen Option: **A — Delete** (recommended, pending the maintainer)

### Rationale

- A wins when explicitness is decided per ground, as this feature does. B wins for an application that handles only special-category data and wants no standard consent stored at all.

**Class:** Dilemma

</details>

<details>
<summary><strong>12. Code and Category of Each Deny Case</strong></summary>

Design Choice 8 settles the category of "no explicit consent". The other deny cases need a code each. Today the Art. 6 consent check returns `gdpr.consent_provider_not_registered` without a provider, `gdpr.consent_not_found` without a subject id, and passes the provider's `Left` through.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Same codes as the Art. 6 check: provider missing → `gdpr.consent_provider_not_registered` (`Internal`); no subject id → `gdpr.consent_not_found`; provider `Left` → passed through; no purpose → `gdpr.explicit_consent_purpose_missing` (`Internal`); not explicit → `gdpr.explicit_consent_required`** | One behaviour for both consent checks | A missing subject id reads as "no consent", although no lookup happened |
| **B) As A, but a missing subject id returns a code of its own with category `InvalidRequest`** | Follows ADR-062 R3 (a missing id is `InvalidRequest`); the caller learns the request is incomplete | The two consent checks of one behaviour answer the same gap differently |

### Chosen Option: **B — Own `InvalidRequest` code for a missing subject id** (recommended, pending the maintainer)

### Rationale

- B wins when HTTP clients build the request and can add the missing id. A wins when the subject comes from the authenticated principal, so its absence means no consent can exist for the caller.

**Class:** Dilemma

</details>

---

## Implementation Phases

New error codes: `gdpr.explicit_consent_required` (`FailedPrecondition`, Design Choice 8), `gdpr.explicit_consent_purpose_missing` (`Internal`, ADR-062 R4) and, if Design Choice 12 takes option B, `gdpr.explicit_consent_subject_missing` (`InvalidRequest`, R3). #1197, #1199 and #1255 also add optional parameters to `IConsentService`; whichever merges later appends its parameter before the `CancellationToken`.

### Phase 1: Consent Model, Events, Aggregate and Projection

<details>
<summary><strong>Tasks</strong></summary>

1. New `Model/ConsentExpression.cs` (`Standard = 0`, `Explicit = 1`).
2. New `Model/ConsentExpressionStatement.cs`: record with get-only properties, a private constructor, `static Standard`, `static Explicit(string method)` (throws on blank), well-known method constants (Design Choice 2).
3. `Events/ConsentEvents.cs`: the four grant events gain `ConsentExpression Expression` and `string? ExpressionMethod`.
4. `Aggregates/ConsentAggregate.cs`: both properties; `Grant`, `ProvideReconsent`, `RenewByGrant`, `Regrant` take `ConsentExpressionStatement? expression = null`; `ApplyRenewed` and `ApplyVersionChanged` follow Design Choice 3.
5. `ReadModels/ConsentReadModel.cs` and `ReadModels/ConsentProjection.cs`: carry both fields with the same rules.
6. `PublicAPI.Unshipped.txt`, coverage manifest.
7. Tests: unit (`ConsentExpressionTests`), guard (`ConsentExpressionStatementGuardTests`), property (`ConsentExpressionProjectionProperties`: aggregate and projection agree for any act sequence; no act without an `Explicit` statement makes a consent explicit).

8. Existing tests that construct the positional event records and would stop compiling: `tests/Encina.GuardTests/Compliance/Consent/ConsentStreamIdAndProjectionGuardTests.cs`, `tests/Encina.UnitTests/Compliance/Consent/Aggregates/ConsentActOrderingTests.cs`, `tests/Encina.UnitTests/Compliance/Consent/ReadModels/ConsentProjectionTests.cs`.

**Files (14), about 700 lines**: 2 new types, events, aggregate, read model, projection, PublicAPI, manifest, 3 new test files, the 3 existing test files of task 8.

| File | unit | guard | contract | property | integration | Justification |
|---|---|---|---|---|---|---|
| `Model/ConsentExpression.cs` | 0 | 0 | 0 | 0 | 0 | Enum with no executable code |
| `Model/ConsentExpressionStatement.cs` | 100 | 90 | 0 | 80 | 0 | The method check is reached by `ConsentExpressionStatementGuardTests` |
| `Events/ConsentEvents.cs` | 60 | 40 | 0 | 0 | 0 | Existing manifest targets kept |
| `Aggregates/ConsentAggregate.cs` | 98 | 70 | 0 | 78 | 58 | Existing targets kept; new branches covered by unit and property tests |
| `ReadModels/ConsentProjection.cs` | 95 | 20 | 0 | 0 | 0 | Existing targets kept |
| `ReadModels/ConsentReadModel.cs` | 95 | 0 | 0 | 0 | 0 | Existing targets kept; auto-properties only |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
You are implementing Phase 1 of issue #1952 in Encina (.NET 10, C# 14, nullable enabled, Marten event sourcing).

CONTEXT:
- docs/plans/explicit-consent-implementation-plan-1952.md, Design Choices 1, 2, 3, 9 and 10 (the maintainer's recorded
  answers override recommendations).

TASK:
Add ConsentExpression and the statement record, carry them through events, aggregate and projection, with tests,
PublicAPI lines and manifest entries. At most 15 files and 1500 lines.

KEY RULES:
- Standard is value 0; a missing value must never read as Explicit.
- Aggregate and projection apply identical rules, including late acts.
- No [Obsolete], no compatibility constructors.
- Keep every existing coverage target.

REFERENCE FILES:
- src/Encina.Compliance.Consent/Aggregates/ConsentAggregate.cs
- src/Encina.Compliance.Consent/ReadModels/ConsentProjection.cs
- src/Encina.Compliance.Consent/Events/ConsentEvents.cs
```

</details>

---

### Phase 2: Consent Service

<details>
<summary><strong>Tasks</strong></summary>

1. `Abstractions/IConsentService.cs` and `Services/DefaultConsentService.cs` (the only implementer): `GrantConsentAsync` and `ProvideReconsentAsync` gain `ConsentExpressionStatement? expression = null` before `CancellationToken`; `GrantAct` carries it, so the grant-on-existing path records it.
2. Callers that pass the token positionally are updated. The other test files that call these two methods are `ConsentFailClosedGuardTests.cs`, `ConsentPiiLeakTests.cs`, `ConsentGrantStreamIdIntegrationTests.cs` and `ConsentPipelineIntegrationTests.cs`.
3. `PublicAPI.Unshipped.txt`, coverage manifest, package README.
4. Tests: unit (`DefaultConsentServiceTests`), guard (`DefaultConsentServiceGuardTests`), contract (`IConsentServiceContractTests`), integration (new `ConsentExpressionIntegrationTests`: Marten/PostgreSQL round-trip through events, projection and cache).

**Files (10 to 14), about 600 lines**: interface, service, PublicAPI, manifest, README, the 4 test files of task 4, and up to 4 callers of task 2. The cached read model carries the marker. `InvalidateCache` is not changed by this plan: it is the open bug #4953, which is fixed before Phase 4 (Prerequisites).

| File | unit | guard | contract | property | integration | Justification |
|---|---|---|---|---|---|---|
| `Services/DefaultConsentService.cs` | 85 | 42 | 0 | 0 | 57 | Existing targets kept; the new parameter is exercised by `DefaultConsentServiceGuardTests` and the round-trip test |
| `Abstractions/IConsentService.cs` | 0 | 0 | 0 | 0 | 0 | Interface with no executable code (manifest default) |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
You are implementing Phase 2 of issue #1952: the consent service accepts and stores the expression statement.

CONTEXT:
- Phase 1 is merged. DefaultConsentService is the only IConsentService implementation.

TASK:
Extend the service and interface, update callers and tests. At most 15 files and 1500 lines.

KEY RULES:
- A grant with no statement is Standard.
- Every grant path (first grant, repeated grant, regrant, reconsent) records the statement.
- No subject id in logs; ForLogging() for exceptions.
- Integration tests run on Marten/PostgreSQL through the shared collection fixture.

REFERENCE FILES:
- src/Encina.Compliance.Consent/Services/DefaultConsentService.cs
- tests/Encina.ContractTests/Compliance/Consent/IConsentServiceContractTests.cs
- tests/Encina.IntegrationTests/Compliance/Consent/ConsentGrantStreamIdIntegrationTests.cs
```

</details>

---

### Phase 2b: The Unused Consent Option

<details>
<summary><strong>Tasks</strong></summary>

1. Apply Design Choice 11 to `ConsentOptions.cs` (under option A, delete `RequireExplicitConsent` and its XML example).
2. `tests/Encina.UnitTests/Compliance/Consent/ConsentOptionsTests.cs`; guard test `ConsentOptionsGuardTests` (new or extended: `DefinePurpose` rejects a blank purpose).
3. `docs/features/consent-management.md` (line 365 names the option), package README (line 188), `PublicAPI.Unshipped.txt`, coverage manifest.
4. Option B adds a refusal in `DefaultConsentService`; the brief then recounts and merges this into Phase 2.

**Files (6 or 7), about 150 lines**.

| File | unit | guard | contract | property | integration | Justification |
|---|---|---|---|---|---|---|
| `ConsentOptions.cs` | 95 | 30 | 0 | 0 | 0 | `ConsentOptionsTests` exercises defaults and `DefinePurpose`; `ConsentOptionsGuardTests` reaches its argument check. Under option B the unit target also covers the new rule |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2b</strong></summary>

```text
You are implementing Phase 2b of issue #1952: the maintainer's answer on ConsentOptions.RequireExplicitConsent.

CONTEXT:
- Design Choice 11. The option is read by no production code today.

TASK:
Apply the answer with its tests and documentation. At most 15 files and 1500 lines.

KEY RULES:
- No [Obsolete]; a removal is complete (code, XML example, README, feature page, PublicAPI).
- Coverage targets never go down.

REFERENCE FILES:
- src/Encina.Compliance.Consent/ConsentOptions.cs
- tests/Encina.UnitTests/Compliance/Consent/ConsentOptionsTests.cs
- docs/features/consent-management.md
```

</details>

---

### Phase 3: GDPR Contract and Declaration

<details>
<summary><strong>Tasks</strong></summary>

1. `Abstractions/IConsentStatusProvider.cs`: `ConsentCheckResult.ExplicitPurposes` (Design Choice 4), XML docs stating that an implementation lists only purposes whose valid consent was stated explicit.
2. New `Attributes/ExplicitConsentGroundAttribute.cs` and `Model/ExplicitConsentGround.cs` (`SpecialCategories`, `AutomatedDecision`, `ThirdCountryTransfer`) (Design Choice 5).
3. `GDPRErrors.cs`: `ExplicitConsentRequired(Type, ExplicitConsentGround)`, `ExplicitConsentPurposeMissing(Type, ExplicitConsentGround)` and, under Design Choice 12 option B, `ExplicitConsentSubjectMissing(Type, ExplicitConsentGround)`; no subject id in message or details.
4. `PublicAPI.Unshipped.txt`, coverage manifest.
5. Tests: unit, guard (`ExplicitConsentGroundGuardTests`: error factories and attribute arguments), contract (default `ExplicitPurposes` is empty).

**Size**: 9 files, about 400 lines.

| File | unit | guard | contract | property | integration | Justification |
|---|---|---|---|---|---|---|
| `Abstractions/IConsentStatusProvider.cs` | 100 | 0 | 100 | 0 | 0 | Record with an `init` property; the empty default is a contract; nothing to guard |
| `Attributes/ExplicitConsentGroundAttribute.cs` | 100 | 80 | 0 | 0 | 0 | The ground-value check is reached by `ExplicitConsentGroundGuardTests` |
| `Model/ExplicitConsentGround.cs` | 0 | 0 | 0 | 0 | 0 | Enum with no executable code |
| `GDPRErrors.cs` | 100 | 26 | 0 | 0 | 0 | Existing targets kept; the new factories are called by `ExplicitConsentGroundGuardTests` |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
You are implementing Phase 3 of issue #1952: the GDPR contract, the ground declaration and the errors.

CONTEXT:
- Design Choices 4, 5, 7, 8 and 10. Check whether the #3420 slice has made FailedPrecondition usable
  (ADR-062 R2); if not, follow the marker rule of Design Choice 8.

TASK:
Add the property, attribute, enum and error factories with tests. At most 15 files and 1500 lines.

KEY RULES:
- ExplicitPurposes defaults to empty.
- Error messages and details carry the request type and ground, never a subject id.
- XML docs on every public member; no RS0016.

REFERENCE FILES:
- src/Encina.Compliance.GDPR/Abstractions/IConsentStatusProvider.cs
- src/Encina.Compliance.GDPR/GDPRErrors.cs
- docs/architecture/adr/062-error-category-contract.md
```

</details>

---

### Phase 4: Lawful-Basis Gate and Observability

<details>
<summary><strong>Tasks</strong></summary>

1. `Pipeline/LawfulBasisValidationPipelineBehavior.cs`: read the grounds in `ResolveAttributeInfo` (static per-type cache), including #1196's `SpecialCategoryCondition.ExplicitConsent`; a request with a ground is no longer skipped even without `[LawfulBasis]`. The explicit check runs **before** the early return for a missing basis (step 4, `HandleNoBasisDeclaredAsync`, which passes when `RequireDeclaredBasis` is false). Run one provider call for the union of purposes; apply Design Choices 6, 7 and 12; keep each new method within CRAP 10.
2. The `IConsentStatusProvider` implementation that #1920 adds in `Encina.Compliance.Consent` (its name is fixed by #1920) reports a purpose as explicit only when the consent of the current tenant for that subject and purpose is active, not expired at `TimeProvider` time, and has `ConsentExpression.Explicit`. This is the only place explicitness is derived from the read model.
3. `Diagnostics/LawfulBasisLogMessages.cs`: 8392 `ExplicitConsentMissing` (request type, ground), 8393 `ExplicitConsentPurposeMissing`.
4. `Diagnostics/LawfulBasisDiagnostics.cs`: tag the existing consent-check counter and span with the ground and outcome; add `encina.tenant_id` when multi-tenancy is on (ADR-054 D4).
5. Coverage manifest, `PublicAPI.Unshipped.txt` where needed.
6. Tests: unit (every deny case of Design Choices 7 and 12, a ground on a request without `[LawfulBasis]`, warn mode, switch off), unit `ConsentStatusProviderExplicitPurposesTests` (active explicit listed; standard, withdrawn, expired, requires-reconsent and other-tenant not listed), guard (`LawfulBasisExplicitConsentGuardTests`), contract (a provider that never reports explicitness is refused), property (passes only when every purpose is reported explicit).
7. Integration `tests/Encina.IntegrationTests/Compliance/LawfulBasis/ExplicitConsentPipelineTests.cs` (Marten/PostgreSQL, shared collection fixture): standard consent refused, explicit consent passes, withdrawal and standard regrant refused, the same two with an `ICacheProvider` whose `RemoveAsync` fails (relies on the #4953 fix), tenant isolation.
8. Add the 8392-8393 claim to `docs/engineering/eventid-block-registry.md`.

**Files (14), about 900 lines**: behavior, #1920 provider, log messages, diagnostics, 2 manifests, registry, 2 unit, guard, contract, property, integration test files, PublicAPI.

| File | unit | guard | contract | property | integration | Justification |
|---|---|---|---|---|---|---|
| `Pipeline/LawfulBasisValidationPipelineBehavior.cs` | 90 | 20 | 15 | 15 | 40 | Guard (`LawfulBasisExplicitConsentGuardTests`), contract and property meet the package targets; integration drives the real pipeline |
| `Diagnostics/LawfulBasisDiagnostics.cs` | 80 | 0 | 0 | 0 | 0 | No parameters to guard |
| `Diagnostics/LawfulBasisLogMessages.cs` | 0 | 0 | 0 | 0 | 0 | Source-generated delegates (manifest default) |

| The #1920 provider | 95 | its current target | its current target | its current target | its current target | `ConsentStatusProviderExplicitPurposesTests` covers the new rule; the other targets are those #1920 sets and are not lowered. If #1920 sets a unit target above 95, that one stays |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
You are implementing Phase 4 of issue #1952: the lawful-basis behavior enforces explicit consent.

CONTEXT:
- Phases 1 to 3, #1920, #1196 and the #4953 fix are merged. EventIds 8392-8393 in EventIdRanges.ComplianceLawfulBasis
  (check that #4007 has not moved the range; if it has, keep the same offsets).

TASK:
Implement the Phase 4 tasks. At most 15 files and 1500 lines.

KEY RULES:
- Fail closed on every gap listed in Design Choice 7.
- Static per-generic-type attribute caching; Either, never exceptions.
- Log request type, ground and error code only.
- CRAP at most 10 on every changed method.

REFERENCE FILES:
- src/Encina.Compliance.LawfulBasis/Pipeline/LawfulBasisValidationPipelineBehavior.cs
- docs/plans/special-category-conditions-implementation-plan-1196.md (Phase 4)
```

</details>

---

### Phase 5: Documentation and Justifications

<details>
<summary><strong>Tasks</strong></summary>

1. `.md` justifications for load and benchmark tests (not concurrent; one extra property check on an existing call).
2. READMEs of the three packages, `docs/features/lawful-basis-validation.md`, `docs/features/consent-management.md`, `docs/INVENTORY.md`, `changelog.d/1952-explicit-consent.added.md`.
3. Release build with 0 warnings; every flag meets its manifest target.

**Files (9), about 400 lines**.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
You are implementing Phase 5 of issue #1952: documentation and test justifications.

CONTEXT:
- Phases 1 to 4 are merged.

TASK:
Write the justifications and the documentation. At most 15 files and 1500 lines.

KEY RULES:
- Say plainly that Encina records what the application states and does not judge whether a form is explicit.
- No hand-typed coverage figures.

REFERENCE FILES:
- tests/Encina.IntegrationTests/Compliance/Consent/ConsentPipelineIntegrationTests.cs
- docs/features/lawful-basis-validation.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard | Relevance |
|----------|-----------|
| GDPR Art. 4(11), 7(1) | Consent definition; the controller must demonstrate it |
| GDPR Art. 9(2)(a) | Explicit consent for special categories |
| GDPR Art. 22(2)(c) | Explicit consent for solely automated decisions |
| GDPR Art. 49(1)(a) | Explicit consent derogation for transfers |
| SPEC-002 REQ-014, DEC-011 (a) | Persisted consent shape must be right before 1.0 |
| ADR-019, ADR-054 D4, ADR-062 | Event sourcing, tenant tags, error categories |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| Consent aggregate, events, projection | `src/Encina.Compliance.Consent/` | Carry the marker |
| `IConsentStatusProvider` | `src/Encina.Compliance.GDPR/Abstractions/` | Report explicit purposes |
| Lawful-basis behavior and subject extractor | `src/Encina.Compliance.LawfulBasis/Pipeline/` | Enforce the grounds |
| `SpecialCategoryCondition` | #1196 plan, not yet in `src/` | Art. 9(2)(a) declaration |
| Consent integration fixtures | `tests/Encina.IntegrationTests/Compliance/Consent/` | Marten round-trip |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Compliance.LawfulBasis` | `ComplianceLawfulBasis` 8350-8399 | This plan takes 8392-8393. `src/` uses up to 8386; plans #1196 and #815 claim ids up to 8391; no plan on `origin/main` or an open plan branch claims 8392 or higher. #4007 SC-4 moves the range to 50950-50999 |
| `Encina.Compliance.Consent` | `ComplianceConsent` 8200-8299 | No new ids |
| `Encina.Compliance.GDPR` | none | No new logging |

### Estimated File Count

| Category | Files | Notes |
|----------|:-----:|-------|
| New production | 4 | Expression, statement, ground enum, attribute |
| Edited production | 14 | Consent, GDPR, LawfulBasis |
| Tests | 18 | Unit, guard, contract, property, integration |
| Documentation, manifests, PublicAPI | 16 | Includes load and benchmark justifications |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT:
Encina, .NET 10 / C# 14, Railway Oriented Programming, pre-1.0 (breaking changes made completely). Consent is
event-sourced on Marten. Issue #1952 records explicit consent and enforces it for GDPR Art. 9(2)(a), 22(2)(c) and
49(1)(a).

IMPLEMENTATION OVERVIEW:
Phase 1 model, events, aggregate, projection. Phase 2 service; 2b unused option. Phase 3 GDPR contract, ground
attribute, errors. Phase 4 lawful-basis gate, telemetry and end-to-end test (after #4953). Phase 5 documentation.

KEY PATTERNS:
- Standard is the default everywhere; explicitness is only ever stated, never inferred.
- Fail closed on every gap; FailedPrecondition for a missing explicit consent (marker rule until #3420 lands).
- No subject id or EncinaError.Message in logs or tags.
- At most 15 files and 1500 lines per pull request; coverage targets never go down.

REFERENCE FILES:
- src/Encina.Compliance.Consent/Aggregates/ConsentAggregate.cs
- src/Encina.Compliance.GDPR/Abstractions/IConsentStatusProvider.cs
- src/Encina.Compliance.LawfulBasis/Pipeline/LawfulBasisValidationPipelineBehavior.cs
- docs/plans/special-category-conditions-implementation-plan-1196.md
- docs/plans/consent-channel-implementation-plan-1199.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ✅ | The cached consent read model carries the marker; a model without it reads as `Standard` |
| 2 | OpenTelemetry | ✅ | Ground and outcome on the consent-check counter and span, tenant tag when on |
| 3 | Structured Logging | ✅ | 8392-8393 |
| 4 | Health Checks | ❌ | No new dependency |
| 5 | Validation | ✅ | A blank method is rejected; the gate checks the declared ground |
| 6 | Resilience | ❌ | No external call |
| 7 | Distributed Locks | ❌ | Event stream concurrency already guards writes |
| 8 | Transactions | ❌ | One event append |
| 9 | Idempotency | ❌ | A repeated grant is already handled by the grant-on-existing path |
| 10 | Multi-Tenancy | ✅ | Consent streams are per tenant; isolation is tested |
| 11 | Module Isolation | ❌ | The marker adds no module scoping beyond the existing `ModuleId` |
| 12 | Audit Trail | ✅ | Events record the statement and its method |

---

## Prerequisites & Dependencies

| Item | State | Effect |
|------|-------|--------|
| #1920 consent bridge | Open | Blocks Phase 4 |
| #1196 Art. 9(2) conditions | Open, planned | Blocks the Art. 9(2)(a) part of Phase 4 |
| #3420 slice (`FailedPrecondition`) | Open, decided | Not blocking; marker rule of Design Choice 8 |
| #1197, #1199, #1255 | Open, planned | Same files; order the merges |
| #4953 (consent cache invalidation is discarded) | Open | **Blocks Phase 4.** When the removal fails, a withdrawn or downgraded consent stays cached for up to 5 minutes and the explicit check would pass on it. The #4953 fix must ensure the check cannot pass on that stale model; only logging the failure is not enough for this gate. Phases 1 to 3 do not wait. Order: #1920 and #4953, then Phase 4 |

---

## Next Steps

1. Maintainer answers Design Choices 2, 3, 4, 5, 6, 11 and 12 when work starts; record them in a `Maintainer Decisions` section.
2. Comment on #3420 to add `gdpr.explicit_consent_required` to its `FailedPrecondition` list.
3. Comment on #1351: the consent cache key also holds the subject id in clear, beyond the escaping it covers.
4. Brief Phase 1; Phases 1 to 3 do not wait for #1920, #1196 or #4953.

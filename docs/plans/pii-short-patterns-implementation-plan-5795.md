# Implementation Plan: How the short default sensitive field patterns match a field name (`Encina.Security.PII`)

> **Issue**: [#5795](https://github.com/dlrivada/Encina/issues/5795) (`[FEATURE]`, `needs-decision`; carved out of [#1834](https://github.com/dlrivada/Encina/issues/1834))
> **Type**: Feature (a decision about a documented rule, then the smallest change that implements it)
> **Complexity**: Low-Medium (three pull requests, PR-1 to PR-3, 0 new packages, at most 12 files per pull request)
> **Estimated Scope**: ~120 lines of production code + ~450 lines of tests + ~60 lines of documentation (the largest option, 2d, about 800 lines in all)
> **Prerequisites**: none for PR-1; PR-2 waits for the maintainer's answer to D1; PR-3 waits for D2; option (e) of D1 also needs the get-only and non-string pattern checks of [#1834](https://github.com/dlrivada/Encina/issues/1834) PR 1 on `main`

## Summary

`PIIMasker.IsSensitiveField` treats a JSON field name as sensitive when it contains a configured pattern, compared case-insensitively (`src/Encina.Security.PII/PIIMasker.cs:683-694`), and `PIIOptions.SensitiveFieldPatterns` documents exactly that ("supports partial matches, e.g. `ssn` matches `SSN`, `ssnNumber`, `customerSsn`", `PIIOptions.cs:196-197`; `docs/features/pii-masking.md:277`). A three-letter pattern can also match inside ordinary words: `BusinessName`, `ClassName` and `PassNumber` all contain `ssn`. Today that only over-redacts a member that has a setter. The #1834 work makes a get-only member, or a non-string member, that matches a pattern fail the whole response closed, so a false positive would then cost availability instead of one redacted field.

This plan decides nothing. It measures how often the substring rule and a word rule differ on the repository's own names, states the two Dilemmas (D1 the match rule, D2 consistency with the audit redactor) with the scenario in which each option wins and what it costs, gives a recommendation marked "recommended, not decided", and splits the work so that **every option of every pending Dilemma has a pull request ready**: PR-1 is the same for all of them (it moves the rule into one testable internal type and pins today's behavior), PR-2 and PR-3 each have one variant per option. `needs-decision` and the board gate stay for the maintainer. Scope is Spain and the EU (SPEC-002: a health or other special-category application is the use case that makes recall weigh more than availability).

**Provider category: none of the database, cache, transport or lock matrices apply.** The change is a string test on a JSON field name inside an existing masking engine (AGENTS.md section 5).

**Affected packages**: `Encina.Security.PII` (all options); `Encina.Security.Audit` only if D2 is option (i).

### What is in the code today (read on `origin/main` `5dce120bb`)

| Item | Location | State |
|---|---|---|
| Default patterns | `src/Encina.Security.PII/PIIOptions.cs:42-53` | `password`, `token`, `secret`, `apikey`, `api_key`, `creditcard`, `credit_card`, `ssn`, `socialSecurity`; only `ssn` has 4 characters or fewer |
| The rule | `src/Encina.Security.PII/PIIMasker.cs:683-694` | `private bool IsSensitiveField(string fieldName)`: `fieldName.Contains(pattern, StringComparison.OrdinalIgnoreCase)` over `_options.SensitiveFieldPatterns` |
| Callers of the rule | `PIIMasker.cs:385` (`ExpectAfterFieldPatterns`, the expected value of a decorated property whose name matches), `:636` (`MaskSensitiveFieldsInNode`, reached from `MaskViaPropertyMetadata` line 357, `MaskViaSensitiveFieldPatterns` line 556 and `MaskObjectViaJson` line 600) | One rule, three flows, all substring |
| Documented rule | `PIIOptions.cs:194-203`; `docs/features/pii-masking.md:270-277` | Substring, case-insensitive; the page already says `ssn` also matches `BusinessName` and `ClassName` |
| Audit sibling | `src/Encina.Security.Audit/DefaultSensitiveDataRedactor.cs:58-87` (27 defaults, including `key` and `pin`) and `:297-315` (`IsSensitiveField`: exact match, then substring) | Substring too; it only redacts, it never fails a response |
| Link between the two | `PIIOptions.cs:199-202` | "follows the same pattern as `OperationAuditOptions.GlobalSensitiveFields` for consistent sensitive field detection across the security pipeline" |
| Package references | `Encina.Security.PII.csproj` | `Encina.Security.PII` references `Encina.Security.Audit` (not the other way round) |

### Measured: substring against word match on the repository's own names

Method (reproducible, not guessed): a PowerShell file scan of every `*.cs` under `src/` and `tests/` (7,394 files, `obj` and `bin` excluded) collected every declared property name (`public` or `internal`, `{ get`, `{ init`, `{ set` or `=>` forms) and every record positional parameter name: 3,822 distinct names (names ending in `Tests`, `Benchmarks`, `Fixture` and `Collection` removed, because the first pass of the scan also captured class names). Each pattern of the two default lists was applied twice: by substring (today) and by word. The word rule is the one of the issue: a name is split at lower-to-upper transitions, at upper-run-to-capitalized-word transitions, at `_`, `-`, `.` and at letter-digit transitions; a pattern matches when its lower-cased form (separators removed) equals the concatenation of one or more consecutive lower-cased words. The script is kept at `artifacts/plans/5795-name-scan.ps1` of the author's worktree (git-ignored); run `pwsh -NoProfile -File artifacts/plans/5795-name-scan.ps1 -Root . -Out artifacts/plans/5795-name-scan.txt` from the repository root to reproduce it. Measured 2026-12-24.

| List | Pattern | Length | Names matched by substring | By word | Matched only by substring |
|---|---|---:|---:|---:|---|
| PII | `ssn` | 3 | 2 | 2 | none |
| PII | `password` | 8 | 6 | 6 | none |
| PII | `token` | 5 | 18 | 15 | `Tokens`, `TokenizeFormat`, `TokenizePrefix` |
| PII | `secret` | 6 | 17 | 12 | `SecretsActivitySource`, `SecretsCircuitBreakerState`, `SecretsDiagnostics`, `SecretsErrors`, `SecretsMetrics` |
| PII | `apikey` | 6 | 2 | 2 | none |
| PII | `creditcard` | 10 | 1 | 1 | none |
| PII | `api_key`, `credit_card`, `socialSecurity` | 7, 11, 14 | 0 | 0 | none |
| Audit | `key` | 3 | 80 | 64 | 16, among them `Keys`, `CacheKeys`, `Keyset*`, `AllowUnkeyedHash`, `RegisterXacmlXmlAsKeyed` |
| Audit | `pin` | 3 | 13 | 0 | all 13: `CleanupInterval`, `ColumnMappings`, `CurrentStepIndex`, `ExpirySweepInterval`, `FieldMappings`, `MinExpirySweepInterval`, `ModuleDatabaseMappings`, `ShippingCost`, `ShippingId`, `SourceColumnNullMapping`, `TableMappings`, `TableToEntityTypeMappings`, `TokenMappings` |
| Audit | `credential` | 10 | 2 | 1 | `Credentials` |
| Audit | `connectionstring` | 16 | 20 | 18 | `ReadConnectionStrings`, `ReplicaConnectionStrings` |
| Audit | `password`, `ssn`, `apikey`, `authorization`, `bearer`, `creditcard` | 3 to 13 | 1 to 6 | the same | none |

What the numbers say, and what they do not:

- **`ssn` has no false positive among the repository's property names**: the two names that contain it (`SSN`, `Ssn`) are the word. The issue's examples (`BusinessName`, `ClassName`, `PassNumber`) are not property names of the repository. Identifiers that contain `ssn` without being the word, from a second scan of all identifiers of `src/` and `tests/` (any identifier, not only properties): `className`, `ProcessNewMessageAsync`, `FailedToProcessNotification`, `UncommittedEventsSnapshot`, `GetTypeNamesSnapshot`, `IOptionsSnapshot`, `Service_AssessNonExistentBreach_ReturnsError`; a JSON key `className` or `EventsSnapshot` of an application would match by substring and not by word. The sample is small because the repository has few response DTOs; the false positives are measured on identifiers, not on a real application's DTOs.
- **The word rule loses names that are plausibly sensitive: plurals.** `Tokens`, `Keys`, `Credentials`, `ReadConnectionStrings` stop matching (`Secrets*` and `Tokenize*` are type or method style names). A word rule that does not handle a trailing plural `s` is a fail-open change for a field such as `refreshTokens`. This is the main cost of options (b) and (c) beyond the glued lowercase key.
- **No glued lowercase key** (`resettoken`, `customerssn`) exists among the 3,822 names, so the repository cannot show that cost; it is the scenario of the issue (an explicit `[JsonPropertyName("passwordhash")]`, a serializer policy that lower-cases).
- **The audit list has the large false-positive problem, not the PII list**: `pin` matches 13 names and none is a PIN, `key` matches 16 non-key names. The audit redactor only redacts (it never throws), so the cost there is unreadable audit values, not an outage.
- Of the defaults of `PIIOptions`, only `ssn` is 4 characters or fewer, so option (c) changes the behavior of exactly one default pattern.

### Measured: option (f) (same 3,822 names, 2026-12-24)

Rule measured (`artifacts/plans/5795-name-scan-f.ps1`): every occurrence of the pattern in the name is found case-insensitively; an occurrence is discarded only if it starts at a position that is not a word start (not index 0, not after `_`, `-` or `.`, not a letter-digit change, not a lower-to-upper change, not an upper-run-to-capitalized change) AND the characters after its first one include a lower-to-upper transition; a name matches when at least one occurrence is kept.

| List | Pattern | Matched by substring (today) | Kept by (f) | Discarded by (f) | Discarded names |
|---|---|---:|---:|---:|---|
| PII and Audit | `password`, `token`, `secret`, `apikey`, `creditcard`, `ssn` | 6, 18, 17, 2, 1, 2 | the same | 0 | none |
| Audit | `key`, `authorization`, `bearer`, `credential`, `connectionstring` | 80, 3, 1, 2, 20 | the same | 0 | none |
| Audit | `pin` | 13 | 9 | 4 | `CleanupInterval`, `CurrentStepIndex`, `ExpirySweepInterval`, `MinExpirySweepInterval` |

- **Nothing becomes visible among the PII patterns, and nothing among the audit patterns except four `pin` false positives** (all four are non-sensitive). This agrees with the orchestrator's own measurement on about 4,500 names (no `token`, `secret`, `credential` or `key` match exposed); the difference is only the sample size, and this sample has no property name that (f) discards for `ssn`, because none contains `ssn` mid-word. On the probe names for `ssn`: `className`, `ClassName`, `BusinessName`, `PassNumber` and `EventsSnapshot` are discarded; `customerssn`, `CustomerSsn`, `SSN` and `ssnNumber` stay matched.
- (f) keeps the other 9 `pin` names visible-as-redacted (`ColumnMappings`, `ShippingId`, `TokenMappings`...): it does not solve the audit `pin` problem, which stays a sibling issue under D2.

## Design Choices

Classes follow the decision register of #1834 (`artifacts/decisions/1834.md`, the rows on `ssn` and the match rule) as screened. Two Dilemmas are open (D1, D2); both stay with the maintainer and the plan holds for every option of both. Settled and Trivial rows below cite code or a rule and none of them rests on a pending Dilemma.

<details>
<summary><strong>1. D1: the match rule of a short default pattern</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **(a) Keep substring for every pattern** | Wins when a leak costs more than an availability loss (a health or other special-category application, SPEC-002): all-lowercase or glued keys such as `resettoken`, `customerssn` or `[JsonPropertyName("passwordhash")]` keep matching; no recall change at all; documented rule unchanged; smallest change (documentation and tests only) | Loses in applications with many computed or non-string members: once #1834 fails get-only and non-string pattern members closed, a get-only `BusinessName` or `ClassName` fails the response. Measured in this repository: no property name triggers it for `ssn` |
| **(b) Word match for every pattern** | Wins when keys follow camel, Pascal or snake case and false positives dominate; removes the whole class of in-word matches (`pin` aside, which is the audit list) | Glued lowercase keys (`resettoken`) and plural forms (`Tokens`, 3 of 18 token names) stop matching: a fail-open change that needs the maintainer's explicit acceptance (AGENTS.md section 3; SPEC-002 DEC-006); needs a documented splitting rule and a plural decision |
| **(c) Word match only for patterns of 4 characters or fewer, substring for the rest** | Wins when the measured problem is the short pattern and recall of the long ones must stay: affects only `ssn` among the defaults (`password`, `token`, `secret`... keep substring, so `Tokens` still matches) | Loses on a glued `customerssn` (fail-open for that one pattern) and needs a documented length threshold, which also applies to every short pattern an application adds with `AddSensitiveFieldPattern` |
| **(d) Keep substring and let the application exempt a member or a pattern (a new option, for example an exemption list), logged** | Wins when each application knows its own false positives: no recall loss by default, the application owns the exception | A public API (`PIIOptions`, PublicAPI lines), a per-application configuration to maintain, and SPEC-002 DEC-006 requires the opt-out to be explicit and logged (a new EventId in the package range 8010-8029) |
| **(e) Keep substring but do not fail closed for a member that matches only by pattern and cannot be redacted** | Wins on availability: a computed `ClassName` never breaks a response | Contradicts the Expected Behavior of #1834 (a sensitive-named value is masked or the operation fails closed) and the fail-closed rule; a get-only `ResetToken` would be returned in clear. Recorded here only to be rejected or accepted by the maintainer |
| **(f) Substring, but discard an occurrence only when it starts in the middle of a word AND its span contains a lower-to-upper transition** (an occurrence that starts at a word start, or that crosses no uppercase letter, still matches; a name matches when any occurrence is kept) | Wins when keys are camel, Pascal or snake case and the false positives are the ones that straddle a word boundary (`className`, `BusinessName`, `PassNumber`, `EventsSnapshot`): applies to every pattern with no length threshold, keeps `SSN`, `Ssn`, `CustomerSsn`, `ssnNumber`, glued lowercase `customerssn` and all-lowercase or all-uppercase keys (`resettoken`, `RESETTOKEN`) hidden, and keeps plurals (`Tokens`, `Keys`, `Credentials`) hidden. Measured on this sample: it makes nothing visible among the PII patterns | A fail-open change for exactly one shape: a sensitive word glued after a lowercase prefix whose own span contains an uppercase letter, for example `mypassWord` (the occurrence `passW...` starts mid-word and crosses `W`) would become visible; none exists in the sample. The rule is harder to document than (c) and needs the exact definition of "word start" (lower-to-upper, upper-run-to-capitalized, `_`, `-`, `.`, letter-digit); under D2 (i) the audit `pin` list keeps 9 of its 13 false positives (`ColumnMappings`, `ShippingId`, `TokenMappings`...) because they straddle no uppercase letter |

### Chosen Option: **(c) Word match for patterns of 4 characters or fewer** (recommended, not decided; pending the maintainer). The orchestrator recommends **(f)** instead, as the orchestrator's recommendation, not the maintainer's decision: it has no length threshold and no plural or glued-key recall loss in the measured sample

### Rationale

- Option (f) was added at the orchestrator's request and measured with the same script family (`artifacts/plans/5795-name-scan-f.ps1`, 2026-12-24, same 3,822 names): kept and discarded counts per pattern are in "Measured: option (f)" above. Probe names for `ssn`: `className`, `ClassName`, `BusinessName`, `PassNumber` and `EventsSnapshot` are discarded (no longer match); `customerssn`, `CustomerSsn`, `SSN` and `ssnNumber` stay matched.
- The data does not show a false positive of `ssn` in this repository, so no option is forced by evidence; the choice is about which risk the maintainer accepts. (c) removes the one structural weakness of the substring rule (a 3-letter pattern inside common words, and across word boundaries such as `EventsSnapshot`) with the smallest recall cost: one default pattern, and only glued lowercase forms. (a) is the right choice if the priority is zero recall loss and the maintainer accepts that #1834 makes a get-only `ClassName` fail. (b) costs plural recall (`Tokens`) with little benefit, because the long patterns almost never match inside a word (`Tokenize*`, `Secrets*` are the only cases measured). (e) is recommended against: it contradicts a settled fail-closed rule.
- If (c) is chosen, the recall invariant is a test, not a hope: every default pattern must keep matching its own camel, Pascal, snake and upper-case renderings (`ssn`, `Ssn`, `SSN`, `customer_ssn`, `customerSsn`, `SSNNumber`), and the glued lowercase loss is documented in `PIIOptions.SensitiveFieldPatterns` and in `docs/features/pii-masking.md`. Whether a trailing plural `s` also counts as the word (so `SSNs` matches) is a sub-decision of the PR-2 brief: recommended yes, because a plural is the commonest in-word miss measured above.
- If the maintainer picks (a) or (e), PR-2 shrinks to documentation (a) or to a check in `PIIMasker.cs` (e, after #1834); (d) is the largest variant (about 800 lines). No option needs a change to PR-1.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. D2: consistency with the audit redactor</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **(i) Change both together** (scope grows to `Encina.Security.Audit`; matters only if D1 is (b), (c) or (f)) | Wins when "consistent sensitive field detection across the security pipeline" (`PIIOptions.cs:199-202`) is a requirement: one key never redacted by one package and shown by the other. The audit list has the bigger measured problem: `pin` matches 13 names and none is a PIN; a word rule would remove all 13 | A larger pull request and a public or shared type (the PII package references the audit package, so the shared rule lives in `Encina.Security.Audit`); `key`, `credential` and `connectionstring` lose plural forms (`Keys`, `Credentials`) in an audit trail whose purpose is not to leak secrets; the audit redactor has its own 27-pattern list and tests (`DefaultSensitiveDataRedactorTests.cs`) |
| **(ii) Change only PII** | Wins when the fail-closed masking is where the false positive costs availability and the audit redactor only over-redacts (no outage): the smallest scope that answers the issue; the divergence is documented in the options XML doc and the page | The two packages disagree on the same key (`ClassName`: audited as `[REDACTED]`, returned by the PII masker) until a later change; the sentence of `PIIOptions.cs:199-202` has to be corrected; audit's `pin` problem stays open (recorded in a sibling issue) |
| **(iii) Leave audit as it is** | Wins when the maintainer wants the audit redactor frozen (it may feed an evidential trail where over-redaction is the safe side) | Same disagreement as (ii) with no follow-up promised; the doc sentence still has to change |

### Chosen Option: **(ii) Change only PII, document the divergence, open a sibling issue for the audit `pin` and `key` false positives** (recommended, not decided; pending the maintainer)

### Rationale

- D2 depends on D1: with (a), (d) or (e) the PII rule stays substring and there is nothing to be consistent with, so D2 reduces to the correction of the XML doc sentence (the same text edit as (ii) and (iii)). With (b), (c) or (f), (ii) is recommended because the failure that motivates the issue (a get-only or non-string member failing the response) exists only in the masker, while the redactor can only over-redact; and because the audit list's problem (`pin`, `key`) is larger than the PII one and deserves its own measured issue instead of riding on a decision about `ssn`.
- If the maintainer picks (i), PR-3 is its pull request (the audit redactor adopts the rule; where the shared matcher lives, a public static type in `Encina.Security.Audit` that `Encina.Security.PII` calls or one copy per package with a shared test table, is decided in that brief, recommended: one type in `Encina.Security.Audit`). The sentence of `PIIOptions.cs:199-202` then stays true.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Where the rule lives and how it is tested</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Move the rule into one `internal static` type, `SensitiveFieldMatcher`, called by `PIIMasker`** | The rule under decision becomes a pure function testable by a table of names (AGENTS.md section 9: tests execute the real code); every option of D1 changes only this file; `PIIMasker.cs` loses lines instead of gaining them | One new internal file and a manifest entry |
| **B) Edit the private `IsSensitiveField` in place** | No new file | The rule stays reachable only through the masker's three flows; each option adds branches to `PIIMasker.cs`, whose guard flag has a margin of 0.78 points over its target of 20 (manifest justification, measured 20.78) |
| **C) A public matcher abstraction** | Applications could replace the rule | A public API for a decision not asked for; contradicts "pay for what you use" and AGENTS.md section 3 (no compatibility layers) |

### Chosen Option: **A) `SensitiveFieldMatcher` (internal)**

### Rationale

- The rule is a private instance method with one input and one output (`PIIMasker.cs:683-694`), so extracting it changes no behavior and is valid for every option of D1 and D2. It is the precondition for the red tests of PR-2.

**Class:** Trivial
**Settled by:** `PIIMasker.cs:683-694` (a private method of three flows, no state besides `_options.SensitiveFieldPatterns`); AGENTS.md section 9 ("Tests MUST execute real package code") and the coverage-manifest justification of `PIIMasker.cs` (guard measured 20.78 against a target of 20)
**Verified:** adversarial-reviewer pending

</details>

<details>
<summary><strong>4. The direction of any change: recall comes before precision</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A change that makes a pattern match less must show that no value that was redacted becomes visible by mistake, or have the maintainer accept it explicitly** | Fail closed: the rule of AGENTS.md section 3 and SPEC-002 DEC-006 (a); the recall invariant test is the evidence | Needs the invariant test and the documented glued-key cost |
| **B) Precision first: reduce false positives and accept a documented recall loss without a decision** | Fewer failures | A silent fail-open change in a compliance gate; excluded by the rule |

### Chosen Option: **A**

### Rationale

- Whatever D1 and D2 decide, PR-2 and PR-3 carry the recall test (every default pattern keeps matching its camel, Pascal, snake and upper-case renderings) and name every rendering that stops matching in the docs. The test does not decide D1; it states what the chosen rule must keep.

**Class:** Settled
**Settled by:** AGENTS.md section 3 ("Compliance and security gates fail closed"); SPEC-002 DEC-006 (a) (`docs/specifications/SPEC-002-eu-regulatory-readiness.md`, decided 2026-09-24); `docs/features/pii-masking.md` (fail-closed sections)
**Verified:** adversarial-reviewer pending

</details>

<details>
<summary><strong>5. Split of the work into pull requests</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) PR-1 common to every option, PR-2 one variant per option of D1, PR-3 one variant per option of D2** | Work can start before the maintainer answers (PR-1 is useful for every answer); each pull request is under 15 files and 1500 lines; a pending Dilemma blocks only its own pull request | Variants of PR-2 and PR-3 are written down but only one is built |
| **B) One pull request after both decisions** | One review | Blocks every line of work on the maintainer; the largest variant (d plus i) exceeds the preferred size |

### Chosen Option: **A**

### Rationale

- AGENTS.md section 11 limits a worker's pull request to 15 files and 1500 lines; the largest variant here has 12 files and about 800 lines. PR-1 changes no behavior, so it can merge before D1 and D2 are answered.

**Class:** Settled
**Settled by:** AGENTS.md section 11 (a worker's issue is one pull request, at most 15 files and 1500 changed lines)
**Verified:** adversarial-reviewer pending

</details>

## Implementation Phases

Order: PR-1 first (no behavior change, every option); PR-2 after D1; PR-3 after D2 and only if D2 is (i) (with (ii) or (iii) its only edit, the correction of the XML doc sentence, rides in PR-2). All tests are written before the code they test: PR-1 tests are characterization tests that pass on the parent (they pin today's rule), PR-2 adds the cases that fail on the parent for the chosen option.

### Phase 1: One testable rule, today's behavior pinned (PR-1, every option)
<details>
<summary>Tasks</summary>

1. `src/Encina.Security.PII/Internal/SensitiveFieldMatcher.cs` (new, `internal static`): `IsSensitive(string fieldName, IEnumerable<string> patterns)` with the current rule, `fieldName.Contains(pattern, StringComparison.OrdinalIgnoreCase)`. `PIIMasker.cs`: `IsSensitiveField` calls it; the call sites at lines 385 and 636 stay.
2. Tests first, green on the parent: `tests/Encina.UnitTests/Security/PII/SensitiveFieldMatcherTests.cs` (new): a table of names with today's answer (matches: `SSN`, `ssnNumber`, `customerSsn`, `ssn_number`, `ApiKey`, `refresh_token`; matches only by accident today and pinned as such: `BusinessName`, `ClassName`, `PassNumber`, `EventsSnapshot`; does not match: `Name`, `Email`); `tests/Encina.UnitTests/Security/PII/PIIFieldPatternMatchTests.cs` (new): the same names through the real `PIIMasker` (`MaskObject` on a DTO with a setter: redacted).
3. `tests/Encina.PropertyTests/Security/PII/MaskingPropertyTests.cs`: the recall invariant (every default pattern matches its own lower, Pascal, camel, snake and upper renderings, with a generated prefix and suffix). `tests/Encina.GuardTests`: no new file (the type is internal and checks no parameter, see the coverage table).
4. `.github/coverage-manifest/Encina.Security.PII.json`: the entry of `Internal/SensitiveFieldMatcher.cs` and the refreshed measured numbers in the justification of `PIIMasker.cs` (targets unchanged).

</details>
<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina #5795, plan docs/plans/pii-short-patterns-implementation-plan-5795.md, Phase 1 (PR-1). The match rule of PIIMasker.IsSensitiveField is under a maintainer decision (D1, D2); this pull request must not change any behavior.
TASK: Move the substring rule into the internal static SensitiveFieldMatcher, call it from PIIMasker, and add characterization tests that pass on the parent commit.
KEY RULES: no behavior change (the same inputs give the same answers); tests execute the real masker and the real matcher; real Contains with StringComparison.OrdinalIgnoreCase; no PublicAPI line (internal); per-flag targets of the plan; PIIMasker.cs guard flag has a 0.78 point margin, measure it before and after; CRAP 10 or below on changed methods; never lower a manifest target.
REFERENCE FILES: src/Encina.Security.PII/PIIMasker.cs, src/Encina.Security.PII/PIIOptions.cs, tests/Encina.UnitTests/Security/PII/PIIMaskerFieldPatternPrecedenceTests.cs, tests/Encina.PropertyTests/Security/PII/MaskingPropertyTests.cs
```

</details>

### Phase 2: The outcome of D1 (PR-2, one variant, built after the maintainer decides)
<details>
<summary>Tasks</summary>

1. **If (a)**: no code. `src/Encina.Security.PII/PIIOptions.cs` XML doc and `docs/features/pii-masking.md` state that the rule is substring, name the in-word cases measured here (`BusinessName`, `ClassName`, `PassNumber`) and the application remedy (pick a longer pattern or a setter on the member); correct the sentence of `PIIOptions.cs:199-202` per D2. No changelog fragment (no user-visible behavior).
2. **If (b) or (c)**: red tests first in `SensitiveFieldMatcherTests.cs` and `PIIFieldPatternMatchTests.cs` (`BusinessName`, `ClassName`, `PassNumber` and `EventsSnapshot` no longer match `ssn`; `SSN`, `ssnNumber`, `customerSsn`, `customer_ssn`, `SSNNumber` still match; under (c) `Tokens` still matches `token` and `customerssn` stops matching `ssn`; a glued key and a plural `s` per the brief's sub-decision), failing on the parent by assertion. Then `SensitiveFieldMatcher.cs` gets the word rule (splitting as measured above, patterns compared with separators removed; (c) applies it to patterns of 4 characters or fewer, a documented constant); the recall property test of PR-1 must stay green. `PIIOptions.cs` XML doc and `docs/features/pii-masking.md` state the rule and the renderings that stop matching; `changelog.d/5795-pii-pattern-word-match.changed.md`.
3. **If (d)**: `PIIOptions.cs` gets an exemption (for example `AddSensitiveFieldExemption(string fieldName)` and `SensitiveFieldExemptions`, validated like `AddSensitiveFieldPattern`); `SensitiveFieldMatcher.cs` skips an exempt name; `PIILogMessages.cs` logs each use with an EventId of the package range 8010-8029 (verify the free id at briefing: 8025 to 8029 are free on `5dce120bb`, #1834 may take some); `PIIMasker.cs` passes the exemptions; `PublicAPI.Unshipped.txt` lines; unit, guard (null, empty, whitespace) and options tests; docs and `changelog.d/5795-pii-pattern-exemption.added.md`.
4. **If (e)**: after #1834 PR 1 is on `main`: `PIIMasker.cs` distinguishes a member that matched only by pattern and cannot be redacted (get-only, non-string) from a decorated one, and does not fail closed for it (it logs by code); red tests in a new `PIIPatternOnlyMatchTests.cs`; docs state the accepted leak; `changelog.d/5795-pii-pattern-only-match.changed.md`. This variant needs the maintainer's explicit acceptance of the fail-open cost in the issue before it is briefed.
5. **If (f)**: red tests first in `SensitiveFieldMatcherTests.cs` and `PIIFieldPatternMatchTests.cs` (`className`, `ClassName`, `BusinessName`, `PassNumber` and `EventsSnapshot` no longer match `ssn`; `SSN`, `Ssn`, `ssnNumber`, `customerSsn`, `CustomerSsn`, `customerssn`, `ssn_number`, `Tokens`, `resettoken` and `RESETTOKEN` still match; `mypassWord` stops matching `password` and the docs name it), failing on the parent by assertion. Then `SensitiveFieldMatcher.cs` gets the occurrence rule (loop over occurrences; word start and uppercase-crossing as defined in the measured section); the recall property test of PR-1 must stay green and gains a property: a pattern at a word start of a generated name always matches. `PIIOptions.cs` XML doc and `docs/features/pii-masking.md` state the rule and the one shape that stops matching; `changelog.d/5795-pii-pattern-word-boundary.changed.md`.
6. Every variant: manifest numbers refreshed, never lowered; the per-file targets of the table below measured per flag.

</details>
<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Encina #5795, plan docs/plans/pii-short-patterns-implementation-plan-5795.md, Phase 2 (PR-2). PR-1 is on main. The maintainer's answer to D1 is written in the issue: build ONLY that variant (a, b, c, d, e or f). If there is no answer, stop and report.
TASK: Implement the chosen match rule in SensitiveFieldMatcher (or the documentation only for (a)), red tests first.
KEY RULES: fail closed: no value redacted today may become visible except the renderings the maintainer accepted and the docs name; the recall property test must stay green; the failing tests must fail on the parent by assertion, not by compile error, and the PR body shows the command and the failing output; no EncinaError.Message or exception message in logs (error code or ForLogging()); a new EventId only inside 8010-8029; PublicAPI lines for every public symbol; guard tests only in tests/Encina.GuardTests; per-flag targets of the plan; CRAP 10 or below on changed methods; docs through docs-writer.
REFERENCE FILES: src/Encina.Security.PII/Internal/SensitiveFieldMatcher.cs, src/Encina.Security.PII/PIIOptions.cs, docs/features/pii-masking.md, docs/plans/pii-short-patterns-implementation-plan-5795.md
```

</details>

### Phase 3: The outcome of D2 (PR-3, only if (i))
<details>
<summary>Tasks</summary>

1. **If (i)** (and D1 is (b), (c) or (f)): red tests first in `tests/Encina.UnitTests/Security/Audit/DefaultSensitiveDataRedactorTests.cs` (`pin` no longer matches `ShippingId`, `TokenMappings`, `CurrentStepIndex`; `Pin`, `pin`, `userPin`, `user_pin` still match; `key` against `Keyset` and `CacheKeys` as the brief decides). `DefaultSensitiveDataRedactor.cs` adopts the shared rule (one type in `Encina.Security.Audit` that `Encina.Security.PII` calls, or a copy with the same table; recommended: one type), `PublicAPI.Unshipped.txt` if the type is public, guard tests for its parameters, `docs/features/audit-tracking.md` states the rule, `changelog.d/5795-audit-redactor-word-match.changed.md`.
2. **If (ii) or (iii)**: no PR-3. The XML doc sentence of `PIIOptions.cs:199-202` is corrected in PR-2 and the sibling issue for the audit `pin` and `key` false positives is opened by the orchestrator (an issue file is drafted by the worker of PR-2).

</details>
<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Encina #5795, plan docs/plans/pii-short-patterns-implementation-plan-5795.md, Phase 3 (PR-3). Only when the maintainer chose D2 option (i) and D1 option (b), (c) or (f); PR-2 is on main.
TASK: Make DefaultSensitiveDataRedactor use the same match rule as PIIMasker.
KEY RULES: the audit redactor only redacts and never throws; no value redacted today becomes visible except the renderings the maintainer accepted and the docs name; the 27 default patterns stay (only the match rule changes); the exact-match shortcut of IsSensitiveField stays; guard tests only in tests/Encina.GuardTests; targets of DefaultSensitiveDataRedactor.cs (unit 98, guard 87) never lowered; CRAP 10 or below on changed methods.
REFERENCE FILES: src/Encina.Security.Audit/DefaultSensitiveDataRedactor.cs, tests/Encina.UnitTests/Security/Audit/DefaultSensitiveDataRedactorTests.cs, tests/Encina.GuardTests/Security/Audit/DefaultSensitiveDataRedactorGuardTests.cs, src/Encina.Security.PII/Internal/SensitiveFieldMatcher.cs
```

</details>

## Research

### Relevant Standards & Specifications

| Standard | Relevance |
|---|---|
| SPEC-002 DEC-006 (a), REQ-019 | A compliance gate fails closed; the only opt-out is explicit and logged (option (d) of D1 and the weight of recall in D1) |
| GDPR Art. 5(1)(f), Art. 32 | Integrity and confidentiality: a field named like a credential must not be returned in clear; the rule that decides this is a security control |
| AGENTS.md sections 3, 7, 8, 9 | Fail closed; EventIds only inside a registered range; public API tracked; coverage per flag and CRAP |
| ADR-018 | The cross-cutting check below |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|---|---|---|
| `PIIMasker.IsSensitiveField` and its three flows | `src/Encina.Security.PII/PIIMasker.cs:383-385, 628-694` | The rule to extract; the flows stay |
| `PIIOptions.SensitiveFieldPatterns`, `AddSensitiveFieldPattern` | `src/Encina.Security.PII/PIIOptions.cs:42-53, 191-204` | Defaults and application patterns; validation exists |
| `DefaultSensitiveDataRedactor` | `src/Encina.Security.Audit/DefaultSensitiveDataRedactor.cs:58-87, 297-315` | The audit sibling (D2) |
| `PIILogMessages` | `src/Encina.Security.PII/Diagnostics/PIILogMessages.cs` | Ids 8010-8024 used; 8025-8029 free on `5dce120bb` (option (d) only) |
| Existing tests | `tests/Encina.UnitTests/Security/PII/PIIMaskerFieldPatternPrecedenceTests.cs`, `tests/Encina.UnitTests/Security/PII/PIIOptionsTests.cs`, `tests/Encina.UnitTests/Security/Audit/DefaultSensitiveDataRedactorTests.cs`, `tests/Encina.PropertyTests/Security/PII/MaskingPropertyTests.cs` | Extended, not rewritten |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Security.PII` | 8010-8029 (existing, unchanged) | Only option (d) of D1 adds a log message, inside this range (8025 to 8029 free); no new range is claimed and nothing is registered in the 10000+ zone; #4007 SC-1 moves the range later |

### Coverage targets

Current targets `Encina.Security.PII`: unit 85, guard 20, property 20

Manifest precedents: `PIIMasker.cs` (unit 90, guard 20, property 50), `Internal/PIIPropertyScanner.cs` (unit 95, property 70, no guard flag: internal type with no `ThrowIfNull`), `PIIOptions.cs` (unit 95, guard 50), `Encina.Security.Audit` `DefaultSensitiveDataRedactor.cs` (unit 98, guard 87). No target is lowered.

| File | unit | guard | property | Justification |
|---|---:|---:|---:|---|
| `src/Encina.Security.PII/Internal/SensitiveFieldMatcher.cs` (new, PR-1) | 100 | 0 | 70 | A pure function over a name and a pattern list: every branch is reached by the table of names; property runs the recall invariant over the default patterns (precedent `PIIPropertyScanner.cs`, unit 95, property 70); guard 0: internal static type that checks no argument (the masker passes JSON keys and the options' validated patterns), so there are no guard lines |
| `src/Encina.Security.PII/PIIMasker.cs` (PR-1, PR-2e) | 90 | 20 | 50 | Targets unchanged; PR-1 removes the rule's lines, so each flag is measured before and after, the guard margin is 0.78 points |
| `src/Encina.Security.PII/PIIOptions.cs` (PR-2a, 2b, 2c, 2f XML doc only; PR-2d new members) | 95 | 50 | 0 | Targets unchanged; under (d) the new exemption method has null, empty and whitespace guards covered by the new guard tests |
| `src/Encina.Security.PII/Diagnostics/PIILogMessages.cs` (PR-2d) | 0 | 0 | 0 | Source-generated delegates have no executable lines (manifest precedent: `defaultTests: []`) |
| `src/Encina.Security.Audit/DefaultSensitiveDataRedactor.cs` (PR-3) | 98 | 87 | 0 | Targets unchanged; the new rule is table-driven by the unit tests and its parameters are covered by the guard tests that exist |

The numbers for the new file are estimates against the precedents; PR-1 measures each flag first (per-flag report of AGENTS.md section 9, `dotnet run --file .github/scripts/coverage-report.cs`) and sets the manifest to the measured value when it is higher, never lower than the package floor.

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Production (`SensitiveFieldMatcher.cs`, `PIIMasker.cs`, `PIIOptions.cs`, `PIILogMessages.cs`, `DefaultSensitiveDataRedactor.cs`) | 5 | at most 4 in one pull request |
| Tests (unit, guard, property) | 6 | PR-1 to PR-3 |
| Manifest, PublicAPI, changelog fragments | 5 | PublicAPI only for (d) and (i) when public |
| Documentation | 2 | `docs/features/pii-masking.md`, `docs/features/audit-tracking.md` (PR-3 only) |

### Pull Request Split

New files: `src/Encina.Security.PII/Internal/SensitiveFieldMatcher.cs`, `tests/Encina.UnitTests/Security/PII/SensitiveFieldMatcherTests.cs`, `tests/Encina.UnitTests/Security/PII/PIIFieldPatternMatchTests.cs`, `tests/Encina.GuardTests/Security/PII/PIIOptionsExemptionGuardTests.cs`, `tests/Encina.UnitTests/Security/PII/PIIPatternOnlyMatchTests.cs`, `changelog.d/5795-pii-pattern-word-match.changed.md`, `changelog.d/5795-pii-pattern-exemption.added.md`, `changelog.d/5795-pii-pattern-only-match.changed.md`, `changelog.d/5795-pii-pattern-word-boundary.changed.md`, `changelog.d/5795-audit-redactor-word-match.changed.md`

New types: `SensitiveFieldMatcher`

Each row of PR-2 and PR-3 is an alternative; exactly one PR-2 row is built (the maintainer's answer to D1) and PR-3 only for D2 option (i).

| PR | Files | Lines |
|----|-------|-------|
| Plan | `docs/plans/pii-short-patterns-implementation-plan-5795.md` | 480 |
| PR-1 (every option) | `src/Encina.Security.PII/Internal/SensitiveFieldMatcher.cs`, `src/Encina.Security.PII/PIIMasker.cs`, `.github/coverage-manifest/Encina.Security.PII.json`, `tests/Encina.UnitTests/Security/PII/SensitiveFieldMatcherTests.cs`, `tests/Encina.UnitTests/Security/PII/PIIFieldPatternMatchTests.cs`, `tests/Encina.PropertyTests/Security/PII/MaskingPropertyTests.cs` | 380 |
| PR-2a (D1 = a) | `src/Encina.Security.PII/PIIOptions.cs`, `docs/features/pii-masking.md`, `tests/Encina.UnitTests/Security/PII/PIIFieldPatternMatchTests.cs` | 90 |
| PR-2b/2c (D1 = b or c) | `src/Encina.Security.PII/Internal/SensitiveFieldMatcher.cs`, `src/Encina.Security.PII/PIIOptions.cs`, `.github/coverage-manifest/Encina.Security.PII.json`, `tests/Encina.UnitTests/Security/PII/SensitiveFieldMatcherTests.cs`, `tests/Encina.UnitTests/Security/PII/PIIFieldPatternMatchTests.cs`, `tests/Encina.PropertyTests/Security/PII/MaskingPropertyTests.cs`, `docs/features/pii-masking.md`, `changelog.d/5795-pii-pattern-word-match.changed.md` | 460 |
| PR-2f (D1 = f) | `src/Encina.Security.PII/Internal/SensitiveFieldMatcher.cs`, `src/Encina.Security.PII/PIIOptions.cs`, `.github/coverage-manifest/Encina.Security.PII.json`, `tests/Encina.UnitTests/Security/PII/SensitiveFieldMatcherTests.cs`, `tests/Encina.UnitTests/Security/PII/PIIFieldPatternMatchTests.cs`, `tests/Encina.PropertyTests/Security/PII/MaskingPropertyTests.cs`, `docs/features/pii-masking.md`, `changelog.d/5795-pii-pattern-word-boundary.changed.md` | 480 |
| PR-2d (D1 = d) | `src/Encina.Security.PII/Internal/SensitiveFieldMatcher.cs`, `src/Encina.Security.PII/PIIOptions.cs`, `src/Encina.Security.PII/PIIMasker.cs`, `src/Encina.Security.PII/Diagnostics/PIILogMessages.cs`, `src/Encina.Security.PII/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Security.PII.json`, `tests/Encina.UnitTests/Security/PII/SensitiveFieldMatcherTests.cs`, `tests/Encina.UnitTests/Security/PII/PIIOptionsTests.cs`, `tests/Encina.UnitTests/Security/PII/PIIFieldPatternMatchTests.cs`, `tests/Encina.GuardTests/Security/PII/PIIOptionsExemptionGuardTests.cs`, `docs/features/pii-masking.md`, `changelog.d/5795-pii-pattern-exemption.added.md` | 800 |
| PR-2e (D1 = e; needs #1834 PR 1) | `src/Encina.Security.PII/PIIMasker.cs`, `.github/coverage-manifest/Encina.Security.PII.json`, `tests/Encina.UnitTests/Security/PII/PIIPatternOnlyMatchTests.cs`, `docs/features/pii-masking.md`, `changelog.d/5795-pii-pattern-only-match.changed.md` | 320 |
| PR-3 (D2 = i, needs D1 = b, c or f) | `src/Encina.Security.Audit/DefaultSensitiveDataRedactor.cs`, `src/Encina.Security.Audit/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Security.Audit.json`, `tests/Encina.UnitTests/Security/Audit/DefaultSensitiveDataRedactorTests.cs`, `tests/Encina.GuardTests/Security/Audit/DefaultSensitiveDataRedactorGuardTests.cs`, `src/Encina.Security.PII/PIIOptions.cs`, `docs/features/audit-tracking.md`, `changelog.d/5795-audit-redactor-word-match.changed.md` | 480 |

## Combined AI Agent Prompts

<details>
<summary>Combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina (pre-1.0, .NET 10, C# 14). Issue #5795: how the short default sensitive field patterns of Encina.Security.PII (today only ssn, 3 characters) match a JSON field name. Package src/Encina.Security.PII, and src/Encina.Security.Audit only if D2 is option (i). The maintainer has not decided D1 (substring kept, word match for all, word match for patterns of 4 characters or fewer, substring plus an exemption list, substring without failing closed, substring minus occurrences that start mid-word and cross an uppercase letter) nor D2 (consistency with the audit redactor): the plan recommends (c) (the orchestrator recommends (f)) and (ii), but nothing is decided; build only what the issue records as decided.
IMPLEMENTATION OVERVIEW: (1) PR-1: move PIIMasker.IsSensitiveField into the internal static SensitiveFieldMatcher, same substring rule, characterization and recall tests; (2) PR-2: the variant of the maintainer's D1 answer, red tests first; (3) PR-3: the audit redactor only for D2 (i).
KEY PATTERNS: fail closed (no redacted value becomes visible without the maintainer's acceptance and a documentation line); recall invariant tests; EncinaError.Message and exception messages never in logs; EventIds only in 8010-8029; public API tracked; guard tests only in tests/Encina.GuardTests; per-flag targets of the plan never lowered; CRAP 10 or below on changed methods; documentation through docs-writer, changelog fragments and PublicAPI lines through mechanical-fixer.
REFERENCE FILES: docs/plans/pii-short-patterns-implementation-plan-5795.md, src/Encina.Security.PII/PIIMasker.cs, src/Encina.Security.PII/PIIOptions.cs, src/Encina.Security.Audit/DefaultSensitiveDataRedactor.cs, docs/features/pii-masking.md
```

</details>

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | A string test on a key; no cacheable read |
| 2 | OpenTelemetry | ❌ | The match runs inside the already traced masking operation (`PIIDiagnostics`); no new span or counter |
| 3 | Structured Logging | ❌ | No new log, except option (d) of D1: one message per use of an exemption, EventId inside 8010-8029 (DEC-006: an opt-out is logged) |
| 4 | Health Checks | ❌ | No dependency to check |
| 5 | Validation | ❌ | The pattern and the exemption strings are validated by `AddSensitiveFieldPattern` and, under (d), by its sibling method |
| 6 | Resilience | ❌ | No external call |
| 7 | Distributed Locks | ❌ | No shared state |
| 8 | Transactions | ❌ | No persistence |
| 9 | Idempotency | ❌ | No message handling; the rule is a pure function |
| 10 | Multi-Tenancy | ❌ | No tenant data |
| 11 | Module Isolation | ❌ | No module scoping |
| 12 | Audit Trail | ✅ | The audit redactor shares the rule; decided under D2 (PR-3 only for option (i)) |

## Prerequisites & Dependencies

| Prerequisite | State | Effect |
|---|---|---|
| Maintainer answer to D1 | Pending (`needs-decision`) | Blocks PR-2 only; PR-1 does not wait |
| Maintainer answer to D2 | Pending | Blocks PR-3 only; with D1 = (a), (d) or (e) D2 reduces to the XML doc sentence |
| [#1834](https://github.com/dlrivada/Encina/issues/1834) PR 1 (the get-only and non-string pattern checks) | Open | The reason the decision matters; option (e) of D1 is written against it and waits for it. Files overlap in `PIIMasker.cs` and `docs/features/pii-masking.md`: each pull request re-reads the other's file list when briefed |
| #5625 / PR #5663 | Merged on `main` (the page already documents the substring rule, line 277) | The documented rule that any change amends |

### Risks

| Risk | Mitigation |
|------|------------|
| A word rule silently stops redacting a plural or glued key (`Tokens`, `customerssn`) | The recall property test, the plural sub-decision of PR-2, and the documented list of renderings that stop matching; the maintainer accepts them in the answer to D1 |
| PR-1 lowers the guard flag of `PIIMasker.cs` (margin 0.78 points over 20) | The flag is measured before and after; a guard test of the real masker is added if it dips; the target is never lowered |
| The sample is small (3,822 names, few response DTOs), so the measured false positives understate a real application | The plan states it; the exemption list of option (d) and the recall invariant of the chosen option are the answers to a case the repository cannot show |
| The audit `pin` and `key` false positives are forgotten under D2 (ii) or (iii) | The worker of PR-2 writes the sibling issue file; the orchestrator opens it |

## Next Steps

1. The maintainer answers D1 and D2 on #5795 (the issue keeps `needs-decision` and the board gate until then); the answers are recorded under `## Maintainer Decisions` and the issue is re-sized if the answer is (d) or (i).
2. Brief PR-1 now (no decision needed). Brief PR-2 with the one variant chosen; brief PR-3 only for D2 option (i).
3. The orchestrator opens the sibling issue for the audit redactor's `pin` and `key` false positives when D2 is (ii) or (iii).

## Maintainer Decisions

Pending: D1 (the match rule) and D2 (consistency with the audit redactor). The recommendations are marked "recommended, not decided" above; no option is chosen until a dated, numbered entry is added here by the maintainer's answer on #5795.

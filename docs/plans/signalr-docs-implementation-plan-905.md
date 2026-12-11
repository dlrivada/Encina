<!-- markdownlint-disable MD024 MD033 -->
<!-- The plan format requires collapsible details blocks and repeated headings inside them. -->

# Implementation Plan: Documentation for Real-time Notifications (SignalR)

> **Issue**: [#905](https://github.com/dlrivada/Encina/issues/905)
> **Type**: Feature (labels: `documentation`, `enhancement`, `area-realtime`, `needs-decision`)
> **Milestone**: v0.21.0 — Documentation
> **Complexity**: Low (documentation only, 2 pull requests, no production code)

**Today** (`origin/main` 04ff8106a): `src/Encina.SignalR` has no `README.md` and `docs/features/signalr.md` does not exist. The root `README.md` section "Real-time Notifications (SignalR)" uses an attribute form that does not compile (#3380). A broadcast reaches nobody because the broadcaster sends through `IHubContext<Hub>` (#3371).

**Boundary with the #194 plan** (`signalr-package-implementation-plan-194.md`, Phase 4). That phase writes the same two files, plus end-to-end tests, manifest integration targets and the ROADMAP and INVENTORY corrections. Under choice 1 (recommended) the split is:

| Content | Owner |
| --- | --- |
| `src/Encina.SignalR/README.md`, `docs/features/signalr.md` (first version), the feature index entry, the root README link | #905 |
| Targeting, delivery and wire format sections for today's attribute | #905, PR 2, after #3371 |
| Scale-out section | #905, PR 2, with the answer to #3377 |
| Chat example, targeted sends, push result, client error contract (sections added to the page when those phases land) | #194 |
| End-to-end tests, integration targets, ROADMAP and INVENTORY | #194 |

---

## Summary

Write the package README and one how-to page for `Encina.SignalR`: setup, declarative broadcasting, targets, inbound hub calls with their allow-list, wire format, scale-out and error handling, with every limit linked to its issue.

**Scope**: about 400 lines of Markdown across two pull requests, plus the page's examples as one compiled source file in `tests/Encina.UnitTests`. **Affected packages**: `Encina.SignalR` (documentation only, no change under `src/` besides its README). **Provider category**: none; how SignalR is classified in `AGENTS.md` section 5 is open in #3379.

---

## Design Choices

<details>
<summary><strong>1. Who writes the SignalR page and README (D1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Close this issue into #194 Phase 4** | Wins when #3377 is answered soon: the page ships with the code it documents | A shipped package keeps no README while #194 is blocked |
| **B) Keep this issue for the page and README; remove that step from #194 Phase 4** | Wins when #3377 or #194 slips and the shipped package needs a README for 1.0 | The page is edited again by each #194 phase |
| **C) Document current behaviour only now, and let #194 Phase 4 extend it** | Wins when users meet the package before the delivery fixes land | Delivery sections written now contradict the review advice to write after #3371 |

### Chosen Option: **B** (recommended, pending the maintainer)

### Rationale

The #194 feature is blocked by #3377 (`needs-decision`), while the package already ships without a README. Under A this plan is dropped and #905 is closed; under C only PR 1 runs here, and the delivery sections, the wire format and the "Scaling guidance included" criterion move to the Phase 4 of #194 (step 7 of Phase 1 writes them there).

Class: Dilemma

</details>

<details>
<summary><strong>2. One how-to page and one package README</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) One how-to page in `docs/features`, explanation kept to links, plus a short package README** | One place to maintain; matches the other feature pages | The page links out for design reasoning |
| **B) Separate how-to, reference and explanation pages** | Each page stays small | The package is too small to fill three pages |

### Chosen Option: **A**

### Rationale

The encina-docs skill requires one Diátaxis quadrant per page, and `AGENTS.md` section 8 requires a README for each satellite package. The skill puts how-to guides under `docs/guides/`; the path `docs/features/signalr.md` is kept because #905 and the #194 plan name it, and `docs/features/` is where the other feature pages live.

Class: Trivial
Settled by: `AGENTS.md` section 8 (package README) and section 12 (encina-docs skill); #905

</details>

<details>
<summary><strong>3. Targeting, delivery and wire format are written after #3371</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Write those sections after #3371 is merged and a frame is seen arriving** | The text describes real behaviour | PR 2 waits |
| **B) Write them now from the code** | One pull request | Describes a delivery that does not happen |

### Chosen Option: **A**

### Rationale

The review of 2026-11-09 recorded on #905 states that the wire format cannot be documented until a frame is delivered, and the body says the same.

Class: Settled
Settled by: #905 (body and comments of 2026-11-09); #3371

</details>

<details>
<summary><strong>4. The scale-out text follows the answer to #3377</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Until #3377 is answered, state only that a broadcast reaches the connections of the local node; add guidance with the answer** | No recommendation is invented | "Scaling guidance included" waits for the answer |
| **B) Recommend a backplane now** | The criterion is met earlier | Decides #3377 inside a documentation change |

### Chosen Option: **A**

### Rationale

The body of #905 says the scale-out content follows the maintainer's answer to #3377 and is not decided here.

Class: Settled
Settled by: #905 (Alternatives Considered, item 3); #3377

</details>

<details>
<summary><strong>5. Every sample compiles and declares its audience</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) `[BroadcastToSignalR(Method = "...")]` with explicit targets; broadcast to all only through `AllowBroadcastToAll<T>()`** | Compiles; fails closed | Slightly longer samples |
| **B) The positional form or a sample without targets** | Shorter | Does not compile, or shows the refused and formerly leaking shape |

### Chosen Option: **A**

### Rationale

The attribute has only a parameterless constructor (`src/Encina.SignalR/BroadcastToSignalRAttribute.cs`), and a notification with no target is refused unless registered.

Class: Settled
Settled by: #905; #3380 (the broken sample); `AGENTS.md` section 3 (gates fail closed)

</details>

---

## Implementation Phases

### Phase 1: README and first page (PR 1, 7 files). Blocked by choice 1

<details>
<summary>Tasks</summary>

1. New `src/Encina.SignalR/README.md`: what the package adds, installation, the three registrations (`AddSignalR()`, `AddEncinaSignalR()`, `AddSignalRBroadcasting()`), hub mapping, a link to the page, a "Current limits" list.
2. New `docs/features/signalr.md` (just-the-docs front matter, `title: "Real-time notifications with SignalR"`, `parent: "Features"`). Reader: a .NET developer who wants to push Encina notifications to browser clients. Sections: setup; declaring a broadcast; inbound calls (`EncinaHub` in `MediatorHub.cs`: `SendCommand`, `SendQuery`, `PublishNotification`, `AllowRequest`, `AllowNotification`, `allowAnonymous`); error handling as it is today (the `{ success, data / error }` envelope, `PublishNotification` ignoring a `Left`). The page does not call `error.message` safe to show to users (#3370). A sideways link to the ADR or the reference that explains each choice (encina-docs skill section 2). The page has two complete code examples, kept apart. (a) Server to client: a notification with `[BroadcastToSignalR(Method = "OrderUpdated", TargetUsers = "{CustomerId}")]`, published by server code and not added with `AllowNotification` or `AllowRequest`. (b) Client to server: the host registration and hub with `AllowNotification` for a different notification that has no `[BroadcastToSignalR]` attribute; the broadcaster sends nothing for a type without the attribute (`SignalRNotificationBroadcaster.cs`, `GetAttributeToBroadcast`). The page says why the two are never combined: `PublishNotification` builds the notification from client JSON (`MediatorHub.cs`), so an inbound type with a targeted broadcast would let a signed-in client push content to any user (no identity #3367, no per-type authorization #2404). The same holds for a command handler that copies a client-supplied recipient id into a targeted notification: the recipient comes from server data.
3. The "Current limits" table, on the page and in the README: delivery #3371, camelCase binding #3372, personal data #3373, placeholders #3374, double registration #3375, tenancy #3376, health check #3413, identity #3367, per-type authorization #2404, handler error and exception text sent to clients #3370, `ExcludeCaller` declared but never read #5051, `PublishNotification` ignoring a `Left` #194 (Phase 3 of its plan, under #3377), a missing or non-bool `ConditionalProperty` still broadcasting #5060. Check each issue's state and remove the rows that are closed. No sample or option table presents `ExcludeCaller` as working.
4. `docs/features/index.md`: a link to the page.
5. `README.md`: one link to the page in the SignalR section. The sample itself belongs to #3380.
6. `changelog.d/905-signalr-docs.added.md`.
7. `docs/plans/signalr-package-implementation-plan-194.md`: remove the README and page creation from Phase 4 and say that #194 adds sections to the page of #905. Update its ownership row "Documentation with chat example", the Phase 4 file count ("9 files"), the Phase 4 prompt and the combined prompt to match. Add to its Phase 3, under its choice 1 C (removal of the inbound dispatch), a pull request before the removal that deletes the content this plan documents for the inbound hub: `docs/features/signalr.md`, `src/Encina.SignalR/README.md` and `SignalRPageExamples.cs` (3 files; the inbound section, the client-to-server example and the limits rows that exist only for the hub). It is separate because the removal pull request of that plan already has 15 files, and it lands first so that the compiled example does not use deleted API.
8. Via the same worker: new `tests/Encina.UnitTests/SignalR/Documentation/SignalRPageExamples.cs` with the two examples of step 2 as compiled code (the project already references `Encina.SignalR` and `Microsoft.AspNetCore.App`); the page links to the file and its code blocks are copied from it. It adds no test method.
9. Verification (encina-docs skill section 5), from the repository root: `dotnet build tests/Encina.UnitTests`, `lychee --offline --config .github/lychee.toml 'docs/**/*.md' 'README.md'`, `npx --yes markdownlint-cli2 "docs/**/*.md" "#docs/INVENTORY.md"` and `dotnet run .github/scripts/cov-docs-render.cs -- --check-dangling --docs-root docs --scan-roots src --manifest-dir .github/coverage-manifest --src-root src`. Report any tool that is not installed and check relative links with `Test-Path`.

Under choice 1 C the same files are written, and step 7 changes Phase 4 of the #194 plan to say it extends the page and README instead of writing them. Step 7 also writes into the tasks and the prompt of that Phase 4 the whole of this plan's Phase 2: the targeting section (`TargetUsers` winning over `TargetGroups`, placeholders, a missing or non-bool `ConditionalProperty` still broadcasting, #5060, and `ExcludeCaller`, #5051), delivery and the wire format (written only from a delivered frame or the host test of #3371), the scale-out section matching #3377 with the criterion "Scaling guidance included", and the update of the limits table in page and README. If #194 is deferred (its choice 1 D), those tasks return to this plan as Phase 2.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina, .NET 10, pre-1.0. Encina.SignalR ships without a README or a docs page. The maintainer's answer to choice 1 of docs/plans/signalr-docs-implementation-plan-905.md must be B or C.
TASK: Write src/Encina.SignalR/README.md and docs/features/signalr.md as the plan lists, with the two named examples and the "Current limits" table, add the index and root README links and the changelog fragment; compile both examples in tests/Encina.UnitTests/SignalR/Documentation/SignalRPageExamples.cs and link it from the page; update the #194 plan as step 7 says (remove under B, "extend" plus the Phase 2 tasks under C; in both, the Phase 3 documentation pull request for removal of the inbound dispatch); run the verification of step 9.
KEY RULES: one how-to page (encina-docs skill); verify every identifier in src/; no targeting-delivery, wire format or scale-out sections yet; samples use Method = "..." with explicit targets; never allow inbound a type that carries [BroadcastToSignalR]; a targeted recipient never comes from client input; every limit names its issue, including #3370, #5051 and #5060; never present ExcludeCaller as working; do not call error.message safe to show; no hand-typed figures; no emojis.
REFERENCE FILES: src/Encina.SignalR/ServiceCollectionExtensions.cs; MediatorHub.cs; SignalROptions.cs; BroadcastToSignalRAttribute.cs; SignalRNotificationBroadcaster.cs; docs/features/database-resilience.md (front matter).
```

</details>

---

### Phase 2: Delivery, wire format and scale-out (PR 2, 3 files). Blocked by #3371 and #3377

<details>
<summary>Tasks</summary>

1. `docs/features/signalr.md`: add the targeting section (`TargetUsers`, `TargetGroups`, placeholders, `ConditionalProperty`). State that `TargetGroups` is ignored when `TargetUsers` is also set, and that a missing or non-bool `ConditionalProperty` broadcasts anyway (`SignalRNotificationBroadcaster.cs`, `ShouldBroadcast`; #5060, recheck the code and its state). Link #5051 for `ExcludeCaller` and do not document it as working unless #5051 is closed. Then group management as the code of the day offers it, the wire format (one JSON string argument, serialized with `SignalROptions.JsonSerializerOptions`; with the default serializer settings the property names are the declared ones, or the `[JsonPropertyName]` value, with no case conversion; confirm the delivered frame against #3371's host test), and the scale-out section that matches #3377. Drop the closed rows of the limits table.
2. `src/Encina.SignalR/README.md`: align the limits list.
3. If `ExcludeCaller` is still ignored, link #5051 (open); write no new issue.

The third file is a changelog fragment only if the section changes what a user does; otherwise 2 files.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Phase 1 merged; #3371 fixed with a real-host test; #3377 answered.
TASK: Add targeting, wire format and scale-out sections to docs/features/signalr.md and align the package README.
KEY RULES: write the wire format only from a delivered frame or from the host test of #3371; the scale-out text states the #3377 answer and nothing more; ExcludeCaller is #5051, never presented as working; state that TargetUsers wins over TargetGroups and that a missing or non-bool ConditionalProperty broadcasts.
REFERENCE FILES: src/Encina.SignalR/SignalRNotificationBroadcaster.cs; BroadcastToSignalRAttribute.cs; docs/features/signalr.md.
```

</details>

---

### Per-file, per-flag targets

No `.cs` file under `src/` is created or touched, so no coverage manifest changes; the only new `.cs` file holds the page's examples in `tests/Encina.UnitTests` and has no test method and no target. Verification: the build of that project, the link check and markdown lint of the encina-docs skill, and a `docs-reviewer` pass that checks each identifier against `src/`.

---

## Research

### Standards and specifications

| Source | Relevance |
| --- | --- |
| SPEC-000 DEC-009 | The package is in 1.0 scope unless the spec is amended |
| Diátaxis (encina-docs skill) | One quadrant per page |
| ASP.NET Core SignalR | `IHubContext<THub>`, users and groups, backplane |

### Existing Encina infrastructure to leverage

| Component | Location | Usage |
| --- | --- | --- |
| Package registrations | `src/Encina.SignalR/ServiceCollectionExtensions.cs` | Setup section |
| `EncinaHub`, allow-list | `src/Encina.SignalR/MediatorHub.cs`, `SignalROptions.cs` | Inbound calls section |
| Attribute and broadcaster | `BroadcastToSignalRAttribute.cs`, `SignalRNotificationBroadcaster.cs` | Declaration and delivery sections |
| Feature index | `docs/features/index.md` | Navigation entry |

### Event ID Allocation

| Package | Range | Notes |
| --- | --- | --- |
| none | none | Documentation only; no EventId is claimed |

### Estimated File Count

| Category | Files | Notes |
| --- | --- | --- |
| New documentation | 2 | README and page |
| Modified documentation | 3 | feature index, root README, #194 plan |
| Changelog | 1 | fragment |
| Compiled examples | 1 | `SignalRPageExamples.cs` in `tests/Encina.UnitTests` |
| Production code | 0 | |

---

## Combined AI Agent Prompts

<details>
<summary>Full combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina, .NET 10 / C# 14, pre-1.0. Encina.SignalR exists, has no README and no page. #905 documents it. Choice 1 decides whether this runs (B or C) or is folded into #194 (A).

IMPLEMENTATION OVERVIEW: PR 1: package README, how-to page (setup, declaration, inbound allow-list, errors, limits), its examples compiled in tests/Encina.UnitTests, index and README links, changelog fragment, #194 boundary edit. PR 2 (choice 1 B only): targeting, wire format and scale-out, after #3371 and #3377.

KEY PATTERNS: one quadrant per page; every identifier verified in src/; samples compile and declare their audience; limits link to issues; nothing is decided that #3377 owns.

REFERENCE FILES: src/Encina.SignalR/*.cs; docs/features/index.md; docs/plans/signalr-package-implementation-plan-194.md.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
| --- | --- | --- | --- |
| 1 | Caching | ❌ | Documentation only |
| 2 | OpenTelemetry | ❌ | Documentation only; push telemetry is #194 |
| 3 | Structured Logging | ❌ | Documentation only |
| 4 | Health Checks | ⏭️ | The unregistered check is #3413 and #3375; the page lists it as a limit |
| 5 | Validation | ⏭️ | camelCase binding is #3372; listed as a limit |
| 6 | Resilience | ❌ | Documentation only |
| 7 | Distributed Locks | ❌ | Documentation only |
| 8 | Transactions | ❌ | Documentation only |
| 9 | Idempotency | ❌ | Documentation only |
| 10 | Multi-Tenancy | ⏭️ | #3376 decides isolation; the page states the current limit |
| 11 | Module Isolation | ❌ | Documentation only |
| 12 | Audit Trail | ❌ | Documentation only |

---

## Prerequisites & Dependencies

- **PR 1**: the maintainer's answer to choice 1.
- **PR 2**: #3371 merged (open, `needs-decision`) and #3377 answered (open, `needs-decision`). Neither is planned here.
- **Advisable before**: #3380 (root README sample), #3372, #3373, #3374, #3375.
- **Overlap**: #194 Phase 4 writes the same files; the boundary table above governs it.

## Next Steps

1. Adversarial review of this plan.
2. The maintainer answers choice 1.
3. Brief PR 1 to `docs-writer`.

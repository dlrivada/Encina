# Implementation Plan: Finish the Code of Conduct

> **Issue**: [#96](https://github.com/dlrivada/Encina/issues/96)
> **Type**: Feature (community document)
> **Complexity**: Low (1 phase, 1 pull request)
> **Estimated Scope**: 2-3 files, under 30 changed lines; no code

---

## Summary

`CODE_OF_CONDUCT.md` already exists at the repository root, adapted from Contributor Covenant 3.0, with a four-step enforcement ladder and a scope covering all community spaces. `CONTRIBUTING.md` links it. Three things are left:

- `README.md` has no link to it (its `## Contributing` section links `CONTRIBUTING.md`, the contributor onboarding guide and "How Encina is built", but not the Code of Conduct).
- Reports go to "the project maintainer via GitHub" and private vulnerability reporting (enabled); there is no dedicated e-mail (choice 1).
- Line 55 is a stray `****` under `## Addressing and Repairing Harm`.

SPEC-000 AC-021 needs this issue closed, together with #95 and #97.

- **Affected packages**: none. **Provider category**: none.
- **Prerequisites**: the maintainer's answer to choice 1 before the contact wording changes. The README link and the `****` line do not depend on it.

---

## Design Choices

<details>
<summary><strong>1. Report channel</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A dedicated e-mail address, chosen and set up by the maintainer, written into "Reporting an Issue"** | Private reporting without a GitHub account; keeps conduct reports out of the security-advisory queue | An address to create and watch |
| **B) Keep the current GitHub channels** | Nothing to maintain | No channel without a GitHub account; private vulnerability reporting is built for security flaws, and a GitHub issue is public |

### Chosen Option: **A — Dedicated e-mail** (recommended, pending the maintainer)

### Rationale

- A wins when a report may come from outside GitHub or concerns someone who must not see it in a public thread. B wins while every community space is on GitHub and no one wants a mailbox to watch.
- No agent writes an address: the maintainer supplies it. Without an address, the report sentence stays as it is.
- **Class**: Dilemma.

</details>

<details>
<summary><strong>2. Template and version</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Keep the committed Contributor Covenant 3.0 text** | Current version; already published | The issue text says 2.1 |
| **B) Replace it with 2.1** | Literal reading of the issue | Moves to an older version and discards a maintainer commit |

### Chosen Option: **A — Keep 3.0**

### Rationale

- The maintainer moved the file to 3.0 on purpose, after the first version was added.
- **Class**: Settled
- **Settled by**: maintainer commit `e9ce49b2d` (2025-12-24, update to Contributor Covenant 3.0).

</details>

<details>
<summary><strong>3. Where the README link goes</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One sentence in the existing `## Contributing` section** | Next to the `CONTRIBUTING.md` link; no new heading | Less prominent |
| **B) A new `## Code of Conduct` section** | More visible | A heading for one line |

### Chosen Option: **A — In `## Contributing`**

### Rationale

- The section already collects the contributor links.
- **Class**: Trivial
- **Settled by**: the `## Contributing` section of `README.md` (line 557), which links the other contributor documents.

</details>

<details>
<summary><strong>4. How much of the covenant text changes</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Delete only the `****` line (and, under choice 1 option A, change the report sentence); keep the rest and the attribution** | The adaptation stays recognisable and the CC BY-SA attribution stays intact | Terms such as "Community Moderators" and "Community Managers" stay as in the committed text |
| **B) Rewrite the text for a single-maintainer project** | Reads closer to reality | Diverges from the template the issue asks for |

### Chosen Option: **A — Minimal edit**

### Rationale

- `****` renders as an empty or stray rule and carries no content.
- **Class**: Trivial
- **Settled by**: the issue's choice of Contributor Covenant and the file's `## Attribution` section (CC BY-SA 4.0).

</details>

---

## Implementation Phases

### Phase 1: Link, Cleanup and Contact

<details>
<summary><strong>Tasks</strong></summary>

One pull request, delegated to `docs-writer`:

1. `README.md`: in `## Contributing`, add one sentence linking `CODE_OF_CONDUCT.md`.
2. `CODE_OF_CONDUCT.md`: delete the `****` line and one of the blank lines around it. If the maintainer chose option A of choice 1 and supplied an address, replace the bold report sentence under `## Reporting an Issue` with that address, keeping private vulnerability reporting only for security matters.
3. `changelog.d/96-code-of-conduct.changed.md` (through `mechanical-fixer`): one bullet naming the link and, if it changed, the report channel.
4. Contact check, done by the maintainer: send a test report through the chosen channel and confirm it arrives. Record it in the pull request.
5. `CONTRIBUTING.md` needs no change: it says to report "through the channels described there".

Not needed: XML documentation, PublicAPI lines, package READMEs, `docs/features/`, ADR, release notes, `ROADMAP.md`; `docs/INVENTORY.md` only if it lists root documents. Verification: `git diff --stat` shows only these files, the README link resolves, and `Select-String -Path CODE_OF_CONDUCT.md -Pattern '^\*\*\*\*$'` returns nothing. No code changes, so there is no build, test or coverage change.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina issue #96, plan docs/plans/code-of-conduct-implementation-plan-96.md. CODE_OF_CONDUCT.md exists (Contributor Covenant 3.0) and CONTRIBUTING.md links it.
TASK: Add the README link, delete the stray **** line, and change the report sentence only if the maintainer supplied an address.
KEY RULES: never invent, guess or copy an e-mail address; keep the covenant text and attribution otherwise unchanged; English; changelog fragment, never CHANGELOG.md.
REFERENCE FILES: CODE_OF_CONDUCT.md, README.md, CONTRIBUTING.md, changelog.d/README.md
```

</details>

---

## Research

### Relevant Standards and Specifications

| Standard | Relevance |
|----------|-----------|
| Contributor Covenant 3.0 | Base text, CC BY-SA 4.0 |
| SPEC-000 REQ-021, AC-021 | #95, #96 and #97 must be closed |
| GitHub community profile | Already reports the code of conduct file as present |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| Code of Conduct | `CODE_OF_CONDUCT.md` | Edited |
| Contributing links | `README.md` `## Contributing`, `CONTRIBUTING.md` `## Code of Conduct` | Link added in README |
| Private vulnerability reporting | Repository setting, enabled | Current sensitive channel |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| none | none | No code, no log message |

### File Count Estimate

| Category | Count |
|----------|-------|
| Root documents | 2 |
| Changelog fragment | 1 |
| Code and tests | 0 |

No file under `src/` changes, so no per-file coverage target applies and no test is added.

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt</strong></summary>

```text
PROJECT CONTEXT: Encina, public repository. Issue #96 finishes the Code of Conduct.
IMPLEMENTATION OVERVIEW: README link, remove the stray **** line, report sentence only with a maintainer-supplied address, changelog fragment, maintainer tests the channel.
KEY PATTERNS: documentation only; docs-writer writes the pages, mechanical-fixer the fragment; choice 1 is recommended and pending the maintainer.
REFERENCE FILES: CODE_OF_CONDUCT.md, README.md, CONTRIBUTING.md, docs/specifications/SPEC-000-encina-1.0-baseline-and-release-scope.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Community document, no code |
| 2 | OpenTelemetry | ❌ | Community document, no code |
| 3 | Structured Logging | ❌ | Community document, no code |
| 4 | Health Checks | ❌ | Community document, no code |
| 5 | Validation | ❌ | Community document, no code |
| 6 | Resilience | ❌ | Community document, no code |
| 7 | Distributed Locks | ❌ | Community document, no code |
| 8 | Transactions | ❌ | Community document, no code |
| 9 | Idempotency | ❌ | Community document, no code |
| 10 | Multi-Tenancy | ❌ | Community document, no code |
| 11 | Module Isolation | ❌ | Community document, no code |
| 12 | Audit Trail | ❌ | Community document, no code |

---

## Next Steps

1. Commit the plan, open its PR and link it from #96.
2. When #96 is picked up, ask the maintainer about choice 1 (and the address, if option A) and record it in a `## Maintainer Decisions` section placed last.
3. One pull request, referencing `Fixes #96` once the channel is confirmed.

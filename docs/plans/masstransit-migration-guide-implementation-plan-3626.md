# Implementation Plan: How to migrate from MassTransit to Encina

> **Issue**: [#3626](https://github.com/dlrivada/Encina/issues/3626)
> **Type**: Feature (documentation)
> **Complexity**: Low (3 phases, 4 to 5 files, no production code)
> **Estimated Scope**: about 350-550 changed lines of Markdown, no tests

---

## Summary

Write one How-to page for a developer who runs an application on MassTransit and wants to move it to Encina: a mapping from each concept to the Encina type that exists today, the steps in an order that keeps the build green, and the capabilities that have no counterpart yet.

Facts read from the repository (`origin/main`, 2026-12-07):

- `docs/_config.yml` excludes `migrations/` from the Jekyll build. A page at the path the issue names (`docs/migrations/from-masstransit.md`) would never be published, although the issue asks for a page on the documentation site.
- The broker transports are publish-only: [#1609](https://github.com/dlrivada/Encina/issues/1609) is open (RabbitMQ, Kafka, NATS, Azure Service Bus and Amazon SQS have no subscription, consumption or dead-letter support). A MassTransit consumer on a broker therefore has no Encina replacement today.
- The sibling [#85](https://github.com/dlrivada/Encina/issues/85) plan places its MediatR guide in `docs/guides/` with a "How to" title.

**Affected packages**: none changed. Documented: `Encina`, `Encina.Messaging`, a database provider package, `Encina.RabbitMQ`, `Encina.AzureServiceBus`.

**Provider category**: documentation only. The page uses one database provider in its samples and states that the messaging patterns exist on the 10 database providers (`AGENTS.md` section 5).

**Size for the worker brief**: 5 files, about 500 lines. One pull request.

---

## Design Choices

<details>
<summary><strong>1. Page location and title</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `docs/guides/how-to-migrate-from-masstransit.md`** | Published; skill-defined home of how-to pages; next to the #85 guide | Differs from the path in the issue text |
| **B) `docs/migrations/from-masstransit.md` (issue text)** | Matches the issue | The folder is excluded from the site build, so the page is not published |

### Chosen Option: **A — `docs/guides/how-to-migrate-from-masstransit.md`**

### Rationale

The issue requires publication on the documentation site next to the MediatR guide. Only A publishes the page. The issue's own "Location `docs/migrations/`" entry is superseded by this fact.

**Class:** Settled
**Settled by:** `.claude/skills/encina-docs/SKILL.md` section 1 (how-to guides in `docs/guides/`, title "How to"); `docs/_config.yml` `exclude:` list (`migrations/`).

</details>

<details>
<summary><strong>2. When the guide is written, given that broker consumption does not exist (Dilemma D1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Write after #1609 ships consumption** | The guide covers a full move, consumers included | Waits for an unscheduled debt item |
| **B) Write now, state that broker consumers cannot move yet and link #1609** | Readers learn the producer side, handlers, outbox, sagas and the gap early | The page must be revised when #1609 lands; a reader may stop at the gap |

### Chosen Option: **A — Write after #1609** (recommended, pending the maintainer)

### Rationale

- A wins when the audience is a service that consumes from a broker, which is the normal MassTransit service.
- B wins when the reader needs to judge the library now, or moves a service that only publishes.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Which MassTransit version the "before" side targets (Dilemma D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Only constructs shared by the versions in use (consumers, publish, send, saga state machines, retry), with the compiled-against version stated** | Valid for readers on older and current versions | Version-specific features get a link only |
| **B) The latest MassTransit only** | Matches a new installation | Licence terms of the version must be verified before it is compiled |
| **C) The last version under the earlier open-source licence only** | Any reader can compile the samples | Readers on newer versions see differences |

### Chosen Option: **A — Shared constructs, version stated** (recommended, pending the maintainer)

### Rationale

- A wins when readers run mixed versions. B wins when the guide must track the current release. C wins when samples must build without any licence.
- The licence of each version is an external fact the worker verifies from its public sources; the plan asserts none. The answer should match the #85 plan's version choice and the verification choice of #262.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Coexistence and capabilities without a counterpart</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A "Not available in Encina today" table that links the open issue per row; no description of unshipped interoperability** | Honest and actionable | Needs the issue states re-checked when written |
| **B) Describe the planned interoperability of #262 as a coexistence path** | Offers a gradual route | Documents code that does not exist |

### Chosen Option: **A — Gap table with open issues**

### Rationale

Rows come from what `src/` lacks when the page is written: broker consumption and dead letter (#1609), a fluent state machine (#297), MassTransit wire interoperability (#262). The table states the gap and links the issue; it promises nothing.

**Class:** Settled
**Settled by:** `.claude/skills/encina-docs/SKILL.md` section 3 rules 3 and 7 and section 4 (no placeholder or "coming soon" content).

</details>

<details>
<summary><strong>5. Identifiers and samples</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Every Encina identifier copied from `src/` and every sample compiled in a scratch project outside the repository** | The page cannot show code that does not compile | More work per sample |
| **B) Samples written from memory and reviewed by reading** | Faster | Invented API |

### Chosen Option: **A — Copied and compiled**

### Rationale

The #85 plan uses the same rule for the same kind of page.

**Class:** Settled
**Settled by:** `.claude/skills/encina-docs/SKILL.md` section 3 rule 3; issue #3626 acceptance criteria ("Every identifier used exists in `src/`").

</details>

---

## Implementation Phases

### Phase 1: The guide

<details>
<summary>Tasks</summary>

1. Create `docs/guides/how-to-migrate-from-masstransit.md` with front matter `title: "How to migrate from MassTransit"`, `layout: default`, `parent: "Guides"`. The first sentence names the reader and what they get.
2. Prerequisites: Encina is pre-1.0; link `docs/tutorials/quickstart.md` for installing the packages.
3. Mapping table, each Encina identifier re-read from `src/`:
   - Consumer class to a request or notification handler (`IRequestHandler<,>`, `INotificationHandler<>`), dispatched by `IEncina.Send` and `IEncina.Publish`; handlers return `Either<EncinaError, T>`.
   - Consumer deduplication to `IIdempotentRequest` with `MessagingConfiguration.UseInbox` (`InboxPipelineBehavior<,>`).
   - Transactional outbox to `MessagingConfiguration.UseOutbox` and a database provider registration such as `AddEncinaEntityFrameworkCore<TDbContext>`.
   - Publish and send to a broker to `IRabbitMQMessagePublisher` (`AddEncinaRabbitMQ`) and `IAzureServiceBusMessagePublisher` (`AddEncinaAzureServiceBus`); read both interfaces and map only the members they declare. State how an outbox message reaches a broker only if the code shows it.
   - Saga and state machine to `SagaDefinition<TData>`, `SagaOrchestrator` and `MessagingConfiguration.UseSagas`; say that it is step orchestration with compensation, not a state machine.
   - Retry and error queue to `MessagingConfiguration.UseRecoverability` (`RecoverabilityOptions`) and `UseDeadLetterQueue` (`IDeadLetterStore`); state the difference from a broker error queue.
   - Delayed and recurring messages to `UseScheduling`.
   - Bus registration to `AddEncina(...)` plus the provider and transport registrations.
4. Ordered steps with a before-and-after sample each: register, handlers, errors as values, publishing through the outbox, idempotency, sagas, retries.
5. "Not available in Encina today" table (Design Choice 4), with each issue state checked with `gh api` on the day of writing.
6. "See also": the transport and messaging reference pages that exist, ADR-001, the MediatR guide only if it is already merged.
7. A Mermaid diagram of the outbox flow if it takes more than three steps to explain (skill section 2).

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT
Encina is a pre-1.0 .NET 10 library. Worktree: <worktree> (absolute paths only). Plan: docs/plans/masstransit-migration-guide-implementation-plan-3626.md. Check its Design Choices 2 and 3 against its Maintainer Decisions section before writing; do not start without it.

TASK
Create docs/guides/how-to-migrate-from-masstransit.md as in Phase 1 of the plan. Read first: src/Encina.Messaging/MessagingConfiguration.cs, the Inbox, Outbox, Sagas, Recoverability and DeadLetter folders of src/Encina.Messaging, the publisher interfaces and ServiceCollectionExtensions of src/Encina.RabbitMQ and src/Encina.AzureServiceBus, src/Encina/Abstractions.

KEY RULES
- One Diataxis quadrant (How-to); English only; no emojis; no hand-typed figures.
- Every Encina identifier copied from src/; compile every sample in a scratch project outside the repository.
- Claim nothing about MassTransit that its own public sources do not state; link them.
- Never present a bridge, shim or unshipped interoperability as a feature.
- Commit locally, never push.

REFERENCE FILES
.claude/skills/encina-docs/SKILL.md, docs/guides/how-to-write-a-pipeline-behavior.md, docs/architecture/adr/001-railway-oriented-programming.md
```

</details>

### Phase 2: Entry points and changelog

<details>
<summary>Tasks</summary>

1. `docs/guides/index.md`: one entry in the style of the existing lines.
2. `docs/index.md`: one link, so the page is reachable from the documentation index (issue acceptance criteria).
3. `docs/INVENTORY.md`: add the page only if the file lists guides.
4. `changelog.d/3626-masstransit-migration-guide.added.md`: one bullet.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT
Encina is a pre-1.0 .NET 10 library; the site is Jekyll with just-the-docs. Worktree: <worktree> (absolute paths only). Phase 1 created the guide.

TASK
Add the links of Phase 2 of docs/plans/masstransit-migration-guide-implementation-plan-3626.md and the changelog fragment.

KEY RULES
- One sentence and one link per entry point; copy no content.
- Never edit CHANGELOG.md; the fragment is written by mechanical-fixer.
- English only; commit locally, never push.

REFERENCE FILES
docs/guides/index.md, docs/index.md, docs/INVENTORY.md, changelog.d/README.md
```

</details>

### Phase 3: Verification and review

<details>
<summary>Tasks</summary>

1. Run the checks of the skill's section 5 (lychee offline, markdownlint-cli2, `cov-docs-render.cs --check-dangling`); when a tool is missing, report it and check relative links with `Test-Path`.
2. Compile the samples and paste the result in the pull request.
3. Run `docs-reviewer` on the page and fix its blockers and majors.
4. `dotnet run --file .github/scripts/changelog-fragments.cs -- --check`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT
Encina is a pre-1.0 .NET 10 library. Worktree: <worktree> (absolute paths only). Phases 1 and 2 are committed.

TASK
Run the verification of Phase 3 of docs/plans/masstransit-migration-guide-implementation-plan-3626.md and report the exact output of each command.

KEY RULES
- Do not skip a tool silently.
- No changes under src/; no PublicAPI, EventId or coverage-manifest edits.
- No AI attribution; never push.

REFERENCE FILES
.claude/skills/encina-docs/SKILL.md sections 5 and 6, .markdownlint.json, .github/lychee.toml
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard or specification | Relevance | Where it applies |
|---------------------------|-----------|------------------|
| Diátaxis | One quadrant per page | The whole page |
| [ADR-001](../architecture/adr/001-railway-oriented-programming.md) | Errors are values | Handler and call-site steps |
| Enterprise Integration Patterns (outbox, idempotent consumer, saga) | Common vocabulary between the two libraries | Mapping table |
| MassTransit public documentation | The "before" side | Samples and mapping |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `MessagingConfiguration` | `src/Encina.Messaging/MessagingConfiguration.cs` | The opt-in flags the guide enables |
| `InboxPipelineBehavior<,>`, `IIdempotentRequest` | `src/Encina.Messaging/Inbox/` | Consumer deduplication |
| `SagaDefinition<TData>`, `SagaOrchestrator` | `src/Encina.Messaging/` | Saga mapping |
| `AddEncinaRabbitMQ`, `AddEncinaAzureServiceBus` | `src/Encina.RabbitMQ/`, `src/Encina.AzureServiceBus/` | Producer side |
| `AddEncina` | `src/Encina/` | Handler registration |
| Guides index | `docs/guides/index.md` | Lists the new page |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| None | None | Documentation only: no `[LoggerMessage]`, nothing to register |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Guide | 1 | New |
| Index links | 2 | `docs/guides/index.md`, `docs/index.md` |
| Inventory | 0-1 | Only if it lists guides |
| Changelog fragment | 1 | The issue ticks it |

---

## Combined AI Agent Prompts

<details>
<summary>Combined prompt — all phases</summary>

```text
PROJECT CONTEXT
Encina is a pre-1.0 .NET 10 / C# 14 library with no backward compatibility and no compatibility layers. You are a docs-writer in the git worktree <worktree> (absolute paths only). Rules: AGENTS.md and .claude/skills/encina-docs/SKILL.md. Issue #3626. No production code.

IMPLEMENTATION OVERVIEW
1. Write docs/guides/how-to-migrate-from-masstransit.md (prerequisites, mapping, ordered steps, gap table, see also).
2. Link it from docs/guides/index.md and docs/index.md; add changelog.d/3626-masstransit-migration-guide.added.md.
3. Verify links, lint, samples; run docs-reviewer; commit locally.

KEY PATTERNS
- Handlers return Either<EncinaError, T>; messaging patterns are opt-in flags of MessagingConfiguration.
- Broker consumption does not exist until #1609 is closed; never write as if it did.
- Follow the maintainer's answers to Design Choices 2 and 3.

REFERENCE FILES
docs/plans/masstransit-migration-guide-implementation-plan-3626.md, src/Encina.Messaging/, src/Encina.RabbitMQ/, src/Encina.AzureServiceBus/, docs/guides/index.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Documentation only |
| 2 | OpenTelemetry | ❌ | Documentation only |
| 3 | Structured Logging | ❌ | Documentation only; no EventIds |
| 4 | Health Checks | ❌ | Documentation only |
| 5 | Validation | ❌ | Documentation only |
| 6 | Resilience | ❌ | Documentation only; retries appear in the mapping |
| 7 | Distributed Locks | ❌ | Documentation only |
| 8 | Transactions | ❌ | Documentation only; the outbox appears in the mapping |
| 9 | Idempotency | ❌ | Documentation only; the inbox appears in the mapping |
| 10 | Multi-Tenancy | ❌ | Documentation only |
| 11 | Module Isolation | ❌ | Documentation only |
| 12 | Audit Trail | ❌ | Documentation only |

---

## Prerequisites & Dependencies

- [#1609](https://github.com/dlrivada/Encina/issues/1609) (broker consumption): prerequisite under Design Choice 2 option A; linked as a gap under option B.
- [#85](https://github.com/dlrivada/Encina/issues/85) (MediatR guide): sibling; link it only after it is merged.
- #262 (MassTransit interoperability): separate feature; the guide does not depend on it.

---

## Next Steps

1. Link this plan from #3626.
2. When work starts, ask the maintainer about Design Choices 2 and 3 and record the answers.
3. Brief a `docs-writer` with the size above.

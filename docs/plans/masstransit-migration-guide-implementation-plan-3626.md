# Implementation Plan: How to migrate from MassTransit to Encina

> **Issue**: [#3626](https://github.com/dlrivada/Encina/issues/3626)
> **Type**: Feature (documentation)
> **Complexity**: Low (3 phases, 4 to 5 files, no production code)
> **Estimated Scope**: about 350-550 changed lines of Markdown, no tests

---

## Summary

Write one How-to page for a developer who runs an application on MassTransit and wants to move it to Encina: a mapping from each concept to the Encina type that exists today, the steps in an order that keeps the build green, and the capabilities that have no counterpart yet.

Facts read from the repository (`origin/main`, 2026-12-07):

- `docs/_config.yml` excludes `migrations/` from the Jekyll build. A page at the path the issue first named (`docs/migrations/from-masstransit.md`; the issue body was corrected on 2026-12-08 to `docs/guides/`) would never be published, although the issue asks for a page on the documentation site.
- Five broker transports are publish-only: [#1609](https://github.com/dlrivada/Encina/issues/1609) is open (RabbitMQ, Kafka, NATS, Azure Service Bus and Amazon SQS have no subscription, consumption or dead-letter support). `Encina.MQTT` and `Encina.Redis.PubSub` expose `SubscribeAsync`. A MassTransit consumer on one of the five therefore has no Encina replacement today.
- The outbox does not deliver to a broker. `OutboxProcessorBase` dispatches each stored message in process through `encina.Publish` (`src/Encina.Messaging/Outbox/OutboxProcessorBase.cs:183`), and no code outside the transport packages uses `IRabbitMQMessagePublisher` or `IAzureServiceBusMessagePublisher`. A built-in outbox-to-transport publisher is tracked by [#2385](https://github.com/dlrivada/Encina/issues/2385). This is the largest producer-side difference for a MassTransit user.
- `docs/messaging/transports.md` shows consume samples for APIs that do not exist (recorded in #1609): the guide neither copies nor links those samples.
- The sibling [#85](https://github.com/dlrivada/Encina/issues/85) plan places its MediatR guide in `docs/guides/` with a "How to" title.

**Affected packages**: none changed. Documented: `Encina`, `Encina.Messaging`, a database provider package and the transport packages that Design Choice 6 selects.

**Provider category**: documentation only. The page uses one database provider in its samples and states that the messaging patterns exist on the 10 database providers (`AGENTS.md` section 5).

**Size for the worker brief**: 5 files, about 500 lines. One pull request.

---

## Design Choices

<details>
<summary><strong>1. Page location and title</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `docs/guides/how-to-migrate-from-masstransit.md`** | Published; skill-defined home of how-to pages; next to the #85 guide | Matches the corrected body of the issue |
| **B) `docs/migrations/from-masstransit.md` (the original path of the issue)** | Matches the original issue text | The folder is excluded from the site build, so the page is not published |
| **C) Keep that path and remove `migrations/` from `exclude:`** | Matches the issue | Publishes the other pages of that folder unasked, and it is not the skill's home for how-to pages |

### Chosen Option: **A — `docs/guides/how-to-migrate-from-masstransit.md`**

### Rationale

The issue requires publication on the documentation site next to the MediatR guide. Only A publishes the page. The issue's original "Location `docs/migrations/`" entry was superseded by this fact and the body was corrected to `docs/guides/` on 2026-12-08.

**Class:** Settled
**Settled by:** `.claude/skills/encina-docs/SKILL.md` section 1 (how-to guides in `docs/guides/`, title "How to"); `docs/_config.yml` `exclude:` list (`migrations/`).

</details>

<details>
<summary><strong>2. When the guide is written, given that broker consumption does not exist (Dilemma D1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Write after #1609 ships consumption** | The guide covers a full move, consumers included | Waits for an unscheduled debt item |
| **B) Write now, state that consumers on the five broker transports cannot move yet and link #1609** | Readers learn handlers, direct publishing, in-process outbox, sagas and the gaps early | The page must be revised when #1609 and #2385 land; a reader may stop at the gaps |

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
- The licence of each version is an external fact the worker verifies from its public sources; the plan asserts none. The answer should be consistent with the version choice of the #85 plan and with Design Choice 5 of the #262 plan (verification against a real MassTransit endpoint), which is itself an open Dilemma.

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

Rows come from what `src/` lacks on the day the page is written. Candidates today: consumption and dead letter on five broker transports (#1609), outbox-to-transport delivery (#2385), a fluent state machine (#297), MassTransit wire interoperability (#262). A candidate that has shipped by then is mapped in the guide instead of listed. The table states the gap and links the issue; it promises nothing.

**Class:** Settled
**Settled by:** `.claude/skills/encina-docs/SKILL.md` section 3 rules 3 and 7 and section 4 (no placeholder or "coming soon" content).

</details>

<details>
<summary><strong>5. Identifiers and samples</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Short samples (a few lines each); every Encina identifier copied from `src/`; every sample compiled in a scratch project outside the repository before commit** | The page cannot show code that does not compile; no sample long enough to need a linked project | More work per sample |
| **B) Samples written from memory and reviewed by reading** | Faster | Invented API |

### Chosen Option: **A — Copied and compiled**

### Rationale

The skill sends examples longer than a few lines to a compiling project the page links to; the guide keeps every sample below that size, so no such project is added. The #85 plan compiles its samples the same way.

**Class:** Settled
**Settled by:** `.claude/skills/encina-docs/SKILL.md` section 3 rule 3; issue #3626 acceptance criteria ("Every identifier used exists in `src/`").

</details>

<details>
<summary><strong>6. Which transports and which database provider the page covers (Dilemma D3)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) RabbitMQ and Azure Service Bus samples, with a statement that names the other transports and links #1609; one database provider (EF Core on SQL Server) named, with a statement that the patterns exist on the 10 providers** | Short page; matches the two brokers the #262 issue targets | Amazon SQS and Kafka users get only the statement |
| **B) RabbitMQ, Azure Service Bus, Amazon SQS and Kafka, with the same database statement** | Covers the Encina publishers a MassTransit user is likely to move to | Longer page; more samples to compile and keep true |

### Chosen Option: **A — Two transports, rest stated** (recommended, pending the maintainer)

### Rationale

- A wins when readers use RabbitMQ or Azure Service Bus. B wins when Amazon SQS or Kafka estates are part of the audience.
- Both satisfy the skill (section 3 rule 5: cover the category or state what is covered and link the issue). Which transports MassTransit itself supports is an external fact to verify.

**Class:** Dilemma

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
   - Publish and send to a broker to the publisher of each transport that Design Choice 6 selects (`IRabbitMQMessagePublisher` with `AddEncinaRabbitMQ`, `IAzureServiceBusMessagePublisher` with `AddEncinaAzureServiceBus`, and under option B `IAmazonSQSMessagePublisher` with `AddEncinaAmazonSQS` and `IKafkaMessagePublisher` with `AddEncinaKafka`); read each interface and map only the members it declares.
   - Outbox delivery: state that the outbox processor publishes in process only, and show a notification handler that calls the transport publisher, returning its `Left` so the message is retried. If #2385 has shipped, map its publisher instead.
   - Consumer subscription and dead letter on a broker, following the D1 answer: under option A (written after #1609) map each selected transport's subscription and dead-letter contract as shipped; under option B state that it is not available and put it in the gap table.
   - Saga and state machine to `SagaDefinition.Create<TData>`, whose built definition runs on `ISagaRunner`, and to `SagaOrchestrator` and `MessagingConfiguration.UseSagas`; say that it is step orchestration with compensation, not a state machine.
   - Retry and error queue to `MessagingConfiguration.UseRecoverability` (`RecoverabilityOptions`) and `UseDeadLetterQueue` (`IDeadLetterStore`); state the difference from a broker error queue.
   - Delayed and recurring messages to `UseScheduling`.
   - Bus registration to `AddEncina(...)` plus the provider and transport registrations.
4. Ordered steps with a short before-and-after sample each: register, handlers, errors as values, publishing through the outbox and a handler that calls the transport publisher, idempotency, sagas, retries; under D1 option A also consumer subscription and dead letter.
   State at the top of the page which transports and which database provider the samples use (Design Choice 6), name the transports left out and link #1609.
   External facts to be verified from MassTransit's public sources, not asserted: consumers, saga state machines, its outbox, error queues, its transport list, versions and licence.
5. "Not available in Encina today" table (Design Choice 4), with each issue state checked with `gh api` on the day of writing.
6. "See also": the transport and messaging reference pages that exist, ADR-001, the MediatR guide only if it is already merged.
7. A Mermaid diagram of the outbox flow if it takes more than three steps to explain (skill section 2).

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT
Encina is a pre-1.0 .NET 10 library. Worktree: <worktree> (absolute paths only). Plan: docs/plans/masstransit-migration-guide-implementation-plan-3626.md. Read the maintainer's answers to Design Choices 2, 3 and 6 in its Maintainer Decisions section before writing; do not start without it. The outbox publishes in process only (OutboxProcessorBase), unless #2385 has shipped.

TASK
Create docs/guides/how-to-migrate-from-masstransit.md as in Phase 1 of the plan. Read first: src/Encina.Messaging/MessagingConfiguration.cs, the Inbox, Outbox, Sagas, Recoverability and DeadLetter folders of src/Encina.Messaging, the publisher interfaces and ServiceCollectionExtensions of each transport package Design Choice 6 selects, src/Encina/Abstractions.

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
| MassTransit public documentation | The "before" side. To be verified; nothing in this plan asserts it | Samples and mapping |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `MessagingConfiguration` | `src/Encina.Messaging/MessagingConfiguration.cs` | The opt-in flags the guide enables |
| `InboxPipelineBehavior<,>`, `IIdempotentRequest` | `src/Encina.Messaging/Inbox/` | Consumer deduplication |
| `SagaDefinition.Create<TData>`, `ISagaRunner`, `SagaOrchestrator` | `src/Encina.Messaging/Sagas/` | Saga mapping |
| `OutboxProcessorBase` | `src/Encina.Messaging/Outbox/OutboxProcessorBase.cs` | Shows that outbox delivery is in process |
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
- Follow the maintainer's answers to Design Choices 2, 3 and 6.
- Check #1609 and #2385 on the day of writing: map what has shipped (with D1 option A, broker subscription and dead letter of #1609); list the rest in the gap table; never write as if unshipped code existed.
- The outbox publishes in process; a handler calls the transport publisher until #2385 ships.

REFERENCE FILES
docs/plans/masstransit-migration-guide-implementation-plan-3626.md, src/Encina.Messaging/, the selected transport packages under src/, docs/guides/index.md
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
- [#2385](https://github.com/dlrivada/Encina/issues/2385) (outbox-to-transport publisher): not a prerequisite; the guide shows the handler-based path until it ships.
- [#85](https://github.com/dlrivada/Encina/issues/85) (MediatR guide): sibling; link it only after it is merged.
- #262 (MassTransit interoperability): separate feature; the guide does not depend on it.

---

## Next Steps

1. Link this plan from #3626.
2. The body of #3626 lists D1 and D2 only; the orchestrator records Design Choice 6 (D3, transports and database provider) on the issue.
3. When work starts, ask the maintainer about Design Choices 2, 3 and 6 and record the answers.
4. Brief a `docs-writer` with the size above.

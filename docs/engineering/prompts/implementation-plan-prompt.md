# Implementation plan prompt

This is the prompt the maintainer uses to turn a `[FEATURE]` issue into an implementation plan under `docs/plans/`. It is versioned here so that every author, human or agent, produces plans with the same structure (see `docs/plans/dsr-implementation-plan-404.md` for the reference style and [How Encina is built](../HOW-ENCINA-IS-BUILT.md) for where planning sits in the method).

**How to use it**

1. Replace `{{ISSUE_URL}}`, `{{ISSUE_NUMBER}}` and `{{FEATURE_NAME}}` (kebab-case, e.g. `dsr`, `breach-notification`).
2. Run it with the agent of your choice from the repository root, so the mandatory research can read the code and `AGENTS.md`.
3. Review the plan, commit it as `docs/plans/{{FEATURE_NAME}}-implementation-plan-{{ISSUE_NUMBER}}.md`, and link it from the issue.

Issue bodies themselves follow the templates in `.github/ISSUE_TEMPLATE/` (headers verbatim; see `AGENTS.md` §11, "Issues, plans and changelog").

Three lines differ from the maintainer's original wording, aligned with `CLAUDE.md` on 2026-09-22: the database provider count (10, SQLite is out of the matrix), the Event ID rule (register the range in `EventIdRanges.cs` first, ADR-021) and the test verification criterion (per-flag coverage targets from the manifest, not a single 85%).

**Checking a plan.** `tools/ai/plans/check-plan.ps1` checks every plan structurally against section 2 (a to f) of this prompt. Before opening the PR, run `pwsh tools/ai/plans/check-plan.ps1 -Path docs/plans/<feature>-implementation-plan-<issue>.md -Draft`; `-Path` judges a plan file that does not exist on `origin/main` as new, so the local run reports the same `pr-files`, `unknown-type` and `missing-path` gaps as CI (`-Changed`), while a plan that exists there stays existing (`-AsNew` forces new, `-BaseRef` changes the base; when the base ref cannot be resolved it prints a NOTICE and judges the plan as existing); `-Changed` checks every plan changed against `origin/main`, and `-SelfTest` tests the checker itself. The `plan-conformance` workflow always runs `check-plan.ps1 -Changed -Draft` on pull requests, so CI checks structure only. A plan added by a pull request also fails on four reference checks (also under `-Draft`), `eventid-claimed` (a declared Event ID range that collides with the block registry, `EventIdRanges.cs` or another plan) and `target-mismatch` (quoted `Current targets` that differ from the coverage manifest) besides `unknown-type` (a backticked type name that is neither in `src/`, `tests/`, `known-external-types.txt` nor declared in a `New types:` line) and `missing-path` (a backticked `src/...cs` path that neither exists nor is declared in a `New files:` line); an existing or edited plan only gets a notice, and the convention is under d) RESEARCH. Plans written before 2026-09-22 are exempt through an allow-list inside the script. The plan holds what this prompt asks for plus one conditional addition, a `## Maintainer Decisions` section that must be the last section (after Next Steps) when it exists: every Design Choice carries a class. **Trivial** follows a cited convention. **Settled** is the only option that complies, with a verifiable citation (an `AGENTS.md` section or rule, a SPEC id, an ADR number, a law article, a link to an earlier maintainer decision, or named comparable products). **Dilemma** has two or more valid options, each better in a concrete named scenario. Only a Dilemma gets a dated, numbered entry (numbered like the choices) in the last section, `## Maintainer Decisions` (after Next Steps), written when work on the issue starts; the section is needed only when a Dilemma exists, and a short issue comment links to it, while review logs go to PR or issue comments (see the implementation-plan skill, `.claude/skills/implementation-plan/SKILL.md`). Only the maintainer answers a Dilemma, never an agent: plans are still written and merged with each Dilemma's Chosen Option marked "(recommended, pending the maintainer)", and the maintainer is asked only when work on the issue starts. A Settled or Trivial choice has `Class:`, `Settled by: <citation>` and `Verified: adversarial-reviewer <yyyy-MM-dd>` lines; `Verified` is set after the adversarial-reviewer tried to break the choice, and a credible scenario where another option wins turns it into a Dilemma. A choice without a citation is not Settled. The checker without `-Draft` fails a Settled or Trivial choice without a citation or a `Verified` line, and a Dilemma without a dated entry; `-Draft` skips only that decisions check. The full check without `-Draft` is the pre-brief gate: it must pass before the worker brief is written. The decision-extractor agent (`.claude/agents/decision-extractor.md`) lists the implicit choices.

---

```text
Create a detailed implementation plan for issue {{ISSUE_URL}}.
To draft the plan, take into account the existing code and the issues that have already been completed. Also check whether any prerequisites are necessary or advisable, such as open issues or prior implementations, even if no issue has been created for them.
INSTRUCTIONS:
1. MANDATORY RESEARCH (before writing the plan):
   - Read the full issue body (gh issue view {{ISSUE_NUMBER}})
   - Read issue comments for CodeRabbit plans or relevant discussion
   - Read AGENTS.md thoroughly — understand project philosophy, architecture, provider categories, testing standards, and naming conventions
   - Explore existing code in the area that corresponds to identify established patterns (interfaces, stores, behaviors, diagnostics, DI registrations)
   - Identify which provider category applies (see "Providers", AGENTS.md §5):
     - Database (10): ADO.NET ×3, Dapper ×3, EF Core ×3 (SqlServer, PostgreSQL, MySQL), MongoDB
     - Caching (8): Memory, Hybrid, Redis, Valkey, Dragonfly, Garnet, KeyDB, Memcached
     - Messaging Transport (10+): RabbitMQ, AzureServiceBus, AmazonSQS, Kafka, NATS, Redis.PubSub, MQTT, InMemory, gRPC, GraphQL
     - Distributed Lock (4+): InMemory, Redis, SqlServer, PostgreSQL...
     - Validation (3): FluentValidation, DataAnnotations, MiniValidator
     - Scheduling (2+): Built-in, Hangfire, Quartz
     - Cloud (3): AzureFunctions, AwsLambda, GoogleCloudFunctions
     - Resilience (3): Polly, Extensions.Resilience, Extensions.Http.Resilience
     - Observability (1+): OpenTelemetry + exporters
     - Testing (12): Testing, Testing.Fakes, Testing.Respawn, etc.
     - Or none — some features are provider-independent
   - Find the next free Event ID range in src/Encina/Diagnostics/EventIdRanges.cs (ADR-021: every range is registered there before use; grep Diagnostics/ folders for EventId patterns to confirm nothing unregistered collides)
   - Understand which existing modules the feature integrates with
   - Evaluate the feature against ALL 12 transversal functions defined in AGENTS.md §6 "Cross-cutting integration check" (Caching, OpenTelemetry, Structured Logging, Health Checks, Validation, Resilience, Distributed Locks, Transactions, Idempotency, Multi-Tenancy, Module Isolation, Audit Trail). For each, determine: ✅ Include in this implementation, ⏭️ Defer to separate issue, or ❌ N/A.
2. PLAN STRUCTURE (all sections are mandatory):
   a) SUMMARY
      - What it implements, which standards/specifications it covers (if applicable)
      - Estimated scope (lines of code, file count)
      - Affected packages
      - Which provider category applies (or none)
   b) DESIGN CHOICES (collapsible <details>, minimum 4 decisions)
      Each decision includes:
      - "Options Considered" table with Pros/Cons
      - "Chosen Option" with clear name
      - "Rationale" explaining why
      - "Class": Trivial, Settled or Dilemma
      - "Settled by": the verifiable citation (required for Trivial and Settled). It must not cite a Dilemma (for example `D2` or `Dilemma 2`; `Decision 2` and `Dilemma #2` count as Dilemma ids too, and a bare `D2` only when the citation names no ADR, SPEC, DEC or issue) that has no dated entry in `## Maintainer Decisions`; check-plan.ps1 reports gap `settled-pending` (also under -Draft). Cite a source that does not wait for the maintainer, or answer the Dilemma first.
      - "Verified" (Trivial and Settled only): adversarial-reviewer <yyyy-MM-dd> (set after the adversarial review, never by the plan writer)
      Zero open choices is valid: when every choice is Trivial or Settled, the section may state "No open design choices" and list them in a table with the columns Id | Choice | Class | Settled by | Verified, instead of the minimum of 4 <details> decisions.
      Typical decisions to consider (select what applies):
      - Package placement (new package vs extend existing)
      - Domain model design (records, enums, value objects)
      - Store/persistence pattern (if stateful)
      - Pipeline behavior design (if cross-cutting)
      - Extensibility strategy (strategy pattern, composite, decorator, etc.)
      - Integration with existing modules
      - Provider scope (which provider category, how many implementations)
      - Configuration model (options class design)
   c) IMPLEMENTATION PHASES (each phase with two collapsible blocks)
      Block 1: <details><summary>Tasks</summary>
      - Numbered list of files to create/modify
      - Class name, namespace, interfaces it implements
      - Key methods with signatures
      - Constructor dependencies
      Block 2: <details><summary>Prompt for AI Agents — Phase N</summary>
      - Code block with self-contained prompt to execute the phase
      - Includes CONTEXT, TASK, KEY RULES, REFERENCE FILES
      - The prompt must be autonomous (an agent can execute it without additional context)
      Adapt phases to the feature. Common phase patterns:
      FOR FEATURES WITH PERSISTENCE (database/caching stores):
      - Core Models & Enums
      - Core Interfaces & Abstractions
      - Default / In-Memory Implementations
      - Pipeline Behavior (if cross-cutting)
      - Configuration, DI & Auto-Registration
      - Persistence Entity, Mapper & Provider-Specific Scripts
      - Multi-Provider Implementations (all providers in the applicable category)
      - Cross-Cutting Integration
      - Observability
      - Testing
      - Documentation & Finalization
      FOR TRANSPORT/INTEGRATION FEATURES (messaging, cloud):
      - Core Models & Contracts
      - Transport Abstractions
      - Provider Implementations (per transport/cloud platform)
      - Configuration & DI
      - Error Handling & Dead Letter
      - Cross-Cutting Integration
      - Observability
      - Testing
      - Documentation & Finalization
      FOR CROSS-CUTTING FEATURES (resilience, validation, multi-tenancy):
      - Core Abstractions & Models
      - Default Implementation
      - Pipeline Behavior / Middleware
      - Provider Integrations (if applicable)
      - Configuration & DI
      - Cross-Cutting Integration
      - Observability
      - Testing
      - Documentation & Finalization
      FOR DEVELOPER EXPERIENCE / TOOLING FEATURES:
      - Core API Design
      - Implementation
      - CLI / Template Integration (if applicable)
      - Configuration & DI
      - Cross-Cutting Integration
      - Testing
      - Documentation & Finalization
      CROSS-CUTTING INTEGRATION PHASE (always present for non-trivial features):
      - Integrate with all transversal functions marked ✅ in section f)
      - Common integrations: TenantId/ModuleId propagation, distributed locks for background processors, caching for query paths, audit events for state changes, resilience for external calls, validation at system boundaries
      OBSERVABILITY PHASE (always present for non-trivial features):
      - ActivitySource named after the package
      - Meter with dimensional counters (Counter<long>) with tags
      - [LoggerMessage] source generator with Event IDs in a range registered first in src/Encina/Diagnostics/EventIdRanges.cs (ADR-021), packed sequentially, no gaps
      TESTING PHASE (always present, adapt scope to feature complexity):
      - Unit Tests: mocks, AAA pattern, fast execution
      - Guard Tests: ArgumentNullException for all public parameters
      - Contract Tests: verify all provider implementations follow the same contract (if multi-provider)
      - Property Tests: FsCheck, invariants, round-trip (if complex domain logic)
      - Integration Tests: real infrastructure via [Collection] fixtures (if persistence/transport)
      - Load Tests: implement if concurrency matters, .md justification if not
      - Benchmark Tests: implement if hot paths exist, .md justification if not
      DOCUMENTATION PHASE (always last and all of this documents mandatory):
      - XML doc comments on all new public APIs (<summary>, <remarks>, <param>, <returns>, <example>)
      - changelog.d/<issue>-<slug>.<section>.md — add a changelog fragment (section: added / changed / deprecated / removed / fixed / security); never edit CHANGELOG.md's Unreleased section directly (see changelog.d/README.md)
      - ROADMAP.md — update if milestone or planned feature is affected
      - Package README.md — update if package behavior changes or new package created
      - docs/features/*.md — feature-specific documentation (usage guide, configuration, examples)
      - docs/INVENTORY.md — update if new files, packages, or modules are added
      - docs/architecture/adr/*.md — create ADR if the feature involves significant architectural decisions (new patterns, technology choices, trade-offs that future contributors need to understand)
      - PublicAPI.Shipped.txt / PublicAPI.Unshipped.txt — ensure all public symbols are tracked
      - docs/releases/vX.Y.Z/ — update release notes if applicable to a version
      - Build verification: dotnet build --configuration Release → 0 errors, 0 warnings
      - Test verification: dotnet test → all pass; every coverage flag (unit, guard, contract, property, integration) reaches its own target in .github/coverage-manifest/{Package}.json (per-flag obligations model, no single percentage)
   d) RESEARCH
      - Table of relevant standards/specifications (GDPR articles, EIP patterns, cloud specs, etc.)
      - Table of existing Encina infrastructure to leverage (component, location, usage in this feature)
      - Table of Event ID allocation (package, range, notes), under a heading `### Event ID Allocation`. Only a declared claim is checked (check-plan.ps1 gap `eventid-claimed`): a range `NNNNN-MMMMM` of 10000 or above and fewer than 250 ids wide (a 50 or 100 id slot) in a column whose header contains the word "range", or on a line `EventId range: NNNNN-MMMMM` or `Event ID range: NNNNN-MMMMM`; prose that mentions a range is not a claim (neither is a range inside a fenced code block, in this plan or in another one). The claim fails when it overlaps in any way a reserved or registered row of `docs/engineering/eventid-block-registry.md` owned by another plan (a plan's own reserved row, matched by its issue number `#N` or plan file name in the Owner column, is not a collision), or a range of `src/Encina/Diagnostics/EventIdRanges.cs`, or when it is equal to, wraps or partly overlaps a claim of another plan under `docs/plans`. A claim strictly inside another plan's claim is a sub-allocation and is not reported. A plan that extends a registered block writes one of the words existing, already registered, registered range or unchanged in the range cell of that row, or as the whole text of another cell of the row (for example a Status cell reading "Existing"); the word inside a note ("replaces the existing logger") does not count. A claim inside that registered block is then accepted. The plan of a sub-issue that claims a slice of a block reserved for its parent issue (the registry Owner column reads for example "#4007 ...") declares the parent on its own line, `Parent: #4007` or `Part of #4007`; the reserved row is then accepted only when the whole claim lies inside that row.
      - Table of estimated file count by category
      - "### Pull Request Split" table with exactly the columns PR | Files | Lines, one row per pull request. The Files cell lists EVERY file of that PR as backticked paths separated by commas (source, tests, csproj, the ServiceCollectionExtensions.cs DI registration, PublicAPI.*.txt, .github/coverage-manifest/*.json, docs, the changelog fragment, the plan file and the knowledge record: the pr-size gate excludes nothing); Lines is the declared line count. Limit per row: at most 15 distinct files and 1500 lines (AGENTS.md section 11), unless the plan names the label `size-exception-approved`. That exception is per planned PR: write the label in that row's own cells (for example in the PR cell), or add a dedicated line `size-exception-approved: PR-1, PR-2` naming the planned PRs; a mention anywhere else lifts nothing, and check-plan.ps1 prints a NOTICE that the label must exist on the issue and the pull request. The Lines cell is a number, `1.8k`, a range (read as its upper bound) or a sum (`300 + 150`); an unreadable cell is a gap for a new plan. List every file separately with its extension: a glob, a directory or a bare name is a gap for a new plan. Every table with the columns PR | Files | Lines is checked, and a Total row is skipped. Mandatory for a plan added by a pull request (check-plan.ps1 gap `pr-files`, also under -Draft); an existing plan without it only gets a notice.
      - Coverage targets: a line that quotes targets as current is compared with the package manifest (check-plan.ps1 gap `target-mismatch`). Write ``Current targets `Package`: unit 70, guard 20`` or ``Current targets `cov:Package/path.cs`: unit 80`` (flags unit, guard, contract, property, integration); the values must equal `.github/coverage-manifest/<Package>.json`, and a package without a manifest cannot have current targets. A proposed future value is written without the `Current targets` label (for example ``Proposed targets for `Package`: unit 80``) and is never compared. The label line compares every number before the words proposed or will or an arrow, so put proposed values on their own `Proposed targets for` line, never on the `Current targets` line.
      - New types and new files: a backticked whole type name ending in Store, Options, Handler, Behavior, Provider, Service, Factory, Validator, Attribute, Exception, Orchestrator, Monitor, Resolver, Registry or Repository (optional `I` prefix) must be declared in `src/` or `tests/`, listed in `tools/ai/plans/known-external-types.txt` (framework and NuGet types), or declared new with a line `New types: `A`, `B`` (indented continuation lines count) or a table column `New type`; a backticked `src/...cs` path (case-sensitive) must exist or be declared with a line `New files: `path`, `path`` or a table column `New file`, so every new file of the Pull Request Split table also appears in a `New files` declaration. Check-plan.ps1 gaps `unknown-type` and `missing-path`.
   e) COMBINED AI AGENT PROMPTS
      - Single <details> block with the combined prompt for all phases
      - Includes PROJECT CONTEXT, IMPLEMENTATION OVERVIEW, KEY PATTERNS, REFERENCE FILES
   f) CROSS-CUTTING INTEGRATION MATRIX
      - Evaluate against ALL 12 transversal functions from AGENTS.md §6 "Cross-cutting integration check"
      | # | Function | Status | Notes |
      |---|----------|--------|-------|
      | 1 | Caching | ✅/⏭️/❌ | Justification |
      | 2 | OpenTelemetry | ✅/⏭️/❌ | Justification |
      | 3 | Structured Logging | ✅/⏭️/❌ | Justification |
      | 4 | Health Checks | ✅/⏭️/❌ | Justification |
      | 5 | Validation | ✅/⏭️/❌ | Justification |
      | 6 | Resilience | ✅/⏭️/❌ | Justification |
      | 7 | Distributed Locks | ✅/⏭️/❌ | Justification |
      | 8 | Transactions | ✅/⏭️/❌ | Justification |
      | 9 | Idempotency | ✅/⏭️/❌ | Justification |
      | 10 | Multi-Tenancy | ✅/⏭️/❌ | Justification |
      | 11 | Module Isolation | ✅/⏭️/❌ | Justification |
      | 12 | Audit Trail | ✅/⏭️/❌ | Justification |
      - For ⏭️ items: note if a GitHub issue already exists or needs to be created
      - For ✅ items: ensure the integration is included in the implementation phases (section c)

3. ENCINA RULES (always apply — see AGENTS.md for full details):
   - .NET 11 / C# 15 (source: `global.json` and `Directory.Build.props`), nullable enabled
   - ROP: Either<EncinaError, T> on all store/handler methods
   - Provider coherence: if a feature touches provider-specific code, implement across ALL providers in that category
   - Store naming: {Feature}Store{Provider} (e.g., OutboxStoreADO, CacheProviderRedis)
   - Satellite DI: AddEncina{Feature}{Provider}() with TryAdd* — called BEFORE the core registration
   - SQLite specifics: dates in ISO 8601 "O" format, never datetime('now'), never dispose shared connection in tests
   - Pipeline behaviors: static per-generic-type attribute caching, enforcement modes (Block/Warn/Disabled)
   - Health checks: DefaultName const, Tags static array, scoped resolution via IServiceProvider.CreateScope()
   - Integration tests: [Collection("Provider-DB")] shared fixtures, ClearAllDataAsync in InitializeAsync
   - Observability: ActivitySource + Meter + [LoggerMessage] source generator
   - XML documentation on all public APIs
   - No [Obsolete], no backward compatibility, no migration helpers
   - Pre-1.0: choose the best solution, not the compatible one
   - Cross-cutting integration: every feature MUST be evaluated against all 12 transversal functions (see section f)
4. OUTPUT:
   Write the complete plan to docs/plans/{{FEATURE_NAME}}-implementation-plan-{{ISSUE_NUMBER}}.md
   Use markdown with collapsible sections (<details>), tables, and code blocks.
5. FORMAT REFERENCE:
   Follow exactly the style of docs/plans/dsr-implementation-plan-404.md
```

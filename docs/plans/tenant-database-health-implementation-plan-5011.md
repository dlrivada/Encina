# Implementation Plan: Health check for the databases of tenants that have their own database

> **Issue**: [#5011](https://github.com/dlrivada/Encina/issues/5011)
> **Type**: Feature (observability, multi-tenancy, 10 database providers)
> **Related**: #181 (plan `docs/plans/encina-healthchecks-implementation-plan-181.md`, Design Choice 3: the plan that defers this feature), #622 (health checks umbrella), #454 (Kubernetes probes), #2676 and ADR-054 D4 (the cardinality risk of tenant tags), #907 (health-check documentation, plan `docs/plans/health-checks-docs-implementation-plan-907.md`), #596 (persistent tenant store, plan `docs/plans/tenant-store-persistent-implementation-plan-596.md`), ADR-018 (cross-cutting), ADR-062 (error category contract)
> **Complexity**: Medium (one small check, a probe contract and eight probe implementations; the risk is in the traps of the existing connection routing, not in the check itself)
> **Estimated Scope**: ~700 lines of production code + ~3,700 lines of tests, manifests and docs (about 4,400 lines, about 93 file touches), in twelve pull requests of at most 15 files and 1,500 lines each
> **Milestone**: 48, v0.14.0 - Hardening (labels `area-multitenancy`, `area-health-checks`, `p1-recommended`, `needs-decision`)

---

## Summary

### What exists today (read on 2026-12-10, `origin/main` `c9b62403b`)

- `Encina.Tenancy` has everything the issue names. `ITenantStore.GetAllTenantsAsync` (`src/Encina.Tenancy/Abstractions/ITenantStore.cs:84`) returns the whole list: no filter, no order, no paging. `TenantInfo` (`Abstractions/TenantInfo.cs:68`) carries `Strategy` and a `[JsonIgnore]` `ConnectionString`; `HasDedicatedDatabase` (`:90`) is true only for `DatabasePerTenant` **with** a non-blank connection string. `TenantHealthCheck` (`Health/TenantHealthCheck.cs`) only proves that tenant resolution works. `Encina.Tenancy` already references `Encina.Messaging`, so `EncinaHealthCheck` is available without a new dependency, and its `InternalsVisibleTo` list already names the six ADO.NET and Dapper packages, `Encina.EntityFrameworkCore` and `Encina.MongoDB`.
- Every provider routes a tenant to its database through a factory registered by the provider's tenancy method. ADO.NET (3 packages): a provider-local `ITenantConnectionFactory.CreateConnectionForTenantAsync(tenantId, ct)` that returns an **opened** connection (`src/Encina.ADO.SqlServer/Tenancy/TenantConnectionFactory.cs:104-126`). Dapper (3): the same interface, but the connection is **not opened** (`src/Encina.Dapper.SqlServer/Tenancy/TenantConnectionFactory.cs:77-92`). Both are scoped (`TryAddScoped`, `TenancyServiceCollectionExtensions.cs:64-68` in each package). EF Core (one package for three databases): `TenantDbContextFactory<TContext>.CreateDbContextForTenantAsync` (`src/Encina.EntityFrameworkCore/Tenancy/TenantDbContextFactory.cs:96`), scoped, registered when `UseTenancy` is on (`ServiceCollectionExtensions.cs:288`). MongoDB: `TenantAwareMongoCollectionFactory` (`src/Encina.MongoDB/Tenancy/TenantAwareMongoCollectionFactory.cs:45`) over **one shared** `IMongoClient`.
- The core generic `ITenantConnectionFactory<TConnection>` and `TenantConnectionFactoryBase` (`src/Encina.Tenancy/Data/`) are implemented by **no** provider on `origin/main`; the probes cannot use them.
- The existing health checks are one per component, not per tenant: `EntityFrameworkCoreHealthCheck` (`src/Encina.EntityFrameworkCore/Health/EntityFrameworkCoreHealthCheck.cs:10`, registered at `ServiceCollectionExtensions.cs:589`) checks one `DbContext` with a timeout; the plan of #181 (Design Choice 3, option A, pending the maintainer) leaves the tenant case to this issue.
- `EncinaHealthCheck` (`src/Encina.Messaging/Health/EncinaHealthCheck.cs:33`) turns an exception into `Unhealthy` with the exception type only (`:85-96`) and also turns the caller's own cancellation into `Unhealthy("Health check was cancelled")` (`:81`). Typed `IEncinaHealthCheck` singletons reach ASP.NET only through the composite entry `encina` (`src/Encina.AspNetCore/Health/HealthCheckBuilderExtensions.cs:70-92`), which keys the per-check results by `Name`.

### The traps found while reading the code (they shape the design)

1. **A false Healthy.** Every connection route falls back to the **default** database when a `DatabasePerTenant` tenant has no connection string and a default is configured (`TenancyOptions.DefaultConnectionString`): ADO.NET (`TenantConnectionFactory.cs:150-162`, the same lines in the three packages), Dapper (`:118-129`, the same in the three packages), EF Core (`TenantDbContextFactory.cs:175-188`). MongoDB differs: a `DatabasePerTenant` tenant without a connection string gets the pattern-named database (`TenantAwareMongoCollectionFactory.cs:142-153`), and it falls back to the default only when the tenant is unknown or `EnableDatabasePerTenant` (default false) is off (`:128-139`). A probe that trusts the factory would report such a tenant Healthy because the default database answers. Each **probe** therefore decides first whether the tenant routes to its own database and returns false, without connecting, when it does not (Design Choice 7); the check does not pre-filter.
2. **MongoDB cannot reach a tenant's own server.** The factory uses one shared client and only takes the database **name** from the tenant connection string (`ExtractDatabaseNameFromConnectionString`, `:171-203`). A ping through it proves that the cluster answers, not that the tenant's database exists (Design Choice 3).
3. **EF Core contexts have no provider by default.** The factory takes its options delegate as an optional constructor parameter that DI never supplies (`TenantDbContextFactory.cs:59-64`), so the registered factory builds contexts with empty options unless the application registers the factory with its own delegate. Design Choice 13 decides how the probe gets a usable factory (a required delegate and a probe-private factory is the recommendation); without one the probe would fail closed (`CanConnectAsync` throws, the check reports the tenant failed).
4. **Dapper connections come back closed**, ADO.NET ones open: the shared probe opens a closed connection with `OpenAsync` and never calls the synchronous `Open()` (`AGENTS.md` section 3).

### What this plan delivers

- `TenantDatabasesHealthCheck : EncinaHealthCheck` in `Encina.Tenancy` (`Health/`): enumerates the tenants with `Strategy == DatabasePerTenant` through `ITenantStore.GetAllTenantsAsync`, sorts them by `TenantId` (ordinal), probes at most `MaxTenantsPerProbe` of them per run (a rotating window whose cursor is the last probed `TenantId`), and reports **one** aggregated result: Healthy when every probed tenant answers, Degraded with counts when some fail, `FailureStatus` (default Unhealthy) when all fail or when the tenant list cannot be read. The data dictionary carries counts only; no tenant id, no connection string, no `EncinaError.Message` and no exception message reaches the result.
- `ITenantDatabaseProbe` (public, one method) and `TenantDatabasesHealthCheckOptions` with its validator, plus `AddEncinaTenantDatabasesHealthCheck`.
- Eight probe implementations, one per package of the provider matrix: six ADO.NET and Dapper probes sharing one internal base (`ConnectionTenantDatabaseProbe`: open if closed, `SELECT 1`), one EF Core probe (`CanConnectAsync`), one MongoDB probe (`ping`), each with its registration extension in its package.
- Provider category: **Database (10)**. ADO.NET x3, Dapper x3, EF Core x3 (one package, three databases; the SQL Server and PostgreSQL integration tests run, the MySQL one is skipped repo-wide until Pomelo supports EF Core 10, #2086) and MongoDB are all in the matrix; MongoDB's implementation level is Design Choice 3.
- Affected packages: `Encina.Tenancy` (new files; the issue lists it as read only, the plan adds files to it because the probe contract and the check must live where all providers can reach them), the six ADO.NET and Dapper packages, `Encina.EntityFrameworkCore`, `Encina.MongoDB`. `Encina` core, `Encina.Messaging`, `Encina.AspNetCore` and `Encina.Tenancy.AspNetCore` are not touched.
- Not delivered, with an issue each (#5072 to #5075, listed in Next Steps): paged or filtered tenant enumeration (the check reads the full list every run), failing-tenant logging, the `Encina.Tenancy.AspNetCore` builder extension, a per-tenant `IMongoClient`.

---

## Design Choices

<details>
<summary><strong>1. Aggregation: one result or one entry per tenant (Dilemma D1 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One aggregated result with counts only (no tenant id in the data dictionary, no new `EncinaError` code)** | Bounded output; the issue's rule and the cardinality risk ADR-054 D4 documents for tenant tags; no new error category to assign (ADR-062); one entry in the composite `encina` result regardless of the tenant count | The result does not say which tenant fails; the existing `TenantHealthCheck` does put `tenant_id` in its data (`TenantHealthCheck.cs`), so "no tenant id" is this plan's choice under D1, not an `AGENTS.md` rule |
| **B) One entry per tenant** | The operator sees the failing tenant in the health endpoint | Entries and tenant ids are unbounded; the `IEncinaHealthCheck` contract is one result per check, so B needs one registered check per tenant or a new composite type |

### Chosen Option: **A — one aggregated result with counts** (recommended, pending the maintainer)

### Rationale

- The issue recommends A and ADR-054 D4 documents the cardinality risk of tenant tags (the observability guide, #906); a bounded aggregate avoids it. The aggregate is what a readiness probe and an alert need.
- B wins for a small, fixed set of tenant databases (a handful of enterprise tenants) where the endpoint is read by a person who must see which customer is down; the failing-tenant logging of the follow-up (Cross-Cutting row 3) is the middle road that keeps the endpoint bounded.
- **Class:** Dilemma

</details>

<details>
<summary><strong>2. Probe window: a rotating window or every tenant on every run (Dilemma D2 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A rotating window of `MaxTenantsPerProbe` tenants per run, cursor = last probed `TenantId`, tenants sorted ordinally** | Cost per run is bounded whatever the tenant count; a cursor on the id (not an index) survives tenants being added or removed without skipping a tenant systematically | A failing tenant can wait `ceil(N / MaxTenantsPerProbe)` runs to be seen; **the result describes only the window of that run**, so a tenant that stays down shows Degraded in one run of `ceil(N / max)` and Healthy in the others, and the composite `encina` entry (worst status wins) flaps between them; the cursor lives in the singleton, so every instance and every restart rotates on its own |
| **B) Every tenant on every run** | Complete on every run; no flapping | Cost grows with the tenant count; a probe that opens N connections can itself take a deployment down (the argument of the #181 plan) |
| **C) A with a failure memory: tenants that failed in an earlier run (their ids kept in memory only, never in the result) are re-probed first in every run, then the rotation fills the rest of the window** | A down tenant keeps the result Degraded until it recovers, so no flapping; cost still bounded by `MaxTenantsPerProbe` | State in the singleton (a bounded set of ids); when more than `MaxTenantsPerProbe` tenants are down the rotation stalls; more code and tests |

The window rule, exact for A and C: the window always has `min(MaxTenantsPerProbe, N)` entries (N = tenants with `Strategy == DatabasePerTenant`), taken in ordinal `TenantId` order strictly after the cursor and **wrapping to the start of the list**, never a short tail window; the cursor is written when the window is selected (see Phase 2), so a cancelled run does not repeat it. With a full window, "all probed failed" means every tenant of a window of that size failed; with `MaxTenantsPerProbe` of 1 one failure is already all-failed, which the guide says (use a window of at least 5 where Unhealthy must mean a broad outage).

### Chosen Option: **A — rotating window** (recommended, pending the maintainer)

### Rationale

- The issue recommends A. With the default `MaxTenantsPerProbe` of 25 and a probe every 30 seconds, 1,000 tenants are all seen within 20 minutes.
- B wins when an enterprise tenant has an SLA that requires its outage to be seen within one probe interval, whatever the tenant count; the plan keeps one code path, so setting `MaxTenantsPerProbe` at or above the tenant count gives B (at the cost of the bound).
- C wins where an alert must hold until recovery (a pager that must not clear between rotations) and the readiness probe must not flap; it is not the default because it adds state the issue did not ask for.
- The result reports `probed` and `database_per_tenant_tenants`, so the operator can compute how long a full rotation takes.
- **Class:** Dilemma

</details>

<details>
<summary><strong>3. MongoDB: what the probe can honestly prove (a Dilemma the plan raises)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A probe through `IMongoCollectionFactory`: resolve the tenant collection, run `ping` on its database, and fail closed when the tenant does not resolve to its own database** (tenant unknown, no dedicated database, or `MongoDbTenancyOptions.EnableDatabasePerTenant` false) | All 10 providers have a probe; catches the misconfiguration of trap 1; no change to the factory | A true result proves only that the shared cluster answers and that the tenant is routed to its own database by configuration; `ping` succeeds for a database that does not exist, and the database name is only a string computed by the factory (trap 2), so the XML docs and guide say exactly this; with `EnableDatabasePerTenant` false every tenant is reported failed, which is honest but is a visible change from "requests silently use the default database" |
| **B) MongoDB not applicable, documented** | No misleading signal | The provider matrix of `AGENTS.md` section 5 asks for all 10; the `MongoDbHealthCheck` already pings the cluster, so the tenant-specific value that is lost is the misconfiguration check |
| **C) Add a per-tenant `IMongoClient` factory so the probe reaches the tenant's own server** | The only option whose result means what the issue says | A change to the shared-client design of `TenantAwareMongoCollectionFactory` and to every tenant-aware repository that uses it: a feature of its own |

### Chosen Option: **A — ping through the factory, fail closed on misrouting** (recommended, pending the maintainer)

### Rationale

- The matrix rule and the fail-closed rule both point at A; the limit of the signal is written in the XML docs and the guide so nobody reads it as more than it is (the cluster answers; the tenant is routed to its own database by configuration; nothing about the database itself). The MongoDB routing rule lives here: the probe returns false without connecting when the tenant is unknown, its `Strategy` is not `DatabasePerTenant`, or `EnableDatabasePerTenant` is off (a connection string is not required, because the factory routes to the pattern-named database, `TenantAwareMongoCollectionFactory.cs:142-153`).
- B wins when all tenants share one cluster and the maintainer prefers no weak signal; C wins when tenants live on different clusters, which the connection string allows in principle and the factory ignores today (follow-up #5072, "[DEBT] MongoDB TenantAwareMongoCollectionFactory ignores the host and credentials of a tenant connection string").
- **Class:** Dilemma

</details>

<details>
<summary><strong>4. Probing concurrency inside a window</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Concurrent: all tenants of the window are probed together, each with its own timeout** | The run takes about one `Timeout` whatever the window size; a slow tenant does not delay the others | Up to `MaxTenantsPerProbe` connections open at once (each tenant has its own pool and usually its own server, but tenants on one server open that many logins together) |
| **B) Sequential, with one total deadline for the run** | At most one extra connection at a time; gentle on a shared server | Worst case `MaxTenantsPerProbe x Timeout` (25 x 5 s = 125 s) unless a total deadline cuts the window, which makes the window size depend on the speed of the databases and hides tenants at the end of the list |

### Chosen Option: **A — concurrent probes, each bounded by its own timeout** (recommended, pending the maintainer)

### Rationale

- A health endpoint must answer in seconds (Kubernetes probes default to one second; ASP.NET health timeouts are short); only A bounds the run by `Timeout` and keeps the rotation fair.
- B wins when many tenants share one database server with a low login limit, or the host runs on a very small thread pool; the window size (`MaxTenantsPerProbe`) is the knob that bounds the concurrency under A.
- Under A each probed tenant gets its own `IServiceScope`: the factories are scoped (`TryAddScoped`, `TenancyServiceCollectionExtensions.cs:64-68`) and a scoped connection or `DbContext` is not thread-safe, so concurrent probes cannot share a scope; under B one scope for the run would do.
- **Class:** Dilemma

</details>

<details>
<summary><strong>5. The probe contract: a public interface or none (a deviation from the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A public `ITenantDatabaseProbe` in `Encina.Tenancy`, one implementation per provider package** | One check, eight implementations, selected by DI; an application with its own connection logic can register its own probe; testable through the public API (contract tests, guard tests) | A new public interface, against the issue's statement "No new public interface" (which made contract tests not required) |
| **B) An `internal` interface reached through `InternalsVisibleTo`** | No new public API | `Encina.Tenancy` grants `InternalsVisibleTo` to the provider packages and to `Encina.UnitTests`, `Encina.ContractTests`, `Encina.PropertyTests` and `Encina.IntegrationTests`, but not to `Encina.GuardTests`; an application cannot supply a probe; provider packages still need public registration methods |
| **C) No interface: the check takes one delegate per provider** | Smallest surface | The delegate type is the interface in disguise, and its XML contract has nowhere to live |
| **D) A public interface returning `Either<EncinaError, Unit>` instead of `bool`** | ROP-shaped (ADR-001, ADR-006); the failure reason travels to the follow-up logging | A new `EncinaError` code and `ErrorCategory` (ADR-062) that the check turns into a count anyway; the check must never show the message |

### Chosen Option: **A — a public `ITenantDatabaseProbe`** (recommended, pending the maintainer)

### Rationale

- The contract (reachable or not, never throws on a bad tenant, never carries data) must be written down and tested across eight implementations; that is the job of a public interface plus a contract test base, so the issue's test matrix changes: **ContractTests become required**.
- B wins when the maintainer wants zero new public surface before 1.0 and accepts that no application can bring its own probe.
- The issue asks for no new error code; the interface returns `bool`, not `Either<EncinaError, T>`, because a health probe has one question and the check never shows the reason. D wins if the maintainer wants the reason available to the logging follow-up without a second channel.
- **Class:** Dilemma

</details>

<details>
<summary><strong>6. How a probe reaches the tenant database</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Through the provider's own factory (`ITenantConnectionFactory`, `TenantDbContextFactory<TContext>`, `IMongoCollectionFactory`)** | The probe tests exactly the route the application uses; no second copy of the connection-string and fallback rules; the connection string never leaves the factory | The factories re-read the tenant from the store (one more read per probed tenant) |
| **B) Open a connection from `TenantInfo.ConnectionString` in the probe** | One read less | A second copy of the routing, and a connection string handled by a health check |

### Chosen Option: **A — through the existing factories**

### Rationale

- The issue says "Connections are resolved through the tenancy connection factories (`ITenantConnectionFactory`) and never held by the singleton check"; the factories are scoped, so the check opens one `IServiceScope` per probed tenant and disposes the connection or context at the end of the probe.
- For EF Core the factory route has a prerequisite (the options delegate, trap 3); how it is met is Design Choice 13, a Dilemma, not part of this choice.
- **Class:** Trivial
- **Settled by:** issue #5011 (Proposed Solution); `AGENTS.md` section 5 (provider-dependent code stays in the provider package); the existing probe of the same shape, `EntityFrameworkCoreHealthCheck` (`src/Encina.EntityFrameworkCore/Health/EntityFrameworkCoreHealthCheck.cs:47-50`, one scope per run)

</details>

<details>
<summary><strong>7. A tenant that does not route to its own database</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Each probe returns false without connecting when the tenant does not route to its own database** (ADO.NET, Dapper, EF Core: tenant unknown or `HasDedicatedDatabase` false; the MongoDB rule is part of Design Choice 3) | Fail closed: the factories would answer from the default database (trap 1); the rule lives where the routing rule lives, so MongoDB's pattern-named databases are not wrongly failed | Every probe reads the tenant from `ITenantStore` once more |
| **B) The check pre-filters on `HasDedicatedDatabase`** | One place | Wrong for MongoDB, whose pattern routing needs no connection string: a healthy deployment would report failed |
| **C) Probe it through the factory with no check** | No special case | Reports Healthy for a tenant whose own database does not exist |

### Chosen Option: **A — the probe decides, false without connecting**

### Rationale

- A `DatabasePerTenant` tenant that does not route to its own database is a misconfiguration; reporting it healthy is a false Healthy. The check treats a false probe as failed, so it is part of `failed` and `database_per_tenant_tenants`, and the guide names the symptom (a tenant removed between the list read and its probe also counts failed, a transient Degraded the guide mentions). The probe contract says so, and the contract tests assert it for all 8 implementations (they register a store with such a tenant).
- The base probe (and the EF Core probe) take `ITenantStore` for this decision; they also catch any exception of the factory, the open or the query and return false (a stopped database throws from the ADO.NET factory, which opens the connection). Cancellation: the probe only sees the token it was given, so it lets every `OperationCanceledException` of that token propagate; the check separates a per-tenant timeout from the caller's cancellation (Phase 2).
- **Class:** Settled
- **Settled by:** `AGENTS.md` section 3 (gates fail closed when context is missing); the fallbacks quoted in Summary, trap 1

</details>

<details>
<summary><strong>8. Tags</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Tags `encina`, `database`, `tenancy`, `ready` and `FailureStatus` default Unhealthy (the issue)** | Follows the other database checks (`EntityFrameworkCoreHealthCheck.DefaultTags` is `encina`, `database`, `efcore`, `ready`, `:20`) plus `tenancy`; all-fail Unhealthy is the signal the issue asks for | The tags of a typed `IEncinaHealthCheck` do not reach ASP.NET: it surfaces only through the composite `encina` entry, tagged `encina`, `ready` (`HealthCheckBuilderExtensions.cs:32,77-89`), and the worst status wins; so an Unhealthy result takes the whole pod out of readiness, and only `FailureStatus` can lower it |
| **B) Default `FailureStatus` Degraded** | A dedicated-database outage never removes a pod that also serves shared-schema tenants | All-fail is no longer Unhealthy by default; departs from the issue |

### Chosen Option: **A — the issue's tags, `FailureStatus` Unhealthy by default** (recommended, pending the maintainer)

### Rationale

- When every probed tenant fails and the node serves only dedicated-database tenants, leaving the pod in rotation would not help; a partial failure is Degraded, which ASP.NET maps to 200 by default. The guide states that tags are not selectable per check and that `FailureStatus` is the knob.
- B wins on a node that serves many shared-schema tenants and one or two dedicated-database tenants: with a small window, all-fail is easy to reach and one tenant's outage would remove the shared tenants' pod from rotation.
- **Class:** Dilemma

</details>

<details>
<summary><strong>9. Result type and what the result may carry</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The result carries only fixed text and counts; never an `EncinaError.Message`, an exception message, a connection string or an exception object** | Meets the rule; `EncinaHealthCheck` already reports only the exception type | The reason for a failure is not visible (the follow-up logging records the exception type) |
| **B) The result also carries the exception message or the `EncinaError.Message` for the failed tenants** | The operator sees why | Breaks `AGENTS.md` section 3 (messages never reach health results); can carry personal data |

### Chosen Option: **A — fixed text and counts, no message of any kind**

### Rationale

- The data dictionary keys are fixed: `database_per_tenant_tenants`, `probed`, `succeeded`, `failed`, `timed_out`, `max_tenants_per_probe`. The description is a fixed sentence with counts. With no `DatabasePerTenant` tenant the result is Healthy with zero counts. A probe exception is caught by the check and counted as failed; `timed_out` comes from each tenant's own timeout source, not from the exception type. Whether tenant ids are absent (D1) and whether the probe returns `bool` (DC 5) are decided in those choices, not here.
- **Class:** Settled
- **Settled by:** `AGENTS.md` section 3 (`EncinaError.Message` never reaches health results; an exception passed on goes through `ForLogging()`); `src/Encina.Messaging/Health/EncinaHealthCheck.cs:85-96` (exception type only)

</details>

<details>
<summary><strong>10. Options and their validation</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Own `TenantDatabasesHealthCheckOptions` (`MaxTenantsPerProbe` default 25, `Timeout` default 5 s, `Name`, `Tags`, `FailureStatus`) validated by an `IValidateOptions` with `ValidateOnStart`** | A bad value fails at startup; no clash with the `ProviderHealthCheckOptions` singleton that each provider package already registers (`ServiceCollectionExtensions.cs:588` in EF Core) | A second options class with the same property names |
| **B) Reuse `ProviderHealthCheckOptions` plus a constant window size** | One options class | `AddSingleton(config.ProviderHealthCheck)` is already taken by the provider packages, `Enabled` would be an option that does nothing, and the window size has no home |

### Chosen Option: **A — own options class and validator** (recommended, pending the maintainer)

### Rationale

- The validator rejects `MaxTenantsPerProbe < 1`, `Timeout <= TimeSpan.Zero`, `FailureStatus == Healthy` (a failure reported as Healthy is fail-open) and, through `IServiceProviderIsService`, a missing `ITenantDatabaseProbe`, `ITenantStore` or `ITenantProvider` registration (the provider factories need all three; the per-provider DI tests also assert the failing case, and the MongoDB one asserts `IMongoClient`), so the order of registration does not matter (the `IServiceProviderIsService` check of `src/Encina.Security.ABAC/ServiceCollectionExtensions.cs:278`, here run from an `IValidateOptions`). The default timeout equals the shared default (5 seconds).
- Deviation from the issue, recorded: the issue takes the per-tenant timeout from `ProviderHealthCheckOptions.Timeout`; the plan gives the check its own `Timeout` with the same default, for the reasons in the table. `ValidateOnStart` only fires under a host (as `src/Encina.Cdc.MySql/ServiceCollectionExtensions.cs:36` notes), so the DI test of a missing probe resolves `IOptions<TenantDatabasesHealthCheckOptions>.Value` or runs under a host.
- B wins when an operator wants one timeout setting for every provider health check and accepts a window size that lives elsewhere; the issue's own wording (the timeout comes from `ProviderHealthCheckOptions.Timeout`) points that way.
- **Class:** Dilemma

</details>

<details>
<summary><strong>11. Time and timeout</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `new CancellationTokenSource(timeout, timeProvider)` per tenant, linked to the caller's token; `TimeProvider` as an optional constructor parameter defaulting to `TimeProvider.System`** | Testable with `FakeTimeProvider` | One source per tenant |
| **B) `CancelAfter` on a linked source** | Fewer lines | Reads the system clock (untestable); against `AGENTS.md` section 3 |

### Chosen Option: **A — `TimeProvider`-based timeout**

### Rationale

- A timeout is an expected failure of the probe, counted as `timed_out` and `failed`; a cancellation that comes from the caller's token is not an error and propagates (the scope shape is part of Design Choice 4).
- **Class:** Settled
- **Settled by:** `AGENTS.md` section 3 (time comes from `TimeProvider`; database calls are asynchronous with a `CancellationToken`)
- **Verified:** adversarial-reviewer 2026-12-10

</details>

<details>
<summary><strong>12. Where the code lives and how it is registered</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Check, options, probe contract and shared base in `Encina.Tenancy/Health/`; each probe and its `Add...TenantDatabaseProbe` extension in the provider package's `Health/` folder; typed `TryAddEnumerable` registration of the check** | Follows `TenantHealthCheck` and the provider health folders; the check is provider-agnostic (`AGENTS.md` section 3, provider coherence) | Eight small registration methods |
| **B) A new package `Encina.Tenancy.Health`** | Isolates the check | A package for 4 files; every provider package would reference it |

### Chosen Option: **A — in `Encina.Tenancy` and the provider packages**

### Rationale

- Names follow the existing tenancy registrations (`AddEncinaADOWithTenancy`, `AddEncinaADOPostgreSQLWithTenancy`, `AddEncinaADOMySQLWithTenancy`, `AddEncinaDapperWithTenancy` in three namespaces): `AddEncinaADOTenantDatabaseProbe`, `AddEncinaADOPostgreSQLTenantDatabaseProbe`, `AddEncinaADOMySQLTenantDatabaseProbe`, `AddEncinaDapperTenantDatabaseProbe` (three namespaces), `AddEncinaEntityFrameworkCoreTenantDatabaseProbe<TDbContext>`, `AddEncinaMongoDBTenantDatabaseProbe`. Each uses `TryAddScoped<ITenantDatabaseProbe, ...>` and also `TryAddScoped` of the factory it resolves.
- The core method is `AddEncinaTenantDatabasesHealthCheck(Action<TenantDatabasesHealthCheckOptions>? configure = null)`: options, validator, `TryAddEnumerable(ServiceDescriptor.Singleton<IEncinaHealthCheck, TenantDatabasesHealthCheck>())` (a type-based descriptor; a factory descriptor throws in `TryAddEnumerable`), so a second call adds nothing. There is no in-memory default probe to override, so the registration-order rule for database stores does not arise; `TryAddScoped` keeps the application's own probe if it registered one first.
- **Class:** Trivial
- **Settled by:** `src/Encina.Tenancy/Health/TenantHealthCheck.cs` (folder and `DefaultName` convention); `AGENTS.md` section 4 (feature folders) and section 3 (registration completeness)
- **Verified:** adversarial-reviewer 2026-12-10

</details>

<details>
<summary><strong>13. EF Core: how the probe gets a factory that can build a tenant context</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A required options delegate on `AddEncinaEntityFrameworkCoreTenantDatabaseProbe<TDbContext>(configureOptions)`; the registration builds a **probe-private** `TenantDbContextFactory<TDbContext>` (the same constructor, with `ITenantProvider`, `ITenantStore`, `IOptions<TenancyOptions>` and the delegate) held only by the probe, and leaves the application's own factory registration (`TryAddScoped`, `ServiceCollectionExtensions.cs:288`) untouched** | The probe is a real tenant probe by construction; no provider-less context; no side effect on the application's tenant code | The application passes a delegate that duplicates its own tenant routing (the same lambda can be shared) |
| **B) Reuse the application's registered `TenantDbContextFactory<TDbContext>` and document that the application must register it with its own delegate** | No new parameter; one routing definition | With the stock registration the probe reports every tenant failed (trap 3), and the prerequisite is found only at run time |
| **C) Build the context from `TenantInfo.ConnectionString` with a provider callback owned by the probe** | Independent of the factory | A second copy of the connection-string rules (Design Choice 6, option B) |

### Chosen Option: **A — a required delegate and a probe-private factory** (recommended, pending the maintainer)

### Rationale

- The stock factory has no delegate (`TenantDbContextFactory.cs:59-64`), and a registration that replaced it would change how the application builds tenant contexts: with a delegate the factory skips the connection-string validation of `GetConnectionStringForTenant` (`:156-173`). A private factory avoids both.
- B wins when the application already registers the factory with its delegate and the maintainer prefers one routing definition over a parameter; C is listed for completeness.
- **Class:** Dilemma

</details>

---

## Implementation Phases

### Phase 1: Core Abstractions, Options and Window Selection (pull request H1a)

> **Goal**: The probe contract, the options with their validator and the pure rotation logic, with no database in sight.

<details>
<summary>Tasks</summary>

1. `src/Encina.Tenancy/Health/ITenantDatabaseProbe.cs` (public interface, namespace `Encina.Tenancy.Health`): `ValueTask<bool> IsReachableAsync(string tenantId, CancellationToken cancellationToken = default)`. XML contract: true only when the tenant's **own** database answered; false for an unknown tenant, a tenant that does not route to its own database, or any error; `ArgumentException` for a null or blank `tenantId` (the same guard in all eight implementations); an `OperationCanceledException` of the token propagates; never logs or returns data.
2. `src/Encina.Tenancy/Health/TenantDatabasesHealthCheckOptions.cs` (public sealed): `int MaxTenantsPerProbe = 25`, `TimeSpan Timeout = TimeSpan.FromSeconds(5)`, `string? Name`, `IReadOnlyCollection<string> Tags = ["encina", "database", "tenancy", "ready"]`, `HealthStatus FailureStatus = HealthStatus.Unhealthy` (`Encina.Messaging.Health.HealthStatus`).
3. `src/Encina.Tenancy/Health/TenantDatabasesHealthCheckOptionsValidator.cs` (internal sealed, `IValidateOptions<TenantDatabasesHealthCheckOptions>`; constructor `IServiceProviderIsService`): the rules of Design Choice 10, each failure a fixed message.
4. `src/Encina.Tenancy/Health/TenantProbeWindow.cs` (internal static): `Select(IReadOnlyList<TenantInfo> tenants, string? afterTenantId, int max)` returns the tenants with `Strategy == DatabasePerTenant`, ordered by `TenantId` with `StringComparer.Ordinal`, the window of exactly `min(max, N)` entries strictly after `afterTenantId`, wrapping to the start (never a short tail window), the total N, and the new cursor (the last `TenantId` of the window).
5. `PublicAPI.Unshipped.txt` lines for the interface and the options, the coverage manifest entries and the changelog fragment (through `mechanical-fixer`); a line in the mutation shard list (`.github/workflows/mutation-tests.yml` is the orchestrator's) if `Encina.Tenancy` is in a shard (ADR-056), reported, not edited by the worker.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Issue #5011, plan docs/plans/tenant-database-health-implementation-plan-5011.md. Encina is a .NET 10 / C# 14 library, pre-1.0, no backward compatibility. Encina.Tenancy already references Encina.Messaging (EncinaHealthCheck, HealthStatus). This phase adds the probe contract, the options, the validator and the rotation logic only.
TASK: Create ITenantDatabaseProbe, TenantDatabasesHealthCheckOptions, TenantDatabasesHealthCheckOptionsValidator and TenantProbeWindow in src/Encina.Tenancy/Health/ exactly as the Tasks list of Phase 1 says. Unit tests (tests/Encina.UnitTests/Tenancy/): window rotation (wrap, cursor on id, tenant removed, tenant added, empty, max larger than the list, non-DatabasePerTenant filtered), validator (each rule, a valid set). Guard tests only where a public parameter exists.
KEY RULES: Edit source only with the Edit/Write tools; PublicAPI.Unshipped.txt, coverage manifests and the changelog fragment through mechanical-fixer. Time never comes from DateTime.UtcNow. Options carry no secret, so no [JsonIgnore]/ToString rule applies. Validation messages are fixed strings (never a tenant id, never an exception message). XML docs on every public member. Zero warnings.
REFERENCE FILES: src/Encina.Tenancy/Abstractions/TenantInfo.cs; src/Encina.Messaging/Health/ProviderHealthCheckOptions.cs; src/Encina.Cdc.MySql/MySqlCdcOptionsValidator.cs; src/Encina.Security.ABAC/ServiceCollectionExtensions.cs (IServiceProviderIsService at :278)
```

</details>

### Phase 2: The Check, Registration and the DI Proof (pull request H1b)

> **Goal**: The check and `AddEncinaTenantDatabasesHealthCheck`, proven with fake probes; pull request H1b merges alone after H1a.

<details>
<summary>Tasks</summary>

1. `src/Encina.Tenancy/Health/TenantDatabasesHealthCheck.cs` (public sealed, `: EncinaHealthCheck`): `public const string DefaultName = "encina-tenant-databases"`; constructor `(IServiceScopeFactory scopeFactory, IOptions<TenantDatabasesHealthCheckOptions> options, TimeProvider? timeProvider = null)`; `base(options.Value.Name ?? DefaultName, MergeTags(options.Value.Tags, DefaultTags))`. `CheckHealthCoreAsync`:
   1. Open a scope, resolve `ITenantStore`, read `GetAllTenantsAsync`. A store exception (not the caller's cancellation) returns `FailureStatus` with the fixed description "The tenant list could not be read" and the exception **type** nowhere in the data (counts absent).
   2. `TenantProbeWindow.Select` with the cursor held in a `private string? _cursor`, **written when the window is selected** (before probing) with `Interlocked.Exchange` and read with `Volatile.Read`: a cancelled run does not make the next run repeat its window, and two overlapping runs may probe the same or consecutive windows (harmless).
   3. Every tenant of the window is probed (the probe itself returns false for a tenant that does not route to its own database, Design Choice 7), concurrently (`Task.WhenAll`), each in its own scope with `ITenantDatabaseProbe` resolved from it (Design Choice 4), bounded by a `CancellationTokenSource(options.Timeout, timeProvider)` linked to the caller's token. A probe returning false, throwing a non-cancellation exception, or whose own timeout source fired counts as failed; `timed_out` counts the tenants whose timeout source fired while the caller's token did not, whatever exception the driver surfaced (a driver may surface a cancelled command as a provider exception). After `Task.WhenAll` the check calls `cancellationToken.ThrowIfCancellationRequested()`, so the caller's cancellation always propagates to the base class. The result describes only the current window (Design Choice 2).
   4. Status: no tenant with its own database, or every probe succeeded: Healthy; some failed: Degraded; all failed: `FailureStatus`. Data keys: `database_per_tenant_tenants`, `probed`, `succeeded`, `failed`, `timed_out`, `max_tenants_per_probe`. The composite `encina` entry runs the checks one after the other (`CompositeEncinaHealthCheck`), so this check's worst case of one `Timeout` adds to the endpoint latency of every other Encina check.
2. `src/Encina.Tenancy/Health/TenantDatabasesHealthCheckServiceCollectionExtensions.cs` (public static, `AddEncinaTenantDatabasesHealthCheck(this IServiceCollection services, Action<TenantDatabasesHealthCheckOptions>? configure = null)`): `ArgumentNullException.ThrowIfNull(services)`; `AddOptions<TenantDatabasesHealthCheckOptions>().Configure(...).ValidateOnStart()`; `TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<TenantDatabasesHealthCheckOptions>, TenantDatabasesHealthCheckOptionsValidator>())`; `TryAddEnumerable(ServiceDescriptor.Singleton<IEncinaHealthCheck, TenantDatabasesHealthCheck>())`. A nullable `configure` that accepts null gets a valid-result test.
3. Tests: unit (`FakeTimeProvider`, substitute store and probe: all-pass, some-fail, all-fail, none-with-database, misconfigured tenant, store throws, probe throws, probe times out, caller cancels, window advances across runs), property (FsCheck: the status is a function of the counts; counts add up; the data dictionary never contains a tenant id, for generated tenant ids), guard (null services, null options in the constructor), DI test (the provider builds with `ValidateOnBuild` and `ValidateScopes`, with a fake probe registered; and fails at start without one, resolving `IOptions<...>.Value` or under a host).
4. Coverage manifest entries for the new files and `PublicAPI.Unshipped.txt` (`mechanical-fixer`); the changelog fragment `changelog.d/5011-tenant-databases-health-check.added.md` is created in H1a and extended in later pull requests.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Issue #5011, plan docs/plans/tenant-database-health-implementation-plan-5011.md, Design Choices 1, 2, 4, 7, 9, 10, 11 (read the Maintainer Decisions section first if the plan has one). Phase 1 types exist. EncinaHealthCheck turns an exception into Unhealthy with the exception type only and turns caller cancellation into Unhealthy("Health check was cancelled").
TASK: Implement TenantDatabasesHealthCheck and AddEncinaTenantDatabasesHealthCheck as the Tasks list of Phase 2 says, with their unit, property, guard and DI tests. Pull request H1b must pass alone with fake probes.
KEY RULES: The result carries counts only and never a tenant id (Design Choice 1), a connection string, an EncinaError.Message or an exception message (AGENTS.md section 3). Fail closed: an unreadable tenant list reports FailureStatus; the check does not pre-filter tenants: the probe returns false without connecting for a tenant that does not route to its own database. Check the caller's cancellation with ThrowIfCancellationRequested after Task.WhenAll; derive timed_out from each tenant's own timeout source; write the cursor when the window is selected. The timeout uses TimeProvider (new CancellationTokenSource(timeout, timeProvider)); production code never reads DateTime.UtcNow. Nothing in this check runs in the background (it is called by the health endpoint), so the timer rules of AGENTS.md do not apply. Use TryAddEnumerable with a type-based descriptor. XML docs with an example on every public member. Tests: Shouldly through Encina.Testing.Shouldly, FakeTimeProvider, no Thread.Sleep.
REFERENCE FILES: src/Encina.Tenancy/Health/TenantHealthCheck.cs; src/Encina.Messaging/Health/EncinaHealthCheck.cs; src/Encina.EntityFrameworkCore/Health/EntityFrameworkCoreHealthCheck.cs (timeout pattern); tests/Encina.UnitTests/Tenancy/TenantHealthCheckTests.cs; tests/Encina.UnitTests/Tenancy/ServiceCollectionExtensionsTests.cs
```

</details>

### Phase 3: Shared Connection Probe and the ADO.NET Providers (pull requests H2 to H4)

> **Goal**: `ConnectionTenantDatabaseProbe` and the three ADO.NET probes, the contract test base and the first integration test.

<details>
<summary>Tasks</summary>

1. `src/Encina.Tenancy/Health/ConnectionTenantDatabaseProbe.cs` (internal abstract, `: ITenantDatabaseProbe`): abstract `ValueTask<Either<EncinaError, IDbConnection>> CreateConnectionAsync(string tenantId, CancellationToken ct)`; the constructor takes `ITenantStore`; `IsReachableAsync` guards `tenantId` with `ArgumentException.ThrowIfNullOrWhiteSpace`, reads the tenant and returns false without connecting when it is null or not `HasDedicatedDatabase` (Design Choice 7), returns false on `Left`, wraps the factory call, the open and the query in a `try` that returns false for any exception except an `OperationCanceledException` of the token it received (which propagates; the check decides timeout versus caller), disposes the connection (`using`), casts it to `DbConnection` (anything else returns false), opens it with `OpenAsync(ct)` when its state is not `Open`, runs `SELECT 1` through `ExecuteScalarAsync(ct)` and returns true. It never calls `Open()`.
2. Per package `src/Encina.ADO.<Provider>/Health/TenantDatabaseProbe.cs` (internal sealed, derives from the base; constructor takes the provider's `ITenantConnectionFactory`; `CreateConnectionAsync` calls `CreateConnectionForTenantAsync`) and `TenantDatabaseProbeServiceCollectionExtensions.cs` (public static): `AddEncinaADOTenantDatabaseProbe` (SqlServer), `AddEncinaADOPostgreSQLTenantDatabaseProbe`, `AddEncinaADOMySQLTenantDatabaseProbe`; each `TryAddScoped<ITenantConnectionFactory, TenantConnectionFactory>()` and `TryAddScoped<ITenantDatabaseProbe, TenantDatabaseProbe>()`.
3. Contract tests (`tests/Encina.ContractTests/Database/Tenancy/`): abstract `TenantDatabaseProbeContractTests` (unknown tenant is false and does not throw; tenant that does not route to its own database is false; a blank `tenantId` throws `ArgumentException`; a cancelled token propagates) with one derived class per provider, resolving `ITenantDatabaseProbe` from the real registration, so no internal type is named.
4. Integration tests `tests/Encina.IntegrationTests/ADO/<Db>/Tenancy/`: `[Collection("ADO-<Db>")]` shared fixtures; a real tenant database that answers (true), a stopped or wrong-credential tenant (false), a closed connection returned by a factory (opened by the base).
5. Per package: `PublicAPI.Unshipped.txt`, coverage manifest (`mechanical-fixer`). Pull request split: H2 = base + ADO.SqlServer + contract base; H3 = ADO.PostgreSQL; H4 = ADO.MySQL.
6. Known defect, not fixed here: the ADO.NET factories create the connection with `new SqlConnection(cs)` (`NpgsqlConnection`, `MySqlConnection`) and never dispose it when `OpenAsync` throws (`src/Encina.ADO.SqlServer/Tenancy/TenantConnectionFactory.cs:121-123`, `:93-95`; the same lines in the PostgreSQL and MySQL packages). A permanently down tenant database would leak one connection object per probe run until finalization, and the probe cannot dispose a connection it never receives. It is a separate bug, #5067, "[BUG] ADO.NET TenantConnectionFactory does not dispose the connection when OpenAsync fails"; the plan only notes it.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Issue #5011, plan docs/plans/tenant-database-health-implementation-plan-5011.md, Design Choices 5, 6 and 12. Phase 2 merged: ITenantDatabaseProbe, the check and AddEncinaTenantDatabasesHealthCheck exist. The ADO.NET TenantConnectionFactory returns an opened connection; Dapper (Phase 4) returns a closed one, so the shared base opens a closed connection.
TASK: Implement ConnectionTenantDatabaseProbe in Encina.Tenancy, then the probe and registration extension of the package your pull request names (H2 ADO.SqlServer with the base and the contract test base, H3 ADO.PostgreSQL, H4 ADO.MySQL), with unit, guard, contract and integration tests.
KEY RULES: Asynchronous database calls with a CancellationToken only (OpenAsync, ExecuteScalarAsync); never IDbConnection.Open() (AGENTS.md section 3). The probe returns false for every failure and never logs or returns a message, a connection string or a tenant id. Each provider is implemented identically except for the factory type (provider coherence, AGENTS.md section 5). Integration tests use the shared [Collection] fixtures (ADO-SqlServer, ADO-PostgreSQL, ADO-MySQL), ClearAllDataAsync in InitializeAsync, [Trait("Category", "Integration")] and [Trait("Database", "<Db>")]; never a per-class fixture. Public API in PublicAPI.Unshipped.txt, manifest entries and the changelog fragment through mechanical-fixer.
REFERENCE FILES: src/Encina.ADO.SqlServer/Tenancy/TenantConnectionFactory.cs; src/Encina.ADO.SqlServer/Tenancy/TenancyServiceCollectionExtensions.cs; src/Encina.ADO.SqlServer/Health/SqlServerHealthCheck.cs; src/Encina.Messaging/Health/DatabaseHealthCheck.cs; tests/Encina.ContractTests/Database/Tenancy/TenancyContractTests.cs; tests/Encina.IntegrationTests/ADO/SqlServer/Tenancy/
```

</details>

### Phase 4: The Dapper Providers (pull requests H5 to H7)

> **Goal**: The three Dapper probes; the same shape as Phase 3 with a different factory.

<details>
<summary>Tasks</summary>

1. Per package `src/Encina.Dapper.<Provider>/Health/TenantDatabaseProbe.cs` (internal sealed, derives from `ConnectionTenantDatabaseProbe`; constructor takes the package's `ITenantConnectionFactory`) and `TenantDatabaseProbeServiceCollectionExtensions.cs`: `AddEncinaDapperTenantDatabaseProbe` in `Encina.Dapper.SqlServer`, `Encina.Dapper.PostgreSQL` and `Encina.Dapper.MySQL` (the same method name in three namespaces, like `AddEncinaDapperWithTenancy`).
2. Derived contract test class and integration test per package (`[Collection("Dapper-<Db>")]`): the factory returns a **closed** connection, so the integration test is the proof that the base opens it.
3. `PublicAPI.Unshipped.txt` and manifest per package (`mechanical-fixer`); H5 = Dapper.SqlServer, H6 = Dapper.PostgreSQL, H7 = Dapper.MySQL.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: Issue #5011, plan docs/plans/tenant-database-health-implementation-plan-5011.md, Phase 3 merged (ConnectionTenantDatabaseProbe, the contract test base). The Dapper TenantConnectionFactory.CreateConnectionForTenantAsync returns a connection that is not opened.
TASK: Add the probe, its registration extension, the derived contract test, the unit and guard tests and the integration test for the Dapper package of your pull request (H5 Dapper.SqlServer, H6 Dapper.PostgreSQL, H7 Dapper.MySQL).
KEY RULES: Same as Phase 3. The base opens the connection with OpenAsync; do not open it in the probe. Every Dapper package references its ADO.NET sibling and both define a same-named ITenantConnectionFactory in separate namespaces, so name the Dapper ITenantConnectionFactory with its namespace. Integration tests use [Collection("Dapper-<Db>")] shared fixtures.
REFERENCE FILES: src/Encina.Dapper.SqlServer/Tenancy/TenantConnectionFactory.cs; src/Encina.Dapper.SqlServer/Tenancy/TenancyServiceCollectionExtensions.cs; src/Encina.Dapper.SqlServer/Health/SqlServerHealthCheck.cs; the Phase 3 probe of the matching ADO.NET package
```

</details>

### Phase 5: EF Core (pull request H8)

> **Goal**: One generic probe that serves the SQL Server, PostgreSQL and MySQL contexts.

<details>
<summary>Tasks</summary>

1. `src/Encina.EntityFrameworkCore/Health/TenantDatabaseProbe.cs` (internal sealed generic `TenantDatabaseProbe<TDbContext> where TDbContext : DbContext`, `: ITenantDatabaseProbe`; constructor `(PrivateTenantDbContextFactory<TDbContext>, ITenantStore)`, where the private holder wraps the probe's own `TenantDbContextFactory<TDbContext>`): `ArgumentException.ThrowIfNullOrWhiteSpace(tenantId)`; false without connecting when the tenant is null or not `HasDedicatedDatabase`; `CreateDbContextForTenantAsync(tenantId, ct)`; `Left` returns false; `await using` the context; `Database.CanConnectAsync(ct)`; any exception except an `OperationCanceledException` of the token returns false.
2. `TenantDatabaseProbeServiceCollectionExtensions.cs` (public static): `AddEncinaEntityFrameworkCoreTenantDatabaseProbe<TDbContext>(this IServiceCollection, Func<DbContextOptionsBuilder<TDbContext>, IServiceProvider, TenantInfo?, DbContextOptionsBuilder<TDbContext>> configureOptions)` with a **required** delegate (Design Choice 13, option A; trap 3): it registers the probe-private holder, which constructs `new TenantDbContextFactory<TDbContext>(...)` from `IServiceProvider`, `ITenantProvider`, `ITenantStore`, `IOptions<TenancyOptions>` and the delegate, and `TryAddScoped<ITenantDatabaseProbe, TenantDatabaseProbe<TDbContext>>()`. It never touches the application's own `TenantDbContextFactory<TDbContext>` registration. Guard tests: null `services` and null `configureOptions`, plus a valid-result test that reaches the registration lines.
3. Tests: unit with the EF Core in-memory provider and a failing factory; guard; contract (DI-resolved probe); integration in `tests/Encina.IntegrationTests/Infrastructure/EntityFrameworkCore/{SqlServer,PostgreSQL,MySQL}/Tenancy/` with `[Collection("EFCore-<Db>")]` and the factory registered **with an options delegate** that calls the provider's `UseSqlServer`/`UseNpgsql`/`UseMySql` on the tenant connection string (the documented prerequisite of trap 3).
4. `PublicAPI.Unshipped.txt` and manifest (`mechanical-fixer`).
5. The MySQL class is added **skipped**, like every EF Core MySQL integration test on `origin/main` (`Assert.SkipWhen(true, "MySQL support requires Pomelo.EntityFrameworkCore.MySql v10.0.0 for EF Core 10 compatibility")`; `Pomelo.EntityFrameworkCore.MySql` is commented out in `tests/Encina.IntegrationTests/Encina.IntegrationTests.csproj:33`), tracked by #2086. Only the SQL Server and PostgreSQL classes execute; the MySQL path of the probe (provider-neutral `CanConnectAsync`) is covered by the shared unit tests and by the ADO.NET and Dapper MySQL integration tests, and the acceptance of H8 says so.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: Issue #5011, plan docs/plans/tenant-database-health-implementation-plan-5011.md, Phases 1 to 3 merged. TenantDbContextFactory<TContext> builds a context through ActivatorUtilities and an optional options delegate that DI never supplies, so the registered factory creates contexts with no provider unless the application passes its own delegate.
TASK: Implement the EF Core probe, its probe-private factory holder and its registration extension (required delegate, Design Choice 13), with unit, guard, contract and three integration test classes (SqlServer, PostgreSQL, MySQL).
KEY RULES: CanConnectAsync with the token; await using the context; no synchronous call. Do not change TenantDbContextFactory and do not register or replace the application's TenantDbContextFactory<TDbContext>. The integration tests pass a delegate and use the shared EFCore-<Db> collection fixtures; assert both a reachable tenant database (true) and an unreachable one (false). The MySQL class is added skipped with the reason and #2086 (Pomelo for EF Core 10), as its siblings are. The probe never reports a connection string.
REFERENCE FILES: src/Encina.EntityFrameworkCore/Tenancy/TenantDbContextFactory.cs; src/Encina.EntityFrameworkCore/Health/EntityFrameworkCoreHealthCheck.cs; src/Encina.EntityFrameworkCore/ServiceCollectionExtensions.cs (RegisterTenancy, :265-289); tests/Encina.UnitTests/EntityFrameworkCore/Tenancy/TenantDbContextFactoryTests.cs
```

</details>

### Phase 6: MongoDB (pull request H9)

> **Goal**: The MongoDB probe at the level the maintainer chooses in Design Choice 3 (option A below).

<details>
<summary>Tasks</summary>

1. `src/Encina.MongoDB/Health/TenantDatabaseProbe.cs` (internal sealed): constructor `(ITenantStore store, IMongoCollectionFactory factory, IOptions<MongoDbTenancyOptions> tenancy)`. `IsReachableAsync`: `ArgumentException.ThrowIfNullOrWhiteSpace(tenantId)` (the factory would throw `ArgumentException` for an empty id, which the catch-all would otherwise turn into false); false when `EnableDatabasePerTenant` is false; read the tenant from the store, false when it is null or its `Strategy` is not `DatabasePerTenant` (a connection string is not required: the factory routes to the pattern-named database, `TenantAwareMongoCollectionFactory.cs:142-153`); any exception except an `OperationCanceledException` of the token returns false; `factory.GetCollectionForTenantAsync<BsonDocument>("encina_tenant_probe", tenantId, ct)`, then `collection.Database.RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1), cancellationToken: ct)` (the call `MongoDbHealthCheck` makes at `:56-57`); true on success.
2. `TenantDatabaseProbeServiceCollectionExtensions.cs` (public static): `AddEncinaMongoDBTenantDatabaseProbe(this IServiceCollection)`: `TryAddScoped<IMongoCollectionFactory, TenantAwareMongoCollectionFactory>()`, `TryAddScoped<ITenantDatabaseProbe, TenantDatabaseProbe>()`; it needs `IMongoClient` (registered by `AddEncinaMongoDB`), `ITenantProvider` and `MongoDbTenancyOptions` (registered by `AddEncinaMongoDBWithTenancy`), which the DI test proves.
3. Tests: unit (substitute store, factory, collection and database), guard, contract, integration `tests/Encina.IntegrationTests/Infrastructure/MongoDB/Tenancy/` with `MongoDbTestCollection.Name` (true for a tenant database on the container; false with `EnableDatabasePerTenant` off).
4. `PublicAPI.Unshipped.txt`, manifest, and the XML docs naming the limit of the signal (`mechanical-fixer` for the files; the docs sentence is written in the XML comment).
5. If the maintainer picks option B of Design Choice 3, this phase becomes one `.md` justification file under the MongoDB test folders and a sentence in the guide; if option C, it waits for the per-tenant client issue.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT: Issue #5011, plan docs/plans/tenant-database-health-implementation-plan-5011.md, Design Choice 3 (read the Maintainer Decisions section first if the plan has one). TenantAwareMongoCollectionFactory uses one shared IMongoClient and falls back to the default database when the tenant is unknown or EnableDatabasePerTenant is false, so a ping through it proves only that the shared cluster answers and that the tenant is routed by configuration (ping succeeds for a database that does not exist).
TASK: Implement the MongoDB probe and its registration extension as the Tasks list of Phase 6 says, with unit, guard, contract and integration tests.
KEY RULES: Fail closed on misrouting (unknown tenant, no dedicated database, EnableDatabasePerTenant false). The XML docs state exactly what a true result means. No tenant id, connection string or exception message in any result. Integration test uses the shared Mongo collection fixture, never a per-class container.
REFERENCE FILES: src/Encina.MongoDB/Tenancy/TenantAwareMongoCollectionFactory.cs; src/Encina.MongoDB/Tenancy/TenancyServiceCollectionExtensions.cs; src/Encina.MongoDB/Health/MongoDbHealthCheck.cs; tests/Encina.IntegrationTests/Infrastructure/MongoDB/Tenancy/
```

</details>

### Phase 7: Cross-Cutting Integration and Observability

> **Goal**: Prove that the integration decisions of the matrix hold in the code, and open the deferrals as issues.

<details>
<summary>Tasks</summary>

1. Health checks (function 4) and Multi-Tenancy (function 10) are delivered by Phases 1 to 6. Validation (function 5) is the options validator and the guard clauses of Phase 1 and 2. Resilience (function 6) is the per-tenant timeout of Phase 2.
2. Observability: no `ActivitySource`, no `Meter` and no `[LoggerMessage]`; the check emits counts in its result only (the cardinality risk of tenant tags, ADR-054 D4 and #906, does not arise). No EventId is allocated by this plan; the slot found free for the follow-up logging is `60950-60999` (Event ID Allocation).
3. The check reports `FailureStatus` for an unreadable tenant list and counts a tenant that does not route to its own database as failed through its probe (the fail-closed rules), proven in the Phase 2 tests.
4. The follow-ups of Next Steps are already open as issues (#5067, #5072 to #5075).

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT: Issue #5011, plan docs/plans/tenant-database-health-implementation-plan-5011.md, Cross-Cutting Integration Matrix. Phases 1 to 6 are merged.
TASK: Verify, with the merged code, that every row of the matrix marked Include is implemented and tested, and that no tenant id, connection string, EncinaError.Message or exception message can reach the health result, the data dictionary or a log. Report each gap as an issue; do not widen the pull requests.
KEY RULES: No new Meter, ActivitySource or EventId in this feature (the follow-up issue owns them). Counts only in the data dictionary. A deferral is an issue, never a TODO.
REFERENCE FILES: docs/plans/tenant-database-health-implementation-plan-5011.md (matrix); docs/architecture/adr/054-observability-conventions-and-trace-propagation.md; docs/engineering/eventid-block-registry.md
```

</details>

### Phase 8: Testing

> **Goal**: Every flag reaches its target for every new file, for all 10 providers.

<details>
<summary>Tasks</summary>

1. **Unit** (`tests/Encina.UnitTests/Tenancy/`, `.../<Provider>/Health/`): the check, the window, the validator, the registration, the base probe (with a fake `DbConnection`) and each provider probe's `Left` path.
2. **Guard** (one file per package folder, like the existing tests: `tests/Encina.GuardTests/Tenancy/`, `.../ADO/<Db>/Tenancy/`, `.../Dapper/<Db>/Tenancy/`, `.../EntityFrameworkCore/Tenancy/`, `.../MongoDB/Tenancy/`): null `services`, null constructor arguments of the public check; blank `tenantId` through the registered probe; the nullable `configure` accepted, and a valid-result case per registration method so the registration lines are reached. Internal types (window, validator, base probe) have no `InternalsVisibleTo` for `Encina.GuardTests`, so their guard target is 0 with that reason.
3. **Contract** (`tests/Encina.ContractTests/Database/Tenancy/`): `TenantDatabaseProbeContractTests` run for all 8 implementations through the real registrations (required because Design Choice 5 adds a public interface).
4. **Property** (`tests/Encina.PropertyTests/Infrastructure/Tenancy/`): status as a function of the counts; the window visits every tenant within `ceil(N / max)` runs for any tenant set; no tenant id in the result.
5. **Integration** (`tests/Encina.IntegrationTests`): 3 ADO.NET, 3 Dapper, 2 running EF Core (SQL Server, PostgreSQL) plus 1 skipped EF Core MySQL class (#2086) and 1 MongoDB test classes on the shared `[Collection]` fixtures, plus one end-to-end test of the check over a real SQL Server tenant database with a second tenant pointing at a stopped database, expecting Degraded (its own pull request, H11). Never a `.md` justification for these (`AGENTS.md` section 9).
6. **Load and benchmark**: not implemented, with `.md` justification files (`tests/Encina.LoadTests/Tenancy/TenantDatabasesHealthCheck.md`, `tests/Encina.BenchmarkTests/Tenancy/TenantDatabasesHealthCheck.md`): a health check runs on a probe interval, is bounded by `MaxTenantsPerProbe` and has no hot path.
7. The DI proof (`ValidateOnBuild`, `ValidateScopes`) per provider registration method.

</details>

<details>
<summary>Prompt for AI Agents — Phase 8</summary>

```text
CONTEXT: Issue #5011, plan docs/plans/tenant-database-health-implementation-plan-5011.md, Estimated File Count (per-flag targets). Each pull request carries the tests of its own files; this phase is the checklist that the whole feature is covered for all 10 providers.
TASK: Before each pull request is pushed, run the flags of its package and compare with the manifest: dotnet test tests\Encina.<Flag>Tests --collect "XPlat Code Coverage" --results-directory artifacts\coverage\<Flag>Tests, then dotnet run --file .github/scripts/coverage-report.cs -- --input artifacts/coverage --output artifacts/coverage-report and --check-justifications. Run the crap-gate table locally for the changed methods.
KEY RULES: Tests execute real package code (no reflection-only tests). Shouldly through Encina.Testing.Shouldly; builders for test data; no Thread.Sleep; FakeTimeProvider for the clock. Integration tests: shared [Collection] fixtures only, [Trait("Category", "Integration")], [Trait("Database", "<Db>")], ClearAllDataAsync in InitializeAsync. A bug-free feature carries no regression test, but every fail-closed rule has one test that fails when the rule is removed.
REFERENCE FILES: tests/Encina.UnitTests/Tenancy/TenantHealthCheckTests.cs; tests/Encina.ContractTests/Database/Tenancy/TenancyContractTests.cs; tests/Encina.IntegrationTests/ADO/SqlServer/Tenancy/; .github/coverage-manifest/Encina.Tenancy.json
```

</details>

### Phase 9: Documentation and Finalization (pull request H10)

> **Goal**: The guide, the feature page and the finishing checks.

<details>
<summary>Tasks</summary>

1. XML doc comments with `<summary>`, `<remarks>`, `<param>`, `<returns>` and `<example>` on every new public API (written with the code, Phases 1 to 6).
2. `changelog.d/5011-tenant-databases-health-check.added.md`: the new check and the eight probes (created in H1a and extended in later pull requests, `mechanical-fixer`).
3. `docs/guides/health-checks.md`: the tenant databases check (registration, options, the aggregate and its counts, the rotating window, the meaning of Degraded, the misconfigured-tenant rule, that a removed tenant is a transient Degraded, that tags cannot be chosen per check and `FailureStatus` is the knob, the EF Core delegate, the MongoDB limit, and that the result describes only the current window) and `docs/features/multi-tenancy.md`: a short section linking to it (`docs-writer`, which runs `docs-reviewer`). Reconcile with the #907 plan so the guide is edited once.
4. No `ROADMAP.md` change (no milestone moves), no `docs/INVENTORY.md` change (no new package), no package README (`src/Encina.Tenancy` has none), no ADR (no new architectural pattern; the decisions live in this plan).
5. Build verification: `dotnet build --configuration Release` with 0 errors and 0 warnings; test verification: `dotnet test`; every flag reaches its target in `.github/coverage-manifest/{Package}.json`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 9</summary>

```text
CONTEXT: Issue #5011, plan docs/plans/tenant-database-health-implementation-plan-5011.md. Phases 1 to 6 are merged; the code and the public API are final.
TASK: Document the tenant databases health check in docs/guides/health-checks.md and docs/features/multi-tenancy.md with the encina-docs skill: one Diataxis quadrant per page, junior-readable English, identifiers verified in src/, no hand-typed coverage figures, a short example of registration (AddEncinaTenancy, the provider's WithTenancy method, AddEncinaADOTenantDatabaseProbe or the provider's equivalent, AddEncinaTenantDatabasesHealthCheck).
KEY RULES: Only docs-writer edits pages under docs/. State the limits plainly: counts only, a window not every tenant, MongoDB proves only that the shared cluster answers and the tenant is routed by configuration, EF Core needs the options delegate. No emojis; links to the plan and ADR-054.
REFERENCE FILES: docs/guides/health-checks.md; docs/features/multi-tenancy.md; docs/plans/health-checks-docs-implementation-plan-907.md; .claude/skills/encina-docs/SKILL.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Provision | Use in this feature |
|--------|-----------|---------------------|
| `AGENTS.md` section 3 | Fail closed; `EncinaError.Message` never reaches health results; asynchronous database calls with a token; `TimeProvider`; registration completeness with `ValidateOnBuild`; errors not swallowed in background infrastructure | Design Choices 7, 9, 10 (Dilemma), 11 |
| `AGENTS.md` section 5 | All 10 database providers; provider coherence | Provider matrix, Design Choices 3, 5, 12 |
| ADR-018 | The 12 cross-cutting functions | Cross-Cutting Integration Matrix |
| ADR-054 D4 | Tenant id is a span attribute and metric tag; its cardinality risk is documented (#906) | Design Choice 1; counts only |
| ADR-062 | An `ErrorCategory` is chosen where an `EncinaError` is created | Design Choices 1 and 5 (no new error under option A) |
| ADR-021 and `docs/engineering/eventid-block-registry.md` | EventIds registered first, 10000+ zone | Event ID Allocation (none used) |
| Kubernetes probes (#454) | Readiness probes consume Unhealthy, not Degraded | Design Choice 8 |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `EncinaHealthCheck` | `src/Encina.Messaging/Health/EncinaHealthCheck.cs:33` | The check derives from it: an exception becomes Unhealthy with the exception type only; `MergeTags` keeps custom tags and `encina` |
| `HealthCheckResult`, `HealthStatus` (Unhealthy 0, Degraded 1, Healthy 2) | `src/Encina.Messaging/Health/HealthCheckResult.cs` | The aggregated result with a counts-only data dictionary |
| `ProviderHealthCheckOptions` | `src/Encina.Messaging/Health/ProviderHealthCheckOptions.cs` | Model for `Timeout` (5 s), `Name`, `Tags`, `FailureStatus`; not reused as a type (Design Choice 10) |
| Composite `encina` entry | `src/Encina.AspNetCore/Health/HealthCheckBuilderExtensions.cs:70`, `CompositeEncinaHealthCheck.cs` | How the typed singleton reaches ASP.NET |
| `TenantHealthCheck` and its `AddEncinaTenancy` bridge | `src/Encina.Tenancy/Health/TenantHealthCheck.cs`; `src/Encina.Tenancy.AspNetCore/Health/HealthCheckBuilderExtensions.cs:36` | Sibling check; same folder and `DefaultName` style; the bridge is the follow-up of Next Steps |
| `ITenantStore.GetAllTenantsAsync` | `src/Encina.Tenancy/Abstractions/ITenantStore.cs:84` | Tenant enumeration (no paging, no ordering, no filter) |
| `TenantInfo` | `src/Encina.Tenancy/Abstractions/TenantInfo.cs:68,90` | Filter on `Strategy`; `HasDedicatedDatabase` separates a misconfigured tenant |
| `AddEncinaTenancy`, `MultiTenancyMarker` | `src/Encina.Tenancy/ServiceCollectionExtensions.cs` | Registers the store; the validator requires the store |
| ADO.NET and Dapper `ITenantConnectionFactory` | `src/Encina.ADO.<P>/Tenancy/TenantConnectionFactory.cs:104`; `src/Encina.Dapper.<P>/Tenancy/TenantConnectionFactory.cs:77` | Connection source for six probes; registered by the `With Tenancy` methods |
| `TenantDbContextFactory<TContext>` | `src/Encina.EntityFrameworkCore/Tenancy/TenantDbContextFactory.cs:96` | Context source of the EF Core probe |
| `TenantAwareMongoCollectionFactory`, `IMongoCollectionFactory` | `src/Encina.MongoDB/Tenancy/TenantAwareMongoCollectionFactory.cs:95`; `Tenancy/TenancyServiceCollectionExtensions.cs:80` | Collection source of the MongoDB probe |
| `DatabaseHealthCheck`, `EntityFrameworkCoreHealthCheck`, `MongoDbHealthCheck` | `src/Encina.Messaging/Health/DatabaseHealthCheck.cs:97`; `src/Encina.EntityFrameworkCore/Health/EntityFrameworkCoreHealthCheck.cs:42`; `src/Encina.MongoDB/Health/MongoDbHealthCheck.cs:56` | `SELECT 1`, `CanConnectAsync` and `ping` patterns with a timeout |
| Options validators with `ValidateOnStart` | `src/Encina.Cdc.MySql/ServiceCollectionExtensions.cs:47`; `MySqlCdcOptionsValidator.cs` | Validator pattern |
| `IServiceProviderIsService` startup check | `src/Encina.Security.ABAC/ServiceCollectionExtensions.cs:278`; `src/Encina.Messaging/Recoverability/DelayedRetryStartupCheck.cs` | Registration-order independent check that the probe, the store and the tenant provider exist |
| Persistent tenant store plan | `docs/plans/tenant-store-persistent-implementation-plan-596.md` | A database-backed `ITenantStore` makes the full-list read per run a real query (follow-up 1) |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Tenancy` | none under this plan | No `[LoggerMessage]` in this feature (Cross-Cutting row 3, deferred). Free slot recorded for the follow-up: `60950-60999` of the Observability and platform block (60000-60999), checked on 2026-12-10: absent from `src/Encina/Diagnostics/EventIdRanges.cs` and `docs/engineering/eventid-block-registry.md` on `origin/main`, and not claimed by any plan on `main` or on any `origin/docs/*` branch (the highest claim found is `60900-60949` in the plan of #5010 on its branch). Re-check right before the code pull request of the follow-up |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| New source | 23 | `Encina.Tenancy` 7 (interface, check, options, validator, window, base probe, registration); 8 provider packages x 2 (probe, registration extension) = 16 |
| New tests | 45 | Unit 13 (5 in `Encina.Tenancy`: check, window, validator, registration, base probe; 8 provider probes), guard 9 (one per package folder), contract 9 (base + 8), property 1, integration 12 (3 ADO.NET, 3 Dapper, 3 EF Core of which MySQL is skipped, 1 MongoDB, 1 end-to-end of the check, 1 shared test context), justification files 2 (load, benchmark) |
| `PublicAPI.Unshipped.txt`, manifests, changelog | 19 | 9 packages x (`PublicAPI.Unshipped.txt` + manifest) = 18 (`Encina.Tenancy` and the 8 provider packages), plus 1 changelog fragment; all through `mechanical-fixer` |
| Documentation | 2 | `docs/guides/health-checks.md`, `docs/features/multi-tenancy.md` (`docs-writer`) |

| PR | Content | Files | Lines (est.) |
|----|---------|-------|--------------|
| H1a | Phase 1: interface, options, validator, window, unit tests of window and validator, `PublicAPI`, manifest, changelog | 9 | ~500 |
| H1b | Phase 2: check, registration, unit, DI, property and guard tests, `PublicAPI` and manifest edits | 8 | ~650 |
| H2 | Base probe, ADO.SqlServer probe and registration, base unit test, probe unit test, guard, contract base and derived class, integration, `PublicAPI`, 2 manifests | 12 | ~650 |
| H3, H4 | ADO.PostgreSQL, ADO.MySQL (one pull request each) | 8 each | ~330 each |
| H5 to H7 | Dapper.SqlServer, Dapper.PostgreSQL, Dapper.MySQL (one pull request each) | 8 each | ~330 each |
| H8 | EF Core probe, private factory holder, registration, unit, guard, contract, 3 integration classes (MySQL skipped), test context, `PublicAPI`, manifest | 13 | ~650 |
| H9 | MongoDB probe, registration, unit, guard, contract, integration, `PublicAPI`, manifest | 8 | ~350 |
| H10 | Documentation and the two justification files | 4 | ~250 |
| H11 | The end-to-end integration test of the check over a real SQL Server tenant database | 1 | ~150 |

The pull request totals count a file once per pull request that touches it (the `Encina.Tenancy` manifest and `PublicAPI` are touched by H1a, H1b and H2), so they exceed the category table. Every pull request builds and passes alone and stays under 15 files and 1,500 lines; the pull request of this plan is one file. H3 to H7 have the same shape but each adds new logic per package, so they are not a declared identical sweep. Per-file coverage targets (per flag, written to the package manifests; the changed methods reach full line coverage for the CRAP gate; the exact figures are set against the measured baseline of each pull request, which is zero for new files):

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `Encina.Tenancy/Health/TenantDatabasesHealthCheck.cs` | 95 | 20 | 0 | 40 | 55 | Every status branch, the failure paths and the window advance run with fake probes and `FakeTimeProvider`; guard reaches only the constructor lines; the property test covers the aggregation; integration runs the check over real databases; the class adds no interface of its own to pin |
| `Encina.Tenancy/Health/TenantDatabasesHealthCheckOptions.cs` | 100 | 0 | 0 | 0 | 0 | Defaults are read in unit tests; a plain options class has no guard clause, so a guard test reaches none of its lines |
| `Encina.Tenancy/Health/TenantDatabasesHealthCheckOptionsValidator.cs` | 100 | 0 | 0 | 0 | 0 | Every rule is a unit test; the type is internal and `Encina.Tenancy` grants no `InternalsVisibleTo` to `Encina.GuardTests` |
| `Encina.Tenancy/Health/TenantProbeWindow.cs` | 100 | 0 | 0 | 70 | 0 | Pure logic with unit and property tests; internal type without `InternalsVisibleTo` for `Encina.GuardTests` |
| `Encina.Tenancy/Health/ITenantDatabaseProbe.cs` | 0 | 0 | 0 | 0 | 0 | An interface with no executable code; its contract is tested through the eight implementations |
| `Encina.Tenancy/Health/ConnectionTenantDatabaseProbe.cs` | 95 | 0 | 60 | 0 | 80 | A fake `DbConnection` drives open, closed, failing and cancelled paths; contract and integration reach it through six probes; internal, so no guard target |
| `Encina.Tenancy/Health/TenantDatabasesHealthCheckServiceCollectionExtensions.cs` | 100 | 100 | 0 | 0 | 0 | The DI test builds the provider with `ValidateOnBuild` and `ValidateScopes`; guard covers null `services` and the nullable `configure` |
| Each ADO.NET and Dapper `Health/TenantDatabaseProbe.cs` (6) | 100 | 0 | 60 | 0 | 85 | The class is a constructor and one delegating call, so a substituted factory returning a fake connection reaches all of it in unit tests (the connection work is in the base); contract reaches it through the registration; internal type with no `InternalsVisibleTo` for `Encina.GuardTests` |
| `Encina.EntityFrameworkCore/Health/TenantDatabaseProbe.cs` and its factory holder | 90 | 30 | 60 | 0 | 85 | The EF Core in-memory provider drives the success, `Left` and failure paths in unit tests; the package grants `InternalsVisibleTo` to `Encina.GuardTests`, which reaches the constructor and the blank-id guard only (a minority of the file); the MySQL integration class is skipped (#2086), so the integration target is measured on SQL Server and PostgreSQL |
| `Encina.MongoDB/Health/TenantDatabaseProbe.cs` | 90 | 30 | 60 | 0 | 85 | Substituted store, factory and database drive every branch in unit tests; the package grants `InternalsVisibleTo` to `Encina.GuardTests`, which reaches the constructor and the blank-id guard only |
| Each `TenantDatabaseProbeServiceCollectionExtensions.cs` (8) | 100 | 100 | 0 | 0 | 0 | Registration and `ValidateOnBuild` DI test (with a negative case); guard covers the null arguments and a valid-result test that reaches the registration lines |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
You are implementing issue #5011 - a health check for the databases of tenants that have their own database - in twelve small pull requests (H1a, H1b, H2 to H11). If the plan has a Maintainer Decisions section, read the answers to the Dilemmas first; the plan is docs/plans/tenant-database-health-implementation-plan-5011.md.

PROJECT CONTEXT:
- Encina is a .NET 10 / C# 14 library; pre-1.0, no backward compatibility, best solution always. Edit source only with the Edit/Write tools; PublicAPI.Unshipped.txt, coverage manifests and changelog fragments through mechanical-fixer; documentation through docs-writer.
- The feature is provider-dependent: ADO.NET x3, Dapper x3, EF Core x3 (one package), MongoDB. Every provider must have a probe (AGENTS.md section 5).
- Fail closed (AGENTS.md section 3): an unreadable tenant list reports FailureStatus; the check does not pre-filter tenants: each probe returns false without connecting for a tenant that does not route to its own database (MongoDB routes by pattern, so it needs no connection string); a result never carries a tenant id, a connection string, an EncinaError.Message or an exception message.

IMPLEMENTATION OVERVIEW:
1. H1a and H1b (Encina.Tenancy): ITenantDatabaseProbe, TenantDatabasesHealthCheckOptions and validator, TenantProbeWindow (H1a); TenantDatabasesHealthCheck, AddEncinaTenantDatabasesHealthCheck, tests with fake probes (H1b).
2. H2 to H4: ConnectionTenantDatabaseProbe (open if closed, SELECT 1) and the ADO.NET probes; contract test base.
3. H5 to H7: the Dapper probes (the factory returns a closed connection).
4. H8: the generic EF Core probe (CanConnectAsync, a required delegate, a probe-private factory; the MySQL integration class is skipped, #2086). H9: the MongoDB probe (ping, fail closed on misrouting). H10: the guide. H11: the end-to-end test.

KEY PATTERNS:
- One IServiceScope per probed tenant (the factories are scoped); the check is a singleton holding IServiceScopeFactory and TimeProvider.
- Timeout: new CancellationTokenSource(timeout, timeProvider) linked to the caller's token; after Task.WhenAll the check calls ThrowIfCancellationRequested; a tenant whose own timeout source fired is a failed probe and counts in timed_out; the cursor is written when the window is selected.
- TryAddEnumerable(ServiceDescriptor.Singleton<IEncinaHealthCheck, T>()) with a type-based descriptor; TryAddScoped for probes and the factories they resolve; IValidateOptions with ValidateOnStart and IServiceProviderIsService.
- Tests execute real package code: contract tests resolve the probe from the real registration; integration tests use shared [Collection] fixtures; DI test with ValidateOnBuild and ValidateScopes.

REFERENCE FILES:
- src/Encina.Tenancy/Health/TenantHealthCheck.cs, Abstractions/ITenantStore.cs, Abstractions/TenantInfo.cs
- src/Encina.Messaging/Health/EncinaHealthCheck.cs, DatabaseHealthCheck.cs
- src/Encina.ADO.SqlServer/Tenancy/TenantConnectionFactory.cs, src/Encina.Dapper.SqlServer/Tenancy/TenantConnectionFactory.cs
- src/Encina.EntityFrameworkCore/Tenancy/TenantDbContextFactory.cs, src/Encina.MongoDB/Tenancy/TenantAwareMongoCollectionFactory.cs, src/Encina.MongoDB/Health/MongoDbHealthCheck.cs
- tests/Encina.ContractTests/Database/Tenancy/TenancyContractTests.cs
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | A health result is real time; caching a probe would hide a failure. |
| 2 | OpenTelemetry | ❌ N/A | No span and no metric of its own: the result carries counts, and a tenant id as a metric tag carries the cardinality risk ADR-054 D4 documents. |
| 3 | Structured Logging | ⏭️ Defer | The aggregate cannot name the failing tenant (Design Choice 1), so an operator has no way to find it; a follow-up logs each failed tenant (id as a log property, never a metric tag; exception type through `ForLogging()`) with EventIds in the free slot `60950-60999`. The issue marks this N/A; the plan differs and defers it to #5074, "[DEBT] Tenant database health check does not log which tenant database fails". |
| 4 | Health Checks | ✅ Include | This is the feature: Phases 1 and 2, the eight probes of Phases 3 to 6. |
| 5 | Validation | ✅ Include | The options validator (`MaxTenantsPerProbe` positive, `Timeout` positive, `FailureStatus` not Healthy, probe, store and tenant provider registered) with `ValidateOnStart`, and guard clauses (Phases 1 and 2). |
| 6 | Resilience | ✅ Include | A per-tenant timeout; no retry, because a probe must report what is true now. |
| 7 | Distributed Locks | ❌ N/A | Each instance probes on its own, the cursor is per instance, and no shared state is written. |
| 8 | Transactions | ❌ N/A | A connectivity check; nothing is written. |
| 9 | Idempotency | ❌ N/A | A probe is read-only and repeatable. |
| 10 | Multi-Tenancy | ✅ Include | This is a tenant feature: it enumerates the store, filters on the isolation strategy and routes through the tenant factories (Phases 1 to 6). |
| 11 | Module Isolation | ❌ N/A | Not module-scoped: tenants are cross-module. |
| 12 | Audit Trail | ❌ N/A | An infrastructure probe that changes no state and reads no personal data. |

Follow-ups of deferred or discovered items: (a) paged or filtered tenant enumeration (`ITenantStore.GetAllTenantsAsync` reads the full list on every run; with the persistent store of #596 that is a table read), #5073, "[DEBT] ITenantStore has no filtered or paged enumeration; every tenant probe reads the full tenant list"; (b) failing-tenant logging, #5074, "[DEBT] Tenant database health check does not log which tenant database fails" (row 3); (c) the `Encina.Tenancy.AspNetCore` builder extension, #5075, "[DEBT] Encina.Tenancy.AspNetCore has no builder extension for the tenant databases health check", for a named per-check registration like `AddEncinaTenancy`; (d) a per-tenant `IMongoClient`, #5072, "[DEBT] MongoDB TenantAwareMongoCollectionFactory ignores the host and credentials of a tenant connection string" (Design Choice 3); (e) a bug found while reading the ADO.NET factories, #5067, "[BUG] ADO.NET TenantConnectionFactory does not dispose the connection when OpenAsync fails" (a failed `OpenAsync` leaves the new connection undisposed; Phase 3 task 6).

---

## Prerequisites & Dependencies

### Required Prerequisites

| Prerequisite | Status | Notes |
|--------------|--------|-------|
| `Encina.Tenancy` store, `TenantInfo`, `TenantIsolationStrategy` | Merged | The enumeration and the filter |
| The provider tenancy factories (ADO.NET x3, Dapper x3, `TenantDbContextFactory`, `TenantAwareMongoCollectionFactory`) | Merged | The probes use them unchanged |
| `EncinaHealthCheck`, `HealthCheckResult`, `IEncinaHealthCheck` | Merged | `Encina.Messaging` |

### Recommended (Not Blocking)

| Item | Notes |
|------|-------|
| #181 | Its plan defers this feature (Design Choice 3); no code dependency |
| #907 | The guide page `docs/guides/health-checks.md` may be restructured there; H10 follows whatever is merged |
| #596 | A persistent `ITenantStore` raises the value of the filtered-enumeration follow-up |

---

## Next Steps

1. The five follow-ups are open: #5067 "[BUG] ADO.NET TenantConnectionFactory does not dispose the connection when OpenAsync fails", #5072 "[DEBT] MongoDB TenantAwareMongoCollectionFactory ignores the host and credentials of a tenant connection string", #5073 "[DEBT] ITenantStore has no filtered or paged enumeration; every tenant probe reads the full tenant list", #5074 "[DEBT] Tenant database health check does not log which tenant database fails" and #5075 "[DEBT] Encina.Tenancy.AspNetCore has no builder extension for the tenant databases health check".
2. When work on #5011 starts, the orchestrator re-checks every Design Choice against `origin/main`, runs `adversarial-reviewer` on the Settled and Trivial entries (6, 7, 9, 11, 12), and asks the maintainer the Dilemmas (1 to 5, 8, 10 and 13); the answers go into a `## Maintainer Decisions` section placed last, and `needs-decision` is removed.
3. Brief and run H1a, then H1b, then H2 (it unblocks H3 to H7 and H9); H8 depends only on H1a and H1b; H11 after H2.
4. After H10, close #5011 with the measured per-flag coverage of every new file against its target.

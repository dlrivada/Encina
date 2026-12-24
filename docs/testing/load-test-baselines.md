# Load Test Performance Baselines

This document describes the expected performance characteristics for all load test categories across all providers.

## Categories Overview

Encina load tests are organized into five categories:

| Category | Description | Providers | Scenarios |
|----------|-------------|-----------|-----------|
| **Database** | Transaction management, tenancy, read/write separation | 13 DB providers | UoW, Tenancy, ReadWrite |
| **Messaging** | In-memory pub/sub, dispatcher patterns | inmemory | InMemoryBus, Dispatcher |
| **Caching** | Memory cache, Redis, hybrid L1/L2 | memory, redis, hybrid | Throughput, Concurrent, Eviction |
| **Locking** | Distributed lock coordination | inmemory, redis, sqlserver | Contention, Renewal, Timeout |
| **Brokers** | Message broker pub/sub | rabbitmq, kafka, nats, mqtt | Publish, Consume, Partition |
| **Compliance** | GDPR Lawful Basis validation under concurrency | inmemory | Registry, LIA Store, Pipeline |
| **Audit Marten** | Temporal encryption under concurrent audit recording | InMemory key provider | Encrypt throughput, latency percentiles |
| **Security Audit** | Audit pipeline write/query/purge under concurrency | InMemoryOperationAuditStore | ConcurrentWrites, WriteAndQuery, Burst, Retention |
| **CDC** | Change Data Capture processor throughput | InMemory connector | HighThroughput, BurstProcessing, MixedOperations |

---

# Database Load Tests

The Encina database load tests exercise three key features under concurrent load:

1. **Unit of Work (UoW)** - Transaction management and coordination
2. **Multi-Tenancy** - Tenant isolation and context switching
3. **Read/Write Separation** - Replica distribution and load balancing

## Expected Throughput by Provider

### Provider Performance Comparison

| Provider | Category | Expected Ops/Sec | Mean Latency | P95 Latency |
|----------|----------|------------------|--------------|-------------|
| `ado-sqlserver` | ADO.NET | 1,000+ | <45ms | <180ms |
| `ado-postgresql` | ADO.NET | 1,200+ | <40ms | <160ms |
| `ado-mysql` | ADO.NET | 1,100+ | <42ms | <170ms |
| `dapper-sqlserver` | Dapper | 900+ | <48ms | <190ms |
| `dapper-postgresql` | Dapper | 1,100+ | <42ms | <170ms |
| `dapper-mysql` | Dapper | 1,000+ | <45ms | <180ms |
| `efcore-sqlserver` | EF Core | 800+ | <50ms | <200ms |
| `efcore-postgresql` | EF Core | 1,000+ | <45ms | <180ms |
| `efcore-mysql` | EF Core | 900+ | <48ms | <190ms |
| `mongodb` | MongoDB | 1,200+ | <35ms | <120ms |

### Provider Category Comparison (Same Database)

For SQL Server operations, comparing provider overhead:

| Provider | Overhead | Best For |
|----------|----------|----------|
| ADO.NET | Minimal (~1%) | Maximum performance, raw SQL control |
| Dapper | Low (~5%) | Balance of performance and productivity |
| EF Core | Moderate (~15%) | Rich ORM features, change tracking |

## Feature-Specific Thresholds

### Unit of Work Scenarios

| Scenario | Min Throughput | Max Latency | Error Rate |
|----------|----------------|-------------|------------|
| `uow-concurrent-transactions` | 500 ops/sec | 75ms mean | <2% |
| `uow-rollback-under-load` | 300 ops/sec | 100ms mean | <5% |
| `uow-connection-pool-pressure` | 200 ops/sec | 150ms mean | <1% |

**Notes:**

- Transaction overhead adds 10-30% latency compared to non-transactional operations
- Rollback scenarios intentionally fail some operations (not counted as errors)
- Pool pressure tests may show higher latency due to connection wait times

### Multi-Tenancy Scenarios

| Scenario | Min Throughput | Max Latency | Error Rate |
|----------|----------------|-------------|------------|
| `tenancy-isolation` | 1,000 ops/sec | 40ms mean | 0% |
| `tenancy-context-switching` | 800 ops/sec | 50ms mean | 0% |

**Notes:**

- Tenant isolation must have **zero tolerance** for cross-tenant data access
- Context switching tests verify `AsyncLocal<T>` isolation across async boundaries
- 100 tenants simulated by default

### Read/Write Separation Scenarios

| Scenario | Min Throughput | Max Latency | Distribution |
|----------|----------------|-------------|--------------|
| `readwrite-replica-distribution` | 1,500 ops/sec | 30ms mean | <15% deviation |
| `readwrite-roundrobin-validation` | 1,500 ops/sec | 30ms mean | <5% deviation |
| `readwrite-leastconnections-validation` | 1,200 ops/sec | 40ms mean | Variable |

**Notes:**

- Round-robin should achieve near-perfect distribution (deviation <5%)
- Least-connections distribution varies based on actual load patterns
- Read-only operations should be significantly faster than writes

## MongoDB-Specific Considerations

### Replica Set Requirements

MongoDB transactions require a replica set configuration. The load tests use:

- Single-node replica set for testing (via Testcontainers)
- Production deployments should use 3+ node replica sets

### Transaction Limitations

| Feature | MongoDB Support |
|---------|-----------------|
| Multi-document transactions | Requires replica set |
| Read/Write separation | Native read preference support |
| Connection pooling | Managed by driver (not traditional IDbConnection) |

### Expected Performance

```
MongoDB operations (replica set):
- Insert: 1,500-2,000 ops/sec
- Read (count): 3,000-5,000 ops/sec
- Transaction commit: 800-1,200 ops/sec
```

## Factors Affecting Performance

### Connection Pool Configuration

| Factor | Impact | Recommendation |
|--------|--------|----------------|
| Pool size too small | Connection wait times | Match pool size to max concurrent users |
| Pool size too large | Memory overhead | Start with 10-20, scale as needed |
| Connection lifetime | Stale connections | 5-10 minute lifetime |

### Transaction Isolation Levels

| Level | Performance | Consistency |
|-------|-------------|-------------|
| Read Uncommitted | Fastest | Dirty reads possible |
| Read Committed | Fast | Default for most databases |
| Repeatable Read | Moderate | Locks held longer |
| Serializable | Slowest | Maximum consistency |

### Network Latency

| Scenario | Expected Latency |
|----------|------------------|
| Local Docker container | <1ms |
| Same datacenter | 1-5ms |
| Cross-region | 50-200ms |

## Running Load Tests

### Local Development

```bash
# Default ping workload (send_flow)
dotnet run --project tests/Encina.NBomber/Encina.NBomber.csproj -- \
    --scenario send-burst \
    --duration 00:02:00

# Distributed locking, in-memory provider
dotnet run --project tests/Encina.NBomber/Encina.NBomber.csproj -- \
    --scenario locking \
    --locking-provider inmemory \
    --duration 00:01:00
```

```bash
# Database scenarios: the scenario name selects the function, --provider is required
dotnet run --project tests/Encina.NBomber/Encina.NBomber.csproj -- \
    --scenario db-uow \
    --provider efcore-postgresql
```

`--scenario db-uow` runs the Unit of Work scenarios, `db-tenancy` the Tenancy scenarios and `db-readwrite` the Read/Write separation scenarios. `--provider` is required for these names and may be a comma-separated list; a missing or unrecognised value exits with code 2 and prints `Valid providers: ...`. The 10 providers are `ado`, `dapper` and `efcore` with `sqlserver`, `postgresql` and `mysql`, plus `mongodb` (`db-readwrite` with `mongodb` is rejected before any container starts, exit code 2 naming the provider, because it has no read/write separation). SQLite is outside the provider matrix (ADR-024). Each provider starts its own Testcontainers container, so a Docker host is required; if any requested provider fails to initialise, the run fails with exit code 1 naming the provider(s) and releases the containers that did start, and a run that builds zero scenarios also exits with code 1. `db-all` stays unknown (exit 2) and `--feature` was removed. `--duration` and `--warmup` are not honoured by the three database scenario factories yet: each scenario has its own hard-coded load simulation and none has a warmup (most inject at a fixed rate for one minute; the Unit of Work stress scenario injects for two minutes, and the tenant isolation scenario keeps up to 50 copies constant for two minutes). `db-tenancy` creates its `load_test_tenants` table itself when a relational provider (PostgreSQL, SQL Server or MySQL) is initialised, together with an index on the tenant column. A run exits with code 1 if any scenario has no successful request, because that scenario measured nothing. The profiles `tests/Encina.LoadTests/profiles/nbomber.database-*.json` do not load today (the `providers` JSON array does not deserialize into a string, exit 1, tracked as a follow-up), so `--profile` and the `--nbomber` alias do not work for the database scenarios; pass `--scenario` and `--provider` on the command line.

### .github/ci/CD

Database load tests run:

- **Schedule**: Every Saturday at 2:00 AM UTC
- **Manual**: Via workflow dispatch with provider selection

Results are uploaded as artifacts per provider.

## Interpreting Results

### Success Criteria

1. **Throughput**: Above minimum threshold for provider/feature
2. **Latency**: Below maximum threshold (mean and P95)
3. **Error Rate**: Below maximum allowed (varies by scenario)
4. **Distribution**: Within acceptable deviation (for read/write scenarios)

### Common Issues

| Symptom | Likely Cause | Solution |
|---------|--------------|----------|
| Low throughput | Container resource limits | Increase Docker resources |
| High P99 latency | GC pauses | Profile memory allocation |
| Connection timeouts | Pool exhaustion | Increase pool size or reduce concurrency |
| Transaction failures | Lock contention | Review isolation level |

## Related Files (Database)

- `tests/Encina.NBomber/Scenarios/Database/` - Scenario implementations
- `tests/Encina.LoadTests/profiles/nbomber.database-*.json` - Profile configurations
- `.github/ci/nbomber-database-thresholds.json` - CI threshold configurations

---

# Messaging Load Tests

The messaging load tests exercise the in-memory message bus and dispatcher patterns.

## Messaging Feature Comparison

| Feature | Target Throughput | Target Latency | Use Case |
|---------|-------------------|----------------|----------|
| **InMemoryBus** | 1,000+ ops/sec | <10ms mean | High-throughput pub/sub within process |
| **Dispatcher** | 500+ ops/sec | <25ms mean | DI-resolved handlers with pipeline behaviors |

## InMemoryBus Scenarios

| Scenario | Description | Min Throughput | Max Latency |
|----------|-------------|----------------|-------------|
| `inmemory-concurrent-publish` | High-rate message publishing | 1,000 ops/sec | 10ms mean |
| `inmemory-handler-registration` | Concurrent subscribe/unsubscribe | 500 ops/sec | 20ms mean |
| `inmemory-handler-execution` | Multiple handlers per message type | 800 ops/sec | 15ms mean |

**Notes:**

- InMemoryBus uses lock-free `ConcurrentDictionary` for subscriptions
- Handler registration is thread-safe for concurrent access
- Multiple handlers can be registered for the same message type

## Dispatcher Scenarios

| Scenario | Description | Min Throughput | Max Latency |
|----------|-------------|----------------|-------------|
| `dispatcher-parallel-throughput` | Parallel notification dispatch | 500 ops/sec | 25ms mean |
| `dispatcher-sequential-throughput` | Sequential notification dispatch | 400 ops/sec | 30ms mean |
| `dispatcher-pipeline-overhead` | Pipeline behavior chain overhead | 600 ops/sec | 15ms mean |

**Notes:**

- Parallel dispatch uses `Task.WhenAll` for concurrent handler execution
- Sequential dispatch executes handlers one-by-one (predictable ordering)
- Pipeline behaviors add ~1-2ms per behavior in the chain

## Related Files (Messaging)

- `tests/Encina.NBomber/Scenarios/Messaging/` - Scenario implementations
- `.github/ci/nbomber-messaging-thresholds.json` - CI threshold configurations

---

# Caching Load Tests

The caching load tests exercise memory cache, Redis cache, and hybrid (L1/L2) caching.

## Provider Performance Comparison

| Provider | Target Throughput | Target Latency | Description |
|----------|-------------------|----------------|-------------|
| **memory** | 10,000+ ops/sec | <2ms mean | In-memory cache, zero network overhead |
| **redis** | 5,000+ ops/sec | <10ms mean | Redis container with serialization |
| **hybrid** | 8,000+ ops/sec | <5ms mean | L1 memory + L2 Redis fallback |

## Memory Cache Scenarios

| Scenario | Description | Min Throughput | Notes |
|----------|-------------|----------------|-------|
| `memory-get-set-throughput` | High-rate read/write (100B-10KB values) | 5,000 ops/sec | Varying value sizes |
| `memory-concurrent-access` | Thread-safe operations on same keys | 3,000 ops/sec | GetOrSet, Exists operations |
| `memory-eviction-pressure` | Behavior under size limits | 1,000 ops/sec | Some eviction expected |

## Redis Cache Scenarios

| Scenario | Description | Min Throughput | Notes |
|----------|-------------|----------------|-------|
| `redis-get-set-throughput-redis` | Read/write with connection pooling | 2,000 ops/sec | 33% writes, 67% reads |
| `redis-concurrent-access-redis` | GetOrSet with stampede protection | 1,000 ops/sec | Lua script atomicity |
| `redis-expiration-accuracy-redis` | TTL precision under load | 500 ops/sec | <100ms drift expected |
| `redis-pipeline-batching-redis` | Pipeline vs individual comparison | 500 ops/sec | Batched operations faster |

## Hybrid Cache Scenarios

| Scenario | Description | Min Throughput | Notes |
|----------|-------------|----------------|-------|
| `hybrid-l1-throughput` | L1 memory cache hit rate | 8,000 ops/sec | Should approach memory speed |
| `hybrid-l2-fallback` | L2 Redis fallback on L1 miss | 2,000 ops/sec | Falls back to Redis |
| `hybrid-invalidation` | Cross-tier cache invalidation | 1,000 ops/sec | Must be consistent |

## Related Files (Caching)

- `tests/Encina.NBomber/Scenarios/Caching/` - Scenario implementations
- `.github/ci/nbomber-caching-thresholds.json` - CI threshold configurations

---

# Distributed Locking Load Tests

The locking load tests exercise distributed lock providers under contention.

## Provider Performance Comparison

| Provider | Target Throughput | Target Latency | Description |
|----------|-------------------|----------------|-------------|
| **inmemory** | 2,000+ ops/sec | <10ms mean | Single-process locks (baseline) |
| **redis** | 500+ ops/sec | <30ms mean | Redlock algorithm implementation |
| **sqlserver** | 200+ ops/sec | <60ms mean | sp_getapplock based locks |

## Critical Metrics

All lock providers must guarantee:

1. **Mutual Exclusion**: Zero violations (100% isolation)
2. **Deadlock Freedom**: No indefinite blocking
3. **Lock Release**: <10ms average release time

## InMemory Lock Scenarios

| Scenario | Description | Success Rate | Notes |
|----------|-------------|--------------|-------|
| `inmemory-lock-contention` | 50+ clients, 5-10 resources | >90% | Timeouts expected |
| `inmemory-lock-throughput` | Maximum throughput without contention | >99% | Baseline measurement |

## Redis Lock Scenarios

| Scenario | Description | Success Rate | Notes |
|----------|-------------|--------------|-------|
| `redis-lock-contention-redis` | Concurrent clients competing for locks | >80% | High contention causes timeouts |
| `redis-lock-release-timing-redis` | Lock release latency measurement | >95% | Target <10ms release |
| `redis-lock-renewal-redis` | Lock extension under contention | >90% | Some renewals may fail |
| `redis-lock-timeout-accuracy-redis` | TTL expiration precision | >95% | <100ms drift expected |

## SQL Server Lock Scenarios

| Scenario | Description | Success Rate | Notes |
|----------|-------------|--------------|-------|
| `sqlserver-lock-contention-sqlserver` | sp_getapplock under contention | >75% | Higher latency expected |
| `sqlserver-lock-deadlock-recovery-sqlserver` | Deadlock detection and recovery | >90% | SQL Server handles deadlocks |
| `sqlserver-lock-throughput-sqlserver` | Maximum throughput baseline | >95% | Without contention |

## Related Files (Locking)

- `tests/Encina.NBomber/Scenarios/Locking/` - Scenario implementations
- `.github/ci/nbomber-locking-thresholds.json` - CI threshold configurations

---

# Message Broker Load Tests

The broker load tests exercise message broker publish/subscribe patterns.

## Provider Performance Comparison

| Provider | Target Throughput | Target Latency | Best For |
|----------|-------------------|----------------|----------|
| **RabbitMQ** | 500+ ops/sec | <50ms mean | Reliable message delivery, complex routing |
| **Kafka** | 1,000+ ops/sec | <30ms mean | High-throughput event streaming |
| **NATS** | 2,000+ ops/sec | <15ms mean | Low-latency messaging |
| **MQTT** | 500+ ops/sec | <40ms mean | IoT and constrained environments |

## RabbitMQ Scenarios

| Scenario | Description | Min Throughput | Notes |
|----------|-------------|----------------|-------|
| `rabbitmq-publish-throughput` | Single message publish rate | 500 ops/sec | BasicPublishAsync |
| `rabbitmq-consume-throughput` | Consumer acknowledgment rate | 400 ops/sec | Manual ack |
| `rabbitmq-batch-publish` | Batch publish with confirms | 300 ops/sec | Publisher confirms |
| `rabbitmq-publisher-confirms` | Delivery guarantee verification | 200 ops/sec | 100% delivery confirmation |

## Kafka Scenarios

| Scenario | Description | Min Throughput | Notes |
|----------|-------------|----------------|-------|
| `kafka-produce-throughput` | Single message production | 1,000 ops/sec | ProduceAsync |
| `kafka-batch-produce-throughput` | Batch vs individual comparison | 500 ops/sec | Fire-and-forget + Flush |
| `kafka-consume-throughput` | Consumer group processing | 800 ops/sec | Auto-commit |
| `kafka-partition-distribution` | Even distribution across partitions | 1,000 ops/sec | <20% deviation |

## NATS Scenarios

| Scenario | Description | Min Throughput | Notes |
|----------|-------------|----------------|-------|
| `nats-publish-throughput` | Core NATS fire-and-forget | 2,000 ops/sec | No persistence |
| `nats-request-reply` | Request-reply pattern | 500 ops/sec | Synchronous messaging |
| `nats-jetstream-publish` | JetStream persistent publishing | 1,000 ops/sec | With acknowledgment |

## MQTT Scenarios

| Scenario | Description | Min Throughput | Notes |
|----------|-------------|----------------|-------|
| `mqtt-publish-qos0` | QoS 0 fire-and-forget | 1,000 ops/sec | Some loss acceptable |
| `mqtt-publish-qos1` | QoS 1 at-least-once | 500 ops/sec | With PUBACK acknowledgment |
| `mqtt-subscribe-throughput` | Subscriber reception rate | 800 ops/sec | <5% message loss |

## QoS Level Comparison (MQTT)

| Level | Name | Delivery | Overhead |
|-------|------|----------|----------|
| QoS 0 | At Most Once | Fire-and-forget | Lowest |
| QoS 1 | At Least Once | With acknowledgment | Moderate |
| QoS 2 | Exactly Once | Four-step handshake | Highest |

## Related Files (Brokers)

- `tests/Encina.NBomber/Scenarios/Brokers/` - Scenario implementations
- `.github/ci/nbomber-brokers-thresholds.json` - CI threshold configurations

---

# Running Load Tests

## Local Development

```bash
# Messaging tests
dotnet run --project tests/Encina.NBomber/Encina.NBomber.csproj -- \
    --scenario messaging \
    --messaging-feature InMemoryBus \
    --duration 00:01:00

# Caching tests
dotnet run --project tests/Encina.NBomber/Encina.NBomber.csproj -- \
    --scenario caching \
    --caching-provider redis \
    --duration 00:01:00

# Locking tests
dotnet run --project tests/Encina.NBomber/Encina.NBomber.csproj -- \
    --scenario locking \
    --locking-provider redis \
    --duration 00:01:00

# Broker tests
dotnet run --project tests/Encina.NBomber/Encina.NBomber.csproj -- \
    --scenario brokers \
    --broker-provider rabbitmq \
    --duration 00:01:00
```

`--scenario` takes one name from a closed table: `send-burst` (the default), `mixed-traffic`, `idgen-snowflake`, `idgen-ulid`, `idgen-uuidv7`, `idgen-shardprefixed`, `idgen-all`, `messaging`, `caching`, `locking`, `brokers`, `db-uow`, `db-tenancy` and `db-readwrite`. The feature or provider of the four family names comes from `--messaging-feature`, `--caching-provider`, `--locking-provider` and `--broker-provider`, not from the scenario name. There are no prefixed names (`msg-inmemory`, `cache-redis`, `lock-sqlserver`, `broker-kafka`, `db-all`) and no aliases.

- Exit code `0`: the run finished and every scenario had at least one successful request. `--help` (or `-h`) also exits with `0`: it prints the usage (options, scenarios, exit codes) and is checked before the argument errors, so `--help --bogus` still exits with `0`; a `--profile` that fails to load or an invalid caching, locking or broker provider name exits with code 1 first, even with `--help`.
- Exit code `1`: no scenario was built or ran; any scenario had no successful request (zero requests, or every request failed); a requested database provider failed to initialise; an invalid caching, locking or broker provider name; or a profile that is missing, cannot be parsed or fails to load. The line that reports a scenario with no successful request prints scenario names and counts, never error messages; the other messages (for example a provider that fails to initialise, or an invalid cache provider) name the provider.
- Exit code `2`: an unknown name (prints `Unknown scenario '<x>'. Known scenarios: <list>.` to stderr), an invalid database `--provider` selection, or an unknown command-line option or an option without its value (only the option name is printed, never its value), or an invalid value of `--messaging-feature`, `--caching-feature`, `--locking-feature`, `--broker-feature` or `--idgen-feature` (the message names the option, never the value; the same invalid value inside a `--profile` file still exits with code 1 because the profile fails to load). An option followed by another option (any token starting with `--`) counts as missing its value, and argument errors are reported before a profile is loaded, so `--profile missing.json --bogus` exits with code 2 (an invalid caching, locking or broker provider name given together with another argument error still exits with code 1). `--feature` was removed, so it is an unknown option.
- The exit code does not check an error-rate threshold. `global.maxErrorRate` is defined in the `.github/ci/nbomber-*-thresholds.json` files, but no workflow step or script reads it today. Enforcing the profile's error rate in the exit code is tracked in [#5746](https://github.com/dlrivada/Encina/issues/5746).
- `db-uow`, `db-tenancy` and `db-readwrite` run the database scenarios (Unit of Work, Tenancy, Read/Write separation) and require `--provider` (comma-separated list allowed); a missing or unrecognised provider exits with code 2 and prints `Valid providers: ...`. Each provider starts its own Testcontainers container, so a Docker host is required, `db-readwrite` with `mongodb` is rejected before any container starts (exit code 2, naming the provider), and a provider that fails to initialise fails the run with exit code 1 naming it. `db-all` stays unknown (exit 2). `--duration` and `--warmup` are not honoured by these three scenario factories yet: each scenario has its own hard-coded load simulation and none has a warmup (most inject at a fixed rate for one minute; the Unit of Work stress scenario injects for two minutes, and the tenant isolation scenario keeps up to 50 copies constant for two minutes). `db-tenancy` creates its `load_test_tenants` table itself when a relational provider (PostgreSQL, SQL Server or MySQL) is initialised, together with an index on the tenant column.
- The profiles `nbomber.database-uow.json`, `nbomber.database-tenancy.json` and `nbomber.database-readwrite.json` in `tests/Encina.LoadTests/profiles/` do not load today: their `providers` JSON array does not deserialize into a string, so `--profile` with one of them, or the `--nbomber` alias of `run-load-harness` that resolves to it, exits with code 1 (tracked as a follow-up). Pass `--scenario` and `--provider` on the command line instead.

See `tests/Encina.NBomber/README.md` for the full option list.

## .github/ci/CD Schedule

All load tests run on a weekly schedule (Saturdays at 2:00 AM UTC) and can be triggered manually via workflow dispatch.

| Job | Trigger | Providers |
|-----|---------|-----------|
| `run-database-load-tests` | Schedule or manual | Matrix of 3 EF Core providers (efcore-sqlserver, efcore-postgresql, efcore-mysql) |
| `run-messaging-load-tests` | Schedule or manual | InMemoryBus, Dispatcher |
| `run-caching-load-tests` | Schedule or manual | Matrix: memory, redis, hybrid |
| `run-locking-load-tests` | Schedule or manual | Matrix: inmemory, redis, sqlserver |
| `run-broker-load-tests` | Schedule or manual | Matrix: rabbitmq, kafka, nats, mqtt |

## Interpreting Results

### Success Criteria

1. **Throughput**: Above minimum threshold for provider/feature
2. **Latency**: Below maximum threshold (mean and P95)
3. **Error Rate**: Below maximum allowed (varies by scenario)
4. **Isolation**: Zero violations for locking and tenancy scenarios

### Common Issues

| Symptom | Likely Cause | Solution |
|---------|--------------|----------|
| Low throughput | Container resource limits | Increase Docker resources |
| High P99 latency | GC pauses | Profile memory allocation |
| Connection timeouts | Pool exhaustion | Increase pool size |
| Lock timeouts | High contention | Reduce concurrent clients or increase resources |
| Message loss | QoS 0 or network issues | Use QoS 1+ or check network stability |

---

# Compliance Load Tests

The compliance load tests exercise GDPR Lawful Basis validation components under high concurrency.

## Lawful Basis Validation Scenarios (#413)

8 high-concurrency scenarios using 50 concurrent workers × 10,000 operations each (500,000 total operations per scenario).

### Registry Scenarios

| Scenario | Total Operations | Workers | Validation |
|----------|-----------------|---------|------------|
| `registry-concurrent-reads` | 500,000 | 50 | Throughput stability, zero errors |
| `registry-concurrent-writes` | 500,000 | 50 | All upserts succeed, no contention |
| `registry-latency-distribution` | 500,000 | 50 | P50/P95/P99 percentile tracking |

### LIA Store Scenarios

| Scenario | Total Operations | Workers | Validation |
|----------|-----------------|---------|------------|
| `lia-store-concurrent-reads` | 500,000 | 50 | Consistent results under load |
| `lia-store-concurrent-writes` | 500,000 | 50 | Thread-safe ConcurrentDictionary |
| `lia-store-pending-review-under-load` | 500,000 | 50 | Correct filtering while writes occur |

### Mixed / Pipeline Scenarios

| Scenario | Total Operations | Workers | Validation |
|----------|-----------------|---------|------------|
| `mixed-registry-lia-operations` | 500,000 | 50 | Cross-store concurrent access |
| `pipeline-validation-concurrent` | 50,000 | 50 | End-to-end pipeline under load |

### Notes

- All scenarios use in-memory stores (`ConcurrentDictionary` backed)
- Registry operations are O(1) — load tests validate thread safety, not scaling
- Pipeline scenario tests the full DI → pipeline → validation → handler chain under concurrency
- The latency distribution scenario tracks P50/P95/P99 to detect outliers caused by GC pauses or lock contention

### Running Compliance Load Tests

```powershell
# Work around a .NET 10 JIT bug (see AGENTS.md section 8)
$env:DOTNET_JitObjectStackAllocationConditionalEscape = '0'

# Run one scenario from the repository root
dotnet run --project tests/Encina.LoadTests -- --scenario <name> --duration 00:00:30

# Or invoke from code:
# await LawfulBasisValidationLoadTests.RunAllAsync();
```

The scenario names come from `tests/Encina.LoadTests/ScenarioTable.cs`:

| Scenario name |
|---------------|
| `abac-decision-audit` |
| `anonymization` |
| `breachnotification` |
| `crossborder` |
| `dataresidency` |
| `dpia` |
| `gdpr` |
| `privacybydesign` |
| `processor-agreements` |
| `retention` |

- An unknown name exits with code 2 and prints `Known scenarios: ...` with this list.
- `abac-decision-audit` is the one Security (ABAC) scenario, not a Compliance class; the other nine are the Compliance classes.
- `--duration` only affects `abac-decision-audit`; the nine Compliance classes use a fixed internal load.
- `abac-decision-audit` fails by throwing when an invariant breaks, so the run exits with a failure. In the nine Compliance classes a failing sub-test prints `FAIL`, but the process still exits 0 until sibling S5 of #1760 lands, so read the output rather than the exit code.

### Related Files (Compliance)

- `tests/Encina.LoadTests/Compliance/GDPR/LawfulBasisValidationLoadTests.cs` — 8 scenario implementations

---

---

# Audit Marten Load Tests

The Encina.Audit.Marten load tests exercise the temporal encryption pipeline under concurrent audit recording, simulating the hot path of every command in a compliance-grade European application (SOX, NIS2, GDPR).

## Test Configuration

| Parameter | Value |
|-----------|-------|
| Workers | 8 concurrent |
| Duration | 15 seconds |
| Payload size | 2,048 bytes (request payload) |
| PII fields per entry | 5 (UserId, IpAddress, UserAgent, RequestPayload, Metadata) |
| Key provider | InMemoryTemporalKeyProvider |
| Granularity | Monthly |

## Expected Baselines

| Metric | Baseline | Notes |
|--------|----------|-------|
| Throughput | > 50,000 entries/sec | In-memory key provider, no I/O |
| P50 latency | < 0.05 ms | Per-entry encrypt time |
| P95 latency | < 0.1 ms | Under contention |
| P99 latency | < 1.0 ms | Includes GC pauses |
| Error rate | < 0.1% | Only cancellation at timer expiry |

## Baseline Results (2026-03-19)

**Environment**: i9-13900KS, 32 cores, .NET 10.0.5, Windows 11

| Metric | Value |
|--------|-------|
| **Throughput** | **508,489 entries/sec** |
| Total entries | 7,632,994 |
| Errors | 2 (cancellation at timer expiry) |
| P50 latency | 0.0087 ms (8.7 us) |
| P90 latency | 0.0159 ms (15.9 us) |
| P95 latency | 0.0170 ms (17.0 us) |
| P99 latency | 0.2443 ms (244.3 us) |
| Max latency | 31.27 ms (GC pause) |

## Real-World Impact

In production, the encryption overhead is dwarfed by PostgreSQL I/O:

| Component | Latency |
|-----------|---------|
| Temporal encryption (6 PII fields) | ~8.6 us |
| PostgreSQL SaveChangesAsync | 1-5 ms |
| **Encryption as % of total** | **< 0.9%** |

---

# Security Audit Load Tests

The Security Audit load tests exercise the `InMemoryOperationAuditStore` under concurrent load, validating that the audit pipeline can sustain high write throughput without contention.

## Scenarios

| Scenario | Workers | Duration | Description |
|----------|--------:|:--------:|-------------|
| **ConcurrentWrites** | 8 | 30s | Pure write workload — maximum throughput |
| **WriteAndQuery** | 8 | 30s | Mixed read/write — 70% writes, 30% queries |
| **BurstWrites** | 16 | N/A | Sudden spike of 10,000 entries |
| **RetentionUnderLoad** | 8 | 30s | PurgeEntries while writes are happening |

## Expected Baselines (InMemoryOperationAuditStore)

| Scenario | Expected Ops/Sec | Mean Latency | P95 Latency | P99 Latency |
|----------|:----------------:|:------------:|:-----------:|:-----------:|
| ConcurrentWrites | 50,000+ | <0.5 ms | <2 ms | <5 ms |
| WriteAndQuery | 20,000+ | <1 ms | <5 ms | <10 ms |
| BurstWrites | N/A (batch) | <50 ms total | N/A | N/A |
| RetentionUnderLoad | 30,000+ | <1 ms | <5 ms | <10 ms |

> **Note**: InMemoryOperationAuditStore uses ConcurrentDictionary, so contention is minimal. Database-backed stores will have lower throughput due to I/O.

## Success Criteria

1. **Throughput**: Above minimum threshold per scenario
2. **Error Rate**: 0% (all operations return Right)
3. **Memory**: GC Gen2 collections = 0 during test
4. **Latency Distribution**: P99 < 10ms for all scenarios

---

# CDC Load Tests

The CDC (Change Data Capture) load tests exercise the `CdcProcessor` event processing pipeline under high-throughput conditions.

## Scenarios

| Scenario | Workers | Duration | Description |
|----------|--------:|:--------:|-------------|
| **HighThroughput** | 8 | 30s | Sustained event stream at max rate |
| **BurstProcessing** | 16 | N/A | Spike of 50,000 events at once |
| **MixedOperations** | 8 | 30s | Insert/Update/Delete mix (40/40/20) |

## Expected Baselines (InMemory Connector)

| Scenario | Expected Events/Sec | Mean Latency | P95 Latency | P99 Latency |
|----------|:-------------------:|:------------:|:-----------:|:-----------:|
| HighThroughput | 10,000+ | <1 ms | <5 ms | <10 ms |
| BurstProcessing | N/A (batch) | <200 ms total | N/A | N/A |
| MixedOperations | 8,000+ | <1.5 ms | <5 ms | <10 ms |

## Success Criteria

1. **Throughput**: Above minimum threshold per scenario
2. **Error Rate**: < 0.1%
3. **Memory**: No memory leaks (allocation delta < 50 MB over 30s)
4. **Dead Letter Queue**: 0 events in DLQ under normal conditions

---

# Global Configuration Files

| File | Description |
|------|-------------|
| `.github/ci/nbomber-database-thresholds.json` | Database load test thresholds |
| `.github/ci/nbomber-messaging-thresholds.json` | Messaging load test thresholds |
| `.github/ci/nbomber-caching-thresholds.json` | Caching load test thresholds |
| `.github/ci/nbomber-locking-thresholds.json` | Locking load test thresholds |
| `.github/ci/nbomber-brokers-thresholds.json` | Broker load test thresholds |
| `.github/workflows/load-tests.yml` | .github/ci/CD workflow for all categories |

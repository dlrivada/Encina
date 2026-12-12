> test info



test suite: `Encina`

test name: `db-tenancy`

session id: `2026-12-12_02-39-40_3ec9a1e2`

> scenario stats



scenario: `send_flow`

  - duration: `00:01:00`

load simulations:

  - `inject`, rate: `240000`, interval: `00:00:01`, during: `00:01:00`

|scenario and steps|ok stats|
|---|---|
|scenario name|`send_flow`|
|requests|total = `14400000`, ok = `14400000`, fail = `0`|
|RPS (req/sec)|total = `240000`/s, ok = `240000`/s, fail = `0`/s|
|latency (ms)|min = `0`, mean = `0.02`, max = `333.95`, StdDev = `0.78`|
|latency percentile (ms)|p50 = `0`, p75 = `0`, p95 = `0.01`, p99 = `0.02`|





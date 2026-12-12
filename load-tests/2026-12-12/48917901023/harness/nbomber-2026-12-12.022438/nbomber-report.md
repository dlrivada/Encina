> test info



test suite: `Encina`

test name: `send-burst`

session id: `2026-12-12_02-24-38_1cb6b719`

> scenario stats



scenario: `send_flow`

  - duration: `00:00:30`

load simulations:

  - `inject`, rate: `240000`, interval: `00:00:01`, during: `00:00:30`

|scenario and steps|ok stats|
|---|---|
|scenario name|`send_flow`|
|requests|total = `7200000`, ok = `7200000`, fail = `0`|
|RPS (req/sec)|total = `240000`/s, ok = `240000`/s, fail = `0`/s|
|latency (ms)|min = `0`, mean = `0.02`, max = `339.88`, StdDev = `1.13`|
|latency percentile (ms)|p50 = `0`, p75 = `0`, p95 = `0.01`, p99 = `0.01`|





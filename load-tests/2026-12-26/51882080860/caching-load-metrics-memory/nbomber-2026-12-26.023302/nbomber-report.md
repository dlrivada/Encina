> test info



test suite: `Encina`

test name: `caching`

session id: `2026-12-26_02-33-02_c5ef1a6a`

> scenario stats



scenario: `memory-get-set-throughput`

  - duration: `00:01:00`

load simulations:

  - `inject`, rate: `500`, interval: `00:00:01`, during: `00:01:00`

|scenario and steps|ok stats|
|---|---|
|scenario name|`memory-get-set-throughput`|
|requests|total = `30000`, ok = `30000`, fail = `0`|
|RPS (req/sec)|total = `500`/s, ok = `500`/s, fail = `0`/s|
|latency (ms)|min = `0`, mean = `0`, max = `33.69`, StdDev = `0.21`|
|latency percentile (ms)|p50 = `0`, p75 = `0`, p95 = `0.01`, p99 = `0.02`|


> status codes for scenario: `memory-get-set-throughput`



|status code|count|message|
|---|---|---|
|read:miss|14549||
|write:100B|10000||
|read:hit|5451||


> scenario stats



scenario: `memory-concurrent-access`

  - duration: `00:01:00`

load simulations:

  - `inject`, rate: `200`, interval: `00:00:01`, during: `00:01:00`

|scenario and steps|ok stats|
|---|---|
|scenario name|`memory-concurrent-access`|
|requests|total = `12000`, ok = `12000`, fail = `0`|
|RPS (req/sec)|total = `200`/s, ok = `200`/s, fail = `0`/s|
|latency (ms)|min = `0`, mean = `0`, max = `18.35`, StdDev = `0.21`|
|latency percentile (ms)|p50 = `0`, p75 = `0`, p95 = `0.01`, p99 = `0.02`|


> status codes for scenario: `memory-concurrent-access`



|status code|count|message|
|---|---|---|
|read:miss|3000||
|exists:no|3000||
|get_or_set|3000||
|write|3000||


> scenario stats



scenario: `memory-eviction-pressure`

  - duration: `00:01:00`

load simulations:

  - `inject`, rate: `100`, interval: `00:00:01`, during: `00:01:00`

|scenario and steps|ok stats|
|---|---|
|scenario name|`memory-eviction-pressure`|
|requests|total = `6000`, ok = `6000`, fail = `0`|
|RPS (req/sec)|total = `100`/s, ok = `100`/s, fail = `0`/s|
|latency (ms)|min = `0.01`, mean = `0.04`, max = `18.38`, StdDev = `0.38`|
|latency percentile (ms)|p50 = `0.03`, p75 = `0.04`, p95 = `0.06`, p99 = `0.08`|


> status codes for scenario: `memory-eviction-pressure`



|status code|count|message|
|---|---|---|
|evicted|5016||
|retained|984||



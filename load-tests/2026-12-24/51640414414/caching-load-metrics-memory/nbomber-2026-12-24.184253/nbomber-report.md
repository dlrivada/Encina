> test info



test suite: `Encina`

test name: `caching`

session id: `2026-12-24_18-42-53_b64d6323`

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
|latency (ms)|min = `0`, mean = `0`, max = `13.93`, StdDev = `0.1`|
|latency percentile (ms)|p50 = `0`, p75 = `0`, p95 = `0.01`, p99 = `0.02`|


> status codes for scenario: `memory-get-set-throughput`



|status code|count|message|
|---|---|---|
|read:miss|14491||
|write:100B|10000||
|read:hit|5509||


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
|latency (ms)|min = `0`, mean = `0`, max = `9.54`, StdDev = `0.11`|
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
|latency (ms)|min = `0.01`, mean = `0.06`, max = `7.78`, StdDev = `0.27`|
|latency percentile (ms)|p50 = `0.03`, p75 = `0.06`, p95 = `0.08`, p99 = `0.12`|


> status codes for scenario: `memory-eviction-pressure`



|status code|count|message|
|---|---|---|
|evicted|5016||
|retained|984||



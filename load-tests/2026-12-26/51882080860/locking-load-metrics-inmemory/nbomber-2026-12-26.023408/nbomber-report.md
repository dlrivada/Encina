> test info



test suite: `Encina`

test name: `locking`

session id: `2026-12-26_02-34-08_306211e4`

> scenario stats



scenario: `inmemory-lock-contention`

  - duration: `00:01:00`

load simulations:

  - `inject`, rate: `200`, interval: `00:00:01`, during: `00:01:00`

|scenario and steps|ok stats|
|---|---|
|scenario name|`inmemory-lock-contention`|
|requests|total = `12000`, ok = `12000`, fail = `0`|
|RPS (req/sec)|total = `200`/s, ok = `200`/s, fail = `0`/s|
|latency (ms)|min = `3.16`, mean = `5.26`, max = `16.61`, StdDev = `1.1`|
|latency percentile (ms)|p50 = `5.39`, p75 = `5.51`, p95 = `5.84`, p99 = `6.81`|


> status codes for scenario: `inmemory-lock-contention`



|status code|count|message|
|---|---|---|
|acquired|12000||


> scenario stats



scenario: `inmemory-lock-throughput`

  - duration: `00:01:00`

load simulations:

  - `inject`, rate: `500`, interval: `00:00:01`, during: `00:01:00`

|scenario and steps|ok stats|
|---|---|
|scenario name|`inmemory-lock-throughput`|
|requests|total = `30000`, ok = `30000`, fail = `0`|
|RPS (req/sec)|total = `500`/s, ok = `500`/s, fail = `0`/s|
|latency (ms)|min = `0`, mean = `0`, max = `5.64`, StdDev = `0.03`|
|latency percentile (ms)|p50 = `0`, p75 = `0.01`, p95 = `0.02`, p99 = `0.04`|


> status codes for scenario: `inmemory-lock-throughput`



|status code|count|message|
|---|---|---|
|success|30000||



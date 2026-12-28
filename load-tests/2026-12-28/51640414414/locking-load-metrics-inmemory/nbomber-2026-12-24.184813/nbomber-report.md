> test info



test suite: `Encina`

test name: `locking`

session id: `2026-12-24_18-48-14_ea0b439a`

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
|latency (ms)|min = `3.09`, mean = `5.22`, max = `16.6`, StdDev = `1.09`|
|latency percentile (ms)|p50 = `5.29`, p75 = `5.37`, p95 = `6.23`, p99 = `6.47`|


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
|latency (ms)|min = `0`, mean = `0`, max = `5.31`, StdDev = `0.06`|
|latency percentile (ms)|p50 = `0`, p75 = `0`, p95 = `0.01`, p99 = `0.01`|


> status codes for scenario: `inmemory-lock-throughput`



|status code|count|message|
|---|---|---|
|success|30000||



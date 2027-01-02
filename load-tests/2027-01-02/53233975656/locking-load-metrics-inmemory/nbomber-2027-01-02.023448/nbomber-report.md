> test info



test suite: `Encina`

test name: `locking`

session id: `2027-01-02_02-34-48_c071f704`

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
|latency (ms)|min = `3.16`, mean = `5.27`, max = `16.41`, StdDev = `1.15`|
|latency percentile (ms)|p50 = `5.42`, p75 = `5.56`, p95 = `5.73`, p99 = `8.89`|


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
|latency (ms)|min = `0`, mean = `0`, max = `7.67`, StdDev = `0.05`|
|latency percentile (ms)|p50 = `0`, p75 = `0`, p95 = `0.02`, p99 = `0.03`|


> status codes for scenario: `inmemory-lock-throughput`



|status code|count|message|
|---|---|---|
|success|30000||



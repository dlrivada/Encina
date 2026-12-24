> test info



test suite: `Encina`

test name: `db-uow`

session id: `2026-12-24_19-12-39_30f2aefc`

> scenario stats



scenario: `uow-concurrent-transactions-efcore-sqlserver`

  - duration: `00:01:00`

load simulations:

  - `inject`, rate: `100`, interval: `00:00:01`, during: `00:01:00`

|scenario and steps|ok stats|
|---|---|
|scenario name|`uow-concurrent-transactions-efcore-sqlserver`|
|requests|total = `6000`, ok = `6000`, fail = `0`|
|RPS (req/sec)|total = `100`/s, ok = `100`/s, fail = `0`/s|
|latency (ms)|min = `0.66`, mean = `1.1`, max = `29.09`, StdDev = `0.84`|
|latency percentile (ms)|p50 = `0.97`, p75 = `1.09`, p95 = `1.56`, p99 = `3.44`|




> scenario stats



scenario: `uow-rollback-under-load-efcore-sqlserver`

  - duration: `00:01:00`

load simulations:

  - `inject`, rate: `50`, interval: `00:00:01`, during: `00:01:00`

|scenario and steps|ok stats|
|---|---|
|scenario name|`uow-rollback-under-load-efcore-sqlserver`|
|requests|total = `3000`, ok = `3000`, fail = `0`|
|RPS (req/sec)|total = `50`/s, ok = `50`/s, fail = `0`/s|
|latency (ms)|min = `0.73`, mean = `1.15`, max = `29`, StdDev = `0.86`|
|latency percentile (ms)|p50 = `1.02`, p75 = `1.14`, p95 = `1.68`, p99 = `3.85`|


> status codes for scenario: `uow-rollback-under-load-efcore-sqlserver`



|status code|count|message|
|---|---|---|
|commit|2000||
|rollback|1000||


> scenario stats



scenario: `uow-connection-pool-pressure-efcore-sqlserver`

  - duration: `00:02:00`

load simulations:

  - `inject`, rate: `200`, interval: `00:00:01`, during: `00:02:00`

|scenario and steps|ok stats|
|---|---|
|scenario name|`uow-connection-pool-pressure-efcore-sqlserver`|
|requests|total = `24000`, ok = `24000`, fail = `0`|
|RPS (req/sec)|total = `200`/s, ok = `200`/s, fail = `0`/s|
|latency (ms)|min = `0.39`, mean = `5.58`, max = `39.49`, StdDev = `2.65`|
|latency percentile (ms)|p50 = `5.6`, p75 = `7.82`, p95 = `9.64`, p99 = `10.2`|





> test info



test suite: `Encina`

test name: `db-uow`

session id: `2026-12-26_02-34-54_1edf99d`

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
|latency (ms)|min = `0.67`, mean = `1.05`, max = `18.47`, StdDev = `0.62`|
|latency percentile (ms)|p50 = `0.94`, p75 = `1.06`, p95 = `1.46`, p99 = `3.75`|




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
|latency (ms)|min = `0.69`, mean = `1.14`, max = `13.16`, StdDev = `0.69`|
|latency percentile (ms)|p50 = `1`, p75 = `1.14`, p95 = `1.55`, p99 = `4.26`|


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
|latency (ms)|min = `0.33`, mean = `5.55`, max = `18.96`, StdDev = `2.62`|
|latency percentile (ms)|p50 = `5.56`, p75 = `7.73`, p95 = `9.67`, p99 = `10.2`|





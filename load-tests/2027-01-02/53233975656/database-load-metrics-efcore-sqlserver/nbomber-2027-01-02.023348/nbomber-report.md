> test info



test suite: `Encina`

test name: `db-uow`

session id: `2027-01-02_02-33-56_540da1d6`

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
|latency (ms)|min = `0.46`, mean = `0.79`, max = `32.73`, StdDev = `0.88`|
|latency percentile (ms)|p50 = `0.66`, p75 = `0.75`, p95 = `1.19`, p99 = `3.48`|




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
|latency (ms)|min = `0.48`, mean = `0.86`, max = `16.08`, StdDev = `0.85`|
|latency percentile (ms)|p50 = `0.71`, p75 = `0.79`, p95 = `1.36`, p99 = `4.27`|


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
|latency (ms)|min = `0.24`, mean = `5.47`, max = `32.03`, StdDev = `2.65`|
|latency percentile (ms)|p50 = `5.46`, p75 = `7.67`, p95 = `9.59`, p99 = `10.04`|





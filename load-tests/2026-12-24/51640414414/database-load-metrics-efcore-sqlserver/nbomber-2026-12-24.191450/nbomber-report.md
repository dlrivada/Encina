> test info



test suite: `Encina`

test name: `db-tenancy`

session id: `2026-12-24_19-14-57_1a17c62c`

> scenario stats



scenario: `tenancy-isolation-efcore-sqlserver`

  - duration: `00:02:00`

load simulations:

  - `keep_constant`, copies: `50`, during: `00:02:00`

|scenario and steps|ok stats|
|---|---|
|scenario name|`tenancy-isolation-efcore-sqlserver`|
|requests|total = `1663111`, ok = `1663110`, fail = `1`|
|RPS (req/sec)|total = `13859.26`/s, ok = `13859.25`/s, fail = `0.01`/s|
|latency (ms)|min = `0.5`, mean = `3.11`, max = `2148.07`, StdDev = `24.43`|
|latency percentile (ms)|p50 = `2.08`, p75 = `2.71`, p95 = `4.29`, p99 = `8.18`|


|scenario and steps|failures stats|
|---|---|
|scenario name|`tenancy-isolation-efcore-sqlserver`|
|requests|total = `1663111`, ok = `1663110`, fail = `1`|
|RPS (req/sec)|total = `13859.26`/s, ok = `13859.25`/s, fail = `0.01`/s|
|latency (ms)|min = `30016.45`, mean = `30016.45`, max = `30016.45`, StdDev = `7.23`|
|latency percentile (ms)|p50 = `30031.87`, p75 = `30031.87`, p95 = `30031.87`, p99 = `30031.87`|


> status codes for scenario: `tenancy-isolation-efcore-sqlserver`



|status code|count|message|
|---|---|---|
|tenant_operation_error|1||


> scenario stats



scenario: `tenancy-context-switching-efcore-sqlserver`

  - duration: `00:01:00`

load simulations:

  - `inject`, rate: `100`, interval: `00:00:01`, during: `00:01:00`

|scenario and steps|ok stats|
|---|---|
|scenario name|`tenancy-context-switching-efcore-sqlserver`|
|requests|total = `6000`, ok = `6000`, fail = `0`|
|RPS (req/sec)|total = `100`/s, ok = `100`/s, fail = `0`/s|
|latency (ms)|min = `3.03`, mean = `81.34`, max = `240.94`, StdDev = `32.81`|
|latency percentile (ms)|p50 = `81.09`, p75 = `101.89`, p95 = `136.96`, p99 = `171.26`|





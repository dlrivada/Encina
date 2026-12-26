> test info



test suite: `Encina`

test name: `db-tenancy`

session id: `2026-12-26_02-37-14_6e2fc1cb`

> scenario stats



scenario: `tenancy-isolation-efcore-sqlserver`

  - duration: `00:02:00`

load simulations:

  - `keep_constant`, copies: `50`, during: `00:02:00`

|scenario and steps|ok stats|
|---|---|
|scenario name|`tenancy-isolation-efcore-sqlserver`|
|requests|total = `1410737`, ok = `1410734`, fail = `3`|
|RPS (req/sec)|total = `11756.15`/s, ok = `11756.12`/s, fail = `0.03`/s|
|latency (ms)|min = `0.48`, mean = `4.11`, max = `1922.62`, StdDev = `25.27`|
|latency percentile (ms)|p50 = `2.7`, p75 = `3.64`, p95 = `6.47`, p99 = `15.05`|


|scenario and steps|failures stats|
|---|---|
|scenario name|`tenancy-isolation-efcore-sqlserver`|
|requests|total = `1410737`, ok = `1410734`, fail = `3`|
|RPS (req/sec)|total = `11756.15`/s, ok = `11756.12`/s, fail = `0.03`/s|
|latency (ms)|min = `30005.76`, mean = `30008.88`, max = `30014.97`, StdDev = `1.59`|
|latency percentile (ms)|p50 = `30015.49`, p75 = `30015.49`, p95 = `30015.49`, p99 = `30015.49`|


> status codes for scenario: `tenancy-isolation-efcore-sqlserver`



|status code|count|message|
|---|---|---|
|tenant_operation_error|3||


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
|latency (ms)|min = `2.44`, mean = `90.3`, max = `336.94`, StdDev = `34.59`|
|latency percentile (ms)|p50 = `90.56`, p75 = `112.32`, p95 = `143.23`, p99 = `188.93`|





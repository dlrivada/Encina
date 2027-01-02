> test info



test suite: `Encina`

test name: `db-tenancy`

session id: `2027-01-02_02-36-12_27654f0f`

> scenario stats



scenario: `tenancy-isolation-efcore-sqlserver`

  - duration: `00:02:00`

load simulations:

  - `keep_constant`, copies: `50`, during: `00:02:00`

|scenario and steps|ok stats|
|---|---|
|scenario name|`tenancy-isolation-efcore-sqlserver`|
|requests|total = `2224933`, ok = `2224929`, fail = `4`|
|RPS (req/sec)|total = `18541.11`/s, ok = `18541.08`/s, fail = `0.03`/s|
|latency (ms)|min = `0.33`, mean = `2.61`, max = `3305.47`, StdDev = `26.26`|
|latency percentile (ms)|p50 = `1.65`, p75 = `2.2`, p95 = `3.68`, p99 = `9.06`|


|scenario and steps|failures stats|
|---|---|
|scenario name|`tenancy-isolation-efcore-sqlserver`|
|requests|total = `2224933`, ok = `2224929`, fail = `4`|
|RPS (req/sec)|total = `18541.11`/s, ok = `18541.08`/s, fail = `0.03`/s|
|latency (ms)|min = `30002.92`, mean = `30006.91`, max = `30013.69`, StdDev = `0.38`|
|latency percentile (ms)|p50 = `30015.49`, p75 = `30015.49`, p95 = `30015.49`, p99 = `30015.49`|


> status codes for scenario: `tenancy-isolation-efcore-sqlserver`



|status code|count|message|
|---|---|---|
|tenant_operation_error|4||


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
|latency (ms)|min = `1.98`, mean = `81.14`, max = `332.18`, StdDev = `32.42`|
|latency percentile (ms)|p50 = `84.93`, p75 = `100.48`, p95 = `128.77`, p99 = `173.31`|





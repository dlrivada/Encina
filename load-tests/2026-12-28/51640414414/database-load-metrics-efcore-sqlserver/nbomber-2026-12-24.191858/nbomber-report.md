> test info



test suite: `Encina`

test name: `db-readwrite`

session id: `2026-12-24_19-19-04_6d55ffb2`

> scenario stats



scenario: `readwrite-replica-distribution-efcore-sqlserver`

  - duration: `00:01:00`

load simulations:

  - `inject`, rate: `150`, interval: `00:00:01`, during: `00:01:00`

|scenario and steps|ok stats|
|---|---|
|scenario name|`readwrite-replica-distribution-efcore-sqlserver`|
|requests|total = `9000`, ok = `9000`, fail = `0`|
|RPS (req/sec)|total = `150`/s, ok = `150`/s, fail = `0`/s|
|latency (ms)|min = `0.28`, mean = `0.47`, max = `12.84`, StdDev = `0.34`|
|latency percentile (ms)|p50 = `0.42`, p75 = `0.48`, p95 = `0.7`, p99 = `1.16`|


> status codes for scenario: `readwrite-replica-distribution-efcore-sqlserver`



|status code|count|message|
|---|---|---|
|replica-1|3000||
|replica-2|3000||
|replica-0|3000||


> scenario stats



scenario: `readwrite-roundrobin-validation-efcore-sqlserver`

  - duration: `00:01:00`

load simulations:

  - `inject`, rate: `100`, interval: `00:00:01`, during: `00:01:00`

|scenario and steps|ok stats|
|---|---|
|scenario name|`readwrite-roundrobin-validation-efcore-sqlserver`|
|requests|total = `6000`, ok = `6000`, fail = `0`|
|RPS (req/sec)|total = `100`/s, ok = `100`/s, fail = `0`/s|
|latency (ms)|min = `0.28`, mean = `0.49`, max = `12.91`, StdDev = `0.37`|
|latency percentile (ms)|p50 = `0.43`, p75 = `0.52`, p95 = `0.71`, p99 = `1.04`|


> status codes for scenario: `readwrite-roundrobin-validation-efcore-sqlserver`



|status code|count|message|
|---|---|---|
|replica-0|2000||
|replica-1|2000||
|replica-2|2000||


> scenario stats



scenario: `readwrite-leastconnections-validation-efcore-sqlserver`

  - duration: `00:01:00`

load simulations:

  - `inject`, rate: `75`, interval: `00:00:01`, during: `00:01:00`

|scenario and steps|ok stats|
|---|---|
|scenario name|`readwrite-leastconnections-validation-efcore-sqlserver`|
|requests|total = `4500`, ok = `4500`, fail = `0`|
|RPS (req/sec)|total = `75`/s, ok = `75`/s, fail = `0`/s|
|latency (ms)|min = `4.51`, mean = `26.95`, max = `55.37`, StdDev = `13.01`|
|latency percentile (ms)|p50 = `26.69`, p75 = `38.02`, p95 = `47.74`, p99 = `49.73`|


> status codes for scenario: `readwrite-leastconnections-validation-efcore-sqlserver`



|status code|count|message|
|---|---|---|
|replica-0|1881||
|replica-1|1484||
|replica-2|1135||



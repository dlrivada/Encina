> test info



test suite: `Encina`

test name: `db-readwrite`

session id: `2026-12-26_02-41-17_f269102f`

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
|latency (ms)|min = `0.29`, mean = `0.44`, max = `10.86`, StdDev = `0.26`|
|latency percentile (ms)|p50 = `0.39`, p75 = `0.46`, p95 = `0.73`, p99 = `1.02`|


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
|latency (ms)|min = `0.28`, mean = `0.46`, max = `9.8`, StdDev = `0.31`|
|latency percentile (ms)|p50 = `0.4`, p75 = `0.5`, p95 = `0.7`, p99 = `1.09`|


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
|latency (ms)|min = `4.46`, mean = `27.55`, max = `50.68`, StdDev = `13.09`|
|latency percentile (ms)|p50 = `27.41`, p75 = `38.98`, p95 = `47.97`, p99 = `49.63`|


> status codes for scenario: `readwrite-leastconnections-validation-efcore-sqlserver`



|status code|count|message|
|---|---|---|
|replica-2|1128||
|replica-0|1895||
|replica-1|1477||



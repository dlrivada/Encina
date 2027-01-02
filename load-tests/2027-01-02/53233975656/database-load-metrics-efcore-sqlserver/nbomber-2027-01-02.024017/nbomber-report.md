> test info



test suite: `Encina`

test name: `db-readwrite`

session id: `2027-01-02_02-40-22_1dab1f8`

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
|latency (ms)|min = `0.18`, mean = `0.32`, max = `10.67`, StdDev = `0.23`|
|latency percentile (ms)|p50 = `0.27`, p75 = `0.32`, p95 = `0.5`, p99 = `0.95`|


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
|latency (ms)|min = `0.17`, mean = `0.34`, max = `9.6`, StdDev = `0.28`|
|latency percentile (ms)|p50 = `0.29`, p75 = `0.36`, p95 = `0.51`, p99 = `0.98`|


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
|latency (ms)|min = `4.16`, mean = `27.71`, max = `50.45`, StdDev = `12.98`|
|latency percentile (ms)|p50 = `27.49`, p75 = `38.85`, p95 = `47.77`, p99 = `49.5`|


> status codes for scenario: `readwrite-leastconnections-validation-efcore-sqlserver`



|status code|count|message|
|---|---|---|
|replica-2|1120||
|replica-1|1474||
|replica-0|1906||



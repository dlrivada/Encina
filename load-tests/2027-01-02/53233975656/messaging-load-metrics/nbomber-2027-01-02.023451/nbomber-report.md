> test info



test suite: `Encina`

test name: `messaging`

session id: `2027-01-02_02-34-51_d9ca249b`

> scenario stats



scenario: `dispatcher-parallel-throughput`

  - duration: `00:01:00`

load simulations:

  - `inject`, rate: `100`, interval: `00:00:01`, during: `00:01:00`

|scenario and steps|ok stats|
|---|---|
|scenario name|`dispatcher-parallel-throughput`|
|requests|total = `6000`, ok = `6000`, fail = `0`|
|RPS (req/sec)|total = `100`/s, ok = `100`/s, fail = `0`/s|
|latency (ms)|min = `0`, mean = `0.03`, max = `20.63`, StdDev = `0.32`|
|latency percentile (ms)|p50 = `0.02`, p75 = `0.03`, p95 = `0.06`, p99 = `0.08`|


> status codes for scenario: `dispatcher-parallel-throughput`



|status code|count|message|
|---|---|---|
|handlers:10|6000||


> scenario stats



scenario: `dispatcher-sequential-throughput`

  - duration: `00:01:00`

load simulations:

  - `inject`, rate: `100`, interval: `00:00:01`, during: `00:01:00`

|scenario and steps|ok stats|
|---|---|
|scenario name|`dispatcher-sequential-throughput`|
|requests|total = `6000`, ok = `6000`, fail = `0`|
|RPS (req/sec)|total = `100`/s, ok = `100`/s, fail = `0`/s|
|latency (ms)|min = `0`, mean = `0.03`, max = `22.36`, StdDev = `0.33`|
|latency percentile (ms)|p50 = `0.02`, p75 = `0.03`, p95 = `0.05`, p99 = `0.07`|


> status codes for scenario: `dispatcher-sequential-throughput`



|status code|count|message|
|---|---|---|
|handlers:10|6000||


> scenario stats



scenario: `dispatcher-pipeline-overhead`

  - duration: `00:01:00`

load simulations:

  - `inject`, rate: `150`, interval: `00:00:01`, during: `00:01:00`

|scenario and steps|ok stats|
|---|---|
|scenario name|`dispatcher-pipeline-overhead`|
|requests|total = `9000`, ok = `9000`, fail = `0`|
|RPS (req/sec)|total = `150`/s, ok = `150`/s, fail = `0`/s|
|latency (ms)|min = `0`, mean = `0.02`, max = `18.23`, StdDev = `0.23`|
|latency percentile (ms)|p50 = `0.01`, p75 = `0.02`, p95 = `0.04`, p99 = `0.06`|





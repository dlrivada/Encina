> test info



test suite: `Encina`

test name: `messaging`

session id: `2026-12-24_18-48-35_93bd35f`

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
|latency (ms)|min = `0`, mean = `0.02`, max = `19.6`, StdDev = `0.28`|
|latency percentile (ms)|p50 = `0.01`, p75 = `0.01`, p95 = `0.05`, p99 = `0.09`|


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
|latency (ms)|min = `0`, mean = `0.02`, max = `19.22`, StdDev = `0.27`|
|latency percentile (ms)|p50 = `0.01`, p75 = `0.01`, p95 = `0.03`, p99 = `0.08`|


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
|latency (ms)|min = `0`, mean = `0.01`, max = `16.66`, StdDev = `0.21`|
|latency percentile (ms)|p50 = `0`, p75 = `0.01`, p95 = `0.03`, p99 = `0.07`|





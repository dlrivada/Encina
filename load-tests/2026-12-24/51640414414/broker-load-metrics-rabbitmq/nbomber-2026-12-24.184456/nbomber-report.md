> test info



test suite: `Encina`

test name: `brokers`

session id: `2026-12-24_18-45-08_372e74f1`

> scenario stats



scenario: `rabbitmq-publish-throughput`

  - duration: `00:01:00`

load simulations:

  - `inject`, rate: `500`, interval: `00:00:01`, during: `00:01:00`

|scenario and steps|ok stats|
|---|---|
|scenario name|`rabbitmq-publish-throughput`|
|requests|total = `30000`, ok = `30000`, fail = `0`|
|RPS (req/sec)|total = `500`/s, ok = `500`/s, fail = `0`/s|
|latency (ms)|min = `0`, mean = `0.01`, max = `17.64`, StdDev = `0.14`|
|latency percentile (ms)|p50 = `0.01`, p75 = `0.01`, p95 = `0.02`, p99 = `0.04`|


> status codes for scenario: `rabbitmq-publish-throughput`



|status code|count|message|
|---|---|---|
|published|30000||


> scenario stats



scenario: `rabbitmq-consume-throughput`

  - duration: `00:01:00`

load simulations:

  - `inject`, rate: `200`, interval: `00:00:01`, during: `00:01:00`

|scenario and steps|ok stats|
|---|---|
|scenario name|`rabbitmq-consume-throughput`|
|requests|total = `12000`, ok = `12000`, fail = `0`|
|RPS (req/sec)|total = `200`/s, ok = `200`/s, fail = `0`/s|
|latency (ms)|min = `0.27`, mean = `0.62`, max = `25.95`, StdDev = `0.79`|
|latency percentile (ms)|p50 = `0.46`, p75 = `0.57`, p95 = `1.18`, p99 = `3.75`|


> status codes for scenario: `rabbitmq-consume-throughput`



|status code|count|message|
|---|---|---|
|consumed|11999||
|empty_queue|1||


> scenario stats



scenario: `rabbitmq-concurrent-consumers`

  - duration: `00:01:00`

load simulations:

  - `inject`, rate: `100`, interval: `00:00:01`, during: `00:01:00`

|scenario and steps|ok stats|
|---|---|
|scenario name|`rabbitmq-concurrent-consumers`|
|requests|total = `6000`, ok = `6000`, fail = `0`|
|RPS (req/sec)|total = `100`/s, ok = `100`/s, fail = `0`/s|
|latency (ms)|min = `0.29`, mean = `0.57`, max = `18.64`, StdDev = `0.4`|
|latency percentile (ms)|p50 = `0.5`, p75 = `0.59`, p95 = `0.91`, p99 = `1.71`|


> status codes for scenario: `rabbitmq-concurrent-consumers`



|status code|count|message|
|---|---|---|
|consumer_2|1196||
|consumer_1|1198||
|consumer_3|1198||
|consumer_4|1196||
|consumer_0|1197||
|empty|15||


> scenario stats



scenario: `rabbitmq-publisher-confirms`

  - duration: `00:01:00`

load simulations:

  - `inject`, rate: `100`, interval: `00:00:01`, during: `00:01:00`

|scenario and steps|ok stats|
|---|---|
|scenario name|`rabbitmq-publisher-confirms`|
|requests|total = `6000`, ok = `6000`, fail = `0`|
|RPS (req/sec)|total = `100`/s, ok = `100`/s, fail = `0`/s|
|latency (ms)|min = `0`, mean = `0.01`, max = `12.33`, StdDev = `0.17`|
|latency percentile (ms)|p50 = `0.01`, p75 = `0.01`, p95 = `0.01`, p99 = `0.03`|


> status codes for scenario: `rabbitmq-publisher-confirms`



|status code|count|message|
|---|---|---|
|published|6000||



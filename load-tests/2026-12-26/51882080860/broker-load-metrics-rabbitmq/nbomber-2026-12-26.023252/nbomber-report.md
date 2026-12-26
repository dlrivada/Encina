> test info



test suite: `Encina`

test name: `brokers`

session id: `2026-12-26_02-33-00_830b56de`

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
|latency (ms)|min = `0`, mean = `0.01`, max = `7.79`, StdDev = `0.07`|
|latency percentile (ms)|p50 = `0`, p75 = `0.01`, p95 = `0.01`, p99 = `0.03`|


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
|latency (ms)|min = `0.14`, mean = `0.38`, max = `14.75`, StdDev = `0.36`|
|latency percentile (ms)|p50 = `0.3`, p75 = `0.39`, p95 = `0.8`, p99 = `1.65`|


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
|latency (ms)|min = `0.18`, mean = `0.39`, max = `6.15`, StdDev = `0.23`|
|latency percentile (ms)|p50 = `0.34`, p75 = `0.42`, p95 = `0.66`, p99 = `1.3`|


> status codes for scenario: `rabbitmq-concurrent-consumers`



|status code|count|message|
|---|---|---|
|consumer_1|1200||
|consumer_2|1199||
|consumer_3|1199||
|consumer_4|1198||
|consumer_0|1199||
|empty|5||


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
|latency (ms)|min = `0`, mean = `0.01`, max = `1.31`, StdDev = `0.03`|
|latency percentile (ms)|p50 = `0`, p75 = `0.01`, p95 = `0.01`, p99 = `0.03`|


> status codes for scenario: `rabbitmq-publisher-confirms`



|status code|count|message|
|---|---|---|
|published|6000||



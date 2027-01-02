> test info



test suite: `Encina`

test name: `brokers`

session id: `2027-01-02_02-33-00_c2a060e4`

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
|latency (ms)|min = `0`, mean = `0`, max = `7.21`, StdDev = `0.06`|
|latency percentile (ms)|p50 = `0`, p75 = `0`, p95 = `0.01`, p99 = `0.02`|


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
|latency (ms)|min = `0.13`, mean = `0.31`, max = `13.09`, StdDev = `0.36`|
|latency percentile (ms)|p50 = `0.24`, p75 = `0.3`, p95 = `0.6`, p99 = `1.44`|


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
|latency (ms)|min = `0.14`, mean = `0.31`, max = `4.9`, StdDev = `0.22`|
|latency percentile (ms)|p50 = `0.26`, p75 = `0.31`, p95 = `0.48`, p99 = `1.13`|


> status codes for scenario: `rabbitmq-concurrent-consumers`



|status code|count|message|
|---|---|---|
|consumer_1|1198||
|consumer_2|1199||
|consumer_3|1200||
|consumer_4|1198||
|consumer_0|1200||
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
|latency (ms)|min = `0`, mean = `0`, max = `1.85`, StdDev = `0.03`|
|latency percentile (ms)|p50 = `0`, p75 = `0`, p95 = `0.01`, p99 = `0.01`|


> status codes for scenario: `rabbitmq-publisher-confirms`



|status code|count|message|
|---|---|---|
|published|6000||



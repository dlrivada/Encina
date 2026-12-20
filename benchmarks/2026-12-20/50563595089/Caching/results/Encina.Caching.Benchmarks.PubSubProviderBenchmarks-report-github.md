```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.12GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.3 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                        | Job        | IterationCount | LaunchCount | WarmupCount | subscriberCount | messageCount | Mean            | Error        | StdDev       | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |----------- |--------------- |------------ |------------ |---------------- |------------- |----------------:|-------------:|-------------:|------:|--------:|-------:|-------:|----------:|------------:|
| **PublishAsync_NoSubscriber**     | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **?**               | **?**            |        **179.9 ns** |      **0.44 ns** |      **0.29 ns** |  **0.84** |    **0.00** | **0.0019** |      **-** |     **168 B** |        **1.31** |
| SubscribeAndUnsubscribe       | Job-YFEFPZ | 10             | Default     | 3           | ?               | ?            |      1,387.7 ns |     59.39 ns |     39.29 ns |  6.50 |    0.18 | 0.0076 | 0.0057 |     776 B |        6.06 |
| PublishAsync_SingleSubscriber | Job-YFEFPZ | 10             | Default     | 3           | ?               | ?            |        213.4 ns |      0.68 ns |      0.45 ns |  1.00 |    0.00 | 0.0014 |      - |     128 B |        1.00 |
|                               |            |                |             |             |                 |              |                 |              |              |       |         |        |        |           |             |
| PublishAsync_NoSubscriber     | MediumRun  | 15             | 2           | 10          | ?               | ?            |        179.9 ns |      1.81 ns |      2.65 ns |  0.86 |    0.01 | 0.0019 |      - |     168 B |        1.31 |
| SubscribeAndUnsubscribe       | MediumRun  | 15             | 2           | 10          | ?               | ?            |      1,419.1 ns |     41.65 ns |     62.34 ns |  6.80 |    0.29 | 0.0076 | 0.0057 |     776 B |        6.06 |
| PublishAsync_SingleSubscriber | MediumRun  | 15             | 2           | 10          | ?               | ?            |        208.6 ns |      0.42 ns |      0.64 ns |  1.00 |    0.00 | 0.0014 |      - |     128 B |        1.00 |
|                               |            |                |             |             |                 |              |                 |              |              |       |         |        |        |           |             |
| **MultipleSubscribers**           | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **5**               | **?**            | **10,317,873.3 ns** | **44,082.65 ns** | **29,157.94 ns** |     **?** |       **?** |      **-** |      **-** |    **1792 B** |           **?** |
|                               |            |                |             |             |                 |              |                 |              |              |       |         |        |        |           |             |
| MultipleSubscribers           | MediumRun  | 15             | 2           | 10          | 5               | ?            | 10,262,231.9 ns | 21,003.87 ns | 31,437.61 ns |     ? |       ? |      - |      - |    1792 B |           ? |
|                               |            |                |             |             |                 |              |                 |              |              |       |         |        |        |           |             |
| **PublishBurst**                  | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **?**               | **10**           |      **2,546.6 ns** |      **8.94 ns** |      **5.91 ns** |     **?** |       **?** | **0.0191** |      **-** |    **1856 B** |           **?** |
| **MultipleSubscribers**           | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **10**              | **?**            | **10,286,520.7 ns** | **32,025.58 ns** | **19,057.91 ns** |     **?** |       **?** |      **-** |      **-** |    **2392 B** |           **?** |
|                               |            |                |             |             |                 |              |                 |              |              |       |         |        |        |           |             |
| **PublishBurst**                  | **MediumRun**  | **15**             | **2**           | **10**          | **?**               | **10**           |      **2,521.0 ns** |      **9.96 ns** |     **14.60 ns** |     **?** |       **?** | **0.0191** |      **-** |    **1856 B** |           **?** |
| **MultipleSubscribers**           | **MediumRun**  | **15**             | **2**           | **10**          | **10**              | **?**            | **10,245,802.3 ns** | **26,510.78 ns** | **38,859.16 ns** |     **?** |       **?** |      **-** |      **-** |    **2392 B** |           **?** |
|                               |            |                |             |             |                 |              |                 |              |              |       |         |        |        |           |             |
| **MultipleSubscribers**           | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **20**              | **?**            | **10,229,623.7 ns** | **51,043.85 ns** | **33,762.35 ns** |     **?** |       **?** |      **-** |      **-** |    **3592 B** |           **?** |
|                               |            |                |             |             |                 |              |                 |              |              |       |         |        |        |           |             |
| MultipleSubscribers           | MediumRun  | 15             | 2           | 10          | 20              | ?            | 10,309,378.8 ns | 17,184.61 ns | 25,188.98 ns |     ? |       ? |      - |      - |    3592 B |           ? |
|                               |            |                |             |             |                 |              |                 |              |              |       |         |        |        |           |             |
| **PublishBurst**                  | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **?**               | **50**           |     **12,513.0 ns** |     **77.10 ns** |     **51.00 ns** |     **?** |       **?** | **0.1068** |      **-** |    **9216 B** |           **?** |
|                               |            |                |             |             |                 |              |                 |              |              |       |         |        |        |           |             |
| PublishBurst                  | MediumRun  | 15             | 2           | 10          | ?               | 50           |     12,621.8 ns |     94.60 ns |    141.59 ns |     ? |       ? | 0.1068 |      - |    9216 B |           ? |
|                               |            |                |             |             |                 |              |                 |              |              |       |         |        |        |           |             |
| **PublishBurst**                  | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **?**               | **100**          |     **25,315.3 ns** |    **131.03 ns** |     **86.67 ns** |     **?** |       **?** | **0.2136** |      **-** |   **18416 B** |           **?** |
|                               |            |                |             |             |                 |              |                 |              |              |       |         |        |        |           |             |
| PublishBurst                  | MediumRun  | 15             | 2           | 10          | ?               | 100          |     25,173.0 ns |    100.66 ns |    147.55 ns |     ? |       ? | 0.2136 |      - |   18416 B |           ? |

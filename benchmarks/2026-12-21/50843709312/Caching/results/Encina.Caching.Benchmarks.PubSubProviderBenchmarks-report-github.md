```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.21GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.58 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                        | Job        | IterationCount | LaunchCount | subscriberCount | messageCount | Mean            | Error           | StdDev       | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |----------- |--------------- |------------ |---------------- |------------- |----------------:|----------------:|-------------:|------:|--------:|-------:|-------:|----------:|------------:|
| **PublishAsync_NoSubscriber**     | **Job-YFEFPZ** | **10**             | **Default**     | **?**               | **?**            |        **183.4 ns** |         **3.48 ns** |      **2.07 ns** |  **1.02** |    **0.02** | **0.0100** |      **-** |     **168 B** |        **1.31** |
| SubscribeAndUnsubscribe       | Job-YFEFPZ | 10             | Default     | ?               | ?            |      1,131.6 ns |        89.40 ns |     59.14 ns |  6.29 |    0.32 | 0.0458 | 0.0439 |     776 B |        6.06 |
| PublishAsync_SingleSubscriber | Job-YFEFPZ | 10             | Default     | ?               | ?            |        179.9 ns |         3.48 ns |      2.30 ns |  1.00 |    0.00 | 0.0076 |      - |     128 B |        1.00 |
|                               |            |                |             |                 |              |                 |                 |              |       |         |        |        |           |             |
| PublishAsync_NoSubscriber     | ShortRun   | 3              | 1           | ?               | ?            |        186.5 ns |       121.71 ns |      6.67 ns |  0.99 |    0.06 | 0.0100 |      - |     168 B |        1.31 |
| SubscribeAndUnsubscribe       | ShortRun   | 3              | 1           | ?               | ?            |      1,054.9 ns |        56.63 ns |      3.10 ns |  5.61 |    0.32 | 0.0458 | 0.0439 |     776 B |        6.06 |
| PublishAsync_SingleSubscriber | ShortRun   | 3              | 1           | ?               | ?            |        188.5 ns |       233.48 ns |     12.80 ns |  1.00 |    0.00 | 0.0076 |      - |     128 B |        1.00 |
|                               |            |                |             |                 |              |                 |                 |              |       |         |        |        |           |             |
| **MultipleSubscribers**           | **Job-YFEFPZ** | **10**             | **Default**     | **5**               | **?**            | **10,183,734.3 ns** |    **22,673.34 ns** | **14,997.01 ns** |     **?** |       **?** |      **-** |      **-** |    **1817 B** |           **?** |
|                               |            |                |             |                 |              |                 |                 |              |       |         |        |        |           |             |
| MultipleSubscribers           | ShortRun   | 3              | 1           | 5               | ?            | 10,202,462.0 ns | 1,149,445.82 ns | 63,005.00 ns |     ? |       ? |      - |      - |    1792 B |           ? |
|                               |            |                |             |                 |              |                 |                 |              |       |         |        |        |           |             |
| **PublishBurst**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**               | **10**           |      **2,097.2 ns** |        **27.53 ns** |     **16.38 ns** |     **?** |       **?** | **0.1106** |      **-** |    **1856 B** |           **?** |
| **MultipleSubscribers**           | **Job-YFEFPZ** | **10**             | **Default**     | **10**              | **?**            | **10,229,955.9 ns** |    **51,536.57 ns** | **34,088.25 ns** |     **?** |       **?** |      **-** |      **-** |    **2392 B** |           **?** |
|                               |            |                |             |                 |              |                 |                 |              |       |         |        |        |           |             |
| **PublishBurst**                  | **ShortRun**   | **3**              | **1**           | **?**               | **10**           |      **2,234.1 ns** |     **1,400.35 ns** |     **76.76 ns** |     **?** |       **?** | **0.1106** |      **-** |    **1856 B** |           **?** |
| **MultipleSubscribers**           | **ShortRun**   | **3**              | **1**           | **10**              | **?**            | **10,222,531.2 ns** |   **548,180.26 ns** | **30,047.61 ns** |     **?** |       **?** |      **-** |      **-** |    **2392 B** |           **?** |
|                               |            |                |             |                 |              |                 |                 |              |       |         |        |        |           |             |
| **MultipleSubscribers**           | **Job-YFEFPZ** | **10**             | **Default**     | **20**              | **?**            | **10,210,938.0 ns** |    **54,424.81 ns** | **35,998.64 ns** |     **?** |       **?** |      **-** |      **-** |    **3592 B** |           **?** |
|                               |            |                |             |                 |              |                 |                 |              |       |         |        |        |           |             |
| MultipleSubscribers           | ShortRun   | 3              | 1           | 20              | ?            | 10,201,969.1 ns |   425,374.28 ns | 23,316.20 ns |     ? |       ? |      - |      - |    3592 B |           ? |
|                               |            |                |             |                 |              |                 |                 |              |       |         |        |        |           |             |
| **PublishBurst**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**               | **50**           |     **10,679.0 ns** |       **182.27 ns** |    **120.56 ns** |     **?** |       **?** | **0.5493** |      **-** |    **9216 B** |           **?** |
|                               |            |                |             |                 |              |                 |                 |              |       |         |        |        |           |             |
| PublishBurst                  | ShortRun   | 3              | 1           | ?               | 50           |     10,936.0 ns |     5,456.39 ns |    299.08 ns |     ? |       ? | 0.5493 |      - |    9216 B |           ? |
|                               |            |                |             |                 |              |                 |                 |              |       |         |        |        |           |             |
| **PublishBurst**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**               | **100**          |     **20,946.2 ns** |       **338.49 ns** |    **223.89 ns** |     **?** |       **?** | **1.0986** |      **-** |   **18416 B** |           **?** |
|                               |            |                |             |                 |              |                 |                 |              |       |         |        |        |           |             |
| PublishBurst                  | ShortRun   | 3              | 1           | ?               | 100          |     21,682.1 ns |    10,292.07 ns |    564.14 ns |     ? |       ? | 1.0986 |      - |   18416 B |           ? |

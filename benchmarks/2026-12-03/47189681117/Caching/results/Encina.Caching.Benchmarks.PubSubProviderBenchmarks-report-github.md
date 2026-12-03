```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.99 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                        | Job        | IterationCount | LaunchCount | subscriberCount | messageCount | Mean            | Error         | StdDev       | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |----------- |--------------- |------------ |---------------- |------------- |----------------:|--------------:|-------------:|------:|--------:|-------:|-------:|----------:|------------:|
| **PublishAsync_NoSubscriber**     | **Job-YFEFPZ** | **10**             | **Default**     | **?**               | **?**            |        **282.0 ns** |       **2.52 ns** |      **1.67 ns** |  **0.95** |    **0.01** | **0.0100** |      **-** |     **168 B** |        **1.31** |
| SubscribeAndUnsubscribe       | Job-YFEFPZ | 10             | Default     | ?               | ?            |      1,400.7 ns |      45.16 ns |     29.87 ns |  4.70 |    0.10 | 0.0458 | 0.0439 |     776 B |        6.06 |
| PublishAsync_SingleSubscriber | Job-YFEFPZ | 10             | Default     | ?               | ?            |        298.3 ns |       2.82 ns |      1.87 ns |  1.00 |    0.00 | 0.0076 |      - |     128 B |        1.00 |
|                               |            |                |             |                 |              |                 |               |              |       |         |        |        |           |             |
| PublishAsync_NoSubscriber     | ShortRun   | 3              | 1           | ?               | ?            |        270.9 ns |      14.53 ns |      0.80 ns |  0.83 |    0.01 | 0.0100 |      - |     168 B |        1.31 |
| SubscribeAndUnsubscribe       | ShortRun   | 3              | 1           | ?               | ?            |      1,444.4 ns |     522.14 ns |     28.62 ns |  4.45 |    0.08 | 0.0458 | 0.0439 |     776 B |        6.06 |
| PublishAsync_SingleSubscriber | ShortRun   | 3              | 1           | ?               | ?            |        324.6 ns |      38.40 ns |      2.10 ns |  1.00 |    0.00 | 0.0076 |      - |     128 B |        1.00 |
|                               |            |                |             |                 |              |                 |               |              |       |         |        |        |           |             |
| **MultipleSubscribers**           | **Job-YFEFPZ** | **10**             | **Default**     | **5**               | **?**            | **10,224,412.0 ns** |  **43,660.70 ns** | **25,981.78 ns** |     **?** |       **?** |      **-** |      **-** |    **1792 B** |           **?** |
|                               |            |                |             |                 |              |                 |               |              |       |         |        |        |           |             |
| MultipleSubscribers           | ShortRun   | 3              | 1           | 5               | ?            | 10,276,949.7 ns | 490,510.95 ns | 26,886.56 ns |     ? |       ? |      - |      - |    1834 B |           ? |
|                               |            |                |             |                 |              |                 |               |              |       |         |        |        |           |             |
| **PublishBurst**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**               | **10**           |      **3,838.0 ns** |      **49.62 ns** |     **25.95 ns** |     **?** |       **?** | **0.1068** |      **-** |    **1856 B** |           **?** |
| **MultipleSubscribers**           | **Job-YFEFPZ** | **10**             | **Default**     | **10**              | **?**            | **10,229,039.1 ns** |  **49,989.46 ns** | **33,064.94 ns** |     **?** |       **?** |      **-** |      **-** |    **2392 B** |           **?** |
|                               |            |                |             |                 |              |                 |               |              |       |         |        |        |           |             |
| **PublishBurst**                  | **ShortRun**   | **3**              | **1**           | **?**               | **10**           |      **3,705.3 ns** |     **125.72 ns** |      **6.89 ns** |     **?** |       **?** | **0.1106** |      **-** |    **1856 B** |           **?** |
| **MultipleSubscribers**           | **ShortRun**   | **3**              | **1**           | **10**              | **?**            | **10,210,285.5 ns** | **602,781.16 ns** | **33,040.47 ns** |     **?** |       **?** |      **-** |      **-** |    **2408 B** |           **?** |
|                               |            |                |             |                 |              |                 |               |              |       |         |        |        |           |             |
| **MultipleSubscribers**           | **Job-YFEFPZ** | **10**             | **Default**     | **20**              | **?**            | **10,204,728.5 ns** |  **44,553.86 ns** | **29,469.62 ns** |     **?** |       **?** |      **-** |      **-** |    **3592 B** |           **?** |
|                               |            |                |             |                 |              |                 |               |              |       |         |        |        |           |             |
| MultipleSubscribers           | ShortRun   | 3              | 1           | 20              | ?            | 10,232,795.0 ns | 489,863.46 ns | 26,851.07 ns |     ? |       ? |      - |      - |    3592 B |           ? |
|                               |            |                |             |                 |              |                 |               |              |       |         |        |        |           |             |
| **PublishBurst**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**               | **50**           |     **18,435.9 ns** |      **39.55 ns** |     **23.53 ns** |     **?** |       **?** | **0.5493** |      **-** |    **9216 B** |           **?** |
|                               |            |                |             |                 |              |                 |               |              |       |         |        |        |           |             |
| PublishBurst                  | ShortRun   | 3              | 1           | ?               | 50           |     18,453.2 ns |   4,055.97 ns |    222.32 ns |     ? |       ? | 0.5493 |      - |    9216 B |           ? |
|                               |            |                |             |                 |              |                 |               |              |       |         |        |        |           |             |
| **PublishBurst**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**               | **100**          |     **36,599.6 ns** |     **174.88 ns** |    **115.67 ns** |     **?** |       **?** | **1.0986** |      **-** |   **18416 B** |           **?** |
|                               |            |                |             |                 |              |                 |               |              |       |         |        |        |           |             |
| PublishBurst                  | ShortRun   | 3              | 1           | ?               | 100          |     37,356.4 ns |   1,997.74 ns |    109.50 ns |     ? |       ? | 1.0986 |      - |   18416 B |           ? |

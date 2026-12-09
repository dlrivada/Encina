```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.81 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                        | Job        | IterationCount | LaunchCount | subscriberCount | messageCount | Mean            | Error         | StdDev       | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |----------- |--------------- |------------ |---------------- |------------- |----------------:|--------------:|-------------:|------:|--------:|-------:|-------:|----------:|------------:|
| **PublishAsync_NoSubscriber**     | **Job-YFEFPZ** | **10**             | **Default**     | **?**               | **?**            |        **177.7 ns** |       **1.00 ns** |      **0.59 ns** |  **0.86** |    **0.00** | **0.0019** |      **-** |     **168 B** |        **1.31** |
| SubscribeAndUnsubscribe       | Job-YFEFPZ | 10             | Default     | ?               | ?            |      1,159.0 ns |      47.10 ns |     28.03 ns |  5.62 |    0.13 | 0.0076 | 0.0057 |     776 B |        6.06 |
| PublishAsync_SingleSubscriber | Job-YFEFPZ | 10             | Default     | ?               | ?            |        206.2 ns |       0.31 ns |      0.20 ns |  1.00 |    0.00 | 0.0014 |      - |     128 B |        1.00 |
|                               |            |                |             |                 |              |                 |               |              |       |         |        |        |           |             |
| PublishAsync_NoSubscriber     | ShortRun   | 3              | 1           | ?               | ?            |        170.7 ns |      21.48 ns |      1.18 ns |  0.83 |    0.01 | 0.0019 |      - |     168 B |        1.31 |
| SubscribeAndUnsubscribe       | ShortRun   | 3              | 1           | ?               | ?            |      1,222.7 ns |     589.50 ns |     32.31 ns |  5.94 |    0.14 | 0.0076 | 0.0057 |     776 B |        6.06 |
| PublishAsync_SingleSubscriber | ShortRun   | 3              | 1           | ?               | ?            |        205.8 ns |      12.26 ns |      0.67 ns |  1.00 |    0.00 | 0.0014 |      - |     128 B |        1.00 |
|                               |            |                |             |                 |              |                 |               |              |       |         |        |        |           |             |
| **MultipleSubscribers**           | **Job-YFEFPZ** | **10**             | **Default**     | **5**               | **?**            | **10,283,259.6 ns** |  **32,234.81 ns** | **21,321.33 ns** |     **?** |       **?** |      **-** |      **-** |    **1792 B** |           **?** |
|                               |            |                |             |                 |              |                 |               |              |       |         |        |        |           |             |
| MultipleSubscribers           | ShortRun   | 3              | 1           | 5               | ?            | 10,255,616.3 ns |  71,452.42 ns |  3,916.55 ns |     ? |       ? |      - |      - |    1792 B |           ? |
|                               |            |                |             |                 |              |                 |               |              |       |         |        |        |           |             |
| **PublishBurst**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**               | **10**           |      **2,463.3 ns** |      **30.22 ns** |     **19.99 ns** |     **?** |       **?** | **0.0191** |      **-** |    **1856 B** |           **?** |
| **MultipleSubscribers**           | **Job-YFEFPZ** | **10**             | **Default**     | **10**              | **?**            | **10,229,878.6 ns** |  **57,761.70 ns** | **38,205.79 ns** |     **?** |       **?** |      **-** |      **-** |    **2392 B** |           **?** |
|                               |            |                |             |                 |              |                 |               |              |       |         |        |        |           |             |
| **PublishBurst**                  | **ShortRun**   | **3**              | **1**           | **?**               | **10**           |      **2,409.8 ns** |     **221.91 ns** |     **12.16 ns** |     **?** |       **?** | **0.0191** |      **-** |    **1856 B** |           **?** |
| **MultipleSubscribers**           | **ShortRun**   | **3**              | **1**           | **10**              | **?**            | **10,213,375.4 ns** | **284,803.97 ns** | **15,611.07 ns** |     **?** |       **?** |      **-** |      **-** |    **2392 B** |           **?** |
|                               |            |                |             |                 |              |                 |               |              |       |         |        |        |           |             |
| **MultipleSubscribers**           | **Job-YFEFPZ** | **10**             | **Default**     | **20**              | **?**            | **10,208,181.8 ns** |  **52,272.29 ns** | **34,574.88 ns** |     **?** |       **?** |      **-** |      **-** |    **3592 B** |           **?** |
|                               |            |                |             |                 |              |                 |               |              |       |         |        |        |           |             |
| MultipleSubscribers           | ShortRun   | 3              | 1           | 20              | ?            | 10,297,643.7 ns | 438,771.78 ns | 24,050.56 ns |     ? |       ? |      - |      - |    3592 B |           ? |
|                               |            |                |             |                 |              |                 |               |              |       |         |        |        |           |             |
| **PublishBurst**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**               | **50**           |     **12,214.7 ns** |      **38.73 ns** |     **25.62 ns** |     **?** |       **?** | **0.1068** |      **-** |    **9216 B** |           **?** |
|                               |            |                |             |                 |              |                 |               |              |       |         |        |        |           |             |
| PublishBurst                  | ShortRun   | 3              | 1           | ?               | 50           |     12,039.6 ns |     191.84 ns |     10.52 ns |     ? |       ? | 0.1068 |      - |    9216 B |           ? |
|                               |            |                |             |                 |              |                 |               |              |       |         |        |        |           |             |
| **PublishBurst**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**               | **100**          |     **24,241.8 ns** |      **90.04 ns** |     **53.58 ns** |     **?** |       **?** | **0.2136** |      **-** |   **18416 B** |           **?** |
|                               |            |                |             |                 |              |                 |               |              |       |         |        |        |           |             |
| PublishBurst                  | ShortRun   | 3              | 1           | ?               | 100          |     23,829.4 ns |     301.37 ns |     16.52 ns |     ? |       ? | 0.2136 |      - |   18416 B |           ? |

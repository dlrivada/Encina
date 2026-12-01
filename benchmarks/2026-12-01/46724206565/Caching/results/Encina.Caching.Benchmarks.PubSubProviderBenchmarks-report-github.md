```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.20GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.99 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                        | Job        | IterationCount | LaunchCount | subscriberCount | messageCount | Mean            | Error           | StdDev       | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |----------- |--------------- |------------ |---------------- |------------- |----------------:|----------------:|-------------:|------:|--------:|-------:|-------:|----------:|------------:|
| **PublishAsync_NoSubscriber**     | **Job-YFEFPZ** | **10**             | **Default**     | **?**               | **?**            |        **274.5 ns** |         **1.00 ns** |      **0.66 ns** |  **0.90** |    **0.00** | **0.0100** |      **-** |     **168 B** |        **1.31** |
| SubscribeAndUnsubscribe       | Job-YFEFPZ | 10             | Default     | ?               | ?            |      1,298.9 ns |        12.20 ns |      6.38 ns |  4.26 |    0.02 | 0.0458 | 0.0439 |     776 B |        6.06 |
| PublishAsync_SingleSubscriber | Job-YFEFPZ | 10             | Default     | ?               | ?            |        304.9 ns |         1.50 ns |      0.89 ns |  1.00 |    0.00 | 0.0076 |      - |     128 B |        1.00 |
|                               |            |                |             |                 |              |                 |                 |              |       |         |        |        |           |             |
| PublishAsync_NoSubscriber     | ShortRun   | 3              | 1           | ?               | ?            |        265.4 ns |        74.38 ns |      4.08 ns |  0.87 |    0.01 | 0.0100 |      - |     168 B |        1.31 |
| SubscribeAndUnsubscribe       | ShortRun   | 3              | 1           | ?               | ?            |      1,308.3 ns |       113.30 ns |      6.21 ns |  4.26 |    0.04 | 0.0458 | 0.0439 |     776 B |        6.06 |
| PublishAsync_SingleSubscriber | ShortRun   | 3              | 1           | ?               | ?            |        306.8 ns |        57.93 ns |      3.18 ns |  1.00 |    0.00 | 0.0076 |      - |     128 B |        1.00 |
|                               |            |                |             |                 |              |                 |                 |              |       |         |        |        |           |             |
| **MultipleSubscribers**           | **Job-YFEFPZ** | **10**             | **Default**     | **5**               | **?**            | **10,222,982.7 ns** |    **19,418.27 ns** | **11,555.50 ns** |     **?** |       **?** |      **-** |      **-** |    **1792 B** |           **?** |
|                               |            |                |             |                 |              |                 |                 |              |       |         |        |        |           |             |
| MultipleSubscribers           | ShortRun   | 3              | 1           | 5               | ?            | 10,187,297.0 ns | 1,203,355.53 ns | 65,959.98 ns |     ? |       ? |      - |      - |    1834 B |           ? |
|                               |            |                |             |                 |              |                 |                 |              |       |         |        |        |           |             |
| **PublishBurst**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**               | **10**           |      **3,781.5 ns** |        **56.95 ns** |     **37.67 ns** |     **?** |       **?** | **0.1106** |      **-** |    **1856 B** |           **?** |
| **MultipleSubscribers**           | **Job-YFEFPZ** | **10**             | **Default**     | **10**              | **?**            | **10,235,460.4 ns** |    **42,083.50 ns** | **27,835.63 ns** |     **?** |       **?** |      **-** |      **-** |    **2392 B** |           **?** |
|                               |            |                |             |                 |              |                 |                 |              |       |         |        |        |           |             |
| **PublishBurst**                  | **ShortRun**   | **3**              | **1**           | **?**               | **10**           |      **3,655.7 ns** |        **68.59 ns** |      **3.76 ns** |     **?** |       **?** | **0.1106** |      **-** |    **1856 B** |           **?** |
| **MultipleSubscribers**           | **ShortRun**   | **3**              | **1**           | **10**              | **?**            | **10,210,521.2 ns** |   **927,518.01 ns** | **50,840.39 ns** |     **?** |       **?** |      **-** |      **-** |    **2392 B** |           **?** |
|                               |            |                |             |                 |              |                 |                 |              |       |         |        |        |           |             |
| **MultipleSubscribers**           | **Job-YFEFPZ** | **10**             | **Default**     | **20**              | **?**            | **10,212,975.2 ns** |    **47,782.21 ns** | **31,604.97 ns** |     **?** |       **?** |      **-** |      **-** |    **3592 B** |           **?** |
|                               |            |                |             |                 |              |                 |                 |              |       |         |        |        |           |             |
| MultipleSubscribers           | ShortRun   | 3              | 1           | 20              | ?            | 10,271,610.9 ns |   682,402.77 ns | 37,404.80 ns |     ? |       ? |      - |      - |    3592 B |           ? |
|                               |            |                |             |                 |              |                 |                 |              |       |         |        |        |           |             |
| **PublishBurst**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**               | **50**           |     **18,317.5 ns** |       **227.56 ns** |    **150.52 ns** |     **?** |       **?** | **0.5493** |      **-** |    **9216 B** |           **?** |
|                               |            |                |             |                 |              |                 |                 |              |       |         |        |        |           |             |
| PublishBurst                  | ShortRun   | 3              | 1           | ?               | 50           |     17,864.7 ns |       563.40 ns |     30.88 ns |     ? |       ? | 0.5493 |      - |    9216 B |           ? |
|                               |            |                |             |                 |              |                 |                 |              |       |         |        |        |           |             |
| **PublishBurst**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**               | **100**          |     **37,020.8 ns** |       **214.03 ns** |    **127.37 ns** |     **?** |       **?** | **1.0986** |      **-** |   **18416 B** |           **?** |
|                               |            |                |             |                 |              |                 |                 |              |       |         |        |        |           |             |
| PublishBurst                  | ShortRun   | 3              | 1           | ?               | 100          |     36,246.9 ns |     1,805.35 ns |     98.96 ns |     ? |       ? | 1.0986 |      - |   18416 B |           ? |

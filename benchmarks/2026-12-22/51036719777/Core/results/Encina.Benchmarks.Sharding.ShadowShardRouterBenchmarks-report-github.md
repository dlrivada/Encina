```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.82 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          |  **9.104 μs** | **199.993 μs** | **10.962 μs** | **2.926 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          | 11.615 μs | 272.714 μs | 14.948 μs | 3.206 μs |  2.98 |    4.26 |    3 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          |  9.895 μs | 188.161 μs | 10.314 μs | 4.218 μs |  2.54 |    3.08 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  8.716 μs | 185.531 μs | 10.170 μs | 2.965 μs |  2.23 |    2.96 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  8.532 μs | 150.873 μs |  8.270 μs | 4.519 μs |  2.19 |    2.52 |    1 |     120 B |        1.07 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **7.621 μs** | **134.127 μs** |  **7.352 μs** | **3.376 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  7.494 μs | 132.337 μs |  7.254 μs | 3.316 μs |  1.63 |    1.77 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 12.577 μs | 253.546 μs | 13.898 μs | 4.648 μs |  2.74 |    3.29 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  7.441 μs | 136.223 μs |  7.467 μs | 3.316 μs |  1.62 |    1.81 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  7.952 μs | 139.637 μs |  7.654 μs | 3.877 μs |  1.73 |    1.87 |    1 |     120 B |        1.07 |

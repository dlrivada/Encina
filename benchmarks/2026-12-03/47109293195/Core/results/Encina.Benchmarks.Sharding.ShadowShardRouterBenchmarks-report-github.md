```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.23 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean     | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |---------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **5.365 μs** | **138.525 μs** |  **7.593 μs** | **1.372 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          | 5.849 μs | 149.520 μs |  8.196 μs | 1.663 μs |  4.80 |    8.48 |    2 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 9.818 μs | 252.519 μs | 13.841 μs | 2.384 μs |  8.06 |   14.30 |    3 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 3          | 6.460 μs | 157.231 μs |  8.618 μs | 2.123 μs |  5.30 |    9.02 |    3 |     104 B |        1.86 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          | 5.849 μs | 152.668 μs |  8.368 μs | 1.372 μs |  4.80 |    8.62 |    2 |      64 B |        1.14 |
|                                          |            |          |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         | **5.064 μs** | **113.098 μs** |  **6.199 μs** | **1.702 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         | 5.552 μs | 111.063 μs |  6.088 μs | 2.724 μs |  2.69 |    3.47 |    1 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 5.825 μs | 104.739 μs |  5.741 μs | 3.034 μs |  2.83 |    3.37 |    1 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 50         | 4.853 μs | 107.707 μs |  5.904 μs | 1.822 μs |  2.35 |    3.28 |    1 |     480 B |        8.57 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         | 5.421 μs | 108.961 μs |  5.973 μs | 2.423 μs |  2.63 |    3.40 |    1 |      64 B |        1.14 |

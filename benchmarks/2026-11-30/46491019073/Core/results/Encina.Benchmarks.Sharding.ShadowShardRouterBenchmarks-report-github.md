```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.50GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.27 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean     | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |---------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **6.396 μs** | **161.534 μs** |  **8.854 μs** | **1.562 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          | 6.343 μs | 161.211 μs |  8.836 μs | 1.673 μs |  3.57 |    5.82 |    1 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 7.057 μs | 172.486 μs |  9.455 μs | 1.953 μs |  3.97 |    6.27 |    2 |     320 B |        5.71 |
| &#39;Decorated GetAllShardIds&#39;               | 3          | 8.673 μs | 233.831 μs | 12.817 μs | 2.073 μs |  4.88 |    8.34 |    3 |     104 B |        1.86 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          | 8.553 μs | 219.781 μs | 12.047 μs | 2.393 μs |  4.82 |    7.91 |    3 |      64 B |        1.14 |
|                                          |            |          |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         | **4.647 μs** |  **99.627 μs** |  **5.461 μs** | **1.742 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         | 5.315 μs | 110.136 μs |  6.037 μs | 2.253 μs |  2.59 |    3.41 |    1 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 5.719 μs | 109.424 μs |  5.998 μs | 2.664 μs |  2.79 |    3.46 |    1 |     320 B |        5.71 |
| &#39;Decorated GetAllShardIds&#39;               | 50         | 4.363 μs |  94.572 μs |  5.184 μs | 1.733 μs |  2.13 |    2.90 |    1 |     480 B |        8.57 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         | 5.044 μs | 107.696 μs |  5.903 μs | 2.003 μs |  2.46 |    3.32 |    1 |      64 B |        1.14 |

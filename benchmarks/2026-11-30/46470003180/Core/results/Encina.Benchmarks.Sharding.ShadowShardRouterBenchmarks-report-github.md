```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.46GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.23 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean     | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |---------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **6.580 μs** | **170.785 μs** |  **9.361 μs** | **1.402 μs** |  **1.00** |    **0.00** |    **3** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          | 5.051 μs | 122.751 μs |  6.728 μs | 1.662 μs |  3.07 |    4.82 |    1 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 6.179 μs | 136.023 μs |  7.456 μs | 2.474 μs |  3.75 |    5.46 |    2 |     320 B |        5.71 |
| &#39;Decorated GetAllShardIds&#39;               | 3          | 7.041 μs | 189.463 μs | 10.385 μs | 1.292 μs |  4.28 |    7.29 |    3 |     104 B |        1.86 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          | 5.696 μs | 148.487 μs |  8.139 μs | 1.393 μs |  3.46 |    5.75 |    1 |      64 B |        1.14 |
|                                          |            |          |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         | **4.574 μs** |  **97.679 μs** |  **5.354 μs** | **1.793 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         | 4.724 μs |  99.960 μs |  5.479 μs | 2.043 μs |  2.36 |    3.19 |    1 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 5.629 μs | 104.957 μs |  5.753 μs | 2.894 μs |  2.81 |    3.46 |    2 |     320 B |        5.71 |
| &#39;Decorated GetAllShardIds&#39;               | 50         | 4.253 μs |  92.813 μs |  5.087 μs | 1.653 μs |  2.12 |    2.94 |    1 |     480 B |        8.57 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         | 4.991 μs | 104.186 μs |  5.711 μs | 2.123 μs |  2.49 |    3.34 |    1 |      64 B |        1.14 |

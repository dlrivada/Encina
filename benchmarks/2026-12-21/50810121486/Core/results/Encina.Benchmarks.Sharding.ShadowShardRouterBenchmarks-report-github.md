```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.77GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.8 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          |  **8.499 μs** | **170.278 μs** |  **9.334 μs** | **3.526 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  8.346 μs | 171.932 μs |  9.424 μs | 3.076 μs |  1.96 |    2.51 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 13.208 μs | 292.706 μs | 16.044 μs | 4.277 μs |  3.10 |    4.20 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  8.215 μs | 167.818 μs |  9.199 μs | 3.085 μs |  1.93 |    2.45 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  7.902 μs | 148.414 μs |  8.135 μs | 3.788 μs |  1.86 |    2.21 |    1 |     120 B |        1.07 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **7.688 μs** | **136.550 μs** |  **7.485 μs** | **3.737 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  8.489 μs | 116.351 μs |  6.378 μs | 5.871 μs |  1.87 |    1.73 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         |  9.748 μs | 159.099 μs |  8.721 μs | 4.829 μs |  2.15 |    2.23 |    1 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  7.988 μs | 135.530 μs |  7.429 μs | 4.137 μs |  1.76 |    1.88 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  7.561 μs | 125.124 μs |  6.858 μs | 3.717 μs |  1.67 |    1.75 |    1 |     120 B |        1.07 |

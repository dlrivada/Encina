```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.56GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.29 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          |  **8.029 μs** | **170.036 μs** |  **9.320 μs** | **3.166 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  9.038 μs | 201.957 μs | 11.070 μs | 3.293 μs |  2.52 |    3.53 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          |  9.632 μs | 178.279 μs |  9.772 μs | 4.558 μs |  2.68 |    3.27 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  9.961 μs | 203.758 μs | 11.169 μs | 3.796 μs |  2.77 |    3.64 |    2 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  8.208 μs | 174.540 μs |  9.567 μs | 3.394 μs |  2.28 |    3.09 |    1 |     120 B |        1.07 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **7.666 μs** | **115.129 μs** |  **6.311 μs** | **4.424 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  7.503 μs | 116.459 μs |  6.383 μs | 3.968 μs |  1.42 |    1.36 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 11.547 μs | 151.895 μs |  8.326 μs | 7.882 μs |  2.19 |    1.86 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  7.584 μs | 110.540 μs |  6.059 μs | 4.526 μs |  1.44 |    1.31 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  8.176 μs | 117.058 μs |  6.416 μs | 4.798 μs |  1.55 |    1.39 |    1 |     120 B |        1.07 |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.4 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean     | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |---------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **6.720 μs** | **139.423 μs** |  **7.642 μs** | **2.433 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          | 7.314 μs | 149.780 μs |  8.210 μs | 3.235 μs |  2.28 |    2.88 |    2 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 7.881 μs | 141.781 μs |  7.771 μs | 4.056 μs |  2.45 |    2.82 |    3 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          | 6.246 μs | 136.714 μs |  7.494 μs | 2.393 μs |  1.94 |    2.59 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          | 6.593 μs | 141.000 μs |  7.729 μs | 2.373 μs |  2.05 |    2.69 |    1 |     120 B |        1.07 |
|                                          |            |          |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         | **9.494 μs** | **198.620 μs** | **10.887 μs** | **3.415 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         | 8.072 μs | 110.840 μs |  6.076 μs | 4.797 μs |  1.81 |    1.74 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 7.441 μs | 121.051 μs |  6.635 μs | 3.966 μs |  1.66 |    1.79 |    1 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         | 7.485 μs | 116.296 μs |  6.375 μs | 4.517 μs |  1.67 |    1.74 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         | 7.681 μs | 118.953 μs |  6.520 μs | 4.366 μs |  1.72 |    1.78 |    1 |     120 B |        1.07 |

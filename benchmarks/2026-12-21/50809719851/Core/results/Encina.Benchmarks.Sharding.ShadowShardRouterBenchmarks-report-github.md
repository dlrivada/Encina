```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.63GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.82 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean     | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |---------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **6.697 μs** | **145.664 μs** |  **7.984 μs** | **2.503 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          | 6.670 μs | 142.378 μs |  7.804 μs | 2.674 μs |  2.35 |    3.21 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 7.655 μs | 148.627 μs |  8.147 μs | 3.445 μs |  2.70 |    3.43 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          | 6.406 μs | 135.967 μs |  7.453 μs | 2.613 μs |  2.26 |    3.07 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          | 6.864 μs | 146.573 μs |  8.034 μs | 2.534 μs |  2.42 |    3.30 |    1 |     120 B |        1.07 |
|                                          |            |          |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         | **8.332 μs** | **188.933 μs** | **10.356 μs** | **2.784 μs** |  **1.00** |    **0.00** |    **3** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         | 7.297 μs | 140.202 μs |  7.685 μs | 3.164 μs |  2.25 |    2.86 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 7.344 μs | 118.447 μs |  6.492 μs | 3.916 μs |  2.27 |    2.55 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         | 6.126 μs | 113.658 μs |  6.230 μs | 2.875 μs |  1.89 |    2.34 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         | 6.630 μs | 117.144 μs |  6.421 μs | 3.315 μs |  2.05 |    2.45 |    1 |     120 B |        1.07 |

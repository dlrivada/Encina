```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.17GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.09 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean     | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |---------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **4.994 μs** | **121.038 μs** |  **6.634 μs** | **1.603 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          | 5.435 μs | 141.219 μs |  7.741 μs | 1.092 μs |  3.72 |    6.50 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 5.789 μs | 128.813 μs |  7.061 μs | 2.084 μs |  3.96 |    6.15 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          | 5.171 μs | 131.389 μs |  7.202 μs | 1.312 μs |  3.54 |    6.07 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          | 5.058 μs | 130.558 μs |  7.156 μs | 1.042 μs |  3.46 |    6.01 |    1 |     120 B |        1.07 |
|                                          |            |          |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         | **4.540 μs** |  **99.672 μs** |  **5.463 μs** | **1.542 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         | 6.246 μs | 121.170 μs |  6.642 μs | 2.634 μs |  3.23 |    4.02 |    2 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 6.102 μs | 101.725 μs |  5.576 μs | 3.615 μs |  3.16 |    3.53 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         | 5.398 μs |  93.958 μs |  5.150 μs | 3.024 μs |  2.79 |    3.21 |    2 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         | 8.316 μs | 209.228 μs | 11.468 μs | 2.033 μs |  4.30 |    6.57 |    3 |     120 B |        1.07 |

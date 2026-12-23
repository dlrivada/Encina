```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.26GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.39 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean     | Error      | StdDev   | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |---------:|-----------:|---------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **5.692 μs** | **148.120 μs** | **8.119 μs** | **1.262 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          | 6.493 μs | 174.766 μs | 9.580 μs | 1.342 μs |  4.74 |    8.24 |    2 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 6.366 μs | 155.180 μs | 8.506 μs | 1.682 μs |  4.65 |    7.47 |    1 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          | 5.575 μs | 147.315 μs | 8.075 μs | 1.221 μs |  4.07 |    6.97 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          | 6.360 μs | 169.479 μs | 9.290 μs | 1.412 μs |  4.64 |    8.01 |    1 |     120 B |        1.07 |
|                                          |            |          |            |          |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         | **5.939 μs** | **137.260 μs** | **7.524 μs** | **2.033 μs** |  **1.00** |    **0.00** |    **4** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         | 5.227 μs | 109.177 μs | 5.984 μs | 2.243 μs |  2.46 |    3.45 |    2 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 5.755 μs | 103.365 μs | 5.666 μs | 3.034 μs |  2.71 |    3.42 |    3 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         | 5.798 μs | 140.978 μs | 7.728 μs | 1.713 μs |  2.73 |    4.30 |    4 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         | 4.357 μs |  90.630 μs | 4.968 μs | 1.753 μs |  2.05 |    2.87 |    1 |     120 B |        1.07 |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.42 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean     | Error      | StdDev   | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |---------:|-----------:|---------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **6.323 μs** | **132.727 μs** | **7.275 μs** | **2.254 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          | 6.737 μs | 139.567 μs | 7.650 μs | 2.634 μs |  2.28 |    2.92 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 7.855 μs | 150.316 μs | 8.239 μs | 3.545 μs |  2.65 |    3.20 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          | 6.954 μs | 148.748 μs | 8.153 μs | 2.704 μs |  2.35 |    3.09 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          | 6.734 μs | 143.389 μs | 7.860 μs | 2.464 μs |  2.28 |    2.98 |    1 |     120 B |        1.07 |
|                                          |            |          |            |          |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         | **6.350 μs** | **114.252 μs** | **6.263 μs** | **3.075 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         | 6.710 μs | 135.323 μs | 7.418 μs | 2.614 μs |  1.82 |    2.23 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 7.471 μs | 103.238 μs | 5.659 μs | 4.707 μs |  2.03 |    1.90 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         | 7.958 μs | 167.856 μs | 9.201 μs | 2.934 μs |  2.16 |    2.74 |    3 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         | 6.363 μs | 114.693 μs | 6.287 μs | 3.105 μs |  1.73 |    1.94 |    1 |     120 B |        1.07 |

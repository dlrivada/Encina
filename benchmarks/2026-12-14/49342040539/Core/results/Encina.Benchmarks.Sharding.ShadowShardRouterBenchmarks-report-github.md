```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.95 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean     | Error      | StdDev   | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |---------:|-----------:|---------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **6.476 μs** | **130.188 μs** | **7.136 μs** | **2.784 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          | 6.744 μs | 144.485 μs | 7.920 μs | 2.424 μs |  2.12 |    2.83 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 7.495 μs | 146.224 μs | 8.015 μs | 3.325 μs |  2.35 |    2.93 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          | 6.373 μs | 141.640 μs | 7.764 μs | 2.354 μs |  2.00 |    2.75 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          | 6.760 μs | 143.303 μs | 7.855 μs | 2.524 μs |  2.12 |    2.81 |    1 |     120 B |        1.07 |
|                                          |            |          |            |          |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         | **5.989 μs** | **105.752 μs** | **5.797 μs** | **3.024 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         | 5.922 μs | 103.330 μs | 5.664 μs | 2.854 μs |  1.68 |    1.84 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 7.058 μs | 105.780 μs | 5.798 μs | 3.846 μs |  2.00 |    1.97 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         | 5.809 μs | 109.965 μs | 6.028 μs | 2.414 μs |  1.64 |    1.92 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         | 6.319 μs | 106.936 μs | 5.861 μs | 3.235 μs |  1.79 |    1.92 |    1 |     120 B |        1.07 |

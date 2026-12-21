```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.79 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean     | Error      | StdDev   | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |---------:|-----------:|---------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **7.201 μs** | **158.751 μs** | **8.702 μs** | **2.634 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          | 6.420 μs | 137.937 μs | 7.561 μs | 2.363 μs |  2.17 |    3.00 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 7.351 μs | 141.645 μs | 7.764 μs | 3.024 μs |  2.49 |    3.17 |    1 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          | 7.678 μs | 157.045 μs | 8.608 μs | 2.874 μs |  2.60 |    3.45 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          | 7.064 μs | 151.623 μs | 8.311 μs | 2.554 μs |  2.39 |    3.30 |    1 |     120 B |        1.07 |
|                                          |            |          |            |          |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         | **6.283 μs** | **110.731 μs** | **6.070 μs** | **2.905 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         | 7.631 μs | 156.778 μs | 8.594 μs | 3.025 μs |  2.03 |    2.47 |    3 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 6.914 μs | 103.048 μs | 5.648 μs | 3.896 μs |  1.84 |    1.76 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         | 5.796 μs | 106.557 μs | 5.841 μs | 2.524 μs |  1.54 |    1.72 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         | 6.409 μs | 119.028 μs | 6.524 μs | 2.794 μs |  1.70 |    1.92 |    1 |     120 B |        1.07 |

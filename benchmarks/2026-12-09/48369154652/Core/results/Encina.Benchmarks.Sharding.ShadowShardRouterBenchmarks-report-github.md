```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.25GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.88 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          |  **5.268 μs** | **129.765 μs** |  **7.113 μs** | **1.683 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  6.784 μs | 173.194 μs |  9.493 μs | 2.003 μs |  4.93 |    8.83 |    3 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          |  6.136 μs | 138.105 μs |  7.570 μs | 2.454 μs |  4.46 |    7.27 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  5.532 μs | 130.140 μs |  7.133 μs | 1.893 μs |  4.02 |    6.77 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  5.475 μs | 137.791 μs |  7.553 μs | 1.693 μs |  3.98 |    7.05 |    1 |     120 B |        1.07 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **5.325 μs** | **100.638 μs** |  **5.516 μs** | **2.543 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  5.799 μs | 106.523 μs |  5.839 μs | 2.785 μs |  2.03 |    2.38 |    2 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 10.600 μs | 262.486 μs | 14.388 μs | 2.835 μs |  3.71 |    5.50 |    4 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  7.508 μs | 191.041 μs | 10.472 μs | 1.883 μs |  2.63 |    3.99 |    3 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  5.708 μs | 123.507 μs |  6.770 μs | 2.233 μs |  2.00 |    2.66 |    1 |     120 B |        1.07 |

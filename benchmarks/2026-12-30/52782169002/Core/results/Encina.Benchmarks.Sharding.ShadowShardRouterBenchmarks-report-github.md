```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.41 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          |  **8.159 μs** | **157.610 μs** |  **8.639 μs** | **3.236 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  9.203 μs | 192.459 μs | 10.549 μs | 3.436 μs |  2.10 |    2.66 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          |  9.267 μs | 161.521 μs |  8.853 μs | 4.388 μs |  2.12 |    2.33 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  7.617 μs | 148.127 μs |  8.119 μs | 3.086 μs |  1.74 |    2.08 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          | 10.075 μs | 222.183 μs | 12.179 μs | 3.296 μs |  2.30 |    3.04 |    3 |     120 B |        1.07 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **8.025 μs** | **143.750 μs** |  **7.879 μs** | **3.596 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  8.052 μs | 155.222 μs |  8.508 μs | 3.356 μs |  1.70 |    1.98 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 17.389 μs | 367.141 μs | 20.124 μs | 5.900 μs |  3.68 |    4.60 |    3 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  7.868 μs | 150.860 μs |  8.269 μs | 3.326 μs |  1.66 |    1.93 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  8.446 μs | 134.377 μs |  7.366 μs | 4.539 μs |  1.79 |    1.80 |    2 |     120 B |        1.07 |

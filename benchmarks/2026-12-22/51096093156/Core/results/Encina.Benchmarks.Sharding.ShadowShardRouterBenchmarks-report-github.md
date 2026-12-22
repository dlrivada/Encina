```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.78 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean     | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |---------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **6.436 μs** | **137.556 μs** |  **7.540 μs** | **2.443 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          | 6.680 μs | 147.142 μs |  8.065 μs | 2.384 μs |  2.34 |    3.24 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 7.314 μs | 142.817 μs |  7.828 μs | 3.154 μs |  2.57 |    3.23 |    1 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          | 6.837 μs | 145.659 μs |  7.984 μs | 2.644 μs |  2.40 |    3.23 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          | 8.149 μs | 188.329 μs | 10.323 μs | 2.774 μs |  2.86 |    4.10 |    1 |     120 B |        1.07 |
|                                          |            |          |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         | **7.421 μs** | **153.029 μs** |  **8.388 μs** | **2.734 μs** |  **1.00** |    **0.00** |    **3** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         | 6.006 μs | 107.540 μs |  5.895 μs | 2.784 μs |  1.68 |    1.92 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 7.154 μs | 107.779 μs |  5.908 μs | 4.146 μs |  2.00 |    2.03 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         | 5.635 μs | 110.107 μs |  6.035 μs | 2.404 μs |  1.57 |    1.92 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         | 6.173 μs | 111.541 μs |  6.114 μs | 2.804 μs |  1.72 |    1.98 |    1 |     120 B |        1.07 |

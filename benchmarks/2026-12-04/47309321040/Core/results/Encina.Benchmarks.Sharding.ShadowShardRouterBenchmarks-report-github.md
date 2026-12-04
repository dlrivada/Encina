```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.27 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **10.045 μs** | **224.370 μs** | **12.298 μs** | **3.116 μs** |  **1.00** |    **0.00** |    **2** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          | 10.109 μs | 228.902 μs | 12.547 μs | 3.006 μs |  2.43 |    3.40 |    2 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          |  9.140 μs | 166.174 μs |  9.109 μs | 4.007 μs |  2.20 |    2.60 |    2 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  9.585 μs | 201.587 μs | 11.050 μs | 3.387 μs |  2.31 |    3.04 |    2 |     104 B |        1.86 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  8.235 μs | 162.452 μs |  8.905 μs | 3.326 μs |  1.98 |    2.49 |    1 |      64 B |        1.14 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **7.901 μs** | **136.794 μs** |  **7.498 μs** | **3.907 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  8.262 μs | 152.500 μs |  8.359 μs | 3.546 μs |  1.72 |    1.93 |    1 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 10.617 μs | 139.205 μs |  7.630 μs | 7.133 μs |  2.21 |    1.96 |    2 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  7.998 μs | 151.119 μs |  8.283 μs | 3.256 μs |  1.66 |    1.91 |    1 |     480 B |        8.57 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  8.302 μs | 136.020 μs |  7.456 μs | 4.629 μs |  1.73 |    1.78 |    1 |      64 B |        1.14 |

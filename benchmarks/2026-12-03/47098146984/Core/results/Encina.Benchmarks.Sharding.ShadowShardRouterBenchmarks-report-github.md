```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.20GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.27 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          |  **8.028 μs** | **157.366 μs** |  **8.626 μs** | **3.337 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  9.357 μs | 191.912 μs | 10.519 μs | 3.556 μs |  2.24 |    2.81 |    3 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          |  9.004 μs | 152.321 μs |  8.349 μs | 4.559 μs |  2.15 |    2.34 |    2 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 3          | 10.810 μs | 237.275 μs | 13.006 μs | 3.367 μs |  2.58 |    3.43 |    3 |     104 B |        1.86 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  9.197 μs | 187.288 μs | 10.266 μs | 3.477 μs |  2.20 |    2.75 |    3 |      64 B |        1.14 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **8.656 μs** | **169.860 μs** |  **9.311 μs** | **3.427 μs** |  **1.00** |    **0.00** |    **2** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  7.718 μs | 131.608 μs |  7.214 μs | 3.857 μs |  1.70 |    1.85 |    1 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         |  9.024 μs | 139.527 μs |  7.648 μs | 4.709 μs |  1.99 |    2.02 |    3 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  7.531 μs | 130.266 μs |  7.140 μs | 3.697 μs |  1.66 |    1.83 |    1 |     480 B |        8.57 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  8.125 μs | 130.295 μs |  7.142 μs | 4.118 μs |  1.79 |    1.87 |    1 |      64 B |        1.14 |

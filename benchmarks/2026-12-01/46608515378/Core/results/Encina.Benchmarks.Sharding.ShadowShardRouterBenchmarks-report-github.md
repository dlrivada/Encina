```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.32 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          |  **8.005 μs** | **161.788 μs** |  **8.868 μs** | **2.965 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  8.156 μs | 168.617 μs |  9.242 μs | 2.996 μs |  2.03 |    2.57 |    1 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          |  9.421 μs | 159.837 μs |  8.761 μs | 4.479 μs |  2.35 |    2.56 |    2 |     320 B |        5.71 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  9.705 μs | 206.838 μs | 11.337 μs | 3.406 μs |  2.42 |    3.14 |    3 |     104 B |        1.86 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  8.690 μs | 158.103 μs |  8.666 μs | 3.837 μs |  2.17 |    2.49 |    2 |      64 B |        1.14 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **8.199 μs** | **137.850 μs** |  **7.556 μs** | **3.997 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  7.928 μs | 140.184 μs |  7.684 μs | 3.497 μs |  1.54 |    1.65 |    1 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         |  9.301 μs | 140.089 μs |  7.679 μs | 5.079 μs |  1.80 |    1.72 |    2 |     320 B |        5.71 |
| &#39;Decorated GetAllShardIds&#39;               | 50         | 16.257 μs | 393.101 μs | 21.547 μs | 3.957 μs |  3.15 |    4.36 |    3 |     480 B |        8.57 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  8.192 μs | 135.079 μs |  7.404 μs | 3.967 μs |  1.59 |    1.62 |    1 |      64 B |        1.14 |

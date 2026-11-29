```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.60GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method                                   | ShardCount | Mean     | Error     | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |---------:|----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **1.776 μs** | **0.1434 μs** | **0.2010 μs** | **1.762 μs** |  **1.01** |    **0.16** |    **2** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          | 1.477 μs | 0.0457 μs | 0.0610 μs | 1.469 μs |  0.84 |    0.10 |    1 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 2.494 μs | 0.3036 μs | 0.4256 μs | 2.408 μs |  1.42 |    0.29 |    3 |     320 B |        5.71 |
| &#39;Decorated GetAllShardIds&#39;               | 3          | 2.494 μs | 0.5125 μs | 0.7015 μs | 2.361 μs |  1.42 |    0.42 |    3 |     104 B |        1.86 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          | 1.872 μs | 0.2630 μs | 0.3687 μs | 1.874 μs |  1.07 |    0.24 |    2 |      64 B |        1.14 |
|                                          |            |          |           |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         | **3.082 μs** | **0.2529 μs** | **0.3627 μs** | **2.998 μs** |  **1.01** |    **0.16** |    **1** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         | 4.041 μs | 0.9791 μs | 1.3402 μs | 4.883 μs |  1.33 |    0.46 |    3 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 3.955 μs | 0.1598 μs | 0.2133 μs | 3.971 μs |  1.30 |    0.16 |    2 |     320 B |        5.71 |
| &#39;Decorated GetAllShardIds&#39;               | 50         | 3.862 μs | 0.7080 μs | 0.9925 μs | 4.274 μs |  1.27 |    0.35 |    2 |     480 B |        8.57 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         | 4.400 μs | 0.7033 μs | 0.9627 μs | 5.000 μs |  1.45 |    0.35 |    3 |      64 B |        1.14 |

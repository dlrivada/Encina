```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.18GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.19 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean     | Error      | StdDev   | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |---------:|-----------:|---------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **5.111 μs** | **128.279 μs** | **7.031 μs** | **1.672 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          | 5.211 μs | 132.332 μs | 7.254 μs | 1.302 μs |  4.94 |    9.53 |    2 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 5.762 μs | 134.830 μs | 7.390 μs | 2.063 μs |  5.46 |    9.94 |    3 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 3          | 5.282 μs | 129.695 μs | 7.109 μs | 1.523 μs |  5.01 |    9.43 |    2 |     104 B |        1.86 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          | 5.959 μs | 151.644 μs | 8.312 μs | 1.402 μs |  5.65 |   10.92 |    3 |      64 B |        1.14 |
|                                          |            |          |            |          |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         | **4.681 μs** | **102.571 μs** | **5.622 μs** | **1.833 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         | 5.071 μs | 106.677 μs | 5.847 μs | 2.303 μs |  2.68 |    3.73 |    2 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 5.422 μs |  96.786 μs | 5.305 μs | 2.894 μs |  2.87 |    3.55 |    3 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 50         | 5.128 μs | 107.972 μs | 5.918 μs | 1.903 μs |  2.71 |    3.77 |    2 |     480 B |        8.57 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         | 5.141 μs | 117.828 μs | 6.459 μs | 2.003 μs |  2.72 |    4.04 |    2 |      64 B |        1.14 |

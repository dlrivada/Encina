```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.72 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **11.154 μs** | **275.346 μs** | **15.093 μs** | **3.144 μs** |  **1.00** |    **0.00** |    **3** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  8.626 μs | 197.212 μs | 10.810 μs | 2.840 μs |  2.65 |    4.06 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 10.272 μs | 199.780 μs | 10.951 μs | 5.312 μs |  3.16 |    4.30 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  8.597 μs | 187.182 μs | 10.260 μs | 3.463 μs |  2.64 |    3.90 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  9.611 μs | 212.682 μs | 11.658 μs | 3.699 μs |  2.96 |    4.41 |    2 |     120 B |        1.07 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **8.249 μs** | **133.594 μs** |  **7.323 μs** | **4.866 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  8.722 μs | 144.330 μs |  7.911 μs | 4.980 μs |  1.67 |    1.76 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 10.561 μs | 137.627 μs |  7.544 μs | 7.595 μs |  2.02 |    1.82 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         | 12.881 μs | 269.022 μs | 14.746 μs | 5.524 μs |  2.47 |    3.11 |    3 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  9.105 μs | 132.262 μs |  7.250 μs | 5.683 μs |  1.75 |    1.68 |    1 |     120 B |        1.07 |

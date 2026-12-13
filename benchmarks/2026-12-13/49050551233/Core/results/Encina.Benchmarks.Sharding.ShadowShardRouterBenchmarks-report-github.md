```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.91 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method                                   | ShardCount | Mean     | Error    | StdDev   | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |---------:|---------:|---------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **4.270 μs** | **3.799 μs** | **5.448 μs** | **1.778 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          | 6.680 μs | 4.451 μs | 6.662 μs | 1.893 μs |  3.16 |    3.60 |    3 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 4.711 μs | 3.564 μs | 5.111 μs | 2.329 μs |  2.23 |    2.73 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          | 3.979 μs | 3.667 μs | 5.140 μs | 1.602 μs |  1.88 |    2.70 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          | 6.482 μs | 4.554 μs | 6.816 μs | 1.868 μs |  3.07 |    3.66 |    3 |     120 B |        1.07 |
|                                          |            |          |          |          |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         | **5.916 μs** | **3.440 μs** | **5.149 μs** | **2.463 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         | 6.079 μs | 3.656 μs | 5.471 μs | 2.389 μs |  1.86 |    2.11 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 6.789 μs | 3.374 μs | 5.050 μs | 3.501 μs |  2.07 |    2.05 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         | 6.159 μs | 4.171 μs | 6.243 μs | 2.239 μs |  1.88 |    2.35 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         | 6.190 μs | 3.582 μs | 5.361 μs | 2.744 μs |  1.89 |    2.09 |    1 |     120 B |        1.07 |

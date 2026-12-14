```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.97 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean     | Error      | StdDev   | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |---------:|-----------:|---------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **5.825 μs** | **151.264 μs** | **8.291 μs** | **1.342 μs** |  **1.00** |    **0.00** |    **3** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          | 5.255 μs | 130.582 μs | 7.158 μs | 1.472 μs |  3.78 |    6.25 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 6.189 μs | 146.778 μs | 8.045 μs | 2.263 μs |  4.46 |    7.10 |    3 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          | 5.281 μs | 140.437 μs | 7.698 μs | 1.181 μs |  3.80 |    6.63 |    2 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          | 5.772 μs | 149.005 μs | 8.167 μs | 1.603 μs |  4.16 |    7.07 |    3 |     120 B |        1.07 |
|                                          |            |          |            |          |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         | **4.190 μs** |  **86.470 μs** | **4.740 μs** | **1.723 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         | 4.420 μs |  98.316 μs | 5.389 μs | 1.712 μs |  2.24 |    3.11 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 5.839 μs | 109.515 μs | 6.003 μs | 2.845 μs |  2.96 |    3.61 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         | 4.590 μs | 107.701 μs | 5.903 μs | 1.502 μs |  2.33 |    3.37 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         | 6.146 μs | 145.746 μs | 7.989 μs | 1.842 μs |  3.12 |    4.55 |    3 |     120 B |        1.07 |

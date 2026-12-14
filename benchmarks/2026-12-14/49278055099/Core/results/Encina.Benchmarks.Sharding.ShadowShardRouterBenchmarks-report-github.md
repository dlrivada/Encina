```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.10GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.86 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean     | Error      | StdDev   | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |---------:|-----------:|---------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **5.969 μs** | **153.213 μs** | **8.398 μs** | **1.342 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          | 6.793 μs | 177.392 μs | 9.723 μs | 1.672 μs |  4.34 |    7.21 |    3 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 6.747 μs | 156.010 μs | 8.551 μs | 2.443 μs |  4.31 |    6.50 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          | 5.799 μs | 148.453 μs | 8.137 μs | 1.272 μs |  3.71 |    6.06 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          | 5.999 μs | 153.196 μs | 8.397 μs | 1.572 μs |  3.83 |    6.25 |    1 |     120 B |        1.07 |
|                                          |            |          |            |          |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         | **4.824 μs** | **102.927 μs** | **5.642 μs** | **1.692 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         | 5.141 μs | 114.721 μs | 6.288 μs | 1.903 μs |  2.35 |    3.22 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 5.633 μs | 107.339 μs | 5.884 μs | 2.613 μs |  2.58 |    3.12 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         | 4.825 μs | 106.476 μs | 5.836 μs | 1.812 μs |  2.21 |    2.99 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         | 7.048 μs | 161.135 μs | 8.832 μs | 2.733 μs |  3.22 |    4.50 |    2 |     120 B |        1.07 |

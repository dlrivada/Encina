```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.19GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.35 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean     | Error      | StdDev   | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |---------:|-----------:|---------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **5.558 μs** | **141.294 μs** | **7.745 μs** | **1.463 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          | 5.949 μs | 152.252 μs | 8.345 μs | 1.703 μs |  4.24 |    7.30 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 6.964 μs | 170.660 μs | 9.354 μs | 1.933 μs |  4.97 |    8.26 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          | 5.492 μs | 144.640 μs | 7.928 μs | 1.162 μs |  3.92 |    6.89 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          | 5.325 μs | 133.138 μs | 7.298 μs | 1.633 μs |  3.80 |    6.41 |    1 |     120 B |        1.07 |
|                                          |            |          |            |          |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         | **4.851 μs** | **101.209 μs** | **5.548 μs** | **2.094 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         | 4.944 μs | 101.645 μs | 5.572 μs | 1.792 μs |  2.28 |    3.08 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 5.054 μs |  91.394 μs | 5.010 μs | 2.293 μs |  2.33 |    2.87 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         | 4.844 μs | 112.313 μs | 6.156 μs | 1.692 μs |  2.24 |    3.31 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         | 4.920 μs | 107.820 μs | 5.910 μs | 2.053 μs |  2.27 |    3.21 |    1 |     120 B |        1.07 |

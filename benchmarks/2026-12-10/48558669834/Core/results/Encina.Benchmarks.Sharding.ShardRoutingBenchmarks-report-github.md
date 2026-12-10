```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.93 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean     | Error      | StdDev   | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |---------:|-----------:|---------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          | **6.486 μs** | **138.387 μs** | **7.585 μs** | **2.514 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          | 5.638 μs | 131.392 μs | 7.202 μs | 1.692 μs |  1.97 |    2.86 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          | 5.966 μs | 133.448 μs | 7.315 μs | 2.103 μs |  2.08 |    2.93 |    2 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          | 8.610 μs | 177.982 μs | 9.756 μs | 3.635 μs |  3.01 |    3.98 |    3 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 8.616 μs | 141.363 μs | 7.749 μs | 4.467 μs |  3.01 |    3.38 |    4 |     968 B |        8.64 |
| GetAllShardIds                   | 3          | 7.735 μs | 181.646 μs | 9.957 μs | 2.213 μs |  2.70 |    3.95 |    2 |     104 B |        0.93 |
| GetShardConnectionString         | 3          | 6.700 μs | 138.784 μs | 7.607 μs | 2.684 μs |  2.34 |    3.10 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          | 8.272 μs | 149.131 μs | 8.174 μs | 4.266 μs |  2.89 |    3.46 |    3 |     200 B |        1.79 |
|                                  |            |          |            |          |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         | **5.922 μs** | **110.419 μs** | **6.052 μs** | **2.774 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         | 5.027 μs | 107.752 μs | 5.906 μs | 1.673 μs |  1.53 |    1.99 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         | 6.286 μs | 149.737 μs | 8.208 μs | 1.552 μs |  1.92 |    2.72 |    3 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         | 6.313 μs | 115.390 μs | 6.325 μs | 3.074 μs |  1.93 |    2.22 |    4 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 9.905 μs | 154.937 μs | 8.493 μs | 5.178 μs |  3.02 |    3.11 |    6 |     968 B |        8.64 |
| GetAllShardIds                   | 50         | 5.785 μs | 104.402 μs | 5.723 μs | 2.864 μs |  1.77 |    2.01 |    2 |     480 B |        4.29 |
| GetShardConnectionString         | 50         | 6.209 μs | 108.836 μs | 5.966 μs | 3.054 μs |  1.90 |    2.11 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         | 7.415 μs | 109.148 μs | 5.983 μs | 4.437 μs |  2.26 |    2.24 |    5 |     200 B |        1.79 |

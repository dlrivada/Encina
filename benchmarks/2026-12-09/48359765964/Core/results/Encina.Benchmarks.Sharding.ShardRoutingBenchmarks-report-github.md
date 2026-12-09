```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.82 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median    | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|----------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **7.951 μs** | **154.032 μs** |  **8.443 μs** |  **3.426 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  6.739 μs | 158.835 μs |  8.706 μs |  1.843 μs |  1.60 |    2.26 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          |  7.611 μs | 156.114 μs |  8.557 μs |  3.046 μs |  1.81 |    2.28 |    2 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          | 11.247 μs | 241.152 μs | 13.218 μs |  3.807 μs |  2.68 |    3.49 |    6 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 10.509 μs | 162.012 μs |  8.880 μs |  5.650 μs |  2.50 |    2.56 |    5 |     968 B |        8.64 |
| GetAllShardIds                   | 3          | 10.359 μs | 232.069 μs | 12.720 μs |  3.186 μs |  2.47 |    3.33 |    4 |     104 B |        0.93 |
| GetShardConnectionString         | 3          |  7.781 μs | 148.107 μs |  8.118 μs |  3.317 μs |  1.85 |    2.20 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          |  9.464 μs | 150.672 μs |  8.259 μs |  5.180 μs |  2.25 |    2.35 |    3 |     200 B |        1.79 |
|                                  |            |           |            |           |           |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         | **14.183 μs** | **166.270 μs** |  **9.114 μs** | **16.620 μs** |  **1.00** |    **0.00** |    **4** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  6.311 μs | 131.712 μs |  7.220 μs |  2.244 μs |  0.74 |    1.10 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         |  6.612 μs | 129.166 μs |  7.080 μs |  2.615 μs |  0.77 |    1.10 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         |  8.135 μs | 143.422 μs |  7.861 μs |  3.988 μs |  0.95 |    1.27 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 11.575 μs | 145.907 μs |  7.998 μs |  7.514 μs |  1.35 |    1.51 |    4 |     968 B |        8.64 |
| GetAllShardIds                   | 50         |  8.372 μs | 164.075 μs |  8.993 μs |  3.376 μs |  0.98 |    1.40 |    2 |     480 B |        4.29 |
| GetShardConnectionString         | 50         |  7.741 μs | 132.378 μs |  7.256 μs |  3.897 μs |  0.90 |    1.19 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         |  9.297 μs | 132.681 μs |  7.273 μs |  5.249 μs |  1.08 |    1.29 |    3 |     200 B |        1.79 |

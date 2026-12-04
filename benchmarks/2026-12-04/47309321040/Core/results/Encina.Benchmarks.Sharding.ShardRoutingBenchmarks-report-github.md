```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.51GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.31 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median     | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|-----------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **7.888 μs** | **152.960 μs** |  **8.384 μs** |  **3.6450 μs** |  **1.00** |    **0.00** |    **5** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  5.348 μs | 149.868 μs |  8.215 μs |  0.7410 μs |  1.31 |    2.18 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 3          |  7.792 μs | 192.158 μs | 10.533 μs |  2.5140 μs |  1.91 |    2.85 |    4 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 3          | 24.961 μs | 333.232 μs | 18.266 μs | 31.0170 μs |  6.12 |    5.88 |    7 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 3          |  8.530 μs | 182.474 μs | 10.002 μs |  3.8760 μs |  2.09 |    2.78 |    5 |     408 B |        7.29 |
| GetAllShardIds                   | 3          |  9.114 μs | 257.921 μs | 14.138 μs |  1.0720 μs |  2.23 |    3.74 |    6 |     104 B |        1.86 |
| GetShardConnectionString         | 3          |  7.621 μs | 145.670 μs |  7.985 μs |  3.6260 μs |  1.87 |    2.28 |    3 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 3          |  6.723 μs | 120.831 μs |  6.623 μs |  2.9340 μs |  1.65 |    1.92 |    2 |     144 B |        2.57 |
|                                  |            |           |            |           |            |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         | **10.876 μs** | **228.816 μs** | **12.542 μs** |  **4.1160 μs** |  **1.00** |    **0.00** |    **5** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  4.383 μs | 100.053 μs |  5.484 μs |  1.2220 μs |  0.87 |    1.23 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 50         |  4.747 μs |  98.041 μs |  5.374 μs |  2.3230 μs |  0.95 |    1.23 |    1 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 50         | 10.506 μs | 271.578 μs | 14.886 μs |  2.8550 μs |  2.10 |    3.25 |    4 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 12.906 μs | 213.201 μs | 11.686 μs |  6.2090 μs |  2.57 |    2.84 |    6 |     408 B |        7.29 |
| GetAllShardIds                   | 50         |  8.853 μs | 156.572 μs |  8.582 μs |  4.3760 μs |  1.77 |    2.04 |    3 |     480 B |        8.57 |
| GetShardConnectionString         | 50         |  5.581 μs |  88.235 μs |  4.836 μs |  2.7940 μs |  1.11 |    1.19 |    2 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 50         |  6.560 μs |  90.728 μs |  4.973 μs |  4.1560 μs |  1.31 |    1.29 |    3 |     144 B |        2.57 |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.74 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median    | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|----------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **7.402 μs** | **149.363 μs** |  **8.187 μs** |  **2.960 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  7.434 μs | 185.099 μs | 10.146 μs |  2.051 μs |  2.02 |    3.00 |    2 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          |  8.027 μs | 186.064 μs | 10.199 μs |  2.720 μs |  2.18 |    3.05 |    3 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          |  9.447 μs | 201.786 μs | 11.061 μs |  3.917 μs |  2.57 |    3.36 |    5 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          |  9.315 μs | 146.842 μs |  8.049 μs |  5.548 μs |  2.53 |    2.65 |    4 |     968 B |        8.64 |
| GetAllShardIds                   | 3          |  7.491 μs | 145.350 μs |  7.967 μs |  3.342 μs |  2.03 |    2.47 |    3 |     104 B |        0.93 |
| GetShardConnectionString         | 3          |  7.575 μs | 157.375 μs |  8.626 μs |  3.097 μs |  2.06 |    2.64 |    3 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          | 13.446 μs | 229.688 μs | 12.590 μs |  9.050 μs |  3.65 |    4.04 |    6 |     200 B |        1.79 |
|                                  |            |           |            |           |           |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **7.591 μs** | **118.083 μs** |  **6.473 μs** |  **4.260 μs** |  **1.00** |    **0.00** |    **3** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  5.143 μs |  97.325 μs |  5.335 μs |  2.487 μs |  1.01 |    1.13 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         |  6.057 μs | 102.233 μs |  5.604 μs |  3.187 μs |  1.19 |    1.22 |    2 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         |  7.508 μs | 107.111 μs |  5.871 μs |  4.951 μs |  1.48 |    1.34 |    3 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 11.542 μs | 155.084 μs |  8.501 μs |  7.668 μs |  2.27 |    1.98 |    4 |     968 B |        8.64 |
| GetAllShardIds                   | 50         |  6.595 μs | 102.688 μs |  5.629 μs |  4.095 μs |  1.30 |    1.25 |    2 |     480 B |        4.29 |
| GetShardConnectionString         | 50         |  7.591 μs | 114.382 μs |  6.270 μs |  5.217 μs |  1.49 |    1.41 |    3 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         | 14.371 μs |  73.059 μs |  4.005 μs | 16.519 μs |  2.83 |    1.63 |    5 |     200 B |        1.79 |

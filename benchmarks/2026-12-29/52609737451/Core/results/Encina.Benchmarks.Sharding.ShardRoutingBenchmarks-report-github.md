```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.35 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median    | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|----------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          | **10.618 μs** | **251.879 μs** | **13.806 μs** |  **3.392 μs** |  **1.00** |    **0.00** |    **4** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  6.766 μs | 158.913 μs |  8.711 μs |  2.052 μs |  1.92 |    2.96 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          |  7.085 μs | 158.557 μs |  8.691 μs |  2.519 μs |  2.01 |    2.99 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          |  8.854 μs | 183.507 μs | 10.059 μs |  4.036 μs |  2.51 |    3.53 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 10.368 μs | 176.238 μs |  9.660 μs |  5.666 μs |  2.94 |    3.61 |    3 |     968 B |        8.64 |
| GetAllShardIds                   | 3          |  9.980 μs | 232.972 μs | 12.770 μs |  3.028 μs |  2.83 |    4.35 |    2 |     104 B |        0.93 |
| GetShardConnectionString         | 3          |  8.848 μs | 178.793 μs |  9.800 μs |  4.274 μs |  2.51 |    3.47 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          | 20.315 μs | 110.724 μs |  6.069 μs | 17.141 μs |  5.77 |    4.61 |    5 |     200 B |        1.79 |
|                                  |            |           |            |           |           |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **8.677 μs** | **162.212 μs** |  **8.891 μs** |  **4.275 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  9.917 μs | 250.035 μs | 13.705 μs |  2.170 μs |  2.11 |    3.19 |    4 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         |  9.919 μs | 169.998 μs |  9.318 μs |  5.462 μs |  2.11 |    2.37 |    5 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         |  9.286 μs | 152.245 μs |  8.345 μs |  5.175 μs |  1.98 |    2.15 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 10.684 μs | 118.111 μs |  6.474 μs |  8.100 μs |  2.27 |    1.96 |    6 |     968 B |        8.64 |
| GetAllShardIds                   | 50         |  8.452 μs | 154.442 μs |  8.465 μs |  4.236 μs |  1.80 |    2.11 |    1 |     480 B |        4.29 |
| GetShardConnectionString         | 50         |  7.989 μs | 122.985 μs |  6.741 μs |  4.995 μs |  1.70 |    1.77 |    1 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         |  9.754 μs | 117.389 μs |  6.434 μs |  6.972 μs |  2.07 |    1.87 |    3 |     200 B |        1.79 |

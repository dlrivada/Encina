```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.52GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median    | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|----------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **7.335 μs** | **157.077 μs** |  **8.610 μs** | **2.4540 μs** |  **1.00** |    **0.00** |    **5** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  4.420 μs | 120.224 μs |  6.590 μs | 0.7410 μs |  1.33 |    2.14 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          |  4.444 μs | 115.758 μs |  6.345 μs | 0.9420 μs |  1.34 |    2.08 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          |  5.067 μs | 130.673 μs |  7.163 μs | 1.2510 μs |  1.53 |    2.35 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          |  6.296 μs | 140.433 μs |  7.698 μs | 2.2540 μs |  1.90 |    2.59 |    4 |     968 B |        8.64 |
| GetAllShardIds                   | 3          |  5.064 μs | 135.847 μs |  7.446 μs | 1.1610 μs |  1.53 |    2.43 |    2 |     104 B |        0.93 |
| GetShardConnectionString         | 3          |  5.495 μs | 136.795 μs |  7.498 μs | 1.7130 μs |  1.66 |    2.47 |    3 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          |  6.500 μs | 154.180 μs |  8.451 μs | 2.3440 μs |  1.96 |    2.81 |    4 |     200 B |        1.79 |
|                                  |            |           |            |           |           |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **5.545 μs** | **130.966 μs** |  **7.179 μs** | **1.6020 μs** |  **1.00** |    **0.00** |    **3** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  7.357 μs | 110.771 μs |  6.072 μs | 8.3220 μs |  3.75 |    4.03 |    4 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         |  3.926 μs |  94.871 μs |  5.200 μs | 1.1520 μs |  2.00 |    3.02 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         |  4.811 μs | 101.025 μs |  5.538 μs | 2.2340 μs |  2.45 |    3.32 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 12.302 μs | 268.526 μs | 14.719 μs | 4.3970 μs |  6.27 |    8.74 |    5 |     968 B |        8.64 |
| GetAllShardIds                   | 50         |  4.016 μs |  94.010 μs |  5.153 μs | 1.3620 μs |  2.05 |    3.01 |    1 |     480 B |        4.29 |
| GetShardConnectionString         | 50         |  4.309 μs |  97.057 μs |  5.320 μs | 1.5020 μs |  2.20 |    3.14 |    1 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         |  5.298 μs | 103.977 μs |  5.699 μs | 2.8150 μs |  2.70 |    3.47 |    3 |     200 B |        1.79 |

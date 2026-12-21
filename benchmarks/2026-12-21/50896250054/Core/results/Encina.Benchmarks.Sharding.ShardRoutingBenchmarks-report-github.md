```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.81 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **7.825 μs** | **172.476 μs** |  **9.454 μs** | **2.844 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  7.144 μs | 165.996 μs |  9.099 μs | 2.374 μs |  2.22 |    3.24 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          |  6.203 μs | 139.018 μs |  7.620 μs | 2.143 μs |  1.92 |    2.74 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          |  7.278 μs | 139.621 μs |  7.653 μs | 3.516 μs |  2.26 |    2.86 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          |  9.891 μs | 157.410 μs |  8.628 μs | 6.389 μs |  3.07 |    3.42 |    4 |     968 B |        8.64 |
| GetAllShardIds                   | 3          |  7.692 μs | 164.334 μs |  9.008 μs | 2.805 μs |  2.39 |    3.27 |    2 |     104 B |        0.93 |
| GetShardConnectionString         | 3          | 10.249 μs | 244.182 μs | 13.384 μs | 3.295 μs |  3.18 |    4.75 |    5 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          |  7.969 μs | 143.533 μs |  7.868 μs | 3.746 μs |  2.47 |    2.99 |    3 |     200 B |        1.79 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **6.540 μs** | **113.822 μs** |  **6.239 μs** | **3.114 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  5.324 μs | 118.268 μs |  6.483 μs | 1.682 μs |  1.34 |    1.74 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         |  5.989 μs | 114.216 μs |  6.261 μs | 2.674 μs |  1.51 |    1.73 |    2 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         |  6.369 μs | 111.984 μs |  6.138 μs | 3.104 μs |  1.60 |    1.73 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         |  9.057 μs | 120.868 μs |  6.625 μs | 5.389 μs |  2.28 |    2.03 |    4 |     968 B |        8.64 |
| GetAllShardIds                   | 50         |  6.944 μs | 106.419 μs |  5.833 μs | 3.886 μs |  1.75 |    1.71 |    3 |     480 B |        4.29 |
| GetShardConnectionString         | 50         |  6.594 μs | 124.522 μs |  6.825 μs | 2.845 μs |  1.66 |    1.89 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         |  7.267 μs | 110.181 μs |  6.039 μs | 3.785 μs |  1.83 |    1.78 |    3 |     200 B |        1.79 |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.20GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.67 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **9.404 μs** | **220.752 μs** | **12.100 μs** | **2.919 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  7.232 μs | 174.673 μs |  9.574 μs | 2.373 μs |  2.18 |    3.34 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          |  7.871 μs | 183.322 μs | 10.048 μs | 2.570 μs |  2.37 |    3.53 |    2 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          |  8.725 μs | 177.817 μs |  9.747 μs | 4.167 μs |  2.63 |    3.54 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 10.651 μs | 183.222 μs | 10.043 μs | 5.630 μs |  3.21 |    3.84 |    3 |     968 B |        8.64 |
| GetAllShardIds                   | 3          |  9.130 μs | 204.343 μs | 11.201 μs | 3.329 μs |  2.75 |    3.97 |    2 |     104 B |        0.93 |
| GetShardConnectionString         | 3          |  8.953 μs | 130.772 μs |  7.168 μs | 7.981 μs |  2.70 |    2.91 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          | 10.615 μs | 187.521 μs | 10.279 μs | 6.114 μs |  3.20 |    3.89 |    3 |     200 B |        1.79 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **7.555 μs** | **119.682 μs** |  **6.560 μs** | **4.572 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  5.702 μs | 114.047 μs |  6.251 μs | 2.475 μs |  1.17 |    1.42 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         | 12.621 μs | 293.455 μs | 16.085 μs | 3.709 μs |  2.59 |    3.55 |    4 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         |  7.711 μs | 109.638 μs |  6.010 μs | 4.528 μs |  1.58 |    1.50 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 11.083 μs | 120.383 μs |  6.599 μs | 8.263 μs |  2.28 |    1.84 |    3 |     968 B |        8.64 |
| GetAllShardIds                   | 50         |  8.487 μs | 164.711 μs |  9.028 μs | 3.805 μs |  1.74 |    2.06 |    2 |     480 B |        4.29 |
| GetShardConnectionString         | 50         |  7.753 μs | 121.432 μs |  6.656 μs | 4.426 μs |  1.59 |    1.61 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         | 10.674 μs | 121.148 μs |  6.641 μs | 7.335 μs |  2.19 |    1.82 |    3 |     200 B |        1.79 |

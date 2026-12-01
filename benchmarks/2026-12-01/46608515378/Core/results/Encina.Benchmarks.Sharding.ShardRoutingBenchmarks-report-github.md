```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.83GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.93 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **9.563 μs** | **237.470 μs** | **13.017 μs** | **2.685 μs** |  **1.00** |    **0.00** |    **3** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  5.726 μs | 131.051 μs |  7.183 μs | 1.760 μs |  2.12 |    3.29 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 3          |  6.695 μs | 153.743 μs |  8.427 μs | 2.186 μs |  2.48 |    3.85 |    2 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 3          |  9.989 μs | 180.055 μs |  9.869 μs | 4.356 μs |  3.71 |    4.84 |    4 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 11.192 μs | 151.714 μs |  8.316 μs | 7.858 μs |  4.15 |    4.59 |    6 |     416 B |        7.43 |
| GetAllShardIds                   | 3          | 11.479 μs | 256.823 μs | 14.077 μs | 4.595 μs |  4.26 |    6.48 |    7 |     104 B |        1.86 |
| GetShardConnectionString         | 3          |  7.297 μs | 159.962 μs |  8.768 μs | 3.176 μs |  2.71 |    4.06 |    3 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 3          | 10.914 μs | 204.567 μs | 11.213 μs | 5.722 μs |  4.05 |    5.43 |    5 |     152 B |        2.71 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **9.693 μs** | **202.181 μs** | **11.082 μs** | **3.874 μs** |  **1.00** |    **0.00** |    **6** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  5.089 μs |  92.401 μs |  5.065 μs | 2.716 μs |  1.13 |    1.35 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 50         |  6.170 μs | 100.037 μs |  5.483 μs | 4.152 μs |  1.37 |    1.51 |    3 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 50         |  8.006 μs | 107.786 μs |  5.908 μs | 5.220 μs |  1.78 |    1.75 |    5 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 10.970 μs |  92.746 μs |  5.084 μs | 8.844 μs |  2.44 |    1.93 |    7 |     416 B |        7.43 |
| GetAllShardIds                   | 50         |  5.723 μs |  91.560 μs |  5.019 μs | 3.291 μs |  1.28 |    1.39 |    2 |     480 B |        8.57 |
| GetShardConnectionString         | 50         |  6.980 μs | 104.491 μs |  5.728 μs | 4.449 μs |  1.56 |    1.62 |    4 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 50         |  9.297 μs | 100.644 μs |  5.517 μs | 7.906 μs |  2.07 |    1.81 |    5 |     152 B |        2.71 |

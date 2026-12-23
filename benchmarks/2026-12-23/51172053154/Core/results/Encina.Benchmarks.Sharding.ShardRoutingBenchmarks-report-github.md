```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.22GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.4 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean     | Error      | StdDev    | Median    | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |---------:|-----------:|----------:|----------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          | **6.069 μs** | **139.792 μs** |  **7.662 μs** | **1.8830 μs** |  **1.00** |    **0.00** |    **4** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          | 5.054 μs | 137.817 μs |  7.554 μs | 0.9810 μs |  2.20 |    3.65 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          | 5.585 μs | 154.217 μs |  8.453 μs | 0.9110 μs |  2.43 |    4.08 |    3 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          | 6.182 μs | 154.509 μs |  8.469 μs | 1.6320 μs |  2.69 |    4.16 |    4 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 7.982 μs | 145.662 μs |  7.984 μs | 4.3570 μs |  3.48 |    4.22 |    6 |     968 B |        8.64 |
| GetAllShardIds                   | 3          | 5.321 μs | 138.277 μs |  7.579 μs | 1.1210 μs |  2.32 |    3.69 |    2 |     104 B |        0.93 |
| GetShardConnectionString         | 3          | 7.428 μs | 167.582 μs |  9.186 μs | 2.9140 μs |  3.23 |    4.60 |    5 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          | 8.443 μs | 216.044 μs | 11.842 μs | 2.1430 μs |  3.68 |    5.79 |    7 |     200 B |        1.79 |
|                                  |            |          |            |           |           |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         | **7.568 μs** | **147.932 μs** |  **8.109 μs** | **3.1650 μs** |  **1.00** |    **0.00** |    **4** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         | 5.558 μs | 118.614 μs |  6.502 μs | 2.3630 μs |  1.40 |    1.82 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         | 5.695 μs | 143.562 μs |  7.869 μs | 1.5230 μs |  1.44 |    2.14 |    2 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         | 4.881 μs | 105.789 μs |  5.799 μs | 1.9830 μs |  1.23 |    1.62 |    1 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 7.638 μs | 111.382 μs |  6.105 μs | 4.6470 μs |  1.93 |    1.90 |    5 |     968 B |        8.64 |
| GetAllShardIds                   | 50         | 5.915 μs | 145.299 μs |  7.964 μs | 1.6820 μs |  1.49 |    2.17 |    2 |     480 B |        4.29 |
| GetShardConnectionString         | 50         | 6.032 μs | 142.449 μs |  7.808 μs | 2.2330 μs |  1.52 |    2.15 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         | 6.894 μs | 113.833 μs |  6.240 μs | 5.2180 μs |  1.74 |    1.86 |    3 |     200 B |        1.79 |

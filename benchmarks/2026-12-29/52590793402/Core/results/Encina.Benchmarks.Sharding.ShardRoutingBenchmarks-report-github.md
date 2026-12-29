```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.46 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **7.775 μs** | **154.882 μs** |  **8.490 μs** | **3.136 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  7.167 μs | 151.903 μs |  8.326 μs | 2.745 μs |  1.81 |    2.35 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          | 12.290 μs | 308.029 μs | 16.884 μs | 2.955 μs |  3.11 |    4.61 |    6 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          |  9.521 μs | 152.738 μs |  8.372 μs | 4.869 μs |  2.41 |    2.53 |    4 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 10.844 μs | 164.928 μs |  9.040 μs | 5.821 μs |  2.74 |    2.79 |    5 |     968 B |        8.64 |
| GetAllShardIds                   | 3          |  7.861 μs | 158.371 μs |  8.681 μs | 3.015 μs |  1.99 |    2.47 |    2 |     104 B |        0.93 |
| GetShardConnectionString         | 3          |  8.232 μs | 150.298 μs |  8.238 μs | 3.637 μs |  2.08 |    2.40 |    3 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          |  9.541 μs | 153.808 μs |  8.431 μs | 4.769 μs |  2.41 |    2.55 |    4 |     200 B |        1.79 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **7.774 μs** | **145.632 μs** |  **7.983 μs** | **3.246 μs** |  **1.00** |    **0.00** |    **3** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  6.315 μs | 141.150 μs |  7.737 μs | 1.894 μs |  1.45 |    1.93 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         |  6.726 μs | 130.066 μs |  7.129 μs | 2.665 μs |  1.55 |    1.83 |    2 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         |  7.758 μs | 127.755 μs |  7.003 μs | 3.937 μs |  1.79 |    1.87 |    3 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 11.184 μs | 141.263 μs |  7.743 μs | 7.204 μs |  2.58 |    2.26 |    5 |     968 B |        8.64 |
| GetAllShardIds                   | 50         |  7.801 μs | 142.991 μs |  7.838 μs | 3.346 μs |  1.80 |    2.03 |    3 |     480 B |        4.29 |
| GetShardConnectionString         | 50         |  8.232 μs | 139.353 μs |  7.638 μs | 3.847 μs |  1.90 |    2.02 |    3 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         |  9.478 μs | 145.504 μs |  7.976 μs | 5.030 μs |  2.18 |    2.17 |    4 |     200 B |        1.79 |

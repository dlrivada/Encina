```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.59GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.4 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **8.355 μs** | **186.968 μs** | **10.248 μs** | **3.065 μs** |  **1.00** |    **0.00** |    **5** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          | 15.230 μs | 441.261 μs | 24.187 μs | 1.509 μs |  4.68 |    8.38 |    8 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          |  8.273 μs | 185.188 μs | 10.151 μs | 2.831 μs |  2.54 |    3.70 |    3 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          |  8.354 μs | 158.241 μs |  8.674 μs | 3.695 μs |  2.57 |    3.30 |    4 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          |  8.020 μs | 139.824 μs |  7.664 μs | 4.067 μs |  2.46 |    2.99 |    2 |     968 B |        8.64 |
| GetAllShardIds                   | 3          | 14.297 μs | 391.404 μs | 21.454 μs | 2.116 μs |  4.39 |    7.50 |    7 |     104 B |        0.93 |
| GetShardConnectionString         | 3          |  6.200 μs | 136.858 μs |  7.502 μs | 2.325 μs |  1.90 |    2.74 |    1 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          |  9.326 μs | 131.273 μs |  7.196 μs | 6.112 μs |  2.87 |    3.05 |    6 |     200 B |        1.79 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **6.856 μs** | **106.169 μs** |  **5.819 μs** | **4.262 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  5.543 μs |  97.878 μs |  5.365 μs | 3.087 μs |  1.23 |    1.35 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         |  6.047 μs | 102.628 μs |  5.625 μs | 3.328 μs |  1.35 |    1.44 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         | 10.625 μs | 209.228 μs | 11.468 μs | 4.960 μs |  2.37 |    2.82 |    4 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 11.734 μs | 171.417 μs |  9.396 μs | 6.760 μs |  2.61 |    2.51 |    5 |     968 B |        8.64 |
| GetAllShardIds                   | 50         |  8.400 μs | 156.573 μs |  8.582 μs | 4.506 μs |  1.87 |    2.14 |    2 |     480 B |        4.29 |
| GetShardConnectionString         | 50         |  8.909 μs | 157.992 μs |  8.660 μs | 4.854 μs |  1.98 |    2.18 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         |  9.402 μs | 116.880 μs |  6.407 μs | 6.677 μs |  2.09 |    1.82 |    3 |     200 B |        1.79 |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.25 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **7.715 μs** | **174.417 μs** |  **9.560 μs** | **2.524 μs** |  **1.00** |    **0.00** |    **3** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  5.765 μs | 143.068 μs |  7.842 μs | 1.583 μs |  1.89 |    2.89 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 3          |  6.119 μs | 132.772 μs |  7.278 μs | 2.304 μs |  2.01 |    2.76 |    2 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 3          | 13.043 μs | 321.538 μs | 17.625 μs | 3.225 μs |  4.28 |    6.51 |    6 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 3          |  8.576 μs | 139.853 μs |  7.666 μs | 4.317 μs |  2.81 |    3.15 |    4 |     408 B |        7.29 |
| GetAllShardIds                   | 3          |  9.300 μs | 220.836 μs | 12.105 μs | 2.854 μs |  3.05 |    4.50 |    5 |     104 B |        1.86 |
| GetShardConnectionString         | 3          |  6.630 μs | 137.550 μs |  7.540 μs | 2.474 μs |  2.17 |    2.89 |    3 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 3          |  8.005 μs | 150.288 μs |  8.238 μs | 4.035 μs |  2.62 |    3.24 |    4 |     144 B |        2.57 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **6.179 μs** | **108.769 μs** |  **5.962 μs** | **2.934 μs** |  **1.00** |    **0.00** |    **2** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  5.175 μs | 112.878 μs |  6.187 μs | 1.633 μs |  1.40 |    1.80 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 50         |  5.311 μs | 107.254 μs |  5.879 μs | 2.053 μs |  1.43 |    1.73 |    1 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 50         |  6.186 μs | 114.510 μs |  6.277 μs | 2.764 μs |  1.67 |    1.88 |    2 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 50         |  9.818 μs | 149.188 μs |  8.177 μs | 5.288 μs |  2.65 |    2.59 |    4 |     408 B |        7.29 |
| GetAllShardIds                   | 50         |  6.156 μs | 108.798 μs |  5.964 μs | 2.884 μs |  1.66 |    1.81 |    2 |     480 B |        8.57 |
| GetShardConnectionString         | 50         |  7.444 μs | 139.248 μs |  7.633 μs | 3.605 μs |  2.01 |    2.29 |    3 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 50         |  7.330 μs | 111.725 μs |  6.124 μs | 4.626 μs |  1.98 |    1.94 |    3 |     144 B |        2.57 |

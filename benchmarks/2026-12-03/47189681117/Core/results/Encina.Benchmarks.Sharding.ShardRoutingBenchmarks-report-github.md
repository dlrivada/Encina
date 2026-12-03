```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.15GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.94 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **6.951 μs** | **130.129 μs** |  **7.133 μs** | **3.704 μs** |  **1.00** |    **0.00** |    **2** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  6.777 μs | 179.072 μs |  9.816 μs | 1.703 μs |  1.88 |    3.06 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 3          |  5.689 μs | 136.699 μs |  7.493 μs | 2.065 μs |  1.58 |    2.38 |    1 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 3          |  8.173 μs | 195.363 μs | 10.708 μs | 2.280 μs |  2.26 |    3.40 |    4 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 11.289 μs | 233.990 μs | 12.826 μs | 4.427 μs |  3.13 |    4.20 |    5 |     408 B |        7.29 |
| GetAllShardIds                   | 3          |  7.403 μs | 136.626 μs |  7.489 μs | 3.200 μs |  2.05 |    2.53 |    3 |     104 B |        1.86 |
| GetShardConnectionString         | 3          |  8.108 μs | 145.979 μs |  8.002 μs | 3.569 μs |  2.25 |    2.73 |    3 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 3          |  9.204 μs | 176.418 μs |  9.670 μs | 4.153 μs |  2.55 |    3.23 |    5 |     144 B |        2.57 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **7.857 μs** |  **85.365 μs** |  **4.679 μs** | **7.326 μs** |  **1.00** |    **0.00** |    **2** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  5.028 μs |  85.795 μs |  4.703 μs | 2.515 μs |  0.84 |    0.91 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 50         |  4.825 μs |  84.518 μs |  4.633 μs | 2.398 μs |  0.81 |    0.89 |    1 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 50         |  7.545 μs |  97.777 μs |  5.360 μs | 5.170 μs |  1.27 |    1.13 |    2 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 10.064 μs |  99.110 μs |  5.433 μs | 8.375 μs |  1.69 |    1.30 |    3 |     408 B |        7.29 |
| GetAllShardIds                   | 50         |  6.463 μs | 110.860 μs |  6.077 μs | 3.487 μs |  1.08 |    1.17 |    2 |     480 B |        8.57 |
| GetShardConnectionString         | 50         |  7.107 μs | 107.268 μs |  5.880 μs | 4.676 μs |  1.19 |    1.17 |    2 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 50         |  8.676 μs | 109.469 μs |  6.000 μs | 6.565 μs |  1.46 |    1.28 |    2 |     144 B |        2.57 |

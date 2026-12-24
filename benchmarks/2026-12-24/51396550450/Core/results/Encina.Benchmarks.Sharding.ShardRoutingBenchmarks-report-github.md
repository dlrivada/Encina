```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.11GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.5 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median    | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|----------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **7.296 μs** | **170.522 μs** |  **9.347 μs** |  **2.715 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  6.503 μs | 137.868 μs |  7.557 μs |  3.242 μs |  2.85 |    4.35 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          |  7.314 μs | 151.798 μs |  8.321 μs |  3.404 μs |  3.20 |    4.82 |    2 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          |  9.801 μs | 202.264 μs | 11.087 μs |  3.466 μs |  4.29 |    6.43 |    3 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 12.555 μs | 176.412 μs |  9.670 μs | 10.943 μs |  5.50 |    6.54 |    5 |     968 B |        8.64 |
| GetAllShardIds                   | 3          |  6.484 μs | 150.985 μs |  8.276 μs |  2.062 μs |  2.84 |    4.64 |    1 |     104 B |        0.93 |
| GetShardConnectionString         | 3          |  7.967 μs | 156.977 μs |  8.604 μs |  3.748 μs |  3.49 |    5.07 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          | 10.435 μs | 178.660 μs |  9.793 μs |  5.029 μs |  4.57 |    6.07 |    4 |     200 B |        1.79 |
|                                  |            |           |            |           |           |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **8.954 μs** | **186.657 μs** | **10.231 μs** |  **3.836 μs** |  **1.00** |    **0.00** |    **4** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  4.661 μs |  90.613 μs |  4.967 μs |  1.969 μs |  1.16 |    1.49 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         |  6.702 μs | 134.538 μs |  7.374 μs |  2.932 μs |  1.67 |    2.20 |    2 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         |  7.798 μs | 103.199 μs |  5.657 μs |  5.628 μs |  1.94 |    1.95 |    3 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         |  9.944 μs | 123.078 μs |  6.746 μs |  7.269 μs |  2.47 |    2.40 |    5 |     968 B |        8.64 |
| GetAllShardIds                   | 50         |  7.458 μs | 113.887 μs |  6.243 μs |  3.936 μs |  1.85 |    2.03 |    3 |     480 B |        4.29 |
| GetShardConnectionString         | 50         | 11.233 μs | 230.229 μs | 12.620 μs |  4.338 μs |  2.79 |    3.74 |    6 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         |  9.328 μs | 120.255 μs |  6.592 μs |  6.421 μs |  2.32 |    2.30 |    5 |     200 B |        1.79 |

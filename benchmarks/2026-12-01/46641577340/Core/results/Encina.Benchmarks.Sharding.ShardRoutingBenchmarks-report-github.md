```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.14GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.18 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **6.299 μs** | **124.832 μs** |  **6.842 μs** | **2.996 μs** |  **1.00** |    **0.00** |    **2** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  5.709 μs | 134.291 μs |  7.361 μs | 1.840 μs |  1.87 |    2.77 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 3          |  6.833 μs | 153.700 μs |  8.425 μs | 2.407 μs |  2.23 |    3.20 |    2 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 3          |  8.459 μs | 173.013 μs |  9.483 μs | 3.608 μs |  2.77 |    3.68 |    5 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 10.233 μs | 195.173 μs | 10.698 μs | 4.676 μs |  3.35 |    4.23 |    6 |     408 B |        7.29 |
| GetAllShardIds                   | 3          |  7.250 μs | 148.600 μs |  8.145 μs | 2.959 μs |  2.37 |    3.16 |    3 |     104 B |        1.86 |
| GetShardConnectionString         | 3          |  7.478 μs | 143.401 μs |  7.860 μs | 3.419 μs |  2.45 |    3.10 |    3 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 3          |  8.223 μs | 135.947 μs |  7.452 μs | 4.611 μs |  2.69 |    3.08 |    4 |     144 B |        2.57 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **8.322 μs** | **160.629 μs** |  **8.805 μs** | **3.685 μs** |  **1.00** |    **0.00** |    **3** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  5.169 μs |  89.529 μs |  4.907 μs | 2.463 μs |  1.18 |    1.31 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 50         |  6.302 μs | 101.504 μs |  5.564 μs | 3.753 μs |  1.43 |    1.52 |    2 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 50         |  8.107 μs | 121.455 μs |  6.657 μs | 4.781 μs |  1.84 |    1.86 |    2 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 10.713 μs | 129.475 μs |  7.097 μs | 7.045 μs |  2.44 |    2.16 |    4 |     408 B |        7.29 |
| GetAllShardIds                   | 50         |  7.596 μs | 125.723 μs |  6.891 μs | 4.033 μs |  1.73 |    1.86 |    2 |     480 B |        8.57 |
| GetShardConnectionString         | 50         |  6.425 μs |  98.005 μs |  5.372 μs | 3.543 μs |  1.46 |    1.49 |    2 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 50         | 12.003 μs | 166.281 μs |  9.114 μs | 6.951 μs |  2.73 |    2.62 |    4 |     144 B |        2.57 |

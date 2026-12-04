```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.27GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.15 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error        | StdDev     | Median    | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-------------:|-----------:|----------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **5.872 μs** |   **151.028 μs** |   **8.278 μs** | **1.4430 μs** |  **1.00** |    **0.00** |    **2** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  5.027 μs |   135.387 μs |   7.421 μs | 1.0320 μs |  3.50 |    6.22 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 3          |  5.134 μs |   139.812 μs |   7.664 μs | 0.8910 μs |  3.58 |    6.41 |    1 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 3          | 11.814 μs |   338.236 μs |  18.540 μs | 1.4220 μs |  8.23 |   15.36 |    6 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 14.972 μs |   345.063 μs |  18.914 μs | 5.0070 μs | 10.43 |   16.41 |    7 |     408 B |        7.29 |
| GetAllShardIds                   | 3          |  7.491 μs |   205.737 μs |  11.277 μs | 1.4720 μs |  5.22 |    9.42 |    5 |     104 B |        1.86 |
| GetShardConnectionString         | 3          |  6.800 μs |   189.727 μs |  10.400 μs | 0.9120 μs |  4.74 |    8.66 |    4 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 3          |  6.603 μs |   162.592 μs |   8.912 μs | 2.0130 μs |  4.60 |    7.61 |    3 |     144 B |        2.57 |
|                                  |            |           |              |            |           |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **4.951 μs** |   **111.006 μs** |   **6.085 μs** | **1.7430 μs** |  **1.00** |    **0.00** |    **3** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  4.036 μs |    94.111 μs |   5.159 μs | 1.3220 μs |  2.06 |    3.05 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 50         |  4.293 μs |   105.646 μs |   5.791 μs | 1.3120 μs |  2.19 |    3.39 |    1 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 50         |  5.428 μs |   116.706 μs |   6.397 μs | 2.1640 μs |  2.78 |    3.85 |    4 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 77.152 μs | 2,252.875 μs | 123.488 μs | 6.8900 μs | 39.44 |   70.17 |    6 |     408 B |        7.29 |
| GetAllShardIds                   | 50         |  4.934 μs |   105.448 μs |   5.780 μs | 1.6630 μs |  2.52 |    3.49 |    3 |     480 B |        8.57 |
| GetShardConnectionString         | 50         |  4.647 μs |   102.781 μs |   5.634 μs | 1.7930 μs |  2.38 |    3.37 |    2 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 50         |  6.567 μs |   143.261 μs |   7.853 μs | 2.0630 μs |  3.36 |    4.71 |    5 |     144 B |        2.57 |

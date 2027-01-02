```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.42 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean     | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |---------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          | **6.753 μs** | **139.040 μs** |  **7.621 μs** | **2.744 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          | 5.949 μs | 144.320 μs |  7.911 μs | 1.783 μs |  1.86 |    2.74 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          | 6.369 μs | 144.348 μs |  7.912 μs | 2.013 μs |  1.99 |    2.78 |    2 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          | 7.198 μs | 139.643 μs |  7.654 μs | 3.185 μs |  2.24 |    2.78 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 8.376 μs | 146.789 μs |  8.046 μs | 4.116 μs |  2.61 |    3.01 |    4 |     968 B |        8.64 |
| GetAllShardIds                   | 3          | 8.092 μs | 186.232 μs | 10.208 μs | 2.254 μs |  2.52 |    3.57 |    3 |     104 B |        0.93 |
| GetShardConnectionString         | 3          | 7.127 μs | 151.651 μs |  8.313 μs | 2.894 μs |  2.22 |    2.96 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          | 7.748 μs | 138.895 μs |  7.613 μs | 3.596 μs |  2.42 |    2.83 |    2 |     200 B |        1.79 |
|                                  |            |          |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         | **6.820 μs** | **124.257 μs** |  **6.811 μs** | **3.415 μs** |  **1.00** |    **0.00** |    **3** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         | 5.414 μs | 117.629 μs |  6.448 μs | 1.762 μs |  1.41 |    1.86 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         | 5.595 μs | 108.286 μs |  5.936 μs | 2.233 μs |  1.46 |    1.76 |    2 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         | 7.665 μs | 147.914 μs |  8.108 μs | 3.135 μs |  1.99 |    2.40 |    3 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 9.257 μs | 115.294 μs |  6.320 μs | 5.669 μs |  2.41 |    2.17 |    5 |     968 B |        8.64 |
| GetAllShardIds                   | 50         | 6.075 μs | 114.384 μs |  6.270 μs | 2.714 μs |  1.58 |    1.87 |    3 |     480 B |        4.29 |
| GetShardConnectionString         | 50         | 6.417 μs | 126.187 μs |  6.917 μs | 2.554 μs |  1.67 |    2.04 |    3 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         | 7.892 μs | 111.317 μs |  6.102 μs | 4.607 μs |  2.05 |    1.99 |    4 |     200 B |        1.79 |

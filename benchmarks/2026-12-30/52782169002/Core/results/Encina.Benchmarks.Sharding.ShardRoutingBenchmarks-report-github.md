```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.35GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.98 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean     | Error      | StdDev    | Median    | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |---------:|-----------:|----------:|----------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          | **5.094 μs** | **129.578 μs** |  **7.103 μs** | **1.2620 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          | 4.854 μs | 134.412 μs |  7.368 μs | 0.7320 μs |  3.62 |    6.43 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          | 5.061 μs | 134.537 μs |  7.374 μs | 1.0810 μs |  3.77 |    6.49 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          | 4.894 μs | 124.623 μs |  6.831 μs | 1.1320 μs |  3.65 |    6.06 |    1 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 7.144 μs | 148.256 μs |  8.126 μs | 3.0350 μs |  5.32 |    7.58 |    3 |     968 B |        8.64 |
| GetAllShardIds                   | 3          | 4.864 μs | 127.046 μs |  6.964 μs | 1.1110 μs |  3.62 |    6.15 |    1 |     104 B |        0.93 |
| GetShardConnectionString         | 3          | 6.784 μs | 183.733 μs | 10.071 μs | 1.4820 μs |  5.06 |    8.83 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          | 6.286 μs | 152.118 μs |  8.338 μs | 1.5930 μs |  4.68 |    7.48 |    2 |     200 B |        1.79 |
|                                  |            |          |            |           |           |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         | **4.800 μs** | **108.436 μs** |  **5.944 μs** | **1.6320 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         | 3.953 μs |  97.396 μs |  5.339 μs | 1.2120 μs |  2.11 |    3.24 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         | 4.170 μs | 103.026 μs |  5.647 μs | 1.1210 μs |  2.22 |    3.42 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         | 4.947 μs | 115.642 μs |  6.339 μs | 1.5820 μs |  2.63 |    3.89 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 6.967 μs | 106.249 μs |  5.824 μs | 3.9560 μs |  3.71 |    4.04 |    3 |     968 B |        8.64 |
| GetAllShardIds                   | 50         | 4.433 μs |  99.558 μs |  5.457 μs | 1.5730 μs |  2.36 |    3.37 |    2 |     480 B |        4.29 |
| GetShardConnectionString         | 50         | 4.513 μs | 102.470 μs |  5.617 μs | 1.6320 μs |  2.40 |    3.46 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         | 8.576 μs | 214.531 μs | 11.759 μs | 2.2730 μs |  4.57 |    7.11 |    4 |     200 B |        1.79 |

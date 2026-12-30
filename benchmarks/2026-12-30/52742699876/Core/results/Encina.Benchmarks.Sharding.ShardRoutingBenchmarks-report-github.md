```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.14GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.46 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **7.824 μs** | **154.984 μs** |  **8.495 μs** | **3.025 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  6.542 μs | 141.531 μs |  7.758 μs | 2.174 μs |  1.62 |    2.11 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          |  7.060 μs | 145.103 μs |  7.954 μs | 2.705 μs |  1.75 |    2.19 |    2 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          |  9.685 μs | 192.946 μs | 10.576 μs | 3.907 μs |  2.40 |    2.93 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 10.673 μs | 177.678 μs |  9.739 μs | 5.400 μs |  2.64 |    2.83 |    3 |     968 B |        8.64 |
| GetAllShardIds                   | 3          |  7.781 μs | 154.572 μs |  8.473 μs | 3.046 μs |  1.93 |    2.35 |    2 |     104 B |        0.93 |
| GetShardConnectionString         | 3          |  7.948 μs | 152.600 μs |  8.365 μs | 3.346 μs |  1.97 |    2.34 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          |  9.788 μs | 157.612 μs |  8.639 μs | 5.129 μs |  2.42 |    2.54 |    3 |     200 B |        1.79 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **8.479 μs** | **155.109 μs** |  **8.502 μs** | **3.727 μs** |  **1.00** |    **0.00** |    **3** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  6.252 μs | 126.972 μs |  6.960 μs | 2.365 μs |  1.28 |    1.56 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         |  7.951 μs | 165.967 μs |  9.097 μs | 2.855 μs |  1.63 |    2.03 |    2 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         |  8.309 μs | 146.079 μs |  8.007 μs | 3.858 μs |  1.71 |    1.86 |    3 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 11.548 μs | 141.732 μs |  7.769 μs | 7.434 μs |  2.37 |    2.03 |    5 |     968 B |        8.64 |
| GetAllShardIds                   | 50         |  7.501 μs | 143.809 μs |  7.883 μs | 3.106 μs |  1.54 |    1.79 |    2 |     480 B |        4.29 |
| GetShardConnectionString         | 50         |  8.195 μs | 148.629 μs |  8.147 μs | 3.577 μs |  1.68 |    1.88 |    3 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         | 10.941 μs | 179.727 μs |  9.851 μs | 5.751 μs |  2.25 |    2.33 |    4 |     200 B |        1.79 |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.44 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                | ThreadCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Completed Work Items | Lock Contentions | Allocated | Alloc Ratio |
|-------------------------------------- |------------ |----------:|-----------:|----------:|------:|--------:|-------:|---------------------:|-----------------:|----------:|------------:|
| **&#39;Concurrent LeastConnections (lease)&#39;** | **1**           | **314.66 μs** |  **56.006 μs** |  **3.070 μs** | **19.30** |    **0.17** |      **-** |                    **-** |                **-** |   **32.7 KB** |       **22.51** |
| &#39;Concurrent LeastConnections&#39;         | 1           | 279.30 μs |   9.559 μs |  0.524 μs | 17.13 |    0.06 |      - |                    - |                - |   32.7 KB |       22.51 |
| &#39;Concurrent Random&#39;                   | 1           |  17.59 μs |   2.377 μs |  0.130 μs |  1.08 |    0.01 |      - |                    - |                - |   1.45 KB |        1.00 |
| &#39;Concurrent RoundRobin&#39;               | 1           |  16.30 μs |   1.055 μs |  0.058 μs |  1.00 |    0.00 |      - |                    - |                - |   1.45 KB |        1.00 |
|                                       |             |           |            |           |       |         |        |                      |                  |           |             |
| **&#39;Concurrent LeastConnections (lease)&#39;** | **4**           | **502.02 μs** | **421.550 μs** | **23.107 μs** | **11.53** |    **0.71** |      **-** |               **2.9814** |           **2.1914** |  **33.34 KB** |       **16.61** |
| &#39;Concurrent LeastConnections&#39;         | 4           | 522.65 μs | 120.452 μs |  6.602 μs | 12.00 |    0.57 |      - |               2.9922 |           9.9199 |  33.34 KB |       16.60 |
| &#39;Concurrent Random&#39;                   | 4           |  11.55 μs |   1.225 μs |  0.067 μs |  0.27 |    0.01 | 0.0153 |               2.8729 |                - |   2.02 KB |        1.00 |
| &#39;Concurrent RoundRobin&#39;               | 4           |  43.64 μs |  43.194 μs |  2.368 μs |  1.00 |    0.00 |      - |               2.8271 |                - |   2.01 KB |        1.00 |
|                                       |             |           |            |           |       |         |        |                      |                  |           |             |
| **&#39;Concurrent LeastConnections (lease)&#39;** | **8**           | **576.43 μs** | **105.715 μs** |  **5.795 μs** | **12.19** |    **0.17** |      **-** |               **5.7090** |           **3.4131** |  **34.01 KB** |       **14.54** |
| &#39;Concurrent LeastConnections&#39;         | 8           | 540.82 μs | 138.783 μs |  7.607 μs | 11.44 |    0.18 |      - |               5.7148 |          10.3408 |  34.01 KB |       14.54 |
| &#39;Concurrent Random&#39;                   | 8           |  13.59 μs |   6.688 μs |  0.367 μs |  0.29 |    0.01 | 0.0153 |               3.4927 |                - |   2.41 KB |        1.03 |
| &#39;Concurrent RoundRobin&#39;               | 8           |  47.30 μs |  10.360 μs |  0.568 μs |  1.00 |    0.00 |      - |               3.4111 |                - |   2.34 KB |        1.00 |
|                                       |             |           |            |           |       |         |        |                      |                  |           |             |
| **&#39;Concurrent LeastConnections (lease)&#39;** | **16**          | **593.23 μs** | **187.756 μs** | **10.292 μs** | **11.16** |    **0.17** |      **-** |               **5.9102** |           **3.4453** |  **34.54 KB** |       **11.93** |
| &#39;Concurrent LeastConnections&#39;         | 16          | 548.03 μs | 268.222 μs | 14.702 μs | 10.31 |    0.24 |      - |               7.2402 |           9.7656 |  34.78 KB |       12.01 |
| &#39;Concurrent Random&#39;                   | 16          |  15.17 μs |   2.084 μs |  0.114 μs |  0.29 |    0.00 | 0.0305 |               3.4197 |                - |   3.02 KB |        1.04 |
| &#39;Concurrent RoundRobin&#39;               | 16          |  53.17 μs |   4.809 μs |  0.264 μs |  1.00 |    0.00 |      - |               3.4072 |                - |    2.9 KB |        1.00 |

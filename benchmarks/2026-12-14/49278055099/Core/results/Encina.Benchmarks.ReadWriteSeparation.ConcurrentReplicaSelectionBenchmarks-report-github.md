```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.91GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.96 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                | ThreadCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Completed Work Items | Lock Contentions | Allocated | Alloc Ratio |
|-------------------------------------- |------------ |----------:|-----------:|----------:|------:|--------:|-------:|---------------------:|-----------------:|----------:|------------:|
| **&#39;Concurrent LeastConnections (lease)&#39;** | **1**           | **316.51 μs** |  **29.791 μs** |  **1.633 μs** | **19.22** |    **0.09** |      **-** |                    **-** |                **-** |   **32.7 KB** |       **22.51** |
| &#39;Concurrent LeastConnections&#39;         | 1           | 280.64 μs |   4.195 μs |  0.230 μs | 17.04 |    0.03 |      - |                    - |                - |   32.7 KB |       22.51 |
| &#39;Concurrent Random&#39;                   | 1           |  17.41 μs |   1.364 μs |  0.075 μs |  1.06 |    0.00 |      - |                    - |                - |   1.45 KB |        1.00 |
| &#39;Concurrent RoundRobin&#39;               | 1           |  16.47 μs |   0.635 μs |  0.035 μs |  1.00 |    0.00 |      - |                    - |                - |   1.45 KB |        1.00 |
|                                       |             |           |            |           |       |         |        |                      |                  |           |             |
| **&#39;Concurrent LeastConnections (lease)&#39;** | **4**           | **508.61 μs** | **118.913 μs** |  **6.518 μs** | **11.61** |    **0.37** |      **-** |               **2.9844** |           **2.2939** |  **33.35 KB** |       **16.61** |
| &#39;Concurrent LeastConnections&#39;         | 4           | 552.40 μs | 153.256 μs |  8.400 μs | 12.61 |    0.41 |      - |               2.9961 |          12.0957 |  33.34 KB |       16.61 |
| &#39;Concurrent Random&#39;                   | 4           |  11.54 μs |   0.862 μs |  0.047 μs |  0.26 |    0.01 | 0.0153 |               2.8766 |                - |   2.02 KB |        1.01 |
| &#39;Concurrent RoundRobin&#39;               | 4           |  43.86 μs |  27.685 μs |  1.518 μs |  1.00 |    0.00 |      - |               2.8179 |                - |   2.01 KB |        1.00 |
|                                       |             |           |            |           |       |         |        |                      |                  |           |             |
| **&#39;Concurrent LeastConnections (lease)&#39;** | **8**           | **609.69 μs** | **243.037 μs** | **13.322 μs** | **13.04** |    **0.73** |      **-** |               **6.0156** |           **4.0439** |  **34.07 KB** |       **14.70** |
| &#39;Concurrent LeastConnections&#39;         | 8           | 539.93 μs | 140.218 μs |  7.686 μs | 11.55 |    0.63 |      - |               6.0801 |           9.5654 |  34.08 KB |       14.71 |
| &#39;Concurrent Random&#39;                   | 8           |  13.64 μs |   0.641 μs |  0.035 μs |  0.29 |    0.02 | 0.0153 |               3.2877 |                - |   2.37 KB |        1.02 |
| &#39;Concurrent RoundRobin&#39;               | 8           |  46.88 μs |  54.185 μs |  2.970 μs |  1.00 |    0.00 |      - |               3.2546 |                - |   2.32 KB |        1.00 |
|                                       |             |           |            |           |       |         |        |                      |                  |           |             |
| **&#39;Concurrent LeastConnections (lease)&#39;** | **16**          | **635.48 μs** | **277.207 μs** | **15.195 μs** | **12.38** |    **0.53** |      **-** |               **6.6836** |           **4.2598** |  **34.68 KB** |       **12.10** |
| &#39;Concurrent LeastConnections&#39;         | 16          | 508.23 μs | 235.221 μs | 12.893 μs |  9.90 |    0.43 |      - |               6.2637 |           8.0732 |   34.6 KB |       12.07 |
| &#39;Concurrent Random&#39;                   | 16          |  15.64 μs |   2.598 μs |  0.142 μs |  0.30 |    0.01 | 0.0305 |               3.3502 |                - |      3 KB |        1.05 |
| &#39;Concurrent RoundRobin&#39;               | 16          |  51.38 μs |  39.574 μs |  2.169 μs |  1.00 |    0.00 |      - |               3.2124 |                - |   2.87 KB |        1.00 |

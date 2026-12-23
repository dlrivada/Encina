```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.99GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.79 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                | ThreadCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Completed Work Items | Lock Contentions | Allocated | Alloc Ratio |
|-------------------------------------- |------------ |----------:|-----------:|----------:|------:|--------:|-------:|---------------------:|-----------------:|----------:|------------:|
| **&#39;Concurrent LeastConnections (lease)&#39;** | **1**           | **322.08 μs** |  **51.836 μs** |  **2.841 μs** | **19.90** |    **0.17** |      **-** |                    **-** |                **-** |   **32.7 KB** |       **22.51** |
| &#39;Concurrent LeastConnections&#39;         | 1           | 276.72 μs |  41.135 μs |  2.255 μs | 17.10 |    0.14 |      - |                    - |                - |   32.7 KB |       22.51 |
| &#39;Concurrent Random&#39;                   | 1           |  17.67 μs |   1.067 μs |  0.058 μs |  1.09 |    0.01 |      - |                    - |                - |   1.45 KB |        1.00 |
| &#39;Concurrent RoundRobin&#39;               | 1           |  16.18 μs |   1.256 μs |  0.069 μs |  1.00 |    0.00 |      - |                    - |                - |   1.45 KB |        1.00 |
|                                       |             |           |            |           |       |         |        |                      |                  |           |             |
| **&#39;Concurrent LeastConnections (lease)&#39;** | **4**           | **506.18 μs** | **150.567 μs** |  **8.253 μs** | **11.09** |    **0.30** |      **-** |               **2.9609** |           **2.0674** |  **33.34 KB** |       **16.58** |
| &#39;Concurrent LeastConnections&#39;         | 4           | 511.62 μs |  67.094 μs |  3.678 μs | 11.21 |    0.27 |      - |               2.9941 |           8.5898 |  33.34 KB |       16.58 |
| &#39;Concurrent Random&#39;                   | 4           |  11.33 μs |   2.239 μs |  0.123 μs |  0.25 |    0.01 | 0.0153 |               2.8872 |                - |   2.02 KB |        1.00 |
| &#39;Concurrent RoundRobin&#39;               | 4           |  45.66 μs |  22.963 μs |  1.259 μs |  1.00 |    0.00 |      - |               2.8464 |                - |   2.01 KB |        1.00 |
|                                       |             |           |            |           |       |         |        |                      |                  |           |             |
| **&#39;Concurrent LeastConnections (lease)&#39;** | **8**           | **556.45 μs** | **433.110 μs** | **23.740 μs** | **10.76** |    **0.47** |      **-** |               **5.2783** |           **3.0020** |  **33.94 KB** |       **14.66** |
| &#39;Concurrent LeastConnections&#39;         | 8           | 489.29 μs | 246.103 μs | 13.490 μs |  9.46 |    0.31 |      - |               5.7148 |           7.5518 |  34.01 KB |       14.70 |
| &#39;Concurrent Random&#39;                   | 8           |  12.97 μs |   1.698 μs |  0.093 μs |  0.25 |    0.01 | 0.0153 |               3.4269 |                - |    2.4 KB |        1.04 |
| &#39;Concurrent RoundRobin&#39;               | 8           |  51.72 μs |  24.434 μs |  1.339 μs |  1.00 |    0.00 |      - |               3.2232 |                - |   2.31 KB |        1.00 |
|                                       |             |           |            |           |       |         |        |                      |                  |           |             |
| **&#39;Concurrent LeastConnections (lease)&#39;** | **16**          | **536.65 μs** | **404.174 μs** | **22.154 μs** | **10.24** |    **0.70** |      **-** |               **5.7471** |           **3.4629** |   **34.5 KB** |       **12.04** |
| &#39;Concurrent LeastConnections&#39;         | 16          | 487.48 μs | 206.208 μs | 11.303 μs |  9.30 |    0.57 |      - |               5.4971 |           6.7773 |  34.47 KB |       12.03 |
| &#39;Concurrent Random&#39;                   | 16          |  15.05 μs |   3.423 μs |  0.188 μs |  0.29 |    0.02 | 0.0305 |               3.3465 |                - |      3 KB |        1.05 |
| &#39;Concurrent RoundRobin&#39;               | 16          |  52.60 μs |  66.740 μs |  3.658 μs |  1.00 |    0.00 |      - |               3.2610 |                - |   2.87 KB |        1.00 |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.20GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.6 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                | ThreadCount | Mean      | Error      | StdDev   | Ratio | RatioSD | Gen0   | Completed Work Items | Lock Contentions | Allocated | Alloc Ratio |
|-------------------------------------- |------------ |----------:|-----------:|---------:|------:|--------:|-------:|---------------------:|-----------------:|----------:|------------:|
| **&#39;Concurrent LeastConnections (lease)&#39;** | **1**           | **314.60 μs** |  **33.503 μs** | **1.836 μs** | **20.22** |    **0.11** |      **-** |                    **-** |                **-** |   **32.7 KB** |       **22.51** |
| &#39;Concurrent LeastConnections&#39;         | 1           | 262.80 μs |   8.131 μs | 0.446 μs | 16.89 |    0.04 |      - |                    - |                - |   32.7 KB |       22.51 |
| &#39;Concurrent Random&#39;                   | 1           |  16.75 μs |   2.321 μs | 0.127 μs |  1.08 |    0.01 |      - |                    - |                - |   1.45 KB |        1.00 |
| &#39;Concurrent RoundRobin&#39;               | 1           |  15.56 μs |   0.695 μs | 0.038 μs |  1.00 |    0.00 |      - |                    - |                - |   1.45 KB |        1.00 |
|                                       |             |           |            |          |       |         |        |                      |                  |           |             |
| **&#39;Concurrent LeastConnections (lease)&#39;** | **4**           | **501.58 μs** |  **29.514 μs** | **1.618 μs** | **11.26** |    **0.52** |      **-** |               **2.9658** |           **2.0547** |  **33.34 KB** |       **16.65** |
| &#39;Concurrent LeastConnections&#39;         | 4           | 501.78 μs |  65.056 μs | 3.566 μs | 11.26 |    0.53 |      - |               2.9961 |          10.9160 |  33.34 KB |       16.66 |
| &#39;Concurrent Random&#39;                   | 4           |  11.17 μs |   1.269 μs | 0.070 μs |  0.25 |    0.01 | 0.0153 |               2.9254 |                - |   2.02 KB |        1.01 |
| &#39;Concurrent RoundRobin&#39;               | 4           |  44.63 μs |  42.516 μs | 2.330 μs |  1.00 |    0.00 |      - |               2.7813 |                - |      2 KB |        1.00 |
|                                       |             |           |            |          |       |         |        |                      |                  |           |             |
| **&#39;Concurrent LeastConnections (lease)&#39;** | **8**           | **557.20 μs** |  **65.070 μs** | **3.567 μs** | **12.11** |    **0.28** |      **-** |               **5.3291** |           **3.3311** |  **33.95 KB** |       **14.59** |
| &#39;Concurrent LeastConnections&#39;         | 8           | 502.18 μs | 111.280 μs | 6.100 μs | 10.92 |    0.27 |      - |               5.9121 |           9.4932 |  34.05 KB |       14.64 |
| &#39;Concurrent Random&#39;                   | 8           |  13.29 μs |   3.977 μs | 0.218 μs |  0.29 |    0.01 | 0.0153 |               3.2720 |                - |   2.38 KB |        1.02 |
| &#39;Concurrent RoundRobin&#39;               | 8           |  46.03 μs |  21.786 μs | 1.194 μs |  1.00 |    0.00 |      - |               3.2963 |                - |   2.33 KB |        1.00 |
|                                       |             |           |            |          |       |         |        |                      |                  |           |             |
| **&#39;Concurrent LeastConnections (lease)&#39;** | **16**          | **556.97 μs** |  **43.691 μs** | **2.395 μs** | **11.69** |    **0.27** |      **-** |               **6.0273** |           **3.7959** |  **34.56 KB** |       **12.06** |
| &#39;Concurrent LeastConnections&#39;         | 16          | 494.35 μs | 104.116 μs | 5.707 μs | 10.37 |    0.26 |      - |               5.9600 |           8.5010 |  34.54 KB |       12.05 |
| &#39;Concurrent Random&#39;                   | 16          |  14.81 μs |   1.836 μs | 0.101 μs |  0.31 |    0.01 | 0.0305 |               3.3989 |                - |   3.01 KB |        1.05 |
| &#39;Concurrent RoundRobin&#39;               | 16          |  47.67 μs |  22.619 μs | 1.240 μs |  1.00 |    0.00 |      - |               3.2578 |                - |   2.87 KB |        1.00 |

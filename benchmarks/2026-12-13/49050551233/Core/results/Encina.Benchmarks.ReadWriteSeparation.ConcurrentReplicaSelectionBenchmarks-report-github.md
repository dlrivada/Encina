```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.32 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                | ThreadCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Completed Work Items | Lock Contentions | Allocated | Alloc Ratio |
|-------------------------------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|---------------------:|-----------------:|----------:|------------:|
| **&#39;Concurrent LeastConnections (lease)&#39;** | **1**           | **301.47 μs** |  **0.698 μs** |  **1.001 μs** | **20.56** |    **0.08** | **0.9766** |                    **-** |                **-** |   **32.7 KB** |       **22.51** |
| &#39;Concurrent LeastConnections&#39;         | 1           | 260.54 μs |  0.760 μs |  1.090 μs | 17.76 |    0.08 | 0.9766 |                    - |                - |   32.7 KB |       22.51 |
| &#39;Concurrent Random&#39;                   | 1           |  15.15 μs |  0.334 μs |  0.490 μs |  1.03 |    0.03 | 0.0305 |                    - |                - |   1.45 KB |        1.00 |
| &#39;Concurrent RoundRobin&#39;               | 1           |  14.67 μs |  0.019 μs |  0.029 μs |  1.00 |    0.00 | 0.0458 |                    - |                - |   1.45 KB |        1.00 |
|                                       |             |           |           |           |       |         |        |                      |                  |           |             |
| **&#39;Concurrent LeastConnections (lease)&#39;** | **4**           | **566.08 μs** |  **2.394 μs** |  **3.583 μs** | **16.25** |    **2.50** | **0.9766** |               **2.9961** |           **2.2881** |  **33.36 KB** |       **16.64** |
| &#39;Concurrent LeastConnections&#39;         | 4           | 504.59 μs |  7.947 μs | 11.895 μs | 14.48 |    2.25 | 0.9766 |               3.0000 |          12.5908 |  33.33 KB |       16.63 |
| &#39;Concurrent Random&#39;                   | 4           |  13.10 μs |  0.088 μs |  0.126 μs |  0.38 |    0.06 | 0.0763 |               2.9135 |                - |   2.02 KB |        1.01 |
| &#39;Concurrent RoundRobin&#39;               | 4           |  35.46 μs |  2.791 μs |  4.177 μs |  1.00 |    0.00 | 0.0610 |               2.8130 |                - |      2 KB |        1.00 |
|                                       |             |           |           |           |       |         |        |                      |                  |           |             |
| **&#39;Concurrent LeastConnections (lease)&#39;** | **8**           | **608.31 μs** | **13.530 μs** | **20.251 μs** | **15.66** |    **0.99** | **0.9766** |               **5.8926** |           **3.6162** |  **34.04 KB** |       **14.74** |
| &#39;Concurrent LeastConnections&#39;         | 8           | 513.97 μs | 15.381 μs | 22.545 μs | 13.23 |    0.92 | 0.9766 |               6.7461 |           8.1660 |  34.19 KB |       14.81 |
| &#39;Concurrent Random&#39;                   | 8           |  14.13 μs |  0.079 μs |  0.111 μs |  0.36 |    0.02 | 0.0916 |               3.4102 |                - |   2.36 KB |        1.02 |
| &#39;Concurrent RoundRobin&#39;               | 8           |  38.96 μs |  1.415 μs |  2.118 μs |  1.00 |    0.00 | 0.0610 |               3.2430 |                - |   2.31 KB |        1.00 |
|                                       |             |           |           |           |       |         |        |                      |                  |           |             |
| **&#39;Concurrent LeastConnections (lease)&#39;** | **16**          | **607.91 μs** | **11.024 μs** | **16.500 μs** | **16.46** |    **1.74** | **0.9766** |               **4.8848** |           **2.7070** |  **34.36 KB** |       **12.10** |
| &#39;Concurrent LeastConnections&#39;         | 16          | 591.72 μs | 34.184 μs | 51.166 μs | 16.02 |    2.14 | 1.4648 |              13.5649 |          12.4565 |  35.83 KB |       12.62 |
| &#39;Concurrent Random&#39;                   | 16          |  15.74 μs |  0.120 μs |  0.175 μs |  0.43 |    0.04 | 0.0916 |               3.3824 |                - |   2.94 KB |        1.04 |
| &#39;Concurrent RoundRobin&#39;               | 16          |  37.23 μs |  1.937 μs |  2.900 μs |  1.00 |    0.00 | 0.0916 |               3.3011 |                - |   2.84 KB |        1.00 |

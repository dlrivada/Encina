```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.34 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                | ThreadCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Completed Work Items | Lock Contentions | Allocated | Alloc Ratio |
|-------------------------------------- |------------ |----------:|-----------:|----------:|------:|--------:|-------:|---------------------:|-----------------:|----------:|------------:|
| **&#39;Concurrent LeastConnections (lease)&#39;** | **1**           | **312.11 μs** |  **33.951 μs** |  **1.861 μs** | **21.17** |    **0.13** | **0.9766** |                    **-** |                **-** |   **32.7 KB** |       **22.51** |
| &#39;Concurrent LeastConnections&#39;         | 1           | 263.53 μs |  40.024 μs |  2.194 μs | 17.88 |    0.14 | 0.9766 |                    - |                - |   32.7 KB |       22.51 |
| &#39;Concurrent Random&#39;                   | 1           |  14.45 μs |   2.832 μs |  0.155 μs |  0.98 |    0.01 | 0.0458 |               0.0000 |                - |   1.45 KB |        1.00 |
| &#39;Concurrent RoundRobin&#39;               | 1           |  14.74 μs |   0.979 μs |  0.054 μs |  1.00 |    0.00 | 0.0458 |                    - |                - |   1.45 KB |        1.00 |
|                                       |             |           |            |           |       |         |        |                      |                  |           |             |
| **&#39;Concurrent LeastConnections (lease)&#39;** | **4**           | **559.62 μs** | **233.189 μs** | **12.782 μs** | **16.46** |    **0.45** | **0.9766** |               **2.9785** |           **2.1719** |  **33.34 KB** |       **16.68** |
| &#39;Concurrent LeastConnections&#39;         | 4           | 528.17 μs |  27.033 μs |  1.482 μs | 15.53 |    0.30 | 0.9766 |               3.0000 |          10.6309 |  33.34 KB |       16.68 |
| &#39;Concurrent Random&#39;                   | 4           |  13.22 μs |   2.831 μs |  0.155 μs |  0.39 |    0.01 | 0.0763 |               2.9094 |                - |   2.02 KB |        1.01 |
| &#39;Concurrent RoundRobin&#39;               | 4           |  34.01 μs |  13.897 μs |  0.762 μs |  1.00 |    0.00 | 0.0610 |               2.7648 |                - |      2 KB |        1.00 |
|                                       |             |           |            |           |       |         |        |                      |                  |           |             |
| **&#39;Concurrent LeastConnections (lease)&#39;** | **8**           | **615.28 μs** | **392.089 μs** | **21.492 μs** | **16.44** |    **0.71** | **0.9766** |               **5.8301** |           **3.4326** |  **34.03 KB** |       **14.54** |
| &#39;Concurrent LeastConnections&#39;         | 8           | 508.22 μs | 179.904 μs |  9.861 μs | 13.58 |    0.47 | 0.9766 |               5.4580 |          11.5117 |  33.97 KB |       14.52 |
| &#39;Concurrent Random&#39;                   | 8           |  13.99 μs |   4.535 μs |  0.249 μs |  0.37 |    0.01 | 0.0916 |               3.2978 |                - |   2.34 KB |        1.00 |
| &#39;Concurrent RoundRobin&#39;               | 8           |  37.45 μs |  24.633 μs |  1.350 μs |  1.00 |    0.00 | 0.0610 |               3.4293 |                - |   2.34 KB |        1.00 |
|                                       |             |           |            |           |       |         |        |                      |                  |           |             |
| **&#39;Concurrent LeastConnections (lease)&#39;** | **16**          | **598.08 μs** | **204.518 μs** | **11.210 μs** | **14.72** |    **0.27** | **0.9766** |               **6.5615** |           **4.0020** |  **34.65 KB** |       **12.07** |
| &#39;Concurrent LeastConnections&#39;         | 16          | 498.24 μs | 132.873 μs |  7.283 μs | 12.27 |    0.19 | 0.9766 |               5.8584 |           8.0996 |  34.52 KB |       12.02 |
| &#39;Concurrent Random&#39;                   | 16          |  15.73 μs |   1.380 μs |  0.076 μs |  0.39 |    0.00 | 0.0916 |               3.3223 |                - |   2.93 KB |        1.02 |
| &#39;Concurrent RoundRobin&#39;               | 16          |  40.62 μs |   7.227 μs |  0.396 μs |  1.00 |    0.00 | 0.0610 |               3.3731 |                - |   2.87 KB |        1.00 |

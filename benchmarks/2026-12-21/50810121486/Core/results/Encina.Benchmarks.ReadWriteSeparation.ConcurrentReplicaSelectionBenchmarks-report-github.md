```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.84 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                | ThreadCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Completed Work Items | Lock Contentions | Allocated | Alloc Ratio |
|-------------------------------------- |------------ |----------:|-----------:|----------:|------:|--------:|-------:|---------------------:|-----------------:|----------:|------------:|
| **&#39;Concurrent LeastConnections (lease)&#39;** | **1**           | **318.03 μs** |  **16.651 μs** |  **0.913 μs** | **19.72** |    **0.08** |      **-** |                    **-** |                **-** |   **32.7 KB** |       **22.51** |
| &#39;Concurrent LeastConnections&#39;         | 1           | 273.72 μs |  11.890 μs |  0.652 μs | 16.97 |    0.06 |      - |                    - |                - |   32.7 KB |       22.51 |
| &#39;Concurrent Random&#39;                   | 1           |  17.29 μs |   0.713 μs |  0.039 μs |  1.07 |    0.00 |      - |                    - |                - |   1.45 KB |        1.00 |
| &#39;Concurrent RoundRobin&#39;               | 1           |  16.13 μs |   1.009 μs |  0.055 μs |  1.00 |    0.00 |      - |                    - |                - |   1.45 KB |        1.00 |
|                                       |             |           |            |           |       |         |        |                      |                  |           |             |
| **&#39;Concurrent LeastConnections (lease)&#39;** | **4**           | **569.79 μs** | **211.676 μs** | **11.603 μs** | **12.77** |    **0.29** |      **-** |               **2.9854** |           **2.1455** |  **33.35 KB** |       **16.73** |
| &#39;Concurrent LeastConnections&#39;         | 4           | 507.88 μs | 148.438 μs |  8.136 μs | 11.39 |    0.23 |      - |               2.9902 |          10.0342 |  33.34 KB |       16.73 |
| &#39;Concurrent Random&#39;                   | 4           |  11.44 μs |   2.054 μs |  0.113 μs |  0.26 |    0.00 | 0.0153 |               2.8703 |                - |   2.02 KB |        1.01 |
| &#39;Concurrent RoundRobin&#39;               | 4           |  44.61 μs |  13.606 μs |  0.746 μs |  1.00 |    0.00 |      - |               2.7214 |                - |   1.99 KB |        1.00 |
|                                       |             |           |            |           |       |         |        |                      |                  |           |             |
| **&#39;Concurrent LeastConnections (lease)&#39;** | **8**           | **570.67 μs** | **404.999 μs** | **22.199 μs** | **12.33** |    **0.51** |      **-** |               **5.2910** |           **3.1602** |  **33.94 KB** |       **14.58** |
| &#39;Concurrent LeastConnections&#39;         | 8           | 525.33 μs | 248.129 μs | 13.601 μs | 11.35 |    0.37 |      - |               5.3916 |           6.2178 |  33.96 KB |       14.59 |
| &#39;Concurrent Random&#39;                   | 8           |  13.28 μs |   1.449 μs |  0.079 μs |  0.29 |    0.01 | 0.0153 |               3.3769 |                - |   2.39 KB |        1.03 |
| &#39;Concurrent RoundRobin&#39;               | 8           |  46.30 μs |  23.387 μs |  1.282 μs |  1.00 |    0.00 |      - |               3.3363 |                - |   2.33 KB |        1.00 |
|                                       |             |           |            |           |       |         |        |                      |                  |           |             |
| **&#39;Concurrent LeastConnections (lease)&#39;** | **16**          | **578.23 μs** | **181.625 μs** |  **9.955 μs** | **12.20** |    **0.30** |      **-** |               **5.9072** |           **3.7217** |  **34.54 KB** |       **12.12** |
| &#39;Concurrent LeastConnections&#39;         | 16          | 507.71 μs | 233.368 μs | 12.792 μs | 10.71 |    0.32 |      - |               6.6436 |           8.1250 |  34.67 KB |       12.17 |
| &#39;Concurrent Random&#39;                   | 16          |  15.36 μs |   0.702 μs |  0.038 μs |  0.32 |    0.01 | 0.0305 |               3.3141 |                - |   2.99 KB |        1.05 |
| &#39;Concurrent RoundRobin&#39;               | 16          |  47.41 μs |  19.910 μs |  1.091 μs |  1.00 |    0.00 |      - |               3.2501 |                - |   2.85 KB |        1.00 |

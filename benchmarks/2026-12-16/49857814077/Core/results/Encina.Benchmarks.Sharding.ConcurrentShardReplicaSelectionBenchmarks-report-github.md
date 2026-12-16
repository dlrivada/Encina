```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.23 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | ThreadCount | Mean     | Error     | StdDev   | Ratio | RatioSD | Gen0   | Completed Work Items | Lock Contentions | Allocated | Alloc Ratio |
|------------------------------ |------------ |---------:|----------:|---------:|------:|--------:|-------:|---------------------:|-----------------:|----------:|------------:|
| **&#39;Concurrent RoundRobin&#39;**       | **1**           | **10.43 μs** |  **2.241 μs** | **0.123 μs** |  **1.00** |    **0.00** | **0.0153** |                    **-** |                **-** |   **1.45 KB** |        **1.00** |
| &#39;Concurrent Random&#39;           | 1           | 15.00 μs |  3.077 μs | 0.169 μs |  1.44 |    0.02 | 0.0153 |                    - |                - |   1.45 KB |        1.00 |
| &#39;Concurrent LeastLatency&#39;     | 1           | 85.90 μs |  1.199 μs | 0.066 μs |  8.24 |    0.08 |      - |                    - |                - |   1.45 KB |        1.00 |
| &#39;Concurrent LeastConnections&#39; | 1           | 92.56 μs |  6.977 μs | 0.382 μs |  8.88 |    0.10 |      - |                    - |                - |   1.45 KB |        1.00 |
| &#39;Concurrent WeightedRandom&#39;   | 1           | 60.95 μs | 11.164 μs | 0.612 μs |  5.85 |    0.08 |      - |                    - |                - |   1.45 KB |        1.00 |
|                               |             |          |           |          |       |         |        |                      |                  |           |             |
| **&#39;Concurrent RoundRobin&#39;**       | **4**           | **36.54 μs** | **38.363 μs** | **2.103 μs** |  **1.00** |    **0.00** |      **-** |               **2.7285** |                **-** |   **1.99 KB** |        **1.00** |
| &#39;Concurrent Random&#39;           | 4           | 10.92 μs |  0.919 μs | 0.050 μs |  0.30 |    0.01 | 0.0153 |               2.8679 |                - |   2.02 KB |        1.01 |
| &#39;Concurrent LeastLatency&#39;     | 4           | 43.98 μs |  6.904 μs | 0.378 μs |  1.21 |    0.06 |      - |               2.9264 |                - |   2.02 KB |        1.02 |
| &#39;Concurrent LeastConnections&#39; | 4           | 45.95 μs | 13.211 μs | 0.724 μs |  1.26 |    0.06 |      - |               2.9218 |                - |   2.02 KB |        1.02 |
| &#39;Concurrent WeightedRandom&#39;   | 4           | 29.40 μs | 14.987 μs | 0.821 μs |  0.81 |    0.04 |      - |               2.9113 |                - |   2.02 KB |        1.01 |
|                               |             |          |           |          |       |         |        |                      |                  |           |             |
| **&#39;Concurrent RoundRobin&#39;**       | **8**           | **39.61 μs** | **17.946 μs** | **0.984 μs** |  **1.00** |    **0.00** |      **-** |               **3.1645** |                **-** |   **2.29 KB** |        **1.00** |
| &#39;Concurrent Random&#39;           | 8           | 12.60 μs |  1.455 μs | 0.080 μs |  0.32 |    0.01 | 0.0153 |               3.2396 |                - |   2.35 KB |        1.03 |
| &#39;Concurrent LeastLatency&#39;     | 8           | 45.40 μs |  3.314 μs | 0.182 μs |  1.15 |    0.02 |      - |               3.5229 |                - |   2.36 KB |        1.03 |
| &#39;Concurrent LeastConnections&#39; | 8           | 47.52 μs | 15.601 μs | 0.855 μs |  1.20 |    0.03 |      - |               3.5167 |                - |   2.35 KB |        1.03 |
| &#39;Concurrent WeightedRandom&#39;   | 8           | 30.02 μs |  8.709 μs | 0.477 μs |  0.76 |    0.02 |      - |               3.5298 |                - |   2.36 KB |        1.03 |
|                               |             |          |           |          |       |         |        |                      |                  |           |             |
| **&#39;Concurrent RoundRobin&#39;**       | **16**          | **42.83 μs** | **32.436 μs** | **1.778 μs** |  **1.00** |    **0.00** |      **-** |               **3.2181** |                **-** |    **2.8 KB** |        **1.00** |
| &#39;Concurrent Random&#39;           | 16          | 14.30 μs |  2.825 μs | 0.155 μs |  0.33 |    0.01 | 0.0305 |               3.3864 |                - |   2.93 KB |        1.04 |
| &#39;Concurrent LeastLatency&#39;     | 16          | 47.22 μs |  4.889 μs | 0.268 μs |  1.10 |    0.04 |      - |               3.5031 |                - |    2.9 KB |        1.04 |
| &#39;Concurrent LeastConnections&#39; | 16          | 48.60 μs |  2.944 μs | 0.161 μs |  1.14 |    0.04 |      - |               3.5482 |                - |   2.88 KB |        1.03 |
| &#39;Concurrent WeightedRandom&#39;   | 16          | 31.71 μs | 10.973 μs | 0.601 μs |  0.74 |    0.03 |      - |               3.5361 |                - |    2.9 KB |        1.03 |

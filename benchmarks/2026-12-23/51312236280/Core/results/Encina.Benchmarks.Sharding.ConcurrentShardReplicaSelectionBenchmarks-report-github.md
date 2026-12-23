```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.77GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.83 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | ThreadCount | Mean     | Error     | StdDev   | Ratio | RatioSD | Gen0   | Completed Work Items | Lock Contentions | Allocated | Alloc Ratio |
|------------------------------ |------------ |---------:|----------:|---------:|------:|--------:|-------:|---------------------:|-----------------:|----------:|------------:|
| **&#39;Concurrent RoundRobin&#39;**       | **1**           | **11.65 μs** | **37.329 μs** | **2.046 μs** |  **1.00** |    **0.00** | **0.0153** |                    **-** |                **-** |   **1.45 KB** |        **1.00** |
| &#39;Concurrent Random&#39;           | 1           | 13.50 μs | 19.324 μs | 1.059 μs |  1.19 |    0.22 | 0.0153 |                    - |                - |   1.45 KB |        1.00 |
| &#39;Concurrent LeastLatency&#39;     | 1           | 81.56 μs | 68.491 μs | 3.754 μs |  7.17 |    1.24 |      - |                    - |                - |   1.45 KB |        1.00 |
| &#39;Concurrent LeastConnections&#39; | 1           | 83.24 μs |  1.706 μs | 0.093 μs |  7.31 |    1.23 |      - |                    - |                - |   1.45 KB |        1.00 |
| &#39;Concurrent WeightedRandom&#39;   | 1           | 53.71 μs | 18.630 μs | 1.021 μs |  4.72 |    0.80 |      - |                    - |                - |   1.45 KB |        1.00 |
|                               |             |          |           |          |       |         |        |                      |                  |           |             |
| **&#39;Concurrent RoundRobin&#39;**       | **4**           | **42.25 μs** | **89.474 μs** | **4.904 μs** |  **1.00** |    **0.00** |      **-** |               **2.7823** |                **-** |      **2 KB** |        **1.00** |
| &#39;Concurrent Random&#39;           | 4           | 10.30 μs |  9.802 μs | 0.537 μs |  0.25 |    0.03 | 0.0153 |               2.9137 |                - |   2.03 KB |        1.01 |
| &#39;Concurrent LeastLatency&#39;     | 4           | 41.18 μs | 16.771 μs | 0.919 μs |  0.98 |    0.11 |      - |               2.9026 |                - |   2.02 KB |        1.01 |
| &#39;Concurrent LeastConnections&#39; | 4           | 41.12 μs | 13.416 μs | 0.735 μs |  0.98 |    0.11 |      - |               2.9056 |                - |   2.02 KB |        1.01 |
| &#39;Concurrent WeightedRandom&#39;   | 4           | 26.02 μs | 12.170 μs | 0.667 μs |  0.62 |    0.07 |      - |               2.9251 |                - |   2.02 KB |        1.01 |
|                               |             |          |           |          |       |         |        |                      |                  |           |             |
| **&#39;Concurrent RoundRobin&#39;**       | **8**           | **35.23 μs** | **70.118 μs** | **3.843 μs** |  **1.00** |    **0.00** |      **-** |               **3.3928** |                **-** |   **2.33 KB** |        **1.00** |
| &#39;Concurrent Random&#39;           | 8           | 11.26 μs |  5.172 μs | 0.283 μs |  0.32 |    0.03 | 0.0153 |               3.4272 |                - |   2.39 KB |        1.02 |
| &#39;Concurrent LeastLatency&#39;     | 8           | 42.14 μs | 35.919 μs | 1.969 μs |  1.21 |    0.12 |      - |               3.4397 |                - |   2.35 KB |        1.01 |
| &#39;Concurrent LeastConnections&#39; | 8           | 46.98 μs | 56.067 μs | 3.073 μs |  1.34 |    0.14 |      - |               3.5198 |                - |   2.35 KB |        1.01 |
| &#39;Concurrent WeightedRandom&#39;   | 8           | 26.55 μs |  1.312 μs | 0.072 μs |  0.76 |    0.07 |      - |               3.5364 |                - |   2.36 KB |        1.01 |
|                               |             |          |           |          |       |         |        |                      |                  |           |             |
| **&#39;Concurrent RoundRobin&#39;**       | **16**          | **50.45 μs** | **18.050 μs** | **0.989 μs** |  **1.00** |    **0.00** |      **-** |               **3.1632** |                **-** |   **2.79 KB** |        **1.00** |
| &#39;Concurrent Random&#39;           | 16          | 12.98 μs |  1.494 μs | 0.082 μs |  0.26 |    0.00 | 0.0305 |               3.4051 |                - |   2.93 KB |        1.05 |
| &#39;Concurrent LeastLatency&#39;     | 16          | 40.85 μs |  4.520 μs | 0.248 μs |  0.81 |    0.01 |      - |               3.5462 |                - |   2.91 KB |        1.04 |
| &#39;Concurrent LeastConnections&#39; | 16          | 42.94 μs |  3.154 μs | 0.173 μs |  0.85 |    0.01 |      - |               3.5008 |                - |   2.89 KB |        1.03 |
| &#39;Concurrent WeightedRandom&#39;   | 16          | 31.12 μs |  6.487 μs | 0.356 μs |  0.62 |    0.01 | 0.0305 |               3.4447 |                - |    2.9 KB |        1.04 |

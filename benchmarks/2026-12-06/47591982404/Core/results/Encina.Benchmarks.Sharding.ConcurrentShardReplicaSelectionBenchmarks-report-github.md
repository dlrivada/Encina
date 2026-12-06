```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.71GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.67 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                        | ThreadCount | Mean      | Error    | StdDev   | Ratio | RatioSD | Gen0   | Completed Work Items | Lock Contentions | Allocated | Alloc Ratio |
|------------------------------ |------------ |----------:|---------:|---------:|------:|--------:|-------:|---------------------:|-----------------:|----------:|------------:|
| **&#39;Concurrent RoundRobin&#39;**       | **1**           |  **15.38 μs** | **0.052 μs** | **0.073 μs** |  **1.00** |    **0.00** | **0.0305** |                    **-** |                **-** |   **1.45 KB** |        **1.00** |
| &#39;Concurrent Random&#39;           | 1           |  16.90 μs | 0.026 μs | 0.038 μs |  1.10 |    0.01 | 0.0305 |                    - |                - |   1.45 KB |        1.00 |
| &#39;Concurrent LeastLatency&#39;     | 1           | 106.20 μs | 0.839 μs | 1.176 μs |  6.91 |    0.08 |      - |                    - |                - |   1.45 KB |        1.00 |
| &#39;Concurrent LeastConnections&#39; | 1           | 111.71 μs | 1.264 μs | 1.772 μs |  7.26 |    0.12 |      - |                    - |                - |   1.45 KB |        1.00 |
| &#39;Concurrent WeightedRandom&#39;   | 1           |  68.30 μs | 1.035 μs | 1.485 μs |  4.44 |    0.10 |      - |                    - |                - |   1.45 KB |        1.00 |
|                               |             |           |          |          |       |         |        |                      |                  |           |             |
| **&#39;Concurrent RoundRobin&#39;**       | **4**           |  **31.20 μs** | **0.589 μs** | **0.845 μs** |  **1.00** |    **0.00** | **0.0610** |               **2.8436** |                **-** |   **2.01 KB** |        **1.00** |
| &#39;Concurrent Random&#39;           | 4           |  14.37 μs | 0.140 μs | 0.206 μs |  0.46 |    0.01 | 0.0763 |               2.9022 |                - |   2.02 KB |        1.00 |
| &#39;Concurrent LeastLatency&#39;     | 4           |  73.99 μs | 0.900 μs | 1.320 μs |  2.37 |    0.08 |      - |               2.9456 |                - |   2.03 KB |        1.01 |
| &#39;Concurrent LeastConnections&#39; | 4           |  75.45 μs | 0.577 μs | 0.827 μs |  2.42 |    0.07 |      - |               2.9181 |                - |   2.02 KB |        1.01 |
| &#39;Concurrent WeightedRandom&#39;   | 4           |  37.61 μs | 0.568 μs | 0.850 μs |  1.21 |    0.04 | 0.0610 |               2.8827 |                - |   2.01 KB |        1.00 |
|                               |             |           |          |          |       |         |        |                      |                  |           |             |
| **&#39;Concurrent RoundRobin&#39;**       | **8**           |  **32.85 μs** | **0.592 μs** | **0.886 μs** |  **1.00** |    **0.00** | **0.0610** |               **3.3911** |                **-** |   **2.34 KB** |        **1.00** |
| &#39;Concurrent Random&#39;           | 8           |  15.17 μs | 0.149 μs | 0.219 μs |  0.46 |    0.01 | 0.0916 |               3.3824 |                - |   2.37 KB |        1.01 |
| &#39;Concurrent LeastLatency&#39;     | 8           |  71.58 μs | 0.915 μs | 1.369 μs |  2.18 |    0.07 |      - |               3.4915 |                - |   2.34 KB |        1.00 |
| &#39;Concurrent LeastConnections&#39; | 8           |  74.72 μs | 0.681 μs | 0.999 μs |  2.28 |    0.07 |      - |               3.5857 |                - |   2.36 KB |        1.01 |
| &#39;Concurrent WeightedRandom&#39;   | 8           |  37.81 μs | 0.396 μs | 0.580 μs |  1.15 |    0.04 | 0.0610 |               3.4647 |                - |   2.35 KB |        1.00 |
|                               |             |           |          |          |       |         |        |                      |                  |           |             |
| **&#39;Concurrent RoundRobin&#39;**       | **16**          |  **33.72 μs** | **0.495 μs** | **0.710 μs** |  **1.00** |    **0.00** | **0.0610** |               **3.2673** |                **-** |   **2.89 KB** |        **1.00** |
| &#39;Concurrent Random&#39;           | 16          |  16.40 μs | 0.140 μs | 0.209 μs |  0.49 |    0.01 | 0.0916 |               3.3686 |                - |   2.92 KB |        1.01 |
| &#39;Concurrent LeastLatency&#39;     | 16          |  73.32 μs | 0.790 μs | 1.159 μs |  2.18 |    0.06 |      - |               3.5233 |                - |   2.88 KB |        1.00 |
| &#39;Concurrent LeastConnections&#39; | 16          |  76.49 μs | 0.910 μs | 1.333 μs |  2.27 |    0.06 |      - |               3.5605 |                - |   2.88 KB |        1.00 |
| &#39;Concurrent WeightedRandom&#39;   | 16          |  39.69 μs | 0.336 μs | 0.492 μs |  1.18 |    0.03 | 0.0610 |               3.5059 |                - |   2.94 KB |        1.02 |

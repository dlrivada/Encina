```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 3.49GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.88 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | ThreadCount | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0   | Completed Work Items | Lock Contentions | Allocated | Alloc Ratio |
|------------------------------ |------------ |----------:|----------:|---------:|------:|--------:|-------:|---------------------:|-----------------:|----------:|------------:|
| **&#39;Concurrent RoundRobin&#39;**       | **1**           |  **15.51 μs** |  **0.128 μs** | **0.007 μs** |  **1.00** |    **0.00** | **0.0305** |                    **-** |                **-** |   **1.45 KB** |        **1.00** |
| &#39;Concurrent Random&#39;           | 1           |  16.70 μs |  0.327 μs | 0.018 μs |  1.08 |    0.00 | 0.0305 |                    - |                - |   1.45 KB |        1.00 |
| &#39;Concurrent LeastLatency&#39;     | 1           | 104.80 μs |  3.155 μs | 0.173 μs |  6.76 |    0.01 |      - |                    - |                - |   1.45 KB |        1.00 |
| &#39;Concurrent LeastConnections&#39; | 1           | 109.22 μs |  3.233 μs | 0.177 μs |  7.04 |    0.01 |      - |                    - |                - |   1.45 KB |        1.00 |
| &#39;Concurrent WeightedRandom&#39;   | 1           |  67.66 μs |  3.290 μs | 0.180 μs |  4.36 |    0.01 |      - |                    - |                - |   1.45 KB |        1.00 |
|                               |             |           |           |          |       |         |        |                      |                  |           |             |
| **&#39;Concurrent RoundRobin&#39;**       | **4**           |  **28.26 μs** | **51.516 μs** | **2.824 μs** |  **1.00** |    **0.00** | **0.0610** |               **2.8325** |                **-** |   **2.01 KB** |        **1.00** |
| &#39;Concurrent Random&#39;           | 4           |  13.85 μs |  1.594 μs | 0.087 μs |  0.49 |    0.05 | 0.0763 |               2.9284 |                - |   2.02 KB |        1.01 |
| &#39;Concurrent LeastLatency&#39;     | 4           |  73.20 μs | 18.927 μs | 1.037 μs |  2.61 |    0.24 |      - |               2.9001 |                - |   2.02 KB |        1.01 |
| &#39;Concurrent LeastConnections&#39; | 4           |  74.61 μs | 22.624 μs | 1.240 μs |  2.66 |    0.25 |      - |               2.9324 |                - |   2.02 KB |        1.01 |
| &#39;Concurrent WeightedRandom&#39;   | 4           |  37.05 μs | 17.257 μs | 0.946 μs |  1.32 |    0.12 | 0.0610 |               2.9022 |                - |   2.02 KB |        1.01 |
|                               |             |           |           |          |       |         |        |                      |                  |           |             |
| **&#39;Concurrent RoundRobin&#39;**       | **8**           |  **29.67 μs** | **61.416 μs** | **3.366 μs** |  **1.00** |    **0.00** | **0.0610** |               **3.3370** |                **-** |   **2.35 KB** |        **1.00** |
| &#39;Concurrent Random&#39;           | 8           |  14.80 μs |  2.728 μs | 0.150 μs |  0.50 |    0.05 | 0.0916 |               3.3843 |                - |   2.36 KB |        1.00 |
| &#39;Concurrent LeastLatency&#39;     | 8           |  71.03 μs | 16.003 μs | 0.877 μs |  2.41 |    0.22 |      - |               3.5781 |                - |   2.36 KB |        1.00 |
| &#39;Concurrent LeastConnections&#39; | 8           |  72.90 μs | 12.939 μs | 0.709 μs |  2.48 |    0.23 |      - |               3.4756 |                - |   2.34 KB |        1.00 |
| &#39;Concurrent WeightedRandom&#39;   | 8           |  37.41 μs | 13.019 μs | 0.714 μs |  1.27 |    0.12 | 0.0610 |               3.5273 |                - |   2.36 KB |        1.00 |
|                               |             |           |           |          |       |         |        |                      |                  |           |             |
| **&#39;Concurrent RoundRobin&#39;**       | **16**          |  **31.31 μs** |  **1.846 μs** | **0.101 μs** |  **1.00** |    **0.00** | **0.0916** |               **3.3512** |                **-** |   **2.92 KB** |        **1.00** |
| &#39;Concurrent Random&#39;           | 16          |  15.96 μs |  1.072 μs | 0.059 μs |  0.51 |    0.00 | 0.0916 |               3.2863 |                - |   2.91 KB |        1.00 |
| &#39;Concurrent LeastLatency&#39;     | 16          |  72.85 μs | 28.893 μs | 1.584 μs |  2.33 |    0.04 |      - |               3.5616 |                - |   2.88 KB |        0.99 |
| &#39;Concurrent LeastConnections&#39; | 16          |  75.61 μs | 14.642 μs | 0.803 μs |  2.42 |    0.02 |      - |               3.4930 |                - |   2.87 KB |        0.98 |
| &#39;Concurrent WeightedRandom&#39;   | 16          |  38.38 μs |  9.506 μs | 0.521 μs |  1.23 |    0.01 | 0.0610 |               3.6420 |                - |   2.96 KB |        1.01 |

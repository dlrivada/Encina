```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 0.80GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.92 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | ThreadCount | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0   | Completed Work Items | Lock Contentions | Allocated | Alloc Ratio |
|------------------------------ |------------ |----------:|----------:|---------:|------:|--------:|-------:|---------------------:|-----------------:|----------:|------------:|
| **&#39;Concurrent RoundRobin&#39;**       | **1**           |  **15.39 μs** |  **0.029 μs** | **0.002 μs** |  **1.00** |    **0.00** | **0.0305** |                    **-** |                **-** |   **1.45 KB** |        **1.00** |
| &#39;Concurrent Random&#39;           | 1           |  16.29 μs |  6.264 μs | 0.343 μs |  1.06 |    0.02 | 0.0305 |                    - |                - |   1.45 KB |        1.00 |
| &#39;Concurrent LeastLatency&#39;     | 1           | 105.43 μs |  8.054 μs | 0.441 μs |  6.85 |    0.02 |      - |                    - |                - |   1.45 KB |        1.00 |
| &#39;Concurrent LeastConnections&#39; | 1           | 110.19 μs | 12.350 μs | 0.677 μs |  7.16 |    0.04 |      - |                    - |                - |   1.45 KB |        1.00 |
| &#39;Concurrent WeightedRandom&#39;   | 1           |  69.13 μs | 44.454 μs | 2.437 μs |  4.49 |    0.14 |      - |                    - |                - |   1.45 KB |        1.00 |
|                               |             |           |           |          |       |         |        |                      |                  |           |             |
| **&#39;Concurrent RoundRobin&#39;**       | **4**           |  **31.23 μs** | **55.457 μs** | **3.040 μs** |  **1.00** |    **0.00** | **0.0610** |               **2.7740** |                **-** |      **2 KB** |        **1.00** |
| &#39;Concurrent Random&#39;           | 4           |  14.81 μs |  8.889 μs | 0.487 μs |  0.48 |    0.04 | 0.0763 |               2.9098 |                - |   2.02 KB |        1.01 |
| &#39;Concurrent LeastLatency&#39;     | 4           |  76.11 μs | 25.916 μs | 1.421 μs |  2.45 |    0.22 |      - |               2.8967 |                - |   2.02 KB |        1.01 |
| &#39;Concurrent LeastConnections&#39; | 4           |  77.93 μs | 49.939 μs | 2.737 μs |  2.51 |    0.23 |      - |               2.9376 |                - |   2.02 KB |        1.01 |
| &#39;Concurrent WeightedRandom&#39;   | 4           |  37.36 μs | 11.516 μs | 0.631 μs |  1.20 |    0.11 | 0.0610 |               2.8881 |                - |   2.02 KB |        1.01 |
|                               |             |           |           |          |       |         |        |                      |                  |           |             |
| **&#39;Concurrent RoundRobin&#39;**       | **8**           |  **32.73 μs** | **16.048 μs** | **0.880 μs** |  **1.00** |    **0.00** | **0.0610** |               **3.3768** |                **-** |   **2.34 KB** |        **1.00** |
| &#39;Concurrent Random&#39;           | 8           |  15.16 μs |  1.225 μs | 0.067 μs |  0.46 |    0.01 | 0.0916 |               3.3772 |                - |   2.36 KB |        1.01 |
| &#39;Concurrent LeastLatency&#39;     | 8           |  72.16 μs |  7.367 μs | 0.404 μs |  2.21 |    0.05 |      - |               3.4601 |                - |   2.34 KB |        1.00 |
| &#39;Concurrent LeastConnections&#39; | 8           |  75.27 μs | 14.700 μs | 0.806 μs |  2.30 |    0.06 |      - |               3.5371 |                - |   2.35 KB |        1.00 |
| &#39;Concurrent WeightedRandom&#39;   | 8           |  38.52 μs | 18.091 μs | 0.992 μs |  1.18 |    0.04 | 0.0610 |               3.5822 |                - |   2.37 KB |        1.01 |
|                               |             |           |           |          |       |         |        |                      |                  |           |             |
| **&#39;Concurrent RoundRobin&#39;**       | **16**          |  **33.30 μs** | **10.887 μs** | **0.597 μs** |  **1.00** |    **0.00** | **0.0610** |               **3.2646** |                **-** |   **2.89 KB** |        **1.00** |
| &#39;Concurrent Random&#39;           | 16          |  17.34 μs |  1.937 μs | 0.106 μs |  0.52 |    0.01 | 0.0916 |               3.3243 |                - |   2.92 KB |        1.01 |
| &#39;Concurrent LeastLatency&#39;     | 16          |  73.35 μs | 37.765 μs | 2.070 μs |  2.20 |    0.06 |      - |               3.5033 |                - |   2.88 KB |        1.00 |
| &#39;Concurrent LeastConnections&#39; | 16          |  81.49 μs | 17.690 μs | 0.970 μs |  2.45 |    0.05 |      - |               3.4597 |                - |   2.87 KB |        0.99 |
| &#39;Concurrent WeightedRandom&#39;   | 16          |  41.15 μs | 29.720 μs | 1.629 μs |  1.24 |    0.05 | 0.0610 |               3.4753 |                - |   2.94 KB |        1.02 |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 3.36GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.93 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | ThreadCount | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0   | Completed Work Items | Lock Contentions | Allocated | Alloc Ratio |
|------------------------------ |------------ |----------:|----------:|---------:|------:|--------:|-------:|---------------------:|-----------------:|----------:|------------:|
| **&#39;Concurrent RoundRobin&#39;**       | **1**           |  **15.55 μs** |  **1.013 μs** | **0.056 μs** |  **1.00** |    **0.00** | **0.0305** |                    **-** |                **-** |   **1.45 KB** |        **1.00** |
| &#39;Concurrent Random&#39;           | 1           |  16.10 μs |  0.642 μs | 0.035 μs |  1.04 |    0.00 | 0.0305 |                    - |                - |   1.45 KB |        1.00 |
| &#39;Concurrent LeastLatency&#39;     | 1           | 105.58 μs |  5.567 μs | 0.305 μs |  6.79 |    0.03 |      - |                    - |                - |   1.45 KB |        1.00 |
| &#39;Concurrent LeastConnections&#39; | 1           | 110.05 μs | 13.097 μs | 0.718 μs |  7.08 |    0.05 |      - |                    - |                - |   1.45 KB |        1.00 |
| &#39;Concurrent WeightedRandom&#39;   | 1           |  67.52 μs |  1.513 μs | 0.083 μs |  4.34 |    0.01 |      - |                    - |                - |   1.45 KB |        1.00 |
|                               |             |           |           |          |       |         |        |                      |                  |           |             |
| **&#39;Concurrent RoundRobin&#39;**       | **4**           |  **30.28 μs** | **19.483 μs** | **1.068 μs** |  **1.00** |    **0.00** | **0.0610** |               **2.8034** |                **-** |      **2 KB** |        **1.00** |
| &#39;Concurrent Random&#39;           | 4           |  13.99 μs |  0.704 μs | 0.039 μs |  0.46 |    0.01 | 0.0763 |               2.9144 |                - |   2.02 KB |        1.01 |
| &#39;Concurrent LeastLatency&#39;     | 4           |  71.22 μs | 21.774 μs | 1.194 μs |  2.35 |    0.08 |      - |               2.9204 |                - |   2.02 KB |        1.01 |
| &#39;Concurrent LeastConnections&#39; | 4           |  76.72 μs | 29.031 μs | 1.591 μs |  2.54 |    0.09 |      - |               2.9402 |                - |   2.02 KB |        1.01 |
| &#39;Concurrent WeightedRandom&#39;   | 4           |  37.26 μs | 20.878 μs | 1.144 μs |  1.23 |    0.05 | 0.0610 |               2.9043 |                - |   2.02 KB |        1.01 |
|                               |             |           |           |          |       |         |        |                      |                  |           |             |
| **&#39;Concurrent RoundRobin&#39;**       | **8**           |  **32.09 μs** | **47.748 μs** | **2.617 μs** |  **1.00** |    **0.00** | **0.0916** |               **3.3492** |                **-** |   **2.33 KB** |        **1.00** |
| &#39;Concurrent Random&#39;           | 8           |  14.94 μs |  0.917 μs | 0.050 μs |  0.47 |    0.03 | 0.0916 |               3.3458 |                - |   2.36 KB |        1.01 |
| &#39;Concurrent LeastLatency&#39;     | 8           |  71.19 μs | 37.410 μs | 2.051 μs |  2.23 |    0.17 |      - |               3.5839 |                - |   2.36 KB |        1.01 |
| &#39;Concurrent LeastConnections&#39; | 8           |  72.89 μs | 18.213 μs | 0.998 μs |  2.28 |    0.17 |      - |               3.5120 |                - |   2.34 KB |        1.00 |
| &#39;Concurrent WeightedRandom&#39;   | 8           |  38.26 μs |  6.466 μs | 0.354 μs |  1.20 |    0.09 | 0.0610 |               3.4817 |                - |   2.35 KB |        1.01 |
|                               |             |           |           |          |       |         |        |                      |                  |           |             |
| **&#39;Concurrent RoundRobin&#39;**       | **16**          |  **32.99 μs** | **11.114 μs** | **0.609 μs** |  **1.00** |    **0.00** | **0.0610** |               **3.4022** |                **-** |   **2.93 KB** |        **1.00** |
| &#39;Concurrent Random&#39;           | 16          |  16.22 μs |  1.210 μs | 0.066 μs |  0.49 |    0.01 | 0.0916 |               3.3932 |                - |   2.94 KB |        1.00 |
| &#39;Concurrent LeastLatency&#39;     | 16          |  72.87 μs |  3.037 μs | 0.166 μs |  2.21 |    0.04 |      - |               3.5422 |                - |   2.89 KB |        0.99 |
| &#39;Concurrent LeastConnections&#39; | 16          |  73.87 μs | 12.178 μs | 0.668 μs |  2.24 |    0.04 |      - |               3.4968 |                - |   2.87 KB |        0.98 |
| &#39;Concurrent WeightedRandom&#39;   | 16          |  39.00 μs |  1.992 μs | 0.109 μs |  1.18 |    0.02 | 0.0610 |               3.5392 |                - |   2.94 KB |        1.00 |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 3.48GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.34 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | ThreadCount | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0   | Completed Work Items | Lock Contentions | Allocated | Alloc Ratio |
|------------------------------ |------------ |----------:|----------:|---------:|------:|--------:|-------:|---------------------:|-----------------:|----------:|------------:|
| **&#39;Concurrent RoundRobin&#39;**       | **1**           |  **15.54 μs** |  **3.618 μs** | **0.198 μs** |  **1.00** |    **0.00** | **0.0305** |                    **-** |                **-** |   **1.45 KB** |        **1.00** |
| &#39;Concurrent Random&#39;           | 1           |  16.38 μs |  1.200 μs | 0.066 μs |  1.05 |    0.01 | 0.0305 |                    - |                - |   1.45 KB |        1.00 |
| &#39;Concurrent LeastLatency&#39;     | 1           | 106.50 μs |  2.730 μs | 0.150 μs |  6.85 |    0.08 |      - |                    - |                - |   1.45 KB |        1.00 |
| &#39;Concurrent LeastConnections&#39; | 1           | 108.99 μs | 11.821 μs | 0.648 μs |  7.01 |    0.09 |      - |                    - |                - |   1.45 KB |        1.00 |
| &#39;Concurrent WeightedRandom&#39;   | 1           |  69.69 μs |  2.139 μs | 0.117 μs |  4.49 |    0.05 |      - |                    - |                - |   1.45 KB |        1.00 |
|                               |             |           |           |          |       |         |        |                      |                  |           |             |
| **&#39;Concurrent RoundRobin&#39;**       | **4**           |  **30.32 μs** | **28.284 μs** | **1.550 μs** |  **1.00** |    **0.00** | **0.0610** |               **2.9260** |                **-** |   **2.02 KB** |        **1.00** |
| &#39;Concurrent Random&#39;           | 4           |  14.08 μs |  2.695 μs | 0.148 μs |  0.47 |    0.02 | 0.0763 |               2.9128 |                - |   2.02 KB |        1.00 |
| &#39;Concurrent LeastLatency&#39;     | 4           |  74.11 μs | 27.278 μs | 1.495 μs |  2.45 |    0.11 |      - |               2.8828 |                - |   2.02 KB |        1.00 |
| &#39;Concurrent LeastConnections&#39; | 4           |  78.00 μs | 40.056 μs | 2.196 μs |  2.58 |    0.13 |      - |               2.9105 |                - |   2.02 KB |        1.00 |
| &#39;Concurrent WeightedRandom&#39;   | 4           |  37.63 μs | 13.633 μs | 0.747 μs |  1.24 |    0.06 | 0.0610 |               2.9229 |                - |   2.02 KB |        1.00 |
|                               |             |           |           |          |       |         |        |                      |                  |           |             |
| **&#39;Concurrent RoundRobin&#39;**       | **8**           |  **33.88 μs** | **19.642 μs** | **1.077 μs** |  **1.00** |    **0.00** | **0.0610** |               **3.3972** |                **-** |   **2.34 KB** |        **1.00** |
| &#39;Concurrent Random&#39;           | 8           |  15.07 μs |  5.129 μs | 0.281 μs |  0.45 |    0.01 | 0.0916 |               3.2854 |                - |   2.35 KB |        1.00 |
| &#39;Concurrent LeastLatency&#39;     | 8           |  71.30 μs |  4.700 μs | 0.258 μs |  2.11 |    0.06 |      - |               3.5549 |                - |   2.35 KB |        1.01 |
| &#39;Concurrent LeastConnections&#39; | 8           |  73.53 μs | 33.455 μs | 1.834 μs |  2.17 |    0.08 |      - |               3.4834 |                - |   2.34 KB |        1.00 |
| &#39;Concurrent WeightedRandom&#39;   | 8           |  37.22 μs |  2.362 μs | 0.129 μs |  1.10 |    0.03 | 0.0610 |               3.4853 |                - |   2.35 KB |        1.01 |
|                               |             |           |           |          |       |         |        |                      |                  |           |             |
| **&#39;Concurrent RoundRobin&#39;**       | **16**          |  **33.51 μs** | **13.922 μs** | **0.763 μs** |  **1.00** |    **0.00** | **0.0610** |               **3.3538** |                **-** |    **2.9 KB** |        **1.00** |
| &#39;Concurrent Random&#39;           | 16          |  16.32 μs |  4.244 μs | 0.233 μs |  0.49 |    0.01 | 0.0916 |               3.3223 |                - |   2.93 KB |        1.01 |
| &#39;Concurrent LeastLatency&#39;     | 16          |  72.17 μs |  1.161 μs | 0.064 μs |  2.15 |    0.04 |      - |               3.5546 |                - |   2.88 KB |        0.99 |
| &#39;Concurrent LeastConnections&#39; | 16          |  74.77 μs | 29.020 μs | 1.591 μs |  2.23 |    0.06 |      - |               3.4357 |                - |   2.86 KB |        0.99 |
| &#39;Concurrent WeightedRandom&#39;   | 16          |  38.68 μs |  1.950 μs | 0.107 μs |  1.15 |    0.02 | 0.0610 |               3.5190 |                - |   2.94 KB |        1.01 |

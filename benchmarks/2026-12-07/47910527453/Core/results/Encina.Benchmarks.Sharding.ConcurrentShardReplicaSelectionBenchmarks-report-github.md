```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.38GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.36 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | ThreadCount | Mean     | Error     | StdDev   | Ratio | RatioSD | Gen0   | Completed Work Items | Lock Contentions | Allocated | Alloc Ratio |
|------------------------------ |------------ |---------:|----------:|---------:|------:|--------:|-------:|---------------------:|-----------------:|----------:|------------:|
| **&#39;Concurrent RoundRobin&#39;**       | **1**           | **10.36 μs** |  **3.793 μs** | **0.208 μs** |  **1.00** |    **0.00** | **0.0153** |                    **-** |                **-** |   **1.45 KB** |        **1.00** |
| &#39;Concurrent Random&#39;           | 1           | 14.25 μs |  1.903 μs | 0.104 μs |  1.38 |    0.03 | 0.0153 |                    - |                - |   1.45 KB |        1.00 |
| &#39;Concurrent LeastLatency&#39;     | 1           | 83.17 μs | 23.409 μs | 1.283 μs |  8.03 |    0.18 |      - |                    - |                - |   1.45 KB |        1.00 |
| &#39;Concurrent LeastConnections&#39; | 1           | 90.00 μs |  5.753 μs | 0.315 μs |  8.69 |    0.15 |      - |                    - |                - |   1.45 KB |        1.00 |
| &#39;Concurrent WeightedRandom&#39;   | 1           | 58.75 μs |  3.353 μs | 0.184 μs |  5.67 |    0.10 |      - |                    - |                - |   1.45 KB |        1.00 |
|                               |             |          |           |          |       |         |        |                      |                  |           |             |
| **&#39;Concurrent RoundRobin&#39;**       | **4**           | **40.62 μs** | **45.953 μs** | **2.519 μs** |  **1.00** |    **0.00** |      **-** |               **2.7869** |                **-** |      **2 KB** |        **1.00** |
| &#39;Concurrent Random&#39;           | 4           | 10.14 μs |  2.670 μs | 0.146 μs |  0.25 |    0.01 | 0.0153 |               2.8718 |                - |   2.02 KB |        1.01 |
| &#39;Concurrent LeastLatency&#39;     | 4           | 42.64 μs | 18.831 μs | 1.032 μs |  1.05 |    0.06 |      - |               2.9219 |                - |   2.02 KB |        1.01 |
| &#39;Concurrent LeastConnections&#39; | 4           | 42.13 μs |  3.530 μs | 0.194 μs |  1.04 |    0.05 |      - |               2.8910 |                - |   2.02 KB |        1.01 |
| &#39;Concurrent WeightedRandom&#39;   | 4           | 26.14 μs |  6.688 μs | 0.367 μs |  0.65 |    0.03 |      - |               2.9058 |                - |   2.02 KB |        1.01 |
|                               |             |          |           |          |       |         |        |                      |                  |           |             |
| **&#39;Concurrent RoundRobin&#39;**       | **8**           | **44.45 μs** | **57.215 μs** | **3.136 μs** |  **1.00** |    **0.00** |      **-** |               **3.2570** |                **-** |    **2.3 KB** |        **1.00** |
| &#39;Concurrent Random&#39;           | 8           | 11.53 μs |  2.521 μs | 0.138 μs |  0.26 |    0.02 | 0.0153 |               3.3588 |                - |   2.37 KB |        1.03 |
| &#39;Concurrent LeastLatency&#39;     | 8           | 41.74 μs | 11.257 μs | 0.617 μs |  0.94 |    0.06 |      - |               3.4540 |                - |   2.35 KB |        1.02 |
| &#39;Concurrent LeastConnections&#39; | 8           | 45.17 μs | 17.395 μs | 0.953 μs |  1.02 |    0.06 |      - |               3.5273 |                - |   2.36 KB |        1.02 |
| &#39;Concurrent WeightedRandom&#39;   | 8           | 27.71 μs |  8.811 μs | 0.483 μs |  0.63 |    0.04 |      - |               3.4865 |                - |   2.35 KB |        1.02 |
|                               |             |          |           |          |       |         |        |                      |                  |           |             |
| **&#39;Concurrent RoundRobin&#39;**       | **16**          | **35.82 μs** | **94.107 μs** | **5.158 μs** |  **1.00** |    **0.00** |      **-** |               **3.3665** |                **-** |   **2.86 KB** |        **1.00** |
| &#39;Concurrent Random&#39;           | 16          | 13.53 μs |  2.296 μs | 0.126 μs |  0.38 |    0.04 | 0.0305 |               3.5003 |                - |   2.95 KB |        1.03 |
| &#39;Concurrent LeastLatency&#39;     | 16          | 44.15 μs |  5.865 μs | 0.321 μs |  1.25 |    0.14 |      - |               3.5521 |                - |    2.9 KB |        1.02 |
| &#39;Concurrent LeastConnections&#39; | 16          | 44.74 μs |  3.992 μs | 0.219 μs |  1.27 |    0.15 |      - |               3.5317 |                - |   2.89 KB |        1.01 |
| &#39;Concurrent WeightedRandom&#39;   | 16          | 30.10 μs |  9.814 μs | 0.538 μs |  0.85 |    0.10 | 0.0305 |               3.5093 |                - |   2.91 KB |        1.02 |

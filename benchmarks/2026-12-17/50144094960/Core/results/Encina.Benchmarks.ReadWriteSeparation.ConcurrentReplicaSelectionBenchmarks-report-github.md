```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.20GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.21 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                | ThreadCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Completed Work Items | Lock Contentions | Allocated | Alloc Ratio |
|-------------------------------------- |------------ |----------:|-----------:|----------:|------:|--------:|-------:|---------------------:|-----------------:|----------:|------------:|
| **&#39;Concurrent LeastConnections (lease)&#39;** | **1**           | **278.09 μs** | **131.645 μs** |  **7.216 μs** | **18.75** |    **0.43** |      **-** |                    **-** |                **-** |   **32.7 KB** |       **22.51** |
| &#39;Concurrent LeastConnections&#39;         | 1           | 258.16 μs | 100.599 μs |  5.514 μs | 17.41 |    0.33 |      - |                    - |                - |   32.7 KB |       22.51 |
| &#39;Concurrent Random&#39;                   | 1           |  15.36 μs |   3.385 μs |  0.186 μs |  1.04 |    0.01 |      - |                    - |                - |   1.45 KB |        1.00 |
| &#39;Concurrent RoundRobin&#39;               | 1           |  14.83 μs |   1.551 μs |  0.085 μs |  1.00 |    0.00 |      - |                    - |                - |   1.45 KB |        1.00 |
|                                       |             |           |            |           |       |         |        |                      |                  |           |             |
| **&#39;Concurrent LeastConnections (lease)&#39;** | **4**           | **446.02 μs** | **379.057 μs** | **20.777 μs** | **11.10** |    **0.46** |      **-** |               **2.9863** |           **2.2832** |  **33.34 KB** |       **16.65** |
| &#39;Concurrent LeastConnections&#39;         | 4           | 434.80 μs |  93.735 μs |  5.138 μs | 10.82 |    0.15 |      - |               2.9941 |           4.0625 |  33.33 KB |       16.64 |
| &#39;Concurrent Random&#39;                   | 4           |  10.20 μs |   3.126 μs |  0.171 μs |  0.25 |    0.00 | 0.0153 |               2.9153 |                - |   2.02 KB |        1.01 |
| &#39;Concurrent RoundRobin&#39;               | 4           |  40.19 μs |   7.610 μs |  0.417 μs |  1.00 |    0.00 |      - |               2.7950 |                - |      2 KB |        1.00 |
|                                       |             |           |            |           |       |         |        |                      |                  |           |             |
| **&#39;Concurrent LeastConnections (lease)&#39;** | **8**           | **557.30 μs** | **488.943 μs** | **26.801 μs** | **12.13** |    **0.54** |      **-** |               **5.8955** |           **3.4258** |  **34.04 KB** |       **14.64** |
| &#39;Concurrent LeastConnections&#39;         | 8           | 447.82 μs | 201.358 μs | 11.037 μs |  9.75 |    0.26 |      - |               5.9932 |           7.4077 |  34.06 KB |       14.65 |
| &#39;Concurrent Random&#39;                   | 8           |  12.24 μs |   4.112 μs |  0.225 μs |  0.27 |    0.01 | 0.0153 |               3.3106 |                - |   2.38 KB |        1.03 |
| &#39;Concurrent RoundRobin&#39;               | 8           |  45.94 μs |  16.177 μs |  0.887 μs |  1.00 |    0.00 |      - |               3.2953 |                - |   2.33 KB |        1.00 |
|                                       |             |           |            |           |       |         |        |                      |                  |           |             |
| **&#39;Concurrent LeastConnections (lease)&#39;** | **16**          | **563.44 μs** | **375.003 μs** | **20.555 μs** | **12.61** |    **0.78** |      **-** |               **5.3857** |           **3.4902** |  **34.45 KB** |       **11.96** |
| &#39;Concurrent LeastConnections&#39;         | 16          | 491.70 μs | 273.021 μs | 14.965 μs | 11.00 |    0.65 |      - |               9.2329 |          10.3667 |   35.1 KB |       12.19 |
| &#39;Concurrent Random&#39;                   | 16          |  14.01 μs |   4.574 μs |  0.251 μs |  0.31 |    0.02 | 0.0305 |               3.3400 |                - |      3 KB |        1.04 |
| &#39;Concurrent RoundRobin&#39;               | 16          |  44.80 μs |  51.437 μs |  2.819 μs |  1.00 |    0.00 |      - |               3.3113 |                - |   2.88 KB |        1.00 |

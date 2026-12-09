```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.91 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                | ThreadCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Completed Work Items | Lock Contentions | Allocated | Alloc Ratio |
|-------------------------------------- |------------ |----------:|-----------:|----------:|------:|--------:|-------:|---------------------:|-----------------:|----------:|------------:|
| **&#39;Concurrent LeastConnections (lease)&#39;** | **1**           | **306.69 μs** | **178.368 μs** |  **9.777 μs** | **20.89** |    **0.58** | **0.9766** |                    **-** |                **-** |   **32.7 KB** |       **22.51** |
| &#39;Concurrent LeastConnections&#39;         | 1           | 258.96 μs |  26.931 μs |  1.476 μs | 17.64 |    0.09 | 0.9766 |                    - |                - |   32.7 KB |       22.51 |
| &#39;Concurrent Random&#39;                   | 1           |  15.44 μs |   0.588 μs |  0.032 μs |  1.05 |    0.00 | 0.0305 |                    - |                - |   1.45 KB |        1.00 |
| &#39;Concurrent RoundRobin&#39;               | 1           |  14.68 μs |   0.358 μs |  0.020 μs |  1.00 |    0.00 | 0.0458 |                    - |                - |   1.45 KB |        1.00 |
|                                       |             |           |            |           |       |         |        |                      |                  |           |             |
| **&#39;Concurrent LeastConnections (lease)&#39;** | **4**           | **537.21 μs** | **190.445 μs** | **10.439 μs** | **14.66** |    **0.84** | **0.9766** |               **2.9961** |           **2.2588** |  **33.35 KB** |       **16.66** |
| &#39;Concurrent LeastConnections&#39;         | 4           | 534.54 μs | 506.360 μs | 27.755 μs | 14.59 |    1.03 | 0.9766 |               2.9922 |          11.6826 |  33.34 KB |       16.65 |
| &#39;Concurrent Random&#39;                   | 4           |  13.62 μs |   3.109 μs |  0.170 μs |  0.37 |    0.02 | 0.0763 |               2.8943 |                - |   2.02 KB |        1.01 |
| &#39;Concurrent RoundRobin&#39;               | 4           |  36.74 μs |  40.686 μs |  2.230 μs |  1.00 |    0.00 | 0.0610 |               2.8010 |                - |      2 KB |        1.00 |
|                                       |             |           |            |           |       |         |        |                      |                  |           |             |
| **&#39;Concurrent LeastConnections (lease)&#39;** | **8**           | **612.49 μs** | **160.038 μs** |  **8.772 μs** | **16.05** |    **1.26** | **0.9766** |               **5.3799** |           **2.9668** |  **33.95 KB** |       **14.58** |
| &#39;Concurrent LeastConnections&#39;         | 8           | 493.32 μs |  94.475 μs |  5.179 μs | 12.93 |    1.01 | 0.9766 |               5.4082 |          10.4814 |  33.96 KB |       14.58 |
| &#39;Concurrent Random&#39;                   | 8           |  14.45 μs |   2.006 μs |  0.110 μs |  0.38 |    0.03 | 0.0916 |               3.3680 |                - |   2.36 KB |        1.01 |
| &#39;Concurrent RoundRobin&#39;               | 8           |  38.36 μs |  59.756 μs |  3.275 μs |  1.00 |    0.00 | 0.0610 |               3.3940 |                - |   2.33 KB |        1.00 |
|                                       |             |           |            |           |       |         |        |                      |                  |           |             |
| **&#39;Concurrent LeastConnections (lease)&#39;** | **16**          | **626.44 μs** |  **75.256 μs** |  **4.125 μs** | **16.60** |    **0.30** | **0.9766** |               **6.5166** |           **3.8330** |  **34.63 KB** |       **12.16** |
| &#39;Concurrent LeastConnections&#39;         | 16          | 489.74 μs |  87.782 μs |  4.812 μs | 12.98 |    0.25 | 0.9766 |               5.6738 |           6.7666 |  34.49 KB |       12.11 |
| &#39;Concurrent Random&#39;                   | 16          |  15.85 μs |   4.632 μs |  0.254 μs |  0.42 |    0.01 | 0.0916 |               3.3307 |                - |   2.92 KB |        1.02 |
| &#39;Concurrent RoundRobin&#39;               | 16          |  37.75 μs |  13.799 μs |  0.756 μs |  1.00 |    0.00 | 0.0610 |               3.4110 |                - |   2.85 KB |        1.00 |

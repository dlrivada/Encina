```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 3.43GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.41 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                | ThreadCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Completed Work Items | Lock Contentions | Allocated | Alloc Ratio |
|-------------------------------------- |------------ |----------:|-----------:|----------:|------:|--------:|-------:|---------------------:|-----------------:|----------:|------------:|
| **&#39;Concurrent LeastConnections (lease)&#39;** | **1**           | **317.83 μs** |  **87.511 μs** |  **4.797 μs** | **21.55** |    **0.28** | **0.9766** |                    **-** |                **-** |   **32.7 KB** |       **22.51** |
| &#39;Concurrent LeastConnections&#39;         | 1           | 263.67 μs |  38.792 μs |  2.126 μs | 17.88 |    0.13 | 0.9766 |                    - |                - |   32.7 KB |       22.51 |
| &#39;Concurrent Random&#39;                   | 1           |  15.11 μs |   1.948 μs |  0.107 μs |  1.02 |    0.01 | 0.0458 |                    - |                - |   1.45 KB |        1.00 |
| &#39;Concurrent RoundRobin&#39;               | 1           |  14.75 μs |   0.311 μs |  0.017 μs |  1.00 |    0.00 | 0.0458 |                    - |                - |   1.45 KB |        1.00 |
|                                       |             |           |            |           |       |         |        |                      |                  |           |             |
| **&#39;Concurrent LeastConnections (lease)&#39;** | **4**           | **566.64 μs** | **387.227 μs** | **21.225 μs** | **16.52** |    **0.59** | **0.9766** |               **2.9961** |           **2.1650** |  **33.35 KB** |       **16.64** |
| &#39;Concurrent LeastConnections&#39;         | 4           | 519.80 μs | 100.640 μs |  5.516 μs | 15.15 |    0.26 | 0.9766 |               2.9961 |          10.0322 |  33.33 KB |       16.63 |
| &#39;Concurrent Random&#39;                   | 4           |  13.34 μs |   5.351 μs |  0.293 μs |  0.39 |    0.01 | 0.0763 |               2.9041 |                - |   2.02 KB |        1.01 |
| &#39;Concurrent RoundRobin&#39;               | 4           |  34.31 μs |  10.574 μs |  0.580 μs |  1.00 |    0.00 | 0.0610 |               2.8098 |                - |      2 KB |        1.00 |
|                                       |             |           |            |           |       |         |        |                      |                  |           |             |
| **&#39;Concurrent LeastConnections (lease)&#39;** | **8**           | **641.42 μs** | **310.150 μs** | **17.000 μs** | **17.22** |    **0.50** | **0.9766** |               **5.6318** |           **3.3193** |     **34 KB** |       **14.59** |
| &#39;Concurrent LeastConnections&#39;         | 8           | 522.24 μs |  99.993 μs |  5.481 μs | 14.02 |    0.28 | 0.9766 |               6.1504 |           9.4502 |  34.09 KB |       14.63 |
| &#39;Concurrent Random&#39;                   | 8           |  14.13 μs |   1.167 μs |  0.064 μs |  0.38 |    0.01 | 0.0916 |               3.4190 |                - |   2.37 KB |        1.02 |
| &#39;Concurrent RoundRobin&#39;               | 8           |  37.26 μs |  14.132 μs |  0.775 μs |  1.00 |    0.00 | 0.0610 |               3.3937 |                - |   2.33 KB |        1.00 |
|                                       |             |           |            |           |       |         |        |                      |                  |           |             |
| **&#39;Concurrent LeastConnections (lease)&#39;** | **16**          | **629.87 μs** | **410.307 μs** | **22.490 μs** | **16.21** |    **0.52** | **0.9766** |               **5.5020** |           **3.2480** |  **34.47 KB** |       **12.13** |
| &#39;Concurrent LeastConnections&#39;         | 16          | 513.56 μs | 279.411 μs | 15.315 μs | 13.22 |    0.36 | 0.9766 |               6.9668 |           9.0205 |  34.71 KB |       12.22 |
| &#39;Concurrent Random&#39;                   | 16          |  15.52 μs |   3.735 μs |  0.205 μs |  0.40 |    0.01 | 0.0916 |               3.3936 |                - |   2.94 KB |        1.03 |
| &#39;Concurrent RoundRobin&#39;               | 16          |  38.85 μs |   6.232 μs |  0.342 μs |  1.00 |    0.00 | 0.0610 |               3.3126 |                - |   2.84 KB |        1.00 |

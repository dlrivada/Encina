```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 3.41GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.38 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | CriteriaCount | Mean        | Error        | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |-------------- |------------:|-------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
| **&#39;Simple Where (single criterion)&#39;**    | **2**             |    **20.86 μs** |     **0.933 μs** |   **0.051 μs** |   **1.00** |    **0.00** |    **3** | **0.2441** |   **6.39 KB** |        **1.00** |
| &#39;Direct LINQ Where (baseline)&#39;       | 2             |    16.55 μs |     1.233 μs |   0.068 μs |   0.79 |    0.00 |    2 | 0.1831 |   5.21 KB |        0.82 |
| &#39;Complex predicates (parameterized)&#39; | 2             |    23.79 μs |     2.295 μs |   0.126 μs |   1.14 |    0.01 |    3 | 0.2441 |   6.08 KB |        0.95 |
| &#39;Two criteria (AND)&#39;                 | 2             |    23.43 μs |     0.278 μs |   0.015 μs |   1.12 |    0.00 |    3 | 0.2441 |   6.08 KB |        0.95 |
| &#39;Five criteria (AND)&#39;                | 2             |    51.71 μs |     2.440 μs |   0.134 μs |   2.48 |    0.01 |    5 | 0.4272 |  11.45 KB |        1.79 |
| &#39;Ten criteria (AND)&#39;                 | 2             |    92.21 μs |    14.253 μs |   0.781 μs |   4.42 |    0.03 |    6 | 0.7324 |  20.72 KB |        3.24 |
| &#39;Keyset pagination&#39;                  | 2             |    37.73 μs |     0.900 μs |   0.049 μs |   1.81 |    0.00 |    4 | 0.4272 |  10.63 KB |        1.66 |
| &#39;Keyset pagination (fresh cursor)&#39;   | 2             | 4,490.79 μs | 2,105.004 μs | 115.382 μs | 215.29 |    4.81 |    7 |      - | 108.57 KB |       16.99 |
| &#39;Lambda Include&#39;                     | 2             |    11.71 μs |     0.419 μs |   0.023 μs |   0.56 |    0.00 |    1 | 0.1678 |   4.21 KB |        0.66 |
| &#39;String Include&#39;                     | 2             |    11.60 μs |     0.249 μs |   0.014 μs |   0.56 |    0.00 |    1 | 0.1678 |   4.21 KB |        0.66 |
| &#39;Multi-column ordering&#39;              | 2             |    24.56 μs |     0.883 μs |   0.048 μs |   1.18 |    0.00 |    3 | 0.3357 |   8.66 KB |        1.35 |
| &#39;Offset pagination (Skip/Take)&#39;      | 2             |    27.14 μs |     0.933 μs |   0.051 μs |   1.30 |    0.00 |    3 | 0.3662 |   9.26 KB |        1.45 |
| &#39;Full specification (all features)&#39;  | 2             |    81.33 μs |     4.362 μs |   0.239 μs |   3.90 |    0.01 |    6 | 0.7324 |  19.68 KB |        3.08 |
|                                      |               |             |              |            |        |         |      |        |           |             |
| **&#39;Simple Where (single criterion)&#39;**    | **10**            |    **20.66 μs** |     **2.221 μs** |   **0.122 μs** |   **1.00** |    **0.00** |    **3** | **0.2441** |   **6.39 KB** |        **1.00** |
| &#39;Direct LINQ Where (baseline)&#39;       | 10            |    16.92 μs |     2.728 μs |   0.150 μs |   0.82 |    0.01 |    2 | 0.2136 |   5.33 KB |        0.83 |
| &#39;Complex predicates (parameterized)&#39; | 10            |    94.43 μs |     4.231 μs |   0.232 μs |   4.57 |    0.03 |    6 | 0.7324 |  20.87 KB |        3.27 |
| &#39;Two criteria (AND)&#39;                 | 10            |    23.75 μs |     0.404 μs |   0.022 μs |   1.15 |    0.01 |    3 | 0.2441 |   6.08 KB |        0.95 |
| &#39;Five criteria (AND)&#39;                | 10            |    52.38 μs |     1.909 μs |   0.105 μs |   2.53 |    0.01 |    5 | 0.4272 |  11.45 KB |        1.79 |
| &#39;Ten criteria (AND)&#39;                 | 10            |    92.01 μs |     5.685 μs |   0.312 μs |   4.45 |    0.03 |    6 | 0.7324 |  20.88 KB |        3.27 |
| &#39;Keyset pagination&#39;                  | 10            |    37.50 μs |     1.831 μs |   0.100 μs |   1.81 |    0.01 |    4 | 0.3662 |  10.31 KB |        1.61 |
| &#39;Keyset pagination (fresh cursor)&#39;   | 10            | 4,436.29 μs |   487.816 μs |  26.739 μs | 214.68 |    1.57 |    7 |      - | 108.72 KB |       17.01 |
| &#39;Lambda Include&#39;                     | 10            |    11.59 μs |     0.275 μs |   0.015 μs |   0.56 |    0.00 |    1 | 0.1678 |   4.21 KB |        0.66 |
| &#39;String Include&#39;                     | 10            |    11.87 μs |     0.654 μs |   0.036 μs |   0.57 |    0.00 |    1 | 0.1678 |   4.21 KB |        0.66 |
| &#39;Multi-column ordering&#39;              | 10            |    24.28 μs |     0.616 μs |   0.034 μs |   1.17 |    0.01 |    3 | 0.3357 |   8.66 KB |        1.35 |
| &#39;Offset pagination (Skip/Take)&#39;      | 10            |    27.46 μs |     1.383 μs |   0.076 μs |   1.33 |    0.01 |    3 | 0.3662 |   9.26 KB |        1.45 |
| &#39;Full specification (all features)&#39;  | 10            |    81.79 μs |     6.115 μs |   0.335 μs |   3.96 |    0.02 |    6 | 0.7324 |  19.68 KB |        3.08 |

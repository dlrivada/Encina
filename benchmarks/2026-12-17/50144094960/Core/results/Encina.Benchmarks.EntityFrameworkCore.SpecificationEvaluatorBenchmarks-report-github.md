```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.77GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.29 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | CriteriaCount | Mean        | Error        | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |-------------- |------------:|-------------:|----------:|-------:|--------:|-----:|-------:|----------:|------------:|
| **&#39;Simple Where (single criterion)&#39;**    | **2**             |    **20.17 μs** |     **2.530 μs** |  **0.139 μs** |   **1.00** |    **0.00** |    **3** | **0.2441** |   **6.39 KB** |        **1.00** |
| &#39;Direct LINQ Where (baseline)&#39;       | 2             |    16.44 μs |     0.922 μs |  0.051 μs |   0.82 |    0.01 |    2 | 0.1831 |   5.21 KB |        0.82 |
| &#39;Complex predicates (parameterized)&#39; | 2             |    22.97 μs |     1.110 μs |  0.061 μs |   1.14 |    0.01 |    3 | 0.2441 |   6.08 KB |        0.95 |
| &#39;Two criteria (AND)&#39;                 | 2             |    22.48 μs |     0.846 μs |  0.046 μs |   1.11 |    0.01 |    3 | 0.2441 |   6.08 KB |        0.95 |
| &#39;Five criteria (AND)&#39;                | 2             |    49.11 μs |     2.284 μs |  0.125 μs |   2.44 |    0.02 |    5 | 0.4272 |  11.45 KB |        1.79 |
| &#39;Ten criteria (AND)&#39;                 | 2             |    87.95 μs |     2.634 μs |  0.144 μs |   4.36 |    0.03 |    6 | 0.7324 |  20.72 KB |        3.24 |
| &#39;Keyset pagination&#39;                  | 2             |    36.36 μs |     3.806 μs |  0.209 μs |   1.80 |    0.01 |    4 | 0.3662 |  10.31 KB |        1.61 |
| &#39;Keyset pagination (fresh cursor)&#39;   | 2             | 4,236.04 μs | 1,109.107 μs | 60.794 μs | 210.07 |    2.90 |    7 |      - | 109.28 KB |       17.10 |
| &#39;Lambda Include&#39;                     | 2             |    11.54 μs |     0.583 μs |  0.032 μs |   0.57 |    0.00 |    1 | 0.1678 |   4.21 KB |        0.66 |
| &#39;String Include&#39;                     | 2             |    11.48 μs |     0.542 μs |  0.030 μs |   0.57 |    0.00 |    1 | 0.1678 |   4.21 KB |        0.66 |
| &#39;Multi-column ordering&#39;              | 2             |    24.36 μs |     0.894 μs |  0.049 μs |   1.21 |    0.01 |    3 | 0.3357 |   8.66 KB |        1.35 |
| &#39;Offset pagination (Skip/Take)&#39;      | 2             |    27.32 μs |     0.899 μs |  0.049 μs |   1.35 |    0.01 |    3 | 0.3662 |   9.26 KB |        1.45 |
| &#39;Full specification (all features)&#39;  | 2             |    81.05 μs |     4.303 μs |  0.236 μs |   4.02 |    0.03 |    6 | 0.7324 |  19.68 KB |        3.08 |
|                                      |               |             |              |           |        |         |      |        |           |             |
| **&#39;Simple Where (single criterion)&#39;**    | **10**            |    **20.39 μs** |     **0.306 μs** |  **0.017 μs** |   **1.00** |    **0.00** |    **3** | **0.2441** |   **6.39 KB** |        **1.00** |
| &#39;Direct LINQ Where (baseline)&#39;       | 10            |    16.27 μs |     0.756 μs |  0.041 μs |   0.80 |    0.00 |    2 | 0.1831 |   5.21 KB |        0.82 |
| &#39;Complex predicates (parameterized)&#39; | 10            |    87.53 μs |     4.543 μs |  0.249 μs |   4.29 |    0.01 |    6 | 0.7324 |  20.72 KB |        3.24 |
| &#39;Two criteria (AND)&#39;                 | 10            |    22.75 μs |     1.124 μs |  0.062 μs |   1.12 |    0.00 |    3 | 0.2441 |   6.08 KB |        0.95 |
| &#39;Five criteria (AND)&#39;                | 10            |    48.49 μs |     1.063 μs |  0.058 μs |   2.38 |    0.00 |    5 | 0.4272 |  11.45 KB |        1.79 |
| &#39;Ten criteria (AND)&#39;                 | 10            |    88.02 μs |     7.002 μs |  0.384 μs |   4.32 |    0.02 |    6 | 0.7324 |  20.72 KB |        3.24 |
| &#39;Keyset pagination&#39;                  | 10            |    36.95 μs |     1.269 μs |  0.070 μs |   1.81 |    0.00 |    4 | 0.4272 |  10.63 KB |        1.66 |
| &#39;Keyset pagination (fresh cursor)&#39;   | 10            | 4,199.50 μs |   199.664 μs | 10.944 μs | 205.98 |    0.49 |    7 |      - | 109.12 KB |       17.08 |
| &#39;Lambda Include&#39;                     | 10            |    11.27 μs |     0.175 μs |  0.010 μs |   0.55 |    0.00 |    1 | 0.1678 |   4.21 KB |        0.66 |
| &#39;String Include&#39;                     | 10            |    11.93 μs |     1.663 μs |  0.091 μs |   0.59 |    0.00 |    1 | 0.1678 |   4.21 KB |        0.66 |
| &#39;Multi-column ordering&#39;              | 10            |    24.21 μs |     0.625 μs |  0.034 μs |   1.19 |    0.00 |    3 | 0.3357 |   8.66 KB |        1.35 |
| &#39;Offset pagination (Skip/Take)&#39;      | 10            |    27.20 μs |     8.493 μs |  0.466 μs |   1.33 |    0.02 |    3 | 0.3662 |   9.26 KB |        1.45 |
| &#39;Full specification (all features)&#39;  | 10            |    79.46 μs |     6.013 μs |  0.330 μs |   3.90 |    0.01 |    6 | 0.7324 |  19.68 KB |        3.08 |

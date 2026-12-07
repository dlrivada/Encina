```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.41 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | CriteriaCount | Mean        | Error      | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |-------------- |------------:|-----------:|----------:|-------:|--------:|-----:|-------:|----------:|------------:|
| **&#39;Simple Where (single criterion)&#39;**    | **2**             |    **20.60 μs** |   **2.445 μs** |  **0.134 μs** |   **1.00** |    **0.00** |    **3** | **0.3662** |   **6.39 KB** |        **1.00** |
| &#39;Direct LINQ Where (baseline)&#39;       | 2             |    17.00 μs |   1.539 μs |  0.084 μs |   0.83 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
| &#39;Complex predicates (parameterized)&#39; | 2             |    23.12 μs |   2.393 μs |  0.131 μs |   1.12 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Two criteria (AND)&#39;                 | 2             |    22.88 μs |   0.334 μs |  0.018 μs |   1.11 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Five criteria (AND)&#39;                | 2             |    47.50 μs |  10.619 μs |  0.582 μs |   2.31 |    0.03 |    5 | 0.6714 |  11.45 KB |        1.79 |
| &#39;Ten criteria (AND)&#39;                 | 2             |    84.53 μs |   2.101 μs |  0.115 μs |   4.10 |    0.02 |    6 | 1.2207 |  20.72 KB |        3.24 |
| &#39;Keyset pagination&#39;                  | 2             |    38.80 μs |  23.566 μs |  1.292 μs |   1.88 |    0.06 |    4 | 0.6104 |  10.31 KB |        1.61 |
| &#39;Keyset pagination (fresh cursor)&#39;   | 2             | 4,125.55 μs | 476.167 μs | 26.100 μs | 200.25 |    1.58 |    7 |      - | 108.67 KB |       17.00 |
| &#39;Lambda Include&#39;                     | 2             |    11.03 μs |   0.546 μs |  0.030 μs |   0.54 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;String Include&#39;                     | 2             |    10.66 μs |   0.730 μs |  0.040 μs |   0.52 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;Multi-column ordering&#39;              | 2             |    23.80 μs |   0.605 μs |  0.033 μs |   1.16 |    0.01 |    3 | 0.5188 |   8.66 KB |        1.35 |
| &#39;Offset pagination (Skip/Take)&#39;      | 2             |    27.67 μs |   1.250 μs |  0.069 μs |   1.34 |    0.01 |    3 | 0.5493 |   9.26 KB |        1.45 |
| &#39;Full specification (all features)&#39;  | 2             |    81.90 μs |   9.548 μs |  0.523 μs |   3.98 |    0.03 |    6 | 1.0986 |  19.68 KB |        3.08 |
|                                      |               |             |            |           |        |         |      |        |           |             |
| **&#39;Simple Where (single criterion)&#39;**    | **10**            |    **21.22 μs** |   **0.418 μs** |  **0.023 μs** |   **1.00** |    **0.00** |    **3** | **0.3662** |   **6.39 KB** |        **1.00** |
| &#39;Direct LINQ Where (baseline)&#39;       | 10            |    16.37 μs |   0.367 μs |  0.020 μs |   0.77 |    0.00 |    2 | 0.3052 |   5.21 KB |        0.82 |
| &#39;Complex predicates (parameterized)&#39; | 10            |    84.43 μs |   5.166 μs |  0.283 μs |   3.98 |    0.01 |    7 | 1.2207 |  20.72 KB |        3.24 |
| &#39;Two criteria (AND)&#39;                 | 10            |    22.40 μs |   1.066 μs |  0.058 μs |   1.06 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Five criteria (AND)&#39;                | 10            |    49.04 μs |   0.666 μs |  0.037 μs |   2.31 |    0.00 |    6 | 0.6714 |  11.74 KB |        1.84 |
| &#39;Ten criteria (AND)&#39;                 | 10            |    85.41 μs |   3.392 μs |  0.186 μs |   4.02 |    0.01 |    7 | 1.2207 |  20.72 KB |        3.24 |
| &#39;Keyset pagination&#39;                  | 10            |    38.46 μs |   2.442 μs |  0.134 μs |   1.81 |    0.01 |    5 | 0.6104 |  10.31 KB |        1.61 |
| &#39;Keyset pagination (fresh cursor)&#39;   | 10            | 4,151.45 μs | 528.179 μs | 28.951 μs | 195.60 |    1.20 |    8 |      - | 108.76 KB |       17.02 |
| &#39;Lambda Include&#39;                     | 10            |    11.03 μs |   0.420 μs |  0.023 μs |   0.52 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;String Include&#39;                     | 10            |    10.92 μs |   1.611 μs |  0.088 μs |   0.51 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;Multi-column ordering&#39;              | 10            |    23.59 μs |   1.857 μs |  0.102 μs |   1.11 |    0.00 |    3 | 0.5188 |   8.66 KB |        1.35 |
| &#39;Offset pagination (Skip/Take)&#39;      | 10            |    29.58 μs |   0.811 μs |  0.044 μs |   1.39 |    0.00 |    4 | 0.5493 |   9.26 KB |        1.45 |
| &#39;Full specification (all features)&#39;  | 10            |    83.79 μs |  12.415 μs |  0.681 μs |   3.95 |    0.03 |    7 | 1.2207 |  19.98 KB |        3.13 |

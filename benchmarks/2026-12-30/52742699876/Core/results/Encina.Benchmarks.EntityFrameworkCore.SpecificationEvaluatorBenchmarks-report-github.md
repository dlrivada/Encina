```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.57 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | CriteriaCount | Mean        | Error      | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |-------------- |------------:|-----------:|----------:|-------:|--------:|-----:|-------:|----------:|------------:|
| **&#39;Simple Where (single criterion)&#39;**    | **2**             |    **20.16 μs** |   **0.617 μs** |  **0.034 μs** |   **1.00** |    **0.00** |    **3** | **0.3662** |   **6.39 KB** |        **1.00** |
| &#39;Direct LINQ Where (baseline)&#39;       | 2             |    15.66 μs |   1.354 μs |  0.074 μs |   0.78 |    0.00 |    2 | 0.3052 |   5.21 KB |        0.82 |
| &#39;Complex predicates (parameterized)&#39; | 2             |    22.96 μs |   0.863 μs |  0.047 μs |   1.14 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Two criteria (AND)&#39;                 | 2             |    22.65 μs |   0.090 μs |  0.005 μs |   1.12 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Five criteria (AND)&#39;                | 2             |    46.74 μs |   0.904 μs |  0.050 μs |   2.32 |    0.00 |    5 | 0.6714 |  11.45 KB |        1.79 |
| &#39;Ten criteria (AND)&#39;                 | 2             |    85.64 μs |   6.142 μs |  0.337 μs |   4.25 |    0.02 |    6 | 1.2207 |  20.87 KB |        3.27 |
| &#39;Keyset pagination&#39;                  | 2             |    36.84 μs |   0.853 μs |  0.047 μs |   1.83 |    0.00 |    4 | 0.6104 |  10.31 KB |        1.61 |
| &#39;Keyset pagination (fresh cursor)&#39;   | 2             | 4,131.89 μs | 357.367 μs | 19.589 μs | 204.90 |    0.89 |    7 |      - | 109.35 KB |       17.11 |
| &#39;Lambda Include&#39;                     | 2             |    10.52 μs |   1.856 μs |  0.102 μs |   0.52 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;String Include&#39;                     | 2             |    10.57 μs |   0.885 μs |  0.049 μs |   0.52 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;Multi-column ordering&#39;              | 2             |    23.54 μs |   0.935 μs |  0.051 μs |   1.17 |    0.00 |    3 | 0.5188 |   8.66 KB |        1.35 |
| &#39;Offset pagination (Skip/Take)&#39;      | 2             |    27.47 μs |   3.309 μs |  0.181 μs |   1.36 |    0.01 |    3 | 0.5493 |   9.26 KB |        1.45 |
| &#39;Full specification (all features)&#39;  | 2             |    82.15 μs |   7.918 μs |  0.434 μs |   4.07 |    0.02 |    6 | 1.0986 |  19.84 KB |        3.10 |
|                                      |               |             |            |           |        |         |      |        |           |             |
| **&#39;Simple Where (single criterion)&#39;**    | **10**            |    **19.73 μs** |   **1.785 μs** |  **0.098 μs** |   **1.00** |    **0.00** |    **3** | **0.3662** |   **6.39 KB** |        **1.00** |
| &#39;Direct LINQ Where (baseline)&#39;       | 10            |    15.89 μs |   1.720 μs |  0.094 μs |   0.81 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
| &#39;Complex predicates (parameterized)&#39; | 10            |    84.94 μs |  16.752 μs |  0.918 μs |   4.31 |    0.04 |    6 | 1.2207 |  20.72 KB |        3.24 |
| &#39;Two criteria (AND)&#39;                 | 10            |    22.29 μs |   1.776 μs |  0.097 μs |   1.13 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Five criteria (AND)&#39;                | 10            |    47.12 μs |   5.015 μs |  0.275 μs |   2.39 |    0.02 |    5 | 0.6714 |  11.45 KB |        1.79 |
| &#39;Ten criteria (AND)&#39;                 | 10            |    84.28 μs |   7.400 μs |  0.406 μs |   4.27 |    0.03 |    6 | 1.2207 |  20.72 KB |        3.24 |
| &#39;Keyset pagination&#39;                  | 10            |    37.53 μs |   3.593 μs |  0.197 μs |   1.90 |    0.01 |    4 | 0.6104 |  10.31 KB |        1.61 |
| &#39;Keyset pagination (fresh cursor)&#39;   | 10            | 4,153.11 μs | 232.430 μs | 12.740 μs | 210.53 |    1.06 |    7 |      - | 108.65 KB |       17.00 |
| &#39;Lambda Include&#39;                     | 10            |    10.79 μs |   0.519 μs |  0.028 μs |   0.55 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;String Include&#39;                     | 10            |    10.37 μs |   0.556 μs |  0.030 μs |   0.53 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;Multi-column ordering&#39;              | 10            |    23.88 μs |   8.646 μs |  0.474 μs |   1.21 |    0.02 |    3 | 0.5188 |   8.66 KB |        1.35 |
| &#39;Offset pagination (Skip/Take)&#39;      | 10            |    28.29 μs |   1.637 μs |  0.090 μs |   1.43 |    0.01 |    3 | 0.5493 |   9.26 KB |        1.45 |
| &#39;Full specification (all features)&#39;  | 10            |    82.99 μs |   5.455 μs |  0.299 μs |   4.21 |    0.02 |    6 | 1.2207 |  20.13 KB |        3.15 |

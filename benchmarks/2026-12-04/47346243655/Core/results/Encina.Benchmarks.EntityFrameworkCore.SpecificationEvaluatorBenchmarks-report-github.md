```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.42 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | CriteriaCount | Mean        | Error      | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |-------------- |------------:|-----------:|----------:|-------:|--------:|-----:|-------:|----------:|------------:|
| **&#39;Simple Where (single criterion)&#39;**    | **2**             |    **21.91 μs** |   **0.635 μs** |  **0.035 μs** |   **1.00** |    **0.00** |    **3** | **0.3662** |   **6.39 KB** |        **1.00** |
| &#39;Direct LINQ Where (baseline)&#39;       | 2             |    16.86 μs |   0.482 μs |  0.026 μs |   0.77 |    0.00 |    2 | 0.3052 |   5.21 KB |        0.82 |
| &#39;Complex predicates (parameterized)&#39; | 2             |    23.05 μs |   0.311 μs |  0.017 μs |   1.05 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Two criteria (AND)&#39;                 | 2             |    23.40 μs |   3.422 μs |  0.188 μs |   1.07 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Five criteria (AND)&#39;                | 2             |    49.27 μs |   2.616 μs |  0.143 μs |   2.25 |    0.01 |    5 | 0.6714 |  11.45 KB |        1.79 |
| &#39;Ten criteria (AND)&#39;                 | 2             |    87.36 μs |   8.718 μs |  0.478 μs |   3.99 |    0.02 |    6 | 1.2207 |  20.72 KB |        3.24 |
| &#39;Keyset pagination&#39;                  | 2             |    38.75 μs |   1.398 μs |  0.077 μs |   1.77 |    0.00 |    4 | 0.6104 |  10.31 KB |        1.61 |
| &#39;Keyset pagination (fresh cursor)&#39;   | 2             | 4,226.52 μs | 680.375 μs | 37.294 μs | 192.87 |    1.50 |    7 |      - | 109.47 KB |       17.13 |
| &#39;Lambda Include&#39;                     | 2             |    11.24 μs |   0.823 μs |  0.045 μs |   0.51 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;String Include&#39;                     | 2             |    11.13 μs |   1.886 μs |  0.103 μs |   0.51 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;Multi-column ordering&#39;              | 2             |    24.66 μs |   6.680 μs |  0.366 μs |   1.13 |    0.01 |    3 | 0.5188 |   8.66 KB |        1.35 |
| &#39;Offset pagination (Skip/Take)&#39;      | 2             |    29.29 μs |   1.888 μs |  0.103 μs |   1.34 |    0.00 |    3 | 0.5493 |   9.26 KB |        1.45 |
| &#39;Full specification (all features)&#39;  | 2             |    85.14 μs |   8.628 μs |  0.473 μs |   3.89 |    0.02 |    6 | 1.2207 |  19.99 KB |        3.13 |
|                                      |               |             |            |           |        |         |      |        |           |             |
| **&#39;Simple Where (single criterion)&#39;**    | **10**            |    **21.45 μs** |   **0.271 μs** |  **0.015 μs** |   **1.00** |    **0.00** |    **2** | **0.3662** |   **6.39 KB** |        **1.00** |
| &#39;Direct LINQ Where (baseline)&#39;       | 10            |    17.89 μs |   2.441 μs |  0.134 μs |   0.83 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
| &#39;Complex predicates (parameterized)&#39; | 10            |    84.17 μs |   8.167 μs |  0.448 μs |   3.92 |    0.02 |    5 | 1.2207 |  20.72 KB |        3.24 |
| &#39;Two criteria (AND)&#39;                 | 10            |    22.33 μs |   0.574 μs |  0.031 μs |   1.04 |    0.00 |    2 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Five criteria (AND)&#39;                | 10            |    48.69 μs |   2.596 μs |  0.142 μs |   2.27 |    0.01 |    4 | 0.6714 |  11.45 KB |        1.79 |
| &#39;Ten criteria (AND)&#39;                 | 10            |    85.40 μs |   6.380 μs |  0.350 μs |   3.98 |    0.01 |    5 | 1.2207 |  20.72 KB |        3.24 |
| &#39;Keyset pagination&#39;                  | 10            |    39.68 μs |   1.588 μs |  0.087 μs |   1.85 |    0.00 |    3 | 0.6104 |  10.31 KB |        1.61 |
| &#39;Keyset pagination (fresh cursor)&#39;   | 10            | 4,154.60 μs | 640.148 μs | 35.089 μs | 193.71 |    1.42 |    6 |      - | 108.67 KB |       17.01 |
| &#39;Lambda Include&#39;                     | 10            |    11.37 μs |   0.302 μs |  0.017 μs |   0.53 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;String Include&#39;                     | 10            |    10.89 μs |   0.380 μs |  0.021 μs |   0.51 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;Multi-column ordering&#39;              | 10            |    24.42 μs |   1.729 μs |  0.095 μs |   1.14 |    0.00 |    2 | 0.5188 |   8.66 KB |        1.35 |
| &#39;Offset pagination (Skip/Take)&#39;      | 10            |    29.09 μs |   0.839 μs |  0.046 μs |   1.36 |    0.00 |    2 | 0.5493 |   9.26 KB |        1.45 |
| &#39;Full specification (all features)&#39;  | 10            |    82.97 μs |   4.068 μs |  0.223 μs |   3.87 |    0.01 |    5 | 1.0986 |  19.84 KB |        3.10 |

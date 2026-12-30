```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.55 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | CriteriaCount | Mean        | Error      | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |-------------- |------------:|-----------:|----------:|-------:|--------:|-----:|-------:|----------:|------------:|
| **&#39;Simple Where (single criterion)&#39;**    | **2**             |    **20.79 μs** |   **0.390 μs** |  **0.021 μs** |   **1.00** |    **0.00** |    **3** | **0.3662** |   **6.39 KB** |        **1.00** |
| &#39;Direct LINQ Where (baseline)&#39;       | 2             |    16.15 μs |   1.797 μs |  0.098 μs |   0.78 |    0.00 |    2 | 0.3052 |   5.21 KB |        0.82 |
| &#39;Complex predicates (parameterized)&#39; | 2             |    22.94 μs |   1.449 μs |  0.079 μs |   1.10 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Two criteria (AND)&#39;                 | 2             |    22.25 μs |   0.807 μs |  0.044 μs |   1.07 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Five criteria (AND)&#39;                | 2             |    50.19 μs |   0.542 μs |  0.030 μs |   2.41 |    0.00 |    6 | 0.6714 |  11.73 KB |        1.83 |
| &#39;Ten criteria (AND)&#39;                 | 2             |    85.95 μs |   6.824 μs |  0.374 μs |   4.14 |    0.02 |    7 | 1.2207 |  20.72 KB |        3.24 |
| &#39;Keyset pagination&#39;                  | 2             |    38.72 μs |   1.691 μs |  0.093 μs |   1.86 |    0.00 |    5 | 0.6104 |  10.31 KB |        1.61 |
| &#39;Keyset pagination (fresh cursor)&#39;   | 2             | 4,234.84 μs | 502.551 μs | 27.547 μs | 203.72 |    1.16 |    8 |      - | 108.53 KB |       16.98 |
| &#39;Lambda Include&#39;                     | 2             |    10.67 μs |   0.362 μs |  0.020 μs |   0.51 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;String Include&#39;                     | 2             |    10.68 μs |   1.795 μs |  0.098 μs |   0.51 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;Multi-column ordering&#39;              | 2             |    23.66 μs |   0.975 μs |  0.053 μs |   1.14 |    0.00 |    3 | 0.5188 |   8.66 KB |        1.35 |
| &#39;Offset pagination (Skip/Take)&#39;      | 2             |    29.74 μs |   0.609 μs |  0.033 μs |   1.43 |    0.00 |    4 | 0.5493 |   9.26 KB |        1.45 |
| &#39;Full specification (all features)&#39;  | 2             |    83.71 μs |   9.762 μs |  0.535 μs |   4.03 |    0.02 |    7 | 1.0986 |  19.68 KB |        3.08 |
|                                      |               |             |            |           |        |         |      |        |           |             |
| **&#39;Simple Where (single criterion)&#39;**    | **10**            |    **21.22 μs** |   **3.595 μs** |  **0.197 μs** |   **1.00** |    **0.00** |    **3** | **0.3662** |   **6.39 KB** |        **1.00** |
| &#39;Direct LINQ Where (baseline)&#39;       | 10            |    16.24 μs |   1.710 μs |  0.094 μs |   0.77 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
| &#39;Complex predicates (parameterized)&#39; | 10            |    85.54 μs |   4.754 μs |  0.261 μs |   4.03 |    0.03 |    5 | 1.2207 |  21.09 KB |        3.30 |
| &#39;Two criteria (AND)&#39;                 | 10            |    22.48 μs |   1.258 μs |  0.069 μs |   1.06 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Five criteria (AND)&#39;                | 10            |    47.46 μs |   5.018 μs |  0.275 μs |   2.24 |    0.02 |    4 | 0.6714 |  11.45 KB |        1.79 |
| &#39;Ten criteria (AND)&#39;                 | 10            |    85.98 μs |   2.422 μs |  0.133 μs |   4.05 |    0.03 |    5 | 1.2207 |  20.87 KB |        3.27 |
| &#39;Keyset pagination&#39;                  | 10            |    39.76 μs |   3.349 μs |  0.184 μs |   1.87 |    0.02 |    4 | 0.6104 |  10.31 KB |        1.61 |
| &#39;Keyset pagination (fresh cursor)&#39;   | 10            | 4,254.26 μs | 896.784 μs | 49.156 μs | 200.49 |    2.57 |    6 |      - | 108.82 KB |       17.03 |
| &#39;Lambda Include&#39;                     | 10            |    11.35 μs |   4.063 μs |  0.223 μs |   0.54 |    0.01 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;String Include&#39;                     | 10            |    10.73 μs |   0.603 μs |  0.033 μs |   0.51 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;Multi-column ordering&#39;              | 10            |    24.42 μs |   1.477 μs |  0.081 μs |   1.15 |    0.01 |    3 | 0.5188 |   8.66 KB |        1.35 |
| &#39;Offset pagination (Skip/Take)&#39;      | 10            |    29.10 μs |   1.822 μs |  0.100 μs |   1.37 |    0.01 |    3 | 0.5493 |   9.26 KB |        1.45 |
| &#39;Full specification (all features)&#39;  | 10            |    84.42 μs |  18.553 μs |  1.017 μs |   3.98 |    0.05 |    5 | 1.0986 |  19.83 KB |        3.10 |

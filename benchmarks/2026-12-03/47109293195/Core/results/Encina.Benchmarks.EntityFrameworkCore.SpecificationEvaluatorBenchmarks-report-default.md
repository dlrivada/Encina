
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.41 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **11.003 μs** |   **0.7837 μs** |  **0.0430 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     8.955 μs |   1.2605 μs |  0.0691 μs |   0.81 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    12.638 μs |   0.8588 μs |  0.0471 μs |   1.15 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    12.932 μs |   1.0523 μs |  0.0577 μs |   1.18 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    28.879 μs |   0.2283 μs |  0.0125 μs |   2.62 |    0.01 |    4 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    54.364 μs |  12.8944 μs |  0.7068 μs |   4.94 |    0.06 |    6 | 1.2207 |  20.87 KB |        3.27 |
 'Keyset pagination'                  | 2             |    19.388 μs |   3.5179 μs |  0.1928 μs |   1.76 |    0.02 |    3 | 0.6104 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,396.092 μs | 231.5804 μs | 12.6937 μs | 308.66 |    1.44 |    7 | 3.9063 | 109.29 KB |       17.10 |
 'Lambda Include'                     | 2             |     6.886 μs |   0.7996 μs |  0.0438 μs |   0.63 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     6.964 μs |   0.3367 μs |  0.0185 μs |   0.63 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    15.729 μs |  11.0678 μs |  0.6067 μs |   1.43 |    0.05 |    3 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    16.640 μs |   9.0085 μs |  0.4938 μs |   1.51 |    0.04 |    3 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    43.885 μs |   2.8271 μs |  0.1550 μs |   3.99 |    0.02 |    5 | 1.2207 |  19.96 KB |        3.12 |
                                      |               |              |             |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **11.279 μs** |   **1.2739 μs** |  **0.0698 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     8.610 μs |   0.8690 μs |  0.0476 μs |   0.76 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    53.542 μs |   1.5996 μs |  0.0877 μs |   4.75 |    0.03 |    7 | 1.2207 |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |    12.745 μs |   0.9725 μs |  0.0533 μs |   1.13 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    28.614 μs |   1.0767 μs |  0.0590 μs |   2.54 |    0.01 |    5 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    53.750 μs |   2.3225 μs |  0.1273 μs |   4.77 |    0.03 |    7 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    19.437 μs |   2.2938 μs |  0.1257 μs |   1.72 |    0.01 |    4 | 0.6104 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,399.766 μs |  58.1743 μs |  3.1887 μs | 301.42 |    1.64 |    8 | 3.9063 | 108.95 KB |       17.05 |
 'Lambda Include'                     | 10            |     6.947 μs |   0.1576 μs |  0.0086 μs |   0.62 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     6.818 μs |   0.9361 μs |  0.0513 μs |   0.60 |    0.01 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    15.421 μs |   1.8752 μs |  0.1028 μs |   1.37 |    0.01 |    4 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    16.261 μs |   1.0247 μs |  0.0562 μs |   1.44 |    0.01 |    4 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    43.789 μs |   2.6376 μs |  0.1446 μs |   3.88 |    0.02 |    6 | 1.1597 |  19.68 KB |        3.08 |

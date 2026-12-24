
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.53GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.91 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **11.073 μs** |   **1.2321 μs** |  **0.0675 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     8.771 μs |   0.5257 μs |  0.0288 μs |   0.79 |    0.00 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    13.230 μs |   5.4202 μs |  0.2971 μs |   1.19 |    0.02 |    4 | 0.3662 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    13.317 μs |   4.6999 μs |  0.2576 μs |   1.20 |    0.02 |    4 | 0.3815 |   6.23 KB |        0.98 |
 'Five criteria (AND)'                | 2             |    28.537 μs |   1.3989 μs |  0.0767 μs |   2.58 |    0.01 |    6 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    53.644 μs |   6.8374 μs |  0.3748 μs |   4.84 |    0.04 |    7 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 2             |    19.785 μs |   1.0900 μs |  0.0597 μs |   1.79 |    0.01 |    5 | 0.6409 |  10.63 KB |        1.66 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,470.606 μs | 232.7782 μs | 12.7594 μs | 313.44 |    1.93 |    8 | 3.9063 | 109.32 KB |       17.11 |
 'Lambda Include'                     | 2             |     7.110 μs |   0.1831 μs |  0.0100 μs |   0.64 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     7.055 μs |   0.3986 μs |  0.0218 μs |   0.64 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    15.417 μs |   2.1180 μs |  0.1161 μs |   1.39 |    0.01 |    4 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    16.302 μs |   1.2798 μs |  0.0701 μs |   1.47 |    0.01 |    4 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    44.989 μs |   5.6050 μs |  0.3072 μs |   4.06 |    0.03 |    7 | 1.2207 |  19.98 KB |        3.13 |
                                      |               |              |             |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **10.840 μs** |   **1.3408 μs** |  **0.0735 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     8.679 μs |   0.9976 μs |  0.0547 μs |   0.80 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    54.088 μs |   2.6793 μs |  0.1469 μs |   4.99 |    0.03 |    8 | 1.2207 |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |    12.716 μs |   0.2478 μs |  0.0136 μs |   1.17 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    28.624 μs |   2.9938 μs |  0.1641 μs |   2.64 |    0.02 |    6 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    53.713 μs |   3.2410 μs |  0.1776 μs |   4.96 |    0.03 |    8 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    20.072 μs |   6.3396 μs |  0.3475 μs |   1.85 |    0.03 |    5 | 0.6104 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,460.918 μs | 239.6777 μs | 13.1375 μs | 319.28 |    2.15 |    9 | 3.9063 | 109.41 KB |       17.12 |
 'Lambda Include'                     | 10            |     6.946 μs |   0.7248 μs |  0.0397 μs |   0.64 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     6.874 μs |   0.3350 μs |  0.0184 μs |   0.63 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    15.407 μs |   2.8385 μs |  0.1556 μs |   1.42 |    0.01 |    4 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    16.448 μs |   0.1927 μs |  0.0106 μs |   1.52 |    0.01 |    4 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    44.684 μs |   0.9411 μs |  0.0516 μs |   4.12 |    0.02 |    7 | 1.2207 |  19.98 KB |        3.13 |

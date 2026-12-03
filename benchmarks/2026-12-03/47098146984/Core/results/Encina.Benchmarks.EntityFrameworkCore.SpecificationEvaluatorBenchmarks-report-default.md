
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.62GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.29 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **10.792 μs** |   **0.9130 μs** |  **0.0500 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     8.733 μs |   1.2921 μs |  0.0708 μs |   0.81 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    12.844 μs |   1.8426 μs |  0.1010 μs |   1.19 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    12.757 μs |   1.1907 μs |  0.0653 μs |   1.18 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    28.580 μs |   1.4847 μs |  0.0814 μs |   2.65 |    0.01 |    6 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    54.499 μs |   3.0963 μs |  0.1697 μs |   5.05 |    0.02 |    8 | 1.2817 |  21.02 KB |        3.29 |
 'Keyset pagination'                  | 2             |    19.658 μs |   3.7808 μs |  0.2072 μs |   1.82 |    0.02 |    5 | 0.6409 |  10.61 KB |        1.66 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,398.058 μs | 437.4325 μs | 23.9772 μs | 314.88 |    2.30 |    9 | 3.9063 | 109.32 KB |       17.11 |
 'Lambda Include'                     | 2             |     6.943 μs |   0.2291 μs |  0.0126 μs |   0.64 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     6.755 μs |   0.2863 μs |  0.0157 μs |   0.63 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    16.145 μs |  14.3712 μs |  0.7877 μs |   1.50 |    0.06 |    4 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    16.079 μs |   0.7731 μs |  0.0424 μs |   1.49 |    0.01 |    4 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    44.769 μs |   5.2889 μs |  0.2899 μs |   4.15 |    0.03 |    7 | 1.2207 |  19.99 KB |        3.13 |
                                      |               |              |             |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **10.865 μs** |   **0.5216 μs** |  **0.0286 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     8.683 μs |   1.0400 μs |  0.0570 μs |   0.80 |    0.00 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    54.073 μs |   4.9137 μs |  0.2693 μs |   4.98 |    0.02 |    7 | 1.2207 |  20.88 KB |        3.27 |
 'Two criteria (AND)'                 | 10            |    12.863 μs |   1.9988 μs |  0.1096 μs |   1.18 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    28.450 μs |   4.6270 μs |  0.2536 μs |   2.62 |    0.02 |    5 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    54.394 μs |   3.8697 μs |  0.2121 μs |   5.01 |    0.02 |    7 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    19.186 μs |   2.5346 μs |  0.1389 μs |   1.77 |    0.01 |    4 | 0.6104 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,399.000 μs | 274.1983 μs | 15.0297 μs | 312.85 |    1.39 |    8 | 3.9063 | 108.68 KB |       17.01 |
 'Lambda Include'                     | 10            |     6.901 μs |   0.1407 μs |  0.0077 μs |   0.64 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     6.758 μs |   0.8401 μs |  0.0460 μs |   0.62 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    15.298 μs |   0.8542 μs |  0.0468 μs |   1.41 |    0.00 |    3 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    15.864 μs |   2.0741 μs |  0.1137 μs |   1.46 |    0.01 |    3 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    44.002 μs |   3.9319 μs |  0.2155 μs |   4.05 |    0.02 |    6 | 1.1597 |  19.68 KB |        3.08 |

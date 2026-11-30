
BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean        | Error      | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |------------:|-----------:|----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **22.06 μs** |   **9.111 μs** |  **0.499 μs** |   **1.00** |    **0.03** |    **3** | **0.3662** |   **6.45 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |    17.34 μs |   1.629 μs |  0.089 μs |   0.79 |    0.02 |    2 | 0.3052 |   5.26 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    23.96 μs |  14.444 μs |  0.792 μs |   1.09 |    0.04 |    3 | 0.3662 |   6.14 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    23.82 μs |   1.189 μs |  0.065 μs |   1.08 |    0.02 |    3 | 0.3662 |   6.14 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    48.93 μs |   0.723 μs |  0.040 μs |   2.22 |    0.04 |    5 | 0.6714 |  11.55 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    89.60 μs |  11.446 μs |  0.627 μs |   4.06 |    0.08 |    6 | 1.2207 |  21.07 KB |        3.27 |
 'Keyset pagination'                  | 2             |    40.57 μs |   3.909 μs |  0.214 μs |   1.84 |    0.04 |    4 | 0.6104 |  10.43 KB |        1.62 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,954.15 μs | 874.188 μs | 47.917 μs | 179.27 |    3.95 |    7 |      - | 110.07 KB |       17.08 |
 'Lambda Include'                     | 2             |    11.53 μs |   1.870 μs |  0.102 μs |   0.52 |    0.01 |    1 | 0.2594 |   4.26 KB |        0.66 |
 'String Include'                     | 2             |    11.07 μs |   0.809 μs |  0.044 μs |   0.50 |    0.01 |    1 | 0.2594 |   4.26 KB |        0.66 |
 'Multi-column ordering'              | 2             |    25.57 μs |   0.785 μs |  0.043 μs |   1.16 |    0.02 |    3 | 0.5188 |   8.77 KB |        1.36 |
 'Offset pagination (Skip/Take)'      | 2             |    30.62 μs |   0.202 μs |  0.011 μs |   1.39 |    0.03 |    3 | 0.5493 |   9.36 KB |        1.45 |
 'Full specification (all features)'  | 2             |    88.38 μs |   5.147 μs |  0.282 μs |   4.01 |    0.08 |    6 | 1.2207 |  20.34 KB |        3.16 |
                                      |               |             |            |           |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **21.97 μs** |   **1.969 μs** |  **0.108 μs** |   **1.00** |    **0.01** |    **2** | **0.3662** |   **6.45 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |    18.38 μs |   1.096 μs |  0.060 μs |   0.84 |    0.00 |    2 | 0.3052 |   5.26 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    87.18 μs |   2.098 μs |  0.115 μs |   3.97 |    0.02 |    5 | 1.2207 |  20.91 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |    23.16 μs |   2.333 μs |  0.128 μs |   1.05 |    0.01 |    2 | 0.3662 |   6.14 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    50.46 μs |   3.470 μs |  0.190 μs |   2.30 |    0.01 |    4 | 0.6714 |   11.7 KB |        1.82 |
 'Ten criteria (AND)'                 | 10            |    86.62 μs |   8.353 μs |  0.458 μs |   3.94 |    0.02 |    5 | 1.2207 |  20.91 KB |        3.24 |
 'Keyset pagination'                  | 10            |    39.58 μs |   3.096 μs |  0.170 μs |   1.80 |    0.01 |    3 | 0.6104 |  10.43 KB |        1.62 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,925.80 μs | 340.727 μs | 18.676 μs | 178.67 |    1.06 |    6 | 3.9063 | 109.04 KB |       16.92 |
 'Lambda Include'                     | 10            |    11.58 μs |   0.653 μs |  0.036 μs |   0.53 |    0.00 |    1 | 0.2594 |   4.26 KB |        0.66 |
 'String Include'                     | 10            |    11.37 μs |   0.323 μs |  0.018 μs |   0.52 |    0.00 |    1 | 0.2594 |   4.26 KB |        0.66 |
 'Multi-column ordering'              | 10            |    25.20 μs |   1.360 μs |  0.075 μs |   1.15 |    0.01 |    2 | 0.5188 |   8.77 KB |        1.36 |
 'Offset pagination (Skip/Take)'      | 10            |    29.93 μs |   0.620 μs |  0.034 μs |   1.36 |    0.01 |    2 | 0.5493 |   9.36 KB |        1.45 |
 'Full specification (all features)'  | 10            |    89.24 μs |   7.520 μs |  0.412 μs |   4.06 |    0.02 |    5 | 1.2207 |  20.04 KB |        3.11 |

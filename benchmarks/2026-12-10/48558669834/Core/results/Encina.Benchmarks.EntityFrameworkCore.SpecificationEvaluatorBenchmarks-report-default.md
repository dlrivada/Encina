
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.04 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **12.039 μs** |   **2.0302 μs** |  **0.1113 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     9.793 μs |   2.3645 μs |  0.1296 μs |   0.81 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    14.350 μs |   1.7582 μs |  0.0964 μs |   1.19 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    14.056 μs |   0.6465 μs |  0.0354 μs |   1.17 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    32.111 μs |  21.5055 μs |  1.1788 μs |   2.67 |    0.09 |    5 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    59.577 μs |   7.5140 μs |  0.4119 μs |   4.95 |    0.05 |    7 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 2             |    22.632 μs |   2.6195 μs |  0.1436 μs |   1.88 |    0.02 |    4 | 0.6409 |  10.63 KB |        1.66 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,802.020 μs | 974.3543 μs | 53.4076 μs | 315.81 |    4.59 |    8 | 3.9063 | 109.47 KB |       17.13 |
 'Lambda Include'                     | 2             |     7.909 μs |   0.6611 μs |  0.0362 μs |   0.66 |    0.01 |    1 | 0.2441 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     7.840 μs |   1.5667 μs |  0.0859 μs |   0.65 |    0.01 |    1 | 0.2441 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    16.437 μs |   3.7610 μs |  0.2062 μs |   1.37 |    0.02 |    3 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    17.108 μs |   3.1686 μs |  0.1737 μs |   1.42 |    0.02 |    3 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    45.275 μs |  11.6125 μs |  0.6365 μs |   3.76 |    0.05 |    6 | 1.1597 |  19.68 KB |        3.08 |
                                      |               |              |             |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **11.829 μs** |   **0.5921 μs** |  **0.0325 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     9.121 μs |   1.2037 μs |  0.0660 μs |   0.77 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    55.530 μs |   6.2969 μs |  0.3452 μs |   4.69 |    0.03 |    7 | 1.2207 |  20.88 KB |        3.27 |
 'Two criteria (AND)'                 | 10            |    13.650 μs |   5.3479 μs |  0.2931 μs |   1.15 |    0.02 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    30.319 μs |   4.0417 μs |  0.2215 μs |   2.56 |    0.02 |    5 | 0.6714 |  11.59 KB |        1.81 |
 'Ten criteria (AND)'                 | 10            |    56.084 μs |   1.2280 μs |  0.0673 μs |   4.74 |    0.01 |    7 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    20.406 μs |   1.2797 μs |  0.0701 μs |   1.73 |    0.01 |    4 | 0.6104 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,582.526 μs | 389.6727 μs | 21.3593 μs | 302.85 |    1.72 |    8 | 3.9063 | 109.36 KB |       17.11 |
 'Lambda Include'                     | 10            |     7.226 μs |   1.2347 μs |  0.0677 μs |   0.61 |    0.01 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     7.194 μs |   0.2350 μs |  0.0129 μs |   0.61 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    16.178 μs |   1.3429 μs |  0.0736 μs |   1.37 |    0.01 |    3 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    16.670 μs |   1.7072 μs |  0.0936 μs |   1.41 |    0.01 |    3 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    44.807 μs |   0.7159 μs |  0.0392 μs |   3.79 |    0.01 |    6 | 1.2207 |  20.27 KB |        3.17 |

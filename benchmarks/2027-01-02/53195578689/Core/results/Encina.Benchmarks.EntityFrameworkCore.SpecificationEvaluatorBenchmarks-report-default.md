
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.56 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **10.797 μs** |   **0.7834 μs** |  **0.0429 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     8.681 μs |   0.5115 μs |  0.0280 μs |   0.80 |    0.00 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    12.806 μs |   0.8093 μs |  0.0444 μs |   1.19 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    12.768 μs |   0.5323 μs |  0.0292 μs |   1.18 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    28.340 μs |   1.1819 μs |  0.0648 μs |   2.62 |    0.01 |    5 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    53.650 μs |   1.8055 μs |  0.0990 μs |   4.97 |    0.02 |    7 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 2             |    20.167 μs |   0.5930 μs |  0.0325 μs |   1.87 |    0.01 |    4 | 0.6409 |  10.94 KB |        1.71 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,445.990 μs | 358.4383 μs | 19.6472 μs | 319.17 |    1.92 |    8 | 3.9063 | 108.98 KB |       17.05 |
 'Lambda Include'                     | 2             |     6.863 μs |   0.2163 μs |  0.0119 μs |   0.64 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     6.946 μs |   0.9288 μs |  0.0509 μs |   0.64 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    15.179 μs |   1.6674 μs |  0.0914 μs |   1.41 |    0.01 |    3 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    16.400 μs |   2.6564 μs |  0.1456 μs |   1.52 |    0.01 |    3 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    43.826 μs |   5.0957 μs |  0.2793 μs |   4.06 |    0.03 |    6 | 1.2207 |  19.98 KB |        3.13 |
                                      |               |              |             |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **10.842 μs** |   **0.3140 μs** |  **0.0172 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     8.669 μs |   0.2585 μs |  0.0142 μs |   0.80 |    0.00 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    53.405 μs |   5.2201 μs |  0.2861 μs |   4.93 |    0.02 |    8 | 1.2207 |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |    12.661 μs |   2.0394 μs |  0.1118 μs |   1.17 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    28.179 μs |   3.4734 μs |  0.1904 μs |   2.60 |    0.02 |    6 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    53.019 μs |   1.1285 μs |  0.0619 μs |   4.89 |    0.01 |    8 | 1.2207 |  20.88 KB |        3.27 |
 'Keyset pagination'                  | 10            |    19.550 μs |   2.0326 μs |  0.1114 μs |   1.80 |    0.01 |    5 | 0.6104 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,442.625 μs | 304.3680 μs | 16.6834 μs | 317.51 |    1.40 |    9 | 3.9063 | 109.42 KB |       17.12 |
 'Lambda Include'                     | 10            |     6.887 μs |   1.2528 μs |  0.0687 μs |   0.64 |    0.01 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     6.933 μs |   0.4802 μs |  0.0263 μs |   0.64 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    15.411 μs |   0.2601 μs |  0.0143 μs |   1.42 |    0.00 |    4 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    16.179 μs |   0.7634 μs |  0.0418 μs |   1.49 |    0.00 |    4 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    43.820 μs |   1.0014 μs |  0.0549 μs |   4.04 |    0.01 |    7 | 1.2207 |  19.98 KB |        3.13 |

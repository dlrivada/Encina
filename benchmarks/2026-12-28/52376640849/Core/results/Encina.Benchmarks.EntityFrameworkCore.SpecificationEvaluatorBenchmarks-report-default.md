
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.54 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **11.485 μs** |   **1.0267 μs** | **0.0563 μs** |   **1.00** |    **0.00** |    **3** | **0.3967** |   **6.69 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     8.853 μs |   0.8733 μs | 0.0479 μs |   0.77 |    0.00 |    2 | 0.3052 |   5.21 KB |        0.78 |
 'Complex predicates (parameterized)' | 2             |    12.882 μs |   1.2113 μs | 0.0664 μs |   1.12 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.91 |
 'Two criteria (AND)'                 | 2             |    13.006 μs |   1.6162 μs | 0.0886 μs |   1.13 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.91 |
 'Five criteria (AND)'                | 2             |    28.629 μs |   1.2410 μs | 0.0680 μs |   2.49 |    0.01 |    4 | 0.6714 |  11.45 KB |        1.71 |
 'Ten criteria (AND)'                 | 2             |    53.880 μs |   3.8336 μs | 0.2101 μs |   4.69 |    0.03 |    6 | 1.2207 |  20.72 KB |        3.10 |
 'Keyset pagination'                  | 2             |    19.409 μs |   1.8485 μs | 0.1013 μs |   1.69 |    0.01 |    3 | 0.6104 |  10.31 KB |        1.54 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,463.492 μs | 160.1180 μs | 8.7766 μs | 301.58 |    1.44 |    7 | 3.9063 | 109.06 KB |       16.31 |
 'Lambda Include'                     | 2             |     6.966 μs |   0.7293 μs | 0.0400 μs |   0.61 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.63 |
 'String Include'                     | 2             |     7.058 μs |   0.6541 μs | 0.0359 μs |   0.61 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.63 |
 'Multi-column ordering'              | 2             |    15.383 μs |   3.0063 μs | 0.1648 μs |   1.34 |    0.01 |    3 | 0.5188 |   8.66 KB |        1.29 |
 'Offset pagination (Skip/Take)'      | 2             |    16.196 μs |   1.5921 μs | 0.0873 μs |   1.41 |    0.01 |    3 | 0.5493 |   9.26 KB |        1.38 |
 'Full specification (all features)'  | 2             |    44.506 μs |   3.1386 μs | 0.1720 μs |   3.88 |    0.02 |    5 | 1.2207 |  19.99 KB |        2.99 |
                                      |               |              |             |           |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **10.960 μs** |   **0.6565 μs** | **0.0360 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     8.892 μs |   0.4197 μs | 0.0230 μs |   0.81 |    0.00 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    54.157 μs |   3.5280 μs | 0.1934 μs |   4.94 |    0.02 |    6 | 1.2207 |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |    12.829 μs |   1.1346 μs | 0.0622 μs |   1.17 |    0.01 |    3 | 0.3815 |   6.38 KB |        1.00 |
 'Five criteria (AND)'                | 10            |    28.617 μs |   2.0436 μs | 0.1120 μs |   2.61 |    0.01 |    4 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    54.055 μs |   3.4989 μs | 0.1918 μs |   4.93 |    0.02 |    6 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    19.621 μs |   3.9057 μs | 0.2141 μs |   1.79 |    0.02 |    3 | 0.6104 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,490.679 μs | 149.5137 μs | 8.1954 μs | 318.48 |    1.11 |    7 | 3.9063 | 109.54 KB |       17.14 |
 'Lambda Include'                     | 10            |     7.026 μs |   0.3990 μs | 0.0219 μs |   0.64 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     7.453 μs |   2.3967 μs | 0.1314 μs |   0.68 |    0.01 |    1 | 0.2747 |   4.51 KB |        0.71 |
 'Multi-column ordering'              | 10            |    15.338 μs |   1.3323 μs | 0.0730 μs |   1.40 |    0.01 |    3 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    16.826 μs |   1.3522 μs | 0.0741 μs |   1.54 |    0.01 |    3 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    43.981 μs |   1.6479 μs | 0.0903 μs |   4.01 |    0.01 |    5 | 1.1597 |  19.68 KB |        3.08 |

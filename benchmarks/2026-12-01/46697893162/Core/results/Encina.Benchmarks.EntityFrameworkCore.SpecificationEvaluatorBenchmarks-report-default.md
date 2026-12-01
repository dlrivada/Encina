
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.4 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **11.050 μs** |   **0.9674 μs** | **0.0530 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     8.593 μs |   1.0862 μs | 0.0595 μs |   0.78 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    12.737 μs |   0.3308 μs | 0.0181 μs |   1.15 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    12.894 μs |   2.0241 μs | 0.1109 μs |   1.17 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    29.052 μs |   2.9738 μs | 0.1630 μs |   2.63 |    0.02 |    5 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    54.147 μs |   2.0948 μs | 0.1148 μs |   4.90 |    0.02 |    7 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 2             |    19.351 μs |   3.1431 μs | 0.1723 μs |   1.75 |    0.02 |    4 | 0.6104 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,404.237 μs | 165.6019 μs | 9.0772 μs | 308.07 |    1.46 |    8 | 3.9063 | 108.79 KB |       17.02 |
 'Lambda Include'                     | 2             |     6.955 μs |   0.4945 μs | 0.0271 μs |   0.63 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     6.771 μs |   0.0836 μs | 0.0046 μs |   0.61 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    15.240 μs |   0.5413 μs | 0.0297 μs |   1.38 |    0.01 |    3 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    16.138 μs |   4.1020 μs | 0.2248 μs |   1.46 |    0.02 |    3 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    43.664 μs |   2.9142 μs | 0.1597 μs |   3.95 |    0.02 |    6 | 1.1597 |  19.68 KB |        3.08 |
                                      |               |              |             |           |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **10.866 μs** |   **1.2860 μs** | **0.0705 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     8.881 μs |   0.4612 μs | 0.0253 μs |   0.82 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    53.891 μs |   4.0647 μs | 0.2228 μs |   4.96 |    0.03 |    7 | 1.2207 |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |    12.718 μs |   1.7410 μs | 0.0954 μs |   1.17 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    29.249 μs |   8.1760 μs | 0.4482 μs |   2.69 |    0.04 |    5 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    53.596 μs |   2.5808 μs | 0.1415 μs |   4.93 |    0.03 |    7 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    19.256 μs |   1.5797 μs | 0.0866 μs |   1.77 |    0.01 |    4 | 0.6104 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,419.869 μs | 178.8542 μs | 9.8036 μs | 314.75 |    1.94 |    8 | 3.9063 | 109.86 KB |       17.19 |
 'Lambda Include'                     | 10            |     6.834 μs |   0.8367 μs | 0.0459 μs |   0.63 |    0.01 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     6.851 μs |   0.4030 μs | 0.0221 μs |   0.63 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    15.042 μs |   1.0407 μs | 0.0570 μs |   1.38 |    0.01 |    3 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    16.004 μs |   1.7974 μs | 0.0985 μs |   1.47 |    0.01 |    3 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    44.514 μs |   2.7317 μs | 0.1497 μs |   4.10 |    0.03 |    6 | 1.2207 |  19.99 KB |        3.13 |

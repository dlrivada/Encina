
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.36 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **10.810 μs** |   **0.7361 μs** |  **0.0403 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     8.814 μs |   1.8066 μs |  0.0990 μs |   0.82 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    12.864 μs |   0.5860 μs |  0.0321 μs |   1.19 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    12.848 μs |   1.0236 μs |  0.0561 μs |   1.19 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    29.415 μs |   2.5176 μs |  0.1380 μs |   2.72 |    0.01 |    5 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    54.439 μs |   4.3313 μs |  0.2374 μs |   5.04 |    0.03 |    7 | 1.2207 |  20.88 KB |        3.27 |
 'Keyset pagination'                  | 2             |    19.486 μs |   0.8339 μs |  0.0457 μs |   1.80 |    0.01 |    4 | 0.6104 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,386.697 μs | 311.9264 μs | 17.0977 μs | 313.30 |    1.70 |    8 | 3.9063 | 109.25 KB |       17.09 |
 'Lambda Include'                     | 2             |     6.965 μs |   0.4090 μs |  0.0224 μs |   0.64 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     6.884 μs |   0.8718 μs |  0.0478 μs |   0.64 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    15.343 μs |   1.3291 μs |  0.0729 μs |   1.42 |    0.01 |    3 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    16.062 μs |   3.3737 μs |  0.1849 μs |   1.49 |    0.02 |    3 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    44.492 μs |   1.4823 μs |  0.0813 μs |   4.12 |    0.01 |    6 | 1.2207 |  19.99 KB |        3.13 |
                                      |               |              |             |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **10.976 μs** |   **1.9440 μs** |  **0.1066 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     8.674 μs |   1.2225 μs |  0.0670 μs |   0.79 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    54.330 μs |   9.3531 μs |  0.5127 μs |   4.95 |    0.06 |    6 | 1.2207 |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |    12.803 μs |   0.5097 μs |  0.0279 μs |   1.17 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    28.703 μs |   3.1608 μs |  0.1733 μs |   2.62 |    0.03 |    4 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    54.206 μs |   5.0266 μs |  0.2755 μs |   4.94 |    0.05 |    6 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    19.524 μs |   2.9175 μs |  0.1599 μs |   1.78 |    0.02 |    3 | 0.6104 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,386.583 μs | 116.8808 μs |  6.4066 μs | 308.57 |    2.63 |    7 | 3.9063 | 109.88 KB |       17.19 |
 'Lambda Include'                     | 10            |     6.931 μs |   0.5700 μs |  0.0312 μs |   0.63 |    0.01 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     7.059 μs |   1.1665 μs |  0.0639 μs |   0.64 |    0.01 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    15.364 μs |   0.9686 μs |  0.0531 μs |   1.40 |    0.01 |    3 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    16.774 μs |   1.4159 μs |  0.0776 μs |   1.53 |    0.01 |    3 | 0.5798 |   9.55 KB |        1.50 |
 'Full specification (all features)'  | 10            |    44.300 μs |   2.6564 μs |  0.1456 μs |   4.04 |    0.04 |    5 | 1.2207 |  19.99 KB |        3.13 |

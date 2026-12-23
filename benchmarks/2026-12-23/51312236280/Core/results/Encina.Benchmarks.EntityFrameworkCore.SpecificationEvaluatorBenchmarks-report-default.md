
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.42GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.86 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error         | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|--------------:|-----------:|-------:|--------:|-----:|-------:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |     **7.662 μs** |     **1.2371 μs** |  **0.0678 μs** |   **1.00** |    **0.00** |    **3** | **0.4044** |      **-** |   **6.67 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     6.206 μs |     3.1450 μs |  0.1724 μs |   0.81 |    0.02 |    2 | 0.3128 |      - |   5.21 KB |        0.78 |
 'Complex predicates (parameterized)' | 2             |     8.516 μs |     0.8072 μs |  0.0442 μs |   1.11 |    0.01 |    3 | 0.3662 |      - |   6.08 KB |        0.91 |
 'Two criteria (AND)'                 | 2             |     8.638 μs |     2.1319 μs |  0.1169 μs |   1.13 |    0.02 |    3 | 0.3662 |      - |   6.08 KB |        0.91 |
 'Five criteria (AND)'                | 2             |    20.152 μs |     4.9146 μs |  0.2694 μs |   2.63 |    0.04 |    5 | 0.6714 |      - |  11.45 KB |        1.72 |
 'Ten criteria (AND)'                 | 2             |    38.599 μs |     2.5370 μs |  0.1391 μs |   5.04 |    0.04 |    7 | 1.2817 |      - |  21.03 KB |        3.15 |
 'Keyset pagination'                  | 2             |    13.014 μs |     0.8055 μs |  0.0442 μs |   1.70 |    0.01 |    4 | 0.6256 |      - |  10.31 KB |        1.55 |
 'Keyset pagination (fresh cursor)'   | 2             | 2,950.547 μs |   584.5833 μs | 32.0430 μs | 385.12 |    4.67 |    8 | 3.9063 |      - | 109.99 KB |       16.49 |
 'Lambda Include'                     | 2             |     4.797 μs |     0.8777 μs |  0.0481 μs |   0.63 |    0.01 |    1 | 0.2518 |      - |   4.21 KB |        0.63 |
 'String Include'                     | 2             |     4.738 μs |     0.5734 μs |  0.0314 μs |   0.62 |    0.01 |    1 | 0.2518 |      - |   4.21 KB |        0.63 |
 'Multi-column ordering'              | 2             |    11.096 μs |     1.9453 μs |  0.1066 μs |   1.45 |    0.02 |    4 | 0.5188 |      - |   8.66 KB |        1.30 |
 'Offset pagination (Skip/Take)'      | 2             |    11.411 μs |     2.6532 μs |  0.1454 μs |   1.49 |    0.02 |    4 | 0.5646 |      - |   9.26 KB |        1.39 |
 'Full specification (all features)'  | 2             |    30.247 μs |     1.1515 μs |  0.0631 μs |   3.95 |    0.03 |    6 | 1.2207 | 0.0305 |  19.99 KB |        3.00 |
                                      |               |              |               |            |        |         |      |        |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |     **7.642 μs** |     **3.3225 μs** |  **0.1821 μs** |   **1.00** |    **0.00** |    **3** | **0.3891** |      **-** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     5.965 μs |     0.6732 μs |  0.0369 μs |   0.78 |    0.02 |    2 | 0.3128 |      - |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    37.858 μs |     3.1482 μs |  0.1726 μs |   4.96 |    0.10 |    7 | 1.2207 |      - |  20.88 KB |        3.27 |
 'Two criteria (AND)'                 | 10            |     8.432 μs |     0.5264 μs |  0.0289 μs |   1.10 |    0.02 |    3 | 0.3662 |      - |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    19.571 μs |     0.2905 μs |  0.0159 μs |   2.56 |    0.05 |    5 | 0.6714 |      - |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    38.024 μs |     6.6095 μs |  0.3623 μs |   4.98 |    0.11 |    7 | 1.2207 |      - |  20.87 KB |        3.27 |
 'Keyset pagination'                  | 10            |    12.866 μs |     2.3871 μs |  0.1308 μs |   1.68 |    0.04 |    4 | 0.6256 |      - |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 2,919.233 μs | 1,415.6975 μs | 77.5992 μs | 382.13 |   11.74 |    8 | 3.9063 |      - | 109.94 KB |       17.20 |
 'Lambda Include'                     | 10            |     4.717 μs |     0.5777 μs |  0.0317 μs |   0.62 |    0.01 |    1 | 0.2518 |      - |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     4.730 μs |     0.1830 μs |  0.0100 μs |   0.62 |    0.01 |    1 | 0.2518 |      - |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    10.720 μs |     0.8932 μs |  0.0490 μs |   1.40 |    0.03 |    4 | 0.5188 |      - |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    11.408 μs |     6.5770 μs |  0.3605 μs |   1.49 |    0.05 |    4 | 0.5646 |      - |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    29.575 μs |     3.7394 μs |  0.2050 μs |   3.87 |    0.08 |    6 | 1.1597 |      - |  19.82 KB |        3.10 |

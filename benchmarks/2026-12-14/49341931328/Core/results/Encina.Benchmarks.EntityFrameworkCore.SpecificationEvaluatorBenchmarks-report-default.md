
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.18GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.18 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |     **7.306 μs** |   **4.3121 μs** |  **0.2364 μs** |   **1.00** |    **0.00** |    **2** | **0.3891** |      **-** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     5.591 μs |   0.5589 μs |  0.0306 μs |   0.77 |    0.02 |    1 | 0.3128 |      - |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |     8.681 μs |   0.4239 μs |  0.0232 μs |   1.19 |    0.03 |    2 | 0.3662 |      - |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |     8.832 μs |   2.2375 μs |  0.1226 μs |   1.21 |    0.04 |    2 | 0.3662 |      - |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    20.559 μs |   0.6501 μs |  0.0356 μs |   2.82 |    0.08 |    4 | 0.6714 |      - |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    38.533 μs |  10.5786 μs |  0.5799 μs |   5.28 |    0.16 |    6 | 1.2207 |      - |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 2             |    13.027 μs |   8.0660 μs |  0.4421 μs |   1.78 |    0.07 |    3 | 0.6256 |      - |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 2             | 2,864.238 μs | 632.5259 μs | 34.6709 μs | 392.29 |   11.73 |    7 | 3.9063 |      - | 108.63 KB |       17.00 |
 'Lambda Include'                     | 2             |     4.806 μs |   0.7796 μs |  0.0427 μs |   0.66 |    0.02 |    1 | 0.2518 |      - |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     4.880 μs |   0.3782 μs |  0.0207 μs |   0.67 |    0.02 |    1 | 0.2518 |      - |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    10.910 μs |   4.3733 μs |  0.2397 μs |   1.49 |    0.05 |    3 | 0.5188 |      - |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    11.676 μs |   0.8859 μs |  0.0486 μs |   1.60 |    0.05 |    3 | 0.5646 |      - |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    30.527 μs |  11.1798 μs |  0.6128 μs |   4.18 |    0.14 |    5 | 1.2207 | 0.0305 |  19.99 KB |        3.13 |
                                      |               |              |             |            |        |         |      |        |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |     **7.443 μs** |   **0.8889 μs** |  **0.0487 μs** |   **1.00** |    **0.00** |    **2** | **0.3891** |      **-** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     6.331 μs |   2.0104 μs |  0.1102 μs |   0.85 |    0.01 |    2 | 0.3357 |      - |   5.49 KB |        0.86 |
 'Complex predicates (parameterized)' | 10            |    38.548 μs |  22.3525 μs |  1.2252 μs |   5.18 |    0.15 |    6 | 1.2207 |      - |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |     8.649 μs |   0.2530 μs |  0.0139 μs |   1.16 |    0.01 |    2 | 0.3662 |      - |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    19.748 μs |   2.1706 μs |  0.1190 μs |   2.65 |    0.02 |    4 | 0.6714 |      - |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    38.144 μs |   4.2228 μs |  0.2315 μs |   5.12 |    0.04 |    6 | 1.2207 |      - |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    13.364 μs |   4.7399 μs |  0.2598 μs |   1.80 |    0.03 |    3 | 0.6256 |      - |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 2,955.590 μs |  77.1049 μs |  4.2264 μs | 397.10 |    2.31 |    7 | 3.9063 |      - | 109.43 KB |       17.12 |
 'Lambda Include'                     | 10            |     4.856 μs |   1.9998 μs |  0.1096 μs |   0.65 |    0.01 |    1 | 0.2518 |      - |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     4.747 μs |   0.9991 μs |  0.0548 μs |   0.64 |    0.01 |    1 | 0.2518 |      - |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    10.952 μs |   0.7863 μs |  0.0431 μs |   1.47 |    0.01 |    3 | 0.5188 |      - |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    11.737 μs |   0.7173 μs |  0.0393 μs |   1.58 |    0.01 |    3 | 0.5646 |      - |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    30.024 μs |   8.7257 μs |  0.4783 μs |   4.03 |    0.06 |    5 | 1.1902 |      - |  19.68 KB |        3.08 |

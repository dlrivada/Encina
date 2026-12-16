
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.91 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **13.838 μs** |   **1.5658 μs** |  **0.0858 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |    11.268 μs |   0.9617 μs |  0.0527 μs |   0.81 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    16.365 μs |   3.1434 μs |  0.1723 μs |   1.18 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    16.396 μs |   0.4996 μs |  0.0274 μs |   1.18 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    36.813 μs |   2.1778 μs |  0.1194 μs |   2.66 |    0.02 |    6 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    68.493 μs |   3.9454 μs |  0.2163 μs |   4.95 |    0.03 |    7 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 2             |    25.677 μs |   5.6365 μs |  0.3090 μs |   1.86 |    0.02 |    5 | 0.6104 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 2             | 4,427.436 μs | 106.6997 μs |  5.8486 μs | 319.97 |    1.76 |    8 |      - | 109.03 KB |       17.06 |
 'Lambda Include'                     | 2             |     8.784 μs |   0.5015 μs |  0.0275 μs |   0.63 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     8.892 μs |   0.3951 μs |  0.0217 μs |   0.64 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    20.337 μs |   2.6687 μs |  0.1463 μs |   1.47 |    0.01 |    4 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    21.257 μs |   0.3902 μs |  0.0214 μs |   1.54 |    0.01 |    4 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    57.378 μs |   2.0021 μs |  0.1097 μs |   4.15 |    0.02 |    7 | 1.1597 |  19.68 KB |        3.08 |
                                      |               |              |             |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **14.468 μs** |   **0.6778 μs** |  **0.0372 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |    11.367 μs |   0.6060 μs |  0.0332 μs |   0.79 |    0.00 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    70.939 μs |   3.6763 μs |  0.2015 μs |   4.90 |    0.02 |    5 | 1.2207 |  20.88 KB |        3.27 |
 'Two criteria (AND)'                 | 10            |    16.911 μs |   6.2667 μs |  0.3435 μs |   1.17 |    0.02 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    36.990 μs |   2.0718 μs |  0.1136 μs |   2.56 |    0.01 |    4 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    69.554 μs |  13.5941 μs |  0.7451 μs |   4.81 |    0.05 |    5 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    25.693 μs |   0.5409 μs |  0.0296 μs |   1.78 |    0.00 |    3 | 0.6104 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 4,627.228 μs | 419.0498 μs | 22.9695 μs | 319.83 |    1.55 |    6 |      - | 109.72 KB |       17.17 |
 'Lambda Include'                     | 10            |     9.122 μs |   1.7557 μs |  0.0962 μs |   0.63 |    0.01 |    1 | 0.2441 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     9.192 μs |   0.8013 μs |  0.0439 μs |   0.64 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    20.088 μs |   1.0685 μs |  0.0586 μs |   1.39 |    0.00 |    3 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    21.546 μs |   2.6752 μs |  0.1466 μs |   1.49 |    0.01 |    3 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    58.188 μs |   0.5115 μs |  0.0280 μs |   4.02 |    0.01 |    5 | 1.1597 |  19.84 KB |        3.10 |

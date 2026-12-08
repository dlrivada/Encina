
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.42 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean        | Error      | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |------------:|-----------:|----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **21.23 μs** |   **3.768 μs** |  **0.207 μs** |   **1.00** |    **0.00** |    **3** | **0.3662** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |    17.13 μs |   2.412 μs |  0.132 μs |   0.81 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    22.84 μs |   1.267 μs |  0.069 μs |   1.08 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    22.32 μs |   0.309 μs |  0.017 μs |   1.05 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    47.92 μs |   2.635 μs |  0.144 μs |   2.26 |    0.02 |    6 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    83.77 μs |   8.442 μs |  0.463 μs |   3.95 |    0.04 |    7 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 2             |    37.82 μs |   1.718 μs |  0.094 μs |   1.78 |    0.02 |    5 | 0.6104 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 2             | 4,101.23 μs | 538.125 μs | 29.496 μs | 193.17 |    2.02 |    8 |      - |  108.5 KB |       16.98 |
 'Lambda Include'                     | 2             |    10.87 μs |   1.035 μs |  0.057 μs |   0.51 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |    11.19 μs |   2.462 μs |  0.135 μs |   0.53 |    0.01 |    1 | 0.2441 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    23.44 μs |   0.865 μs |  0.047 μs |   1.10 |    0.01 |    3 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    28.95 μs |   1.351 μs |  0.074 μs |   1.36 |    0.01 |    4 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    83.06 μs |   6.931 μs |  0.380 μs |   3.91 |    0.04 |    7 | 1.2207 |  19.99 KB |        3.13 |
                                      |               |             |            |           |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **21.22 μs** |   **1.686 μs** |  **0.092 μs** |   **1.00** |    **0.00** |    **3** | **0.3662** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |    17.18 μs |   1.293 μs |  0.071 μs |   0.81 |    0.00 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    84.03 μs |   9.999 μs |  0.548 μs |   3.96 |    0.03 |    6 | 1.2207 |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |    23.03 μs |   2.315 μs |  0.127 μs |   1.09 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    48.06 μs |   9.748 μs |  0.534 μs |   2.27 |    0.02 |    5 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    85.32 μs |   2.690 μs |  0.147 μs |   4.02 |    0.02 |    6 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    38.52 μs |   1.185 μs |  0.065 μs |   1.82 |    0.01 |    4 | 0.6104 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 4,107.83 μs | 399.080 μs | 21.875 μs | 193.62 |    1.15 |    7 |      - | 108.79 KB |       17.02 |
 'Lambda Include'                     | 10            |    10.93 μs |   0.979 μs |  0.054 μs |   0.52 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |    10.92 μs |   0.648 μs |  0.035 μs |   0.51 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    24.06 μs |   0.905 μs |  0.050 μs |   1.13 |    0.00 |    3 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    28.91 μs |  16.987 μs |  0.931 μs |   1.36 |    0.04 |    3 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    81.96 μs |   4.536 μs |  0.249 μs |   3.86 |    0.02 |    6 | 1.0986 |  19.68 KB |        3.08 |

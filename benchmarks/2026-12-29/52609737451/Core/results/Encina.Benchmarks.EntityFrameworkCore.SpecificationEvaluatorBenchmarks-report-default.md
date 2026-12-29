
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.75GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.54 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean        | Error        | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |------------:|-------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **20.74 μs** |     **0.287 μs** |   **0.016 μs** |   **1.00** |    **0.00** |    **3** | **0.3662** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |    15.72 μs |     2.085 μs |   0.114 μs |   0.76 |    0.00 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    23.30 μs |     1.627 μs |   0.089 μs |   1.12 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    22.66 μs |     0.258 μs |   0.014 μs |   1.09 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    48.33 μs |     3.385 μs |   0.186 μs |   2.33 |    0.01 |    6 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    89.00 μs |     8.009 μs |   0.439 μs |   4.29 |    0.02 |    7 | 1.2207 |  20.87 KB |        3.27 |
 'Keyset pagination'                  | 2             |    39.87 μs |     4.883 μs |   0.268 μs |   1.92 |    0.01 |    5 | 0.6104 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 2             | 4,350.37 μs | 3,620.303 μs | 198.441 μs | 209.73 |    8.29 |    8 |      - | 109.61 KB |       17.15 |
 'Lambda Include'                     | 2             |    11.19 μs |     0.323 μs |   0.018 μs |   0.54 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |    11.39 μs |     0.965 μs |   0.053 μs |   0.55 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    23.99 μs |     2.230 μs |   0.122 μs |   1.16 |    0.01 |    3 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    30.31 μs |     2.291 μs |   0.126 μs |   1.46 |    0.01 |    4 | 0.5798 |   9.55 KB |        1.50 |
 'Full specification (all features)'  | 2             |    83.80 μs |     9.111 μs |   0.499 μs |   4.04 |    0.02 |    7 | 1.0986 |  19.68 KB |        3.08 |
                                      |               |             |              |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **21.31 μs** |     **1.139 μs** |   **0.062 μs** |   **1.00** |    **0.00** |    **3** | **0.3662** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |    16.86 μs |     2.465 μs |   0.135 μs |   0.79 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    87.80 μs |    12.703 μs |   0.696 μs |   4.12 |    0.03 |    6 | 1.2207 |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |    23.09 μs |     0.200 μs |   0.011 μs |   1.08 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    50.11 μs |    17.517 μs |   0.960 μs |   2.35 |    0.04 |    5 | 0.6714 |  11.59 KB |        1.81 |
 'Ten criteria (AND)'                 | 10            |    86.51 μs |     2.902 μs |   0.159 μs |   4.06 |    0.01 |    6 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    38.18 μs |     1.389 μs |   0.076 μs |   1.79 |    0.01 |    4 | 0.6104 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 4,243.77 μs |   269.957 μs |  14.797 μs | 199.12 |    0.79 |    7 |      - | 108.73 KB |       17.01 |
 'Lambda Include'                     | 10            |    11.16 μs |     0.245 μs |   0.013 μs |   0.52 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |    10.99 μs |     0.369 μs |   0.020 μs |   0.52 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    23.94 μs |     1.341 μs |   0.074 μs |   1.12 |    0.00 |    3 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    28.59 μs |     0.438 μs |   0.024 μs |   1.34 |    0.00 |    3 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    83.23 μs |     3.173 μs |   0.174 μs |   3.91 |    0.01 |    6 | 1.0986 |  19.68 KB |        3.08 |

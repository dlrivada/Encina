
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.88 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **10.925 μs** |   **0.3878 μs** |  **0.0213 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     8.821 μs |   1.3757 μs |  0.0754 μs |   0.81 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    13.243 μs |   0.5656 μs |  0.0310 μs |   1.21 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    13.039 μs |   4.6049 μs |  0.2524 μs |   1.19 |    0.02 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    29.410 μs |   1.3581 μs |  0.0744 μs |   2.69 |    0.01 |    5 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    54.594 μs |   1.4225 μs |  0.0780 μs |   5.00 |    0.01 |    7 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 2             |    19.593 μs |   1.5398 μs |  0.0844 μs |   1.79 |    0.01 |    4 | 0.6104 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,448.233 μs | 122.6456 μs |  6.7226 μs | 315.63 |    0.75 |    8 | 3.9063 | 109.29 KB |       17.10 |
 'Lambda Include'                     | 2             |     7.019 μs |   0.8243 μs |  0.0452 μs |   0.64 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     7.176 μs |   1.5855 μs |  0.0869 μs |   0.66 |    0.01 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    15.144 μs |   1.4818 μs |  0.0812 μs |   1.39 |    0.01 |    3 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    16.021 μs |   0.4200 μs |  0.0230 μs |   1.47 |    0.00 |    3 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    44.405 μs |   3.8558 μs |  0.2113 μs |   4.06 |    0.02 |    6 | 1.2207 |  20.14 KB |        3.15 |
                                      |               |              |             |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **10.859 μs** |   **0.7597 μs** |  **0.0416 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     8.804 μs |   0.2159 μs |  0.0118 μs |   0.81 |    0.00 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    53.217 μs |   1.7354 μs |  0.0951 μs |   4.90 |    0.02 |    8 | 1.2207 |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |    12.673 μs |   0.9995 μs |  0.0548 μs |   1.17 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    28.174 μs |   0.9627 μs |  0.0528 μs |   2.59 |    0.01 |    6 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    55.584 μs |   9.2225 μs |  0.5055 μs |   5.12 |    0.04 |    8 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    19.717 μs |   1.7100 μs |  0.0937 μs |   1.82 |    0.01 |    5 | 0.6104 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,547.313 μs | 614.6134 μs | 33.6890 μs | 326.68 |    2.90 |    9 | 3.9063 | 109.75 KB |       17.17 |
 'Lambda Include'                     | 10            |     7.067 μs |   0.7575 μs |  0.0415 μs |   0.65 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     6.909 μs |   1.1899 μs |  0.0652 μs |   0.64 |    0.01 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    15.178 μs |   3.2158 μs |  0.1763 μs |   1.40 |    0.01 |    4 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    16.069 μs |   0.1801 μs |  0.0099 μs |   1.48 |    0.00 |    4 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    44.146 μs |   7.5741 μs |  0.4152 μs |   4.07 |    0.04 |    7 | 1.1597 |  19.68 KB |        3.08 |

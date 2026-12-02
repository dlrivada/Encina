
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.62GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.07 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **10.818 μs** |   **0.2278 μs** |  **0.0125 μs** |   **1.00** |    **0.00** |    **2** | **0.0763** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     8.189 μs |   0.0831 μs |  0.0046 μs |   0.76 |    0.00 |    1 | 0.0610 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    11.800 μs |   1.0601 μs |  0.0581 μs |   1.09 |    0.00 |    2 | 0.0610 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    11.609 μs |   0.4024 μs |  0.0221 μs |   1.07 |    0.00 |    2 | 0.0610 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    27.409 μs |   0.4586 μs |  0.0251 μs |   2.53 |    0.00 |    4 | 0.1221 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    45.694 μs |   3.1711 μs |  0.1738 μs |   4.22 |    0.01 |    5 | 0.2441 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 2             |    18.524 μs |   0.4572 μs |  0.0251 μs |   1.71 |    0.00 |    3 | 0.1221 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,431.332 μs |  75.6554 μs |  4.1469 μs | 317.20 |    0.46 |    6 |      - | 108.61 KB |       17.00 |
 'Lambda Include'                     | 2             |     6.732 μs |   0.1396 μs |  0.0076 μs |   0.62 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     6.874 μs |   0.2246 μs |  0.0123 μs |   0.64 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    14.923 μs |   0.6474 μs |  0.0355 μs |   1.38 |    0.00 |    3 | 0.0916 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    15.801 μs |   0.4243 μs |  0.0233 μs |   1.46 |    0.00 |    3 | 0.0916 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    41.197 μs |   1.6218 μs |  0.0889 μs |   3.81 |    0.01 |    5 | 0.2441 |  20.12 KB |        3.15 |
                                      |               |              |             |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **10.454 μs** |   **1.2323 μs** |  **0.0675 μs** |   **1.00** |    **0.00** |    **2** | **0.0763** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     8.009 μs |   0.0868 μs |  0.0048 μs |   0.77 |    0.00 |    1 | 0.0610 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    46.456 μs |   1.1720 μs |  0.0642 μs |   4.44 |    0.03 |    5 | 0.2441 |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |    11.985 μs |   0.1782 μs |  0.0098 μs |   1.15 |    0.01 |    2 | 0.0610 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    27.018 μs |   2.5013 μs |  0.1371 μs |   2.58 |    0.02 |    4 | 0.1221 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    46.558 μs |   1.5599 μs |  0.0855 μs |   4.45 |    0.03 |    5 | 0.2441 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    18.285 μs |   0.4198 μs |  0.0230 μs |   1.75 |    0.01 |    3 | 0.1221 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,411.107 μs | 194.9088 μs | 10.6836 μs | 326.32 |    2.02 |    6 |      - |  109.8 KB |       17.18 |
 'Lambda Include'                     | 10            |     6.876 μs |   0.1746 μs |  0.0096 μs |   0.66 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     6.727 μs |   0.1900 μs |  0.0104 μs |   0.64 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    14.966 μs |   0.7797 μs |  0.0427 μs |   1.43 |    0.01 |    3 | 0.0916 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    16.183 μs |   1.9954 μs |  0.1094 μs |   1.55 |    0.01 |    3 | 0.0916 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    39.351 μs |   1.7245 μs |  0.0945 μs |   3.76 |    0.02 |    5 | 0.1831 |  19.68 KB |        3.08 |

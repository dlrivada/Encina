
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.41 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **10.712 μs** |   **0.2241 μs** | **0.0123 μs** |   **1.00** |    **0.00** |    **3** | **0.0763** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     8.516 μs |   1.0322 μs | 0.0566 μs |   0.80 |    0.00 |    2 | 0.0610 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    12.443 μs |   1.3130 μs | 0.0720 μs |   1.16 |    0.01 |    3 | 0.0610 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    12.448 μs |   0.7940 μs | 0.0435 μs |   1.16 |    0.00 |    3 | 0.0610 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    27.226 μs |   2.7224 μs | 0.1492 μs |   2.54 |    0.01 |    5 | 0.1221 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    50.566 μs |   3.8168 μs | 0.2092 μs |   4.72 |    0.02 |    6 | 0.2441 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 2             |    19.937 μs |   1.0032 μs | 0.0550 μs |   1.86 |    0.00 |    4 | 0.1221 |  10.63 KB |        1.66 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,788.983 μs |  86.3812 μs | 4.7348 μs | 353.71 |    0.52 |    7 |      - | 109.75 KB |       17.17 |
 'Lambda Include'                     | 2             |     6.906 μs |   0.2909 μs | 0.0159 μs |   0.64 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     6.731 μs |   0.1379 μs | 0.0076 μs |   0.63 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    15.798 μs |   0.6400 μs | 0.0351 μs |   1.47 |    0.00 |    4 | 0.0916 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    16.696 μs |   0.5857 μs | 0.0321 μs |   1.56 |    0.00 |    4 | 0.0916 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    44.120 μs |   1.7747 μs | 0.0973 μs |   4.12 |    0.01 |    6 | 0.2441 |  19.98 KB |        3.13 |
                                      |               |              |             |           |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **10.999 μs** |   **0.6501 μs** | **0.0356 μs** |   **1.00** |    **0.00** |    **3** | **0.0763** |   **6.69 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     8.718 μs |   0.8993 μs | 0.0493 μs |   0.79 |    0.00 |    2 | 0.0610 |   5.21 KB |        0.78 |
 'Complex predicates (parameterized)' | 10            |    49.684 μs |   2.1400 μs | 0.1173 μs |   4.52 |    0.02 |    6 | 0.2441 |  20.72 KB |        3.10 |
 'Two criteria (AND)'                 | 10            |    12.293 μs |   1.3256 μs | 0.0727 μs |   1.12 |    0.01 |    3 | 0.0610 |   6.08 KB |        0.91 |
 'Five criteria (AND)'                | 10            |    27.499 μs |   1.7782 μs | 0.0975 μs |   2.50 |    0.01 |    5 | 0.1221 |  11.45 KB |        1.71 |
 'Ten criteria (AND)'                 | 10            |    51.353 μs |   3.2358 μs | 0.1774 μs |   4.67 |    0.02 |    6 | 0.2441 |  20.87 KB |        3.12 |
 'Keyset pagination'                  | 10            |    19.519 μs |   2.4743 μs | 0.1356 μs |   1.77 |    0.01 |    4 | 0.1221 |  10.31 KB |        1.54 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,803.208 μs | 123.7272 μs | 6.7819 μs | 345.79 |    1.11 |    7 |      - | 108.81 KB |       16.27 |
 'Lambda Include'                     | 10            |     6.959 μs |   1.1216 μs | 0.0615 μs |   0.63 |    0.01 |    1 | 0.0458 |   4.21 KB |        0.63 |
 'String Include'                     | 10            |     6.805 μs |   0.3180 μs | 0.0174 μs |   0.62 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.63 |
 'Multi-column ordering'              | 10            |    16.345 μs |  21.1065 μs | 1.1569 μs |   1.49 |    0.09 |    4 | 0.0916 |   8.66 KB |        1.29 |
 'Offset pagination (Skip/Take)'      | 10            |    16.946 μs |   1.2503 μs | 0.0685 μs |   1.54 |    0.01 |    4 | 0.0916 |   9.26 KB |        1.38 |
 'Full specification (all features)'  | 10            |    43.419 μs |   2.4668 μs | 0.1352 μs |   3.95 |    0.02 |    6 | 0.1831 |  19.68 KB |        2.94 |

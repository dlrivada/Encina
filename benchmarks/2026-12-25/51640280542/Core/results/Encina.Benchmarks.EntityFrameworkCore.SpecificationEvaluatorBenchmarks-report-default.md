
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.27GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.22 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **10.212 μs** |   **0.3668 μs** |  **0.0201 μs** |   **1.00** |    **0.00** |    **3** | **0.0763** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     8.054 μs |   0.2745 μs |  0.0150 μs |   0.79 |    0.00 |    2 | 0.0610 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    11.620 μs |   0.9812 μs |  0.0538 μs |   1.14 |    0.00 |    3 | 0.0610 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    11.466 μs |   0.3429 μs |  0.0188 μs |   1.12 |    0.00 |    3 | 0.0610 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    26.371 μs |   1.6575 μs |  0.0909 μs |   2.58 |    0.01 |    5 | 0.1221 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    45.376 μs |   0.4616 μs |  0.0253 μs |   4.44 |    0.01 |    6 | 0.2441 |  20.88 KB |        3.27 |
 'Keyset pagination'                  | 2             |    18.319 μs |   0.7805 μs |  0.0428 μs |   1.79 |    0.00 |    4 | 0.1221 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,381.497 μs | 353.6474 μs | 19.3846 μs | 331.12 |    1.74 |    7 |      - | 109.41 KB |       17.12 |
 'Lambda Include'                     | 2             |     6.625 μs |   0.3735 μs |  0.0205 μs |   0.65 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     6.691 μs |   0.5893 μs |  0.0323 μs |   0.66 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    14.748 μs |   0.4881 μs |  0.0268 μs |   1.44 |    0.00 |    4 | 0.0916 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    15.904 μs |   0.6426 μs |  0.0352 μs |   1.56 |    0.00 |    4 | 0.0916 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    40.180 μs |   3.9124 μs |  0.2145 μs |   3.93 |    0.02 |    6 | 0.1831 |  19.68 KB |        3.08 |
                                      |               |              |             |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **10.099 μs** |   **1.4085 μs** |  **0.0772 μs** |   **1.00** |    **0.00** |    **2** | **0.0763** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     7.889 μs |   0.1471 μs |  0.0081 μs |   0.78 |    0.01 |    1 | 0.0610 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    45.199 μs |   2.7066 μs |  0.1484 μs |   4.48 |    0.03 |    5 | 0.2441 |  21.03 KB |        3.29 |
 'Two criteria (AND)'                 | 10            |    11.683 μs |   0.2600 μs |  0.0142 μs |   1.16 |    0.01 |    2 | 0.0610 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    25.416 μs |   0.9552 μs |  0.0524 μs |   2.52 |    0.02 |    4 | 0.1221 |  11.75 KB |        1.84 |
 'Ten criteria (AND)'                 | 10            |    44.750 μs |   2.8355 μs |  0.1554 μs |   4.43 |    0.03 |    5 | 0.2441 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    18.536 μs |   0.7739 μs |  0.0424 μs |   1.84 |    0.01 |    3 | 0.1221 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,376.323 μs | 207.9634 μs | 11.3992 μs | 334.33 |    2.41 |    6 |      - | 109.66 KB |       17.16 |
 'Lambda Include'                     | 10            |     6.576 μs |   0.2527 μs |  0.0139 μs |   0.65 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     6.656 μs |   0.1430 μs |  0.0078 μs |   0.66 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    14.721 μs |   0.3671 μs |  0.0201 μs |   1.46 |    0.01 |    3 | 0.0916 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    15.976 μs |   0.7098 μs |  0.0389 μs |   1.58 |    0.01 |    3 | 0.0916 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    40.261 μs |   1.5633 μs |  0.0857 μs |   3.99 |    0.03 |    5 | 0.1831 |  19.68 KB |        3.08 |

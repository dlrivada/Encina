
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.30GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.44 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error         | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|--------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **13.907 μs** |     **0.2580 μs** |  **0.0141 μs** |   **1.00** |    **0.00** |    **3** | **0.0763** |    **6.5 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |    10.799 μs |     0.3407 μs |  0.0187 μs |   0.78 |    0.00 |    2 | 0.0610 |   5.21 KB |        0.80 |
 'Complex predicates (parameterized)' | 2             |    15.721 μs |     0.7739 μs |  0.0424 μs |   1.13 |    0.00 |    3 | 0.0610 |   6.38 KB |        0.98 |
 'Two criteria (AND)'                 | 2             |    15.197 μs |     1.2899 μs |  0.0707 μs |   1.09 |    0.00 |    3 | 0.0610 |   6.08 KB |        0.94 |
 'Five criteria (AND)'                | 2             |    33.554 μs |     3.1418 μs |  0.1722 μs |   2.41 |    0.01 |    5 | 0.1221 |  11.45 KB |        1.76 |
 'Ten criteria (AND)'                 | 2             |    61.238 μs |     2.5094 μs |  0.1375 μs |   4.40 |    0.01 |    6 | 0.2441 |  20.72 KB |        3.19 |
 'Keyset pagination'                  | 2             |    24.766 μs |     6.7708 μs |  0.3711 μs |   1.78 |    0.02 |    4 | 0.1221 |  10.31 KB |        1.59 |
 'Keyset pagination (fresh cursor)'   | 2             | 4,654.076 μs |   752.4112 μs | 41.2422 μs | 334.65 |    2.59 |    7 |      - | 109.28 KB |       16.81 |
 'Lambda Include'                     | 2             |     8.450 μs |     0.3655 μs |  0.0200 μs |   0.61 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.65 |
 'String Include'                     | 2             |     8.551 μs |     1.0635 μs |  0.0583 μs |   0.61 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.65 |
 'Multi-column ordering'              | 2             |    19.526 μs |     3.3035 μs |  0.1811 μs |   1.40 |    0.01 |    4 | 0.0916 |   8.66 KB |        1.33 |
 'Offset pagination (Skip/Take)'      | 2             |    21.321 μs |     2.2859 μs |  0.1253 μs |   1.53 |    0.01 |    4 | 0.0916 |   9.26 KB |        1.42 |
 'Full specification (all features)'  | 2             |    55.226 μs |     4.7640 μs |  0.2611 μs |   3.97 |    0.02 |    6 | 0.2441 |  19.98 KB |        3.07 |
                                      |               |              |               |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **13.520 μs** |     **0.8613 μs** |  **0.0472 μs** |   **1.00** |    **0.00** |    **3** | **0.0763** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |    10.769 μs |     0.2283 μs |  0.0125 μs |   0.80 |    0.00 |    2 | 0.0610 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    63.901 μs |     6.2530 μs |  0.3427 μs |   4.73 |    0.03 |    6 | 0.2441 |  20.88 KB |        3.27 |
 'Two criteria (AND)'                 | 10            |    15.050 μs |     1.0039 μs |  0.0550 μs |   1.11 |    0.00 |    3 | 0.0610 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    35.026 μs |     0.7457 μs |  0.0409 μs |   2.59 |    0.01 |    5 | 0.1221 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    61.832 μs |     2.4023 μs |  0.1317 μs |   4.57 |    0.02 |    6 | 0.2441 |  20.87 KB |        3.27 |
 'Keyset pagination'                  | 10            |    24.463 μs |     0.1891 μs |  0.0104 μs |   1.81 |    0.01 |    4 | 0.1221 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 4,665.182 μs | 1,227.1138 μs | 67.2622 μs | 345.07 |    4.43 |    7 |      - | 109.21 KB |       17.09 |
 'Lambda Include'                     | 10            |     8.792 μs |     4.6115 μs |  0.2528 μs |   0.65 |    0.02 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     8.565 μs |     1.1146 μs |  0.0611 μs |   0.63 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    19.606 μs |     0.9456 μs |  0.0518 μs |   1.45 |    0.01 |    4 | 0.0916 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    21.420 μs |     3.0952 μs |  0.1697 μs |   1.58 |    0.01 |    4 | 0.0916 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    54.390 μs |     0.9027 μs |  0.0495 μs |   4.02 |    0.01 |    6 | 0.1831 |  19.84 KB |        3.10 |

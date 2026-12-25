
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.55GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.48 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

 Method                               | CriteriaCount | Mean         | Error      | StdDev     | Median       | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|-----------:|-----------:|-------------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **10.163 μs** |  **0.0272 μs** |  **0.0407 μs** |    **10.163 μs** |   **1.00** |    **0.00** |    **3** | **0.0763** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     7.960 μs |  0.0194 μs |  0.0290 μs |     7.967 μs |   0.78 |    0.00 |    2 | 0.0610 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    11.447 μs |  0.0345 μs |  0.0495 μs |    11.454 μs |   1.13 |    0.01 |    4 | 0.0610 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    11.426 μs |  0.0571 μs |  0.0855 μs |    11.435 μs |   1.12 |    0.01 |    4 | 0.0610 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    25.185 μs |  0.3035 μs |  0.4449 μs |    25.004 μs |   2.48 |    0.04 |    8 | 0.1221 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    44.731 μs |  0.0819 μs |  0.1121 μs |    44.675 μs |   4.40 |    0.02 |   10 | 0.2441 |  20.88 KB |        3.27 |
 'Keyset pagination'                  | 2             |    18.390 μs |  0.0413 μs |  0.0579 μs |    18.399 μs |   1.81 |    0.01 |    7 | 0.1221 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,377.994 μs | 14.4281 μs | 21.5953 μs | 3,376.619 μs | 332.39 |    2.47 |   11 |      - | 109.79 KB |       17.18 |
 'Lambda Include'                     | 2             |     6.507 μs |  0.0134 μs |  0.0200 μs |     6.499 μs |   0.64 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     6.520 μs |  0.0240 μs |  0.0344 μs |     6.526 μs |   0.64 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    14.710 μs |  0.0886 μs |  0.1327 μs |    14.715 μs |   1.45 |    0.01 |    5 | 0.0916 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    15.648 μs |  0.0841 μs |  0.1233 μs |    15.668 μs |   1.54 |    0.01 |    6 | 0.0916 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    39.637 μs |  0.2391 μs |  0.3579 μs |    39.643 μs |   3.90 |    0.04 |    9 | 0.1831 |  19.68 KB |        3.08 |
                                      |               |              |            |            |              |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **10.190 μs** |  **0.0342 μs** |  **0.0501 μs** |    **10.179 μs** |   **1.00** |    **0.00** |    **3** | **0.0763** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     7.963 μs |  0.0183 μs |  0.0257 μs |     7.960 μs |   0.78 |    0.00 |    2 | 0.0610 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    44.887 μs |  0.2397 μs |  0.3588 μs |    44.929 μs |   4.41 |    0.04 |   10 | 0.2441 |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |    11.457 μs |  0.0270 μs |  0.0396 μs |    11.456 μs |   1.12 |    0.01 |    4 | 0.0610 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    25.701 μs |  0.0614 μs |  0.0919 μs |    25.702 μs |   2.52 |    0.02 |    8 | 0.1221 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    44.401 μs |  0.0390 μs |  0.0559 μs |    44.405 μs |   4.36 |    0.02 |   10 | 0.2441 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    18.151 μs |  0.1238 μs |  0.1735 μs |    18.031 μs |   1.78 |    0.02 |    7 | 0.1221 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,376.577 μs | 13.7603 μs | 20.5958 μs | 3,375.510 μs | 331.39 |    2.56 |   11 |      - | 109.42 KB |       17.12 |
 'Lambda Include'                     | 10            |     6.532 μs |  0.0363 μs |  0.0520 μs |     6.559 μs |   0.64 |    0.01 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     6.514 μs |  0.0337 μs |  0.0504 μs |     6.522 μs |   0.64 |    0.01 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    14.820 μs |  0.1037 μs |  0.1552 μs |    14.818 μs |   1.45 |    0.02 |    5 | 0.0916 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    16.107 μs |  0.1678 μs |  0.2512 μs |    16.146 μs |   1.58 |    0.03 |    6 | 0.0916 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    39.989 μs |  0.2160 μs |  0.3233 μs |    40.025 μs |   3.92 |    0.04 |    9 | 0.2441 |  19.98 KB |        3.13 |

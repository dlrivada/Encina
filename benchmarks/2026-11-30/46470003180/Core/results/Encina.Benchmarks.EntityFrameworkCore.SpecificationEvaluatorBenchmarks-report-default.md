
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.51GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.09 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |     **9.973 μs** |   **0.5381 μs** | **0.0295 μs** |   **1.00** |    **0.00** |    **3** | **0.0763** |   **6.45 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     8.136 μs |   0.2289 μs | 0.0125 μs |   0.82 |    0.00 |    2 | 0.0610 |   5.26 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    11.401 μs |   0.6077 μs | 0.0333 μs |   1.14 |    0.00 |    3 | 0.0610 |   6.14 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    11.512 μs |   2.1493 μs | 0.1178 μs |   1.15 |    0.01 |    3 | 0.0610 |   6.14 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    26.294 μs |   1.1212 μs | 0.0615 μs |   2.64 |    0.01 |    5 | 0.1221 |  11.55 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    49.850 μs |   6.0432 μs | 0.3313 μs |   5.00 |    0.03 |    6 | 0.2441 |  20.91 KB |        3.24 |
 'Keyset pagination'                  | 2             |    17.873 μs |   0.4256 μs | 0.0233 μs |   1.79 |    0.01 |    4 | 0.1221 |  10.43 KB |        1.62 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,198.315 μs | 105.4583 μs | 5.7805 μs | 320.68 |    0.96 |    7 |      - | 109.36 KB |       16.97 |
 'Lambda Include'                     | 2             |     6.200 μs |   0.2126 μs | 0.0117 μs |   0.62 |    0.00 |    1 | 0.0458 |   4.26 KB |        0.66 |
 'String Include'                     | 2             |     6.217 μs |   0.0475 μs | 0.0026 μs |   0.62 |    0.00 |    1 | 0.0458 |   4.26 KB |        0.66 |
 'Multi-column ordering'              | 2             |    14.771 μs |   0.5318 μs | 0.0291 μs |   1.48 |    0.00 |    4 | 0.1068 |   8.77 KB |        1.36 |
 'Offset pagination (Skip/Take)'      | 2             |    15.597 μs |   0.8481 μs | 0.0465 μs |   1.56 |    0.01 |    4 | 0.0916 |   9.36 KB |        1.45 |
 'Full specification (all features)'  | 2             |    41.986 μs |   3.0385 μs | 0.1666 μs |   4.21 |    0.02 |    6 | 0.1831 |  19.88 KB |        3.08 |
                                      |               |              |             |           |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **10.043 μs** |   **0.8107 μs** | **0.0444 μs** |   **1.00** |    **0.00** |    **3** | **0.0763** |   **6.45 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     8.361 μs |   0.6354 μs | 0.0348 μs |   0.83 |    0.00 |    2 | 0.0610 |   5.26 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    49.522 μs |   5.7561 μs | 0.3155 μs |   4.93 |    0.03 |    6 | 0.2441 |  20.91 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |    11.598 μs |   0.4745 μs | 0.0260 μs |   1.15 |    0.00 |    3 | 0.0610 |   6.14 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    26.434 μs |   1.3872 μs | 0.0760 μs |   2.63 |    0.01 |    5 | 0.1221 |   11.7 KB |        1.82 |
 'Ten criteria (AND)'                 | 10            |    49.722 μs |   0.6477 μs | 0.0355 μs |   4.95 |    0.02 |    6 | 0.2441 |  21.06 KB |        3.27 |
 'Keyset pagination'                  | 10            |    17.903 μs |   0.8252 μs | 0.0452 μs |   1.78 |    0.01 |    4 | 0.1221 |  10.43 KB |        1.62 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,198.590 μs | 128.2527 μs | 7.0300 μs | 318.51 |    1.36 |    7 |      - | 109.48 KB |       16.99 |
 'Lambda Include'                     | 10            |     6.288 μs |   0.2699 μs | 0.0148 μs |   0.63 |    0.00 |    1 | 0.0458 |   4.26 KB |        0.66 |
 'String Include'                     | 10            |     6.187 μs |   0.3689 μs | 0.0202 μs |   0.62 |    0.00 |    1 | 0.0458 |   4.26 KB |        0.66 |
 'Multi-column ordering'              | 10            |    14.584 μs |   0.4886 μs | 0.0268 μs |   1.45 |    0.01 |    4 | 0.1068 |   8.77 KB |        1.36 |
 'Offset pagination (Skip/Take)'      | 10            |    15.490 μs |   2.1261 μs | 0.1165 μs |   1.54 |    0.01 |    4 | 0.0916 |   9.36 KB |        1.45 |
 'Full specification (all features)'  | 10            |    42.180 μs |   1.9269 μs | 0.1056 μs |   4.20 |    0.02 |    6 | 0.1831 |  19.88 KB |        3.08 |

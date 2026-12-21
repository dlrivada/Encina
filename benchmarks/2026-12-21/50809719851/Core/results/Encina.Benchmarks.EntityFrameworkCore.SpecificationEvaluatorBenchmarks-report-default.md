
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.9 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error         | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|--------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **11.405 μs** |     **1.9383 μs** |  **0.1062 μs** |   **1.00** |    **0.00** |    **3** | **0.3967** |   **6.67 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     9.234 μs |     0.7239 μs |  0.0397 μs |   0.81 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.78 |
 'Complex predicates (parameterized)' | 2             |    13.337 μs |     4.7816 μs |  0.2621 μs |   1.17 |    0.02 |    3 | 0.3662 |   6.08 KB |        0.91 |
 'Two criteria (AND)'                 | 2             |    12.917 μs |     0.9060 μs |  0.0497 μs |   1.13 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.91 |
 'Five criteria (AND)'                | 2             |    28.537 μs |     2.4013 μs |  0.1316 μs |   2.50 |    0.02 |    4 | 0.6714 |  11.45 KB |        1.72 |
 'Ten criteria (AND)'                 | 2             |    54.321 μs |    17.1114 μs |  0.9379 μs |   4.76 |    0.08 |    6 | 1.2207 |  20.88 KB |        3.13 |
 'Keyset pagination'                  | 2             |    19.429 μs |     0.6381 μs |  0.0350 μs |   1.70 |    0.01 |    3 | 0.6104 |  10.31 KB |        1.55 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,512.765 μs | 1,182.8661 μs | 64.8369 μs | 308.02 |    5.52 |    7 | 3.9063 | 109.27 KB |       16.38 |
 'Lambda Include'                     | 2             |     7.119 μs |     2.5761 μs |  0.1412 μs |   0.62 |    0.01 |    1 | 0.2518 |   4.21 KB |        0.63 |
 'String Include'                     | 2             |     7.040 μs |     0.4928 μs |  0.0270 μs |   0.62 |    0.01 |    1 | 0.2518 |   4.21 KB |        0.63 |
 'Multi-column ordering'              | 2             |    15.315 μs |     0.6618 μs |  0.0363 μs |   1.34 |    0.01 |    3 | 0.5188 |   8.66 KB |        1.30 |
 'Offset pagination (Skip/Take)'      | 2             |    16.554 μs |     2.5715 μs |  0.1410 μs |   1.45 |    0.02 |    3 | 0.5493 |   9.26 KB |        1.39 |
 'Full specification (all features)'  | 2             |    44.362 μs |     1.1142 μs |  0.0611 μs |   3.89 |    0.03 |    5 | 1.1597 |  19.68 KB |        2.95 |
                                      |               |              |               |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **11.103 μs** |     **0.8336 μs** |  **0.0457 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     8.763 μs |     0.6811 μs |  0.0373 μs |   0.79 |    0.00 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    54.823 μs |     4.0446 μs |  0.2217 μs |   4.94 |    0.02 |    8 | 1.2207 |  20.87 KB |        3.27 |
 'Two criteria (AND)'                 | 10            |    12.889 μs |     3.5602 μs |  0.1951 μs |   1.16 |    0.02 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    29.738 μs |     2.3206 μs |  0.1272 μs |   2.68 |    0.01 |    6 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    53.460 μs |     7.4660 μs |  0.4092 μs |   4.81 |    0.04 |    8 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    19.839 μs |     0.8256 μs |  0.0453 μs |   1.79 |    0.01 |    5 | 0.6104 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,501.127 μs |   115.6271 μs |  6.3379 μs | 315.33 |    1.23 |    9 | 3.9063 | 109.11 KB |       17.07 |
 'Lambda Include'                     | 10            |     7.127 μs |     2.6680 μs |  0.1462 μs |   0.64 |    0.01 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     7.170 μs |     0.5954 μs |  0.0326 μs |   0.65 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    15.734 μs |     0.3069 μs |  0.0168 μs |   1.42 |    0.01 |    4 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    16.464 μs |     0.9167 μs |  0.0502 μs |   1.48 |    0.01 |    4 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    44.206 μs |     5.2496 μs |  0.2877 μs |   3.98 |    0.03 |    7 | 1.1597 |  19.68 KB |        3.08 |

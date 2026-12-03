
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.36 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error         | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|--------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **11.341 μs** |     **0.7000 μs** |  **0.0384 μs** |   **1.00** |    **0.00** |    **3** | **0.3967** |   **6.69 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     8.844 μs |     3.1532 μs |  0.1728 μs |   0.78 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.78 |
 'Complex predicates (parameterized)' | 2             |    13.086 μs |     0.7207 μs |  0.0395 μs |   1.15 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.91 |
 'Two criteria (AND)'                 | 2             |    12.700 μs |     0.6301 μs |  0.0345 μs |   1.12 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.91 |
 'Five criteria (AND)'                | 2             |    29.214 μs |     5.9681 μs |  0.3271 μs |   2.58 |    0.03 |    4 | 0.6714 |  11.45 KB |        1.71 |
 'Ten criteria (AND)'                 | 2             |    54.791 μs |    12.1857 μs |  0.6679 μs |   4.83 |    0.05 |    6 | 1.2207 |  20.72 KB |        3.10 |
 'Keyset pagination'                  | 2             |    19.501 μs |     1.1679 μs |  0.0640 μs |   1.72 |    0.01 |    3 | 0.6104 |  10.31 KB |        1.54 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,410.714 μs |   186.5287 μs | 10.2243 μs | 300.74 |    1.18 |    7 | 3.9063 | 108.92 KB |       16.29 |
 'Lambda Include'                     | 2             |     6.981 μs |     0.6202 μs |  0.0340 μs |   0.62 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.63 |
 'String Include'                     | 2             |     7.056 μs |     0.4728 μs |  0.0259 μs |   0.62 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.63 |
 'Multi-column ordering'              | 2             |    15.475 μs |     0.7605 μs |  0.0417 μs |   1.36 |    0.01 |    3 | 0.5188 |   8.66 KB |        1.29 |
 'Offset pagination (Skip/Take)'      | 2             |    16.462 μs |     3.3632 μs |  0.1843 μs |   1.45 |    0.01 |    3 | 0.5493 |   9.26 KB |        1.38 |
 'Full specification (all features)'  | 2             |    44.714 μs |    10.1262 μs |  0.5551 μs |   3.94 |    0.04 |    5 | 1.1597 |  19.83 KB |        2.96 |
                                      |               |              |               |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **10.974 μs** |     **0.5072 μs** |  **0.0278 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     8.889 μs |     1.2968 μs |  0.0711 μs |   0.81 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    54.635 μs |     1.8861 μs |  0.1034 μs |   4.98 |    0.01 |    6 | 1.2207 |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |    12.804 μs |     5.2808 μs |  0.2895 μs |   1.17 |    0.02 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    28.659 μs |     1.6995 μs |  0.0932 μs |   2.61 |    0.01 |    5 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    53.137 μs |     3.7006 μs |  0.2028 μs |   4.84 |    0.02 |    6 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    19.352 μs |     1.7239 μs |  0.0945 μs |   1.76 |    0.01 |    4 | 0.6104 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,451.579 μs | 1,281.6776 μs | 70.2531 μs | 314.51 |    5.59 |    7 | 3.9063 | 109.35 KB |       17.11 |
 'Lambda Include'                     | 10            |     6.978 μs |     0.1967 μs |  0.0108 μs |   0.64 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     6.903 μs |     0.4962 μs |  0.0272 μs |   0.63 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    15.447 μs |     0.1480 μs |  0.0081 μs |   1.41 |    0.00 |    4 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    16.234 μs |     0.8875 μs |  0.0486 μs |   1.48 |    0.01 |    4 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    44.360 μs |     1.7808 μs |  0.0976 μs |   4.04 |    0.01 |    6 | 1.1597 |  19.84 KB |        3.10 |

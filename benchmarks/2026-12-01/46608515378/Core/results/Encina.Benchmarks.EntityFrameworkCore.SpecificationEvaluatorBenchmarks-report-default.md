
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.43 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **11.436 μs** |   **0.5661 μs** |  **0.0310 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.45 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     9.228 μs |   0.1104 μs |  0.0061 μs |   0.81 |    0.00 |    2 | 0.3204 |   5.26 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    13.368 μs |   0.5128 μs |  0.0281 μs |   1.17 |    0.00 |    3 | 0.3662 |   6.14 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    13.214 μs |   0.5934 μs |  0.0325 μs |   1.16 |    0.00 |    3 | 0.3662 |   6.14 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    30.235 μs |   3.7790 μs |  0.2071 μs |   2.64 |    0.02 |    6 | 0.7019 |  11.55 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    56.072 μs |   2.4489 μs |  0.1342 μs |   4.90 |    0.02 |    8 | 1.2817 |  21.07 KB |        3.27 |
 'Keyset pagination'                  | 2             |    20.786 μs |   0.3994 μs |  0.0219 μs |   1.82 |    0.00 |    5 | 0.6104 |  10.43 KB |        1.62 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,275.668 μs | 693.7324 μs | 38.0258 μs | 286.44 |    2.96 |    9 | 3.9063 | 109.58 KB |       17.00 |
 'Lambda Include'                     | 2             |     7.198 μs |   0.3095 μs |  0.0170 μs |   0.63 |    0.00 |    1 | 0.2594 |   4.26 KB |        0.66 |
 'String Include'                     | 2             |     7.286 μs |   0.4338 μs |  0.0238 μs |   0.64 |    0.00 |    1 | 0.2594 |   4.26 KB |        0.66 |
 'Multi-column ordering'              | 2             |    16.419 μs |   3.2907 μs |  0.1804 μs |   1.44 |    0.01 |    4 | 0.5188 |   8.77 KB |        1.36 |
 'Offset pagination (Skip/Take)'      | 2             |    17.216 μs |   0.6003 μs |  0.0329 μs |   1.51 |    0.00 |    4 | 0.5493 |   9.36 KB |        1.45 |
 'Full specification (all features)'  | 2             |    46.350 μs |   5.4018 μs |  0.2961 μs |   4.05 |    0.02 |    7 | 1.1597 |  19.88 KB |        3.08 |
                                      |               |              |             |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **11.215 μs** |   **1.3220 μs** |  **0.0725 μs** |   **1.00** |    **0.00** |    **2** | **0.3815** |   **6.45 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     9.384 μs |   0.5867 μs |  0.0322 μs |   0.84 |    0.01 |    2 | 0.3204 |   5.26 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    55.233 μs |   1.2860 μs |  0.0705 μs |   4.92 |    0.03 |    6 | 1.2207 |  20.91 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |    13.166 μs |   0.5702 μs |  0.0313 μs |   1.17 |    0.01 |    2 | 0.3662 |   6.14 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    29.930 μs |   0.2384 μs |  0.0131 μs |   2.67 |    0.01 |    5 | 0.7019 |  11.55 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    55.772 μs |   5.0260 μs |  0.2755 μs |   4.97 |    0.04 |    6 | 1.2207 |  20.91 KB |        3.24 |
 'Keyset pagination'                  | 10            |    20.912 μs |   1.0581 μs |  0.0580 μs |   1.86 |    0.01 |    4 | 0.6104 |  10.43 KB |        1.62 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,233.388 μs | 262.7990 μs | 14.4049 μs | 288.31 |    1.96 |    7 | 3.9063 | 110.26 KB |       17.11 |
 'Lambda Include'                     | 10            |     7.411 μs |   4.8969 μs |  0.2684 μs |   0.66 |    0.02 |    1 | 0.2594 |   4.26 KB |        0.66 |
 'String Include'                     | 10            |     7.235 μs |   0.8556 μs |  0.0469 μs |   0.65 |    0.01 |    1 | 0.2594 |   4.26 KB |        0.66 |
 'Multi-column ordering'              | 10            |    16.800 μs |   2.7106 μs |  0.1486 μs |   1.50 |    0.01 |    3 | 0.5493 |   9.09 KB |        1.41 |
 'Offset pagination (Skip/Take)'      | 10            |    16.934 μs |   1.5873 μs |  0.0870 μs |   1.51 |    0.01 |    3 | 0.5493 |   9.36 KB |        1.45 |
 'Full specification (all features)'  | 10            |    46.112 μs |   6.2613 μs |  0.3432 μs |   4.11 |    0.04 |    6 | 1.1597 |  19.88 KB |        3.08 |

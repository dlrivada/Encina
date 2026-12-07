
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.29GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.06 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **10.445 μs** |   **0.2432 μs** | **0.0133 μs** |   **1.00** |    **0.00** |    **3** | **0.0763** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     8.209 μs |   0.2279 μs | 0.0125 μs |   0.79 |    0.00 |    2 | 0.0610 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    11.697 μs |   0.6076 μs | 0.0333 μs |   1.12 |    0.00 |    3 | 0.0610 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    11.756 μs |   0.0499 μs | 0.0027 μs |   1.13 |    0.00 |    3 | 0.0610 |   6.23 KB |        0.97 |
 'Five criteria (AND)'                | 2             |    27.194 μs |   1.2995 μs | 0.0712 μs |   2.60 |    0.01 |    5 | 0.1221 |   11.6 KB |        1.82 |
 'Ten criteria (AND)'                 | 2             |    45.556 μs |   2.2575 μs | 0.1237 μs |   4.36 |    0.01 |    6 | 0.2441 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 2             |    18.310 μs |   1.3089 μs | 0.0717 μs |   1.75 |    0.01 |    4 | 0.1221 |  10.61 KB |        1.66 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,408.466 μs | 164.2245 μs | 9.0017 μs | 326.31 |    0.83 |    7 |      - | 108.49 KB |       16.98 |
 'Lambda Include'                     | 2             |     6.684 μs |   0.5064 μs | 0.0278 μs |   0.64 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     6.712 μs |   0.5644 μs | 0.0309 μs |   0.64 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    14.761 μs |   0.2608 μs | 0.0143 μs |   1.41 |    0.00 |    4 | 0.0916 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    15.874 μs |   1.8695 μs | 0.1025 μs |   1.52 |    0.01 |    4 | 0.0916 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    40.469 μs |   0.5035 μs | 0.0276 μs |   3.87 |    0.00 |    6 | 0.1831 |  19.68 KB |        3.08 |
                                      |               |              |             |           |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **10.338 μs** |   **0.8379 μs** | **0.0459 μs** |   **1.00** |    **0.00** |    **3** | **0.0763** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     8.248 μs |   0.1481 μs | 0.0081 μs |   0.80 |    0.00 |    2 | 0.0610 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    47.078 μs |   2.2565 μs | 0.1237 μs |   4.55 |    0.02 |    6 | 0.2441 |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |    11.588 μs |   0.5860 μs | 0.0321 μs |   1.12 |    0.01 |    3 | 0.0610 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    26.700 μs |   0.9227 μs | 0.0506 μs |   2.58 |    0.01 |    5 | 0.1221 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    46.231 μs |   0.7661 μs | 0.0420 μs |   4.47 |    0.02 |    6 | 0.2441 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    18.055 μs |   0.5167 μs | 0.0283 μs |   1.75 |    0.01 |    4 | 0.1221 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,409.643 μs | 142.1032 μs | 7.7892 μs | 329.83 |    1.43 |    7 |      - | 109.06 KB |       17.06 |
 'Lambda Include'                     | 10            |     6.804 μs |   0.7393 μs | 0.0405 μs |   0.66 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     6.564 μs |   0.0157 μs | 0.0009 μs |   0.63 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    14.874 μs |   0.3108 μs | 0.0170 μs |   1.44 |    0.01 |    4 | 0.0916 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    16.386 μs |   0.7357 μs | 0.0403 μs |   1.59 |    0.01 |    4 | 0.0916 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    39.479 μs |   2.0236 μs | 0.1109 μs |   3.82 |    0.02 |    6 | 0.1831 |  19.68 KB |        3.08 |

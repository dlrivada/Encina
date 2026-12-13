
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.19 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

 Method                               | CriteriaCount | Mean         | Error      | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|-----------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **13.054 μs** |  **0.1247 μs** |  **0.1866 μs** |   **1.00** |    **0.00** |    **3** | **0.0763** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |    10.347 μs |  0.0605 μs |  0.0868 μs |   0.79 |    0.01 |    2 | 0.0610 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    15.066 μs |  0.1403 μs |  0.2057 μs |   1.15 |    0.02 |    4 | 0.0610 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    14.923 μs |  0.1424 μs |  0.2088 μs |   1.14 |    0.02 |    4 | 0.0610 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    33.572 μs |  0.4378 μs |  0.6417 μs |   2.57 |    0.06 |    8 | 0.1221 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    60.856 μs |  0.8030 μs |  1.2019 μs |   4.66 |    0.11 |   10 | 0.2441 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 2             |    24.029 μs |  0.2112 μs |  0.3029 μs |   1.84 |    0.03 |    7 | 0.1221 |  10.61 KB |        1.66 |
 'Keyset pagination (fresh cursor)'   | 2             | 4,437.440 μs | 46.8404 μs | 70.1084 μs | 340.00 |    7.09 |   11 |      - | 108.85 KB |       17.03 |
 'Lambda Include'                     | 2             |     8.388 μs |  0.0804 μs |  0.1179 μs |   0.64 |    0.01 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     8.384 μs |  0.0551 μs |  0.0808 μs |   0.64 |    0.01 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    19.136 μs |  0.1432 μs |  0.2143 μs |   1.47 |    0.03 |    5 | 0.0916 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    19.848 μs |  0.1794 μs |  0.2684 μs |   1.52 |    0.03 |    6 | 0.0916 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    50.423 μs |  0.4440 μs |  0.6508 μs |   3.86 |    0.07 |    9 | 0.1831 |  19.68 KB |        3.08 |
                                      |               |              |            |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **12.457 μs** |  **0.1509 μs** |  **0.2259 μs** |   **1.00** |    **0.00** |    **3** | **0.0763** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     9.874 μs |  0.0766 μs |  0.1146 μs |   0.79 |    0.02 |    2 | 0.0610 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    59.488 μs |  0.5417 μs |  0.7940 μs |   4.78 |    0.11 |   10 | 0.2441 |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |    14.657 μs |  0.2428 μs |  0.3559 μs |   1.18 |    0.04 |    4 | 0.0610 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    32.757 μs |  0.4696 μs |  0.7028 μs |   2.63 |    0.07 |    8 | 0.1221 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    58.703 μs |  0.7239 μs |  1.0835 μs |   4.71 |    0.12 |   10 | 0.2441 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    23.505 μs |  0.2134 μs |  0.3129 μs |   1.89 |    0.04 |    7 | 0.1221 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 4,375.601 μs | 30.4391 μs | 45.5598 μs | 351.36 |    7.21 |   11 |      - | 109.79 KB |       17.18 |
 'Lambda Include'                     | 10            |     8.326 μs |  0.0629 μs |  0.0941 μs |   0.67 |    0.01 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     8.180 μs |  0.0700 μs |  0.1047 μs |   0.66 |    0.01 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    18.481 μs |  0.1476 μs |  0.2210 μs |   1.48 |    0.03 |    5 | 0.0916 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    19.836 μs |  0.1879 μs |  0.2695 μs |   1.59 |    0.04 |    6 | 0.0916 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    51.644 μs |  0.4742 μs |  0.6950 μs |   4.15 |    0.09 |    9 | 0.2441 |  20.05 KB |        3.14 |

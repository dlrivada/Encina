
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.20GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.28 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **13.276 μs** |   **1.5126 μs** |  **0.0829 μs** |   **1.00** |    **0.00** |    **3** | **0.0763** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |    10.128 μs |   1.6261 μs |  0.0891 μs |   0.76 |    0.01 |    2 | 0.0610 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    15.376 μs |   1.3717 μs |  0.0752 μs |   1.16 |    0.01 |    3 | 0.0610 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    14.950 μs |   1.3666 μs |  0.0749 μs |   1.13 |    0.01 |    3 | 0.0610 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    34.732 μs |   8.3300 μs |  0.4566 μs |   2.62 |    0.03 |    5 | 0.1221 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    58.388 μs |  18.6129 μs |  1.0202 μs |   4.40 |    0.07 |    6 | 0.2441 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 2             |    22.901 μs |  12.8411 μs |  0.7039 μs |   1.73 |    0.05 |    4 | 0.1221 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 2             | 4,261.867 μs | 736.3208 μs | 40.3602 μs | 321.03 |    3.16 |    7 |      - | 109.15 KB |       17.08 |
 'Lambda Include'                     | 2             |     8.307 μs |   1.0801 μs |  0.0592 μs |   0.63 |    0.01 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     8.236 μs |   0.5206 μs |  0.0285 μs |   0.62 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    19.017 μs |   2.9713 μs |  0.1629 μs |   1.43 |    0.01 |    4 | 0.0916 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    20.146 μs |   2.1964 μs |  0.1204 μs |   1.52 |    0.01 |    4 | 0.0916 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    51.171 μs |   1.6434 μs |  0.0901 μs |   3.85 |    0.02 |    6 | 0.1831 |  19.83 KB |        3.10 |
                                      |               |              |             |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **13.505 μs** |   **1.8523 μs** |  **0.1015 μs** |   **1.00** |    **0.00** |    **3** | **0.0763** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |    10.231 μs |   4.8802 μs |  0.2675 μs |   0.76 |    0.02 |    2 | 0.0610 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    60.734 μs |  27.2938 μs |  1.4961 μs |   4.50 |    0.10 |    6 | 0.2441 |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |    14.651 μs |   1.0211 μs |  0.0560 μs |   1.08 |    0.01 |    3 | 0.0610 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    34.599 μs |   9.3675 μs |  0.5135 μs |   2.56 |    0.04 |    5 | 0.1221 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    58.827 μs |  10.5838 μs |  0.5801 μs |   4.36 |    0.05 |    6 | 0.2441 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    22.506 μs |   0.9602 μs |  0.0526 μs |   1.67 |    0.01 |    4 | 0.1221 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 4,101.353 μs | 456.6094 μs | 25.0283 μs | 303.71 |    2.54 |    7 |      - | 108.57 KB |       16.99 |
 'Lambda Include'                     | 10            |     8.215 μs |   2.0935 μs |  0.1148 μs |   0.61 |    0.01 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     8.038 μs |   0.2743 μs |  0.0150 μs |   0.60 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    18.634 μs |   1.1001 μs |  0.0603 μs |   1.38 |    0.01 |    4 | 0.0916 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    19.435 μs |   2.7530 μs |  0.1509 μs |   1.44 |    0.01 |    4 | 0.0916 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    49.713 μs |   4.8175 μs |  0.2641 μs |   3.68 |    0.03 |    6 | 0.1831 |  19.68 KB |        3.08 |


BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.20GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.44 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **12.986 μs** |   **3.4840 μs** |  **0.1910 μs** |   **1.00** |    **0.00** |    **3** | **0.0763** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |    10.276 μs |   2.1233 μs |  0.1164 μs |   0.79 |    0.01 |    2 | 0.0610 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    14.640 μs |   0.8687 μs |  0.0476 μs |   1.13 |    0.01 |    3 | 0.0610 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    14.525 μs |   1.0503 μs |  0.0576 μs |   1.12 |    0.01 |    3 | 0.0610 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    32.701 μs |   6.0076 μs |  0.3293 μs |   2.52 |    0.04 |    5 | 0.1221 |  11.59 KB |        1.81 |
 'Ten criteria (AND)'                 | 2             |    61.555 μs |   6.5137 μs |  0.3570 μs |   4.74 |    0.07 |    6 | 0.2441 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 2             |    23.377 μs |   2.5994 μs |  0.1425 μs |   1.80 |    0.02 |    4 | 0.1221 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 2             | 4,417.161 μs | 963.1385 μs | 52.7929 μs | 340.20 |    5.59 |    7 |      - | 109.38 KB |       17.12 |
 'Lambda Include'                     | 2             |     8.159 μs |   0.3821 μs |  0.0209 μs |   0.63 |    0.01 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     8.394 μs |   0.5027 μs |  0.0276 μs |   0.65 |    0.01 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    18.881 μs |   1.2113 μs |  0.0664 μs |   1.45 |    0.02 |    4 | 0.0916 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    20.544 μs |   5.8151 μs |  0.3187 μs |   1.58 |    0.03 |    4 | 0.0916 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    52.110 μs |   5.2326 μs |  0.2868 μs |   4.01 |    0.05 |    6 | 0.1831 |  19.83 KB |        3.10 |
                                      |               |              |             |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **12.918 μs** |   **8.1092 μs** |  **0.4445 μs** |   **1.00** |    **0.00** |    **2** | **0.0763** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |    10.232 μs |   0.4335 μs |  0.0238 μs |   0.79 |    0.02 |    1 | 0.0610 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    59.334 μs |   4.6755 μs |  0.2563 μs |   4.60 |    0.14 |    5 | 0.2441 |  20.88 KB |        3.27 |
 'Two criteria (AND)'                 | 10            |    14.815 μs |   0.5618 μs |  0.0308 μs |   1.15 |    0.03 |    2 | 0.0610 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    33.446 μs |   7.9583 μs |  0.4362 μs |   2.59 |    0.08 |    4 | 0.1221 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    60.409 μs |   3.8079 μs |  0.2087 μs |   4.68 |    0.14 |    5 | 0.2441 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    23.438 μs |   0.3714 μs |  0.0204 μs |   1.82 |    0.05 |    3 | 0.1221 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 4,339.933 μs | 363.1880 μs | 19.9076 μs | 336.23 |    9.92 |    6 |      - | 108.89 KB |       17.04 |
 'Lambda Include'                     | 10            |     8.271 μs |   1.0762 μs |  0.0590 μs |   0.64 |    0.02 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     8.547 μs |   1.6505 μs |  0.0905 μs |   0.66 |    0.02 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    18.816 μs |   2.9200 μs |  0.1601 μs |   1.46 |    0.04 |    3 | 0.0916 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    19.973 μs |   2.0923 μs |  0.1147 μs |   1.55 |    0.05 |    3 | 0.0916 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    52.360 μs |  15.2249 μs |  0.8345 μs |   4.06 |    0.13 |    5 | 0.1831 |  19.68 KB |        3.08 |

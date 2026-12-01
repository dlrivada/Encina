
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.36 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **10.856 μs** |   **1.7046 μs** |  **0.0934 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     8.898 μs |   2.6813 μs |  0.1470 μs |   0.82 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    13.000 μs |   4.8765 μs |  0.2673 μs |   1.20 |    0.02 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    12.977 μs |   4.4919 μs |  0.2462 μs |   1.20 |    0.02 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    28.656 μs |   2.4310 μs |  0.1332 μs |   2.64 |    0.02 |    5 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    53.878 μs |   4.0958 μs |  0.2245 μs |   4.96 |    0.04 |    7 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 2             |    19.798 μs |   7.1934 μs |  0.3943 μs |   1.82 |    0.03 |    4 | 0.6104 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,402.542 μs | 229.3770 μs | 12.5729 μs | 313.45 |    2.53 |    8 | 3.9063 |  109.4 KB |       17.12 |
 'Lambda Include'                     | 2             |     6.865 μs |   0.9119 μs |  0.0500 μs |   0.63 |    0.01 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     6.892 μs |   0.3285 μs |  0.0180 μs |   0.63 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    15.382 μs |   0.5506 μs |  0.0302 μs |   1.42 |    0.01 |    3 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    16.342 μs |   2.1091 μs |  0.1156 μs |   1.51 |    0.01 |    3 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    43.574 μs |   0.9805 μs |  0.0537 μs |   4.01 |    0.03 |    6 | 1.1597 |  19.68 KB |        3.08 |
                                      |               |              |             |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **10.805 μs** |   **0.4493 μs** |  **0.0246 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     8.999 μs |   0.7213 μs |  0.0395 μs |   0.83 |    0.00 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    54.575 μs |  28.0184 μs |  1.5358 μs |   5.05 |    0.12 |    6 | 1.2207 |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |    12.922 μs |   0.5514 μs |  0.0302 μs |   1.20 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    28.693 μs |   1.1116 μs |  0.0609 μs |   2.66 |    0.01 |    4 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    53.867 μs |   2.6485 μs |  0.1452 μs |   4.99 |    0.02 |    6 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    19.586 μs |   0.6336 μs |  0.0347 μs |   1.81 |    0.00 |    3 | 0.6104 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,413.522 μs | 232.6195 μs | 12.7507 μs | 315.91 |    1.20 |    7 | 3.9063 | 109.14 KB |       17.08 |
 'Lambda Include'                     | 10            |     6.972 μs |   0.2352 μs |  0.0129 μs |   0.65 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     6.962 μs |   0.6123 μs |  0.0336 μs |   0.64 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    15.254 μs |   1.3277 μs |  0.0728 μs |   1.41 |    0.01 |    3 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    16.434 μs |   3.6074 μs |  0.1977 μs |   1.52 |    0.02 |    3 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    44.743 μs |   4.7493 μs |  0.2603 μs |   4.14 |    0.02 |    5 | 1.2207 |  20.07 KB |        3.14 |

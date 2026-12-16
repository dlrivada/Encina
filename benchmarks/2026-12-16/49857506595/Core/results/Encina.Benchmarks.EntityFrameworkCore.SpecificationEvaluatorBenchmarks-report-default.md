
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.36GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.16 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **10.781 μs** |   **0.6720 μs** | **0.0368 μs** |   **1.00** |    **0.00** |    **3** | **0.0763** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     8.673 μs |   0.6138 μs | 0.0336 μs |   0.80 |    0.00 |    2 | 0.0610 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    12.438 μs |   2.0003 μs | 0.1096 μs |   1.15 |    0.01 |    3 | 0.0610 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    12.445 μs |   1.8828 μs | 0.1032 μs |   1.15 |    0.01 |    3 | 0.0610 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    27.996 μs |   3.1209 μs | 0.1711 μs |   2.60 |    0.02 |    5 | 0.1221 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    52.369 μs |   6.3554 μs | 0.3484 μs |   4.86 |    0.03 |    6 | 0.2441 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 2             |    19.495 μs |   1.5721 μs | 0.0862 μs |   1.81 |    0.01 |    4 | 0.1221 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,820.800 μs |  87.7536 μs | 4.8101 μs | 354.39 |    1.12 |    7 |      - | 109.81 KB |       17.18 |
 'Lambda Include'                     | 2             |     7.049 μs |   0.6137 μs | 0.0336 μs |   0.65 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     6.885 μs |   0.9394 μs | 0.0515 μs |   0.64 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    15.793 μs |   1.2555 μs | 0.0688 μs |   1.46 |    0.01 |    4 | 0.0916 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    17.090 μs |   3.0679 μs | 0.1682 μs |   1.59 |    0.01 |    4 | 0.0916 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    43.549 μs |   2.4107 μs | 0.1321 μs |   4.04 |    0.02 |    6 | 0.1831 |  19.68 KB |        3.08 |
                                      |               |              |             |           |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **10.806 μs** |   **1.1260 μs** | **0.0617 μs** |   **1.00** |    **0.00** |    **3** | **0.0763** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     8.676 μs |   0.1382 μs | 0.0076 μs |   0.80 |    0.00 |    2 | 0.0610 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    50.731 μs |   3.7239 μs | 0.2041 μs |   4.69 |    0.03 |    6 | 0.2441 |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |    12.494 μs |   0.7614 μs | 0.0417 μs |   1.16 |    0.01 |    3 | 0.0610 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    28.397 μs |   2.5994 μs | 0.1425 μs |   2.63 |    0.02 |    5 | 0.1221 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    50.784 μs |   5.9203 μs | 0.3245 μs |   4.70 |    0.03 |    6 | 0.2441 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    20.219 μs |   0.4319 μs | 0.0237 μs |   1.87 |    0.01 |    4 | 0.1221 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,765.229 μs | 148.5430 μs | 8.1421 μs | 348.46 |    1.84 |    7 |      - | 108.82 KB |       17.03 |
 'Lambda Include'                     | 10            |     6.996 μs |   0.4328 μs | 0.0237 μs |   0.65 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     6.973 μs |   0.9373 μs | 0.0514 μs |   0.65 |    0.01 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    16.250 μs |   3.2086 μs | 0.1759 μs |   1.50 |    0.02 |    4 | 0.0916 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    17.286 μs |   2.2896 μs | 0.1255 μs |   1.60 |    0.01 |    4 | 0.0916 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    43.535 μs |   4.9850 μs | 0.2732 μs |   4.03 |    0.03 |    6 | 0.1831 |  19.68 KB |        3.08 |

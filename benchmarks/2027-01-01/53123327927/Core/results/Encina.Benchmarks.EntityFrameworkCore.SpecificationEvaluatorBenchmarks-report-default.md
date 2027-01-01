
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.18 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **10.244 μs** |   **0.0771 μs** | **0.0042 μs** |   **1.00** |    **0.00** |    **3** | **0.0763** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     8.227 μs |   0.4346 μs | 0.0238 μs |   0.80 |    0.00 |    2 | 0.0610 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    11.556 μs |   0.6153 μs | 0.0337 μs |   1.13 |    0.00 |    3 | 0.0610 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    11.566 μs |   0.2171 μs | 0.0119 μs |   1.13 |    0.00 |    3 | 0.0610 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    25.051 μs |   0.6970 μs | 0.0382 μs |   2.45 |    0.00 |    5 | 0.1221 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    45.650 μs |   2.2007 μs | 0.1206 μs |   4.46 |    0.01 |    6 | 0.2441 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 2             |    18.222 μs |   1.6918 μs | 0.0927 μs |   1.78 |    0.01 |    4 | 0.1221 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,369.239 μs | 159.1941 μs | 8.7260 μs | 328.91 |    0.75 |    7 |      - | 109.76 KB |       17.17 |
 'Lambda Include'                     | 2             |     6.495 μs |   0.2705 μs | 0.0148 μs |   0.63 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     6.522 μs |   0.0986 μs | 0.0054 μs |   0.64 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    14.941 μs |   0.6785 μs | 0.0372 μs |   1.46 |    0.00 |    4 | 0.0916 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    16.057 μs |   1.5416 μs | 0.0845 μs |   1.57 |    0.01 |    4 | 0.0916 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    40.305 μs |   2.1999 μs | 0.1206 μs |   3.93 |    0.01 |    6 | 0.1831 |  19.68 KB |        3.08 |
                                      |               |              |             |           |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **10.088 μs** |   **0.7194 μs** | **0.0394 μs** |   **1.00** |    **0.00** |    **3** | **0.0763** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     7.991 μs |   0.2728 μs | 0.0150 μs |   0.79 |    0.00 |    2 | 0.0610 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    45.608 μs |   3.1758 μs | 0.1741 μs |   4.52 |    0.02 |    6 | 0.2441 |  20.87 KB |        3.27 |
 'Two criteria (AND)'                 | 10            |    11.587 μs |   0.2998 μs | 0.0164 μs |   1.15 |    0.00 |    3 | 0.0610 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    24.860 μs |   0.6142 μs | 0.0337 μs |   2.46 |    0.01 |    5 | 0.1221 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    44.861 μs |   3.7642 μs | 0.2063 μs |   4.45 |    0.02 |    6 | 0.2441 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    18.735 μs |   1.0002 μs | 0.0548 μs |   1.86 |    0.01 |    4 | 0.1221 |  10.63 KB |        1.66 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,379.262 μs | 177.6468 μs | 9.7374 μs | 334.98 |    1.41 |    7 |      - | 109.05 KB |       17.06 |
 'Lambda Include'                     | 10            |     6.611 μs |   0.2667 μs | 0.0146 μs |   0.66 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     6.555 μs |   0.1575 μs | 0.0086 μs |   0.65 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    14.627 μs |   0.1063 μs | 0.0058 μs |   1.45 |    0.00 |    4 | 0.0916 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    15.727 μs |   2.2634 μs | 0.1241 μs |   1.56 |    0.01 |    4 | 0.0916 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    39.568 μs |   1.1599 μs | 0.0636 μs |   3.92 |    0.01 |    6 | 0.1831 |  19.68 KB |        3.08 |

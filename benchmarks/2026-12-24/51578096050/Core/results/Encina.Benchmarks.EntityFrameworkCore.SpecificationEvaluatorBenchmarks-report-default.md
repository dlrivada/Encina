
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.47GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.8 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error         | StdDev      | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|--------------:|------------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **10.915 μs** |     **1.5123 μs** |   **0.0829 μs** |   **1.00** |    **0.00** |    **2** | **0.0763** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     8.406 μs |     1.5667 μs |   0.0859 μs |   0.77 |    0.01 |    1 | 0.0610 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    12.362 μs |     2.0707 μs |   0.1135 μs |   1.13 |    0.01 |    2 | 0.0610 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    12.088 μs |     0.7390 μs |   0.0405 μs |   1.11 |    0.01 |    2 | 0.0610 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    26.818 μs |    11.3121 μs |   0.6201 μs |   2.46 |    0.05 |    3 | 0.1221 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    49.328 μs |     0.5307 μs |   0.0291 μs |   4.52 |    0.03 |    4 | 0.2441 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 2             |    19.518 μs |     2.8533 μs |   0.1564 μs |   1.79 |    0.02 |    2 | 0.1221 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,736.264 μs | 3,322.8514 μs | 182.1367 μs | 342.32 |   14.63 |    5 |      - | 109.53 KB |       17.14 |
 'Lambda Include'                     | 2             |     6.999 μs |     3.6647 μs |   0.2009 μs |   0.64 |    0.02 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     6.848 μs |     0.6590 μs |   0.0361 μs |   0.63 |    0.01 |    1 | 0.0534 |   4.51 KB |        0.71 |
 'Multi-column ordering'              | 2             |    14.824 μs |     1.9439 μs |   0.1066 μs |   1.36 |    0.01 |    2 | 0.0916 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    16.274 μs |     4.3625 μs |   0.2391 μs |   1.49 |    0.02 |    2 | 0.0916 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    43.229 μs |    15.6428 μs |   0.8574 μs |   3.96 |    0.07 |    4 | 0.1831 |  19.68 KB |        3.08 |
                                      |               |              |               |             |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **10.651 μs** |     **1.0779 μs** |   **0.0591 μs** |   **1.00** |    **0.00** |    **2** | **0.0763** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     8.942 μs |     4.5842 μs |   0.2513 μs |   0.84 |    0.02 |    2 | 0.0610 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    47.048 μs |    10.2113 μs |   0.5597 μs |   4.42 |    0.05 |    5 | 0.2441 |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |    11.852 μs |     0.6683 μs |   0.0366 μs |   1.11 |    0.01 |    2 | 0.0610 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    27.527 μs |     4.9725 μs |   0.2726 μs |   2.58 |    0.03 |    4 | 0.1221 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    49.582 μs |     9.3188 μs |   0.5108 μs |   4.66 |    0.05 |    5 | 0.2441 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    19.886 μs |    13.9472 μs |   0.7645 μs |   1.87 |    0.06 |    3 | 0.1221 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,711.357 μs |   305.1268 μs |  16.7250 μs | 348.47 |    2.16 |    6 |      - | 109.42 KB |       17.12 |
 'Lambda Include'                     | 10            |     7.068 μs |     0.6041 μs |   0.0331 μs |   0.66 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     7.101 μs |     1.2414 μs |   0.0680 μs |   0.67 |    0.01 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    16.013 μs |     3.7719 μs |   0.2068 μs |   1.50 |    0.02 |    3 | 0.0916 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    17.129 μs |     8.8992 μs |   0.4878 μs |   1.61 |    0.04 |    3 | 0.0916 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    44.213 μs |    17.8934 μs |   0.9808 μs |   4.15 |    0.08 |    5 | 0.2441 |  19.98 KB |        3.13 |

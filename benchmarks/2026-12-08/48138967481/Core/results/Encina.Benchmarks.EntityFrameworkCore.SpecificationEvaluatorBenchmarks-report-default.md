
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.84 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **11.098 μs** |   **0.4660 μs** | **0.0255 μs** |   **1.00** |    **0.00** |    **3** | **0.0763** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     8.791 μs |   0.1681 μs | 0.0092 μs |   0.79 |    0.00 |    2 | 0.0610 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    12.642 μs |   0.2948 μs | 0.0162 μs |   1.14 |    0.00 |    3 | 0.0610 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    12.850 μs |   7.9961 μs | 0.4383 μs |   1.16 |    0.03 |    3 | 0.0610 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    28.181 μs |   0.9833 μs | 0.0539 μs |   2.54 |    0.01 |    5 | 0.1221 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    51.192 μs |   6.3030 μs | 0.3455 μs |   4.61 |    0.03 |    6 | 0.2441 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 2             |    20.278 μs |   1.4929 μs | 0.0818 μs |   1.83 |    0.01 |    4 | 0.1221 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,785.531 μs | 150.2592 μs | 8.2362 μs | 341.12 |    0.94 |    7 |      - | 110.18 KB |       17.24 |
 'Lambda Include'                     | 2             |     7.156 μs |   0.5590 μs | 0.0306 μs |   0.64 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     7.180 μs |   1.0535 μs | 0.0577 μs |   0.65 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    16.256 μs |   2.6748 μs | 0.1466 μs |   1.46 |    0.01 |    4 | 0.0916 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    17.395 μs |   1.4526 μs | 0.0796 μs |   1.57 |    0.01 |    4 | 0.0916 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    44.984 μs |   5.8130 μs | 0.3186 μs |   4.05 |    0.03 |    6 | 0.2441 |  19.98 KB |        3.13 |
                                      |               |              |             |           |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **11.224 μs** |   **1.1131 μs** | **0.0610 μs** |   **1.00** |    **0.00** |    **3** | **0.0763** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     8.920 μs |   1.4075 μs | 0.0772 μs |   0.79 |    0.01 |    2 | 0.0610 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    51.173 μs |   5.5880 μs | 0.3063 μs |   4.56 |    0.03 |    6 | 0.2441 |  20.88 KB |        3.27 |
 'Two criteria (AND)'                 | 10            |    13.168 μs |   5.8018 μs | 0.3180 μs |   1.17 |    0.03 |    3 | 0.0610 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    29.162 μs |   3.5195 μs | 0.1929 μs |   2.60 |    0.02 |    5 | 0.1221 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    51.300 μs |   2.9235 μs | 0.1602 μs |   4.57 |    0.02 |    6 | 0.2441 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    20.421 μs |   1.8088 μs | 0.0991 μs |   1.82 |    0.01 |    4 | 0.1221 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,830.588 μs | 166.2399 μs | 9.1122 μs | 341.28 |    1.75 |    7 |      - | 109.59 KB |       17.15 |
 'Lambda Include'                     | 10            |     7.226 μs |   0.7103 μs | 0.0389 μs |   0.64 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     7.265 μs |   0.1457 μs | 0.0080 μs |   0.65 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    16.659 μs |  12.7834 μs | 0.7007 μs |   1.48 |    0.05 |    4 | 0.0916 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    17.345 μs |   3.8281 μs | 0.2098 μs |   1.55 |    0.02 |    4 | 0.0916 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    44.827 μs |   1.1293 μs | 0.0619 μs |   3.99 |    0.02 |    6 | 0.1831 |  19.83 KB |        3.10 |

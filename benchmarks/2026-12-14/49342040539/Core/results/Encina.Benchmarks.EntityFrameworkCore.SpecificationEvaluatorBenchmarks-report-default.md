
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.2 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **11.030 μs** |   **0.0636 μs** |  **0.0035 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     8.996 μs |   0.6839 μs |  0.0375 μs |   0.82 |    0.00 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    13.024 μs |   0.1187 μs |  0.0065 μs |   1.18 |    0.00 |    3 | 0.3815 |   6.38 KB |        1.00 |
 'Two criteria (AND)'                 | 2             |    12.833 μs |   1.0746 μs |  0.0589 μs |   1.16 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    28.331 μs |   1.1611 μs |  0.0636 μs |   2.57 |    0.01 |    4 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    54.193 μs |   1.6596 μs |  0.0910 μs |   4.91 |    0.01 |    6 | 1.2817 |  21.03 KB |        3.29 |
 'Keyset pagination'                  | 2             |    19.807 μs |   3.0005 μs |  0.1645 μs |   1.80 |    0.01 |    3 | 0.6409 |  10.61 KB |        1.66 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,658.506 μs | 635.9320 μs | 34.8576 μs | 331.70 |    2.74 |    7 | 3.9063 | 108.93 KB |       17.04 |
 'Lambda Include'                     | 2             |     7.018 μs |   0.2635 μs |  0.0144 μs |   0.64 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     7.202 μs |   0.3347 μs |  0.0183 μs |   0.65 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    15.559 μs |   0.1077 μs |  0.0059 μs |   1.41 |    0.00 |    3 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    16.817 μs |   2.1455 μs |  0.1176 μs |   1.52 |    0.01 |    3 | 0.5798 |   9.55 KB |        1.50 |
 'Full specification (all features)'  | 2             |    44.956 μs |   2.7551 μs |  0.1510 μs |   4.08 |    0.01 |    5 | 1.1597 |  19.84 KB |        3.10 |
                                      |               |              |             |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **11.234 μs** |   **0.5267 μs** |  **0.0289 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     8.763 μs |   0.3292 μs |  0.0180 μs |   0.78 |    0.00 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    54.017 μs |   5.2406 μs |  0.2873 μs |   4.81 |    0.02 |    6 | 1.2207 |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |    12.991 μs |   1.0851 μs |  0.0595 μs |   1.16 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    28.711 μs |   1.2772 μs |  0.0700 μs |   2.56 |    0.01 |    4 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    54.424 μs |   4.8864 μs |  0.2678 μs |   4.84 |    0.02 |    6 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    19.586 μs |   0.4733 μs |  0.0259 μs |   1.74 |    0.00 |    3 | 0.6104 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,616.003 μs | 833.5935 μs | 45.6921 μs | 321.88 |    3.59 |    7 | 3.9063 |    109 KB |       17.06 |
 'Lambda Include'                     | 10            |     7.142 μs |   0.2116 μs |  0.0116 μs |   0.64 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     7.227 μs |   0.3875 μs |  0.0212 μs |   0.64 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    15.429 μs |   0.9457 μs |  0.0518 μs |   1.37 |    0.01 |    3 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    16.603 μs |   2.3436 μs |  0.1285 μs |   1.48 |    0.01 |    3 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    44.559 μs |   2.2623 μs |  0.1240 μs |   3.97 |    0.01 |    5 | 1.1597 |  19.68 KB |        3.08 |

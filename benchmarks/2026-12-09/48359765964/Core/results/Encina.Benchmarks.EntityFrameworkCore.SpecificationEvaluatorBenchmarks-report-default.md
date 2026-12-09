
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.93 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error         | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|--------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **11.514 μs** |     **4.2728 μs** |  **0.2342 μs** |   **1.00** |    **0.00** |    **3** | **0.3967** |    **6.5 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     8.949 μs |     0.2354 μs |  0.0129 μs |   0.78 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.80 |
 'Complex predicates (parameterized)' | 2             |    13.279 μs |     3.1015 μs |  0.1700 μs |   1.15 |    0.02 |    3 | 0.3662 |   6.08 KB |        0.94 |
 'Two criteria (AND)'                 | 2             |    13.262 μs |     1.7441 μs |  0.0956 μs |   1.15 |    0.02 |    3 | 0.3662 |   6.08 KB |        0.94 |
 'Five criteria (AND)'                | 2             |    29.168 μs |     3.9546 μs |  0.2168 μs |   2.53 |    0.05 |    5 | 0.6714 |  11.45 KB |        1.76 |
 'Ten criteria (AND)'                 | 2             |    54.027 μs |     2.0410 μs |  0.1119 μs |   4.69 |    0.08 |    6 | 1.2207 |  20.72 KB |        3.19 |
 'Keyset pagination'                  | 2             |    20.142 μs |     0.7288 μs |  0.0400 μs |   1.75 |    0.03 |    4 | 0.6104 |  10.31 KB |        1.59 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,634.530 μs | 1,353.9076 μs | 74.2122 μs | 315.74 |    7.89 |    7 | 3.9063 | 109.19 KB |       16.80 |
 'Lambda Include'                     | 2             |     7.165 μs |     0.1743 μs |  0.0096 μs |   0.62 |    0.01 |    1 | 0.2518 |   4.21 KB |        0.65 |
 'String Include'                     | 2             |     7.065 μs |     0.1900 μs |  0.0104 μs |   0.61 |    0.01 |    1 | 0.2518 |   4.21 KB |        0.65 |
 'Multi-column ordering'              | 2             |    15.616 μs |     2.5355 μs |  0.1390 μs |   1.36 |    0.03 |    3 | 0.5188 |   8.66 KB |        1.33 |
 'Offset pagination (Skip/Take)'      | 2             |    16.473 μs |     0.2923 μs |  0.0160 μs |   1.43 |    0.03 |    3 | 0.5493 |   9.26 KB |        1.42 |
 'Full specification (all features)'  | 2             |    45.397 μs |     8.1623 μs |  0.4474 μs |   3.94 |    0.08 |    6 | 1.2207 |  19.99 KB |        3.08 |
                                      |               |              |               |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **11.031 μs** |     **0.2937 μs** |  **0.0161 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     8.847 μs |     1.4108 μs |  0.0773 μs |   0.80 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    55.816 μs |     2.5174 μs |  0.1380 μs |   5.06 |    0.01 |    7 | 1.2207 |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |    12.889 μs |     0.6177 μs |  0.0339 μs |   1.17 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    28.700 μs |     1.1339 μs |  0.0622 μs |   2.60 |    0.01 |    5 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    54.737 μs |     2.0317 μs |  0.1114 μs |   4.96 |    0.01 |    7 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    19.561 μs |     4.1447 μs |  0.2272 μs |   1.77 |    0.02 |    4 | 0.6104 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,920.731 μs | 1,421.0379 μs | 77.8919 μs | 355.42 |    6.13 |    8 | 3.9063 | 108.63 KB |       17.00 |
 'Lambda Include'                     | 10            |     7.060 μs |     0.1875 μs |  0.0103 μs |   0.64 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     7.092 μs |     0.2585 μs |  0.0142 μs |   0.64 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    15.620 μs |     2.0502 μs |  0.1124 μs |   1.42 |    0.01 |    4 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    16.370 μs |     3.5475 μs |  0.1944 μs |   1.48 |    0.02 |    4 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    44.399 μs |     3.0408 μs |  0.1667 μs |   4.02 |    0.01 |    6 | 1.1597 |  19.68 KB |        3.08 |

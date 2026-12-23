
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.95GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.53 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **10.247 μs** |   **0.3515 μs** |  **0.0193 μs** |   **1.00** |    **0.00** |    **3** | **0.0763** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     7.994 μs |   0.4163 μs |  0.0228 μs |   0.78 |    0.00 |    2 | 0.0610 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    11.584 μs |   0.4209 μs |  0.0231 μs |   1.13 |    0.00 |    3 | 0.0610 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    11.457 μs |   0.1215 μs |  0.0067 μs |   1.12 |    0.00 |    3 | 0.0610 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    25.147 μs |   0.5004 μs |  0.0274 μs |   2.45 |    0.00 |    5 | 0.1221 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    45.574 μs |   1.2213 μs |  0.0669 μs |   4.45 |    0.01 |    6 | 0.2441 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 2             |    17.866 μs |   0.4537 μs |  0.0249 μs |   1.74 |    0.00 |    4 | 0.1221 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,337.180 μs |  99.4048 μs |  5.4487 μs | 325.68 |    0.70 |    7 |      - | 109.47 KB |       17.13 |
 'Lambda Include'                     | 2             |     6.378 μs |   0.8199 μs |  0.0449 μs |   0.62 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     6.306 μs |   0.6145 μs |  0.0337 μs |   0.62 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    14.966 μs |   0.5469 μs |  0.0300 μs |   1.46 |    0.00 |    4 | 0.0916 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    15.898 μs |   1.0142 μs |  0.0556 μs |   1.55 |    0.01 |    4 | 0.0916 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    39.636 μs |   1.0575 μs |  0.0580 μs |   3.87 |    0.01 |    6 | 0.1831 |  19.68 KB |        3.08 |
                                      |               |              |             |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **10.171 μs** |   **0.3670 μs** |  **0.0201 μs** |   **1.00** |    **0.00** |    **3** | **0.0763** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     8.103 μs |   0.4788 μs |  0.0262 μs |   0.80 |    0.00 |    2 | 0.0610 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    44.578 μs |   1.0013 μs |  0.0549 μs |   4.38 |    0.01 |    6 | 0.2441 |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |    11.523 μs |   0.5484 μs |  0.0301 μs |   1.13 |    0.00 |    3 | 0.0610 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    25.852 μs |   0.6471 μs |  0.0355 μs |   2.54 |    0.01 |    5 | 0.1221 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    45.286 μs |   0.2013 μs |  0.0110 μs |   4.45 |    0.01 |    6 | 0.2441 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    18.095 μs |   0.6875 μs |  0.0377 μs |   1.78 |    0.00 |    4 | 0.1221 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,339.667 μs | 412.4639 μs | 22.6085 μs | 328.37 |    2.01 |    7 |      - | 109.71 KB |       17.17 |
 'Lambda Include'                     | 10            |     6.602 μs |   0.3156 μs |  0.0173 μs |   0.65 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     6.670 μs |   1.3265 μs |  0.0727 μs |   0.66 |    0.01 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    14.955 μs |   0.5382 μs |  0.0295 μs |   1.47 |    0.00 |    4 | 0.0916 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    16.075 μs |   1.6842 μs |  0.0923 μs |   1.58 |    0.01 |    4 | 0.0916 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    40.478 μs |   3.0467 μs |  0.1670 μs |   3.98 |    0.02 |    6 | 0.1831 |  19.68 KB |        3.08 |


BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.54 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **10.852 μs** |   **1.2956 μs** |  **0.0710 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     8.900 μs |   1.1239 μs |  0.0616 μs |   0.82 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    13.087 μs |   0.5886 μs |  0.0323 μs |   1.21 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    12.726 μs |   1.0723 μs |  0.0588 μs |   1.17 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    28.590 μs |   1.4205 μs |  0.0779 μs |   2.63 |    0.02 |    5 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    53.600 μs |   0.8198 μs |  0.0449 μs |   4.94 |    0.03 |    7 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 2             |    19.813 μs |   0.5067 μs |  0.0278 μs |   1.83 |    0.01 |    4 | 0.6409 |  10.92 KB |        1.71 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,457.204 μs | 129.9067 μs |  7.1206 μs | 318.57 |    1.90 |    8 | 3.9063 | 109.18 KB |       17.08 |
 'Lambda Include'                     | 2             |     7.078 μs |   0.3380 μs |  0.0185 μs |   0.65 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     6.852 μs |   0.6113 μs |  0.0335 μs |   0.63 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    15.341 μs |   2.3915 μs |  0.1311 μs |   1.41 |    0.01 |    3 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    16.165 μs |   0.0784 μs |  0.0043 μs |   1.49 |    0.01 |    3 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    43.655 μs |   4.6485 μs |  0.2548 μs |   4.02 |    0.03 |    6 | 1.1597 |  19.68 KB |        3.08 |
                                      |               |              |             |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **10.743 μs** |   **0.6225 μs** |  **0.0341 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     8.562 μs |   0.8461 μs |  0.0464 μs |   0.80 |    0.00 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    53.554 μs |   3.6905 μs |  0.2023 μs |   4.98 |    0.02 |    8 | 1.2207 |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |    12.760 μs |   0.7751 μs |  0.0425 μs |   1.19 |    0.00 |    3 | 0.3815 |   6.23 KB |        0.98 |
 'Five criteria (AND)'                | 10            |    28.589 μs |   2.6739 μs |  0.1466 μs |   2.66 |    0.01 |    6 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    53.551 μs |  10.4332 μs |  0.5719 μs |   4.98 |    0.05 |    8 | 1.2207 |  20.88 KB |        3.27 |
 'Keyset pagination'                  | 10            |    19.732 μs |   1.1785 μs |  0.0646 μs |   1.84 |    0.01 |    5 | 0.6104 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,457.129 μs | 316.0051 μs | 17.3213 μs | 321.79 |    1.65 |    9 | 3.9063 | 109.81 KB |       17.18 |
 'Lambda Include'                     | 10            |     6.922 μs |   0.7755 μs |  0.0425 μs |   0.64 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     6.985 μs |   0.3897 μs |  0.0214 μs |   0.65 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    15.426 μs |   0.9086 μs |  0.0498 μs |   1.44 |    0.01 |    4 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    16.233 μs |   1.3424 μs |  0.0736 μs |   1.51 |    0.01 |    4 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    45.151 μs |  34.1247 μs |  1.8705 μs |   4.20 |    0.15 |    7 | 1.2207 |  19.99 KB |        3.13 |

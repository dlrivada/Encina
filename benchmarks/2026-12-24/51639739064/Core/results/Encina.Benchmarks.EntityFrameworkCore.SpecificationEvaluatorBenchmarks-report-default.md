
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.92 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error         | StdDev      | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|--------------:|------------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **10.721 μs** |     **0.1632 μs** |   **0.0089 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     8.564 μs |     0.0613 μs |   0.0034 μs |   0.80 |    0.00 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    12.756 μs |     1.6624 μs |   0.0911 μs |   1.19 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    13.205 μs |     0.2923 μs |   0.0160 μs |   1.23 |    0.00 |    3 | 0.3815 |   6.36 KB |        1.00 |
 'Five criteria (AND)'                | 2             |    28.668 μs |     5.5159 μs |   0.3023 μs |   2.67 |    0.02 |    5 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    53.767 μs |     1.8758 μs |   0.1028 μs |   5.02 |    0.01 |    7 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 2             |    19.584 μs |     0.6493 μs |   0.0356 μs |   1.83 |    0.00 |    4 | 0.6104 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,430.539 μs |   271.4768 μs |  14.8806 μs | 319.99 |    1.22 |    8 | 3.9063 | 108.82 KB |       17.03 |
 'Lambda Include'                     | 2             |     6.742 μs |     0.2445 μs |   0.0134 μs |   0.63 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     6.989 μs |     0.8030 μs |   0.0440 μs |   0.65 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    14.985 μs |     0.5744 μs |   0.0315 μs |   1.40 |    0.00 |    3 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    16.278 μs |     0.6243 μs |   0.0342 μs |   1.52 |    0.00 |    3 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    43.317 μs |     5.7338 μs |   0.3143 μs |   4.04 |    0.03 |    6 | 1.1597 |  19.68 KB |        3.08 |
                                      |               |              |               |             |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **10.578 μs** |     **1.0771 μs** |   **0.0590 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     8.559 μs |     1.4325 μs |   0.0785 μs |   0.81 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    52.832 μs |     0.5944 μs |   0.0326 μs |   4.99 |    0.02 |    7 | 1.2207 |  20.88 KB |        3.27 |
 'Two criteria (AND)'                 | 10            |    12.605 μs |     0.9908 μs |   0.0543 μs |   1.19 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    28.476 μs |     1.0939 μs |   0.0600 μs |   2.69 |    0.01 |    6 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    54.202 μs |     4.5431 μs |   0.2490 μs |   5.12 |    0.03 |    7 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    19.957 μs |     1.8683 μs |   0.1024 μs |   1.89 |    0.01 |    5 | 0.6409 |  10.63 KB |        1.66 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,527.322 μs | 3,031.2417 μs | 166.1526 μs | 333.48 |   13.70 |    8 | 3.9063 | 108.63 KB |       17.00 |
 'Lambda Include'                     | 10            |     7.027 μs |     1.7879 μs |   0.0980 μs |   0.66 |    0.01 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     6.787 μs |     0.6045 μs |   0.0331 μs |   0.64 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    15.152 μs |     0.9692 μs |   0.0531 μs |   1.43 |    0.01 |    4 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    16.589 μs |     2.2591 μs |   0.1238 μs |   1.57 |    0.01 |    4 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    44.309 μs |     6.4210 μs |   0.3520 μs |   4.19 |    0.04 |    7 | 1.1597 |  19.84 KB |        3.10 |

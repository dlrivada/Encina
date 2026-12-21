
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.59 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **10.248 μs** |   **0.2537 μs** | **0.0139 μs** |   **1.00** |    **0.00** |    **3** | **0.0763** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     8.020 μs |   0.3709 μs | 0.0203 μs |   0.78 |    0.00 |    2 | 0.0610 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    11.558 μs |   0.3478 μs | 0.0191 μs |   1.13 |    0.00 |    3 | 0.0610 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    11.654 μs |   0.2133 μs | 0.0117 μs |   1.14 |    0.00 |    3 | 0.0610 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    26.057 μs |   1.0764 μs | 0.0590 μs |   2.54 |    0.01 |    5 | 0.1221 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    45.646 μs |   0.7365 μs | 0.0404 μs |   4.45 |    0.01 |    6 | 0.2441 |  20.87 KB |        3.27 |
 'Keyset pagination'                  | 2             |    17.948 μs |   0.4507 μs | 0.0247 μs |   1.75 |    0.00 |    4 | 0.1221 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,449.152 μs |  81.7312 μs | 4.4800 μs | 336.56 |    0.55 |    7 |      - | 109.36 KB |       17.11 |
 'Lambda Include'                     | 2             |     6.659 μs |   0.3086 μs | 0.0169 μs |   0.65 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     6.530 μs |   0.3387 μs | 0.0186 μs |   0.64 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    14.889 μs |   0.3777 μs | 0.0207 μs |   1.45 |    0.00 |    4 | 0.0916 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    16.212 μs |   0.4399 μs | 0.0241 μs |   1.58 |    0.00 |    4 | 0.0916 |   9.55 KB |        1.50 |
 'Full specification (all features)'  | 2             |    39.688 μs |   0.5966 μs | 0.0327 μs |   3.87 |    0.01 |    6 | 0.1831 |  19.68 KB |        3.08 |
                                      |               |              |             |           |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **10.021 μs** |   **0.2768 μs** | **0.0152 μs** |   **1.00** |    **0.00** |    **3** | **0.0763** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     8.077 μs |   0.4040 μs | 0.0221 μs |   0.81 |    0.00 |    2 | 0.0610 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    45.960 μs |   1.2188 μs | 0.0668 μs |   4.59 |    0.01 |    6 | 0.2441 |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |    11.533 μs |   0.1152 μs | 0.0063 μs |   1.15 |    0.00 |    3 | 0.0610 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    26.381 μs |   2.4301 μs | 0.1332 μs |   2.63 |    0.01 |    5 | 0.1221 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    45.392 μs |   1.6675 μs | 0.0914 μs |   4.53 |    0.01 |    6 | 0.2441 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    18.240 μs |   0.3089 μs | 0.0169 μs |   1.82 |    0.00 |    4 | 0.1221 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,389.420 μs | 167.3400 μs | 9.1725 μs | 338.25 |    0.91 |    7 |      - | 109.25 KB |       17.10 |
 'Lambda Include'                     | 10            |     6.647 μs |   0.0494 μs | 0.0027 μs |   0.66 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     6.630 μs |   0.3848 μs | 0.0211 μs |   0.66 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    14.740 μs |   1.3275 μs | 0.0728 μs |   1.47 |    0.01 |    4 | 0.0916 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    16.299 μs |   0.7044 μs | 0.0386 μs |   1.63 |    0.00 |    4 | 0.0916 |   9.57 KB |        1.50 |
 'Full specification (all features)'  | 10            |    40.895 μs |   0.5352 μs | 0.0293 μs |   4.08 |    0.01 |    6 | 0.1831 |  19.68 KB |        3.08 |

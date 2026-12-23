
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.63GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.9 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **10.985 μs** |   **1.6938 μs** |  **0.0928 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     8.787 μs |   0.8297 μs |  0.0455 μs |   0.80 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    12.761 μs |   2.4107 μs |  0.1321 μs |   1.16 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    13.062 μs |   7.3525 μs |  0.4030 μs |   1.19 |    0.03 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    28.381 μs |   1.1473 μs |  0.0629 μs |   2.58 |    0.02 |    4 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    53.853 μs |   5.9977 μs |  0.3288 μs |   4.90 |    0.04 |    6 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 2             |    19.768 μs |   8.0598 μs |  0.4418 μs |   1.80 |    0.04 |    3 | 0.6104 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,474.827 μs | 371.7607 μs | 20.3775 μs | 316.33 |    2.82 |    7 | 3.9063 | 109.15 KB |       17.08 |
 'Lambda Include'                     | 2             |     6.989 μs |   0.3154 μs |  0.0173 μs |   0.64 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     7.079 μs |   0.6504 μs |  0.0357 μs |   0.64 |    0.01 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    15.417 μs |   1.0213 μs |  0.0560 μs |   1.40 |    0.01 |    3 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    16.760 μs |   0.7987 μs |  0.0438 μs |   1.53 |    0.01 |    3 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    44.406 μs |   6.0278 μs |  0.3304 μs |   4.04 |    0.04 |    5 | 1.2207 |  20.13 KB |        3.15 |
                                      |               |              |             |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **10.975 μs** |   **0.4654 μs** |  **0.0255 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     8.816 μs |   0.4619 μs |  0.0253 μs |   0.80 |    0.00 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    54.093 μs |   1.6634 μs |  0.0912 μs |   4.93 |    0.01 |    5 | 1.2207 |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |    12.986 μs |   1.6605 μs |  0.0910 μs |   1.18 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    28.493 μs |   1.3695 μs |  0.0751 μs |   2.60 |    0.01 |    4 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    54.465 μs |   5.0178 μs |  0.2750 μs |   4.96 |    0.02 |    5 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    19.427 μs |   0.9935 μs |  0.0545 μs |   1.77 |    0.01 |    3 | 0.6104 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,453.887 μs | 308.9202 μs | 16.9330 μs | 314.71 |    1.48 |    6 | 3.9063 | 109.75 KB |       17.17 |
 'Lambda Include'                     | 10            |     7.006 μs |   0.8850 μs |  0.0485 μs |   0.64 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     7.178 μs |   1.2336 μs |  0.0676 μs |   0.65 |    0.01 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    15.432 μs |   3.2969 μs |  0.1807 μs |   1.41 |    0.01 |    3 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    16.700 μs |   0.6180 μs |  0.0339 μs |   1.52 |    0.00 |    3 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    45.562 μs |  19.9184 μs |  1.0918 μs |   4.15 |    0.09 |    5 | 1.1597 |  19.83 KB |        3.10 |

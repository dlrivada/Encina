
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **11.046 μs** |   **0.4382 μs** |  **0.0240 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     8.762 μs |   0.5916 μs |  0.0324 μs |   0.79 |    0.00 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    13.026 μs |   1.8581 μs |  0.1018 μs |   1.18 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    12.990 μs |   0.2785 μs |  0.0153 μs |   1.18 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    29.771 μs |   7.2877 μs |  0.3995 μs |   2.70 |    0.03 |    5 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    54.757 μs |   0.6586 μs |  0.0361 μs |   4.96 |    0.01 |    7 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 2             |    19.964 μs |   1.0038 μs |  0.0550 μs |   1.81 |    0.01 |    4 | 0.6104 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,575.143 μs | 460.8605 μs | 25.2613 μs | 323.66 |    2.07 |    8 | 3.9063 | 108.68 KB |       17.01 |
 'Lambda Include'                     | 2             |     7.141 μs |   2.6161 μs |  0.1434 μs |   0.65 |    0.01 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     7.123 μs |   0.0750 μs |  0.0041 μs |   0.64 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    15.608 μs |   2.5726 μs |  0.1410 μs |   1.41 |    0.01 |    3 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    16.724 μs |   6.7802 μs |  0.3716 μs |   1.51 |    0.03 |    3 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    43.801 μs |   1.1439 μs |  0.0627 μs |   3.97 |    0.01 |    6 | 1.1597 |  19.68 KB |        3.08 |
                                      |               |              |             |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **11.114 μs** |   **1.5090 μs** |  **0.0827 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     8.987 μs |   1.4580 μs |  0.0799 μs |   0.81 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    54.887 μs |  19.5865 μs |  1.0736 μs |   4.94 |    0.09 |    8 | 1.2207 |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |    12.719 μs |   0.9732 μs |  0.0533 μs |   1.14 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    28.877 μs |   3.4341 μs |  0.1882 μs |   2.60 |    0.02 |    6 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    54.197 μs |   4.1843 μs |  0.2294 μs |   4.88 |    0.04 |    8 | 1.2207 |  20.88 KB |        3.27 |
 'Keyset pagination'                  | 10            |    19.814 μs |   0.8785 μs |  0.0482 μs |   1.78 |    0.01 |    5 | 0.6104 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,517.281 μs | 944.5628 μs | 51.7747 μs | 316.49 |    4.52 |    9 | 3.9063 | 109.67 KB |       17.16 |
 'Lambda Include'                     | 10            |     7.123 μs |   1.2200 μs |  0.0669 μs |   0.64 |    0.01 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     6.961 μs |   0.1099 μs |  0.0060 μs |   0.63 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    15.461 μs |   0.9585 μs |  0.0525 μs |   1.39 |    0.01 |    4 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    16.440 μs |   1.8304 μs |  0.1003 μs |   1.48 |    0.01 |    4 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    44.487 μs |  11.5544 μs |  0.6333 μs |   4.00 |    0.06 |    7 | 1.1597 |  19.68 KB |        3.08 |

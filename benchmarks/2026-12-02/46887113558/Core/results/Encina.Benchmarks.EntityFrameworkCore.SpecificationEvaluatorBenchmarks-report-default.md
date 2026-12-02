
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.4 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **10.968 μs** |   **0.8408 μs** |  **0.0461 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     8.938 μs |   0.6348 μs |  0.0348 μs |   0.81 |    0.00 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    13.128 μs |   0.3435 μs |  0.0188 μs |   1.20 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    13.108 μs |   1.6480 μs |  0.0903 μs |   1.20 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    28.996 μs |   0.4551 μs |  0.0249 μs |   2.64 |    0.01 |    5 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    54.159 μs |   3.1494 μs |  0.1726 μs |   4.94 |    0.02 |    7 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 2             |    20.383 μs |   2.0696 μs |  0.1134 μs |   1.86 |    0.01 |    4 | 0.6409 |  10.61 KB |        1.66 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,442.069 μs | 385.8003 μs | 21.1470 μs | 313.84 |    2.02 |    8 | 3.9063 | 108.66 KB |       17.00 |
 'Lambda Include'                     | 2             |     6.965 μs |   0.5627 μs |  0.0308 μs |   0.64 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     7.009 μs |   0.4961 μs |  0.0272 μs |   0.64 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    15.836 μs |  10.6918 μs |  0.5861 μs |   1.44 |    0.05 |    3 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    16.160 μs |   1.8074 μs |  0.0991 μs |   1.47 |    0.01 |    3 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    44.826 μs |   2.4230 μs |  0.1328 μs |   4.09 |    0.02 |    6 | 1.2207 |  20.13 KB |        3.15 |
                                      |               |              |             |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **11.047 μs** |   **1.4476 μs** |  **0.0793 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     8.944 μs |   0.5375 μs |  0.0295 μs |   0.81 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    53.754 μs |   2.2387 μs |  0.1227 μs |   4.87 |    0.03 |    6 | 1.2207 |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |    12.911 μs |   0.9832 μs |  0.0539 μs |   1.17 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    29.407 μs |   4.7624 μs |  0.2610 μs |   2.66 |    0.03 |    5 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    54.231 μs |   1.4964 μs |  0.0820 μs |   4.91 |    0.03 |    6 | 1.2207 |  20.87 KB |        3.27 |
 'Keyset pagination'                  | 10            |    19.366 μs |   1.1304 μs |  0.0620 μs |   1.75 |    0.01 |    4 | 0.6104 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,397.006 μs | 258.7494 μs | 14.1829 μs | 307.50 |    2.21 |    7 | 3.9063 | 108.91 KB |       17.04 |
 'Lambda Include'                     | 10            |     6.972 μs |   0.3075 μs |  0.0169 μs |   0.63 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     7.143 μs |   1.4947 μs |  0.0819 μs |   0.65 |    0.01 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    15.567 μs |   0.6067 μs |  0.0333 μs |   1.41 |    0.01 |    4 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    16.486 μs |   0.3292 μs |  0.0180 μs |   1.49 |    0.01 |    4 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    45.261 μs |   4.1841 μs |  0.2293 μs |   4.10 |    0.03 |    6 | 1.1597 |  19.84 KB |        3.10 |

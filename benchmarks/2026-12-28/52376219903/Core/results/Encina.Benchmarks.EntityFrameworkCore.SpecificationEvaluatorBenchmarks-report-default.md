
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.34GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.57 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |     **7.162 μs** |   **0.4998 μs** |  **0.0274 μs** |   **1.00** |    **0.00** |    **3** | **0.3891** |      **-** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     5.552 μs |   2.4464 μs |  0.1341 μs |   0.78 |    0.02 |    2 | 0.3128 |      - |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |     8.388 μs |   5.0398 μs |  0.2762 μs |   1.17 |    0.03 |    3 | 0.3662 |      - |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |     7.927 μs |   1.6051 μs |  0.0880 μs |   1.11 |    0.01 |    3 | 0.3662 |      - |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    18.655 μs |   4.4523 μs |  0.2440 μs |   2.60 |    0.03 |    5 | 0.6714 |      - |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    35.028 μs |   5.3891 μs |  0.2954 μs |   4.89 |    0.04 |    6 | 1.2817 |      - |  21.09 KB |        3.30 |
 'Keyset pagination'                  | 2             |    11.881 μs |   0.3911 μs |  0.0214 μs |   1.66 |    0.01 |    4 | 0.6256 |      - |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 2             | 2,753.486 μs | 823.9729 μs | 45.1647 μs | 384.45 |    5.61 |    7 | 3.9063 |      - | 108.65 KB |       17.00 |
 'Lambda Include'                     | 2             |     4.545 μs |   1.0602 μs |  0.0581 μs |   0.63 |    0.01 |    1 | 0.2518 |      - |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     4.405 μs |   1.3385 μs |  0.0734 μs |   0.62 |    0.01 |    1 | 0.2518 |      - |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    10.172 μs |   2.2543 μs |  0.1236 μs |   1.42 |    0.02 |    4 | 0.5188 |      - |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    11.131 μs |   0.9212 μs |  0.0505 μs |   1.55 |    0.01 |    4 | 0.5646 |      - |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    29.499 μs |  17.8010 μs |  0.9757 μs |   4.12 |    0.12 |    6 | 1.2207 | 0.0305 |  19.99 KB |        3.13 |
                                      |               |              |             |            |        |         |      |        |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |     **7.058 μs** |   **0.6676 μs** |  **0.0366 μs** |   **1.00** |    **0.00** |    **3** | **0.3891** |      **-** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     5.600 μs |   1.2319 μs |  0.0675 μs |   0.79 |    0.01 |    2 | 0.3128 |      - |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    37.161 μs |   3.6096 μs |  0.1979 μs |   5.27 |    0.03 |    7 | 1.2207 |      - |  20.88 KB |        3.27 |
 'Two criteria (AND)'                 | 10            |     8.642 μs |   1.0188 μs |  0.0558 μs |   1.22 |    0.01 |    4 | 0.3815 |      - |   6.36 KB |        1.00 |
 'Five criteria (AND)'                | 10            |    19.080 μs |   1.3392 μs |  0.0734 μs |   2.70 |    0.02 |    5 | 0.6714 |      - |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    38.636 μs |  66.7386 μs |  3.6582 μs |   5.47 |    0.45 |    7 | 1.2817 |      - |  21.02 KB |        3.29 |
 'Keyset pagination'                  | 10            |    12.863 μs |   2.7690 μs |  0.1518 μs |   1.82 |    0.02 |    4 | 0.6409 |      - |  10.61 KB |        1.66 |
 'Keyset pagination (fresh cursor)'   | 10            | 2,833.874 μs | 246.9020 μs | 13.5335 μs | 401.53 |    2.45 |    8 | 3.9063 |      - | 109.61 KB |       17.15 |
 'Lambda Include'                     | 10            |     4.512 μs |   0.2496 μs |  0.0137 μs |   0.64 |    0.00 |    1 | 0.2518 |      - |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     4.520 μs |   0.5104 μs |  0.0280 μs |   0.64 |    0.00 |    1 | 0.2518 |      - |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    10.075 μs |   1.3962 μs |  0.0765 μs |   1.43 |    0.01 |    4 | 0.5188 |      - |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    11.343 μs |   4.3150 μs |  0.2365 μs |   1.61 |    0.03 |    4 | 0.5798 |      - |   9.55 KB |        1.50 |
 'Full specification (all features)'  | 10            |    28.543 μs |   9.2588 μs |  0.5075 μs |   4.04 |    0.06 |    6 | 1.1902 |      - |  19.68 KB |        3.08 |

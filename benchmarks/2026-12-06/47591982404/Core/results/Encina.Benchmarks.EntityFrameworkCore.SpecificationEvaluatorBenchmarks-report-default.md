
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.29GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.7 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

 Method                               | CriteriaCount | Mean         | Error      | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|-----------:|-----------:|-------:|--------:|-----:|-------:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |     **7.452 μs** |  **0.0974 μs** |  **0.1333 μs** |   **1.00** |    **0.00** |    **3** | **0.3891** |      **-** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     5.882 μs |  0.0601 μs |  0.0899 μs |   0.79 |    0.02 |    2 | 0.3128 |      - |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |     8.590 μs |  0.0593 μs |  0.0869 μs |   1.15 |    0.02 |    4 | 0.3662 |      - |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |     8.528 μs |  0.0896 μs |  0.1285 μs |   1.14 |    0.03 |    4 | 0.3662 |      - |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    20.009 μs |  0.1092 μs |  0.1495 μs |   2.69 |    0.05 |    8 | 0.6714 |      - |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    38.790 μs |  0.2316 μs |  0.3170 μs |   5.21 |    0.10 |   10 | 1.2207 |      - |  20.88 KB |        3.27 |
 'Keyset pagination'                  | 2             |    12.768 μs |  0.1922 μs |  0.2694 μs |   1.71 |    0.05 |    7 | 0.6256 |      - |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 2             | 2,908.468 μs | 34.9991 μs | 49.0638 μs | 390.40 |    9.34 |   11 | 3.9063 |      - | 110.07 KB |       17.22 |
 'Lambda Include'                     | 2             |     4.778 μs |  0.0320 μs |  0.0439 μs |   0.64 |    0.01 |    1 | 0.2518 |      - |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     4.836 μs |  0.0368 μs |  0.0527 μs |   0.65 |    0.01 |    1 | 0.2518 |      - |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    10.902 μs |  0.0774 μs |  0.1158 μs |   1.46 |    0.03 |    5 | 0.5188 |      - |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    11.290 μs |  0.0675 μs |  0.0946 μs |   1.52 |    0.03 |    6 | 0.5646 |      - |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    29.604 μs |  0.1921 μs |  0.2815 μs |   3.97 |    0.08 |    9 | 1.1597 |      - |  19.84 KB |        3.10 |
                                      |               |              |            |            |        |         |      |        |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |     **7.263 μs** |  **0.0786 μs** |  **0.1050 μs** |   **1.00** |    **0.00** |    **3** | **0.3891** |      **-** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     5.813 μs |  0.0471 μs |  0.0660 μs |   0.80 |    0.01 |    2 | 0.3128 |      - |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    38.882 μs |  0.2904 μs |  0.3975 μs |   5.35 |    0.09 |   10 | 1.2207 |      - |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |     8.528 μs |  0.0946 μs |  0.1356 μs |   1.17 |    0.02 |    4 | 0.3662 |      - |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    20.339 μs |  0.2920 μs |  0.4371 μs |   2.80 |    0.07 |    8 | 0.6714 |      - |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    38.816 μs |  0.2328 μs |  0.3187 μs |   5.35 |    0.09 |   10 | 1.2817 |      - |  21.02 KB |        3.29 |
 'Keyset pagination'                  | 10            |    12.698 μs |  0.2338 μs |  0.3353 μs |   1.75 |    0.05 |    7 | 0.6409 |      - |  10.63 KB |        1.66 |
 'Keyset pagination (fresh cursor)'   | 10            | 2,849.442 μs | 31.1884 μs | 44.7295 μs | 392.39 |    8.26 |   11 | 3.9063 |      - | 109.82 KB |       17.18 |
 'Lambda Include'                     | 10            |     4.631 μs |  0.0774 μs |  0.1110 μs |   0.64 |    0.02 |    1 | 0.2518 |      - |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     4.750 μs |  0.0429 μs |  0.0588 μs |   0.65 |    0.01 |    1 | 0.2518 |      - |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    10.717 μs |  0.1032 μs |  0.1480 μs |   1.48 |    0.03 |    5 | 0.5188 |      - |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    11.324 μs |  0.1772 μs |  0.2652 μs |   1.56 |    0.04 |    6 | 0.5646 |      - |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    30.119 μs |  0.3157 μs |  0.4527 μs |   4.15 |    0.09 |    9 | 1.1902 | 0.0305 |  19.83 KB |        3.10 |

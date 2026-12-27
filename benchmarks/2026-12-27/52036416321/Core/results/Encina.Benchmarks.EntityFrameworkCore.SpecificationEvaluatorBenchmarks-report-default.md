
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.25GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

 Method                               | CriteriaCount | Mean         | Error      | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|-----------:|-----------:|-------:|--------:|-----:|-------:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |     **6.942 μs** |  **0.0674 μs** |  **0.0987 μs** |   **1.00** |    **0.00** |    **3** | **0.3891** |      **-** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     5.583 μs |  0.0639 μs |  0.0956 μs |   0.80 |    0.02 |    2 | 0.3128 |      - |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |     7.941 μs |  0.0326 μs |  0.0479 μs |   1.14 |    0.02 |    4 | 0.3662 |      - |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |     7.964 μs |  0.0486 μs |  0.0712 μs |   1.15 |    0.02 |    4 | 0.3662 |      - |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    18.501 μs |  0.0930 μs |  0.1392 μs |   2.67 |    0.04 |    7 | 0.6714 |      - |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    36.969 μs |  0.6373 μs |  0.9538 μs |   5.33 |    0.15 |    9 | 1.2207 |      - |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 2             |    12.358 μs |  0.0955 μs |  0.1399 μs |   1.78 |    0.03 |    6 | 0.6256 |      - |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 2             | 2,776.566 μs | 34.4786 μs | 51.6059 μs | 400.06 |    9.26 |   10 | 3.9063 |      - | 109.11 KB |       17.07 |
 'Lambda Include'                     | 2             |     4.553 μs |  0.0273 μs |  0.0408 μs |   0.66 |    0.01 |    1 | 0.2518 |      - |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     4.674 μs |  0.0448 μs |  0.0657 μs |   0.67 |    0.01 |    1 | 0.2518 |      - |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    10.796 μs |  0.1014 μs |  0.1486 μs |   1.56 |    0.03 |    5 | 0.5188 |      - |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    10.772 μs |  0.0634 μs |  0.0949 μs |   1.55 |    0.03 |    5 | 0.5646 |      - |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    27.690 μs |  0.1463 μs |  0.2050 μs |   3.99 |    0.06 |    8 | 1.1902 |      - |  19.68 KB |        3.08 |
                                      |               |              |            |            |        |         |      |        |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |     **6.859 μs** |  **0.0376 μs** |  **0.0551 μs** |   **1.00** |    **0.00** |    **3** | **0.3891** |      **-** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     5.626 μs |  0.0720 μs |  0.1055 μs |   0.82 |    0.02 |    2 | 0.3128 |      - |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    35.375 μs |  0.2120 μs |  0.3108 μs |   5.16 |    0.06 |   10 | 1.2207 |      - |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |     8.066 μs |  0.0590 μs |  0.0884 μs |   1.18 |    0.02 |    4 | 0.3662 |      - |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    18.694 μs |  0.0938 μs |  0.1346 μs |   2.73 |    0.03 |    8 | 0.6714 |      - |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    35.602 μs |  0.3883 μs |  0.5692 μs |   5.19 |    0.09 |   10 | 1.2207 |      - |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    12.419 μs |  0.1237 μs |  0.1851 μs |   1.81 |    0.03 |    7 | 0.6256 |      - |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 2,896.190 μs | 45.3898 μs | 67.9374 μs | 422.27 |   10.29 |   11 | 3.9063 |      - | 109.93 KB |       17.20 |
 'Lambda Include'                     | 10            |     4.719 μs |  0.0485 μs |  0.0711 μs |   0.69 |    0.01 |    1 | 0.2518 |      - |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     4.734 μs |  0.0591 μs |  0.0885 μs |   0.69 |    0.01 |    1 | 0.2518 |      - |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    10.713 μs |  0.1019 μs |  0.1526 μs |   1.56 |    0.03 |    5 | 0.5188 |      - |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    11.225 μs |  0.0426 μs |  0.0624 μs |   1.64 |    0.02 |    6 | 0.5646 |      - |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    29.169 μs |  0.1854 μs |  0.2775 μs |   4.25 |    0.05 |    9 | 1.1902 | 0.0305 |  19.83 KB |        3.10 |

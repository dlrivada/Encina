
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.44GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.91 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |     **6.980 μs** |   **0.4948 μs** |  **0.0271 μs** |   **1.00** |    **0.00** |    **2** | **0.3891** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     5.827 μs |   0.1398 μs |  0.0077 μs |   0.83 |    0.00 |    2 | 0.3357 |   5.51 KB |        0.86 |
 'Complex predicates (parameterized)' | 2             |     8.223 μs |   1.8443 μs |  0.1011 μs |   1.18 |    0.01 |    2 | 0.3662 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |     8.049 μs |   0.8543 μs |  0.0468 μs |   1.15 |    0.01 |    2 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    18.974 μs |  14.5831 μs |  0.7993 μs |   2.72 |    0.10 |    4 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    38.108 μs |  31.8589 μs |  1.7463 μs |   5.46 |    0.22 |    6 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 2             |    12.585 μs |   1.8744 μs |  0.1027 μs |   1.80 |    0.01 |    3 | 0.6409 |  10.61 KB |        1.66 |
 'Keyset pagination (fresh cursor)'   | 2             | 2,856.284 μs | 379.5236 μs | 20.8030 μs | 409.21 |    2.93 |    7 | 3.9063 | 109.99 KB |       17.21 |
 'Lambda Include'                     | 2             |     4.629 μs |   0.6469 μs |  0.0355 μs |   0.66 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     4.814 μs |   4.7972 μs |  0.2629 μs |   0.69 |    0.03 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    10.761 μs |   2.9555 μs |  0.1620 μs |   1.54 |    0.02 |    3 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    11.508 μs |  11.0164 μs |  0.6038 μs |   1.65 |    0.08 |    3 | 0.5798 |   9.57 KB |        1.50 |
 'Full specification (all features)'  | 2             |    27.912 μs |   2.0003 μs |  0.1096 μs |   4.00 |    0.02 |    5 | 1.1902 |  19.68 KB |        3.08 |
                                      |               |              |             |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |     **7.016 μs** |   **0.3390 μs** |  **0.0186 μs** |   **1.00** |    **0.00** |    **2** | **0.3891** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     5.626 μs |   0.8395 μs |  0.0460 μs |   0.80 |    0.01 |    1 | 0.3128 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    35.882 μs |   3.5294 μs |  0.1935 μs |   5.11 |    0.03 |    6 | 1.2207 |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |     8.099 μs |   1.0449 μs |  0.0573 μs |   1.15 |    0.01 |    2 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    19.017 μs |   6.4530 μs |  0.3537 μs |   2.71 |    0.04 |    4 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    35.550 μs |   5.4916 μs |  0.3010 μs |   5.07 |    0.04 |    6 | 1.2207 |  20.87 KB |        3.27 |
 'Keyset pagination'                  | 10            |    12.501 μs |   4.0077 μs |  0.2197 μs |   1.78 |    0.03 |    3 | 0.6256 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 2,750.007 μs | 354.3771 μs | 19.4246 μs | 391.98 |    2.56 |    7 | 3.9063 | 109.49 KB |       17.13 |
 'Lambda Include'                     | 10            |     4.723 μs |   1.6790 μs |  0.0920 μs |   0.67 |    0.01 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     4.573 μs |   0.0816 μs |  0.0045 μs |   0.65 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    10.596 μs |   3.4719 μs |  0.1903 μs |   1.51 |    0.02 |    3 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    11.284 μs |   8.8382 μs |  0.4845 μs |   1.61 |    0.06 |    3 | 0.5646 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    29.475 μs |  18.4791 μs |  1.0129 μs |   4.20 |    0.13 |    5 | 1.1902 |  19.84 KB |        3.10 |

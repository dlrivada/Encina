
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.13GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.03 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |     **7.626 μs** |   **2.6016 μs** |  **0.1426 μs** |   **1.00** |    **0.00** |    **2** | **0.3891** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     5.920 μs |   1.1873 μs |  0.0651 μs |   0.78 |    0.01 |    1 | 0.3128 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |     8.829 μs |   5.2992 μs |  0.2905 μs |   1.16 |    0.04 |    2 | 0.3662 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |     8.370 μs |   2.2235 μs |  0.1219 μs |   1.10 |    0.02 |    2 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    19.660 μs |   6.6684 μs |  0.3655 μs |   2.58 |    0.06 |    4 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    36.955 μs |   2.5869 μs |  0.1418 μs |   4.85 |    0.08 |    6 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 2             |    13.253 μs |   4.6234 μs |  0.2534 μs |   1.74 |    0.04 |    3 | 0.6256 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,020.613 μs | 821.8813 μs | 45.0501 μs | 396.20 |    8.18 |    7 | 3.9063 | 109.74 KB |       17.17 |
 'Lambda Include'                     | 2             |     5.054 μs |   4.3060 μs |  0.2360 μs |   0.66 |    0.03 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     4.719 μs |   0.3461 μs |  0.0190 μs |   0.62 |    0.01 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    10.954 μs |   3.1287 μs |  0.1715 μs |   1.44 |    0.03 |    3 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    11.636 μs |   7.8796 μs |  0.4319 μs |   1.53 |    0.05 |    3 | 0.5646 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    30.051 μs |   6.2982 μs |  0.3452 μs |   3.94 |    0.07 |    5 | 1.2207 |  19.98 KB |        3.13 |
                                      |               |              |             |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |     **7.056 μs** |   **0.5595 μs** |  **0.0307 μs** |   **1.00** |    **0.00** |    **2** | **0.3891** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     6.037 μs |   3.5168 μs |  0.1928 μs |   0.86 |    0.02 |    2 | 0.3128 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    37.628 μs |   7.8708 μs |  0.4314 μs |   5.33 |    0.06 |    7 | 1.2207 |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |     8.983 μs |   3.6777 μs |  0.2016 μs |   1.27 |    0.03 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    19.655 μs |   1.6380 μs |  0.0898 μs |   2.79 |    0.02 |    5 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    37.433 μs |   5.5909 μs |  0.3065 μs |   5.30 |    0.04 |    7 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    12.779 μs |   4.0624 μs |  0.2227 μs |   1.81 |    0.03 |    4 | 0.6256 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,010.030 μs | 912.0089 μs | 49.9903 μs | 426.57 |    6.34 |    8 | 3.9063 | 109.31 KB |       17.10 |
 'Lambda Include'                     | 10            |     4.786 μs |   0.2207 μs |  0.0121 μs |   0.68 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     4.715 μs |   0.4833 μs |  0.0265 μs |   0.67 |    0.00 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    10.937 μs |   2.3249 μs |  0.1274 μs |   1.55 |    0.02 |    4 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    11.896 μs |   1.5753 μs |  0.0863 μs |   1.69 |    0.01 |    4 | 0.5798 |   9.57 KB |        1.50 |
 'Full specification (all features)'  | 10            |    29.857 μs |   6.0293 μs |  0.3305 μs |   4.23 |    0.04 |    6 | 1.1902 |  19.83 KB |        3.10 |

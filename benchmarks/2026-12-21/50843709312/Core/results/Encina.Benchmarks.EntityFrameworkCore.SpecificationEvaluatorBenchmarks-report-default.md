
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.48GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |     **6.862 μs** |   **2.3161 μs** |  **0.1270 μs** |   **1.00** |    **0.00** |    **3** | **0.3891** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     5.442 μs |   1.0035 μs |  0.0550 μs |   0.79 |    0.01 |    2 | 0.3128 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |     8.089 μs |   1.4992 μs |  0.0822 μs |   1.18 |    0.02 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |     8.119 μs |   3.2457 μs |  0.1779 μs |   1.18 |    0.03 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    18.339 μs |   2.1684 μs |  0.1189 μs |   2.67 |    0.04 |    5 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    34.791 μs |   1.3448 μs |  0.0737 μs |   5.07 |    0.08 |    7 | 1.2207 |  20.87 KB |        3.27 |
 'Keyset pagination'                  | 2             |    11.830 μs |   0.3431 μs |  0.0188 μs |   1.72 |    0.03 |    4 | 0.6256 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 2             | 2,695.378 μs | 362.4563 μs | 19.8675 μs | 392.90 |    6.72 |    8 | 3.9063 |  109.2 KB |       17.09 |
 'Lambda Include'                     | 2             |     4.429 μs |   0.1577 μs |  0.0086 μs |   0.65 |    0.01 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     4.402 μs |   0.5365 μs |  0.0294 μs |   0.64 |    0.01 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    10.126 μs |   1.1819 μs |  0.0648 μs |   1.48 |    0.02 |    4 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    10.515 μs |   0.8740 μs |  0.0479 μs |   1.53 |    0.03 |    4 | 0.5646 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    27.711 μs |   2.4772 μs |  0.1358 μs |   4.04 |    0.07 |    6 | 1.1902 |  19.84 KB |        3.10 |
                                      |               |              |             |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |     **6.797 μs** |   **1.0885 μs** |  **0.0597 μs** |   **1.00** |    **0.00** |    **3** | **0.3891** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     5.391 μs |   0.7310 μs |  0.0401 μs |   0.79 |    0.01 |    2 | 0.3128 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    35.222 μs |   6.1022 μs |  0.3345 μs |   5.18 |    0.06 |    7 | 1.2207 |  20.88 KB |        3.27 |
 'Two criteria (AND)'                 | 10            |     7.746 μs |   0.5965 μs |  0.0327 μs |   1.14 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    18.427 μs |   1.1348 μs |  0.0622 μs |   2.71 |    0.02 |    5 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    35.483 μs |   7.7466 μs |  0.4246 μs |   5.22 |    0.07 |    7 | 1.2817 |  21.02 KB |        3.29 |
 'Keyset pagination'                  | 10            |    12.374 μs |   4.5415 μs |  0.2489 μs |   1.82 |    0.03 |    4 | 0.6409 |  10.61 KB |        1.66 |
 'Keyset pagination (fresh cursor)'   | 10            | 2,702.787 μs | 334.8583 μs | 18.3547 μs | 397.65 |    3.83 |    8 | 3.9063 | 108.65 KB |       17.00 |
 'Lambda Include'                     | 10            |     4.489 μs |   0.6174 μs |  0.0338 μs |   0.66 |    0.01 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     4.397 μs |   0.2317 μs |  0.0127 μs |   0.65 |    0.01 |    1 | 0.2518 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |     9.955 μs |   1.4857 μs |  0.0814 μs |   1.46 |    0.02 |    4 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    10.636 μs |   0.7677 μs |  0.0421 μs |   1.56 |    0.01 |    4 | 0.5646 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    28.024 μs |   5.9248 μs |  0.3248 μs |   4.12 |    0.05 |    6 | 1.1902 |  19.84 KB |        3.10 |

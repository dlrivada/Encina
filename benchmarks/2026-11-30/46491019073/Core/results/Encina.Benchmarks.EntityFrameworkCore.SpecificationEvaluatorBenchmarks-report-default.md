
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.19GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.45 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error         | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|--------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |     **7.305 μs** |     **0.9247 μs** |  **0.0507 μs** |   **1.00** |    **0.00** |    **2** | **0.3891** |   **6.45 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     6.241 μs |     0.7037 μs |  0.0386 μs |   0.85 |    0.01 |    2 | 0.3204 |   5.26 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |     8.831 μs |     1.6273 μs |  0.0892 μs |   1.21 |    0.01 |    2 | 0.3662 |   6.14 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |     8.485 μs |     0.6417 μs |  0.0352 μs |   1.16 |    0.01 |    2 | 0.3662 |   6.14 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    20.209 μs |     1.4070 μs |  0.0771 μs |   2.77 |    0.02 |    4 | 0.7019 |   11.7 KB |        1.82 |
 'Ten criteria (AND)'                 | 2             |    38.449 μs |     1.0342 μs |  0.0567 μs |   5.26 |    0.03 |    6 | 1.2207 |  20.91 KB |        3.24 |
 'Keyset pagination'                  | 2             |    13.630 μs |     0.4404 μs |  0.0241 μs |   1.87 |    0.01 |    3 | 0.6561 |  10.74 KB |        1.67 |
 'Keyset pagination (fresh cursor)'   | 2             | 2,666.306 μs |    77.5163 μs |  4.2489 μs | 365.00 |    2.25 |    7 | 3.9063 | 109.79 KB |       17.03 |
 'Lambda Include'                     | 2             |     4.652 μs |     0.6357 μs |  0.0348 μs |   0.64 |    0.01 |    1 | 0.2594 |   4.26 KB |        0.66 |
 'String Include'                     | 2             |     4.712 μs |     0.7947 μs |  0.0436 μs |   0.65 |    0.01 |    1 | 0.2594 |   4.26 KB |        0.66 |
 'Multi-column ordering'              | 2             |    11.263 μs |     0.3663 μs |  0.0201 μs |   1.54 |    0.01 |    3 | 0.5341 |   8.77 KB |        1.36 |
 'Offset pagination (Skip/Take)'      | 2             |    11.627 μs |     2.1379 μs |  0.1172 μs |   1.59 |    0.02 |    3 | 0.5646 |   9.36 KB |        1.45 |
 'Full specification (all features)'  | 2             |    30.103 μs |     1.3409 μs |  0.0735 μs |   4.12 |    0.03 |    5 | 1.2207 |  20.04 KB |        3.11 |
                                      |               |              |               |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |     **7.275 μs** |     **0.1572 μs** |  **0.0086 μs** |   **1.00** |    **0.00** |    **3** | **0.3891** |   **6.45 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     5.922 μs |     0.3372 μs |  0.0185 μs |   0.81 |    0.00 |    2 | 0.3204 |   5.26 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    36.983 μs |    12.4533 μs |  0.6826 μs |   5.08 |    0.08 |    7 | 1.2207 |  20.91 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |     8.529 μs |     0.3079 μs |  0.0169 μs |   1.17 |    0.00 |    3 | 0.3662 |   6.14 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    19.902 μs |     0.5336 μs |  0.0292 μs |   2.74 |    0.00 |    6 | 0.7019 |  11.55 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    38.159 μs |     4.3665 μs |  0.2393 μs |   5.24 |    0.03 |    7 | 1.2817 |  21.07 KB |        3.27 |
 'Keyset pagination'                  | 10            |    13.060 μs |     0.1715 μs |  0.0094 μs |   1.80 |    0.00 |    5 | 0.6256 |  10.43 KB |        1.62 |
 'Keyset pagination (fresh cursor)'   | 10            | 2,770.623 μs | 1,186.9490 μs | 65.0607 μs | 380.82 |    7.75 |    8 | 3.9063 | 109.66 KB |       17.01 |
 'Lambda Include'                     | 10            |     4.883 μs |     0.6558 μs |  0.0359 μs |   0.67 |    0.00 |    1 | 0.2594 |   4.26 KB |        0.66 |
 'String Include'                     | 10            |     4.753 μs |     3.0717 μs |  0.1684 μs |   0.65 |    0.02 |    1 | 0.2594 |   4.26 KB |        0.66 |
 'Multi-column ordering'              | 10            |    10.911 μs |     1.6612 μs |  0.0911 μs |   1.50 |    0.01 |    4 | 0.5341 |   8.77 KB |        1.36 |
 'Offset pagination (Skip/Take)'      | 10            |    14.983 μs |    48.4080 μs |  2.6534 μs |   2.06 |    0.32 |    5 | 0.5646 |   9.36 KB |        1.45 |
 'Full specification (all features)'  | 10            |    30.923 μs |    12.4377 μs |  0.6818 μs |   4.25 |    0.08 |    7 | 1.1902 |  19.88 KB |        3.08 |

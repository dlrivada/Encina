
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.93GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.3 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **14.442 μs** |   **1.1228 μs** |  **0.0615 μs** |   **1.00** |    **0.00** |    **3** | **0.0763** |   **6.67 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |    10.677 μs |   0.5638 μs |  0.0309 μs |   0.74 |    0.00 |    2 | 0.0610 |   5.21 KB |        0.78 |
 'Complex predicates (parameterized)' | 2             |    15.591 μs |   1.6522 μs |  0.0906 μs |   1.08 |    0.01 |    3 | 0.0610 |   6.08 KB |        0.91 |
 'Two criteria (AND)'                 | 2             |    15.151 μs |   2.0125 μs |  0.1103 μs |   1.05 |    0.01 |    3 | 0.0610 |   6.08 KB |        0.91 |
 'Five criteria (AND)'                | 2             |    36.180 μs |   3.9848 μs |  0.2184 μs |   2.51 |    0.02 |    5 | 0.1221 |  11.45 KB |        1.72 |
 'Ten criteria (AND)'                 | 2             |    62.788 μs |   9.1493 μs |  0.5015 μs |   4.35 |    0.03 |    6 | 0.2441 |  20.72 KB |        3.11 |
 'Keyset pagination'                  | 2             |    24.026 μs |   2.7164 μs |  0.1489 μs |   1.66 |    0.01 |    4 | 0.1221 |  10.31 KB |        1.55 |
 'Keyset pagination (fresh cursor)'   | 2             | 4,410.155 μs | 463.4822 μs | 25.4050 μs | 305.37 |    1.90 |    7 |      - | 108.98 KB |       16.33 |
 'Lambda Include'                     | 2             |     8.755 μs |   1.6345 μs |  0.0896 μs |   0.61 |    0.01 |    1 | 0.0458 |   4.21 KB |        0.63 |
 'String Include'                     | 2             |     8.725 μs |   0.8820 μs |  0.0483 μs |   0.60 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.63 |
 'Multi-column ordering'              | 2             |    19.940 μs |  12.9687 μs |  0.7109 μs |   1.38 |    0.04 |    4 | 0.0916 |   8.66 KB |        1.30 |
 'Offset pagination (Skip/Take)'      | 2             |    21.068 μs |   2.8026 μs |  0.1536 μs |   1.46 |    0.01 |    4 | 0.0916 |   9.26 KB |        1.39 |
 'Full specification (all features)'  | 2             |    53.418 μs |   0.9284 μs |  0.0509 μs |   3.70 |    0.01 |    6 | 0.1831 |  19.68 KB |        2.95 |
                                      |               |              |             |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **13.519 μs** |   **2.6079 μs** |  **0.1429 μs** |   **1.00** |    **0.00** |    **3** | **0.0763** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |    10.747 μs |   1.4036 μs |  0.0769 μs |   0.80 |    0.01 |    2 | 0.0610 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    64.555 μs |  23.3554 μs |  1.2802 μs |   4.78 |    0.09 |    6 | 0.2441 |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |    15.274 μs |   0.3725 μs |  0.0204 μs |   1.13 |    0.01 |    3 | 0.0610 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    35.929 μs |   3.9707 μs |  0.2176 μs |   2.66 |    0.03 |    5 | 0.1221 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    62.383 μs |   2.3507 μs |  0.1288 μs |   4.61 |    0.04 |    6 | 0.2441 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    23.939 μs |   0.4498 μs |  0.0247 μs |   1.77 |    0.02 |    4 | 0.1221 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 4,398.972 μs | 492.6617 μs | 27.0045 μs | 325.41 |    3.44 |    7 |      - | 109.36 KB |       17.11 |
 'Lambda Include'                     | 10            |     8.676 μs |   0.8016 μs |  0.0439 μs |   0.64 |    0.01 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     8.743 μs |   1.0357 μs |  0.0568 μs |   0.65 |    0.01 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    19.902 μs |   3.1721 μs |  0.1739 μs |   1.47 |    0.02 |    4 | 0.0916 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    20.839 μs |   1.2041 μs |  0.0660 μs |   1.54 |    0.01 |    4 | 0.0916 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    52.575 μs |   3.6622 μs |  0.2007 μs |   3.89 |    0.04 |    6 | 0.1831 |  19.68 KB |        3.08 |

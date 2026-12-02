
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.21GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.39 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error         | StdDev      | Ratio  | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|--------------:|------------:|-------:|--------:|-----:|-------:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |     **7.311 μs** |     **1.4455 μs** |   **0.0792 μs** |   **1.00** |    **0.00** |    **3** | **0.3891** |      **-** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     5.651 μs |     2.5315 μs |   0.1388 μs |   0.77 |    0.02 |    2 | 0.3128 |      - |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |     8.742 μs |     1.2223 μs |   0.0670 μs |   1.20 |    0.01 |    3 | 0.3662 |      - |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |     8.518 μs |     1.2582 μs |   0.0690 μs |   1.17 |    0.01 |    3 | 0.3662 |      - |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    19.734 μs |    21.7827 μs |   1.1940 μs |   2.70 |    0.14 |    5 | 0.6714 |      - |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    36.846 μs |     5.8814 μs |   0.3224 μs |   5.04 |    0.06 |    7 | 1.2207 |      - |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 2             |    12.664 μs |     0.7105 μs |   0.0389 μs |   1.73 |    0.02 |    4 | 0.6256 |      - |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 2             | 2,850.227 μs | 2,054.0286 μs | 112.5882 μs | 389.90 |   13.83 |    8 | 3.9063 |      - | 108.83 KB |       17.03 |
 'Lambda Include'                     | 2             |     4.553 μs |     0.3782 μs |   0.0207 μs |   0.62 |    0.01 |    1 | 0.2518 |      - |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     4.448 μs |     0.8375 μs |   0.0459 μs |   0.61 |    0.01 |    1 | 0.2518 |      - |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    10.572 μs |     1.5568 μs |   0.0853 μs |   1.45 |    0.02 |    4 | 0.5188 |      - |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    11.796 μs |    16.8500 μs |   0.9236 μs |   1.61 |    0.11 |    4 | 0.5646 |      - |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    28.977 μs |     8.9731 μs |   0.4918 μs |   3.96 |    0.07 |    6 | 1.2207 | 0.0305 |  19.98 KB |        3.13 |
                                      |               |              |               |             |        |         |      |        |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |     **6.987 μs** |     **1.7868 μs** |   **0.0979 μs** |   **1.00** |    **0.00** |    **3** | **0.3891** |      **-** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     5.700 μs |     0.7119 μs |   0.0390 μs |   0.82 |    0.01 |    2 | 0.3128 |      - |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    36.623 μs |     4.2393 μs |   0.2324 μs |   5.24 |    0.07 |    8 | 1.2207 |      - |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |     8.527 μs |     1.7221 μs |   0.0944 μs |   1.22 |    0.02 |    4 | 0.3662 |      - |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    19.314 μs |     6.0134 μs |   0.3296 μs |   2.76 |    0.05 |    6 | 0.6714 |      - |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    36.643 μs |     6.1295 μs |   0.3360 μs |   5.25 |    0.08 |    8 | 1.2207 |      - |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    13.028 μs |     6.0508 μs |   0.3317 μs |   1.86 |    0.05 |    5 | 0.6256 |      - |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 2,778.413 μs |   704.4554 μs |  38.6136 μs | 397.72 |    6.82 |    9 | 3.9063 |      - | 109.54 KB |       17.14 |
 'Lambda Include'                     | 10            |     4.687 μs |     0.7142 μs |   0.0391 μs |   0.67 |    0.01 |    1 | 0.2518 |      - |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     4.656 μs |     2.7287 μs |   0.1496 μs |   0.67 |    0.02 |    1 | 0.2518 |      - |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    10.336 μs |     4.3384 μs |   0.2378 μs |   1.48 |    0.03 |    5 | 0.5188 |      - |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    11.092 μs |     5.0029 μs |   0.2742 μs |   1.59 |    0.04 |    5 | 0.5646 |      - |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    29.511 μs |     8.8409 μs |   0.4846 μs |   4.22 |    0.08 |    7 | 1.1902 |      - |  19.68 KB |        3.08 |

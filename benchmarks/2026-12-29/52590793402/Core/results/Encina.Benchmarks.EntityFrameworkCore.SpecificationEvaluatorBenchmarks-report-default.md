
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.09GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.56 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error         | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|--------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **13.081 μs** |     **0.9983 μs** |  **0.0547 μs** |   **1.00** |    **0.00** |    **3** | **0.3967** |   **6.69 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |    10.168 μs |     0.9109 μs |  0.0499 μs |   0.78 |    0.00 |    2 | 0.3052 |   5.21 KB |        0.78 |
 'Complex predicates (parameterized)' | 2             |    15.507 μs |     2.6177 μs |  0.1435 μs |   1.19 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.91 |
 'Two criteria (AND)'                 | 2             |    15.385 μs |     1.2491 μs |  0.0685 μs |   1.18 |    0.01 |    3 | 0.3815 |   6.23 KB |        0.93 |
 'Five criteria (AND)'                | 2             |    35.013 μs |     3.2433 μs |  0.1778 μs |   2.68 |    0.02 |    4 | 0.6714 |  11.45 KB |        1.71 |
 'Ten criteria (AND)'                 | 2             |    63.292 μs |     8.9722 μs |  0.4918 μs |   4.84 |    0.04 |    5 | 1.2207 |  20.72 KB |        3.10 |
 'Keyset pagination'                  | 2             |    23.131 μs |     1.3287 μs |  0.0728 μs |   1.77 |    0.01 |    3 | 0.6104 |  10.31 KB |        1.54 |
 'Keyset pagination (fresh cursor)'   | 2             | 4,090.192 μs | 1,411.6027 μs | 77.3747 μs | 312.68 |    5.25 |    6 |      - | 109.69 KB |       16.40 |
 'Lambda Include'                     | 2             |     8.202 μs |     0.6701 μs |  0.0367 μs |   0.63 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.63 |
 'String Include'                     | 2             |     8.229 μs |     0.2634 μs |  0.0144 μs |   0.63 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.63 |
 'Multi-column ordering'              | 2             |    17.942 μs |     1.8439 μs |  0.1011 μs |   1.37 |    0.01 |    3 | 0.5188 |   8.66 KB |        1.29 |
 'Offset pagination (Skip/Take)'      | 2             |    19.278 μs |     3.3639 μs |  0.1844 μs |   1.47 |    0.01 |    3 | 0.5493 |   9.26 KB |        1.38 |
 'Full specification (all features)'  | 2             |    53.807 μs |     6.3305 μs |  0.3470 μs |   4.11 |    0.03 |    5 | 1.1597 |  19.84 KB |        2.97 |
                                      |               |              |               |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **13.325 μs** |     **1.2582 μs** |  **0.0690 μs** |   **1.00** |    **0.00** |    **2** | **0.3815** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |    10.502 μs |     0.7440 μs |  0.0408 μs |   0.79 |    0.00 |    1 | 0.3052 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    64.306 μs |    10.8795 μs |  0.5963 μs |   4.83 |    0.04 |    5 | 1.2207 |  20.88 KB |        3.27 |
 'Two criteria (AND)'                 | 10            |    15.445 μs |     4.7652 μs |  0.2612 μs |   1.16 |    0.02 |    2 | 0.3662 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    33.652 μs |     5.8011 μs |  0.3180 μs |   2.53 |    0.02 |    4 | 0.6714 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    63.244 μs |     9.5580 μs |  0.5239 μs |   4.75 |    0.04 |    5 | 1.2207 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    23.436 μs |     5.4734 μs |  0.3000 μs |   1.76 |    0.02 |    3 | 0.6409 |  10.63 KB |        1.66 |
 'Keyset pagination (fresh cursor)'   | 10            | 4,143.090 μs |   693.9481 μs | 38.0376 μs | 310.94 |    2.84 |    6 |      - | 108.58 KB |       16.99 |
 'Lambda Include'                     | 10            |     8.787 μs |     0.7071 μs |  0.0388 μs |   0.66 |    0.00 |    1 | 0.2747 |   4.51 KB |        0.71 |
 'String Include'                     | 10            |     8.593 μs |     1.2051 μs |  0.0661 μs |   0.64 |    0.01 |    1 | 0.2441 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    17.784 μs |     2.1868 μs |  0.1199 μs |   1.33 |    0.01 |    2 | 0.5188 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    19.535 μs |     2.0060 μs |  0.1100 μs |   1.47 |    0.01 |    2 | 0.5493 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    52.742 μs |     7.0554 μs |  0.3867 μs |   3.96 |    0.03 |    5 | 1.2207 |  19.99 KB |        3.13 |

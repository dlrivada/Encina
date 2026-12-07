
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.95GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.08 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **10.077 μs** |   **0.7096 μs** |  **0.0389 μs** |   **1.00** |    **0.00** |    **2** | **0.0763** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     8.016 μs |   0.2781 μs |  0.0152 μs |   0.80 |    0.00 |    1 | 0.0610 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    11.793 μs |   0.5838 μs |  0.0320 μs |   1.17 |    0.00 |    2 | 0.0610 |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    11.929 μs |   0.1908 μs |  0.0105 μs |   1.18 |    0.00 |    2 | 0.0610 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    26.546 μs |   1.2496 μs |  0.0685 μs |   2.63 |    0.01 |    4 | 0.1221 |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    46.430 μs |   0.4907 μs |  0.0269 μs |   4.61 |    0.02 |    5 | 0.2441 |  20.87 KB |        3.27 |
 'Keyset pagination'                  | 2             |    18.363 μs |   0.7644 μs |  0.0419 μs |   1.82 |    0.01 |    3 | 0.1221 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,347.734 μs | 189.1595 μs | 10.3685 μs | 332.22 |    1.42 |    6 |      - | 108.62 KB |       17.00 |
 'Lambda Include'                     | 2             |     6.612 μs |   0.1215 μs |  0.0067 μs |   0.66 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     6.714 μs |   0.1588 μs |  0.0087 μs |   0.67 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    15.052 μs |   0.6097 μs |  0.0334 μs |   1.49 |    0.01 |    3 | 0.0916 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    16.805 μs |   0.8933 μs |  0.0490 μs |   1.67 |    0.01 |    3 | 0.0916 |   9.55 KB |        1.50 |
 'Full specification (all features)'  | 2             |    39.389 μs |   1.0500 μs |  0.0576 μs |   3.91 |    0.01 |    5 | 0.1831 |  19.68 KB |        3.08 |
                                      |               |              |             |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **10.622 μs** |   **0.3376 μs** |  **0.0185 μs** |   **1.00** |    **0.00** |    **3** | **0.0763** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     8.070 μs |   0.4185 μs |  0.0229 μs |   0.76 |    0.00 |    2 | 0.0610 |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    45.923 μs |   1.2111 μs |  0.0664 μs |   4.32 |    0.01 |    6 | 0.2441 |  20.72 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |    11.528 μs |   0.2444 μs |  0.0134 μs |   1.09 |    0.00 |    3 | 0.0610 |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    26.766 μs |   0.8999 μs |  0.0493 μs |   2.52 |    0.01 |    5 | 0.1221 |   11.6 KB |        1.82 |
 'Ten criteria (AND)'                 | 10            |    45.681 μs |   3.7918 μs |  0.2078 μs |   4.30 |    0.02 |    6 | 0.2441 |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 10            |    17.944 μs |   1.1766 μs |  0.0645 μs |   1.69 |    0.01 |    4 | 0.1221 |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,358.404 μs | 110.9505 μs |  6.0816 μs | 316.17 |    0.69 |    7 |      - | 108.97 KB |       17.05 |
 'Lambda Include'                     | 10            |     6.704 μs |   0.0594 μs |  0.0033 μs |   0.63 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'String Include'                     | 10            |     6.714 μs |   0.1563 μs |  0.0086 μs |   0.63 |    0.00 |    1 | 0.0458 |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 10            |    14.627 μs |   0.5205 μs |  0.0285 μs |   1.38 |    0.00 |    4 | 0.0916 |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 10            |    15.588 μs |   0.6615 μs |  0.0363 μs |   1.47 |    0.00 |    4 | 0.0916 |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 10            |    38.638 μs |   1.2708 μs |  0.0697 μs |   3.64 |    0.01 |    6 | 0.1831 |  19.68 KB |        3.08 |


BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.52GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.19 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

 Method                               | CriteriaCount | Mean         | Error      | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|-----------:|-----------:|-------:|--------:|-----:|-------:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |     **6.891 μs** |  **0.0708 μs** |  **0.0993 μs** |   **1.00** |    **0.00** |    **3** | **0.3891** |      **-** |   **6.39 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     5.504 μs |  0.0726 μs |  0.1017 μs |   0.80 |    0.02 |    2 | 0.3128 |      - |   5.21 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |     7.910 μs |  0.0871 μs |  0.1277 μs |   1.15 |    0.02 |    4 | 0.3662 |      - |   6.08 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |     7.992 μs |  0.1031 μs |  0.1445 μs |   1.16 |    0.03 |    4 | 0.3662 |      - |   6.08 KB |        0.95 |
 'Five criteria (AND)'                | 2             |    18.530 μs |  0.2022 μs |  0.2834 μs |   2.69 |    0.06 |    8 | 0.6714 |      - |  11.45 KB |        1.79 |
 'Ten criteria (AND)'                 | 2             |    35.855 μs |  0.4639 μs |  0.6653 μs |   5.20 |    0.12 |   10 | 1.2207 |      - |  20.72 KB |        3.24 |
 'Keyset pagination'                  | 2             |    12.064 μs |  0.0985 μs |  0.1381 μs |   1.75 |    0.03 |    7 | 0.6256 |      - |  10.31 KB |        1.61 |
 'Keyset pagination (fresh cursor)'   | 2             | 2,769.601 μs | 26.0143 μs | 34.7284 μs | 401.97 |    7.53 |   11 | 3.9063 |      - | 109.76 KB |       17.18 |
 'Lambda Include'                     | 2             |     4.411 μs |  0.0288 μs |  0.0394 μs |   0.64 |    0.01 |    1 | 0.2518 |      - |   4.21 KB |        0.66 |
 'String Include'                     | 2             |     4.444 μs |  0.0249 μs |  0.0349 μs |   0.65 |    0.01 |    1 | 0.2518 |      - |   4.21 KB |        0.66 |
 'Multi-column ordering'              | 2             |    10.077 μs |  0.0888 μs |  0.1216 μs |   1.46 |    0.03 |    5 | 0.5188 |      - |   8.66 KB |        1.35 |
 'Offset pagination (Skip/Take)'      | 2             |    10.582 μs |  0.1169 μs |  0.1714 μs |   1.54 |    0.03 |    6 | 0.5646 |      - |   9.26 KB |        1.45 |
 'Full specification (all features)'  | 2             |    28.075 μs |  0.2735 μs |  0.3834 μs |   4.07 |    0.08 |    9 | 1.2207 | 0.0305 |  20.14 KB |        3.15 |
                                      |               |              |            |            |        |         |      |        |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |     **6.897 μs** |  **0.1607 μs** |  **0.2253 μs** |   **1.00** |    **0.00** |    **3** | **0.3967** |      **-** |    **6.5 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     5.685 μs |  0.0716 μs |  0.1050 μs |   0.83 |    0.03 |    2 | 0.3128 |      - |   5.21 KB |        0.80 |
 'Complex predicates (parameterized)' | 10            |    35.516 μs |  0.4145 μs |  0.6075 μs |   5.15 |    0.19 |   10 | 1.2817 |      - |  21.02 KB |        3.23 |
 'Two criteria (AND)'                 | 10            |     7.961 μs |  0.0571 μs |  0.0781 μs |   1.16 |    0.04 |    4 | 0.3662 |      - |   6.08 KB |        0.94 |
 'Five criteria (AND)'                | 10            |    18.590 μs |  0.2756 μs |  0.3772 μs |   2.70 |    0.10 |    8 | 0.6714 |      - |  11.45 KB |        1.76 |
 'Ten criteria (AND)'                 | 10            |    35.278 μs |  0.2771 μs |  0.4062 μs |   5.12 |    0.17 |   10 | 1.2207 |      - |  20.72 KB |        3.19 |
 'Keyset pagination'                  | 10            |    12.631 μs |  0.2316 μs |  0.3322 μs |   1.83 |    0.08 |    7 | 0.6409 |      - |  10.61 KB |        1.63 |
 'Keyset pagination (fresh cursor)'   | 10            | 2,788.305 μs | 26.9452 μs | 38.6441 μs | 404.67 |   14.05 |   11 | 3.9063 |      - | 109.53 KB |       16.85 |
 'Lambda Include'                     | 10            |     4.539 μs |  0.0756 μs |  0.1108 μs |   0.66 |    0.03 |    1 | 0.2518 |      - |   4.21 KB |        0.65 |
 'String Include'                     | 10            |     4.473 μs |  0.0364 μs |  0.0523 μs |   0.65 |    0.02 |    1 | 0.2518 |      - |   4.21 KB |        0.65 |
 'Multi-column ordering'              | 10            |    10.052 μs |  0.1049 μs |  0.1504 μs |   1.46 |    0.05 |    5 | 0.5188 |      - |   8.66 KB |        1.33 |
 'Offset pagination (Skip/Take)'      | 10            |    10.786 μs |  0.1679 μs |  0.2298 μs |   1.57 |    0.06 |    6 | 0.5646 |      - |   9.26 KB |        1.42 |
 'Full specification (all features)'  | 10            |    27.938 μs |  0.3738 μs |  0.5361 μs |   4.05 |    0.15 |    9 | 1.1902 |      - |  19.84 KB |        3.05 |

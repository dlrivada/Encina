
BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                               | CriteriaCount | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
------------------------------------- |-------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
 **'Simple Where (single criterion)'**    | **2**             |    **11.393 μs** |   **0.4053 μs** |  **0.0222 μs** |   **1.00** |    **0.00** |    **3** | **0.3815** |   **6.45 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 2             |     9.318 μs |   0.3760 μs |  0.0206 μs |   0.82 |    0.00 |    2 | 0.3204 |   5.26 KB |        0.82 |
 'Complex predicates (parameterized)' | 2             |    13.501 μs |   1.7968 μs |  0.0985 μs |   1.19 |    0.01 |    3 | 0.3662 |   6.14 KB |        0.95 |
 'Two criteria (AND)'                 | 2             |    13.622 μs |   1.5628 μs |  0.0857 μs |   1.20 |    0.01 |    3 | 0.3815 |   6.44 KB |        1.00 |
 'Five criteria (AND)'                | 2             |    29.528 μs |   0.4615 μs |  0.0253 μs |   2.59 |    0.00 |    5 | 0.7019 |  11.71 KB |        1.82 |
 'Ten criteria (AND)'                 | 2             |    55.362 μs |   2.3066 μs |  0.1264 μs |   4.86 |    0.01 |    6 | 1.2207 |  20.91 KB |        3.24 |
 'Keyset pagination'                  | 2             |    20.499 μs |   1.2729 μs |  0.0698 μs |   1.80 |    0.01 |    4 | 0.6104 |  10.43 KB |        1.62 |
 'Keyset pagination (fresh cursor)'   | 2             | 3,256.217 μs | 959.7343 μs | 52.6063 μs | 285.81 |    4.03 |    7 | 3.9063 | 109.04 KB |       16.92 |
 'Lambda Include'                     | 2             |     7.310 μs |   0.3335 μs |  0.0183 μs |   0.64 |    0.00 |    1 | 0.2594 |   4.26 KB |        0.66 |
 'String Include'                     | 2             |     7.176 μs |   0.7137 μs |  0.0391 μs |   0.63 |    0.00 |    1 | 0.2594 |   4.26 KB |        0.66 |
 'Multi-column ordering'              | 2             |    16.362 μs |   1.7560 μs |  0.0963 μs |   1.44 |    0.01 |    3 | 0.5188 |   8.77 KB |        1.36 |
 'Offset pagination (Skip/Take)'      | 2             |    17.000 μs |   0.7221 μs |  0.0396 μs |   1.49 |    0.00 |    3 | 0.5493 |   9.36 KB |        1.45 |
 'Full specification (all features)'  | 2             |    47.302 μs |   3.5561 μs |  0.1949 μs |   4.15 |    0.02 |    6 | 1.1597 |  19.88 KB |        3.08 |
                                      |               |              |             |            |        |         |      |        |           |             |
 **'Simple Where (single criterion)'**    | **10**            |    **11.654 μs** |   **2.1012 μs** |  **0.1152 μs** |   **1.00** |    **0.01** |    **3** | **0.3815** |   **6.45 KB** |        **1.00** |
 'Direct LINQ Where (baseline)'       | 10            |     9.355 μs |   2.2023 μs |  0.1207 μs |   0.80 |    0.01 |    2 | 0.3204 |   5.26 KB |        0.82 |
 'Complex predicates (parameterized)' | 10            |    54.887 μs |   5.6220 μs |  0.3082 μs |   4.71 |    0.05 |    7 | 1.2207 |  20.91 KB |        3.24 |
 'Two criteria (AND)'                 | 10            |    13.147 μs |   0.3890 μs |  0.0213 μs |   1.13 |    0.01 |    3 | 0.3662 |   6.14 KB |        0.95 |
 'Five criteria (AND)'                | 10            |    29.274 μs |   2.2025 μs |  0.1207 μs |   2.51 |    0.02 |    6 | 0.7019 |  11.55 KB |        1.79 |
 'Ten criteria (AND)'                 | 10            |    55.708 μs |   1.6538 μs |  0.0907 μs |   4.78 |    0.04 |    7 | 1.2207 |  20.91 KB |        3.24 |
 'Keyset pagination'                  | 10            |    20.431 μs |   0.6145 μs |  0.0337 μs |   1.75 |    0.02 |    5 | 0.6104 |  10.43 KB |        1.62 |
 'Keyset pagination (fresh cursor)'   | 10            | 3,234.553 μs | 263.0998 μs | 14.4214 μs | 277.56 |    2.60 |    8 | 3.9063 | 109.08 KB |       16.92 |
 'Lambda Include'                     | 10            |     7.036 μs |   0.6217 μs |  0.0341 μs |   0.60 |    0.01 |    1 | 0.2594 |   4.26 KB |        0.66 |
 'String Include'                     | 10            |     7.064 μs |   0.3018 μs |  0.0165 μs |   0.61 |    0.01 |    1 | 0.2594 |   4.26 KB |        0.66 |
 'Multi-column ordering'              | 10            |    16.173 μs |   1.7687 μs |  0.0970 μs |   1.39 |    0.01 |    4 | 0.5188 |   8.77 KB |        1.36 |
 'Offset pagination (Skip/Take)'      | 10            |    17.083 μs |   5.2991 μs |  0.2905 μs |   1.47 |    0.02 |    4 | 0.5493 |   9.36 KB |        1.45 |
 'Full specification (all features)'  | 10            |    45.824 μs |   0.7174 μs |  0.0393 μs |   3.93 |    0.03 |    7 | 1.2207 |  20.04 KB |        3.11 |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.97 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | CriteriaCount | Mean        | Error      | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |-------------- |------------:|-----------:|----------:|-------:|--------:|-----:|-------:|----------:|------------:|
| **&#39;Simple Where (single criterion)&#39;**    | **2**             |    **21.27 μs** |   **0.805 μs** |  **0.044 μs** |   **1.00** |    **0.00** |    **3** | **0.3662** |   **6.39 KB** |        **1.00** |
| &#39;Direct LINQ Where (baseline)&#39;       | 2             |    15.40 μs |   3.610 μs |  0.198 μs |   0.72 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
| &#39;Complex predicates (parameterized)&#39; | 2             |    22.40 μs |   0.632 μs |  0.035 μs |   1.05 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Two criteria (AND)&#39;                 | 2             |    23.26 μs |  10.858 μs |  0.595 μs |   1.09 |    0.02 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Five criteria (AND)&#39;                | 2             |    47.54 μs |   0.499 μs |  0.027 μs |   2.23 |    0.00 |    5 | 0.6714 |  11.45 KB |        1.79 |
| &#39;Ten criteria (AND)&#39;                 | 2             |    83.94 μs |   2.177 μs |  0.119 μs |   3.95 |    0.01 |    6 | 1.2207 |  20.72 KB |        3.24 |
| &#39;Keyset pagination&#39;                  | 2             |    38.74 μs |   5.312 μs |  0.291 μs |   1.82 |    0.01 |    4 | 0.6104 |  10.61 KB |        1.66 |
| &#39;Keyset pagination (fresh cursor)&#39;   | 2             | 4,223.35 μs | 731.311 μs | 40.086 μs | 198.55 |    1.67 |    7 |      - | 109.42 KB |       17.12 |
| &#39;Lambda Include&#39;                     | 2             |    10.43 μs |   0.404 μs |  0.022 μs |   0.49 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;String Include&#39;                     | 2             |    10.71 μs |   1.138 μs |  0.062 μs |   0.50 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;Multi-column ordering&#39;              | 2             |    23.74 μs |   4.510 μs |  0.247 μs |   1.12 |    0.01 |    3 | 0.5188 |   8.66 KB |        1.35 |
| &#39;Offset pagination (Skip/Take)&#39;      | 2             |    28.33 μs |   4.360 μs |  0.239 μs |   1.33 |    0.01 |    3 | 0.5493 |   9.26 KB |        1.45 |
| &#39;Full specification (all features)&#39;  | 2             |    82.55 μs |   9.203 μs |  0.504 μs |   3.88 |    0.02 |    6 | 1.0986 |  19.68 KB |        3.08 |
|                                      |               |             |            |           |        |         |      |        |           |             |
| **&#39;Simple Where (single criterion)&#39;**    | **10**            |    **20.48 μs** |   **0.973 μs** |  **0.053 μs** |   **1.00** |    **0.00** |    **3** | **0.3662** |   **6.39 KB** |        **1.00** |
| &#39;Direct LINQ Where (baseline)&#39;       | 10            |    16.01 μs |   1.440 μs |  0.079 μs |   0.78 |    0.00 |    2 | 0.3052 |   5.21 KB |        0.82 |
| &#39;Complex predicates (parameterized)&#39; | 10            |    83.46 μs |  12.516 μs |  0.686 μs |   4.07 |    0.03 |    7 | 1.2207 |  20.72 KB |        3.24 |
| &#39;Two criteria (AND)&#39;                 | 10            |    22.97 μs |   0.506 μs |  0.028 μs |   1.12 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Five criteria (AND)&#39;                | 10            |    46.48 μs |   2.739 μs |  0.150 μs |   2.27 |    0.01 |    6 | 0.6714 |  11.45 KB |        1.79 |
| &#39;Ten criteria (AND)&#39;                 | 10            |    83.76 μs |   4.440 μs |  0.243 μs |   4.09 |    0.01 |    7 | 1.2207 |  20.72 KB |        3.24 |
| &#39;Keyset pagination&#39;                  | 10            |    37.89 μs |   1.137 μs |  0.062 μs |   1.85 |    0.00 |    5 | 0.6104 |  10.31 KB |        1.61 |
| &#39;Keyset pagination (fresh cursor)&#39;   | 10            | 4,219.21 μs | 568.410 μs | 31.156 μs | 205.97 |    1.40 |    8 |      - | 109.34 KB |       17.11 |
| &#39;Lambda Include&#39;                     | 10            |    11.13 μs |   0.654 μs |  0.036 μs |   0.54 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;String Include&#39;                     | 10            |    11.16 μs |   0.491 μs |  0.027 μs |   0.54 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;Multi-column ordering&#39;              | 10            |    23.40 μs |   1.943 μs |  0.107 μs |   1.14 |    0.01 |    3 | 0.5188 |   8.66 KB |        1.35 |
| &#39;Offset pagination (Skip/Take)&#39;      | 10            |    28.74 μs |   1.296 μs |  0.071 μs |   1.40 |    0.00 |    4 | 0.5493 |   9.26 KB |        1.45 |
| &#39;Full specification (all features)&#39;  | 10            |    82.08 μs |   5.086 μs |  0.279 μs |   4.01 |    0.01 |    7 | 1.0986 |  19.68 KB |        3.08 |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.19GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.92 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | CriteriaCount | Mean        | Error      | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |-------------- |------------:|-----------:|----------:|-------:|--------:|-----:|-------:|----------:|------------:|
| **&#39;Simple Where (single criterion)&#39;**    | **2**             |    **20.70 μs** |   **3.398 μs** |  **0.186 μs** |   **1.00** |    **0.00** |    **3** | **0.3662** |   **6.39 KB** |        **1.00** |
| &#39;Direct LINQ Where (baseline)&#39;       | 2             |    16.24 μs |   2.040 μs |  0.112 μs |   0.78 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
| &#39;Complex predicates (parameterized)&#39; | 2             |    22.51 μs |   0.677 μs |  0.037 μs |   1.09 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Two criteria (AND)&#39;                 | 2             |    23.19 μs |   1.374 μs |  0.075 μs |   1.12 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Five criteria (AND)&#39;                | 2             |    46.63 μs |   7.098 μs |  0.389 μs |   2.25 |    0.02 |    5 | 0.6714 |  11.45 KB |        1.79 |
| &#39;Ten criteria (AND)&#39;                 | 2             |    85.77 μs |  19.894 μs |  1.090 μs |   4.14 |    0.06 |    6 | 1.2207 |  20.72 KB |        3.24 |
| &#39;Keyset pagination&#39;                  | 2             |    38.35 μs |   3.493 μs |  0.191 μs |   1.85 |    0.02 |    4 | 0.6104 |  10.31 KB |        1.61 |
| &#39;Keyset pagination (fresh cursor)&#39;   | 2             | 4,279.23 μs | 835.299 μs | 45.786 μs | 206.78 |    2.50 |    7 |      - |  109.6 KB |       17.15 |
| &#39;Lambda Include&#39;                     | 2             |    10.62 μs |   0.458 μs |  0.025 μs |   0.51 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;String Include&#39;                     | 2             |    10.75 μs |   0.048 μs |  0.003 μs |   0.52 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;Multi-column ordering&#39;              | 2             |    24.70 μs |   2.040 μs |  0.112 μs |   1.19 |    0.01 |    3 | 0.5188 |   8.95 KB |        1.40 |
| &#39;Offset pagination (Skip/Take)&#39;      | 2             |    28.21 μs |   0.783 μs |  0.043 μs |   1.36 |    0.01 |    3 | 0.5493 |   9.26 KB |        1.45 |
| &#39;Full specification (all features)&#39;  | 2             |    84.87 μs |   6.920 μs |  0.379 μs |   4.10 |    0.04 |    6 | 1.0986 |  19.83 KB |        3.10 |
|                                      |               |             |            |           |        |         |      |        |           |             |
| **&#39;Simple Where (single criterion)&#39;**    | **10**            |    **20.46 μs** |   **0.656 μs** |  **0.036 μs** |   **1.00** |    **0.00** |    **3** | **0.3662** |   **6.39 KB** |        **1.00** |
| &#39;Direct LINQ Where (baseline)&#39;       | 10            |    16.01 μs |   1.089 μs |  0.060 μs |   0.78 |    0.00 |    2 | 0.3052 |   5.21 KB |        0.82 |
| &#39;Complex predicates (parameterized)&#39; | 10            |    88.25 μs |  21.946 μs |  1.203 μs |   4.31 |    0.05 |    7 | 1.2207 |  20.72 KB |        3.24 |
| &#39;Two criteria (AND)&#39;                 | 10            |    22.82 μs |   0.784 μs |  0.043 μs |   1.11 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Five criteria (AND)&#39;                | 10            |    48.28 μs |   2.929 μs |  0.161 μs |   2.36 |    0.01 |    6 | 0.6714 |  11.45 KB |        1.79 |
| &#39;Ten criteria (AND)&#39;                 | 10            |    86.21 μs |  13.527 μs |  0.741 μs |   4.21 |    0.03 |    7 | 1.2207 |  20.72 KB |        3.24 |
| &#39;Keyset pagination&#39;                  | 10            |    38.30 μs |   1.102 μs |  0.060 μs |   1.87 |    0.00 |    5 | 0.6104 |  10.31 KB |        1.61 |
| &#39;Keyset pagination (fresh cursor)&#39;   | 10            | 4,295.92 μs | 908.365 μs | 49.791 μs | 209.94 |    2.13 |    8 |      - | 108.64 KB |       17.00 |
| &#39;Lambda Include&#39;                     | 10            |    10.80 μs |   3.253 μs |  0.178 μs |   0.53 |    0.01 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;String Include&#39;                     | 10            |    11.03 μs |   0.961 μs |  0.053 μs |   0.54 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;Multi-column ordering&#39;              | 10            |    23.41 μs |   0.355 μs |  0.019 μs |   1.14 |    0.00 |    3 | 0.5188 |   8.66 KB |        1.35 |
| &#39;Offset pagination (Skip/Take)&#39;      | 10            |    30.21 μs |   0.476 μs |  0.026 μs |   1.48 |    0.00 |    4 | 0.5798 |   9.57 KB |        1.50 |
| &#39;Full specification (all features)&#39;  | 10            |    84.14 μs |  12.220 μs |  0.670 μs |   4.11 |    0.03 |    7 | 1.0986 |  19.68 KB |        3.08 |

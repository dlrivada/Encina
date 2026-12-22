```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.93 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | CriteriaCount | Mean        | Error      | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |-------------- |------------:|-----------:|----------:|-------:|--------:|-----:|-------:|----------:|------------:|
| **&#39;Simple Where (single criterion)&#39;**    | **2**             |    **19.85 μs** |   **0.312 μs** |  **0.017 μs** |   **1.00** |    **0.00** |    **3** | **0.3662** |   **6.39 KB** |        **1.00** |
| &#39;Direct LINQ Where (baseline)&#39;       | 2             |    16.35 μs |   1.220 μs |  0.067 μs |   0.82 |    0.00 |    2 | 0.3052 |   5.21 KB |        0.82 |
| &#39;Complex predicates (parameterized)&#39; | 2             |    23.08 μs |   0.953 μs |  0.052 μs |   1.16 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Two criteria (AND)&#39;                 | 2             |    22.87 μs |   1.985 μs |  0.109 μs |   1.15 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Five criteria (AND)&#39;                | 2             |    48.35 μs |   4.478 μs |  0.245 μs |   2.44 |    0.01 |    6 | 0.6714 |  11.45 KB |        1.79 |
| &#39;Ten criteria (AND)&#39;                 | 2             |    85.70 μs |   3.882 μs |  0.213 μs |   4.32 |    0.01 |    7 | 1.2207 |  20.87 KB |        3.27 |
| &#39;Keyset pagination&#39;                  | 2             |    39.62 μs |   7.141 μs |  0.391 μs |   2.00 |    0.02 |    5 | 0.6104 |  10.63 KB |        1.66 |
| &#39;Keyset pagination (fresh cursor)&#39;   | 2             | 4,211.77 μs | 371.982 μs | 20.390 μs | 212.20 |    0.90 |    8 |      - | 108.64 KB |       17.00 |
| &#39;Lambda Include&#39;                     | 2             |    11.04 μs |   1.382 μs |  0.076 μs |   0.56 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;String Include&#39;                     | 2             |    10.85 μs |   0.715 μs |  0.039 μs |   0.55 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;Multi-column ordering&#39;              | 2             |    23.91 μs |  11.955 μs |  0.655 μs |   1.20 |    0.03 |    3 | 0.5188 |   8.66 KB |        1.35 |
| &#39;Offset pagination (Skip/Take)&#39;      | 2             |    28.78 μs |   4.047 μs |  0.222 μs |   1.45 |    0.01 |    4 | 0.5493 |   9.26 KB |        1.45 |
| &#39;Full specification (all features)&#39;  | 2             |    83.09 μs |   4.955 μs |  0.272 μs |   4.19 |    0.01 |    7 | 1.0986 |  19.68 KB |        3.08 |
|                                      |               |             |            |           |        |         |      |        |           |             |
| **&#39;Simple Where (single criterion)&#39;**    | **10**            |    **21.57 μs** |   **1.442 μs** |  **0.079 μs** |   **1.00** |    **0.00** |    **3** | **0.3967** |   **6.67 KB** |        **1.00** |
| &#39;Direct LINQ Where (baseline)&#39;       | 10            |    15.59 μs |   1.915 μs |  0.105 μs |   0.72 |    0.00 |    2 | 0.3052 |   5.21 KB |        0.78 |
| &#39;Complex predicates (parameterized)&#39; | 10            |    86.63 μs |   6.455 μs |  0.354 μs |   4.02 |    0.02 |    6 | 1.2207 |  20.72 KB |        3.11 |
| &#39;Two criteria (AND)&#39;                 | 10            |    22.74 μs |   0.595 μs |  0.033 μs |   1.05 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.91 |
| &#39;Five criteria (AND)&#39;                | 10            |    48.64 μs |   4.842 μs |  0.265 μs |   2.25 |    0.01 |    5 | 0.6714 |  11.45 KB |        1.72 |
| &#39;Ten criteria (AND)&#39;                 | 10            |    86.52 μs |   7.433 μs |  0.407 μs |   4.01 |    0.02 |    6 | 1.2207 |  20.72 KB |        3.11 |
| &#39;Keyset pagination&#39;                  | 10            |    38.78 μs |   2.346 μs |  0.129 μs |   1.80 |    0.01 |    4 | 0.6104 |  10.31 KB |        1.55 |
| &#39;Keyset pagination (fresh cursor)&#39;   | 10            | 4,185.17 μs | 424.420 μs | 23.264 μs | 194.01 |    1.12 |    7 |      - |  108.6 KB |       16.28 |
| &#39;Lambda Include&#39;                     | 10            |    11.11 μs |   0.403 μs |  0.022 μs |   0.51 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.63 |
| &#39;String Include&#39;                     | 10            |    10.96 μs |   0.834 μs |  0.046 μs |   0.51 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.63 |
| &#39;Multi-column ordering&#39;              | 10            |    23.57 μs |   0.796 μs |  0.044 μs |   1.09 |    0.00 |    3 | 0.5188 |   8.66 KB |        1.30 |
| &#39;Offset pagination (Skip/Take)&#39;      | 10            |    27.65 μs |   1.348 μs |  0.074 μs |   1.28 |    0.01 |    3 | 0.5493 |   9.26 KB |        1.39 |
| &#39;Full specification (all features)&#39;  | 10            |    84.09 μs |   5.799 μs |  0.318 μs |   3.90 |    0.02 |    6 | 1.0986 |  19.68 KB |        2.95 |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.06 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | CriteriaCount | Mean        | Error      | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |-------------- |------------:|-----------:|----------:|-------:|--------:|-----:|-------:|----------:|------------:|
| **&#39;Simple Where (single criterion)&#39;**    | **2**             |    **20.31 μs** |   **0.811 μs** |  **0.044 μs** |   **1.00** |    **0.00** |    **3** | **0.3662** |   **6.39 KB** |        **1.00** |
| &#39;Direct LINQ Where (baseline)&#39;       | 2             |    16.00 μs |   1.861 μs |  0.102 μs |   0.79 |    0.00 |    2 | 0.3052 |   5.21 KB |        0.82 |
| &#39;Complex predicates (parameterized)&#39; | 2             |    22.28 μs |   1.179 μs |  0.065 μs |   1.10 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Two criteria (AND)&#39;                 | 2             |    22.08 μs |   1.328 μs |  0.073 μs |   1.09 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Five criteria (AND)&#39;                | 2             |    45.97 μs |   1.180 μs |  0.065 μs |   2.26 |    0.01 |    5 | 0.6714 |  11.45 KB |        1.79 |
| &#39;Ten criteria (AND)&#39;                 | 2             |    82.26 μs |   5.941 μs |  0.326 μs |   4.05 |    0.02 |    6 | 1.2207 |  20.72 KB |        3.24 |
| &#39;Keyset pagination&#39;                  | 2             |    36.97 μs |   2.974 μs |  0.163 μs |   1.82 |    0.01 |    4 | 0.6104 |  10.31 KB |        1.61 |
| &#39;Keyset pagination (fresh cursor)&#39;   | 2             | 4,155.54 μs | 271.748 μs | 14.895 μs | 204.57 |    0.74 |    7 |      - | 108.64 KB |       17.00 |
| &#39;Lambda Include&#39;                     | 2             |    10.73 μs |   0.544 μs |  0.030 μs |   0.53 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;String Include&#39;                     | 2             |    10.85 μs |   0.597 μs |  0.033 μs |   0.53 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;Multi-column ordering&#39;              | 2             |    23.55 μs |   1.452 μs |  0.080 μs |   1.16 |    0.00 |    3 | 0.5188 |   8.66 KB |        1.35 |
| &#39;Offset pagination (Skip/Take)&#39;      | 2             |    27.35 μs |   3.050 μs |  0.167 μs |   1.35 |    0.01 |    3 | 0.5493 |   9.26 KB |        1.45 |
| &#39;Full specification (all features)&#39;  | 2             |    81.76 μs |  10.197 μs |  0.559 μs |   4.02 |    0.03 |    6 | 1.0986 |  19.84 KB |        3.10 |
|                                      |               |             |            |           |        |         |      |        |           |             |
| **&#39;Simple Where (single criterion)&#39;**    | **10**            |    **20.49 μs** |   **0.570 μs** |  **0.031 μs** |   **1.00** |    **0.00** |    **3** | **0.3662** |   **6.39 KB** |        **1.00** |
| &#39;Direct LINQ Where (baseline)&#39;       | 10            |    15.47 μs |   1.112 μs |  0.061 μs |   0.75 |    0.00 |    2 | 0.3052 |   5.21 KB |        0.82 |
| &#39;Complex predicates (parameterized)&#39; | 10            |    84.14 μs |   4.804 μs |  0.263 μs |   4.11 |    0.01 |    6 | 1.2207 |  20.72 KB |        3.24 |
| &#39;Two criteria (AND)&#39;                 | 10            |    22.40 μs |   1.710 μs |  0.094 μs |   1.09 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Five criteria (AND)&#39;                | 10            |    47.74 μs |   4.713 μs |  0.258 μs |   2.33 |    0.01 |    5 | 0.6714 |  11.45 KB |        1.79 |
| &#39;Ten criteria (AND)&#39;                 | 10            |    88.05 μs |  51.720 μs |  2.835 μs |   4.30 |    0.12 |    6 | 1.2207 |  21.02 KB |        3.29 |
| &#39;Keyset pagination&#39;                  | 10            |    36.78 μs |   2.471 μs |  0.135 μs |   1.80 |    0.01 |    4 | 0.6104 |  10.31 KB |        1.61 |
| &#39;Keyset pagination (fresh cursor)&#39;   | 10            | 4,146.30 μs | 576.168 μs | 31.582 μs | 202.36 |    1.36 |    7 |      - |  109.6 KB |       17.15 |
| &#39;Lambda Include&#39;                     | 10            |    10.73 μs |   0.899 μs |  0.049 μs |   0.52 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;String Include&#39;                     | 10            |    10.69 μs |   1.427 μs |  0.078 μs |   0.52 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;Multi-column ordering&#39;              | 10            |    23.76 μs |   1.566 μs |  0.086 μs |   1.16 |    0.00 |    3 | 0.5188 |   8.66 KB |        1.35 |
| &#39;Offset pagination (Skip/Take)&#39;      | 10            |    27.54 μs |   1.361 μs |  0.075 μs |   1.34 |    0.00 |    3 | 0.5493 |   9.26 KB |        1.45 |
| &#39;Full specification (all features)&#39;  | 10            |    81.74 μs |   9.198 μs |  0.504 μs |   3.99 |    0.02 |    6 | 1.0986 |  19.68 KB |        3.08 |

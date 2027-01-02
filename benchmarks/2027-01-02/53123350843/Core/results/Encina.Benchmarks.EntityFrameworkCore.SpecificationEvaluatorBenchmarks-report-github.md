```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.55 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | CriteriaCount | Mean        | Error      | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |-------------- |------------:|-----------:|----------:|-------:|--------:|-----:|-------:|----------:|------------:|
| **&#39;Simple Where (single criterion)&#39;**    | **2**             |    **20.84 μs** |   **4.208 μs** |  **0.231 μs** |   **1.00** |    **0.00** |    **3** | **0.3662** |   **6.39 KB** |        **1.00** |
| &#39;Direct LINQ Where (baseline)&#39;       | 2             |    15.88 μs |   1.561 μs |  0.086 μs |   0.76 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
| &#39;Complex predicates (parameterized)&#39; | 2             |    22.42 μs |   2.660 μs |  0.146 μs |   1.08 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Two criteria (AND)&#39;                 | 2             |    23.06 μs |   2.075 μs |  0.114 μs |   1.11 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Five criteria (AND)&#39;                | 2             |    47.94 μs |   4.549 μs |  0.249 μs |   2.30 |    0.02 |    6 | 0.6714 |  11.45 KB |        1.79 |
| &#39;Ten criteria (AND)&#39;                 | 2             |    84.13 μs |   2.173 μs |  0.119 μs |   4.04 |    0.04 |    7 | 1.2207 |  20.72 KB |        3.24 |
| &#39;Keyset pagination&#39;                  | 2             |    38.97 μs |   1.839 μs |  0.101 μs |   1.87 |    0.02 |    5 | 0.6104 |  10.31 KB |        1.61 |
| &#39;Keyset pagination (fresh cursor)&#39;   | 2             | 4,199.42 μs | 615.214 μs | 33.722 μs | 201.57 |    2.38 |    8 |      - |  108.9 KB |       17.04 |
| &#39;Lambda Include&#39;                     | 2             |    10.78 μs |   1.275 μs |  0.070 μs |   0.52 |    0.01 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;String Include&#39;                     | 2             |    10.82 μs |   0.955 μs |  0.052 μs |   0.52 |    0.01 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;Multi-column ordering&#39;              | 2             |    23.45 μs |   0.450 μs |  0.025 μs |   1.13 |    0.01 |    3 | 0.5188 |   8.66 KB |        1.35 |
| &#39;Offset pagination (Skip/Take)&#39;      | 2             |    28.30 μs |   1.622 μs |  0.089 μs |   1.36 |    0.01 |    4 | 0.5493 |   9.26 KB |        1.45 |
| &#39;Full specification (all features)&#39;  | 2             |    84.39 μs |  10.246 μs |  0.562 μs |   4.05 |    0.05 |    7 | 1.2207 |  19.98 KB |        3.13 |
|                                      |               |             |            |           |        |         |      |        |           |             |
| **&#39;Simple Where (single criterion)&#39;**    | **10**            |    **20.47 μs** |   **1.003 μs** |  **0.055 μs** |   **1.00** |    **0.00** |    **3** | **0.3662** |   **6.39 KB** |        **1.00** |
| &#39;Direct LINQ Where (baseline)&#39;       | 10            |    16.79 μs |   1.779 μs |  0.098 μs |   0.82 |    0.00 |    2 | 0.3052 |   5.21 KB |        0.82 |
| &#39;Complex predicates (parameterized)&#39; | 10            |    83.61 μs |  10.628 μs |  0.583 μs |   4.08 |    0.03 |    7 | 1.2207 |  20.72 KB |        3.24 |
| &#39;Two criteria (AND)&#39;                 | 10            |    22.30 μs |   0.722 μs |  0.040 μs |   1.09 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Five criteria (AND)&#39;                | 10            |    46.64 μs |   2.835 μs |  0.155 μs |   2.28 |    0.01 |    6 | 0.6714 |  11.45 KB |        1.79 |
| &#39;Ten criteria (AND)&#39;                 | 10            |    83.82 μs |   7.404 μs |  0.406 μs |   4.09 |    0.02 |    7 | 1.2207 |  20.72 KB |        3.24 |
| &#39;Keyset pagination&#39;                  | 10            |    38.52 μs |   1.829 μs |  0.100 μs |   1.88 |    0.01 |    5 | 0.6104 |  10.31 KB |        1.61 |
| &#39;Keyset pagination (fresh cursor)&#39;   | 10            | 4,175.22 μs | 387.269 μs | 21.228 μs | 203.94 |    1.02 |    8 |      - | 108.34 KB |       16.95 |
| &#39;Lambda Include&#39;                     | 10            |    11.22 μs |   0.886 μs |  0.049 μs |   0.55 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;String Include&#39;                     | 10            |    10.99 μs |   0.586 μs |  0.032 μs |   0.54 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;Multi-column ordering&#39;              | 10            |    23.43 μs |   1.300 μs |  0.071 μs |   1.14 |    0.00 |    3 | 0.5188 |   8.66 KB |        1.35 |
| &#39;Offset pagination (Skip/Take)&#39;      | 10            |    28.72 μs |   1.367 μs |  0.075 μs |   1.40 |    0.00 |    4 | 0.5493 |   9.26 KB |        1.45 |
| &#39;Full specification (all features)&#39;  | 10            |    82.91 μs |   5.766 μs |  0.316 μs |   4.05 |    0.02 |    7 | 1.2207 |  19.99 KB |        3.13 |

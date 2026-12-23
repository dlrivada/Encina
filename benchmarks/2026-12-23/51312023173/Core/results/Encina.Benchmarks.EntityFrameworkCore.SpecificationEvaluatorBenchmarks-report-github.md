```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.95 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | CriteriaCount | Mean        | Error      | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |-------------- |------------:|-----------:|----------:|-------:|--------:|-----:|-------:|----------:|------------:|
| **&#39;Simple Where (single criterion)&#39;**    | **2**             |    **20.08 μs** |   **0.416 μs** |  **0.023 μs** |   **1.00** |    **0.00** |    **3** | **0.3662** |   **6.39 KB** |        **1.00** |
| &#39;Direct LINQ Where (baseline)&#39;       | 2             |    14.77 μs |   1.418 μs |  0.078 μs |   0.74 |    0.00 |    2 | 0.3052 |   5.21 KB |        0.82 |
| &#39;Complex predicates (parameterized)&#39; | 2             |    23.22 μs |   3.161 μs |  0.173 μs |   1.16 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Two criteria (AND)&#39;                 | 2             |    23.14 μs |   2.970 μs |  0.163 μs |   1.15 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Five criteria (AND)&#39;                | 2             |    47.84 μs |   4.073 μs |  0.223 μs |   2.38 |    0.01 |    5 | 0.6714 |  11.45 KB |        1.79 |
| &#39;Ten criteria (AND)&#39;                 | 2             |    85.68 μs |   9.220 μs |  0.505 μs |   4.27 |    0.02 |    6 | 1.2207 |  20.88 KB |        3.27 |
| &#39;Keyset pagination&#39;                  | 2             |    38.31 μs |   1.878 μs |  0.103 μs |   1.91 |    0.00 |    4 | 0.6104 |  10.31 KB |        1.61 |
| &#39;Keyset pagination (fresh cursor)&#39;   | 2             | 4,195.70 μs | 517.929 μs | 28.389 μs | 208.96 |    1.24 |    7 |      - | 109.12 KB |       17.08 |
| &#39;Lambda Include&#39;                     | 2             |    11.27 μs |   0.240 μs |  0.013 μs |   0.56 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;String Include&#39;                     | 2             |    10.77 μs |   0.463 μs |  0.025 μs |   0.54 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;Multi-column ordering&#39;              | 2             |    23.82 μs |   6.988 μs |  0.383 μs |   1.19 |    0.02 |    3 | 0.5188 |   8.66 KB |        1.35 |
| &#39;Offset pagination (Skip/Take)&#39;      | 2             |    27.76 μs |   3.204 μs |  0.176 μs |   1.38 |    0.01 |    3 | 0.5493 |   9.26 KB |        1.45 |
| &#39;Full specification (all features)&#39;  | 2             |    85.72 μs |  12.276 μs |  0.673 μs |   4.27 |    0.03 |    6 | 1.0986 |  19.84 KB |        3.10 |
|                                      |               |             |            |           |        |         |      |        |           |             |
| **&#39;Simple Where (single criterion)&#39;**    | **10**            |    **21.07 μs** |   **2.899 μs** |  **0.159 μs** |   **1.00** |    **0.00** |    **3** | **0.3662** |   **6.39 KB** |        **1.00** |
| &#39;Direct LINQ Where (baseline)&#39;       | 10            |    16.62 μs |   0.502 μs |  0.028 μs |   0.79 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
| &#39;Complex predicates (parameterized)&#39; | 10            |    84.99 μs |   4.656 μs |  0.255 μs |   4.03 |    0.03 |    7 | 1.2207 |  20.72 KB |        3.24 |
| &#39;Two criteria (AND)&#39;                 | 10            |    22.60 μs |   2.346 μs |  0.129 μs |   1.07 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Five criteria (AND)&#39;                | 10            |    47.42 μs |   4.360 μs |  0.239 μs |   2.25 |    0.02 |    6 | 0.6714 |  11.45 KB |        1.79 |
| &#39;Ten criteria (AND)&#39;                 | 10            |    85.38 μs |   6.326 μs |  0.347 μs |   4.05 |    0.03 |    7 | 1.2207 |  20.72 KB |        3.24 |
| &#39;Keyset pagination&#39;                  | 10            |    38.55 μs |   2.339 μs |  0.128 μs |   1.83 |    0.01 |    5 | 0.6104 |  10.31 KB |        1.61 |
| &#39;Keyset pagination (fresh cursor)&#39;   | 10            | 4,171.96 μs | 317.483 μs | 17.402 μs | 198.06 |    1.47 |    8 |      - | 108.81 KB |       17.03 |
| &#39;Lambda Include&#39;                     | 10            |    10.62 μs |   0.661 μs |  0.036 μs |   0.50 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;String Include&#39;                     | 10            |    11.07 μs |   1.363 μs |  0.075 μs |   0.53 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;Multi-column ordering&#39;              | 10            |    23.90 μs |   1.509 μs |  0.083 μs |   1.13 |    0.01 |    3 | 0.5188 |   8.66 KB |        1.35 |
| &#39;Offset pagination (Skip/Take)&#39;      | 10            |    29.42 μs |   0.933 μs |  0.051 μs |   1.40 |    0.01 |    4 | 0.5493 |   9.26 KB |        1.45 |
| &#39;Full specification (all features)&#39;  | 10            |    83.36 μs |   8.611 μs |  0.472 μs |   3.96 |    0.03 |    7 | 1.0986 |  19.68 KB |        3.08 |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.9 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | CriteriaCount | Mean        | Error        | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |-------------- |------------:|-------------:|----------:|-------:|--------:|-----:|-------:|----------:|------------:|
| **&#39;Simple Where (single criterion)&#39;**    | **2**             |    **20.58 μs** |     **1.347 μs** |  **0.074 μs** |   **1.00** |    **0.00** |    **3** | **0.3662** |   **6.39 KB** |        **1.00** |
| &#39;Direct LINQ Where (baseline)&#39;       | 2             |    15.52 μs |     2.370 μs |  0.130 μs |   0.75 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
| &#39;Complex predicates (parameterized)&#39; | 2             |    22.62 μs |     0.314 μs |  0.017 μs |   1.10 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Two criteria (AND)&#39;                 | 2             |    23.25 μs |     1.385 μs |  0.076 μs |   1.13 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Five criteria (AND)&#39;                | 2             |    47.52 μs |     1.658 μs |  0.091 μs |   2.31 |    0.01 |    5 | 0.6714 |  11.45 KB |        1.79 |
| &#39;Ten criteria (AND)&#39;                 | 2             |    86.76 μs |     3.815 μs |  0.209 μs |   4.22 |    0.02 |    6 | 1.2207 |  20.72 KB |        3.24 |
| &#39;Keyset pagination&#39;                  | 2             |    37.43 μs |     4.295 μs |  0.235 μs |   1.82 |    0.01 |    4 | 0.6104 |  10.31 KB |        1.61 |
| &#39;Keyset pagination (fresh cursor)&#39;   | 2             | 4,286.72 μs | 1,688.252 μs | 92.539 μs | 208.27 |    3.95 |    7 |      - | 109.03 KB |       17.06 |
| &#39;Lambda Include&#39;                     | 2             |    11.31 μs |     0.234 μs |  0.013 μs |   0.55 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;String Include&#39;                     | 2             |    10.70 μs |     0.495 μs |  0.027 μs |   0.52 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;Multi-column ordering&#39;              | 2             |    23.63 μs |     2.183 μs |  0.120 μs |   1.15 |    0.01 |    3 | 0.5188 |   8.66 KB |        1.35 |
| &#39;Offset pagination (Skip/Take)&#39;      | 2             |    27.65 μs |     1.578 μs |  0.086 μs |   1.34 |    0.01 |    3 | 0.5493 |   9.26 KB |        1.45 |
| &#39;Full specification (all features)&#39;  | 2             |    82.69 μs |     9.441 μs |  0.517 μs |   4.02 |    0.03 |    6 | 1.0986 |  19.68 KB |        3.08 |
|                                      |               |             |              |           |        |         |      |        |           |             |
| **&#39;Simple Where (single criterion)&#39;**    | **10**            |    **21.05 μs** |     **1.606 μs** |  **0.088 μs** |   **1.00** |    **0.00** |    **3** | **0.3662** |   **6.39 KB** |        **1.00** |
| &#39;Direct LINQ Where (baseline)&#39;       | 10            |    17.04 μs |     2.414 μs |  0.132 μs |   0.81 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
| &#39;Complex predicates (parameterized)&#39; | 10            |    85.01 μs |     1.963 μs |  0.108 μs |   4.04 |    0.02 |    7 | 1.2207 |  20.72 KB |        3.24 |
| &#39;Two criteria (AND)&#39;                 | 10            |    23.28 μs |     0.866 μs |  0.047 μs |   1.11 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Five criteria (AND)&#39;                | 10            |    48.12 μs |     6.502 μs |  0.356 μs |   2.29 |    0.02 |    6 | 0.6714 |  11.59 KB |        1.81 |
| &#39;Ten criteria (AND)&#39;                 | 10            |    85.95 μs |     3.127 μs |  0.171 μs |   4.08 |    0.02 |    7 | 1.2207 |  20.88 KB |        3.27 |
| &#39;Keyset pagination&#39;                  | 10            |    37.77 μs |     1.084 μs |  0.059 μs |   1.79 |    0.01 |    5 | 0.6104 |  10.31 KB |        1.61 |
| &#39;Keyset pagination (fresh cursor)&#39;   | 10            | 4,206.85 μs |   477.147 μs | 26.154 μs | 199.90 |    1.30 |    8 |      - | 109.22 KB |       17.09 |
| &#39;Lambda Include&#39;                     | 10            |    10.77 μs |     1.117 μs |  0.061 μs |   0.51 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;String Include&#39;                     | 10            |    10.63 μs |     0.781 μs |  0.043 μs |   0.51 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;Multi-column ordering&#39;              | 10            |    23.59 μs |     1.227 μs |  0.067 μs |   1.12 |    0.00 |    3 | 0.5188 |   8.66 KB |        1.35 |
| &#39;Offset pagination (Skip/Take)&#39;      | 10            |    28.85 μs |     0.242 μs |  0.013 μs |   1.37 |    0.01 |    4 | 0.5493 |   9.26 KB |        1.45 |
| &#39;Full specification (all features)&#39;  | 10            |    87.23 μs |    11.011 μs |  0.604 μs |   4.14 |    0.03 |    7 | 1.0986 |  19.83 KB |        3.10 |

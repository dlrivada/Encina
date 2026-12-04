```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.4 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | CriteriaCount | Mean        | Error      | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |-------------- |------------:|-----------:|----------:|-------:|--------:|-----:|-------:|----------:|------------:|
| **&#39;Simple Where (single criterion)&#39;**    | **2**             |    **21.23 μs** |   **0.403 μs** |  **0.022 μs** |   **1.00** |    **0.00** |    **3** | **0.3662** |   **6.39 KB** |        **1.00** |
| &#39;Direct LINQ Where (baseline)&#39;       | 2             |    16.74 μs |   2.242 μs |  0.123 μs |   0.79 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
| &#39;Complex predicates (parameterized)&#39; | 2             |    22.77 μs |   3.651 μs |  0.200 μs |   1.07 |    0.01 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Two criteria (AND)&#39;                 | 2             |    23.69 μs |   0.864 μs |  0.047 μs |   1.12 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Five criteria (AND)&#39;                | 2             |    50.22 μs |  24.313 μs |  1.333 μs |   2.37 |    0.05 |    5 | 0.6714 |  11.45 KB |        1.79 |
| &#39;Ten criteria (AND)&#39;                 | 2             |    84.96 μs |   4.048 μs |  0.222 μs |   4.00 |    0.01 |    6 | 1.2207 |  20.72 KB |        3.24 |
| &#39;Keyset pagination&#39;                  | 2             |    38.46 μs |   2.599 μs |  0.142 μs |   1.81 |    0.01 |    4 | 0.6104 |  10.31 KB |        1.61 |
| &#39;Keyset pagination (fresh cursor)&#39;   | 2             | 4,127.96 μs | 375.280 μs | 20.570 μs | 194.44 |    0.86 |    7 |      - | 109.09 KB |       17.07 |
| &#39;Lambda Include&#39;                     | 2             |    10.80 μs |   0.955 μs |  0.052 μs |   0.51 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;String Include&#39;                     | 2             |    11.15 μs |   0.335 μs |  0.018 μs |   0.53 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;Multi-column ordering&#39;              | 2             |    23.61 μs |   0.188 μs |  0.010 μs |   1.11 |    0.00 |    3 | 0.5188 |   8.66 KB |        1.35 |
| &#39;Offset pagination (Skip/Take)&#39;      | 2             |    28.23 μs |   0.500 μs |  0.027 μs |   1.33 |    0.00 |    3 | 0.5493 |   9.26 KB |        1.45 |
| &#39;Full specification (all features)&#39;  | 2             |    82.57 μs |   4.776 μs |  0.262 μs |   3.89 |    0.01 |    6 | 1.0986 |  19.68 KB |        3.08 |
|                                      |               |             |            |           |        |         |      |        |           |             |
| **&#39;Simple Where (single criterion)&#39;**    | **10**            |    **21.16 μs** |   **0.530 μs** |  **0.029 μs** |   **1.00** |    **0.00** |    **3** | **0.3662** |   **6.39 KB** |        **1.00** |
| &#39;Direct LINQ Where (baseline)&#39;       | 10            |    16.35 μs |   1.310 μs |  0.072 μs |   0.77 |    0.00 |    2 | 0.3052 |   5.32 KB |        0.83 |
| &#39;Complex predicates (parameterized)&#39; | 10            |    85.02 μs |   9.257 μs |  0.507 μs |   4.02 |    0.02 |    7 | 1.2207 |  20.72 KB |        3.24 |
| &#39;Two criteria (AND)&#39;                 | 10            |    24.33 μs |  16.452 μs |  0.902 μs |   1.15 |    0.04 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Five criteria (AND)&#39;                | 10            |    48.76 μs |   4.196 μs |  0.230 μs |   2.30 |    0.01 |    6 | 0.6714 |  11.45 KB |        1.79 |
| &#39;Ten criteria (AND)&#39;                 | 10            |    84.18 μs |   7.585 μs |  0.416 μs |   3.98 |    0.02 |    7 | 1.2207 |  20.72 KB |        3.24 |
| &#39;Keyset pagination&#39;                  | 10            |    40.28 μs |   4.374 μs |  0.240 μs |   1.90 |    0.01 |    5 | 0.6104 |  10.61 KB |        1.66 |
| &#39;Keyset pagination (fresh cursor)&#39;   | 10            | 4,185.37 μs | 426.262 μs | 23.365 μs | 197.75 |    0.98 |    8 |      - | 109.43 KB |       17.12 |
| &#39;Lambda Include&#39;                     | 10            |    10.89 μs |   0.348 μs |  0.019 μs |   0.51 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;String Include&#39;                     | 10            |    11.02 μs |   0.141 μs |  0.008 μs |   0.52 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;Multi-column ordering&#39;              | 10            |    23.86 μs |   0.342 μs |  0.019 μs |   1.13 |    0.00 |    3 | 0.5188 |   8.66 KB |        1.35 |
| &#39;Offset pagination (Skip/Take)&#39;      | 10            |    28.99 μs |   1.618 μs |  0.089 μs |   1.37 |    0.00 |    4 | 0.5493 |   9.26 KB |        1.45 |
| &#39;Full specification (all features)&#39;  | 10            |    84.12 μs |   6.879 μs |  0.377 μs |   3.97 |    0.02 |    7 | 1.0986 |  19.84 KB |        3.10 |

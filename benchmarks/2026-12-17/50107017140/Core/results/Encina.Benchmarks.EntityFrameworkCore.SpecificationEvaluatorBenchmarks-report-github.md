```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.3 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | CriteriaCount | Mean        | Error      | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |-------------- |------------:|-----------:|----------:|-------:|--------:|-----:|-------:|----------:|------------:|
| **&#39;Simple Where (single criterion)&#39;**    | **2**             |    **19.74 μs** |   **1.021 μs** |  **0.056 μs** |   **1.00** |    **0.00** |    **2** | **0.3662** |   **6.39 KB** |        **1.00** |
| &#39;Direct LINQ Where (baseline)&#39;       | 2             |    16.79 μs |   0.362 μs |  0.020 μs |   0.85 |    0.00 |    2 | 0.3052 |   5.21 KB |        0.82 |
| &#39;Complex predicates (parameterized)&#39; | 2             |    22.53 μs |   0.164 μs |  0.009 μs |   1.14 |    0.00 |    2 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Two criteria (AND)&#39;                 | 2             |    22.78 μs |   0.252 μs |  0.014 μs |   1.15 |    0.00 |    2 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Five criteria (AND)&#39;                | 2             |    47.57 μs |   4.189 μs |  0.230 μs |   2.41 |    0.01 |    5 | 0.6714 |  11.45 KB |        1.79 |
| &#39;Ten criteria (AND)&#39;                 | 2             |    83.13 μs |   1.105 μs |  0.061 μs |   4.21 |    0.01 |    6 | 1.2207 |  20.72 KB |        3.24 |
| &#39;Keyset pagination&#39;                  | 2             |    38.20 μs |   6.065 μs |  0.332 μs |   1.93 |    0.02 |    4 | 0.6104 |  10.31 KB |        1.61 |
| &#39;Keyset pagination (fresh cursor)&#39;   | 2             | 4,156.45 μs | 277.797 μs | 15.227 μs | 210.55 |    0.84 |    7 |      - | 108.89 KB |       17.04 |
| &#39;Lambda Include&#39;                     | 2             |    10.53 μs |   0.435 μs |  0.024 μs |   0.53 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;String Include&#39;                     | 2             |    10.40 μs |   0.225 μs |  0.012 μs |   0.53 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;Multi-column ordering&#39;              | 2             |    23.41 μs |   2.898 μs |  0.159 μs |   1.19 |    0.01 |    2 | 0.5188 |   8.66 KB |        1.35 |
| &#39;Offset pagination (Skip/Take)&#39;      | 2             |    28.35 μs |   2.375 μs |  0.130 μs |   1.44 |    0.01 |    3 | 0.5493 |   9.26 KB |        1.45 |
| &#39;Full specification (all features)&#39;  | 2             |    82.89 μs |  10.301 μs |  0.565 μs |   4.20 |    0.03 |    6 | 1.0986 |  19.83 KB |        3.10 |
|                                      |               |             |            |           |        |         |      |        |           |             |
| **&#39;Simple Where (single criterion)&#39;**    | **10**            |    **20.55 μs** |   **1.840 μs** |  **0.101 μs** |   **1.00** |    **0.00** |    **3** | **0.3662** |   **6.39 KB** |        **1.00** |
| &#39;Direct LINQ Where (baseline)&#39;       | 10            |    15.99 μs |   3.828 μs |  0.210 μs |   0.78 |    0.01 |    2 | 0.3052 |   5.21 KB |        0.82 |
| &#39;Complex predicates (parameterized)&#39; | 10            |    83.64 μs |   4.042 μs |  0.222 μs |   4.07 |    0.02 |    7 | 1.2207 |  20.72 KB |        3.24 |
| &#39;Two criteria (AND)&#39;                 | 10            |    22.71 μs |   0.640 μs |  0.035 μs |   1.11 |    0.00 |    3 | 0.3662 |   6.08 KB |        0.95 |
| &#39;Five criteria (AND)&#39;                | 10            |    47.10 μs |   2.644 μs |  0.145 μs |   2.29 |    0.01 |    6 | 0.6714 |  11.45 KB |        1.79 |
| &#39;Ten criteria (AND)&#39;                 | 10            |    83.26 μs |   5.326 μs |  0.292 μs |   4.05 |    0.02 |    7 | 1.2207 |  20.87 KB |        3.27 |
| &#39;Keyset pagination&#39;                  | 10            |    36.85 μs |   0.469 μs |  0.026 μs |   1.79 |    0.01 |    5 | 0.6104 |  10.31 KB |        1.61 |
| &#39;Keyset pagination (fresh cursor)&#39;   | 10            | 4,158.53 μs | 451.842 μs | 24.767 μs | 202.40 |    1.35 |    8 |      - | 109.86 KB |       17.19 |
| &#39;Lambda Include&#39;                     | 10            |    10.65 μs |   0.808 μs |  0.044 μs |   0.52 |    0.00 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;String Include&#39;                     | 10            |    10.58 μs |   2.143 μs |  0.117 μs |   0.52 |    0.01 |    1 | 0.2441 |   4.21 KB |        0.66 |
| &#39;Multi-column ordering&#39;              | 10            |    22.97 μs |   1.047 μs |  0.057 μs |   1.12 |    0.01 |    3 | 0.5188 |   8.66 KB |        1.35 |
| &#39;Offset pagination (Skip/Take)&#39;      | 10            |    27.65 μs |   2.468 μs |  0.135 μs |   1.35 |    0.01 |    4 | 0.5493 |   9.26 KB |        1.45 |
| &#39;Full specification (all features)&#39;  | 10            |    81.83 μs |  16.903 μs |  0.927 μs |   3.98 |    0.04 |    7 | 1.0986 |  19.68 KB |        3.08 |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.37GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.57 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                                | ShardCount | ItemsPerShard | Mean         | Error        | StdDev      | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------------ |----------- |-------------- |-------------:|-------------:|------------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **10**            |  **36,596.7 ns** |  **6,307.28 ns** |   **345.72 ns** | **1.000** |    **0.00** |    **2** | **0.0610** |      **-** |    **6531 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 10            |     246.0 ns |     12.06 ns |     0.66 ns | 0.007 |    0.00 |    1 | 0.0043 |      - |     376 B |        0.06 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 10            |  39,690.6 ns |  3,402.62 ns |   186.51 ns | 1.085 |    0.01 |    2 | 0.0610 |      - |    6842 B |        1.05 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 10            |  37,364.5 ns |  4,732.18 ns |   259.39 ns | 1.021 |    0.01 |    2 | 0.0610 |      - |    6531 B |        1.00 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 10            |  37,566.7 ns |  3,290.47 ns |   180.36 ns | 1.027 |    0.01 |    2 | 0.0610 |      - |    6531 B |        1.00 |
|                                                       |            |               |              |              |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **100**           |  **77,759.5 ns** | **16,247.40 ns** |   **890.57 ns** | **1.000** |    **0.00** |    **2** | **0.2441** | **0.1221** |   **22726 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 100           |     391.5 ns |    445.94 ns |    24.44 ns | 0.005 |    0.00 |    1 | 0.0300 |      - |    2536 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 100           |  76,227.0 ns |  6,490.53 ns |   355.77 ns | 0.980 |    0.01 |    2 | 0.2441 | 0.1221 |   23037 B |        1.01 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 100           |  76,267.7 ns |  8,570.07 ns |   469.75 ns | 0.981 |    0.01 |    2 | 0.2441 | 0.1221 |   23677 B |        1.04 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 100           |  88,830.1 ns | 16,411.25 ns |   899.56 ns | 1.142 |    0.02 |    2 | 0.2441 | 0.1221 |   22726 B |        1.00 |
|                                                       |            |               |              |              |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **10**            |  **64,229.1 ns** | **16,645.10 ns** |   **912.37 ns** |  **1.00** |    **0.00** |    **2** | **0.1221** |      **-** |   **19716 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 10            |   1,179.8 ns |    521.65 ns |    28.59 ns |  0.02 |    0.00 |    1 | 0.0248 |      - |    2136 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 10            |  63,740.3 ns | 15,209.11 ns |   833.66 ns |  0.99 |    0.02 |    2 | 0.1221 |      - |   20028 B |        1.02 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 10            |  66,107.7 ns | 12,459.22 ns |   682.93 ns |  1.03 |    0.02 |    2 | 0.2441 | 0.1221 |   20680 B |        1.05 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 10            |  75,291.8 ns | 14,909.95 ns |   817.26 ns |  1.17 |    0.02 |    2 | 0.1221 |      - |   19716 B |        1.00 |
|                                                       |            |               |              |              |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **100**           | **496,398.1 ns** | **39,164.66 ns** | **2,146.75 ns** | **1.000** |    **0.00** |    **2** | **0.9766** |      **-** |  **154709 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 100           |   2,020.0 ns |    408.04 ns |    22.37 ns | 0.004 |    0.00 |    1 | 0.2403 | 0.0153 |   20136 B |        0.13 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 100           | 488,169.4 ns | 43,416.20 ns | 2,379.79 ns | 0.983 |    0.01 |    2 | 1.4648 | 0.9766 |  155035 B |        1.00 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 100           | 513,322.5 ns | 59,914.29 ns | 3,284.10 ns | 1.034 |    0.01 |    2 | 0.9766 |      - |  155661 B |        1.01 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 100           | 721,777.1 ns | 36,238.01 ns | 1,986.33 ns | 1.454 |    0.01 |    3 | 0.9766 |      - |  154709 B |        1.00 |

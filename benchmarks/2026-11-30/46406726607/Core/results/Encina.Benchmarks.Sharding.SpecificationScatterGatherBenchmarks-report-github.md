```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.18GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                                | ShardCount | ItemsPerShard | Mean         | Error        | StdDev      | Ratio | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------------ |----------- |-------------- |-------------:|-------------:|------------:|------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **10**            |  **29,954.0 ns** |  **2,797.16 ns** |   **153.32 ns** | **1.000** |    **2** | **0.0610** |      **-** |    **6539 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 10            |     269.8 ns |     24.71 ns |     1.35 ns | 0.009 |    1 | 0.0043 |      - |     376 B |        0.06 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 10            |  32,009.6 ns |  2,489.92 ns |   136.48 ns | 1.069 |    2 | 0.0610 |      - |    6850 B |        1.05 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 10            |  29,522.8 ns |  4,535.44 ns |   248.60 ns | 0.986 |    2 | 0.0610 |      - |    6539 B |        1.00 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 10            |  30,849.9 ns |  1,774.41 ns |    97.26 ns | 1.030 |    2 | 0.0610 |      - |    6539 B |        1.00 |
|                                                       |            |               |              |              |             |       |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **100**           |  **67,060.8 ns** |    **446.53 ns** |    **24.48 ns** | **1.000** |    **2** | **0.2441** | **0.1221** |   **22734 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 100           |     390.8 ns |     75.04 ns |     4.11 ns | 0.006 |    1 | 0.0300 |      - |    2536 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 100           |  69,193.0 ns |  3,211.05 ns |   176.01 ns | 1.032 |    2 | 0.2441 | 0.1221 |   23045 B |        1.01 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 100           |  68,632.9 ns |  3,847.81 ns |   210.91 ns | 1.023 |    2 | 0.2441 | 0.1221 |   23685 B |        1.04 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 100           |  82,759.6 ns |  6,293.99 ns |   344.99 ns | 1.234 |    2 | 0.2441 | 0.1221 |   22734 B |        1.00 |
|                                                       |            |               |              |              |             |       |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **10**            |  **55,799.2 ns** |  **4,286.08 ns** |   **234.93 ns** |  **1.00** |    **2** | **0.1831** | **0.1221** |   **19739 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 10            |   1,236.4 ns |    509.01 ns |    27.90 ns |  0.02 |    1 | 0.0248 |      - |    2136 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 10            |  58,986.3 ns |  5,282.92 ns |   289.57 ns |  1.06 |    2 | 0.1831 | 0.1221 |   20050 B |        1.02 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 10            |  59,421.6 ns |  4,379.95 ns |   240.08 ns |  1.06 |    2 | 0.2441 | 0.1221 |   20688 B |        1.05 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 10            |  68,919.8 ns |  7,912.70 ns |   433.72 ns |  1.24 |    2 | 0.1221 |      - |   19724 B |        1.00 |
|                                                       |            |               |              |              |             |       |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **100**           | **471,890.9 ns** | **13,662.16 ns** |   **748.87 ns** | **1.000** |    **2** | **1.4648** | **0.9766** |  **154731 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 100           |   2,337.7 ns |  1,704.08 ns |    93.41 ns | 0.005 |    1 | 0.2403 | 0.0153 |   20136 B |        0.13 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 100           | 472,574.8 ns | 16,918.49 ns |   927.36 ns | 1.001 |    2 | 1.4648 | 0.9766 |  155043 B |        1.00 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 100           | 473,735.0 ns | 47,243.04 ns | 2,589.55 ns | 1.004 |    2 | 1.4648 | 0.9766 |  155683 B |        1.01 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 100           | 718,221.5 ns | 21,378.55 ns | 1,171.83 ns | 1.522 |    3 | 0.9766 |      - |  154717 B |        1.00 |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.18 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                                | ShardCount | ItemsPerShard | Mean         | Error        | StdDev      | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------------ |----------- |-------------- |-------------:|-------------:|------------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **10**            |  **38,051.0 ns** |  **2,999.74 ns** |   **164.43 ns** | **1.000** |    **0.00** |    **2** | **0.0610** |      **-** |    **6531 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 10            |     249.6 ns |     31.63 ns |     1.73 ns | 0.007 |    0.00 |    1 | 0.0043 |      - |     376 B |        0.06 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 10            |  38,737.4 ns |  1,096.70 ns |    60.11 ns | 1.018 |    0.00 |    2 | 0.0610 |      - |    6842 B |        1.05 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 10            |  37,452.2 ns |  7,470.63 ns |   409.49 ns | 0.984 |    0.01 |    2 | 0.0610 |      - |    6531 B |        1.00 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 10            |  38,698.1 ns |  1,536.75 ns |    84.23 ns | 1.017 |    0.00 |    2 | 0.0610 |      - |    6531 B |        1.00 |
|                                                       |            |               |              |              |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **100**           |  **76,953.6 ns** | **13,424.61 ns** |   **735.85 ns** | **1.000** |    **0.00** |    **2** | **0.2441** | **0.1221** |   **22726 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 100           |     486.5 ns |    131.76 ns |     7.22 ns | 0.006 |    0.00 |    1 | 0.0296 |      - |    2536 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 100           |  79,262.7 ns | 22,921.40 ns | 1,256.40 ns | 1.030 |    0.02 |    2 | 0.2441 | 0.1221 |   23037 B |        1.01 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 100           |  79,115.4 ns | 48,096.20 ns | 2,636.31 ns | 1.028 |    0.03 |    2 | 0.2441 | 0.1221 |   23677 B |        1.04 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 100           |  89,318.8 ns |  3,520.65 ns |   192.98 ns | 1.161 |    0.01 |    2 | 0.2441 | 0.1221 |   22726 B |        1.00 |
|                                                       |            |               |              |              |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **10**            |  **63,532.2 ns** |  **8,329.20 ns** |   **456.55 ns** |  **1.00** |    **0.00** |    **2** | **0.1221** |      **-** |   **19716 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 10            |   1,199.6 ns |    306.60 ns |    16.81 ns |  0.02 |    0.00 |    1 | 0.0248 |      - |    2136 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 10            |  63,850.1 ns |  2,747.54 ns |   150.60 ns |  1.01 |    0.01 |    2 | 0.1221 |      - |   20028 B |        1.02 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 10            |  67,417.7 ns |  5,441.30 ns |   298.26 ns |  1.06 |    0.01 |    2 | 0.2441 | 0.1221 |   20680 B |        1.05 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 10            |  75,841.1 ns |  5,006.17 ns |   274.41 ns |  1.19 |    0.01 |    2 | 0.1221 |      - |   19716 B |        1.00 |
|                                                       |            |               |              |              |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **100**           | **492,245.9 ns** | **15,158.33 ns** |   **830.88 ns** | **1.000** |    **0.00** |    **2** | **0.9766** |      **-** |  **154709 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 100           |   2,884.1 ns |  1,690.10 ns |    92.64 ns | 0.006 |    0.00 |    1 | 0.2403 | 0.0153 |   20136 B |        0.13 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 100           | 495,210.8 ns | 18,208.02 ns |   998.04 ns | 1.006 |    0.00 |    2 | 0.9766 |      - |  155021 B |        1.00 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 100           | 491,842.3 ns | 28,493.74 ns | 1,561.84 ns | 0.999 |    0.00 |    2 | 0.9766 |      - |  155661 B |        1.01 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 100           | 728,068.8 ns | 45,583.20 ns | 2,498.57 ns | 1.479 |    0.00 |    3 | 0.9766 |      - |  154709 B |        1.00 |

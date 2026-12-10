```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.27GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.71 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                                | ShardCount | ItemsPerShard | Mean         | Error         | StdDev      | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------------ |----------- |-------------- |-------------:|--------------:|------------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **10**            |  **37,168.9 ns** |   **3,834.25 ns** |   **210.17 ns** | **1.000** |    **0.00** |    **2** | **0.0610** |      **-** |    **6531 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 10            |     255.6 ns |       5.60 ns |     0.31 ns | 0.007 |    0.00 |    1 | 0.0043 |      - |     376 B |        0.06 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 10            |  39,172.4 ns |   3,531.85 ns |   193.59 ns | 1.054 |    0.01 |    2 | 0.0610 |      - |    6842 B |        1.05 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 10            |  37,274.3 ns |   5,077.24 ns |   278.30 ns | 1.003 |    0.01 |    2 | 0.0610 |      - |    6531 B |        1.00 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 10            |  38,330.9 ns |   3,979.47 ns |   218.13 ns | 1.031 |    0.01 |    2 | 0.0610 |      - |    6531 B |        1.00 |
|                                                       |            |               |              |               |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **100**           |  **76,054.1 ns** |   **2,316.62 ns** |   **126.98 ns** | **1.000** |    **0.00** |    **2** | **0.2441** | **0.1221** |   **22726 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 100           |     483.2 ns |      52.54 ns |     2.88 ns | 0.006 |    0.00 |    1 | 0.0296 |      - |    2536 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 100           |  76,518.2 ns |   1,935.41 ns |   106.09 ns | 1.006 |    0.00 |    2 | 0.2441 | 0.1221 |   23037 B |        1.01 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 100           |  76,892.7 ns |  16,064.70 ns |   880.56 ns | 1.011 |    0.01 |    2 | 0.2441 | 0.1221 |   23677 B |        1.04 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 100           |  89,711.2 ns |  25,939.71 ns | 1,421.84 ns | 1.180 |    0.02 |    2 | 0.2441 | 0.1221 |   22726 B |        1.00 |
|                                                       |            |               |              |               |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **10**            |  **63,921.0 ns** |   **3,080.74 ns** |   **168.87 ns** |  **1.00** |    **0.00** |    **2** | **0.1221** |      **-** |   **19716 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 10            |   1,205.8 ns |     196.03 ns |    10.74 ns |  0.02 |    0.00 |    1 | 0.0248 |      - |    2136 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 10            |  65,290.4 ns |   1,945.36 ns |   106.63 ns |  1.02 |    0.00 |    2 | 0.1221 |      - |   20028 B |        1.02 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 10            |  67,585.8 ns |     872.63 ns |    47.83 ns |  1.06 |    0.00 |    2 | 0.2441 | 0.1221 |   20680 B |        1.05 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 10            |  75,765.0 ns |  11,073.69 ns |   606.99 ns |  1.19 |    0.01 |    2 | 0.1221 |      - |   19716 B |        1.00 |
|                                                       |            |               |              |               |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **100**           | **496,957.0 ns** |  **13,486.30 ns** |   **739.23 ns** | **1.000** |    **0.00** |    **2** | **0.9766** |      **-** |  **154709 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 100           |   2,640.0 ns |     481.78 ns |    26.41 ns | 0.005 |    0.00 |    1 | 0.2403 | 0.0153 |   20136 B |        0.13 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 100           | 494,037.3 ns |  38,879.43 ns | 2,131.11 ns | 0.994 |    0.00 |    2 | 0.9766 |      - |  155021 B |        1.00 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 100           | 496,377.2 ns | 116,003.72 ns | 6,358.56 ns | 0.999 |    0.01 |    2 | 0.9766 |      - |  155661 B |        1.01 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 100           | 726,052.3 ns |   4,350.29 ns |   238.45 ns | 1.461 |    0.00 |    3 | 0.9766 |      - |  154709 B |        1.00 |

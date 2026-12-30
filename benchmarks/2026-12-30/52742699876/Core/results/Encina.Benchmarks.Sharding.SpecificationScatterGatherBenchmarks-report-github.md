```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.28GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.54 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                                | ShardCount | ItemsPerShard | Mean         | Error         | StdDev      | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------------ |----------- |-------------- |-------------:|--------------:|------------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **10**            |  **22,472.7 ns** |   **4,316.41 ns** |   **236.60 ns** | **1.000** |    **0.00** |    **2** | **0.3662** | **0.3357** |    **6534 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 10            |     165.3 ns |      17.05 ns |     0.93 ns | 0.007 |    0.00 |    1 | 0.0224 |      - |     376 B |        0.06 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 10            |  22,388.0 ns |   2,491.53 ns |   136.57 ns | 0.996 |    0.01 |    2 | 0.3967 | 0.3662 |    6847 B |        1.05 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 10            |  22,411.4 ns |   4,483.18 ns |   245.74 ns | 0.997 |    0.01 |    2 | 0.3662 | 0.3357 |    6534 B |        1.00 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 10            |  21,779.1 ns |   6,158.79 ns |   337.58 ns | 0.969 |    0.02 |    2 | 0.3662 | 0.3357 |    6534 B |        1.00 |
|                                                       |            |               |              |               |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **100**           |  **44,978.0 ns** |  **10,076.00 ns** |   **552.30 ns** | **1.000** |    **0.00** |    **2** | **1.3428** | **1.2817** |   **22736 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 100           |     237.2 ns |      36.97 ns |     2.03 ns | 0.005 |    0.00 |    1 | 0.1514 | 0.0012 |    2536 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 100           |  45,916.7 ns |   6,132.71 ns |   336.15 ns | 1.021 |    0.01 |    2 | 1.3428 | 1.2817 |   23047 B |        1.01 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 100           |  47,937.1 ns |  25,952.82 ns | 1,422.56 ns | 1.066 |    0.03 |    2 | 1.4038 | 1.3428 |   23688 B |        1.04 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 100           |  56,189.4 ns |  31,576.17 ns | 1,730.80 ns | 1.249 |    0.04 |    2 | 1.3428 | 1.2817 |   22736 B |        1.00 |
|                                                       |            |               |              |               |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **10**            |  **38,739.1 ns** |   **5,817.16 ns** |   **318.86 ns** |  **1.00** |    **0.00** |    **2** | **1.1597** | **1.0986** |   **19736 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 10            |     785.4 ns |     363.60 ns |    19.93 ns |  0.02 |    0.00 |    1 | 0.1268 | 0.0010 |    2136 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 10            |  38,306.6 ns |   6,864.80 ns |   376.28 ns |  0.99 |    0.01 |    2 | 1.1597 | 1.0986 |   20047 B |        1.02 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 10            |  41,350.1 ns |  17,217.40 ns |   943.74 ns |  1.07 |    0.02 |    2 | 1.2207 | 1.1597 |   20688 B |        1.05 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 10            |  69,508.4 ns |  15,080.63 ns |   826.62 ns |  1.79 |    0.02 |    3 | 1.0986 | 0.9766 |   19726 B |        1.00 |
|                                                       |            |               |              |               |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **100**           | **319,943.8 ns** |  **46,379.06 ns** | **2,542.19 ns** | **1.000** |    **0.00** |    **2** | **8.7891** | **4.3945** |  **154727 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 100           |   1,276.4 ns |     433.80 ns |    23.78 ns | 0.004 |    0.00 |    1 | 1.2016 | 0.0782 |   20136 B |        0.13 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 100           | 334,148.4 ns | 141,548.19 ns | 7,758.73 ns | 1.044 |    0.02 |    2 | 8.7891 | 4.3945 |  155039 B |        1.00 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 100           | 318,691.6 ns | 168,604.64 ns | 9,241.79 ns | 0.996 |    0.03 |    2 | 9.2773 | 4.3945 |  155680 B |        1.01 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 100           | 499,985.0 ns | 103,363.43 ns | 5,665.70 ns | 1.563 |    0.02 |    3 | 8.7891 | 3.9063 |  154719 B |        1.00 |

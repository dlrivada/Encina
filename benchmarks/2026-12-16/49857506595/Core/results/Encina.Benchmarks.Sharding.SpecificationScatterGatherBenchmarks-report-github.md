```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.20GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.18 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                                | ShardCount | ItemsPerShard | Mean         | Error         | StdDev       | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------------ |----------- |-------------- |-------------:|--------------:|-------------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **10**            |  **44,314.4 ns** |   **5,292.48 ns** |    **290.10 ns** | **1.000** |    **0.00** |    **2** | **0.0610** |      **-** |    **6531 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 10            |     290.8 ns |      55.14 ns |      3.02 ns | 0.007 |    0.00 |    1 | 0.0043 |      - |     376 B |        0.06 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 10            |  45,153.5 ns |   1,940.81 ns |    106.38 ns | 1.019 |    0.01 |    2 | 0.0610 |      - |    6842 B |        1.05 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 10            |  43,879.4 ns |   3,312.51 ns |    181.57 ns | 0.990 |    0.01 |    2 | 0.0610 |      - |    6531 B |        1.00 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 10            |  46,607.8 ns |   4,965.69 ns |    272.19 ns | 1.052 |    0.01 |    2 | 0.0610 |      - |    6531 B |        1.00 |
|                                                       |            |               |              |               |              |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **100**           |  **88,842.7 ns** |  **11,700.48 ns** |    **641.34 ns** | **1.000** |    **0.00** |    **2** | **0.2441** | **0.1221** |   **22726 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 100           |     440.2 ns |      74.64 ns |      4.09 ns | 0.005 |    0.00 |    1 | 0.0300 |      - |    2536 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 100           |  90,148.1 ns |   1,578.54 ns |     86.53 ns | 1.015 |    0.01 |    2 | 0.2441 | 0.1221 |   23037 B |        1.01 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 100           |  90,796.1 ns |  13,285.29 ns |    728.21 ns | 1.022 |    0.01 |    2 | 0.2441 | 0.1221 |   23677 B |        1.04 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 100           | 103,668.4 ns |   6,147.68 ns |    336.97 ns | 1.167 |    0.01 |    2 | 0.2441 | 0.1221 |   22726 B |        1.00 |
|                                                       |            |               |              |               |              |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **10**            |  **76,069.2 ns** |  **15,892.57 ns** |    **871.13 ns** |  **1.00** |    **0.00** |    **2** | **0.1221** |      **-** |   **19716 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 10            |   1,326.0 ns |      49.32 ns |      2.70 ns |  0.02 |    0.00 |    1 | 0.0248 |      - |    2136 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 10            |  74,148.5 ns |   3,980.31 ns |    218.17 ns |  0.97 |    0.01 |    2 | 0.1221 |      - |   20028 B |        1.02 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 10            |  76,895.5 ns |   7,556.05 ns |    414.17 ns |  1.01 |    0.01 |    2 | 0.2441 | 0.1221 |   20680 B |        1.05 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 10            |  87,990.2 ns |  13,057.09 ns |    715.70 ns |  1.16 |    0.01 |    2 | 0.1221 |      - |   19716 B |        1.00 |
|                                                       |            |               |              |               |              |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **100**           | **581,417.1 ns** |  **20,603.53 ns** |  **1,129.35 ns** | **1.000** |    **0.00** |    **2** | **0.9766** |      **-** |  **154709 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 100           |   2,089.0 ns |     313.54 ns |     17.19 ns | 0.004 |    0.00 |    1 | 0.2403 | 0.0153 |   20136 B |        0.13 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 100           | 574,647.3 ns |  13,245.89 ns |    726.05 ns | 0.988 |    0.00 |    2 | 0.9766 |      - |  155021 B |        1.00 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 100           | 582,221.4 ns | 192,159.24 ns | 10,532.90 ns | 1.001 |    0.02 |    2 | 0.9766 |      - |  155661 B |        1.01 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 100           | 895,691.3 ns | 340,664.15 ns | 18,672.95 ns | 1.541 |    0.03 |    3 | 0.9766 |      - |  154709 B |        1.00 |

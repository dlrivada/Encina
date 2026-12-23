```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.10GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.9 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                                | ShardCount | ItemsPerShard | Mean         | Error         | StdDev      | Ratio | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------------ |----------- |-------------- |-------------:|--------------:|------------:|------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **10**            | **127,159.9 ns** |  **17,569.45 ns** |   **963.04 ns** | **1.000** |    **2** | **0.2441** |      **-** |    **6519 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 10            |     279.5 ns |      47.49 ns |     2.60 ns | 0.002 |    1 | 0.0224 |      - |     376 B |        0.06 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 10            | 129,510.3 ns |  16,868.81 ns |   924.64 ns | 1.019 |    2 | 0.2441 |      - |    6830 B |        1.05 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 10            | 126,586.8 ns |  18,538.77 ns | 1,016.17 ns | 0.996 |    2 | 0.2441 |      - |    6519 B |        1.00 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 10            | 128,393.6 ns |  15,891.97 ns |   871.09 ns | 1.010 |    2 | 0.2441 |      - |    6519 B |        1.00 |
|                                                       |            |               |              |               |             |       |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **100**           | **164,229.9 ns** |  **24,429.13 ns** | **1,339.04 ns** | **1.000** |    **2** | **1.2207** | **0.9766** |   **22726 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 100           |     392.7 ns |      32.89 ns |     1.80 ns | 0.002 |    1 | 0.1512 | 0.0010 |    2536 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 100           | 166,698.4 ns |  20,132.10 ns | 1,103.51 ns | 1.015 |    2 | 1.2207 | 0.9766 |   23037 B |        1.01 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 100           | 167,441.1 ns |   4,835.10 ns |   265.03 ns | 1.020 |    2 | 1.2207 | 0.9766 |   23677 B |        1.04 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 100           | 178,261.3 ns |  13,654.92 ns |   748.47 ns | 1.085 |    2 | 1.2207 | 0.9766 |   22726 B |        1.00 |
|                                                       |            |               |              |               |             |       |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **10**            | **153,035.0 ns** |   **9,728.01 ns** |   **533.23 ns** | **1.000** |    **2** | **0.9766** | **0.7324** |   **19724 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 10            |   1,230.0 ns |     113.28 ns |     6.21 ns | 0.008 |    1 | 0.1259 |      - |    2136 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 10            | 155,770.1 ns |   6,668.51 ns |   365.52 ns | 1.018 |    2 | 0.9766 | 0.7324 |   20036 B |        1.02 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 10            | 155,758.5 ns |  17,503.00 ns |   959.40 ns | 1.018 |    2 | 1.2207 | 0.9766 |   20680 B |        1.05 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 10            | 166,290.3 ns |  25,415.40 ns | 1,393.10 ns | 1.087 |    2 | 0.9766 | 0.7324 |   19724 B |        1.00 |
|                                                       |            |               |              |               |             |       |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **100**           | **600,136.6 ns** |  **81,316.72 ns** | **4,457.24 ns** | **1.000** |    **2** | **8.7891** | **3.9063** |  **154719 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 100           |   2,216.2 ns |     367.23 ns |    20.13 ns | 0.004 |    1 | 1.2016 | 0.0763 |   20136 B |        0.13 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 100           | 602,900.1 ns |  64,026.03 ns | 3,509.48 ns | 1.005 |    2 | 8.7891 | 3.9063 |  155031 B |        1.00 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 100           | 585,987.5 ns |   6,827.87 ns |   374.26 ns | 0.976 |    2 | 8.7891 | 3.9063 |  155671 B |        1.01 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 100           | 842,770.9 ns | 143,668.24 ns | 7,874.94 ns | 1.404 |    3 | 8.7891 | 3.9063 |  154719 B |        1.00 |

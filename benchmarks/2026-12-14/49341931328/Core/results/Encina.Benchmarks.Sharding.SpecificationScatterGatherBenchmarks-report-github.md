```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.09 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                                | ShardCount | ItemsPerShard | Mean         | Error         | StdDev      | Ratio | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------------ |----------- |-------------- |-------------:|--------------:|------------:|------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **10**            | **125,729.7 ns** |  **25,763.81 ns** | **1,412.20 ns** | **1.000** |    **2** | **0.2441** |      **-** |    **6519 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 10            |     293.0 ns |      20.71 ns |     1.14 ns | 0.002 |    1 | 0.0224 |      - |     376 B |        0.06 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 10            | 128,917.9 ns |  17,075.00 ns |   935.94 ns | 1.025 |    2 | 0.2441 |      - |    6830 B |        1.05 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 10            | 127,263.2 ns |  17,950.80 ns |   983.94 ns | 1.012 |    2 | 0.2441 |      - |    6519 B |        1.00 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 10            | 127,487.5 ns |  12,424.27 ns |   681.02 ns | 1.014 |    2 | 0.2441 |      - |    6519 B |        1.00 |
|                                                       |            |               |              |               |             |       |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **100**           | **166,415.9 ns** |  **17,310.64 ns** |   **948.85 ns** | **1.000** |    **2** | **1.2207** | **0.9766** |   **22726 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 100           |     414.9 ns |     308.63 ns |    16.92 ns | 0.002 |    1 | 0.1512 | 0.0010 |    2536 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 100           | 165,700.3 ns |  10,685.61 ns |   585.71 ns | 0.996 |    2 | 1.2207 | 0.9766 |   23037 B |        1.01 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 100           | 167,924.2 ns |   1,538.27 ns |    84.32 ns | 1.009 |    2 | 1.2207 | 0.9766 |   23677 B |        1.04 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 100           | 178,169.3 ns |   6,876.19 ns |   376.91 ns | 1.071 |    2 | 1.2207 | 0.9766 |   22726 B |        1.00 |
|                                                       |            |               |              |               |             |       |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **10**            | **155,378.5 ns** |  **24,654.72 ns** | **1,351.41 ns** | **1.000** |    **2** | **0.9766** | **0.7324** |   **19724 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 10            |   1,327.0 ns |     561.90 ns |    30.80 ns | 0.009 |    1 | 0.1259 |      - |    2136 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 10            | 157,081.8 ns |  28,465.30 ns | 1,560.28 ns | 1.011 |    2 | 0.9766 | 0.7324 |   20036 B |        1.02 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 10            | 154,818.8 ns |  12,247.51 ns |   671.33 ns | 0.996 |    2 | 1.2207 | 0.9766 |   20680 B |        1.05 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 10            | 166,951.9 ns |   6,195.18 ns |   339.58 ns | 1.075 |    2 | 0.9766 | 0.7324 |   19724 B |        1.00 |
|                                                       |            |               |              |               |             |       |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **100**           | **602,346.7 ns** |  **55,914.68 ns** | **3,064.87 ns** | **1.000** |    **2** | **8.7891** | **3.9063** |  **154719 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 100           |   2,426.0 ns |     837.21 ns |    45.89 ns | 0.004 |    1 | 1.2016 | 0.0763 |   20136 B |        0.13 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 100           | 609,254.1 ns |   8,227.97 ns |   451.00 ns | 1.011 |    2 | 8.7891 | 3.9063 |  155031 B |        1.00 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 100           | 604,857.4 ns | 100,315.00 ns | 5,498.60 ns | 1.004 |    2 | 8.7891 | 3.9063 |  155671 B |        1.01 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 100           | 850,080.4 ns |  47,497.38 ns | 2,603.49 ns | 1.411 |    3 | 8.7891 | 3.9063 |  154719 B |        1.00 |

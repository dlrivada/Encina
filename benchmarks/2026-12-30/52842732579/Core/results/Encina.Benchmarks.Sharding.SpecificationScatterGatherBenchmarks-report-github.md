```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.51 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                                | ShardCount | ItemsPerShard | Mean         | Error        | StdDev      | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------------ |----------- |-------------- |-------------:|-------------:|------------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **10**            |  **93,609.9 ns** | **10,367.64 ns** |   **568.29 ns** | **1.000** |    **0.00** |    **2** | **0.3662** | **0.2441** |    **6527 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 10            |     237.5 ns |     72.94 ns |     4.00 ns | 0.003 |    0.00 |    1 | 0.0224 |      - |     376 B |        0.06 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 10            |  95,396.2 ns | 10,724.39 ns |   587.84 ns | 1.019 |    0.01 |    2 | 0.3662 | 0.2441 |    6838 B |        1.05 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 10            |  95,700.3 ns | 76,801.35 ns | 4,209.74 ns | 1.022 |    0.04 |    2 | 0.3662 | 0.2441 |    6527 B |        1.00 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 10            |  94,948.9 ns |  6,669.86 ns |   365.60 ns | 1.014 |    0.01 |    2 | 0.3662 | 0.2441 |    6527 B |        1.00 |
|                                                       |            |               |              |              |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **100**           | **126,192.0 ns** | **14,752.02 ns** |   **808.61 ns** | **1.000** |    **0.00** |    **2** | **1.2207** | **0.9766** |   **22726 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 100           |     322.8 ns |     22.07 ns |     1.21 ns | 0.003 |    0.00 |    1 | 0.1512 | 0.0010 |    2536 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 100           | 127,447.2 ns | 11,054.85 ns |   605.95 ns | 1.010 |    0.01 |    2 | 1.2207 | 0.9766 |   23037 B |        1.01 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 100           | 128,430.9 ns | 52,265.65 ns | 2,864.86 ns | 1.018 |    0.02 |    2 | 1.2207 | 0.9766 |   23677 B |        1.04 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 100           | 136,697.9 ns |  3,711.66 ns |   203.45 ns | 1.083 |    0.01 |    2 | 1.2207 | 0.9766 |   22726 B |        1.00 |
|                                                       |            |               |              |              |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **10**            | **116,478.7 ns** |  **7,733.25 ns** |   **423.89 ns** | **1.000** |    **0.00** |    **2** | **1.0986** | **0.9766** |   **19726 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 10            |   1,109.9 ns |    337.68 ns |    18.51 ns | 0.010 |    0.00 |    1 | 0.1259 |      - |    2136 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 10            | 116,775.0 ns |    757.35 ns |    41.51 ns | 1.003 |    0.00 |    2 | 1.0986 | 0.9766 |   20038 B |        1.02 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 10            | 118,226.4 ns |  7,496.67 ns |   410.92 ns | 1.015 |    0.00 |    2 | 1.2207 | 1.0986 |   20680 B |        1.05 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 10            | 126,355.9 ns | 12,150.85 ns |   666.03 ns | 1.085 |    0.01 |    2 | 0.9766 | 0.7324 |   19724 B |        1.00 |
|                                                       |            |               |              |              |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **100**           | **494,059.0 ns** | **30,824.10 ns** | **1,689.57 ns** | **1.000** |    **0.00** |    **2** | **8.7891** | **3.9063** |  **154719 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 100           |   1,851.7 ns |    636.80 ns |    34.91 ns | 0.004 |    0.00 |    1 | 1.2016 | 0.0782 |   20136 B |        0.13 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 100           | 489,909.9 ns | 55,807.62 ns | 3,059.00 ns | 0.992 |    0.01 |    2 | 8.7891 | 3.9063 |  155031 B |        1.00 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 100           | 488,965.8 ns |  1,415.03 ns |    77.56 ns | 0.990 |    0.00 |    2 | 8.7891 | 3.9063 |  155671 B |        1.01 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 100           | 704,163.6 ns | 50,320.21 ns | 2,758.22 ns | 1.425 |    0.01 |    3 | 8.7891 | 3.9063 |  154719 B |        1.00 |

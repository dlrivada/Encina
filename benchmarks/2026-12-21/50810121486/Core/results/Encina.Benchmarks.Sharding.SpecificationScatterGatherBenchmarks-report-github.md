```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.89 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                                | ShardCount | ItemsPerShard | Mean         | Error        | StdDev      | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------------ |----------- |-------------- |-------------:|-------------:|------------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **10**            |  **93,519.9 ns** | **10,993.87 ns** |   **602.61 ns** | **1.000** |    **0.00** |    **2** | **0.3662** | **0.2441** |    **6527 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 10            |     237.0 ns |     76.59 ns |     4.20 ns | 0.003 |    0.00 |    1 | 0.0224 |      - |     376 B |        0.06 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 10            |  95,266.5 ns |  2,408.67 ns |   132.03 ns | 1.019 |    0.01 |    2 | 0.3662 | 0.2441 |    6838 B |        1.05 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 10            |  94,680.9 ns | 34,507.32 ns | 1,891.46 ns | 1.012 |    0.02 |    2 | 0.3662 | 0.2441 |    6527 B |        1.00 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 10            |  94,307.6 ns |  8,323.41 ns |   456.23 ns | 1.008 |    0.01 |    2 | 0.3662 | 0.2441 |    6527 B |        1.00 |
|                                                       |            |               |              |              |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **100**           | **124,649.2 ns** |  **9,355.51 ns** |   **512.81 ns** | **1.000** |    **0.00** |    **2** | **1.2207** | **0.9766** |   **22726 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 100           |     341.5 ns |     81.94 ns |     4.49 ns | 0.003 |    0.00 |    1 | 0.1512 | 0.0010 |    2536 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 100           | 126,930.4 ns | 26,435.30 ns | 1,449.01 ns | 1.018 |    0.01 |    2 | 1.2207 | 0.9766 |   23037 B |        1.01 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 100           | 126,628.5 ns | 10,853.11 ns |   594.90 ns | 1.016 |    0.01 |    2 | 1.2207 | 0.9766 |   23677 B |        1.04 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 100           | 138,284.9 ns | 40,669.61 ns | 2,229.24 ns | 1.109 |    0.02 |    2 | 1.2207 | 0.9766 |   22726 B |        1.00 |
|                                                       |            |               |              |              |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **10**            | **115,638.8 ns** |  **6,054.95 ns** |   **331.89 ns** | **1.000** |    **0.00** |    **2** | **1.0986** | **0.9766** |   **19726 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 10            |   1,084.0 ns |     76.07 ns |     4.17 ns | 0.009 |    0.00 |    1 | 0.1259 |      - |    2136 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 10            | 119,273.9 ns |  3,534.04 ns |   193.71 ns | 1.031 |    0.00 |    2 | 1.0986 | 0.9766 |   20038 B |        1.02 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 10            | 118,474.6 ns | 12,650.11 ns |   693.40 ns | 1.025 |    0.01 |    2 | 1.2207 | 1.0986 |   20680 B |        1.05 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 10            | 127,238.4 ns |  6,358.52 ns |   348.53 ns | 1.100 |    0.00 |    2 | 0.9766 | 0.7324 |   19724 B |        1.00 |
|                                                       |            |               |              |              |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **100**           | **489,928.9 ns** | **21,332.88 ns** | **1,169.33 ns** | **1.000** |    **0.00** |    **2** | **8.7891** | **4.3945** |  **154727 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 100           |   1,819.2 ns |    964.37 ns |    52.86 ns | 0.004 |    0.00 |    1 | 1.2016 | 0.0782 |   20136 B |        0.13 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 100           | 488,707.5 ns | 53,325.62 ns | 2,922.96 ns | 0.998 |    0.01 |    2 | 8.7891 | 3.9063 |  155031 B |        1.00 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 100           | 488,849.5 ns |  9,249.16 ns |   506.98 ns | 0.998 |    0.00 |    2 | 9.2773 | 4.3945 |  155680 B |        1.01 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 100           | 694,265.9 ns |  3,726.68 ns |   204.27 ns | 1.417 |    0.00 |    3 | 8.7891 | 3.9063 |  154719 B |        1.00 |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.1 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                                | ShardCount | ItemsPerShard | Mean         | Error        | StdDev    | Ratio | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------------ |----------- |-------------- |-------------:|-------------:|----------:|------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **10**            |  **31,251.9 ns** |  **2,504.49 ns** | **137.28 ns** | **1.000** |    **2** | **0.0610** |      **-** |    **6539 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 10            |     270.8 ns |      5.22 ns |   0.29 ns | 0.009 |    1 | 0.0043 |      - |     376 B |        0.06 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 10            |  31,806.4 ns |  1,408.75 ns |  77.22 ns | 1.018 |    2 | 0.0610 |      - |    6850 B |        1.05 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 10            |  31,173.9 ns |    492.75 ns |  27.01 ns | 0.998 |    2 | 0.0610 |      - |    6539 B |        1.00 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 10            |  31,607.4 ns |  3,665.39 ns | 200.91 ns | 1.011 |    2 | 0.0610 |      - |    6539 B |        1.00 |
|                                                       |            |               |              |              |           |       |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **100**           |  **71,441.7 ns** |  **6,055.07 ns** | **331.90 ns** | **1.000** |    **2** | **0.2441** | **0.1221** |   **22734 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 100           |     525.7 ns |    148.90 ns |   8.16 ns | 0.007 |    1 | 0.0296 |      - |    2536 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 100           |  71,307.7 ns |  4,171.83 ns | 228.67 ns | 0.998 |    2 | 0.2441 | 0.1221 |   23045 B |        1.01 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 100           |  70,762.4 ns |  5,609.21 ns | 307.46 ns | 0.991 |    2 | 0.2441 | 0.1221 |   23685 B |        1.04 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 100           |  83,176.7 ns |  2,706.06 ns | 148.33 ns | 1.164 |    2 | 0.2441 | 0.1221 |   22734 B |        1.00 |
|                                                       |            |               |              |              |           |       |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **10**            |  **59,572.9 ns** |  **3,023.13 ns** | **165.71 ns** |  **1.00** |    **2** | **0.1831** | **0.1221** |   **19739 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 10            |   1,260.8 ns |     17.55 ns |   0.96 ns |  0.02 |    1 | 0.0248 |      - |    2136 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 10            |  59,686.1 ns |  3,547.10 ns | 194.43 ns |  1.00 |    2 | 0.1221 |      - |   20036 B |        1.02 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 10            |  61,221.4 ns |  1,910.13 ns | 104.70 ns |  1.03 |    2 | 0.2441 | 0.1221 |   20688 B |        1.05 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 10            |  70,458.7 ns |  3,311.89 ns | 181.54 ns |  1.18 |    2 | 0.1221 |      - |   19724 B |        1.00 |
|                                                       |            |               |              |              |           |       |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **100**           | **472,014.4 ns** | **15,333.43 ns** | **840.48 ns** | **1.000** |    **2** | **1.4648** | **0.9766** |  **154731 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 100           |   3,293.7 ns |    539.31 ns |  29.56 ns | 0.007 |    1 | 0.2403 | 0.0153 |   20136 B |        0.13 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 100           | 481,854.1 ns |  7,513.22 ns | 411.82 ns | 1.021 |    2 | 1.4648 | 0.9766 |  155043 B |        1.00 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 100           | 475,377.4 ns |  8,629.49 ns | 473.01 ns | 1.007 |    2 | 1.4648 | 0.9766 |  155683 B |        1.01 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 100           | 725,315.8 ns | 15,673.08 ns | 859.09 ns | 1.537 |    3 | 0.9766 |      - |  154717 B |        1.00 |

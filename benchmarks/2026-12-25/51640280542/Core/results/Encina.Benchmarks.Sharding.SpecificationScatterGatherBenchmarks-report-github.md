```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.54GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.52 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                                | ShardCount | ItemsPerShard | Mean         | Error         | StdDev       | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------------ |----------- |-------------- |-------------:|--------------:|-------------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **10**            |  **22,515.1 ns** |   **4,955.19 ns** |    **271.61 ns** | **1.000** |    **0.00** |    **2** | **0.3662** | **0.3357** |    **6534 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 10            |     166.8 ns |      39.00 ns |      2.14 ns | 0.007 |    0.00 |    1 | 0.0224 |      - |     376 B |        0.06 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 10            |  22,612.3 ns |   4,502.86 ns |    246.82 ns | 1.004 |    0.01 |    2 | 0.3967 | 0.3662 |    6847 B |        1.05 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 10            |  22,915.7 ns |   7,607.08 ns |    416.97 ns | 1.018 |    0.02 |    2 | 0.3662 | 0.3357 |    6534 B |        1.00 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 10            |  22,476.1 ns |   4,118.39 ns |    225.74 ns | 0.998 |    0.01 |    2 | 0.3662 | 0.3357 |    6534 B |        1.00 |
|                                                       |            |               |              |               |              |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **100**           |  **46,635.4 ns** |  **16,622.34 ns** |    **911.13 ns** | **1.000** |    **0.00** |    **2** | **1.3428** | **1.2817** |   **22736 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 100           |     253.3 ns |     165.03 ns |      9.05 ns | 0.005 |    0.00 |    1 | 0.1512 | 0.0010 |    2536 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 100           |  44,988.0 ns |   2,947.36 ns |    161.55 ns | 0.965 |    0.02 |    2 | 1.3428 | 1.2817 |   23047 B |        1.01 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 100           |  47,263.8 ns |  18,032.17 ns |    988.40 ns | 1.014 |    0.03 |    2 | 1.4038 | 1.3428 |   23688 B |        1.04 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 100           |  55,080.4 ns |  25,438.38 ns |  1,394.36 ns | 1.181 |    0.03 |    2 | 1.3428 | 1.2817 |   22736 B |        1.00 |
|                                                       |            |               |              |               |              |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **10**            |  **38,466.4 ns** |   **2,326.29 ns** |    **127.51 ns** |  **1.00** |    **0.00** |    **2** | **1.1597** | **1.0986** |   **19736 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 10            |     764.0 ns |      67.28 ns |      3.69 ns |  0.02 |    0.00 |    1 | 0.1268 | 0.0010 |    2136 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 10            |  40,413.7 ns |  18,718.89 ns |  1,026.05 ns |  1.05 |    0.02 |    2 | 1.1597 | 1.0986 |   20047 B |        1.02 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 10            |  39,341.7 ns |  20,147.49 ns |  1,104.35 ns |  1.02 |    0.03 |    2 | 1.2207 | 1.1597 |   20688 B |        1.05 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 10            |  48,163.6 ns |  31,009.96 ns |  1,699.76 ns |  1.25 |    0.04 |    2 | 1.1597 | 1.0986 |   19736 B |        1.00 |
|                                                       |            |               |              |               |              |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **100**           | **298,418.3 ns** | **118,501.21 ns** |  **6,495.45 ns** | **1.000** |    **0.00** |    **2** | **8.7891** | **3.9063** |  **154727 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 100           |   1,217.9 ns |     283.98 ns |     15.57 ns | 0.004 |    0.00 |    1 | 1.2016 | 0.0782 |   20136 B |        0.13 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 100           | 322,561.7 ns |  50,624.36 ns |  2,774.89 ns | 1.081 |    0.02 |    2 | 8.7891 | 4.3945 |  155039 B |        1.00 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 100           | 320,741.3 ns | 211,333.18 ns | 11,583.88 ns | 1.075 |    0.04 |    2 | 9.2773 | 4.3945 |  155680 B |        1.01 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 100           | 474,635.6 ns |  94,079.72 ns |  5,156.83 ns | 1.591 |    0.03 |    3 | 8.7891 | 4.3945 |  154727 B |        1.00 |

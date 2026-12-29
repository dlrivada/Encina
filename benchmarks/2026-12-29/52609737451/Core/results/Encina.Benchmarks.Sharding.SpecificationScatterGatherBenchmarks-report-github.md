```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.83GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.54 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                                | ShardCount | ItemsPerShard | Mean         | Error        | StdDev      | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------------ |----------- |-------------- |-------------:|-------------:|------------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **10**            |  **25,329.1 ns** |  **2,788.73 ns** |   **152.86 ns** | **1.000** |    **0.00** |    **2** | **0.3662** | **0.3357** |    **6534 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 10            |     185.5 ns |     32.42 ns |     1.78 ns | 0.007 |    0.00 |    1 | 0.0224 |      - |     376 B |        0.06 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 10            |  25,312.3 ns |  2,300.41 ns |   126.09 ns | 0.999 |    0.01 |    2 | 0.3967 | 0.3662 |    6847 B |        1.05 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 10            |  25,190.1 ns |  5,381.15 ns |   294.96 ns | 0.995 |    0.01 |    2 | 0.3662 | 0.3357 |    6534 B |        1.00 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 10            |  24,285.6 ns |  9,057.48 ns |   496.47 ns | 0.959 |    0.02 |    2 | 0.3662 | 0.3357 |    6534 B |        1.00 |
|                                                       |            |               |              |              |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **100**           |  **51,066.8 ns** | **16,944.53 ns** |   **928.79 ns** | **1.000** |    **0.00** |    **2** | **1.3428** | **1.2817** |   **22736 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 100           |     262.1 ns |    164.75 ns |     9.03 ns | 0.005 |    0.00 |    1 | 0.1512 | 0.0010 |    2536 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 100           |  51,289.5 ns |  7,629.96 ns |   418.22 ns | 1.005 |    0.02 |    2 | 1.3428 | 1.2817 |   23047 B |        1.01 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 100           |  52,371.0 ns | 14,543.25 ns |   797.16 ns | 1.026 |    0.02 |    2 | 1.4038 | 1.3428 |   23688 B |        1.04 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 100           |  60,905.6 ns | 19,068.74 ns | 1,045.22 ns | 1.193 |    0.03 |    2 | 1.3428 | 1.2817 |   22736 B |        1.00 |
|                                                       |            |               |              |              |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **10**            |  **43,750.8 ns** |  **4,338.32 ns** |   **237.80 ns** |  **1.00** |    **0.00** |    **2** | **1.1597** | **1.0986** |   **19736 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 10            |     873.0 ns |    278.17 ns |    15.25 ns |  0.02 |    0.00 |    1 | 0.1268 | 0.0010 |    2136 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 10            |  43,533.2 ns |  8,736.27 ns |   478.86 ns |  1.00 |    0.01 |    2 | 1.1597 | 1.0986 |   20047 B |        1.02 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 10            |  43,748.1 ns |  9,340.06 ns |   511.96 ns |  1.00 |    0.01 |    2 | 1.2207 | 1.1597 |   20688 B |        1.05 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 10            |  51,604.2 ns | 16,356.69 ns |   896.57 ns |  1.18 |    0.02 |    2 | 1.1597 | 1.0986 |   19736 B |        1.00 |
|                                                       |            |               |              |              |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **100**           | **356,961.0 ns** | **73,377.38 ns** | **4,022.06 ns** | **1.000** |    **0.00** |    **2** | **8.7891** | **4.3945** |  **154727 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 100           |   1,332.2 ns |    152.03 ns |     8.33 ns | 0.004 |    0.00 |    1 | 1.2016 | 0.0782 |   20136 B |        0.13 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 100           | 353,516.1 ns | 47,168.24 ns | 2,585.45 ns | 0.990 |    0.01 |    2 | 8.7891 | 4.3945 |  155039 B |        1.00 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 100           | 356,252.6 ns | 22,008.24 ns | 1,206.35 ns | 0.998 |    0.01 |    2 | 9.2773 | 4.3945 |  155680 B |        1.01 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 100           | 540,603.6 ns | 59,225.62 ns | 3,246.36 ns | 1.515 |    0.02 |    3 | 8.7891 | 3.9063 |  154719 B |        1.00 |

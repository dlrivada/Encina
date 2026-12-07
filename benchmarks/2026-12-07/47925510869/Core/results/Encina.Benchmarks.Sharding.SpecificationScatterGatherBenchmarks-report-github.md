```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.15GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.43 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                                | ShardCount | ItemsPerShard | Mean         | Error         | StdDev       | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------------ |----------- |-------------- |-------------:|--------------:|-------------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **10**            |  **21,361.3 ns** |  **11,054.23 ns** |    **605.92 ns** | **1.000** |    **0.00** |    **2** | **0.3662** | **0.3357** |    **6534 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 10            |     168.7 ns |      29.12 ns |      1.60 ns | 0.008 |    0.00 |    1 | 0.0224 |      - |     376 B |        0.06 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 10            |  21,952.1 ns |   5,081.93 ns |    278.56 ns | 1.028 |    0.03 |    2 | 0.3967 | 0.3662 |    6847 B |        1.05 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 10            |  22,193.5 ns |   2,572.17 ns |    140.99 ns | 1.040 |    0.03 |    2 | 0.3662 | 0.3357 |    6534 B |        1.00 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 10            |  21,749.3 ns |  11,880.18 ns |    651.19 ns | 1.019 |    0.04 |    2 | 0.3662 | 0.3357 |    6534 B |        1.00 |
|                                                       |            |               |              |               |              |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **100**           |  **48,025.9 ns** |  **29,701.27 ns** |  **1,628.03 ns** | **1.000** |    **0.00** |    **2** | **1.3428** | **1.2817** |   **22736 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 100           |     245.9 ns |      54.77 ns |      3.00 ns | 0.005 |    0.00 |    1 | 0.1512 | 0.0010 |    2536 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 100           |  44,795.0 ns |  22,348.23 ns |  1,224.98 ns | 0.933 |    0.04 |    2 | 1.3428 | 1.2817 |   23047 B |        1.01 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 100           |  45,725.6 ns |   5,747.01 ns |    315.01 ns | 0.953 |    0.03 |    2 | 1.4038 | 1.3428 |   23688 B |        1.04 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 100           |  56,906.5 ns |  10,644.22 ns |    583.45 ns | 1.186 |    0.04 |    2 | 1.3428 | 1.2817 |   22736 B |        1.00 |
|                                                       |            |               |              |               |              |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **10**            |  **39,743.2 ns** |  **23,645.39 ns** |  **1,296.08 ns** |  **1.00** |    **0.00** |    **2** | **1.1597** | **1.0986** |   **19736 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 10            |     834.3 ns |   1,111.49 ns |     60.92 ns |  0.02 |    0.00 |    1 | 0.1268 | 0.0010 |    2136 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 10            |  42,836.7 ns |   9,518.11 ns |    521.72 ns |  1.08 |    0.03 |    2 | 1.1597 | 1.0986 |   20047 B |        1.02 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 10            |  43,724.3 ns |   7,411.59 ns |    406.25 ns |  1.10 |    0.03 |    2 | 1.2207 | 1.1597 |   20688 B |        1.05 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 10            |  52,711.3 ns |  38,239.91 ns |  2,096.06 ns |  1.33 |    0.06 |    2 | 1.1597 | 1.0986 |   19736 B |        1.00 |
|                                                       |            |               |              |               |              |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **100**           | **339,584.2 ns** | **367,038.10 ns** | **20,118.60 ns** | **1.000** |    **0.00** |    **2** | **8.7891** | **4.3945** |  **154727 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 100           |   1,844.2 ns |   1,141.69 ns |     62.58 ns | 0.005 |    0.00 |    1 | 1.2016 | 0.0782 |   20136 B |        0.13 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 100           | 328,248.4 ns |  48,814.51 ns |  2,675.69 ns | 0.969 |    0.05 |    2 | 8.7891 | 4.3945 |  155039 B |        1.00 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 100           | 339,002.8 ns |  39,679.49 ns |  2,174.97 ns | 1.001 |    0.05 |    2 | 9.2773 | 4.3945 |  155680 B |        1.01 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 100           | 519,349.6 ns | 108,735.28 ns |  5,960.15 ns | 1.533 |    0.08 |    3 | 8.7891 | 4.3945 |  154727 B |        1.00 |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.38 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                                | ShardCount | ItemsPerShard | Mean         | Error         | StdDev      | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------------ |----------- |-------------- |-------------:|--------------:|------------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **10**            |  **93,040.2 ns** |  **16,206.81 ns** |   **888.35 ns** | **1.000** |    **0.00** |    **2** | **0.3662** | **0.2441** |    **6527 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 10            |     252.0 ns |      15.15 ns |     0.83 ns | 0.003 |    0.00 |    1 | 0.0224 |      - |     376 B |        0.06 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 10            |  96,110.9 ns |   6,601.14 ns |   361.83 ns | 1.033 |    0.01 |    2 | 0.3662 | 0.2441 |    6838 B |        1.05 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 10            |  92,064.1 ns |   5,191.40 ns |   284.56 ns | 0.990 |    0.01 |    2 | 0.3662 | 0.2441 |    6527 B |        1.00 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 10            |  93,252.3 ns |   6,168.36 ns |   338.11 ns | 1.002 |    0.01 |    2 | 0.3662 | 0.2441 |    6527 B |        1.00 |
|                                                       |            |               |              |               |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **100**           | **123,800.1 ns** |   **4,718.61 ns** |   **258.64 ns** | **1.000** |    **0.00** |    **2** | **1.2207** | **0.9766** |   **22726 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 100           |     351.2 ns |     293.96 ns |    16.11 ns | 0.003 |    0.00 |    1 | 0.1512 | 0.0010 |    2536 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 100           | 126,999.6 ns |  10,837.43 ns |   594.04 ns | 1.026 |    0.00 |    2 | 1.2207 | 0.9766 |   23037 B |        1.01 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 100           | 127,534.9 ns |  11,456.29 ns |   627.96 ns | 1.030 |    0.00 |    2 | 1.2207 | 0.9766 |   23677 B |        1.04 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 100           | 136,277.9 ns |   8,448.54 ns |   463.09 ns | 1.101 |    0.00 |    2 | 1.2207 | 0.9766 |   22726 B |        1.00 |
|                                                       |            |               |              |               |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **10**            | **115,453.5 ns** |  **10,245.70 ns** |   **561.60 ns** |  **1.00** |    **0.00** |    **2** | **1.0986** | **0.9766** |   **19726 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 10            |   1,213.5 ns |     322.16 ns |    17.66 ns |  0.01 |    0.00 |    1 | 0.1259 |      - |    2136 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 10            | 117,835.3 ns |   6,568.28 ns |   360.03 ns |  1.02 |    0.01 |    2 | 1.0986 | 0.9766 |   20038 B |        1.02 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 10            | 119,406.5 ns |   4,242.27 ns |   232.53 ns |  1.03 |    0.00 |    2 | 1.2207 | 1.0986 |   20680 B |        1.05 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 10            | 126,141.9 ns |  15,199.66 ns |   833.14 ns |  1.09 |    0.01 |    2 | 0.9766 | 0.7324 |   19724 B |        1.00 |
|                                                       |            |               |              |               |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **100**           | **503,124.3 ns** | **156,545.28 ns** | **8,580.78 ns** | **1.000** |    **0.00** |    **2** | **8.7891** | **3.9063** |  **154719 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 100           |   1,974.0 ns |     473.79 ns |    25.97 ns | 0.004 |    0.00 |    1 | 1.2016 | 0.0763 |   20136 B |        0.13 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 100           | 489,916.3 ns |   3,623.28 ns |   198.60 ns | 0.974 |    0.01 |    2 | 8.7891 | 3.9063 |  155031 B |        1.00 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 100           | 489,480.0 ns |  10,140.45 ns |   555.83 ns | 0.973 |    0.01 |    2 | 9.2773 | 4.3945 |  155680 B |        1.01 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 100           | 712,920.8 ns |  14,172.14 ns |   776.82 ns | 1.417 |    0.02 |    3 | 8.7891 | 3.9063 |  154719 B |        1.00 |

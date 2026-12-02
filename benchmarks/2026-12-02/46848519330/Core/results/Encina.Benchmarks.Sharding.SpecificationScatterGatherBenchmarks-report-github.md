```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.64GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.36 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                                | ShardCount | ItemsPerShard | Mean         | Error         | StdDev      | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------------ |----------- |-------------- |-------------:|--------------:|------------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **10**            |  **92,355.3 ns** |   **8,465.76 ns** |   **464.04 ns** | **1.000** |    **0.00** |    **2** | **0.3662** | **0.2441** |    **6527 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 10            |     237.1 ns |      32.31 ns |     1.77 ns | 0.003 |    0.00 |    1 | 0.0224 |      - |     376 B |        0.06 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 10            |  94,413.9 ns |   4,736.77 ns |   259.64 ns | 1.022 |    0.01 |    2 | 0.3662 | 0.2441 |    6838 B |        1.05 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 10            |  92,730.0 ns |  10,485.35 ns |   574.74 ns | 1.004 |    0.01 |    2 | 0.3662 | 0.2441 |    6527 B |        1.00 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 10            |  92,342.8 ns |  12,636.99 ns |   692.68 ns | 1.000 |    0.01 |    2 | 0.3662 | 0.2441 |    6527 B |        1.00 |
|                                                       |            |               |              |               |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **100**           | **124,927.5 ns** |  **33,613.46 ns** | **1,842.47 ns** | **1.000** |    **0.00** |    **2** | **1.2207** | **0.9766** |   **22726 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 100           |     339.3 ns |      42.39 ns |     2.32 ns | 0.003 |    0.00 |    1 | 0.1512 | 0.0010 |    2536 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 100           | 125,406.2 ns |   7,955.05 ns |   436.04 ns | 1.004 |    0.01 |    2 | 1.2207 | 0.9766 |   23037 B |        1.01 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 100           | 125,146.8 ns |  12,980.21 ns |   711.49 ns | 1.002 |    0.01 |    2 | 1.2207 | 0.9766 |   23677 B |        1.04 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 100           | 135,494.4 ns |  11,231.02 ns |   615.61 ns | 1.085 |    0.01 |    2 | 1.2207 | 0.9766 |   22726 B |        1.00 |
|                                                       |            |               |              |               |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **10**            | **115,009.2 ns** |  **13,610.91 ns** |   **746.06 ns** | **1.000** |    **0.00** |    **2** | **1.0986** | **0.9766** |   **19726 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 10            |   1,095.9 ns |     293.07 ns |    16.06 ns | 0.010 |    0.00 |    1 | 0.1259 |      - |    2136 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 10            | 117,566.5 ns |   3,262.49 ns |   178.83 ns | 1.022 |    0.01 |    2 | 1.0986 | 0.9766 |   20038 B |        1.02 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 10            | 116,585.6 ns |   5,822.61 ns |   319.16 ns | 1.014 |    0.01 |    2 | 1.2207 | 1.0986 |   20680 B |        1.05 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 10            | 126,905.2 ns |  20,058.39 ns | 1,099.47 ns | 1.103 |    0.01 |    2 | 0.9766 | 0.7324 |   19724 B |        1.00 |
|                                                       |            |               |              |               |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **100**           | **485,551.1 ns** | **109,276.92 ns** | **5,989.84 ns** | **1.000** |    **0.00** |    **2** | **8.7891** | **4.3945** |  **154727 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 100           |   1,787.7 ns |     371.45 ns |    20.36 ns | 0.004 |    0.00 |    1 | 1.2016 | 0.0782 |   20136 B |        0.13 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 100           | 489,558.1 ns |  82,286.12 ns | 4,510.38 ns | 1.008 |    0.01 |    2 | 8.7891 | 4.3945 |  155039 B |        1.00 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 100           | 477,439.3 ns |  17,036.04 ns |   933.80 ns | 0.983 |    0.01 |    2 | 9.2773 | 4.3945 |  155680 B |        1.01 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 100           | 705,170.4 ns |  73,999.98 ns | 4,056.19 ns | 1.452 |    0.02 |    3 | 8.7891 | 3.9063 |  154719 B |        1.00 |

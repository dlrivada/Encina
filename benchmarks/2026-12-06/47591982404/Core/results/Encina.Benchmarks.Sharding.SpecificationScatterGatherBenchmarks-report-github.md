```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.94GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.68 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                                | ShardCount | ItemsPerShard | Mean         | Error       | StdDev      | Median       | Ratio | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------------ |----------- |-------------- |-------------:|------------:|------------:|-------------:|------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **10**            | **124,759.8 ns** |   **746.06 ns** | **1,093.57 ns** | **124,375.1 ns** | **1.000** |    **2** | **0.2441** |      **-** |    **6527 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 10            |     299.6 ns |     2.63 ns |     3.94 ns |     299.0 ns | 0.002 |    1 | 0.0224 |      - |     376 B |        0.06 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 10            | 126,774.9 ns |   811.21 ns | 1,163.42 ns | 127,020.2 ns | 1.016 |    2 | 0.2441 |      - |    6838 B |        1.05 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 10            | 126,251.7 ns |   603.05 ns |   883.94 ns | 126,240.0 ns | 1.012 |    2 | 0.2441 |      - |    6527 B |        1.00 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 10            | 125,938.3 ns |   487.32 ns |   698.90 ns | 125,902.6 ns | 1.010 |    2 | 0.2441 |      - |    6527 B |        1.00 |
|                                                       |            |               |              |             |             |              |       |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **100**           | **164,288.6 ns** |   **580.07 ns** |   **831.92 ns** | **164,426.1 ns** | **1.000** |    **2** | **1.2207** | **0.9766** |   **22734 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 100           |     441.1 ns |     4.46 ns |     6.54 ns |     439.7 ns | 0.003 |    1 | 0.1512 | 0.0010 |    2536 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 100           | 166,579.9 ns |   657.53 ns |   963.79 ns | 166,298.1 ns | 1.014 |    2 | 1.2207 | 0.9766 |   23045 B |        1.01 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 100           | 165,815.4 ns |   373.56 ns |   523.67 ns | 165,739.3 ns | 1.009 |    2 | 1.2207 | 0.9766 |   23685 B |        1.04 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 100           | 176,457.2 ns |   412.66 ns |   591.83 ns | 176,421.3 ns | 1.074 |    3 | 1.2207 | 0.9766 |   22734 B |        1.00 |
|                                                       |            |               |              |             |             |              |       |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **10**            | **152,506.7 ns** |   **489.15 ns** |   **701.53 ns** | **152,318.1 ns** | **1.000** |    **2** | **0.9766** | **0.7324** |   **19732 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 10            |   1,330.0 ns |     7.60 ns |    10.90 ns |   1,330.0 ns | 0.009 |    1 | 0.1259 |      - |    2136 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 10            | 155,050.1 ns |   303.04 ns |   453.57 ns | 154,981.0 ns | 1.017 |    2 | 0.9766 | 0.7324 |   20044 B |        1.02 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 10            | 155,634.5 ns |   331.65 ns |   496.39 ns | 155,697.8 ns | 1.021 |    2 | 1.2207 | 0.9766 |   20688 B |        1.05 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 10            | 166,379.9 ns |   546.84 ns |   801.54 ns | 166,280.5 ns | 1.091 |    3 | 0.9766 | 0.7324 |   19732 B |        1.00 |
|                                                       |            |               |              |             |             |              |       |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **100**           | **595,274.8 ns** | **3,133.24 ns** | **4,689.68 ns** | **595,361.1 ns** | **1.000** |    **2** | **8.7891** | **3.9063** |  **154727 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 100           |   2,448.8 ns |    47.15 ns |    70.57 ns |   2,423.8 ns | 0.004 |    1 | 1.2016 | 0.0763 |   20136 B |        0.13 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 100           | 599,486.2 ns | 2,275.43 ns | 3,263.35 ns | 598,928.6 ns | 1.007 |    2 | 8.7891 | 3.9063 |  155039 B |        1.00 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 100           | 608,361.5 ns | 1,242.75 ns | 1,782.32 ns | 609,301.0 ns | 1.022 |    2 | 8.7891 | 3.9063 |  155679 B |        1.01 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 100           | 854,879.6 ns | 1,262.77 ns | 1,850.95 ns | 854,360.7 ns | 1.436 |    3 | 8.7891 | 3.9063 |  154727 B |        1.00 |

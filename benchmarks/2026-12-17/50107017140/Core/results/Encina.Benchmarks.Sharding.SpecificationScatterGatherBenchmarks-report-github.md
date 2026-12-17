```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 0.80GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.26 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                                | ShardCount | ItemsPerShard | Mean         | Error        | StdDev      | Ratio | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------------ |----------- |-------------- |-------------:|-------------:|------------:|------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **10**            |  **98,771.0 ns** | **17,225.64 ns** |   **944.20 ns** | **1.000** |    **2** | **0.2441** | **0.1221** |    **6527 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 10            |     331.6 ns |      7.88 ns |     0.43 ns | 0.003 |    1 | 0.0148 |      - |     376 B |        0.06 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 10            | 100,692.6 ns |  9,723.06 ns |   532.95 ns | 1.020 |    2 | 0.2441 | 0.1221 |    6838 B |        1.05 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 10            |  97,990.0 ns | 13,193.35 ns |   723.17 ns | 0.992 |    2 | 0.2441 | 0.1221 |    6527 B |        1.00 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 10            |  97,594.1 ns |  2,005.88 ns |   109.95 ns | 0.988 |    2 | 0.2441 | 0.1221 |    6527 B |        1.00 |
|                                                       |            |               |              |              |             |       |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **100**           | **139,303.1 ns** | **20,445.49 ns** | **1,120.69 ns** | **1.000** |    **2** | **0.7324** | **0.4883** |   **22723 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 100           |     622.5 ns |    214.39 ns |    11.75 ns | 0.004 |    1 | 0.1001 |      - |    2536 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 100           | 140,634.5 ns | 13,799.94 ns |   756.42 ns | 1.010 |    2 | 0.7324 | 0.4883 |   23035 B |        1.01 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 100           | 137,895.4 ns |  3,625.75 ns |   198.74 ns | 0.990 |    2 | 0.7324 | 0.4883 |   23675 B |        1.04 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 100           | 154,362.7 ns |  9,961.58 ns |   546.03 ns | 1.108 |    2 | 0.7324 | 0.4883 |   22723 B |        1.00 |
|                                                       |            |               |              |              |             |       |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **10**            | **129,762.8 ns** | **12,780.26 ns** |   **700.53 ns** |  **1.00** |    **2** | **0.7324** | **0.4883** |   **19726 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 10            |   1,416.8 ns |     34.39 ns |     1.88 ns |  0.01 |    1 | 0.0839 |      - |    2136 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 10            | 127,209.3 ns | 12,503.16 ns |   685.34 ns |  0.98 |    2 | 0.7324 | 0.4883 |   20038 B |        1.02 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 10            | 128,636.5 ns | 34,585.87 ns | 1,895.77 ns |  0.99 |    2 | 0.7324 | 0.4883 |   20677 B |        1.05 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 10            | 141,643.8 ns | 18,525.30 ns | 1,015.43 ns |  1.09 |    2 | 0.7324 | 0.4883 |   19726 B |        1.00 |
|                                                       |            |               |              |              |             |       |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **100**           | **634,664.7 ns** | **37,370.95 ns** | **2,048.43 ns** | **1.000** |    **2** | **5.8594** | **2.9297** |  **154719 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 100           |   3,552.3 ns |    550.90 ns |    30.20 ns | 0.006 |    1 | 0.8011 | 0.0496 |   20136 B |        0.13 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 100           | 639,809.5 ns | 38,538.73 ns | 2,112.44 ns | 1.008 |    2 | 5.8594 | 4.8828 |  155031 B |        1.00 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 100           | 627,751.8 ns |  4,702.98 ns |   257.79 ns | 0.989 |    2 | 5.8594 | 2.9297 |  155671 B |        1.01 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 100           | 897,413.9 ns | 24,164.67 ns | 1,324.55 ns | 1.414 |    3 | 5.8594 | 2.9297 |  154719 B |        1.00 |

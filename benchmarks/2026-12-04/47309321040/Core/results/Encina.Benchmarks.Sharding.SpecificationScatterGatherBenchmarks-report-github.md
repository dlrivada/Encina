```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 3.49GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.38 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                                | ShardCount | ItemsPerShard | Mean         | Error        | StdDev      | Ratio | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------------ |----------- |-------------- |-------------:|-------------:|------------:|------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **10**            |  **97,283.4 ns** | **15,003.79 ns** |   **822.41 ns** | **1.000** |    **2** | **0.2441** | **0.1221** |    **6527 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 10            |     322.1 ns |     29.67 ns |     1.63 ns | 0.003 |    1 | 0.0148 |      - |     376 B |        0.06 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 10            |  94,868.0 ns |  5,680.43 ns |   311.36 ns | 0.975 |    2 | 0.2441 | 0.1221 |    6838 B |        1.05 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 10            |  98,643.8 ns |  3,247.62 ns |   178.01 ns | 1.014 |    2 | 0.2441 | 0.1221 |    6527 B |        1.00 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 10            |  97,777.9 ns |  6,617.30 ns |   362.72 ns | 1.005 |    2 | 0.2441 | 0.1221 |    6527 B |        1.00 |
|                                                       |            |               |              |              |             |       |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **100**           | **140,366.0 ns** |    **732.60 ns** |    **40.16 ns** | **1.000** |    **2** | **0.7324** | **0.4883** |   **22723 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 100           |     579.1 ns |     87.13 ns |     4.78 ns | 0.004 |    1 | 0.1001 |      - |    2536 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 100           | 142,158.8 ns | 16,860.13 ns |   924.16 ns | 1.013 |    2 | 0.7324 | 0.4883 |   23035 B |        1.01 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 100           | 137,502.0 ns |  3,975.97 ns |   217.94 ns | 0.980 |    2 | 0.7324 | 0.4883 |   23675 B |        1.04 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 100           | 148,815.1 ns |  8,473.81 ns |   464.48 ns | 1.060 |    2 | 0.7324 | 0.4883 |   22723 B |        1.00 |
|                                                       |            |               |              |              |             |       |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **10**            | **125,125.1 ns** | **10,489.72 ns** |   **574.98 ns** |  **1.00** |    **2** | **0.7324** | **0.4883** |   **19726 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 10            |   1,428.5 ns |     48.63 ns |     2.67 ns |  0.01 |    1 | 0.0839 |      - |    2136 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 10            | 129,882.5 ns | 11,060.18 ns |   606.25 ns |  1.04 |    2 | 0.7324 | 0.4883 |   20038 B |        1.02 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 10            | 129,483.6 ns |  3,694.32 ns |   202.50 ns |  1.03 |    2 | 0.7324 | 0.4883 |   20677 B |        1.05 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 10            | 140,174.4 ns | 11,732.91 ns |   643.12 ns |  1.12 |    2 | 0.7324 | 0.4883 |   19726 B |        1.00 |
|                                                       |            |               |              |              |             |       |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **100**           | **631,368.5 ns** | **22,991.74 ns** | **1,260.25 ns** | **1.000** |    **2** | **5.8594** | **2.9297** |  **154719 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 100           |   3,256.6 ns |  1,366.91 ns |    74.93 ns | 0.005 |    1 | 0.8011 | 0.0496 |   20136 B |        0.13 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 100           | 633,643.4 ns | 41,318.04 ns | 2,264.78 ns | 1.004 |    2 | 5.8594 | 4.8828 |  155031 B |        1.00 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 100           | 627,104.3 ns | 17,090.87 ns |   936.81 ns | 0.993 |    2 | 5.8594 | 2.9297 |  155671 B |        1.01 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 100           | 894,376.9 ns | 22,095.09 ns | 1,211.11 ns | 1.417 |    3 | 5.8594 | 2.9297 |  154719 B |        1.00 |

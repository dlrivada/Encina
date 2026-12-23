```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.76GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.88 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                                | ShardCount | ItemsPerShard | Mean         | Error        | StdDev      | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------------ |----------- |-------------- |-------------:|-------------:|------------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **10**            |  **96,150.9 ns** | **12,728.59 ns** |   **697.70 ns** | **1.000** |    **0.00** |    **2** | **0.2441** | **0.1221** |    **6527 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 10            |     314.0 ns |     32.49 ns |     1.78 ns | 0.003 |    0.00 |    1 | 0.0148 |      - |     376 B |        0.06 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 10            | 101,501.2 ns | 91,884.31 ns | 5,036.49 ns | 1.056 |    0.05 |    2 | 0.2441 | 0.1221 |    6838 B |        1.05 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 10            |  95,371.1 ns |  6,370.18 ns |   349.17 ns | 0.992 |    0.01 |    2 | 0.2441 | 0.1221 |    6527 B |        1.00 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 10            |  95,173.3 ns | 19,639.14 ns | 1,076.49 ns | 0.990 |    0.01 |    2 | 0.2441 | 0.1221 |    6527 B |        1.00 |
|                                                       |            |               |              |              |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **100**           | **139,136.8 ns** |  **8,476.18 ns** |   **464.61 ns** | **1.000** |    **0.00** |    **2** | **0.7324** | **0.4883** |   **22723 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 100           |     539.6 ns |     43.28 ns |     2.37 ns | 0.004 |    0.00 |    1 | 0.1001 |      - |    2536 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 100           | 136,644.8 ns |  5,970.26 ns |   327.25 ns | 0.982 |    0.00 |    2 | 0.7324 | 0.4883 |   23035 B |        1.01 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 100           | 137,883.7 ns |  5,002.52 ns |   274.20 ns | 0.991 |    0.00 |    2 | 0.7324 | 0.4883 |   23675 B |        1.04 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 100           | 151,599.2 ns |  1,776.68 ns |    97.39 ns | 1.090 |    0.00 |    2 | 0.7324 | 0.4883 |   22723 B |        1.00 |
|                                                       |            |               |              |              |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **10**            | **125,350.5 ns** |  **5,546.56 ns** |   **304.03 ns** |  **1.00** |    **0.00** |    **2** | **0.7324** | **0.4883** |   **19726 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 10            |   1,378.2 ns |     80.09 ns |     4.39 ns |  0.01 |    0.00 |    1 | 0.0839 |      - |    2136 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 10            | 134,267.9 ns | 85,579.77 ns | 4,690.92 ns |  1.07 |    0.03 |    2 | 0.7324 | 0.4883 |   20038 B |        1.02 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 10            | 126,728.7 ns |  1,982.56 ns |   108.67 ns |  1.01 |    0.00 |    2 | 0.7324 | 0.4883 |   20677 B |        1.05 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 10            | 140,675.2 ns |  9,139.88 ns |   500.99 ns |  1.12 |    0.00 |    2 | 0.7324 | 0.4883 |   19726 B |        1.00 |
|                                                       |            |               |              |              |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **100**           | **639,157.7 ns** | **42,953.73 ns** | **2,354.44 ns** | **1.000** |    **0.00** |    **2** | **5.8594** | **3.9063** |  **154719 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 100           |   3,122.5 ns |    685.11 ns |    37.55 ns | 0.005 |    0.00 |    1 | 0.8011 | 0.0496 |   20136 B |        0.13 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 100           | 617,559.6 ns | 36,375.43 ns | 1,993.86 ns | 0.966 |    0.00 |    2 | 5.8594 | 4.8828 |  155031 B |        1.00 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 100           | 626,337.0 ns | 28,353.93 ns | 1,554.17 ns | 0.980 |    0.00 |    2 | 5.8594 | 2.9297 |  155671 B |        1.01 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 100           | 885,241.7 ns | 93,169.48 ns | 5,106.93 ns | 1.385 |    0.01 |    3 | 5.8594 | 2.9297 |  154719 B |        1.00 |

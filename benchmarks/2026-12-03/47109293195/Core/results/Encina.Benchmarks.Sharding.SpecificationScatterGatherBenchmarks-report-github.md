```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.36 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                                | ShardCount | ItemsPerShard | Mean         | Error         | StdDev      | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------------ |----------- |-------------- |-------------:|--------------:|------------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **10**            | **124,708.2 ns** |  **10,665.79 ns** |   **584.63 ns** | **1.000** |    **0.00** |    **2** | **0.2441** |      **-** |    **6519 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 10            |     308.5 ns |       4.95 ns |     0.27 ns | 0.002 |    0.00 |    1 | 0.0224 |      - |     376 B |        0.06 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 10            | 129,673.3 ns |   7,340.70 ns |   402.37 ns | 1.040 |    0.01 |    2 | 0.2441 |      - |    6830 B |        1.05 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 10            | 127,243.1 ns |  17,185.26 ns |   941.98 ns | 1.020 |    0.01 |    2 | 0.2441 |      - |    6519 B |        1.00 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 10            | 127,632.6 ns |   8,757.08 ns |   480.01 ns | 1.023 |    0.01 |    2 | 0.2441 |      - |    6519 B |        1.00 |
|                                                       |            |               |              |               |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **100**           | **165,553.3 ns** |  **10,000.08 ns** |   **548.14 ns** | **1.000** |    **0.00** |    **2** | **1.2207** | **0.9766** |   **22726 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 100           |     434.9 ns |     128.95 ns |     7.07 ns | 0.003 |    0.00 |    1 | 0.1512 | 0.0010 |    2536 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 100           | 166,642.1 ns |  14,603.67 ns |   800.48 ns | 1.007 |    0.01 |    2 | 1.2207 | 0.9766 |   23037 B |        1.01 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 100           | 167,549.4 ns |   9,136.36 ns |   500.79 ns | 1.012 |    0.00 |    2 | 1.2207 | 0.9766 |   23677 B |        1.04 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 100           | 177,894.3 ns |   9,655.42 ns |   529.25 ns | 1.075 |    0.00 |    2 | 1.2207 | 0.9766 |   22726 B |        1.00 |
|                                                       |            |               |              |               |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **10**            | **153,851.3 ns** |   **5,376.07 ns** |   **294.68 ns** | **1.000** |    **0.00** |    **2** | **0.9766** | **0.7324** |   **19724 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 10            |   1,318.9 ns |     262.70 ns |    14.40 ns | 0.009 |    0.00 |    1 | 0.1259 |      - |    2136 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 10            | 156,508.1 ns |  19,451.08 ns | 1,066.18 ns | 1.017 |    0.01 |    2 | 0.9766 | 0.7324 |   20036 B |        1.02 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 10            | 156,203.8 ns |  10,297.01 ns |   564.41 ns | 1.015 |    0.00 |    2 | 1.2207 | 0.9766 |   20680 B |        1.05 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 10            | 167,360.4 ns |   5,429.62 ns |   297.62 ns | 1.088 |    0.00 |    2 | 0.9766 | 0.7324 |   19724 B |        1.00 |
|                                                       |            |               |              |               |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **100**           | **598,947.7 ns** | **147,502.99 ns** | **8,085.14 ns** | **1.000** |    **0.00** |    **2** | **8.7891** | **3.9063** |  **154719 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 100           |   2,463.1 ns |   1,776.40 ns |    97.37 ns | 0.004 |    0.00 |    1 | 1.2016 | 0.0763 |   20136 B |        0.13 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 100           | 602,058.4 ns |  36,733.33 ns | 2,013.48 ns | 1.005 |    0.01 |    2 | 8.7891 | 3.9063 |  155031 B |        1.00 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 100           | 601,499.4 ns |  35,699.11 ns | 1,956.79 ns | 1.004 |    0.01 |    2 | 8.7891 | 3.9063 |  155671 B |        1.01 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 100           | 869,360.2 ns |  93,599.26 ns | 5,130.49 ns | 1.452 |    0.02 |    3 | 8.7891 | 3.9063 |  154719 B |        1.00 |

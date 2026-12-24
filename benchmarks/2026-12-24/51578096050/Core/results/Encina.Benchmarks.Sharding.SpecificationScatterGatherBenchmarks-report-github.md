```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.88 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                                | ShardCount | ItemsPerShard | Mean         | Error         | StdDev      | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------------ |----------- |-------------- |-------------:|--------------:|------------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **10**            | **125,591.1 ns** |  **17,654.41 ns** |   **967.70 ns** | **1.000** |    **0.00** |    **2** | **0.2441** |      **-** |    **6519 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 10            |     295.5 ns |      20.30 ns |     1.11 ns | 0.002 |    0.00 |    1 | 0.0224 |      - |     376 B |        0.06 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 10            | 127,615.1 ns |  10,841.12 ns |   594.24 ns | 1.016 |    0.01 |    2 | 0.2441 |      - |    6830 B |        1.05 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 10            | 126,286.9 ns |  26,150.05 ns | 1,433.37 ns | 1.006 |    0.01 |    2 | 0.2441 |      - |    6519 B |        1.00 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 10            | 128,926.1 ns |  60,988.53 ns | 3,342.99 ns | 1.027 |    0.02 |    2 | 0.2441 |      - |    6519 B |        1.00 |
|                                                       |            |               |              |               |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **100**           | **162,841.2 ns** |   **7,143.40 ns** |   **391.55 ns** | **1.000** |    **0.00** |    **2** | **1.2207** | **0.9766** |   **22726 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 100           |     390.2 ns |      69.45 ns |     3.81 ns | 0.002 |    0.00 |    1 | 0.1512 | 0.0010 |    2536 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 100           | 166,359.4 ns |  10,585.98 ns |   580.25 ns | 1.022 |    0.00 |    2 | 1.2207 | 0.9766 |   23037 B |        1.01 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 100           | 164,412.9 ns |  12,022.95 ns |   659.02 ns | 1.010 |    0.00 |    2 | 1.2207 | 0.9766 |   23677 B |        1.04 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 100           | 176,881.9 ns |  26,828.16 ns | 1,470.54 ns | 1.086 |    0.01 |    2 | 1.2207 | 0.9766 |   22726 B |        1.00 |
|                                                       |            |               |              |               |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **10**            | **152,226.7 ns** |  **10,653.33 ns** |   **583.95 ns** | **1.000** |    **0.00** |    **2** | **0.9766** | **0.7324** |   **19724 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 10            |   1,228.8 ns |     213.93 ns |    11.73 ns | 0.008 |    0.00 |    1 | 0.1259 |      - |    2136 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 10            | 155,447.0 ns |  15,121.98 ns |   828.89 ns | 1.021 |    0.01 |    2 | 0.9766 | 0.7324 |   20036 B |        1.02 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 10            | 153,858.0 ns |   9,287.71 ns |   509.09 ns | 1.011 |    0.00 |    2 | 1.2207 | 0.9766 |   20680 B |        1.05 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 10            | 166,246.0 ns |   5,658.65 ns |   310.17 ns | 1.092 |    0.00 |    2 | 0.9766 | 0.7324 |   19724 B |        1.00 |
|                                                       |            |               |              |               |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **100**           | **597,040.1 ns** |  **22,975.63 ns** | **1,259.37 ns** | **1.000** |    **0.00** |    **2** | **8.7891** | **3.9063** |  **154719 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 100           |   2,153.5 ns |     475.46 ns |    26.06 ns | 0.004 |    0.00 |    1 | 1.2016 | 0.0763 |   20136 B |        0.13 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 100           | 599,247.9 ns |  13,267.24 ns |   727.22 ns | 1.004 |    0.00 |    2 | 8.7891 | 3.9063 |  155031 B |        1.00 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 100           | 670,956.8 ns |  43,504.27 ns | 2,384.62 ns | 1.124 |    0.00 |    2 | 8.7891 | 3.9063 |  155671 B |        1.01 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 100           | 844,553.2 ns | 121,707.09 ns | 6,671.18 ns | 1.415 |    0.01 |    3 | 8.7891 | 3.9063 |  154719 B |        1.00 |

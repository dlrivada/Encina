```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.07GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.79 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                                | ShardCount | ItemsPerShard | Mean         | Error         | StdDev       | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------------ |----------- |-------------- |-------------:|--------------:|-------------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **10**            |  **37,628.1 ns** |   **4,908.61 ns** |    **269.06 ns** | **1.000** |    **0.00** |    **2** | **0.0610** |      **-** |    **6531 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 10            |     239.0 ns |       7.38 ns |      0.40 ns | 0.006 |    0.00 |    1 | 0.0043 |      - |     376 B |        0.06 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 10            |  37,663.2 ns |   7,398.74 ns |    405.55 ns | 1.001 |    0.01 |    2 | 0.0610 |      - |    6842 B |        1.05 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 10            |  36,817.5 ns |   8,766.76 ns |    480.54 ns | 0.978 |    0.01 |    2 | 0.0610 |      - |    6531 B |        1.00 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 10            |  41,499.2 ns |  57,027.53 ns |  3,125.87 ns | 1.103 |    0.07 |    2 | 0.0610 |      - |    6531 B |        1.00 |
|                                                       |            |               |              |               |              |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **100**           |  **74,080.1 ns** |  **32,652.17 ns** |  **1,789.78 ns** | **1.000** |    **0.00** |    **2** | **0.2441** | **0.1221** |   **22726 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 100           |     365.7 ns |     211.12 ns |     11.57 ns | 0.005 |    0.00 |    1 | 0.0300 |      - |    2536 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 100           |  74,624.6 ns |  19,843.41 ns |  1,087.68 ns | 1.008 |    0.02 |    2 | 0.2441 | 0.1221 |   23037 B |        1.01 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 100           |  73,152.0 ns |  33,247.80 ns |  1,822.42 ns | 0.988 |    0.03 |    2 | 0.2441 | 0.1221 |   23677 B |        1.04 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 100           |  85,909.4 ns |  45,838.05 ns |  2,512.54 ns | 1.160 |    0.04 |    2 | 0.2441 | 0.1221 |   22726 B |        1.00 |
|                                                       |            |               |              |               |              |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **10**            |  **66,028.5 ns** |  **51,685.61 ns** |  **2,833.06 ns** |  **1.00** |    **0.00** |    **2** | **0.1221** |      **-** |   **19716 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 10            |   1,129.4 ns |     340.32 ns |     18.65 ns |  0.02 |    0.00 |    1 | 0.0248 |      - |    2136 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 10            |  60,287.1 ns |   8,742.32 ns |    479.20 ns |  0.91 |    0.03 |    2 | 0.1221 |      - |   20028 B |        1.02 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 10            |  74,950.9 ns |  69,721.42 ns |  3,821.67 ns |  1.14 |    0.07 |    2 | 0.2441 | 0.1221 |   20680 B |        1.05 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 10            |  71,518.4 ns |  11,220.65 ns |    615.04 ns |  1.08 |    0.04 |    2 | 0.1221 |      - |   19716 B |        1.00 |
|                                                       |            |               |              |               |              |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **100**           | **461,709.2 ns** |  **26,001.83 ns** |  **1,425.25 ns** | **1.000** |    **0.00** |    **2** | **1.4648** | **0.9766** |  **154723 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 100           |   2,390.7 ns |   5,337.49 ns |    292.57 ns | 0.005 |    0.00 |    1 | 0.2403 | 0.0153 |   20136 B |        0.13 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 100           | 461,421.7 ns | 244,387.27 ns | 13,395.69 ns | 0.999 |    0.03 |    2 | 1.4648 | 0.9766 |  155035 B |        1.00 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 100           | 486,194.8 ns | 672,782.12 ns | 36,877.46 ns | 1.053 |    0.07 |    2 | 1.4648 | 0.9766 |  155675 B |        1.01 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 100           | 700,311.9 ns | 500,766.32 ns | 27,448.69 ns | 1.517 |    0.05 |    3 | 0.9766 |      - |  154709 B |        1.00 |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.53 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                                | ShardCount | ItemsPerShard | Mean         | Error         | StdDev      | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------------ |----------- |-------------- |-------------:|--------------:|------------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **10**            | **128,487.6 ns** |  **12,469.39 ns** |   **683.49 ns** | **1.000** |    **0.00** |    **2** | **0.2441** |      **-** |    **6519 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 10            |     297.4 ns |      94.49 ns |     5.18 ns | 0.002 |    0.00 |    1 | 0.0224 |      - |     376 B |        0.06 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 10            | 131,939.2 ns |  25,730.45 ns | 1,410.37 ns | 1.027 |    0.01 |    2 | 0.2441 |      - |    6830 B |        1.05 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 10            | 128,995.4 ns |  18,350.99 ns | 1,005.88 ns | 1.004 |    0.01 |    2 | 0.2441 |      - |    6519 B |        1.00 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 10            | 128,828.9 ns |  14,759.25 ns |   809.00 ns | 1.003 |    0.01 |    2 | 0.2441 |      - |    6519 B |        1.00 |
|                                                       |            |               |              |               |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **100**           | **172,409.5 ns** |  **13,122.13 ns** |   **719.27 ns** | **1.000** |    **0.00** |    **2** | **1.2207** | **0.9766** |   **22726 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 100           |     413.5 ns |      65.76 ns |     3.60 ns | 0.002 |    0.00 |    1 | 0.1512 | 0.0010 |    2536 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 100           | 175,744.6 ns |   6,545.38 ns |   358.77 ns | 1.019 |    0.00 |    2 | 1.2207 | 0.9766 |   23037 B |        1.01 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 100           | 176,579.4 ns |  36,669.51 ns | 2,009.98 ns | 1.024 |    0.01 |    2 | 1.2207 | 0.9766 |   23677 B |        1.04 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 100           | 187,980.3 ns |  10,338.10 ns |   566.67 ns | 1.090 |    0.00 |    2 | 1.2207 | 0.9766 |   22726 B |        1.00 |
|                                                       |            |               |              |               |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **10**            | **164,181.5 ns** |  **72,067.61 ns** | **3,950.27 ns** | **1.000** |    **0.00** |    **2** | **0.9766** | **0.7324** |   **19724 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 10            |   1,289.7 ns |     241.03 ns |    13.21 ns | 0.008 |    0.00 |    1 | 0.1259 |      - |    2136 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 10            | 166,311.0 ns |  21,598.03 ns | 1,183.86 ns | 1.013 |    0.02 |    2 | 0.9766 | 0.7324 |   20036 B |        1.02 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 10            | 166,499.4 ns |  19,164.42 ns | 1,050.47 ns | 1.015 |    0.02 |    2 | 1.2207 | 0.9766 |   20680 B |        1.05 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 10            | 176,937.2 ns |  25,624.38 ns | 1,404.56 ns | 1.078 |    0.02 |    2 | 0.9766 | 0.7324 |   19724 B |        1.00 |
|                                                       |            |               |              |               |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **100**           | **635,222.1 ns** |  **58,550.38 ns** | **3,209.34 ns** | **1.000** |    **0.00** |    **2** | **8.7891** | **3.9063** |  **154719 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 100           |   2,284.9 ns |     823.60 ns |    45.14 ns | 0.004 |    0.00 |    1 | 1.2016 | 0.0763 |   20136 B |        0.13 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 100           | 631,613.8 ns | 100,306.37 ns | 5,498.13 ns | 0.994 |    0.01 |    2 | 8.7891 | 3.9063 |  155031 B |        1.00 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 100           | 625,676.1 ns |     784.48 ns |    43.00 ns | 0.985 |    0.00 |    2 | 8.7891 | 3.9063 |  155671 B |        1.01 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 100           | 889,362.6 ns |  31,414.19 ns | 1,721.92 ns | 1.400 |    0.01 |    3 | 8.7891 | 3.9063 |  154719 B |        1.00 |

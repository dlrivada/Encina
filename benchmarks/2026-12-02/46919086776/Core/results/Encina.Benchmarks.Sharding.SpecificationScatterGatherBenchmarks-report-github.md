```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.37 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                                | ShardCount | ItemsPerShard | Mean         | Error         | StdDev       | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------------ |----------- |-------------- |-------------:|--------------:|-------------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **10**            |  **92,639.3 ns** |   **5,233.06 ns** |    **286.84 ns** | **1.000** |    **0.00** |    **2** | **0.3662** | **0.2441** |    **6527 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 10            |     258.4 ns |      38.30 ns |      2.10 ns | 0.003 |    0.00 |    1 | 0.0224 |      - |     376 B |        0.06 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 10            |  93,792.4 ns |   6,671.27 ns |    365.68 ns | 1.012 |    0.00 |    2 | 0.3662 | 0.2441 |    6838 B |        1.05 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 10            |  92,853.7 ns |  10,988.48 ns |    602.32 ns | 1.002 |    0.01 |    2 | 0.3662 | 0.2441 |    6527 B |        1.00 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 10            |  92,975.5 ns |   9,684.69 ns |    530.85 ns | 1.004 |    0.01 |    2 | 0.3662 | 0.2441 |    6527 B |        1.00 |
|                                                       |            |               |              |               |              |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **100**           | **127,091.3 ns** |  **35,473.94 ns** |  **1,944.45 ns** | **1.000** |    **0.00** |    **2** | **1.2207** | **0.9766** |   **22726 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 100           |     363.9 ns |      74.51 ns |      4.08 ns | 0.003 |    0.00 |    1 | 0.1512 | 0.0010 |    2536 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 100           | 126,021.3 ns |  11,899.01 ns |    652.22 ns | 0.992 |    0.01 |    2 | 1.2207 | 0.9766 |   23037 B |        1.01 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 100           | 126,695.1 ns |  12,707.72 ns |    696.55 ns | 0.997 |    0.01 |    2 | 1.2207 | 0.9766 |   23677 B |        1.04 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 100           | 139,762.4 ns | 107,372.65 ns |  5,885.46 ns | 1.100 |    0.04 |    2 | 1.2207 | 0.9766 |   22726 B |        1.00 |
|                                                       |            |               |              |               |              |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **10**            | **118,616.6 ns** |   **7,766.41 ns** |    **425.70 ns** | **1.000** |    **0.00** |    **2** | **1.0986** | **0.9766** |   **19726 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 10            |   1,120.1 ns |     618.68 ns |     33.91 ns | 0.009 |    0.00 |    1 | 0.1259 |      - |    2136 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 10            | 118,013.3 ns |   2,145.40 ns |    117.60 ns | 0.995 |    0.00 |    2 | 1.0986 | 0.9766 |   20038 B |        1.02 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 10            | 118,022.6 ns |   8,963.68 ns |    491.33 ns | 0.995 |    0.00 |    2 | 1.2207 | 1.0986 |   20680 B |        1.05 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 10            | 127,129.6 ns |  11,562.36 ns |    633.77 ns | 1.072 |    0.01 |    2 | 0.9766 | 0.7324 |   19724 B |        1.00 |
|                                                       |            |               |              |               |              |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **100**           | **504,499.4 ns** | **313,675.84 ns** | **17,193.63 ns** | **1.000** |    **0.00** |    **2** | **8.7891** | **3.9063** |  **154719 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 100           |   2,008.4 ns |     244.16 ns |     13.38 ns | 0.004 |    0.00 |    1 | 1.2016 | 0.0782 |   20136 B |        0.13 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 100           | 480,480.8 ns |  16,443.46 ns |    901.32 ns | 0.953 |    0.03 |    2 | 8.7891 | 4.3945 |  155039 B |        1.00 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 100           | 483,378.8 ns |  25,070.65 ns |  1,374.21 ns | 0.959 |    0.03 |    2 | 9.2773 | 4.3945 |  155680 B |        1.01 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 100           | 713,806.3 ns |  61,290.22 ns |  3,359.52 ns | 1.416 |    0.04 |    3 | 8.7891 | 3.9063 |  154719 B |        1.00 |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.36GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                                | ShardCount | ItemsPerShard | Mean         | Error        | StdDev       | Median       | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------------ |----------- |-------------- |-------------:|-------------:|-------------:|-------------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **10**            |  **22,982.4 ns** |    **455.20 ns** |    **652.83 ns** |  **22,991.7 ns** | **1.000** |    **0.00** |    **2** | **0.3662** | **0.3357** |    **6534 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 10            |     177.6 ns |      2.05 ns |      2.81 ns |     177.4 ns | 0.008 |    0.00 |    1 | 0.0224 |      - |     376 B |        0.06 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 10            |  24,278.1 ns |    239.97 ns |    328.48 ns |  24,308.6 ns | 1.057 |    0.03 |    2 | 0.3967 | 0.3662 |    6847 B |        1.05 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 10            |  23,131.4 ns |    243.17 ns |    340.89 ns |  23,124.4 ns | 1.007 |    0.03 |    2 | 0.3662 | 0.3357 |    6534 B |        1.00 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 10            |  23,723.5 ns |    655.71 ns |    961.13 ns |  23,584.5 ns | 1.033 |    0.05 |    2 | 0.3662 | 0.3357 |    6534 B |        1.00 |
|                                                       |            |               |              |              |              |              |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **100**           |  **48,441.1 ns** |    **525.73 ns** |    **737.00 ns** |  **48,453.3 ns** | **1.000** |    **0.00** |    **2** | **1.3428** | **1.2817** |   **22736 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 100           |     266.9 ns |      4.74 ns |      7.09 ns |     265.4 ns | 0.006 |    0.00 |    1 | 0.1512 | 0.0010 |    2536 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 100           |  48,902.0 ns |    936.19 ns |  1,372.26 ns |  48,510.1 ns | 1.010 |    0.03 |    2 | 1.3428 | 1.2817 |   23047 B |        1.01 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 100           |  48,814.1 ns |    429.66 ns |    573.58 ns |  48,783.1 ns | 1.008 |    0.02 |    2 | 1.4038 | 1.3428 |   23688 B |        1.04 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 100           |  57,236.2 ns |    848.68 ns |  1,217.15 ns |  57,514.6 ns | 1.182 |    0.03 |    3 | 1.3428 | 1.2817 |   22736 B |        1.00 |
|                                                       |            |               |              |              |              |              |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **10**            |  **40,281.8 ns** |    **414.78 ns** |    **594.87 ns** |  **40,225.4 ns** |  **1.00** |    **0.00** |    **2** | **1.1597** | **1.0986** |   **19736 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 10            |     839.9 ns |     11.87 ns |     17.77 ns |     839.9 ns |  0.02 |    0.00 |    1 | 0.1268 | 0.0010 |    2136 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 10            |  41,586.7 ns |    400.73 ns |    574.71 ns |  41,543.6 ns |  1.03 |    0.02 |    2 | 1.1597 | 1.0986 |   20047 B |        1.02 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 10            |  41,794.6 ns |    495.45 ns |    710.55 ns |  41,883.3 ns |  1.04 |    0.02 |    2 | 1.2207 | 1.1597 |   20688 B |        1.05 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 10            |  49,161.2 ns |    299.22 ns |    409.58 ns |  49,125.2 ns |  1.22 |    0.02 |    3 | 1.1597 | 1.0986 |   19736 B |        1.00 |
|                                                       |            |               |              |              |              |              |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **100**           | **329,478.0 ns** |  **5,590.98 ns** |  **8,018.41 ns** | **332,417.6 ns** | **1.000** |    **0.00** |    **2** | **8.7891** | **4.3945** |  **154727 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 100           |   1,542.4 ns |     36.81 ns |     55.09 ns |   1,536.0 ns | 0.005 |    0.00 |    1 | 1.2016 | 0.0782 |   20136 B |        0.13 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 100           | 340,675.9 ns |  1,718.04 ns |  2,463.97 ns | 340,969.6 ns | 1.035 |    0.03 |    2 | 8.7891 | 4.3945 |  155039 B |        1.00 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 100           | 331,750.8 ns | 12,195.82 ns | 17,490.88 ns | 342,121.5 ns | 1.007 |    0.06 |    2 | 9.2773 | 4.3945 |  155680 B |        1.01 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 100           | 500,988.5 ns |  5,079.97 ns |  7,285.54 ns | 502,282.0 ns | 1.521 |    0.04 |    3 | 8.7891 | 3.9063 |  154727 B |        1.00 |

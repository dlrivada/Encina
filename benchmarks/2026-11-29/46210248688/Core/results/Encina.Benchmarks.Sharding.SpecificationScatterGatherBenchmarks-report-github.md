```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                                | ShardCount | ItemsPerShard | Mean         | Error       | StdDev      | Median       | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------------ |----------- |-------------- |-------------:|------------:|------------:|-------------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **10**            |  **30,595.9 ns** |   **123.92 ns** |   **185.47 ns** |  **30,604.9 ns** | **1.000** |    **0.01** |    **2** | **0.0610** |      **-** |    **6539 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 10            |     279.5 ns |     2.16 ns |     3.17 ns |     277.4 ns | 0.009 |    0.00 |    1 | 0.0043 |      - |     376 B |        0.06 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 10            |  31,357.3 ns |   187.06 ns |   279.98 ns |  31,316.8 ns | 1.025 |    0.01 |    2 | 0.0610 |      - |    6850 B |        1.05 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 10            |  30,811.2 ns |   139.11 ns |   203.90 ns |  30,830.1 ns | 1.007 |    0.01 |    2 | 0.0610 |      - |    6539 B |        1.00 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 10            |  31,912.6 ns |   249.56 ns |   373.52 ns |  31,911.1 ns | 1.043 |    0.01 |    2 | 0.0610 |      - |    6539 B |        1.00 |
|                                                       |            |               |              |             |             |              |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **100**           |  **70,115.1 ns** |   **818.56 ns** | **1,225.19 ns** |  **70,353.4 ns** | **1.000** |    **0.02** |    **2** | **0.2441** | **0.1221** |   **22742 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 100           |     504.6 ns |     9.15 ns |    13.69 ns |     502.3 ns | 0.007 |    0.00 |    1 | 0.0296 |      - |    2536 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 100           |  69,936.8 ns |   308.14 ns |   441.93 ns |  69,881.3 ns | 0.998 |    0.02 |    2 | 0.2441 | 0.1221 |   23053 B |        1.01 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 100           |  70,131.5 ns |   446.20 ns |   639.92 ns |  70,077.5 ns | 1.001 |    0.02 |    2 | 0.2441 | 0.1221 |   23693 B |        1.04 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 100           |  82,607.3 ns |   353.93 ns |   496.16 ns |  82,558.1 ns | 1.179 |    0.02 |    3 | 0.2441 | 0.1221 |   22742 B |        1.00 |
|                                                       |            |               |              |             |             |              |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **10**            |  **58,384.1 ns** |   **249.91 ns** |   **358.41 ns** |  **58,440.6 ns** |  **1.00** |    **0.01** |    **2** | **0.1831** | **0.1221** |   **19739 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 10            |   1,356.3 ns |     8.80 ns |    13.17 ns |   1,352.2 ns |  0.02 |    0.00 |    1 | 0.0248 |      - |    2136 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 10            |  60,023.7 ns |   350.58 ns |   524.74 ns |  60,018.9 ns |  1.03 |    0.01 |    2 | 0.1831 | 0.1221 |   20050 B |        1.02 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 10            |  61,248.7 ns |   446.44 ns |   668.21 ns |  61,231.0 ns |  1.05 |    0.01 |    2 | 0.2441 | 0.1221 |   20696 B |        1.05 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 10            |  70,205.4 ns |   554.43 ns |   829.85 ns |  70,297.3 ns |  1.20 |    0.02 |    3 | 0.1221 |      - |   19732 B |        1.00 |
|                                                       |            |               |              |             |             |              |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **100**           | **471,772.0 ns** |   **611.55 ns** |   **915.34 ns** | **471,842.1 ns** | **1.000** |    **0.00** |    **2** | **1.4648** | **0.9766** |  **154731 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 100           |   2,696.2 ns |    95.71 ns |   143.25 ns |   2,644.7 ns | 0.006 |    0.00 |    1 | 0.2403 | 0.0153 |   20136 B |        0.13 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 100           | 477,548.5 ns | 1,743.91 ns | 2,610.20 ns | 477,723.9 ns | 1.012 |    0.01 |    2 | 1.4648 | 0.9766 |  155043 B |        1.00 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 100           | 476,396.1 ns |   953.20 ns | 1,426.71 ns | 476,695.8 ns | 1.010 |    0.00 |    2 | 1.4648 | 0.9766 |  155683 B |        1.01 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 100           | 721,204.5 ns | 1,559.25 ns | 2,236.23 ns | 721,136.3 ns | 1.529 |    0.01 |    3 | 0.9766 |      - |  154725 B |        1.00 |

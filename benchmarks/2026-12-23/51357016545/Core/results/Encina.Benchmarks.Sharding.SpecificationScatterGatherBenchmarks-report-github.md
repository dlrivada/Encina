```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.30GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.69 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                                | ShardCount | ItemsPerShard | Mean         | Error         | StdDev      | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------------ |----------- |-------------- |-------------:|--------------:|------------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **10**            |  **51,878.3 ns** |     **478.73 ns** |    **26.24 ns** | **1.000** |    **0.00** |    **2** | **0.0610** |      **-** |    **6531 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 10            |     332.5 ns |      40.99 ns |     2.25 ns | 0.006 |    0.00 |    1 | 0.0043 |      - |     376 B |        0.06 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 10            |  54,135.1 ns |   1,828.10 ns |   100.20 ns | 1.044 |    0.00 |    2 | 0.0610 |      - |    6842 B |        1.05 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 10            |  53,586.5 ns |  22,340.21 ns | 1,224.54 ns | 1.033 |    0.02 |    2 | 0.0610 |      - |    6531 B |        1.00 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 10            |  55,776.9 ns |   1,485.24 ns |    81.41 ns | 1.075 |    0.00 |    2 | 0.0610 |      - |    6531 B |        1.00 |
|                                                       |            |               |              |               |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **100**           | **104,939.8 ns** |  **11,266.44 ns** |   **617.55 ns** | **1.000** |    **0.00** |    **2** | **0.2441** | **0.1221** |   **22726 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 100           |     571.4 ns |     245.84 ns |    13.48 ns | 0.005 |    0.00 |    1 | 0.0296 |      - |    2536 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 100           | 106,967.9 ns |  24,350.27 ns | 1,334.72 ns | 1.019 |    0.01 |    2 | 0.2441 | 0.1221 |   23037 B |        1.01 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 100           | 105,868.0 ns |   7,790.25 ns |   427.01 ns | 1.009 |    0.01 |    2 | 0.2441 | 0.1221 |   23677 B |        1.04 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 100           | 119,477.7 ns |  11,105.87 ns |   608.75 ns | 1.139 |    0.01 |    2 | 0.2441 |      - |   22726 B |        1.00 |
|                                                       |            |               |              |               |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **10**            |  **89,623.4 ns** |   **3,139.33 ns** |   **172.08 ns** |  **1.00** |    **0.00** |    **2** | **0.1221** |      **-** |   **19716 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 10            |   1,528.2 ns |      36.22 ns |     1.99 ns |  0.02 |    0.00 |    1 | 0.0248 |      - |    2136 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 10            |  89,291.4 ns |   2,465.13 ns |   135.12 ns |  1.00 |    0.00 |    2 | 0.1221 |      - |   20028 B |        1.02 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 10            |  91,701.3 ns |   1,550.60 ns |    84.99 ns |  1.02 |    0.00 |    2 | 0.2441 | 0.1221 |   20680 B |        1.05 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 10            | 106,688.2 ns |   6,151.32 ns |   337.17 ns |  1.19 |    0.00 |    2 | 0.1221 |      - |   19716 B |        1.00 |
|                                                       |            |               |              |               |             |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **100**           | **686,513.7 ns** |   **1,808.96 ns** |    **99.16 ns** | **1.000** |    **0.00** |    **2** | **0.9766** |      **-** |  **154709 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 100           |   2,794.5 ns |     763.96 ns |    41.88 ns | 0.004 |    0.00 |    1 | 0.2403 | 0.0153 |   20136 B |        0.13 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 100           | 680,450.7 ns | 154,764.17 ns | 8,483.15 ns | 0.991 |    0.01 |    2 | 0.9766 |      - |  155021 B |        1.00 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 100           | 682,296.9 ns |  50,755.48 ns | 2,782.08 ns | 0.994 |    0.00 |    2 | 0.9766 |      - |  155661 B |        1.01 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 100           | 984,697.3 ns |  82,459.31 ns | 4,519.87 ns | 1.434 |    0.01 |    3 |      - |      - |  154696 B |        1.00 |

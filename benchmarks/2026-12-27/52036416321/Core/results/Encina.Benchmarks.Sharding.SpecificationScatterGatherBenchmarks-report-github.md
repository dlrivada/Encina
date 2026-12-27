```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.53 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                                | ShardCount | ItemsPerShard | Mean         | Error       | StdDev      | Median       | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------------ |----------- |-------------- |-------------:|------------:|------------:|-------------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **10**            |  **37,208.9 ns** |   **463.96 ns** |   **694.43 ns** |  **37,345.2 ns** | **1.000** |    **0.00** |    **2** | **0.0610** |      **-** |    **6531 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 10            |     246.6 ns |     0.96 ns |     1.43 ns |     246.5 ns | 0.007 |    0.00 |    1 | 0.0043 |      - |     376 B |        0.06 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 10            |  38,028.6 ns |   393.85 ns |   577.30 ns |  38,113.5 ns | 1.022 |    0.02 |    2 | 0.0610 |      - |    6842 B |        1.05 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 10            |  36,811.7 ns |   188.01 ns |   275.58 ns |  36,841.0 ns | 0.990 |    0.02 |    2 | 0.0610 |      - |    6531 B |        1.00 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 10            |  38,037.3 ns |   269.18 ns |   394.57 ns |  37,969.9 ns | 1.023 |    0.02 |    2 | 0.0610 |      - |    6531 B |        1.00 |
|                                                       |            |               |              |             |             |              |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **100**           |  **77,181.8 ns** |   **232.70 ns** |   **348.30 ns** |  **77,165.9 ns** | **1.000** |    **0.00** |    **2** | **0.2441** | **0.1221** |   **22734 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 100           |     381.5 ns |     4.98 ns |     7.30 ns |     379.8 ns | 0.005 |    0.00 |    1 | 0.0300 |      - |    2536 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 100           |  76,318.6 ns |   356.49 ns |   533.58 ns |  76,538.1 ns | 0.989 |    0.01 |    2 | 0.2441 | 0.1221 |   23045 B |        1.01 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 100           |  75,097.4 ns |   354.27 ns |   519.29 ns |  75,284.3 ns | 0.973 |    0.01 |    2 | 0.2441 | 0.1221 |   23685 B |        1.04 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 100           |  87,320.1 ns |   271.35 ns |   406.14 ns |  87,231.6 ns | 1.131 |    0.01 |    3 | 0.2441 | 0.1221 |   22734 B |        1.00 |
|                                                       |            |               |              |             |             |              |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **10**            |  **62,148.3 ns** |   **398.97 ns** |   **597.15 ns** |  **62,183.4 ns** |  **1.00** |    **0.00** |    **2** | **0.1221** |      **-** |   **19724 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 10            |   1,177.1 ns |    11.14 ns |    16.33 ns |   1,173.5 ns |  0.02 |    0.00 |    1 | 0.0248 |      - |    2136 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 10            |  63,502.1 ns |   362.62 ns |   542.75 ns |  63,524.0 ns |  1.02 |    0.01 |    2 | 0.1221 |      - |   20036 B |        1.02 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 10            |  66,741.2 ns |   536.70 ns |   786.69 ns |  66,796.4 ns |  1.07 |    0.02 |    3 | 0.2441 | 0.1221 |   20688 B |        1.05 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 10            |  74,745.8 ns |   327.32 ns |   489.92 ns |  74,715.5 ns |  1.20 |    0.01 |    4 | 0.1221 |      - |   19724 B |        1.00 |
|                                                       |            |               |              |             |             |              |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **100**           | **491,506.4 ns** | **1,643.28 ns** | **2,459.59 ns** | **491,826.5 ns** | **1.000** |    **0.00** |    **2** | **0.9766** |      **-** |  **154717 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 100           |   2,608.2 ns |    79.12 ns |   118.43 ns |   2,626.7 ns | 0.005 |    0.00 |    1 | 0.2403 | 0.0153 |   20136 B |        0.13 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 100           | 484,864.8 ns | 3,049.15 ns | 4,469.40 ns | 487,640.9 ns | 0.987 |    0.01 |    2 | 1.4648 | 0.9766 |  155035 B |        1.00 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 100           | 483,663.3 ns | 1,696.57 ns | 2,433.17 ns | 482,445.3 ns | 0.984 |    0.01 |    2 | 1.4648 | 0.9766 |  155675 B |        1.01 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 100           | 716,638.8 ns | 1,411.92 ns | 2,113.30 ns | 716,582.3 ns | 1.458 |    0.01 |    3 | 0.9766 |      - |  154717 B |        1.00 |

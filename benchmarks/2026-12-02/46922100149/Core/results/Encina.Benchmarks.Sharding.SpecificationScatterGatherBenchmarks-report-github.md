```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.97GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.09 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                                | ShardCount | ItemsPerShard | Mean         | Error        | StdDev      | Ratio | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------------ |----------- |-------------- |-------------:|-------------:|------------:|------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **10**            |  **34,373.3 ns** |  **1,860.93 ns** |   **102.00 ns** | **1.000** |    **2** | **0.0610** |      **-** |    **6531 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 10            |     258.6 ns |     14.22 ns |     0.78 ns | 0.008 |    1 | 0.0043 |      - |     376 B |        0.06 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 10            |  34,988.6 ns |  4,248.62 ns |   232.88 ns | 1.018 |    2 | 0.0610 |      - |    6842 B |        1.05 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 10            |  34,944.0 ns |  3,447.91 ns |   188.99 ns | 1.017 |    2 | 0.0610 |      - |    6531 B |        1.00 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 10            |  34,749.9 ns |    529.30 ns |    29.01 ns | 1.011 |    2 | 0.0610 |      - |    6531 B |        1.00 |
|                                                       |            |               |              |              |             |       |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **100**           |  **73,642.1 ns** |  **5,101.28 ns** |   **279.62 ns** | **1.000** |    **2** | **0.2441** | **0.1221** |   **22726 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 100           |     411.5 ns |    377.34 ns |    20.68 ns | 0.006 |    1 | 0.0300 |      - |    2536 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 100           |  74,420.0 ns |  6,217.42 ns |   340.80 ns | 1.011 |    2 | 0.2441 | 0.1221 |   23037 B |        1.01 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 100           |  74,472.5 ns | 14,867.32 ns |   814.93 ns | 1.011 |    2 | 0.2441 | 0.1221 |   23677 B |        1.04 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 100           |  85,768.1 ns |  9,737.96 ns |   533.77 ns | 1.165 |    2 | 0.2441 | 0.1221 |   22726 B |        1.00 |
|                                                       |            |               |              |              |             |       |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **10**            |  **61,095.6 ns** |  **6,444.27 ns** |   **353.23 ns** |  **1.00** |    **2** | **0.1221** |      **-** |   **19716 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 10            |   1,218.2 ns |    186.34 ns |    10.21 ns |  0.02 |    1 | 0.0248 |      - |    2136 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 10            |  60,586.6 ns |  2,847.50 ns |   156.08 ns |  0.99 |    2 | 0.1221 |      - |   20028 B |        1.02 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 10            |  64,444.3 ns |  8,478.41 ns |   464.73 ns |  1.05 |    2 | 0.2441 | 0.1221 |   20680 B |        1.05 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 10            |  71,959.1 ns |  4,574.63 ns |   250.75 ns |  1.18 |    2 | 0.1221 |      - |   19716 B |        1.00 |
|                                                       |            |               |              |              |             |       |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **100**           | **489,507.7 ns** | **17,796.95 ns** |   **975.51 ns** | **1.000** |    **2** | **0.9766** |      **-** |  **154709 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 100           |   2,087.8 ns |    321.83 ns |    17.64 ns | 0.004 |    1 | 0.2403 | 0.0153 |   20136 B |        0.13 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 100           | 486,428.3 ns |  7,194.26 ns |   394.34 ns | 0.994 |    2 | 1.4648 | 0.9766 |  155035 B |        1.00 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 100           | 489,551.1 ns | 33,936.16 ns | 1,860.16 ns | 1.000 |    2 | 0.9766 |      - |  155661 B |        1.01 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 100           | 723,149.4 ns | 12,267.13 ns |   672.40 ns | 1.477 |    3 | 0.9766 |      - |  154709 B |        1.00 |

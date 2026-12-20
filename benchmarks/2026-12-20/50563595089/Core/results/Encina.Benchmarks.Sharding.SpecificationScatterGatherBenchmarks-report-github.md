```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.18 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                                | ShardCount | ItemsPerShard | Mean         | Error        | StdDev       | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------------ |----------- |-------------- |-------------:|-------------:|-------------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **10**            | **126,021.0 ns** |    **331.68 ns** |    **475.68 ns** | **1.000** |    **0.00** |    **2** | **0.2441** |      **-** |    **6527 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 10            |     284.6 ns |      2.08 ns |      3.05 ns | 0.002 |    0.00 |    1 | 0.0224 |      - |     376 B |        0.06 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 10            | 128,067.2 ns |    237.30 ns |    340.34 ns | 1.016 |    0.00 |    2 | 0.2441 |      - |    6838 B |        1.05 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 10            | 125,958.2 ns |    436.87 ns |    612.43 ns | 1.000 |    0.01 |    2 | 0.2441 |      - |    6527 B |        1.00 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 10            | 126,506.5 ns |    435.16 ns |    610.03 ns | 1.004 |    0.01 |    2 | 0.2441 |      - |    6527 B |        1.00 |
|                                                       |            |               |              |              |              |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **100**           | **163,744.0 ns** |    **406.09 ns** |    **607.82 ns** | **1.000** |    **0.00** |    **2** | **1.2207** | **0.9766** |   **22734 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 100           |     397.1 ns |      3.20 ns |      4.70 ns | 0.002 |    0.00 |    1 | 0.1512 | 0.0010 |    2536 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 100           | 165,822.6 ns |    274.21 ns |    401.93 ns | 1.013 |    0.00 |    2 | 1.2207 | 0.9766 |   23045 B |        1.01 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 100           | 166,089.6 ns |    452.55 ns |    677.35 ns | 1.014 |    0.01 |    2 | 1.2207 | 0.9766 |   23685 B |        1.04 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 100           | 176,926.3 ns |    540.78 ns |    775.57 ns | 1.081 |    0.01 |    3 | 1.2207 | 0.9766 |   22734 B |        1.00 |
|                                                       |            |               |              |              |              |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **10**            | **153,775.1 ns** |    **378.12 ns** |    **554.25 ns** | **1.000** |    **0.00** |    **2** | **0.9766** | **0.7324** |   **19732 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 10            |   1,234.3 ns |      9.09 ns |     13.61 ns | 0.008 |    0.00 |    1 | 0.1259 |      - |    2136 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 10            | 155,030.5 ns |    261.58 ns |    375.16 ns | 1.008 |    0.00 |    2 | 0.9766 | 0.7324 |   20044 B |        1.02 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 10            | 155,471.6 ns |    593.88 ns |    888.89 ns | 1.011 |    0.01 |    2 | 1.2207 | 0.9766 |   20688 B |        1.05 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 10            | 166,476.8 ns |    427.49 ns |    599.28 ns | 1.083 |    0.01 |    3 | 0.9766 | 0.7324 |   19732 B |        1.00 |
|                                                       |            |               |              |              |              |       |         |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **100**           | **596,564.6 ns** |  **1,986.46 ns** |  **2,973.23 ns** | **1.000** |    **0.00** |    **2** | **8.7891** | **3.9063** |  **154727 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 100           |   2,190.6 ns |     11.83 ns |     17.71 ns | 0.004 |    0.00 |    1 | 1.2016 | 0.0763 |   20136 B |        0.13 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 100           | 598,326.5 ns |  2,470.07 ns |  3,462.70 ns | 1.003 |    0.01 |    2 | 8.7891 | 3.9063 |  155039 B |        1.00 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 100           | 594,681.2 ns |  1,165.42 ns |  1,744.34 ns | 0.997 |    0.01 |    2 | 8.7891 | 3.9063 |  155679 B |        1.01 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 100           | 847,850.1 ns | 11,038.49 ns | 16,180.08 ns | 1.421 |    0.03 |    3 | 8.7891 | 3.9063 |  154727 B |        1.00 |

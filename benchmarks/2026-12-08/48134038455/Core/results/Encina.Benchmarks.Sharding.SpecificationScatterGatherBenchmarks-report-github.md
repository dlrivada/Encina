```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.02GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.31 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                                | ShardCount | ItemsPerShard | Mean         | Error         | StdDev       | Ratio | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------------------ |----------- |-------------- |-------------:|--------------:|-------------:|------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **10**            |  **46,206.6 ns** |   **5,634.13 ns** |    **308.83 ns** | **1.000** |    **2** | **0.0610** |      **-** |    **6531 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 10            |     334.8 ns |      16.65 ns |      0.91 ns | 0.007 |    1 | 0.0043 |      - |     376 B |        0.06 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 10            |  47,244.7 ns |   5,718.65 ns |    313.46 ns | 1.022 |    2 | 0.0610 |      - |    6842 B |        1.05 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 10            |  48,758.4 ns |   6,567.83 ns |    360.01 ns | 1.055 |    2 | 0.0610 |      - |    6531 B |        1.00 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 10            |  48,290.4 ns |   1,845.10 ns |    101.14 ns | 1.045 |    2 | 0.0610 |      - |    6531 B |        1.00 |
|                                                       |            |               |              |               |              |       |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **3**          | **100**           |  **97,975.2 ns** |   **1,688.31 ns** |     **92.54 ns** | **1.000** |    **2** | **0.2441** | **0.1221** |   **22726 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 3          | 100           |     584.0 ns |      57.71 ns |      3.16 ns | 0.006 |    1 | 0.0296 |      - |    2536 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 3          | 100           |  98,595.2 ns |   7,064.05 ns |    387.20 ns | 1.006 |    2 | 0.2441 | 0.1221 |   23037 B |        1.01 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 3          | 100           |  98,957.4 ns |   1,008.72 ns |     55.29 ns | 1.010 |    2 | 0.2441 | 0.1221 |   23677 B |        1.04 |
| &#39;MergeAndOrder with descending ordering&#39;              | 3          | 100           | 117,369.7 ns |  23,241.00 ns |  1,273.92 ns | 1.198 |    2 | 0.2441 | 0.1221 |   22726 B |        1.00 |
|                                                       |            |               |              |               |              |       |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **10**            |  **81,033.7 ns** |   **5,521.67 ns** |    **302.66 ns** |  **1.00** |    **2** | **0.1221** |      **-** |   **19716 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 10            |   1,533.4 ns |      74.33 ns |      4.07 ns |  0.02 |    1 | 0.0248 |      - |    2136 B |        0.11 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 10            |  83,920.3 ns |   4,148.88 ns |    227.41 ns |  1.04 |    2 | 0.1221 |      - |   20028 B |        1.02 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 10            |  87,170.0 ns |   2,987.25 ns |    163.74 ns |  1.08 |    2 | 0.2441 | 0.1221 |   20680 B |        1.05 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 10            |  99,693.2 ns |   1,653.98 ns |     90.66 ns |  1.23 |    2 | 0.1221 |      - |   19716 B |        1.00 |
|                                                       |            |               |              |               |              |       |      |        |        |           |             |
| **&#39;MergeAndOrder with ascending ordering&#39;**               | **25**         | **100**           | **646,095.1 ns** |  **59,252.95 ns** |  **3,247.85 ns** | **1.000** |    **2** | **0.9766** |      **-** |  **154709 B** |        **1.00** |
| &#39;MergeAndOrder without ordering&#39;                      | 25         | 100           |   3,573.2 ns |   3,345.37 ns |    183.37 ns | 0.006 |    1 | 0.2403 | 0.0153 |   20136 B |        0.13 |
| &#39;MergeOrderAndPaginate overfetch (page 1, size 20)&#39;   | 25         | 100           | 645,355.3 ns |  46,626.38 ns |  2,555.75 ns | 0.999 |    2 | 0.9766 |      - |  155021 B |        1.00 |
| &#39;MergeOrderAndPaginate large page (page 2, size 100)&#39; | 25         | 100           | 650,637.7 ns | 183,154.94 ns | 10,039.34 ns | 1.007 |    2 | 0.9766 |      - |  155661 B |        1.01 |
| &#39;MergeAndOrder with descending ordering&#39;              | 25         | 100           | 953,033.4 ns |  25,571.19 ns |  1,401.64 ns | 1.475 |    3 |      - |      - |  154696 B |        1.00 |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.18GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.28 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                              | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean       | Error         | StdDev     | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |----------------- |-----------:|--------------:|-----------:|------:|--------:|--------:|-------:|----------:|------------:|
| **Pipeline_CacheMiss**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |   **6.920 μs** |     **0.4786 μs** |  **0.2848 μs** |  **1.00** |    **0.00** |  **0.1373** | **0.0610** |   **2.47 KB** |        **1.00** |
| Pipeline_CacheHit                   | Job-YFEFPZ | 10             | Default     | ?                |   5.806 μs |     0.0210 μs |  0.0110 μs |  0.84 |    0.03 |  0.2060 |      - |   3.37 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | Job-YFEFPZ | 10             | Default     | ?                |  74.997 μs |     3.7972 μs |  2.2596 μs | 10.85 |    0.52 |  2.1973 | 1.3428 |  43.14 KB |       17.47 |
| Pipeline_SequentialSameQuery        | Job-YFEFPZ | 10             | Default     | ?                |  29.057 μs |     0.2314 μs |  0.1530 μs |  4.21 |    0.16 |  0.9766 |      - |  16.41 KB |        6.65 |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| Pipeline_CacheMiss                  | ShortRun   | 3              | 1           | ?                |   7.350 μs |     3.0133 μs |  0.1652 μs |  1.00 |    0.00 |  0.1450 | 0.0687 |   2.47 KB |        1.00 |
| Pipeline_CacheHit                   | ShortRun   | 3              | 1           | ?                |   5.795 μs |     0.8035 μs |  0.0440 μs |  0.79 |    0.02 |  0.2060 |      - |   3.37 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | ShortRun   | 3              | 1           | ?                |  84.638 μs |   455.5866 μs | 24.9722 μs | 11.52 |    2.95 |  1.4648 | 0.6104 |  24.22 KB |        9.81 |
| Pipeline_SequentialSameQuery        | ShortRun   | 3              | 1           | ?                |  29.078 μs |     6.3795 μs |  0.3497 μs |  3.96 |    0.09 |  0.9766 |      - |  16.41 KB |        6.65 |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |  **53.114 μs** |     **3.3674 μs** |  **2.0039 μs** |     **?** |       **?** |  **1.7090** | **0.7935** |  **31.18 KB** |           **?** |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 10               |  58.431 μs |   248.0714 μs | 13.5976 μs |     ? |       ? |  1.2817 | 0.4272 |  21.72 KB |           ? |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **50**               | **264.215 μs** |    **40.8940 μs** | **24.3354 μs** |     **?** |       **?** |  **6.3477** | **1.9531** | **107.98 KB** |           **?** |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 50               | 300.980 μs |   616.0413 μs | 33.7673 μs |     ? |       ? |  6.5918 | 2.1973 | 107.98 KB |           ? |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **100**              | **580.879 μs** |    **78.0192 μs** | **46.4280 μs** |     **?** |       **?** | **13.1836** | **4.3945** | **215.81 KB** |           **?** |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 100              | 597.268 μs | 1,379.0850 μs | 75.5923 μs |     ? |       ? | 13.1836 | 4.3945 | 215.81 KB |           ? |

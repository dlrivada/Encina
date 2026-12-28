```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                              | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean       | Error         | StdDev      | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |----------------- |-----------:|--------------:|------------:|------:|--------:|-------:|-------:|----------:|------------:|
| **Pipeline_CacheMiss**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |   **6.568 μs** |     **0.3944 μs** |   **0.2347 μs** |  **1.00** |    **0.00** | **0.0153** |      **-** |   **2.47 KB** |        **1.00** |
| Pipeline_CacheHit                   | Job-YFEFPZ | 10             | Default     | ?                |   7.095 μs |     0.0245 μs |   0.0162 μs |  1.08 |    0.04 | 0.0381 |      - |   3.37 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | Job-YFEFPZ | 10             | Default     | ?                |  78.857 μs |     3.9497 μs |   2.3504 μs | 12.02 |    0.53 | 0.3662 | 0.2441 |  43.27 KB |       17.53 |
| Pipeline_SequentialSameQuery        | Job-YFEFPZ | 10             | Default     | ?                |  40.400 μs |     0.1918 μs |   0.1269 μs |  6.16 |    0.21 | 0.1831 |      - |  16.41 KB |        6.65 |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| Pipeline_CacheMiss                  | ShortRun   | 3              | 1           | ?                |   6.695 μs |     3.2613 μs |   0.1788 μs |  1.00 |    0.00 | 0.0153 |      - |   2.47 KB |        1.00 |
| Pipeline_CacheHit                   | ShortRun   | 3              | 1           | ?                |   7.481 μs |     0.1282 μs |   0.0070 μs |  1.12 |    0.03 | 0.0381 |      - |   3.37 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | ShortRun   | 3              | 1           | ?                |  93.709 μs |   550.0924 μs |  30.1524 μs | 14.00 |    3.92 | 0.2441 | 0.1221 |  24.22 KB |        9.81 |
| Pipeline_SequentialSameQuery        | ShortRun   | 3              | 1           | ?                |  40.573 μs |     4.3564 μs |   0.2388 μs |  6.06 |    0.14 | 0.1831 |      - |  16.41 KB |        6.65 |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |  **61.619 μs** |     **2.0312 μs** |   **1.0623 μs** |     **?** |       **?** | **0.2441** | **0.1221** |  **21.72 KB** |           **?** |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 10               |  66.923 μs |   161.4431 μs |   8.8492 μs |     ? |       ? | 0.2441 | 0.1221 |  21.72 KB |           ? |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **50**               | **294.711 μs** |    **15.4178 μs** |   **8.0638 μs** |     **?** |       **?** | **0.9766** | **0.4883** | **107.97 KB** |           **?** |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 50               | 310.075 μs |   960.2883 μs |  52.6366 μs |     ? |       ? | 0.9766 | 0.4883 | 107.97 KB |           ? |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **100**              | **577.798 μs** |    **30.4055 μs** |  **15.9027 μs** |     **?** |       **?** | **1.9531** | **0.9766** | **215.79 KB** |           **?** |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 100              | 627.533 μs | 1,990.4943 μs | 109.1057 μs |     ? |       ? | 1.9531 | 0.9766 | 215.79 KB |           ? |

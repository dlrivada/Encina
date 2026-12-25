```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.51 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | concurrencyLevel | Mean       | Error      | StdDev     | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |----------------- |-----------:|-----------:|-----------:|------:|--------:|--------:|-------:|----------:|------------:|
| **Pipeline_CacheMiss**                  | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **?**                |   **8.306 μs** |  **0.5087 μs** |  **0.3027 μs** |  **1.00** |    **0.00** |  **0.1373** | **0.0610** |   **2.47 KB** |        **1.00** |
| Pipeline_CacheHit                   | Job-YFEFPZ | 10             | Default     | 3           | ?                |   8.149 μs |  0.0993 μs |  0.0657 μs |  0.98 |    0.03 |  0.1984 |      - |   3.37 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | Job-YFEFPZ | 10             | Default     | 3           | ?                |  89.896 μs |  4.4322 μs |  2.6375 μs | 10.84 |    0.48 |  2.1973 | 1.4648 |  43.08 KB |       17.45 |
| Pipeline_SequentialSameQuery        | Job-YFEFPZ | 10             | Default     | 3           | ?                |  40.826 μs |  0.2149 μs |  0.1124 μs |  4.92 |    0.17 |  0.9766 |      - |  16.41 KB |        6.65 |
|                                     |            |                |             |             |                  |            |            |            |       |         |         |        |           |             |
| Pipeline_CacheMiss                  | MediumRun  | 15             | 2           | 10          | ?                |   9.019 μs |  0.2645 μs |  0.3793 μs |  1.00 |    0.00 |  0.1373 | 0.0610 |   2.47 KB |        1.00 |
| Pipeline_CacheHit                   | MediumRun  | 15             | 2           | 10          | ?                |   8.092 μs |  0.0338 μs |  0.0484 μs |  0.90 |    0.04 |  0.1984 |      - |   3.37 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | MediumRun  | 15             | 2           | 10          | ?                |  97.063 μs |  3.1057 μs |  4.4541 μs | 10.78 |    0.65 |  1.4648 | 0.6104 |  24.22 KB |        9.81 |
| Pipeline_SequentialSameQuery        | MediumRun  | 15             | 2           | 10          | ?                |  41.630 μs |  0.1468 μs |  0.2198 μs |  4.62 |    0.18 |  0.9766 |      - |  16.41 KB |        6.65 |
|                                     |            |                |             |             |                  |            |            |            |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **10**               |  **64.420 μs** |  **2.4272 μs** |  **1.2695 μs** |     **?** |       **?** |  **1.2207** | **0.3662** |  **21.72 KB** |           **?** |
|                                     |            |                |             |             |                  |            |            |            |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | MediumRun  | 15             | 2           | 10          | 10               |  66.658 μs |  1.6616 μs |  2.3830 μs |     ? |       ? |  1.2207 | 0.3662 |  21.72 KB |           ? |
|                                     |            |                |             |             |                  |            |            |            |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **50**               | **320.331 μs** | **16.1390 μs** |  **8.4410 μs** |     **?** |       **?** |  **6.3477** | **1.9531** | **107.98 KB** |           **?** |
|                                     |            |                |             |             |                  |            |            |            |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | MediumRun  | 15             | 2           | 10          | 50               | 340.949 μs |  8.2143 μs | 11.7807 μs |     ? |       ? |  6.3477 | 1.9531 | 107.98 KB |           ? |
|                                     |            |                |             |             |                  |            |            |            |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **100**              | **685.010 μs** | **75.0836 μs** | **44.6810 μs** |     **?** |       **?** | **12.6953** | **3.9063** | **215.81 KB** |           **?** |
|                                     |            |                |             |             |                  |            |            |            |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | MediumRun  | 15             | 2           | 10          | 100              | 704.484 μs | 18.6168 μs | 26.0982 μs |     ? |       ? | 12.6953 | 3.9063 | 215.81 KB |           ? |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.64GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.63 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                              | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |----------------- |----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| **Pipeline_CacheMiss**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |  **11.31 μs** |   **0.593 μs** |  **0.353 μs** |  **1.00** |    **0.00** |  **0.1373** | **0.0610** |   **2.47 KB** |        **1.00** |
| Pipeline_CacheHit                   | Job-YFEFPZ | 10             | Default     | ?                |  11.74 μs |   0.067 μs |  0.035 μs |  1.04 |    0.03 |  0.1984 |      - |   3.37 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | Job-YFEFPZ | 10             | Default     | ?                | 120.95 μs |   6.326 μs |  3.764 μs | 10.71 |    0.45 |  2.1973 | 1.4648 |  43.22 KB |       17.51 |
| Pipeline_SequentialSameQuery        | Job-YFEFPZ | 10             | Default     | ?                |  58.83 μs |   0.243 μs |  0.161 μs |  5.21 |    0.15 |  0.9766 |      - |  16.41 KB |        6.65 |
|                                     |            |                |             |                  |           |            |           |       |         |         |        |           |             |
| Pipeline_CacheMiss                  | ShortRun   | 3              | 1           | ?                |  10.73 μs |   5.515 μs |  0.302 μs |  1.00 |    0.00 |  0.1373 | 0.0610 |   2.47 KB |        1.00 |
| Pipeline_CacheHit                   | ShortRun   | 3              | 1           | ?                |  11.83 μs |   4.579 μs |  0.251 μs |  1.10 |    0.03 |  0.1984 |      - |   3.37 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | ShortRun   | 3              | 1           | ?                | 129.01 μs | 502.578 μs | 27.548 μs | 12.03 |    2.24 |  1.4648 | 0.7324 |  24.22 KB |        9.81 |
| Pipeline_SequentialSameQuery        | ShortRun   | 3              | 1           | ?                |  58.21 μs |   7.254 μs |  0.398 μs |  5.43 |    0.14 |  0.9766 |      - |  16.41 KB |        6.65 |
|                                     |            |                |             |                  |           |            |           |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |  **88.57 μs** |   **1.970 μs** |  **1.030 μs** |     **?** |       **?** |  **1.2207** | **0.3662** |  **21.72 KB** |           **?** |
|                                     |            |                |             |                  |           |            |           |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 10               |  95.57 μs | 244.492 μs | 13.401 μs |     ? |       ? |  1.2207 | 0.3662 |  21.72 KB |           ? |
|                                     |            |                |             |                  |           |            |           |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **50**               | **455.21 μs** |  **17.592 μs** |  **9.201 μs** |     **?** |       **?** |  **6.3477** | **1.9531** | **107.98 KB** |           **?** |
|                                     |            |                |             |                  |           |            |           |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 50               | 480.05 μs | 896.339 μs | 49.131 μs |     ? |       ? |  6.3477 | 1.9531 | 107.98 KB |           ? |
|                                     |            |                |             |                  |           |            |           |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **100**              | **917.82 μs** |  **25.622 μs** | **13.401 μs** |     **?** |       **?** | **12.6953** | **3.9063** | **215.81 KB** |           **?** |
|                                     |            |                |             |                  |           |            |           |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 100              | 883.71 μs |  80.504 μs |  4.413 μs |     ? |       ? | 12.6953 | 3.9063 | 215.81 KB |           ? |

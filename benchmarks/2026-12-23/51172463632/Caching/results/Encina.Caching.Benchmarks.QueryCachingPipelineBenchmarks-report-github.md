```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.71GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.57 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                              | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean      | Error        | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |----------------- |----------:|-------------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| **Pipeline_CacheMiss**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |  **11.45 μs** |     **0.603 μs** |  **0.359 μs** |  **1.00** |    **0.00** |  **0.1373** | **0.0610** |   **2.47 KB** |        **1.00** |
| Pipeline_CacheHit                   | Job-YFEFPZ | 10             | Default     | ?                |  11.81 μs |     0.092 μs |  0.061 μs |  1.03 |    0.03 |  0.1984 |      - |   3.37 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | Job-YFEFPZ | 10             | Default     | ?                | 123.99 μs |     5.999 μs |  3.570 μs | 10.84 |    0.44 |  2.1973 | 1.4648 |  43.19 KB |       17.50 |
| Pipeline_SequentialSameQuery        | Job-YFEFPZ | 10             | Default     | ?                |  56.68 μs |     0.582 μs |  0.346 μs |  4.96 |    0.15 |  0.9766 |      - |  16.41 KB |        6.65 |
|                                     |            |                |             |                  |           |              |           |       |         |         |        |           |             |
| Pipeline_CacheMiss                  | ShortRun   | 3              | 1           | ?                |  10.82 μs |     7.994 μs |  0.438 μs |  1.00 |    0.00 |  0.1984 | 0.1221 |   3.57 KB |        1.00 |
| Pipeline_CacheHit                   | ShortRun   | 3              | 1           | ?                |  11.09 μs |     0.369 μs |  0.020 μs |  1.03 |    0.04 |  0.1984 |      - |   3.37 KB |        0.94 |
| Pipeline_SequentialDifferentQueries | ShortRun   | 3              | 1           | ?                | 130.60 μs |   494.680 μs | 27.115 μs | 12.08 |    2.22 |  1.4648 | 0.6104 |  24.22 KB |        6.78 |
| Pipeline_SequentialSameQuery        | ShortRun   | 3              | 1           | ?                |  58.15 μs |     8.098 μs |  0.444 μs |  5.38 |    0.20 |  0.9766 |      - |  16.41 KB |        4.59 |
|                                     |            |                |             |                  |           |              |           |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |  **90.39 μs** |     **1.396 μs** |  **0.730 μs** |     **?** |       **?** |  **1.2207** | **0.3662** |  **21.72 KB** |           **?** |
|                                     |            |                |             |                  |           |              |           |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 10               |  97.93 μs |   216.387 μs | 11.861 μs |     ? |       ? |  1.2207 | 0.3662 |  21.72 KB |           ? |
|                                     |            |                |             |                  |           |              |           |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **50**               | **459.41 μs** |    **17.734 μs** |  **9.275 μs** |     **?** |       **?** |  **6.3477** | **1.9531** | **107.98 KB** |           **?** |
|                                     |            |                |             |                  |           |              |           |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 50               | 462.82 μs |   792.424 μs | 43.435 μs |     ? |       ? |  6.3477 | 1.9531 | 107.98 KB |           ? |
|                                     |            |                |             |                  |           |              |           |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **100**              | **933.96 μs** |    **33.187 μs** | **17.357 μs** |     **?** |       **?** | **12.6953** | **3.9063** | **215.81 KB** |           **?** |
|                                     |            |                |             |                  |           |              |           |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 100              | 957.17 μs | 1,745.833 μs | 95.695 μs |     ? |       ? | 12.6953 | 3.9063 | 215.81 KB |           ? |

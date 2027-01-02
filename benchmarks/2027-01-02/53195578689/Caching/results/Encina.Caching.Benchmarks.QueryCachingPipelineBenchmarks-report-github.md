```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.24 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                              | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean      | Error        | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |----------------- |----------:|-------------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| **Pipeline_CacheMiss**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |  **11.48 μs** |     **0.500 μs** |  **0.298 μs** |  **1.00** |    **0.00** |  **0.1373** | **0.0610** |   **2.47 KB** |        **1.00** |
| Pipeline_CacheHit                   | Job-YFEFPZ | 10             | Default     | ?                |  12.10 μs |     0.080 μs |  0.053 μs |  1.05 |    0.03 |  0.1984 |      - |   3.37 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | Job-YFEFPZ | 10             | Default     | ?                | 121.55 μs |     4.291 μs |  2.554 μs | 10.59 |    0.33 |  2.1973 | 1.4648 |  43.19 KB |       17.49 |
| Pipeline_SequentialSameQuery        | Job-YFEFPZ | 10             | Default     | ?                |  57.75 μs |     0.376 μs |  0.249 μs |  5.03 |    0.13 |  0.9766 |      - |  16.41 KB |        6.65 |
|                                     |            |                |             |                  |           |              |           |       |         |         |        |           |             |
| Pipeline_CacheMiss                  | ShortRun   | 3              | 1           | ?                |  10.93 μs |     2.230 μs |  0.122 μs |  1.00 |    0.00 |  0.1373 | 0.0610 |   2.47 KB |        1.00 |
| Pipeline_CacheHit                   | ShortRun   | 3              | 1           | ?                |  11.66 μs |     1.104 μs |  0.061 μs |  1.07 |    0.01 |  0.1984 |      - |   3.37 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | ShortRun   | 3              | 1           | ?                | 131.68 μs |   455.407 μs | 24.962 μs | 12.05 |    1.98 |  1.4648 | 0.7324 |  24.22 KB |        9.81 |
| Pipeline_SequentialSameQuery        | ShortRun   | 3              | 1           | ?                |  57.82 μs |     3.892 μs |  0.213 μs |  5.29 |    0.05 |  0.9766 |      - |  16.41 KB |        6.65 |
|                                     |            |                |             |                  |           |              |           |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |  **93.25 μs** |     **3.808 μs** |  **1.992 μs** |     **?** |       **?** |  **1.2207** | **0.3662** |  **21.72 KB** |           **?** |
|                                     |            |                |             |                  |           |              |           |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 10               |  96.34 μs |   236.630 μs | 12.970 μs |     ? |       ? |  1.2207 | 0.3662 |  21.72 KB |           ? |
|                                     |            |                |             |                  |           |              |           |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **50**               | **465.36 μs** |    **46.250 μs** | **27.523 μs** |     **?** |       **?** |  **6.3477** | **1.9531** | **107.98 KB** |           **?** |
|                                     |            |                |             |                  |           |              |           |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 50               | 469.55 μs |   885.590 μs | 48.542 μs |     ? |       ? |  6.3477 | 1.9531 | 107.98 KB |           ? |
|                                     |            |                |             |                  |           |              |           |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **100**              | **929.18 μs** |    **29.274 μs** | **15.311 μs** |     **?** |       **?** | **12.6953** | **3.9063** | **215.81 KB** |           **?** |
|                                     |            |                |             |                  |           |              |           |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 100              | 957.30 μs | 1,767.502 μs | 96.883 μs |     ? |       ? | 12.6953 | 3.9063 | 215.81 KB |           ? |
